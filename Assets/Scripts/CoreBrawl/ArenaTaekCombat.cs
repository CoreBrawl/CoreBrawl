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

        bool TryStartTaek(Fighter fighter,int pressed)
        {
            if ((pressed & Ultimate) != 0 && fighter.ultimate && fighter.grounded)
            {
                BeginWarrior(fighter,TaekOverheadAction);
                fighter.ultimate = false;
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0 && fighter.specialCD <= 0 && fighter.grounded)
            {
                BeginWarrior(fighter,TaekSweepAction);
                fighter.specialCD = 2.8f;
                return true;
            }
            if ((pressed & Attack) == 0 || fighter.attackCD > 0) return false;
            BeginWarrior(fighter,TaekThrustAction);
            fighter.comboStep = 1;
            return true;
        }

        void AdvanceTaek(int slot,int pressed,float dt)
        {
            var fighter = state.players[slot];
            fighter.actionAge += dt;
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
