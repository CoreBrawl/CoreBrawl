using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public enum OrinSpellKind { Arc, Orbit, Portal, Lance, Rune, Impact }

    // Both collision and drawing sample the same curve in arena coordinates.
    [System.Serializable]
    public sealed class OrinSpell
    {
        public OrinSpellKind kind;
        public int step, face, index, owner;
        public Vector2 start, end;
        public float age, duration;
        public float Progress => Mathf.Clamp01(age/duration);
        public Vector2 Position => Sample(Progress);

        public Vector2 Sample(float t)
        {
            t = Mathf.Clamp01(t);
            if (kind == OrinSpellKind.Portal) return start;
            var point = Vector2.Lerp(start,end,t);
            if (kind == OrinSpellKind.Orbit)
                point.y += (index == 0 ? 1.15f : -.56f)*4*t*(1-t);
            return point;
        }
    }

    public partial class ArenaSimulation
    {
        public IReadOnlyList<OrinSpell> orinSpells => state.orinSpells;
        public const float OrinRuneRadius = 1.8f;
        public static float OrinRelease(int step) => step switch { 1 => .10f, 2 => .09f, 3 => .105f, _ => .12f };
        public static float OrinDuration(int step) => step switch { 1 => .25f, 2 => .32f, _ => .445f };

        static void BufferOrinCombo(Fighter p,int pressed,float dt)
        {
            if (p.action == 0 && p.comboWindow > 0)
            {
                p.comboWindow = Mathf.Max(0,p.comboWindow-dt);
                if (p.comboWindow == 0) ClearCombo(p);
            }
            if (p.action == ArcSparkAction && (pressed & Attack) != 0)
                p.queuedHits = Mathf.Min(4-p.comboStep,p.queuedHits+1);
        }

        void AdvanceOrinCombo(int slot,Fighter p)
        {
            if (!p.actionHit && p.actionAge >= OrinRelease(p.comboStep))
            {
                p.actionHit = true;
                ReleaseOrinSpell(slot,p);
            }
            if (p.actionAge < OrinDuration(p.comboStep)) return;
            p.actionAge = 0;
            if (p.comboStep < 4 && p.queuedHits > 0)
            {
                p.queuedHits--;
                p.comboStep++;
                p.actionHit = false;
                return;
            }
            p.action = 0;
            p.comboWindow = p.comboStep < 4 ? .25f : 0;
        }

        void AddOrinSpell(int slot,int step,int face,OrinSpellKind kind,Vector2 start,Vector2 end,float duration,int index=0)
        {
            state.orinSpells.Add(new OrinSpell {
                owner=slot, step=step, face=face, kind=kind, start=start, end=end, duration=duration, index=index
            });
        }

        void ReleaseOrinSpell(int slot,Fighter p)
        {
            var target = OrinAim(p,9.5f,3.5f);
            var aim = target != null ? new Vector2(target.x,target.y+.12f)
                : new Vector2(p.x+6*p.face,p.y+.12f);
            switch (p.comboStep)
            {
                case 1:
                    var tip = new Vector2(p.x+1.24f*p.face,p.y+.46f);
                    AddOrinSpell(slot,1,p.face,OrinSpellKind.Arc,tip,tip+Vector2.right*(9*p.face),.43f);
                    break;
                case 2:
                    var palm = new Vector2(p.x+.70f*p.face,p.y+.28f);
                    float flight = Mathf.Clamp(Vector2.Distance(palm,aim)/20,.20f,.36f);
                    for (int i=0;i<2;i++) AddOrinSpell(slot,2,p.face,OrinSpellKind.Orbit,palm,aim,flight,i);
                    break;
                case 3:
                    var portal = aim+new Vector2(-1.65f*p.face,3.21f);
                    AddOrinSpell(slot,3,p.face,OrinSpellKind.Portal,portal,aim,.39f);
                    break;
                case 4:
                    AddOrinSpell(slot,4,p.face,OrinSpellKind.Rune,aim,aim,.20f);
                    break;
            }
        }

        void TickOrinSpells(float dt)
        {
            var activeOrinSpells = state.orinSpells;
            for (int i=activeOrinSpells.Count-1;i>=0;i--)
            {
                var s = activeOrinSpells[i];
                var caster = state.players[s.owner];
                if (caster.stocks <= 0 || caster.respawning)
                {
                    activeOrinSpells.RemoveAt(i);
                    continue;
                }
                var previous = s.Position;
                float oldAge = s.age;
                s.age += dt;
                bool expired = s.age >= s.duration;
                if (s.kind == OrinSpellKind.Portal)
                {
                    for (int k=0;k<3;k++)
                    {
                        float fire = .065f+.04f*k;
                        if (oldAge >= fire || s.age < fire) continue;
                        var offset = Vector2.right*((k-1)*s.face);
                        AddOrinSpell(s.owner,3,s.face,OrinSpellKind.Lance,s.start+offset*1.12f,s.end+offset*.38f,.21f,k);
                    }
                }
                else if (s.kind == OrinSpellKind.Rune && expired)
                {
                    for (int victim=0;victim<state.players.Length;victim++)
                    {
                        var target = state.players[victim];
                        if (victim != s.owner && Vector2.Distance(new Vector2(target.x,target.y+.12f),s.end) <= OrinRuneRadius)
                            Hit(s.owner,victim,16,7.6f,s.face,spellStep:s.step);
                    }
                    var core = new Vector2(state.coreX,state.coreY);
                    if (state.coreHP>0 && Vector2.Distance(core,s.end)<=OrinRuneRadius)
                        CoreHit(s.owner,16,core-s.end,s.step);
                    AddOrinSpell(s.owner,4,s.face,OrinSpellKind.Impact,s.end,s.end,.32f);
                }
                else if (s.kind == OrinSpellKind.Arc || s.kind == OrinSpellKind.Orbit || s.kind == OrinSpellKind.Lance)
                {
                    // Orbit tracks briefly, then commits, so jumping or dashing clear can evade it.
                    if (s.kind == OrinSpellKind.Orbit && s.Progress < .55f)
                    {
                        var aim = OrinAim(caster,9.5f,3.5f);
                        if (aim != null) s.end = Vector2.MoveTowards(s.end,new Vector2(aim.x,aim.y+.12f),dt*10);
                    }
                    if (oldAge == 0 && s.kind != OrinSpellKind.Lance)
                        previous = new Vector2(caster.x,s.start.y);
                    var point = s.Position;
                    float damage = s.step == 1 ? 7 : s.step == 2 ? 4 : 3;
                    int contact = -1;
                    float nearest = float.PositiveInfinity;
                    for (int victim=0;victim<state.players.Length;victim++)
                    {
                        var target = state.players[victim];
                        if (victim == s.owner || !OrinCanHit(target)) continue;
                        var center = new Vector2(target.x,target.y+.12f);
                        float distance = (center-previous).sqrMagnitude;
                        if (distance >= nearest || SegmentDistance(center.x,center.y,previous.x,previous.y,point.x,point.y) > .64f) continue;
                        nearest = distance;
                        contact = victim;
                    }
                    var core = new Vector2(state.coreX,state.coreY);
                    if (state.coreHP>0 && (core-previous).sqrMagnitude < nearest &&
                        SegmentDistance(core.x,core.y,previous.x,previous.y,point.x,point.y) <= .65f)
                    {
                        CoreHit(s.owner,damage,point-previous,s.step);
                        AddOrinSpell(s.owner,s.step,s.face,OrinSpellKind.Impact,core,core,.16f,s.index);
                        expired = true;
                    }
                    else if (contact >= 0)
                    {
                        var target = state.players[contact];
                        var center = new Vector2(target.x,target.y+.12f);
                        Hit(s.owner,contact,damage,2.5f,s.face,linkingSpell:true,spellStep:s.step);
                        AddOrinSpell(s.owner,s.step,s.face,OrinSpellKind.Impact,center,center,.16f,s.index);
                        expired = true;
                    }
                }
                if (expired) activeOrinSpells.RemoveAt(i);
            }
        }
    }
}
