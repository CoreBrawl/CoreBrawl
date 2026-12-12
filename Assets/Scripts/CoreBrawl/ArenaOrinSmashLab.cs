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
            var target = state.players[1-slot];
            if (p.action == RushAction)
            {
                if (old < OrinSideContact && p.actionAge >= OrinSideContact)
                {
                    p.originX = p.x;
                    p.originY = p.y;
                    float forward = (target.x-p.x)*p.face;
                    // The beam fans out from the staff. The caster's thrust also covers point-blank range.
                    float height = .62f + .55f*Mathf.InverseLerp(1.24f,OrinSideReach,forward);
                    if (forward >= 0 && forward <= OrinSideReach && Mathf.Abs(target.y+.12f-(p.y+.46f)) <= height)
                        HitOrinSmash(slot,p,22,11.2f,p.face);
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
                // The column stays rooted at takeoff and grows with the caster.
                if (p.actionAge >= OrinUpContact && p.actionAge <= .44f && !p.actionHit
                    && Mathf.Abs(target.x-p.originX) <= OrinUpRadius
                    && target.y >= p.originY-.55f && target.y <= p.y+1.15f)
                    HitOrinSmash(slot,p,19,12,target.x < p.originX ? -1 : 1);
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
            var target = state.players[1-slot];
            float dx = target.x-p.x;
            if (Mathf.Abs(dx) <= OrinDownRadius && target.y >= p.y-.5f && target.y <= p.y+1.75f)
                HitOrinSmash(slot,p,24,11.5f,dx < 0 ? -1 : 1);
        }

        void HitOrinSmash(int slot,Fighter p,float damage,float force,int direction)
        {
            var target = state.players[1-slot];
            if (target.invincible > 0 || target.respawning || target.stocks <= 0 || target.capturedBy >= 0) return;
            p.actionHit = true;
            float before = target.damage;
            Hit(slot,1-slot,damage,force,direction);
            if (target.damage == before) return; // A block consumes the contact without launching the target.
            if (p.action == UpSmashAction)
            {
                target.vy = 6 + Mathf.Abs(target.vx);
                target.vx *= .27f;
            }
            state.hitStop = p.action == UpSmashAction ? .03f : .045f;
            var center = new Vector2(target.x,target.y+.12f);
            AddOrinSpell(slot,0,p.face,OrinSpellKind.Impact,center,center,.16f);
        }
    }
}
