using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int VesperJob = 4, MarkBladeStyle = 7, ShadeTrailStyle = 8;
        public const int MarkCastAction = 7, ShadeStepAction = 8, CrossSealAction = 9;
        public const float MarkDuration = 3f, SealContact = .28f, BasicReach = 1.7f;
        public const int VesperLabMap = -1;
        public bool vesperFourHitPreview;
        const float StepReach = 7f;

        Fighter MarkedOpponent(int slot)
        {
            var target = state.players[1-slot];
            return target.stocks > 0 && !target.respawning && target.vesperMark > 0 ? target : null;
        }

        void MoveTrainingFighter(int slot, Controls input, float dt)
        {
            var p = state.players[slot];
            bool orin = p.job == OrinJob;
            bool ruan = p.job == RuanJob;
            bool taek = p.job == TaekJob;
            int pressed = input.buttons & ~p.previous;
            p.previous = input.buttons;
            p.attackCD -= dt;
            p.specialCD -= dt;
            p.dashCD -= dt;
            p.invincible -= dt;
            p.stun -= dt;
            p.dropTimer = Mathf.Max(0,p.dropTimer-dt);
            // Air-jump roll pose, timed like Kain's (presentation only).
            if (p.rollAge >= 0) { p.rollAge += dt; if (p.rollAge >= .18f) p.rollAge = -1; }
            if (p.capturedBy >= 0) { p.vx = p.vy = 0; p.shielding = false; return; }
            if (vesperFourHitPreview && p.job == VesperJob) BufferKainCombo(p,pressed,dt);
            p.shielding = p.action == 0 && p.stun <= 0 && p.grounded && (input.buttons & Shield) != 0;

            if (p.action == 0 && p.stun <= 0 && !p.shielding)
            {
                float speed = orin ? 6.4f : taek ? 7.2f : ruan ? 7.8f : 9;
                p.vx = Mathf.MoveTowards(p.vx,input.move*speed,dt*(p.grounded ? 62 : 30));
                if (input.move != 0) p.face = input.move > 0 ? 1 : -1;
                bool consumed = p.job switch
                {
                    OrinJob => TryStartOrin(slot,pressed),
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
                if (p.action == 0)
                {
                    if ((pressed & Jump) != 0 && p.jumps < 2)
                    { if (!p.grounded) p.rollAge = 0; p.vy = 11.8f; p.jumps++; p.grounded = false; }
                    else if ((input.buttons & Drop) != 0 && p.grounded && p.y-.65f > -1.9f)
                    { p.dropTimer = .23f; p.y -= .2f; p.vy = -2; p.grounded = false; p.jumps = 1; }
                }
            }
            if (p.shielding) p.vx = Mathf.MoveTowards(p.vx,0,dt*55);
            if (p.action != 0)
            {
                if (orin) AdvanceOrin(slot,dt);
                else if (ruan) AdvanceRuan(slot,pressed,dt);
                else if (taek) AdvanceTaek(slot,pressed,dt);
                else AdvanceVesper(slot,pressed,dt);
            }
            if (vesperFourHitPreview && p.job == VesperJob && p.action == CrossSealAction) return;
            bool wasGrounded = p.grounded;
            ApplyGravity(p,dt);
            if (vesperFourHitPreview && p.job == VesperJob && p.grounded)
            {
                if (p.action != UpSmashAction) p.recoveryUsed = false;
                if (p.diving) { p.diving = false; p.actionAge = KainContact(6); }
            }
            if (p.grounded || p.action != 0) p.rollAge = -1;
            if (wasGrounded && !p.grounded && p.jumps == 0) p.jumps = 1;
        }

        bool TryStartVesper(int slot,int pressed)
        {
            var p = state.players[slot];
            var marked = MarkedOpponent(slot);
            if ((pressed & Ultimate) != 0 && p.ultimate)
            {
                BeginWarrior(p,CrossSealAction);
                p.ultimate = false;
                if (vesperFourHitPreview)
                {
                    p.ultimateConnected = false;
                    p.ultimateTarget = -1;
                    p.ultimateHits = 0;
                    p.originX = p.x;
                    p.originY = p.y;
                    p.invincible = FlightEnd + EclipseEnd;
                    p.vy = 0;
                    return true;
                }
                p.ultimateConnected = marked != null && Vector2.Distance(new Vector2(p.x,p.y),new Vector2(marked.x,marked.y)) <= StepReach;
                p.ultimateX = p.ultimateConnected ? marked.x : p.x+p.face*2.4f;
                p.ultimateY = p.ultimateConnected ? marked.y : p.y;
                if (p.ultimateConnected) marked.vesperMark = 0;
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0)
            {
                if (vesperFourHitPreview)
                {
                    int action = (pressed & DownSmash) != 0 ? DownSmashAction :
                        (pressed & UpSmash) != 0 ? UpSmashAction : RushAction;
                    if (p.specialCD <= 0 && (action != UpSmashAction || !p.recoveryUsed))
                        StartKain(p,action);
                    return true;
                }
                if (marked != null && CanShadeStep(p,marked))
                {
                    BeginWarrior(p,ShadeStepAction);
                    p.invincible = Mathf.Max(p.invincible,.16f);
                    marked.vesperMark = 0;
                }
                else if (p.specialCD <= 0)
                {
                    BeginWarrior(p,MarkCastAction);
                    p.specialCD = 4.2f;
                }
                return true;
            }
            if ((pressed & Attack) == 0 || p.attackCD > 0) return false;
            if (vesperFourHitPreview) BeginKainCombo(p);
            else { BeginWarrior(p,SlashAction); p.comboStep = 1; }
            return true;
        }

        static bool CanShadeStep(Fighter p,Fighter target) =>
            Mathf.Abs(target.x-p.x) <= StepReach && Mathf.Abs(target.y-p.y) < 1.25f;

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

        void TickEclipse(int slot,Fighter p,Fighter target,float old)
        {
            float age = p.actionAge;
            if (!p.ultimateConnected)
            {
                if (age < EclipseThrow) return;
                // Sweep the same segment drawn by the lab. A blocked blade consumes the cast.
                if (target.stocks > 0 && !target.respawning && target.invincible <= 0 && target.capturedBy < 0 &&
                    SegmentDistance(target.x,target.y,old < EclipseThrow ? p.originX : EclipseBladeX(p,old),
                        p.originY,EclipseBladeX(p,age),p.originY) < .8f)
                {
                    if (target.shielding && (p.x-target.x)*target.face >= 0)
                    {
                        Flash(target.x,target.y,.6f,slot);
                        EndEclipse(p);
                        return;
                    }
                    CaptureUltimate(slot,p,target);
                    p.ultimateTarget = 1-slot;
                    p.ultimateX = target.x;
                    p.ultimateY = target.y;
                    p.actionAge = 0;
                }
                else if (age >= FlightEnd) EndEclipse(p);
                return;
            }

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
                    state.hitStop = .04f;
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

        void AdvanceVesper(int slot,int pressed,float dt)
        {
            var p = state.players[slot];
            var opponent = state.players[1-slot];
            float old = p.actionAge;
            p.actionAge += dt;
            float duration;
            switch (p.action)
            {
                case RushAction:
                case UpSmashAction:
                case DownSmashAction:
                    AdvanceSmash(slot,p,old);
                    return;
                case SlashAction:
                    if (vesperFourHitPreview) { AdvanceKainCombo(slot,p); return; }
                    const int lastStep = 2;
                    duration = p.comboStep < lastStep ? .25f : .34f;
                    if ((pressed & Attack) != 0 && p.comboStep < lastStep &&
                        p.actionAge > .055f)
                        p.comboQueued = true;
                    if (!p.actionHit && p.actionAge >= .1f)
                    {
                        p.actionHit = true;
                        Melee(slot,BasicReach,p.comboStep < lastStep ? 7 : 11,p.comboStep < lastStep ? 3 : 5);
                    }
                    if (p.actionAge >= duration && p.comboQueued)
                    {
                        p.comboStep++;
                        p.comboQueued = p.actionHit = false;
                        p.actionAge = 0;
                        return;
                    }
                    break;
                case MarkCastAction:
                    duration = .29f;
                    if (!p.actionHit && p.actionAge >= .10f)
                    {
                        p.actionHit = true;
                        Projectile(slot,p.x+p.face*.65f,p.y,p.face*18,0,.22f,5,2,MarkBladeStyle);
                        state.shots[state.shots.Count-1].life = .42f;
                    }
                    break;
                case ShadeStepAction:
                    duration = .26f;
                    if (!p.actionHit && p.actionAge >= .08f)
                    {
                        p.actionHit = true;
                        if (opponent.stocks <= 0 || opponent.respawning || !CanShadeStep(p,opponent)) break;
                        float edge = Platforms(state.map,state.time)[0].w*.5f-.15f;
                        int direction = opponent.x >= p.x ? 1 : -1;
                        Flash(p.x,p.y,1,ShadeTrailStyle);
                        p.x = Mathf.Clamp(opponent.x+direction*.9f,-edge,edge);
                        p.face = opponent.x >= p.x ? 1 : -1;
                        Flash(p.x,p.y,1,ShadeTrailStyle);
                        Hit(slot,1-slot,14,5,p.face);
                    }
                    break;
                case CrossSealAction:
                    if (vesperFourHitPreview)
                    {
                        TickEclipse(slot,p,opponent,old);
                        return;
                    }
                    duration = .56f;
                    if (!p.actionHit && p.actionAge >= SealContact)
                    {
                        p.actionHit = true;
                        float radius = p.ultimateConnected ? 2.6f : 2.15f;
                        float distance = Vector2.Distance(new Vector2(p.ultimateX,p.ultimateY),new Vector2(opponent.x,opponent.y));
                        if (distance <= radius) Hit(slot,1-slot,p.ultimateConnected ? 40 : 32,10,p.face);
                        Flash(p.ultimateX,p.ultimateY,radius,ShadeTrailStyle);
                    }
                    break;
                default:
                    duration = .14f;
                    break;
            }
            if (p.actionAge < duration) return;
            if (p.action == SlashAction) p.attackCD = .07f;
            p.action = 0;
            p.actionAge = 0;
            p.vx *= .3f;
            ClearCombo(p);
        }
    }
}
