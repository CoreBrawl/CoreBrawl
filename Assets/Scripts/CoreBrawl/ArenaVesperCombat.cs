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
                    { p.vy = 11.8f; p.jumps++; p.grounded = false; }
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
            bool wasGrounded = p.grounded;
            ApplyGravity(p,dt);
            if (vesperFourHitPreview && p.job == VesperJob && p.grounded)
            {
                if (p.action != UpSmashAction) p.recoveryUsed = false;
                if (p.diving) { p.diving = false; p.actionAge = KainContact(6); }
            }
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
