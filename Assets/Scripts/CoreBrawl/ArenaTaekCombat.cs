using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int TaekJob = 7;
        public const int TaekThrustAction = 17, TaekDragonAction = 20;
        // Only the standalone lab may cast without collecting a core.
        public bool taekComboLab;
        public const float TaekSideContact = .13f, TaekUpContact = .10f, TaekDownContact = .16f;
        public const float TaekSideDuration = .44f, TaekUpDuration = .54f, TaekDownDuration = .53f;
        public const float TaekSideReach = 6.6f, TaekUpReach = 3.45f, TaekDownRadius = 5.2f;
        public const float TaekSideStart = .05f, TaekSideEnd = .26f, TaekSideTravel = 3.8f;

        // Both summons share one combat clock for their grab, strikes and launch.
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

        internal static bool InTaekComboRange(Fighter p,float x,float y,float radius=0)
        {
            if (p.comboStep < 1 || p.comboStep > taekStrikes.Length) return false;
            var strike = taekStrikes[p.comboStep-1];
            float forward = (x-p.x)*p.face;
            float height = y-p.y;
            return forward >= -.14f-radius && forward <= strike.reach+radius &&
                   height >= strike.bottom-radius && height <= strike.top+radius;
        }

        void AdvanceTaekCombo(int slot,Fighter fighter)
        {
            var strike = taekStrikes[fighter.comboStep-1];
            if (!fighter.actionHit && fighter.actionAge >= strike.contact)
            {
                fighter.actionHit = true;
                for (int victim = 0; victim < state.players.Length; victim++)
                {
                    var target = state.players[victim];
                    if (victim != slot && InTaekComboRange(fighter,target.x,target.y))
                        Hit(slot,victim,strike.damage,strike.force,fighter.face);
                }
                // Let the leading edge of the floating core touch the staff.
                if (state.coreHP > 0 && InTaekComboRange(fighter,state.coreX,state.coreY,.3f))
                    CoreHit(slot,strike.damage,new Vector2(fighter.face,.15f));
                if (fighter.ruanContactAge > 0) state.hitStop = strike.pause;
            }
            if (fighter.actionAge >= strike.duration) FinishMeleeStep(fighter);
        }
    }
}
