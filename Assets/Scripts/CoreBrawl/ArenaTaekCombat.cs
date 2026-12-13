using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int TaekJob = 7;
        public const int TaekThrustAction = 17, TaekSweepAction = 18, TaekOverheadAction = 19;
        public const float TaekSweepContact = .22f, TaekOverheadContact = .39f;
        public const float TaekSweepReach = 3.25f, TaekOverheadReach = 3.1f;

        public static float TaekThrustContact(int step) => step == 1 ? .14f : .19f;
        public static float TaekThrustReach(int step) => step == 1 ? 2.65f : 3.15f;

        // Main matches keep the two thrusts and low sweep until the lab moves are approved.
        public bool taekComboLab;
        public const float TaekSideContact = .13f, TaekUpContact = .10f, TaekDownContact = .16f;
        public const float TaekSideDuration = .44f, TaekUpDuration = .54f, TaekDownDuration = .53f;
        public const float TaekSideReach = 6.6f, TaekUpReach = 3.45f, TaekDownRadius = 5.2f;
        public const float TaekSideStart = .05f, TaekSideEnd = .26f, TaekSideTravel = 3.8f;

        // The lab shares Ruan's clock so the dragon, grab and hit pauses stay in sync.
        public const int TaekDragonAction = 20;
        public const float TaekDashDuration = RuanDashDuration, TaekDashTravel = RuanDashTravel;
        public const float TaekDragonReach = RuanTigerReach, TaekDragonGrab = RuanTigerGrab, TaekDragonLock = RuanTigerLock;
        public const float TaekDragonFinish = RuanTigerFinish, TaekDragonEnd = RuanTigerEnd, TaekDragonMiss = RuanTigerMiss;
        public static int TaekDragonHitCount => RuanTigerClawCount;
        public static float TaekDragonHit(int index) => RuanTigerClaw(index);

        static readonly (float contact, float duration, float reach, float bottom, float top,
            float damage, float force, float pause)[] taekStrikes =
        {
            (.09f, .22f, 3.60f, -.90f, 1.05f,  6,  2,   .03f), // Thrust
            (.10f, .24f, 3.95f, -.90f,  .62f,  7,  2.2f,.04f), // Low sweep
            (.13f, .28f, 4.35f,-1.05f, 1.75f,  9,  2.5f,.05f), // Wheel strike
            (.16f, .38f, 4.85f, -.95f, 1.95f, 15, 10,   .08f)  // Breaker
        };

        public static float TaekComboContact(int step) => taekStrikes[Mathf.Clamp(step,1,4)-1].contact;
        public static float TaekComboDuration(int step) => taekStrikes[Mathf.Clamp(step,1,4)-1].duration;
        public static float TaekComboReach(int step) => taekStrikes[Mathf.Clamp(step,1,4)-1].reach;

        bool IsTaekLab(Fighter p) => training && taekComboLab && p.job == TaekJob;
        bool IsTaekLabStrike(Fighter p) => IsTaekLab(p) &&
            p.action is TaekThrustAction or RushAction or UpSmashAction or DownSmashAction;

        void AdvanceTaekCombo(int slot,Fighter fighter)
        {
            var strike = taekStrikes[fighter.comboStep-1];
            if (!fighter.actionHit && fighter.actionAge >= strike.contact)
            {
                TaekStrike(slot,strike.reach,strike.bottom,strike.top,strike.damage,strike.force);
                if (fighter.ruanContactAge > 0) state.hitStop = strike.pause;
            }
            if (fighter.actionAge >= strike.duration) FinishMeleeStep(fighter);
        }

        bool TryStartTaek(Fighter fighter,int pressed)
        {
            bool lab = IsTaekLab(fighter);
            if ((pressed & Ultimate) != 0 && fighter.grounded && (fighter.ultimate || lab))
            {
                if (lab) StartMeleeSummon(fighter,TaekDragonAction,4.5f,1.5f);
                else
                {
                    BeginWarrior(fighter,TaekOverheadAction);
                    fighter.ultimate = false;
                }
                return true;
            }
            if (lab && TryStartMeleeSmash(fighter,pressed)) return true;
            if ((pressed & (Special | UpSmash | DownSmash)) != 0 && fighter.specialCD <= 0 && fighter.grounded)
            {
                BeginWarrior(fighter,TaekSweepAction);
                fighter.specialCD = 2.8f;
                return true;
            }
            if ((pressed & Attack) == 0 || fighter.attackCD > 0) return false;
            if (lab) BeginMeleeCombo(fighter,TaekThrustAction);
            else
            {
                BeginWarrior(fighter,TaekThrustAction);
                fighter.comboStep = 1;
            }
            return true;
        }

        void AdvanceTaek(int slot,int pressed,float dt)
        {
            var fighter = state.players[slot];
            float old = fighter.actionAge;
            fighter.actionAge += dt;
            if (IsTaekLab(fighter))
            {
                if (fighter.action == DodgeAction) AdvanceMeleeDash(fighter,old);
                else if (fighter.action == TaekDragonAction) AdvanceMeleeSummon(slot,fighter,old);
                else if (fighter.action == TaekThrustAction) AdvanceTaekCombo(slot,fighter);
                else AdvanceMeleeSmash(slot,fighter,old);
                return;
            }
            float duration;
            switch (fighter.action)
            {
                case TaekThrustAction:
                    bool first = fighter.comboStep == 1;
                    duration = first ? .28f : .41f;
                    if (first && fighter.actionAge > dt && (pressed & Attack) != 0) fighter.comboQueued = true;
                    if (!fighter.actionHit && fighter.actionAge >= TaekThrustContact(fighter.comboStep))
                        TaekStrike(slot,TaekThrustReach(fighter.comboStep),-.9f,1.05f,first ? 7 : 12,first ? 3 : 6);
                    if (fighter.actionAge >= duration && fighter.comboQueued)
                    {
                        BeginWarrior(fighter,TaekThrustAction);
                        fighter.comboStep = 2;
                        return;
                    }
                    break;
                case TaekSweepAction:
                    duration = .52f;
                    if (fighter.grounded && !fighter.actionHit && fighter.actionAge >= TaekSweepContact)
                        TaekStrike(slot,TaekSweepReach,-.45f,.62f,16,5);
                    break;
                case TaekOverheadAction:
                    duration = .78f;
                    if (fighter.grounded && !fighter.actionHit && fighter.actionAge >= TaekOverheadContact)
                        TaekStrike(slot,TaekOverheadReach,-.55f,1.95f,34,10);
                    break;
                default:
                    duration = .15f;
                    break;
            }

            if (fighter.actionAge < duration) return;
            if (fighter.action == TaekThrustAction) fighter.attackCD = .1f;
            fighter.action = 0;
            fighter.actionAge = 0;
            fighter.vx *= .3f;
            ClearCombo(fighter);
        }

        void TaekStrike(int slot,float reach,float bottom,float top,float damage,float force)
        {
            var fighter = state.players[slot];
            fighter.actionHit = true;
            for (int victim = 0; victim < state.players.Length; victim++)
            {
                if (victim == slot) continue;
                var target = state.players[victim];
                if (TaekRange(fighter,target.x,target.y,reach,bottom,top))
                    Hit(slot,victim,damage,force,fighter.face);
            }
            if (state.coreHP > 0 && TaekRange(fighter,state.coreX,state.coreY,reach,bottom,top))
                CoreHit(slot,damage,new Vector2(fighter.face,.15f));
        }

        static bool TaekRange(Fighter fighter,float x,float y,float reach,float bottom,float top)
        {
            float forward = (x-fighter.x)*fighter.face;
            float height = y-fighter.y;
            return forward >= -.14f && forward <= reach && height >= bottom && height <= top;
        }
    }
}
