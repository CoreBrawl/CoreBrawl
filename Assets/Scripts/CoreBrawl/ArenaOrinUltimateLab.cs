using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float OrinWellOpen = .18f, OrinWellRadius = 3.25f, OrinWellLock = .76f;
        public const float OrinGrabStart = .42f, OrinMissEnd = 1.02f;
        public const float OrinWellFinish = 2.56f, OrinWellEnd = 3.30f;
        static readonly float[] orinPulses = { 1.06f, 1.39f, 1.68f, 1.92f };
        public static float OrinWellPulse(int index) => orinPulses[index];

        // A canceled cast must not detach a target subsequently grabbed by someone else.
        void CheckUltimateGrabs(bool cancel=false)
        {
            for (int i=0; i<state.players.Length; i++)
            {
                var p = state.players[i];
                if (p.ultimateTarget<0)
                {
                    // A reset or interruption may also happen during wind-up or after launch.
                    if (p.job==TaekJob && (p.action==TaekDragonAction || p.ruanLaunchTarget>=0) &&
                        (cancel || p.action!=TaekDragonAction || p.stun>0 || p.stocks<=0 || p.respawning))
                    {
                        p.ruanLaunchTarget=-1;
                        ClearGrabAction(p,TaekDragonAction);
                    }
                    continue;
                }
                int action;
                if (p.job==OrinJob) action=GravityWellAction;
                else if (p.job==RuanJob) action=RuanStompAction;
                else if (p.job==TaekJob) action=TaekDragonAction;
                else continue;
                if (p.ultimateTarget>=state.players.Length) { ClearGrabAction(p,action); continue; }
                var target = state.players[p.ultimateTarget];
                if (!cancel && p.stocks>0 && !p.respawning && p.action==action &&
                    p.ultimateConnected && p.stun<=0 && target.capturedBy==i && target.stocks>0 && !target.respawning) continue;
                if (target.capturedBy==i) target.capturedBy=-1;
                ClearGrabAction(p,action);
            }
        }

        static void ClearGrabAction(Fighter p,int action)
        {
            if (p.action==action) { p.action=0; p.actionAge=0; }
            p.ultimateTarget = -1;
            p.ultimateConnected = false;
            p.ultimateHits = 0;
        }

        void StartOrinWell(Fighter p)
        {
            ClearGrabAction(p,GravityWellAction);
            BeginWarrior(p,GravityWellAction);
            p.queuedHits = 0;
            p.originX = p.x;
            p.originY = p.y;
            var target = OrinAim(p,6+OrinWellRadius,OrinWellRadius);
            float reach = target != null ? Mathf.Clamp((target.x-p.x)*p.face,4,6) : 5;
            float edge = Platforms(state.map,state.time)[0].w*.5f-.65f;
            p.ultimateX = Mathf.Clamp(p.x+p.face*reach,-edge,edge);
            p.ultimateY = Mathf.Clamp((target?.y ?? p.y)+1.45f,.1f,2.2f);
        }

        void TryOrinGrab(int slot,Fighter p,float dt)
        {
            float age = p.actionAge;
            if (age<OrinWellOpen || age>OrinWellLock) return;
            float radius = OrinWellRadius*Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinWellOpen,.72f,age));
            var center = new Vector2(p.ultimateX,p.ultimateY);
            float distance = radius+.85f;
            int contact = -1;
            for (int i=0;i<state.players.Length;i++)
            {
                var other = state.players[i];
                if (i==slot || !OrinCanHit(other) || (other.x-p.originX)*p.face<=0 ||
                    (other.shielding && (p.x-other.x)*other.face>=0)) continue;
                float gap = Vector2.Distance(center,new Vector2(other.x,other.y+.12f));
                if (gap >= distance) continue;
                contact = i;
                distance = gap;
            }
            if (contact < 0) return;
            var target = state.players[contact];
            if (distance>radius)
            {
                float x = Mathf.MoveTowards(target.x,p.ultimateX,dt*3.2f);
                if (x != target.x)
                {
                    target.x = x;
                    // Invalidate any free movement sent before the host's pull.
                    target.motionEpoch++;
                }
                return;
            }

            BindUltimateTarget(slot,p,target);
            p.ultimateTarget=contact;
            // Synchronize the cut-in to contact, including a last-moment grab.
            p.actionAge=OrinGrabStart;
            p.originY=p.y;
            p.grounded=target.grounded=false;
            p.vx=p.vy=target.stun=target.actionAge=0;
            target.rollAge=-1;
            state.hitStop=.045f;
        }

        public static Vector2 OrinWellCenter(Fighter p)
        {
            var start = new Vector2(p.ultimateX,p.ultimateY);
            if (!p.ultimateConnected) return start;
            float rise = Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinGrabStart,1.09f,p.actionAge));
            return Vector2.Lerp(start,new Vector2(p.ultimateX-.55f*p.face,
                Mathf.Max(p.ultimateY+1.6f,p.originY+2.8f)),rise);
        }

        void AdvanceOrinWell(int slot,Fighter p,float dt)
        {
            if (p.actionAge >= (p.ultimateConnected ? OrinWellEnd : OrinMissEnd))
            {
                ClearGrabAction(p,GravityWellAction);
                return;
            }
            if (!p.ultimateConnected)
            {
                TryOrinGrab(slot,p,dt);
                if (!p.ultimateConnected) return;
            }

            float t=p.actionAge;
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinGrabStart,1.14f,t));
            float descend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinWellFinish+.1f,OrinWellEnd,t));
            p.y=p.originY+(1.66f+.09f*Mathf.Sin(6*t))*rise*(1-descend);
            if (p.actionHit || p.ultimateTarget<0) return;
            var target=state.players[p.ultimateTarget];
            if (target.capturedBy!=slot) return;

            var center=OrinWellCenter(p);
            float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinGrabStart,.9f,t));
            target.x=Mathf.Lerp(target.originX,center.x,pull);
            target.y=Mathf.Lerp(target.originY,center.y,pull);
            while (p.ultimateHits<orinPulses.Length && t>=orinPulses[p.ultimateHits])
            {
                p.ultimateHits++;
                target.damage+=4;
                state.eventId++;
                state.hitStop=.034f;
            }
            if (t<OrinWellFinish) return;
            // Detach exactly once, at the star's impact. Hit ignores captured fighters.
            p.actionHit=true;
            target.capturedBy=-1;
            Hit(slot,p.ultimateTarget,34,10.5f,p.face);
            p.ultimateTarget=-1;
            target.vy=Mathf.Clamp(target.vy,7.6f,11);
            state.hitStop=.115f;
        }
    }
}
