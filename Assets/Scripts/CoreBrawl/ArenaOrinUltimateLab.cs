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

        // Only release the reciprocal link owned by this Orin in the two-player lab.
        void CheckOrinGrab(bool cancel=false)
        {
            for (int i=0; i<2; i++)
            {
                var p = state.players[i];
                if (p.job!=OrinJob || p.ultimateTarget!=1-i) continue;
                var target = state.players[1-i];
                if (!cancel && p.stocks>0 && !p.respawning && p.action==GravityWellAction &&
                    p.ultimateConnected && p.stun<=0 && target.capturedBy==i && target.stocks>0 && !target.respawning) continue;
                if (target.capturedBy==i) target.capturedBy=-1;
                ClearOrinWell(p);
            }
        }

        static void ClearOrinWell(Fighter p)
        {
            if (p.action==GravityWellAction) { p.action=0; p.actionAge=0; }
            p.ultimateTarget = -1;
            p.ultimateConnected = false;
            p.ultimateHits = 0;
        }

        void StartOrinWell(int slot,Fighter p)
        {
            ClearOrinWell(p);
            BeginWarrior(p,GravityWellAction);
            p.queuedHits = 0;
            p.originX = p.x;
            p.originY = p.y;
            var target = state.players[1-slot];
            float forward = (target.x-p.x)*p.face;
            bool aimed = forward > 0 && forward <= 6+OrinWellRadius && Mathf.Abs(target.y-p.y) <= OrinWellRadius
                && target.stocks > 0 && !target.respawning;
            float reach = aimed ? Mathf.Clamp(forward,4,6) : 5;
            float edge = Platforms(state.map,state.time)[0].w*.5f-.65f;
            p.ultimateX = Mathf.Clamp(p.x+p.face*reach,-edge,edge);
            p.ultimateY = Mathf.Clamp((aimed ? target.y : p.y)+1.45f,.1f,2.2f);
        }

        void TryOrinGrab(int slot,Fighter p,Fighter target,float dt)
        {
            float age = p.actionAge;
            if (age<OrinWellOpen || age>OrinWellLock || target.stocks<=0 || target.respawning ||
                target.capturedBy>=0 || target.invincible>0 || (target.x-p.originX)*p.face<=0 ||
                (target.shielding && (p.x-target.x)*target.face>=0)) return;
            float radius = OrinWellRadius*Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinWellOpen,.72f,age));
            float distance = Vector2.Distance(new Vector2(p.ultimateX,p.ultimateY),new Vector2(target.x,target.y+.12f));
            if (distance>radius)
            {
                if (distance<=radius+.85f) target.x = Mathf.MoveTowards(target.x,p.ultimateX,dt*3.2f);
                return;
            }

            BindUltimateTarget(slot,p,target);
            p.ultimateTarget=1-slot;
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
                ClearOrinWell(p);
                return;
            }
            var target=state.players[1-slot];
            if (!p.ultimateConnected)
            {
                TryOrinGrab(slot,p,target,dt);
                if (!p.ultimateConnected) return;
            }

            float t=p.actionAge;
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinGrabStart,1.14f,t));
            float descend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinWellFinish+.1f,OrinWellEnd,t));
            p.y=p.originY+(1.66f+.09f*Mathf.Sin(6*t))*rise*(1-descend);
            if (p.actionHit || target.capturedBy!=slot) return;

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
            p.ultimateTarget=-1;
            Hit(slot,1-slot,34,10.5f,p.face);
            target.vy=Mathf.Clamp(target.vy,7.6f,11);
            state.hitStop=.115f;
        }
    }
}
