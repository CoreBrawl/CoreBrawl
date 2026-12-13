using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int RuanJob = 6, RuanSwingStyle = 11, RuanImpactStyle = 12;
        public const int RuanComboAction = 13, RuanGuardAction = 14, RuanCounterAction = 15, RuanStompAction = 16;
        public const float RuanCounterOpen = .06f, RuanCounterClose = .24f, RuanStompContact = .31f;
        public const float RuanStompRange = 3.6f;
        const float CounterRange = 2.8f, CounterHeight = 1.5f;

        // Only the standalone lab opts in. Normal matches keep the three-hit chain.
        public bool ruanComboLab;
        static readonly (float contact, float duration, float reach, float damage, float force, float pause)[] ruanStrikes =
        {
            (.08f, .20f, 3.20f,  5, 2,   .025f), // Jab
            (.09f, .22f, 3.50f,  7, 2.2f,.033f), // Elbow
            (.12f, .26f, 3.95f,  9, 2.5f,.043f), // Roundhouse
            (.14f, .36f, 4.40f, 15, 9,   .075f)  // Twin palms
        };

        public static float RuanComboContact(int step) => ruanStrikes[Mathf.Clamp(step,1,4)-1].contact;
        public static float RuanComboDuration(int step) => ruanStrikes[Mathf.Clamp(step,1,4)-1].duration;
        public static float RuanComboReach(int step) => ruanStrikes[Mathf.Clamp(step,1,4)-1].reach;

        void BufferRuanCombo(Controls[] inputs,float dt)
        {
            for (int i=0;i<state.players.Length;i++)
            {
                var p=state.players[i];
                if (p.job!=RuanJob) continue;
                if (p.action==RuanComboAction)
                {
                    int attack=i<inputs.Length ? inputs[i].buttons & Attack : 0;
                    if (attack!=0 && (p.previous & Attack)==0)
                        p.queuedHits=Mathf.Min(4-p.comboStep,p.queuedHits+1);
                    // MoveTrainingFighter is skipped during hit stop. Consume each tap just once.
                    if (state.hitStop>0) p.previous=(p.previous & ~Attack) | attack;
                }
                else if (p.action==0 && state.hitStop<=0 && p.comboWindow>0)
                {
                    p.comboWindow=Mathf.Max(0,p.comboWindow-dt);
                    if (p.comboWindow==0) ClearCombo(p);
                }
            }
        }

        void AdvanceRuanCombo(int slot,Fighter p)
        {
            var strike=ruanStrikes[p.comboStep-1];
            if (!p.actionHit && p.actionAge>=strike.contact)
            {
                p.actionHit=true;
                int before=state.eventId;
                Melee(slot,strike.reach,strike.damage,strike.force);
                if (state.eventId!=before) state.hitStop=strike.pause;
            }
            if (p.actionAge<strike.duration) return;
            p.actionAge=0;
            if (p.comboStep<4 && p.queuedHits>0)
            {
                p.queuedHits--;
                p.comboStep++;
                p.actionHit=false;
                return;
            }
            p.action=0;
            if (p.comboStep<4) p.comboWindow=.24f;
            else ClearCombo(p);
        }

        bool TryStartRuan(int slot,int pressed)
        {
            var p = state.players[slot];
            if (ruanComboLab)
            {
                if ((pressed & Ultimate)!=0 && p.grounded)
                {
                    StartRuanTiger(p);
                    return true;
                }
                if ((pressed & (Special | UpSmash | DownSmash))!=0)
                {
                    int action=(pressed & DownSmash)!=0 ? DownSmashAction :
                        (pressed & UpSmash)!=0 ? UpSmashAction : RushAction;
                    if (p.specialCD<=0 && (action!=UpSmashAction || !p.recoveryUsed))
                    {
                        StartKain(p,action);
                        p.originX=p.x;
                        p.originY=p.y;
                        if (p.diving || action==UpSmashAction) p.vy=0;
                    }
                    return true;
                }
                if ((pressed & Attack)==0 || p.attackCD>0) return false;
                int step=p.comboWindow>0 ? Mathf.Min(4,p.comboStep+1) : 1;
                BeginWarrior(p,RuanComboAction);
                p.comboStep=step;
                p.queuedHits=0;
                return true;
            }
            if ((pressed & Ultimate) != 0 && p.ultimate && p.grounded)
            {
                BeginWarrior(p,RuanStompAction);
                p.ultimate = false;
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0 && p.specialCD <= 0)
            {
                BeginWarrior(p,RuanGuardAction);
                p.specialCD = 3.2f;
                return true;
            }
            if ((pressed & Attack) == 0 || p.attackCD > 0) return false;
            BeginWarrior(p,RuanComboAction);
            p.comboStep = 1;
            return true;
        }

        bool TryRuanCounter(int owner,Fighter defender)
        {
            if (defender.action != RuanGuardAction || defender.actionAge < RuanCounterOpen
                || defender.actionAge >= RuanCounterClose) return false;
            var attacker = state.players[owner];
            float distance = (attacker.x-defender.x)*defender.face;
            if (distance < 0 || distance > CounterRange || Mathf.Abs(attacker.y-defender.y) >= CounterHeight) return false;
            BeginWarrior(defender,RuanCounterAction);
            defender.ultimateTarget = owner;
            defender.invincible = .23f;
            Flash(defender.x,defender.y,1.1f,RuanImpactStyle);
            return true;
        }

        void AdvanceRuan(int slot,int pressed,float dt)
        {
            var p = state.players[slot];
            float old=p.actionAge;
            p.actionAge += dt;
            float duration;
            switch (p.action)
            {
                case DodgeAction when ruanComboLab:
                    if (old==0) { p.originX=p.x; p.originY=p.y; }
                    p.vx=0;
                    p.x=p.originX+p.face*Mathf.SmoothStep(0,RuanDashTravel,p.actionAge/RuanDashDuration);
                    duration=RuanDashDuration;
                    break;
                case RuanStompAction when ruanComboLab:
                    AdvanceRuanTiger(slot,p,old);
                    return;
                case RushAction when ruanComboLab:
                case UpSmashAction when ruanComboLab:
                case DownSmashAction when ruanComboLab:
                    AdvanceRuanSmash(slot,p,old);
                    return;
                case RuanComboAction:
                    if (ruanComboLab) { AdvanceRuanCombo(slot,p); return; }
                    duration = p.comboStep == 3 ? .38f : .23f;
                    if ((pressed & Attack) != 0 && p.comboStep < 3 && p.actionAge > .045f)
                        p.comboQueued = true;
                    if (!p.actionHit && p.actionAge >= (p.comboStep == 3 ? .14f : .095f))
                    {
                        p.actionHit = true;
                        float damage = p.comboStep == 3 ? 13 : p.comboStep == 2 ? 8 : 6;
                        Melee(slot,p.comboStep == 3 ? 2f : 1.65f,damage,p.comboStep == 3 ? 7 : 3);
                    }
                    if (p.actionAge >= duration && p.comboQueued)
                    {
                        p.comboStep++;
                        p.comboQueued = p.actionHit = false;
                        p.actionAge = 0;
                        return;
                    }
                    break;
                case RuanGuardAction:
                    duration = .52f;
                    break;
                case RuanCounterAction:
                    duration = .33f;
                    if (!p.actionHit && p.actionAge >= .11f)
                    {
                        p.actionHit = true;
                        var opponent = state.players[p.ultimateTarget];
                        float forward = (opponent.x-p.x)*p.face;
                        if (forward >= -.2f && forward < CounterRange+.3f && Mathf.Abs(opponent.y-p.y) < CounterHeight)
                            Hit(slot,p.ultimateTarget,20,8,p.face);
                        Flash(p.x+p.face*.9f,p.y,1.25f,RuanImpactStyle);
                    }
                    break;
                case RuanStompAction:
                    duration = .64f;
                    if (!p.actionHit && p.actionAge >= RuanStompContact)
                    {
                        p.actionHit = true;
                        for (int i=0;i<state.players.Length;i++)
                        {
                            if (i == slot) continue;
                            var other = state.players[i];
                            // The shockwave hugs the surface and can be jumped over.
                            if (Mathf.Abs(other.x-p.x) < RuanStompRange && Mathf.Abs(other.y-p.y) < .9f)
                                Hit(slot,i,36,11,other.x < p.x ? -1 : 1);
                        }
                        if (state.coreHP > 0 && Mathf.Abs(state.coreX-p.x) < RuanStompRange && Mathf.Abs(state.coreY-p.y) < .9f)
                            CoreHit(slot,36,Vector2.up);
                        Flash(p.x,p.y-.4f,RuanStompRange,RuanImpactStyle);
                    }
                    break;
                default:
                    duration = .15f;
                    break;
            }
            if (p.actionAge < duration) return;
            if (p.action == RuanComboAction) p.attackCD = .08f;
            p.action = 0;
            p.actionAge = 0;
            p.vx *= .3f;
            ClearCombo(p);
        }
    }
}
