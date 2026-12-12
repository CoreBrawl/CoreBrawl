using System;
using UnityEngine;

namespace CoreBrawl
{
    [Serializable]
    public sealed class OrinZone
    {
        public int owner, ownerStocks;
        public float x,y,age;
        public bool collapse, triggered;
        public float radius => collapse ? 3.25f : 1.65f;
        public float armAt => collapse ? .78f : .35f;
        public float expiresAt => collapse ? 1.06f : 1.45f;
    }

    public partial class ArenaSimulation
    {
        public const int OrinJob = 5, ArcSparkStyle = 9, OrinBurstStyle = 10;
        public const int ArcSparkAction = 10, RuneTrapAction = 11, GravityWellAction = 12;

        bool TryStartOrin(int slot,int pressed)
        {
            var p = state.players[slot];
            if (orinComboLab && p.ultimateConnected) ClearOrinWell(p);
            if (orinComboLab && (pressed & Ultimate) != 0)
            {
                StartOrinWell(slot,p);
                return true;
            }
            if ((pressed & Ultimate) != 0 && p.ultimate)
            {
                BeginWarrior(p,GravityWellAction);
                p.ultimate = false;
                AimOrinZone(p,5.8f,p.y);
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0 && p.specialCD <= 0)
            {
                if (orinComboLab)
                {
                    int action = (pressed & DownSmash) != 0 ? DownSmashAction :
                        (pressed & UpSmash) != 0 ? UpSmashAction : RushAction;
                    if (action != UpSmashAction || !p.recoveryUsed)
                    {
                        StartKain(p,action);
                        if (p.diving) p.vy = 0;
                    }
                    return true;
                }
                BeginWarrior(p,RuneTrapAction);
                float height = (pressed & UpSmash) != 0 ? 2.35f : (pressed & DownSmash) != 0 ? -2.35f : 0;
                AimOrinZone(p,4.5f,Mathf.Max(-1.35f,p.y+height));
                p.specialCD = 4.5f;
                return true;
            }
            if ((pressed & Attack) == 0 || p.attackCD > 0) return false;
            if (orinComboLab)
            {
                int step = p.comboWindow > 0 ? Mathf.Min(4,p.comboStep+1) : 1;
                BeginWarrior(p,ArcSparkAction);
                p.comboStep = step;
                p.queuedHits = 0;
                return true;
            }
            BeginWarrior(p,ArcSparkAction);
            p.attackCD = .46f;
            return true;
        }

        void AimOrinZone(Fighter p,float reach,float height)
        {
            float edge = Platforms(state.map,state.time)[0].w*.5f-.3f;
            p.ultimateX = Mathf.Clamp(p.x+p.face*reach,-edge,edge);
            p.ultimateY = height;
        }

        void AdvanceOrin(int slot,float dt)
        {
            var p = state.players[slot];
            float old = p.actionAge;
            p.actionAge += dt;
            if (orinComboLab && (p.action == RushAction || p.action == UpSmashAction || p.action == DownSmashAction))
            {
                AdvanceOrinSmash(slot,p,old);
                return;
            }
            bool spark = p.action == ArcSparkAction;
            if (spark && orinComboLab) { AdvanceOrinCombo(slot,p); return; }
            bool trap = p.action == RuneTrapAction;
            bool well = p.action == GravityWellAction;
            if (well && orinComboLab) { AdvanceOrinWell(slot,p,old,dt); return; }
            float contact = spark ? .16f : trap ? .19f : .29f;
            if ((spark || trap || well) && !p.actionHit && p.actionAge >= contact)
            {
                p.actionHit = true;
                if (spark)
                {
                    Projectile(slot,p.x+p.face*.8f,p.y+.1f,p.face*18,0,.25f,8,3,ArcSparkStyle);
                    state.shots[state.shots.Count-1].life = .49f;
                }
                else
                {
                    state.orinZones.Add(new OrinZone {
                        owner = slot, ownerStocks = p.stocks, x = p.ultimateX, y = p.ultimateY, collapse = well
                    });
                }
            }
            float duration = spark ? .39f : trap ? .47f : well ? .62f : .15f;
            if (p.actionAge < duration) return;
            p.action = 0;
            p.actionAge = 0;
            p.vx *= .3f;
        }

        void TickOrinZones(float dt)
        {
            for (int i=state.orinZones.Count-1;i>=0;i--)
            {
                var zone = state.orinZones[i];
                var owner = state.players[zone.owner];
                if (owner.stocks<=0 || owner.stocks!=zone.ownerStocks)
                { state.orinZones.RemoveAt(i); continue; }
                zone.age += dt;
                if (zone.age >= zone.expiresAt)
                { state.orinZones.RemoveAt(i); continue; }
                if (zone.triggered) continue;
                var opponent = state.players[1-zone.owner];
                float dx = opponent.x-zone.x, dy = opponent.y-zone.y;
                bool inside = dx*dx+dy*dy <= zone.radius*zone.radius;
                bool vulnerable = opponent.stocks>0 && !opponent.respawning && opponent.capturedBy<0 && opponent.invincible<=0;
                if (zone.collapse && zone.age<zone.armAt && inside && vulnerable && !opponent.shielding)
                    opponent.x = Mathf.MoveTowards(opponent.x,zone.x,dt*3.6f);

                bool detonate = zone.age >= zone.armAt && (zone.collapse || (inside && vulnerable));
                if (!detonate) continue;
                zone.triggered = true;
                if (inside && vulnerable) Hit(zone.owner,1-zone.owner,zone.collapse ? 34 : 18,zone.collapse ? 10 : 4,dx<0?-1:1);
                Flash(zone.x,zone.y,zone.radius,OrinBurstStyle);
            }
        }
    }
}
