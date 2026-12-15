using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int RuanJob=6, RuanComboAction=13, RuanStompAction=16;

        // Only the standalone lab may cast without first collecting a core.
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

        // The host and local input queues must consume the same taps during hit stop.
        public static bool IsMeleeCombo(Fighter p) =>
            p.job==RuanJob && p.action==RuanComboAction || p.job==TaekJob && p.action==TaekThrustAction;

        void BufferMeleeCombos(Controls[] inputs,float dt)
        {
            for (int i=0;i<state.players.Length;i++)
            {
                var p=state.players[i];
                if (p.job!=RuanJob && p.job!=TaekJob) continue;
                if (IsMeleeCombo(p))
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
                Melee(slot,strike.reach,strike.damage,strike.force);
                if (p.ruanContactAge>0) state.hitStop=strike.pause;
            }
            if (p.actionAge>=strike.duration) FinishMeleeStep(p);
        }

        static void BeginMeleeCombo(Fighter p,int action)
        {
            int step=p.comboWindow>0 ? Mathf.Min(4,p.comboStep+1) : 1;
            BeginWarrior(p,action);
            p.comboStep=step;
            p.queuedHits=0;
        }

        static void FinishMeleeStep(Fighter p)
        {
            p.actionAge=0;
            if (p.comboStep<4 && p.queuedHits>0)
            {
                p.queuedHits--;
                p.comboStep++;
                p.ruanContactAge=0;
                p.actionHit=false;
                return;
            }
            p.action=0;
            if (p.comboStep<4) p.comboWindow=.24f;
            else ClearCombo(p);
        }

        static void RecordMeleeContact(Fighter p,float x,float y)
        {
            // A single trail should reach the farthest fighter hit, regardless of slot order.
            float origin=p.action==RuanComboAction || p.action==TaekThrustAction ? p.x : p.originX;
            if (p.ruanContactAge>0 && Mathf.Abs(p.ruanContactX-origin)>=Mathf.Abs(x-origin)) return;
            p.ruanContactX=x;
            p.ruanContactY=y;
            p.ruanContactAge=p.actionAge;
        }

        bool TryStartMelee(Fighter p,int pressed)
        {
            bool taek=p.job==TaekJob;
            if ((pressed & Ultimate)!=0 && p.grounded && (p.ultimate || (taek ? taekComboLab : ruanComboLab)))
            {
                if (taek) StartMeleeSummon(p,TaekDragonAction,4.5f,1.5f);
                else StartMeleeSummon(p,RuanStompAction,4,1.35f);
                return true;
            }
            if (TryStartMeleeSmash(p,pressed)) return true;
            if ((pressed & Attack)==0 || p.attackCD>0) return false;
            BeginMeleeCombo(p,taek ? TaekThrustAction : RuanComboAction);
            return true;
        }

        static void AdvanceMeleeDash(Fighter p,float old)
        {
            if (old==0) { p.originX=p.x; p.originY=p.y; }
            p.vx=0;
            p.x=p.originX+p.face*Mathf.SmoothStep(0,RuanDashTravel,p.actionAge/RuanDashDuration);
            if (p.actionAge>=RuanDashDuration) { p.action=0; p.actionAge=0; }
        }

        void AdvanceMelee(int slot,Fighter p,float dt)
        {
            float old=p.actionAge;
            p.actionAge+=dt;
            switch (p.action)
            {
                case DodgeAction:
                    AdvanceMeleeDash(p,old);
                    break;
                case RuanStompAction:
                case TaekDragonAction:
                    AdvanceMeleeSummon(slot,p,old);
                    break;
                case RushAction:
                case UpSmashAction:
                case DownSmashAction:
                    AdvanceMeleeSmash(slot,p,old);
                    break;
                case RuanComboAction:
                    AdvanceRuanCombo(slot,p);
                    break;
                case TaekThrustAction:
                    AdvanceTaekCombo(slot,p);
                    break;
            }
        }
    }
}
