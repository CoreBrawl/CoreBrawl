using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const int OrinJob = 5, ArcSparkAction = 10, GravityWellAction = 12;
        public const float OrinDashDuration = .15f;
        public bool unlimitedOrinUltimate;

        bool TryStartOrin(Fighter p,int pressed)
        {
            if ((pressed & Ultimate) != 0 && (p.ultimate || unlimitedOrinUltimate))
            {
                p.ultimate = false;
                StartOrinWell(p);
                return true;
            }
            if ((pressed & (Special | UpSmash | DownSmash)) != 0 && p.specialCD <= 0)
            {
                int action = (pressed & DownSmash) != 0 ? DownSmashAction :
                    (pressed & UpSmash) != 0 ? UpSmashAction : RushAction;
                if (action != UpSmashAction || !p.recoveryUsed)
                {
                    StartKain(p,action);
                    if (p.diving) p.vy = 0;
                }
                return true;
            }
            if ((pressed & Attack) == 0 || p.attackCD > 0) return false;
            int step = p.comboWindow > 0 ? Mathf.Min(4,p.comboStep+1) : 1;
            BeginWarrior(p,ArcSparkAction);
            p.comboStep = step;
            p.queuedHits = 0;
            return true;
        }

        void AdvanceOrin(int slot,float dt)
        {
            var p = state.players[slot];
            float old = p.actionAge;
            p.actionAge += dt;
            switch (p.action)
            {
                case RushAction:
                case UpSmashAction:
                case DownSmashAction:
                    AdvanceOrinSmash(slot,p,old);
                    break;
                case ArcSparkAction:
                    AdvanceOrinCombo(slot,p);
                    break;
                case GravityWellAction:
                    AdvanceOrinWell(slot,p,dt);
                    break;
                case DodgeAction:
                    if (p.actionAge < OrinDashDuration) return;
                    p.action = 0;
                    p.actionAge = 0;
                    p.vx *= .3f;
                    break;
            }
        }

        Fighter OrinAim(Fighter caster,float reach,float height)
        {
            Fighter nearest = null;
            foreach (var other in state.players)
            {
                if (other == caster || other.stocks <= 0 || other.respawning || other.capturedBy >= 0) continue;
                float forward = (other.x-caster.x)*caster.face;
                if (forward < 0 || forward > reach || Mathf.Abs(other.y-caster.y) > height) continue;
                nearest = other;
                reach = forward;
            }
            return nearest;
        }

        static bool OrinCanHit(Fighter target) =>
            target.stocks > 0 && !target.respawning && target.invincible <= 0 && target.capturedBy < 0;
    }
}
