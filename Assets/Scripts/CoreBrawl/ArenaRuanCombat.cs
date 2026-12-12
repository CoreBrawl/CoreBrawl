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

        bool TryStartRuan(int slot,int pressed)
        {
            var p = state.players[slot];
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
            p.actionAge += dt;
            float duration;
            switch (p.action)
            {
                case RuanComboAction:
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
