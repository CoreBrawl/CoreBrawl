using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float RuanDashDuration=.18f, RuanDashTravel=3.2f;
        public const float RuanTigerReach=6.5f, RuanTigerGrab=.34f, RuanTigerLock=.64f;
        public const float RuanTigerFinish=2.18f, RuanTigerEnd=2.61f, RuanTigerMiss=.87f;
        // The second four-strike flurry accelerates, then leaves a beat for the final palm thrust.
        static readonly float[] tigerClaws = { .70f, .88f, 1.05f, 1.21f, 1.46f, 1.60f, 1.74f, 1.88f };
        public static int RuanTigerClawCount => tigerClaws.Length;
        public static float RuanTigerClaw(int index) => tigerClaws[index];

        // Ruan's tiger and Taek's dragon share the grab and strike timing, with distinct anchors.
        void StartMeleeSummon(Fighter p,int action,float distance,float lift)
        {
            ClearGrabAction(p,action);
            BeginWarrior(p,action);
            p.ultimate=false;
            p.ruanLaunchTarget=-1;
            p.queuedHits=0;
            p.originX=p.x;
            p.originY=p.y;
            p.ultimateX=p.x+distance*p.face;
            // A stomp at the very edge must not drag a captive beyond the ring-out boundary.
            if (state.map==InkArenaLayout.MapId)
            {
                const float limit=InkArenaLayout.Width*.5f+3;
                p.ultimateX=Mathf.Clamp(p.ultimateX,-limit,limit);
            }
            p.ultimateY=p.y+lift;
        }

        void GrabMeleeSummon(int slot,Fighter p)
        {
            float nearest=RuanTigerReach;
            for (int i=0;i<state.players.Length;i++)
            {
                var other=state.players[i];
                if (i==slot || other.stocks<=0 || other.respawning || other.invincible>0 || other.capturedBy>=0) continue;
                float forward=(other.x-p.originX)*p.face;
                if (forward<0 || forward>nearest || Mathf.Abs(other.y-p.originY)>=1.75f) continue;
                if (other.shielding && (p.x-other.x)*other.face>=0) continue;
                p.ultimateTarget=i;
                nearest=forward;
            }
            if (p.ultimateTarget<0) return;
            var target=state.players[p.ultimateTarget];
            BindUltimateTarget(slot,p,target);
            target.grounded=false;
            target.rollAge=-1;
            target.stun=target.actionAge=0;
            target.damage+=8;
            state.hitStop=.065f;
            state.eventId++;
        }

        void AdvanceMeleeSummon(int slot,Fighter p,float old)
        {
            float age=p.actionAge;
            // Sample once at the stomp. A late arrival must not start a delayed grab.
            if (old<RuanTigerGrab && age>=RuanTigerGrab) GrabMeleeSummon(slot,p);
            if (p.ultimateTarget>=0)
            {
                var target=state.players[p.ultimateTarget];
                if (target.capturedBy!=slot) return;
                float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(RuanTigerGrab,RuanTigerLock,age));
                target.x=Mathf.Lerp(target.originX,p.ultimateX,pull);
                target.y=Mathf.Lerp(target.originY,p.ultimateY,pull);
                while (p.ultimateHits<tigerClaws.Length && age>=tigerClaws[p.ultimateHits])
                {
                    p.ultimateHits++;
                    target.damage+=3;
                    state.hitStop=p.ultimateHits%4==0 ? .045f : .025f;
                    state.eventId++;
                }
                if (age>=RuanTigerFinish)
                {
                    // Release before Hit so the normal percent-based knockback applies once.
                    target.capturedBy=-1;
                    // Keep the launched fighter visible in the cut-in without extending the grab.
                    p.ruanLaunchTarget=p.ultimateTarget;
                    Hit(slot,p.ultimateTarget,28,15.5f,p.face);
                    p.ultimateTarget=-1;
                    p.actionHit=true;
                    state.hitStop=.12f;
                }
            }
            if (age>=(p.ultimateConnected ? RuanTigerEnd : RuanTigerMiss))
            {
                p.ruanLaunchTarget=-1;
                ClearGrabAction(p,p.action);
            }
        }
    }
}
