using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float RuanSideContact=.15f, RuanUpContact=.10f, RuanDownContact=.16f;
        public const float RuanSideDuration=.46f, RuanUpDuration=.54f, RuanDownDuration=.53f;
        public const float RuanSideReach=5.8f, RuanUpReach=3.25f, RuanDownRadius=5.2f;
        const float kickStart=.06f, kickEnd=.30f, kickTravel=3.6f;

        // Ruan and Taek use the same single-contact, recovery and landing rules.
        bool TryStartMeleeSmash(Fighter p,int pressed)
        {
            if ((pressed & (Special | UpSmash | DownSmash))==0) return false;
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

        void AdvanceMeleeSmash(int slot,Fighter p,float old)
        {
            float age=p.actionAge;
            bool taek=p.job==TaekJob;
            if (p.action==RushAction)
            {
                float start=taek ? TaekSideStart : kickStart;
                float end=taek ? TaekSideEnd : kickEnd;
                if (!taek && old<start && age>=start && p.grounded) p.vy=3;
                // Sample from the launch point so the travel is independent of lab speed.
                float progress=Mathf.InverseLerp(start,end,age);
                p.x=p.originX+p.face*Mathf.SmoothStep(0,taek ? TaekSideTravel : kickTravel,progress);
                if (!p.actionHit && age>=(taek ? TaekSideContact : RuanSideContact) && old<end)
                    HitMeleeSmash(slot,p,22,11.5f);
                if (age<(taek ? TaekSideDuration : RuanSideDuration)) return;
            }
            else if (p.action==UpSmashAction)
            {
                float lift=taek ? TaekUpContact : RuanUpContact;
                if (old<lift && age>=lift)
                {
                    p.originY=p.y;
                    p.vy=taek ? 15 : 14.7f;
                }
                p.vx=age>=lift && age<.44f ? p.face*3.5f : 0;
                if (!p.actionHit && age>=lift && age<=.44f)
                    HitMeleeSmash(slot,p,20,12);
                if (age<(taek ? TaekUpDuration : RuanUpDuration)) return;
            }
            else
            {
                // A plunge waits for ApplyGravity to find the actual landing surface.
                float impact=taek ? TaekDownContact : RuanDownContact;
                if (p.diving)
                {
                    if (age>=impact) { p.actionAge=impact; p.vy=-22; }
                    return;
                }
                if (old<impact && age>=impact) LandMeleeSmash(slot,p);
                if (age<(taek ? TaekDownDuration : RuanDownDuration)) return;
            }
            p.action=0;
            p.actionAge=0;
        }

        void LandMeleeSmash(int slot,Fighter p)
        {
            p.diving=false;
            p.actionAge=Mathf.Max(p.actionAge,p.job==TaekJob ? TaekDownContact : RuanDownContact);
            p.originX=p.x;
            p.originY=p.y;
            HitMeleeSmash(slot,p,24,12.5f);
        }

        static bool InMeleeSmash(Fighter p,float x,float y)
        {
            float forward=(x-p.originX)*p.face;
            bool taek=p.job==TaekJob;
            if (p.action==RushAction)
            {
                // Sweep the entire path from the starting stance to the leading foot or staff tip.
                float extension=taek ? TaekSideReach-TaekSideTravel : RuanSideReach-kickTravel;
                float tip=(p.x-p.originX)*p.face+extension;
                return forward>=0 && forward<=tip && Mathf.Abs(y-p.y)<MeleeHeight;
            }
            if (p.action==UpSmashAction)
                return forward>=-1.1f && forward<=(taek ? TaekUpReach : RuanUpReach) && y>=p.originY-.55f && y<=p.y+1.65f;
            return Mathf.Abs(forward)<=(taek ? TaekDownRadius : RuanDownRadius) && y>=p.originY-.5f && y<=p.originY+1.25f;
        }

        void HitMeleeSmash(int slot,Fighter p,float damage,float force)
        {
            for (int i=0;i<state.players.Length;i++)
            {
                var target=state.players[i];
                if (i==slot || target.stocks<=0 || target.respawning || target.invincible>0 ||
                    target.capturedBy>=0 || !InMeleeSmash(p,target.x,target.y)) continue;
                p.actionHit=true;
                float before=target.damage;
                int direction=p.action==DownSmashAction ? (target.x<p.x ? -1 : 1) : p.face;
                Hit(slot,i,damage,force,direction);
                if (target.damage==before) continue;
                if (p.action==UpSmashAction && !IsCastingUltimate(target))
                {
                    target.vy=7+Mathf.Abs(target.vx);
                    target.vx*=.22f;
                }
                state.hitStop=p.action==DownSmashAction ? .085f : .065f;
            }
            if (state.coreHP>0 && InMeleeSmash(p,state.coreX,state.coreY))
            {
                p.actionHit=true;
                CoreHit(slot,damage,p.action==UpSmashAction ? Vector2.up :
                    new Vector2(state.coreX-p.originX,.2f));
            }
        }
    }
}
