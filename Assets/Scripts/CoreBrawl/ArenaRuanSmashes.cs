using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float RuanSideContact=.15f, RuanUpContact=.10f, RuanDownContact=.16f;
        public const float RuanSideDuration=.46f, RuanUpDuration=.54f, RuanDownDuration=.53f;
        public const float RuanSideReach=5.8f, RuanUpReach=3.25f, RuanDownRadius=5.2f;
        const float kickStart=.06f, kickEnd=.30f, kickTravel=3.6f;

        void AdvanceRuanSmash(int slot,Fighter p,float old)
        {
            float age=p.actionAge;
            if (p.action==RushAction)
            {
                if (old<kickStart && age>=kickStart && p.grounded) p.vy=3;
                // Sample the kick from its launch point so the travel is independent of the lab speed.
                float progress=Mathf.InverseLerp(kickStart,kickEnd,age);
                p.x=p.originX+p.face*Mathf.SmoothStep(0,kickTravel,progress);
                if (!p.actionHit && age>=RuanSideContact && old<kickEnd)
                    HitRuanSmash(slot,p,22,11.5f);
                if (age<RuanSideDuration) return;
            }
            else if (p.action==UpSmashAction)
            {
                if (old<RuanUpContact && age>=RuanUpContact)
                {
                    p.originY=p.y;
                    p.vy=14.7f;
                }
                p.vx=age>=RuanUpContact && age<.44f ? p.face*3.5f : 0;
                if (!p.actionHit && age>=RuanUpContact && age<=.44f)
                    HitRuanSmash(slot,p,20,12);
                if (age<RuanUpDuration) return;
            }
            else
            {
                // A diving punch waits for ApplyGravity to find the actual landing surface.
                if (p.diving)
                {
                    if (age>=RuanDownContact) { p.actionAge=RuanDownContact; p.vy=-22; }
                    return;
                }
                if (old<RuanDownContact && age>=RuanDownContact) LandRuanSmash(slot,p);
                if (age<RuanDownDuration) return;
            }
            p.action=0;
            p.actionAge=0;
        }

        void LandRuanSmash(int slot,Fighter p)
        {
            p.diving=false;
            p.actionAge=Mathf.Max(p.actionAge,RuanDownContact);
            p.originX=p.x;
            p.originY=p.y;
            HitRuanSmash(slot,p,24,12.5f);
        }

        static bool InRuanSmash(Fighter p,float x,float y)
        {
            float forward=(x-p.originX)*p.face;
            if (p.action==RushAction)
            {
                // Sweep from the starting stance to the leading foot, including close opponents.
                float toe=(p.x-p.originX)*p.face+RuanSideReach-kickTravel;
                return forward>=0 && forward<=toe && Mathf.Abs(y-p.y)<MeleeHeight;
            }
            if (p.action==UpSmashAction)
                return forward>=-1.1f && forward<=RuanUpReach && y>=p.originY-.55f && y<=p.y+1.65f;
            return Mathf.Abs(forward)<=RuanDownRadius && y>=p.originY-.5f && y<=p.originY+1.25f;
        }

        void HitRuanSmash(int slot,Fighter p,float damage,float force)
        {
            for (int i=0;i<state.players.Length;i++)
            {
                var target=state.players[i];
                if (i==slot || target.stocks<=0 || target.respawning || target.invincible>0 ||
                    target.capturedBy>=0 || !InRuanSmash(p,target.x,target.y)) continue;
                p.actionHit=true;
                float before=target.damage;
                int direction=p.action==DownSmashAction ? (target.x<p.x ? -1 : 1) : p.face;
                Hit(slot,i,damage,force,direction);
                if (target.damage==before) continue;
                if (p.action==UpSmashAction)
                {
                    target.vy=7+Mathf.Abs(target.vx);
                    target.vx*=.22f;
                }
                state.hitStop=p.action==DownSmashAction ? .085f : .065f;
            }
            if (state.coreHP>0 && InRuanSmash(p,state.coreX,state.coreY))
            {
                p.actionHit=true;
                CoreHit(slot,damage,p.action==UpSmashAction ? Vector2.up :
                    new Vector2(state.coreX-p.originX,.2f));
            }
        }
    }
}
