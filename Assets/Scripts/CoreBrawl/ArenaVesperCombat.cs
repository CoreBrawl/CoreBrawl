using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int VesperJob = 4, ShadeTrailStyle = 8, CrossSealAction = 9;
        public const int VesperLabMap = -1;

        void MoveTrainingFighter(int slot, Controls input, float dt)
        {
            var p = state.players[slot];
            bool remoteMotion = ownerMovement != null && ownerMovement[slot] && OwnerMotion.CanMove(p);
            bool orin = p.job == OrinJob;
            bool ruan = p.job == RuanJob;
            bool hasRoll = orin || ruan || p.job == VesperJob;
            bool taek = p.job == TaekJob;
            int pressed = input.buttons & ~p.previous;
            p.previous = input.buttons;
            p.attackCD -= dt;
            p.specialCD -= dt;
            p.dashCD -= dt;
            p.invincible -= dt;
            p.stun -= dt;
            p.dropTimer = Mathf.Max(0,p.dropTimer-dt);
            if (hasRoll && p.rollAge >= 0)
            {
                p.rollAge += dt;
                if (p.grounded || p.capturedBy >= 0 || p.stun > 0 || KainComboFxPreview.DoubleJumpFrame(p.rollAge) < 0)
                    p.rollAge = -1;
            }
            if (p.capturedBy >= 0) { p.vx = p.vy = 0; p.shielding = false; return; }
            if (p.job == VesperJob) BufferKainCombo(p,pressed,dt);
            if (orin) BufferOrinCombo(p,pressed,dt);
            p.shielding = p.action == 0 && p.stun <= 0 && p.grounded && (input.buttons & Shield) != 0;

            if (p.action == 0 && p.stun <= 0 && !p.shielding)
            {
                float speed = orin ? 6.4f : taek ? 7.2f : ruan ? 7.8f : 9;
                if (!remoteMotion)
                {
                    p.vx = Mathf.MoveTowards(p.vx,input.move*speed,dt*(p.grounded ? 62 : 30));
                    if (input.move != 0) p.face = input.move > 0 ? 1 : -1;
                }
                bool consumed = p.job switch
                {
                    OrinJob => TryStartOrin(p,pressed),
                    RuanJob => TryStartRuan(slot,pressed),
                    TaekJob => TryStartTaek(p,pressed),
                    _ => TryStartVesper(slot,pressed)
                };
                if (!consumed && (pressed & Dash) != 0 && p.dashCD <= 0)
                {
                    BeginWarrior(p,DodgeAction);
                    if (orin || ruan || taek) p.vx = p.face*(orin ? 15 : taek ? 16 : 18);
                    p.invincible = Mathf.Max(p.invincible,.13f);
                    p.dashCD = orin ? 1 : .75f;
                }
                if (!remoteMotion && p.action == 0)
                {
                    if ((pressed & Jump) != 0 && p.jumps < 2)
                    {
                        if (hasRoll && !p.grounded) p.rollAge = 0;
                        p.vy = 11.8f; p.jumps++; p.grounded = false;
                    }
                    else if ((input.buttons & Drop) != 0 && p.grounded && p.y-.65f > -1.9f)
                    { p.dropTimer = .23f; p.y -= .2f; p.vy = -2; p.grounded = false; p.jumps = 1; }
                }
            }
            if (p.shielding) p.vx = Mathf.MoveTowards(p.vx,0,dt*55);
            if (p.action != 0)
            {
                if (hasRoll) p.rollAge = -1;
                if (orin) AdvanceOrin(slot,dt);
                else if (ruan) AdvanceRuan(slot,pressed,dt);
                else if (taek) AdvanceTaek(slot,pressed,dt);
                else AdvanceVesper(slot,p,dt);
            }
            if (p.job == VesperJob && p.action == CrossSealAction) return;
            if (orin && p.action == GravityWellAction && p.ultimateConnected) return;
            if (remoteMotion && OwnerMotion.CanMove(p))
            {
                if (p.grounded) p.recoveryUsed = false;
                return;
            }
            bool wasGrounded = p.grounded;
            ApplyGravity(p,dt);
            if (hasRoll && p.grounded) p.rollAge = -1;
            if (ruan && ruanComboLab && p.grounded)
            {
                if (p.action != UpSmashAction) p.recoveryUsed = false;
                if (p.diving) LandRuanSmash(slot,p);
            }
            if (orin && p.grounded)
            {
                if (p.action != UpSmashAction) p.recoveryUsed = false;
                if (p.diving) EruptOrinCrystals(slot,p);
            }
            if (p.job == VesperJob && p.grounded)
            {
                if (p.action != UpSmashAction) p.recoveryUsed = false;
                if (p.diving) { p.diving = false; p.actionAge = KainContact(6); }
            }
            if (wasGrounded && !p.grounded && p.jumps == 0) p.jumps = 1;
        }

        bool TryStartVesper(int slot,int pressed)
        {
            var p = state.players[slot];
            if ((pressed & Ultimate) != 0 && p.ultimate)
            {
                BeginWarrior(p,CrossSealAction);
                p.ultimate = p.ultimateConnected = false;
                p.ultimateTarget = -1;
                p.ultimateHits = 0;
                p.originX = p.x;
                p.originY = p.y;
                p.invincible = FlightEnd + EclipseEnd;
                p.vy = 0;
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0)
            {
                int action = (pressed & DownSmash) != 0 ? DownSmashAction :
                    (pressed & UpSmash) != 0 ? UpSmashAction : RushAction;
                if (p.specialCD <= 0 && (action != UpSmashAction || !p.recoveryUsed))
                    StartKain(p,action);
                return true;
            }
            if ((pressed & Attack) == 0 || p.attackCD > 0) return false;
            BeginKainCombo(p);
            return true;
        }

        public const float EclipseThrow = .13f, EclipseBlink = .18f, EclipseFinish = 2.14f, EclipseEnd = EclipseFinish + .44f;
        static readonly float[] eclipseCuts = { .42f, .68f, .92f, 1.14f, 1.34f, 1.52f, 1.68f, 1.82f };
        public static float EclipseCutAge(Fighter caster) =>
            caster.ultimateHits == 0 ? -1 : caster.actionAge - eclipseCuts[caster.ultimateHits-1];
        const float FlightEnd = EclipseThrow + .60f;
        public static float EclipseBladeX(Fighter p,float age) =>
            p.originX + p.face * (.65f + 13 * (Mathf.Clamp(age,EclipseThrow,FlightEnd)-EclipseThrow));

        static void EndEclipse(Fighter p)
        {
            p.action = 0;
            p.actionAge = p.invincible = 0;
            p.ultimateTarget = -1;
            p.ultimateConnected = false;
        }

        int EclipseContact(int slot,Fighter p,float old)
        {
            float start = old < EclipseThrow ? p.originX : EclipseBladeX(p,old);
            float end = EclipseBladeX(p,p.actionAge);
            int nearest = -1;
            float distance = float.PositiveInfinity;
            for (int i=0; i<state.players.Length; i++)
            {
                var other = state.players[i];
                if (i == slot || other.stocks <= 0 || other.respawning || other.invincible > 0 || other.capturedBy >= 0) continue;
                float dx = Mathf.Abs(other.x-start);
                if (dx >= distance || SegmentDistance(other.x,other.y,start,p.originY,end,p.originY) >= .8f) continue;
                nearest = i;
                distance = dx;
            }
            return nearest;
        }

        void TickEclipse(int slot,Fighter p,float old)
        {
            float age = p.actionAge;
            if (!p.ultimateConnected)
            {
                if (age < EclipseThrow) return;
                int contact = EclipseContact(slot,p,old);
                if (contact < 0)
                {
                    if (age >= FlightEnd) EndEclipse(p);
                    return;
                }
                var victim = state.players[contact];
                if (victim.shielding && (p.x-victim.x)*victim.face >= 0)
                {
                    Flash(victim.x,victim.y,.6f,slot);
                    EndEclipse(p);
                    return;
                }
                CaptureUltimate(slot,p,victim);
                p.ultimateTarget = contact;
                p.ultimateX = victim.x;
                p.ultimateY = victim.y;
                p.actionAge = 0;
                return;
            }

            var target = state.players[p.ultimateTarget];
            if (age < EclipseFinish && target.capturedBy != slot) { EndEclipse(p); return; }
            if (target.capturedBy == slot)
            {
                // Complete the pull before the first cut, then keep the release point fixed.
                float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,eclipseCuts[0],age));
                target.x = p.ultimateX = Mathf.Lerp(target.originX,0,pull);
                target.y = p.ultimateY = Mathf.Lerp(target.originY,.35f,pull);
                if (age >= EclipseBlink)
                {
                    bool blink = old < EclipseBlink;
                    if (blink) Flash(p.x,p.y,1,ShadeTrailStyle);
                    p.face = target.face;
                    p.x = target.x - p.face*1.45f;
                    p.y = target.y;
                    if (blink) Flash(p.x,p.y,1,ShadeTrailStyle);
                }
                while (p.ultimateHits < eclipseCuts.Length && age >= eclipseCuts[p.ultimateHits])
                {
                    p.ultimateHits++;
                    target.damage += p.ultimateHits % 4 == 0 ? 3 : 2;
                    state.hitStop = RushHitStop(p.ultimateHits);
                    state.eventId++;
                }
                if (age >= EclipseFinish)
                {
                    float edge = Platforms(state.map,state.time)[0].w*.5f-.2f;
                    p.x = Mathf.Clamp(target.x + p.face*1.65f,-edge,edge);
                    p.y = target.y + .65f;
                    ReleaseUltimate(slot,p,target,38);
                }
            }
            if (age >= EclipseEnd) EndEclipse(p);
        }

        void AdvanceVesper(int slot,Fighter p,float dt)
        {
            float old = p.actionAge;
            p.actionAge += dt;
            switch (p.action)
            {
                case RushAction:
                case UpSmashAction:
                case DownSmashAction:
                    AdvanceSmash(slot,p,old);
                    break;
                case SlashAction:
                    AdvanceKainCombo(slot,p);
                    break;
                case CrossSealAction:
                    TickEclipse(slot,p,old);
                    break;
                case DodgeAction:
                    if (p.actionAge < .14f) return;
                    p.action = 0;
                    p.actionAge = 0;
                    p.vx *= .3f;
                    break;
            }
        }
    }
}
