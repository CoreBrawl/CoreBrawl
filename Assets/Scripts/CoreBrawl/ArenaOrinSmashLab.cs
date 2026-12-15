using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float OrinSideContact = .15f, OrinUpContact = .10f, OrinDownContact = .14f;
        public const float OrinSideDuration = .49f, OrinUpDuration = .55f, OrinDownDuration = .52f;
        public const float OrinSideReach = 8f, OrinUpRadius = 1.65f, OrinDownRadius = 3.95f;

        void AdvanceOrinSmash(int slot,Fighter p,float old)
        {
            if (p.action == RushAction)
            {
                if (old < OrinSideContact && p.actionAge >= OrinSideContact)
                {
                    p.originX = p.x;
                    p.originY = p.y;
                    HitOrinSmash(slot,p,22,11.2f);
                }
                if (p.actionAge < OrinSideDuration) return;
            }
            else if (p.action == UpSmashAction)
            {
                if (old < OrinUpContact && p.actionAge >= OrinUpContact)
                {
                    p.originX = p.x;
                    p.originY = p.y;
                    p.vy = 14;
                }
                if (p.actionAge >= OrinUpContact && p.actionAge <= .44f && !p.actionHit)
                    HitOrinSmash(slot,p,19,12);
                if (p.actionAge < OrinUpDuration) return;
            }
            else
            {
                // During a plunge only the platform collision can release the crystals.
                if (p.diving)
                {
                    if (p.actionAge >= OrinDownContact) { p.actionAge = OrinDownContact; p.vy = -20; }
                    return;
                }
                if (old < OrinDownContact && p.actionAge >= OrinDownContact)
                    EruptOrinCrystals(slot,p);
                if (p.actionAge < OrinDownDuration) return;
            }
            p.action = 0;
            p.actionAge = 0;
        }

        void EruptOrinCrystals(int slot,Fighter p)
        {
            p.diving = false;
            p.actionAge = Mathf.Max(p.actionAge,OrinDownContact);
            p.originX = p.x;
            p.originY = p.y;
            HitOrinSmash(slot,p,24,11.5f);
        }

        static bool InOrinSmash(Fighter p,float x,float y)
        {
            // The column stays rooted at takeoff and grows with the caster.
            if (p.action == UpSmashAction)
                return Mathf.Abs(x-p.originX) <= OrinUpRadius && y >= p.originY-.55f && y <= p.y+1.15f;
            if (p.action == DownSmashAction)
                return Mathf.Abs(x-p.originX) <= OrinDownRadius && y >= p.originY-.5f && y <= p.originY+1.75f;
            // The beam fans out from the staff, including the point-blank thrust.
            float forward = (x-p.originX)*p.face;
            float height = .62f + .55f*Mathf.InverseLerp(1.24f,OrinSideReach,forward);
            return forward >= 0 && forward <= OrinSideReach && Mathf.Abs(y+.12f-(p.originY+.46f)) <= height;
        }

        void HitOrinSmash(int slot,Fighter p,float damage,float force)
        {
            for (int i=0;i<state.players.Length;i++)
            {
                var target = state.players[i];
                if (i==slot || !OrinCanHit(target) || !InOrinSmash(p,target.x,target.y)) continue;
                p.actionHit = true;
                int direction = p.action == RushAction ? p.face : target.x < p.originX ? -1 : 1;
                float before = target.damage;
                Hit(slot,i,damage,force,direction);
                if (target.damage == before) continue; // A block consumes the contact without a launch.
                if (p.action == UpSmashAction && !IsCastingUltimate(target))
                {
                    target.vy = 6 + Mathf.Abs(target.vx);
                    target.vx *= .27f;
                }
                state.hitStop = p.action == UpSmashAction ? .03f : .045f;
                var center = new Vector2(target.x,target.y+.12f);
                AddOrinSpell(slot,0,p.face,OrinSpellKind.Impact,center,center,.16f);
            }
            if (state.coreHP>0 && InOrinSmash(p,state.coreX,state.coreY))
            {
                p.actionHit = true;
                CoreHit(slot,damage,p.action == UpSmashAction ? Vector2.up :
                    new Vector2(state.coreX-p.originX,.15f));
            }
        }
    }
}
