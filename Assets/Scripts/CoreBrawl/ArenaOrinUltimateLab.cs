using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float OrinWellOpen = .18f, OrinWellRadius = 3.25f, OrinWellLock = 1.18f;
        public const float OrinWellFinish = 1.68f, OrinWellEnd = 2.32f;
        public static float OrinWellPulse(int index) => .68f + index*.22f;

        static void ClearOrinWell(Fighter p)
        {
            p.ultimateTarget = -1;
            p.ultimateConnected = false;
            p.ultimateHits = 0;
        }

        void StartOrinWell(int slot,Fighter p)
        {
            BeginWarrior(p,GravityWellAction);
            ClearOrinWell(p);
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

        void AdvanceOrinWell(int slot,Fighter p,float old,float dt)
        {
            float t = p.actionAge;
            if (t >= OrinWellEnd || p.stun > 0)
            {
                ClearOrinWell(p);
                p.action = 0;
                p.actionAge = 0;
                return;
            }
            if (t < OrinWellOpen || p.actionHit) return;
            var target = state.players[1-slot];
            if (target.stocks <= 0 || target.respawning || target.capturedBy >= 0 || target.invincible > 0
                || (target.shielding && (p.x-target.x)*target.face >= 0))
            {
                if (p.ultimateConnected) ClearOrinWell(p);
                return;
            }
            var center = new Vector2(p.ultimateX,p.ultimateY);
            if (!p.ultimateConnected)
            {
                if (t > OrinWellLock || (target.x-p.originX)*p.face <= 0) return;
                float radius = OrinWellRadius*Mathf.SmoothStep(0,1,Mathf.InverseLerp(OrinWellOpen,.72f,t));
                float distance = Vector2.Distance(center,new Vector2(target.x,target.y+.12f));
                if (distance > radius)
                {
                    if (distance <= radius+.85f) target.x = Mathf.MoveTowards(target.x,center.x,dt*3.2f);
                    return;
                }
                p.ultimateConnected = true;
                p.ultimateTarget = 1-slot;
                target.action = target.queuedHits = 0;
                target.actionAge = 0;
                target.shielding = target.diving = false;
                target.rollAge = -1;
                ClearCombo(target);
            }

            // A short renewed stun avoids Kain's paired capture poses and expires if Orin is interrupted.
            target.stun = .065f;
            target.vx = target.vy = 0;
            float orbit = Mathf.InverseLerp(OrinWellFinish,1.25f,t);
            var offset = new Vector2(.37f*Mathf.Cos(t*6)*p.face,.20f*Mathf.Sin(t*6))*orbit;
            var pos = Vector2.MoveTowards(new Vector2(target.x,target.y),center+offset,dt*13);
            target.x = pos.x;
            target.y = pos.y;
            for (int i=0;i<4;i++)
            {
                float pulse = OrinWellPulse(i);
                if (old >= pulse || t < pulse) continue;
                target.damage += 4;
                p.ultimateHits++;
                state.eventId++;
                state.hitStop = .015f;
            }
            if (t < OrinWellFinish) return;
            p.actionHit = true;
            p.ultimateTarget = -1;
            Hit(slot,1-slot,34,9.2f,p.face);
            target.vx = Mathf.Clamp(target.vx,-7.4f,7.4f);
            target.vy = Mathf.Clamp(target.vy,8.4f,12);
            state.hitStop = .08f;
        }
    }
}
