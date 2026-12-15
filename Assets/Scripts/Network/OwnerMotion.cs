using System;
using UnityEngine;

namespace CoreBrawl
{
    // Only locomotion crosses this boundary. Damage, stocks and attacks remain host-owned.
    [Serializable]
    public sealed class OwnerMotion
    {
        public int epoch, sequence, face, jumps;
        public float x,y,vx,vy,dropTimer,rollAge;
        public bool grounded;
        // Residual launch speed can outlast stun. Only hand off physics the owner can report.
        static bool WithinSpeedLimit(Fighter p,float vx,float vy) =>
            Mathf.Abs(vx)<=(p.job==ArenaSimulation.VesperJob ? 22 : 19) && Mathf.Abs(vy)<=55;

        // Ruan and Taek dash from a fixed origin on the host, like a smash.
        public static bool CanMove(Fighter p) => p.stocks>0 && !p.respawning && p.stun<=0 && p.capturedBy<0 &&
            WithinSpeedLimit(p,p.vx,p.vy) &&
            (p.action==0 || p.action==ArenaSimulation.DodgeAction && !ArenaSimulation.HasHostDash(p));
        public static bool CanMove(MatchState state,int slot) => state.phase==2 && state.hitStop<=0 && CanMove(state.players[slot]);
        public static OwnerMotion Capture(Fighter p,int sequence=0) => new OwnerMotion {
            epoch=p.motionEpoch,sequence=sequence,x=p.x,y=p.y,vx=p.vx,vy=p.vy,face=p.face,jumps=p.jumps,
            grounded=p.grounded,dropTimer=p.dropTimer,rollAge=p.rollAge
        };
        public void Apply(Fighter p)
        {
            p.x=x;p.y=y;p.vx=vx;p.vy=vy;p.face=face;p.jumps=jumps;
            p.grounded=grounded;p.dropTimer=dropTimer;p.rollAge=rollAge;
        }
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public bool Valid(Fighter p,float elapsed)
        {
            if(epoch!=p.motionEpoch || !CanMove(p) || !Finite(x) || !Finite(y) || !Finite(vx) || !Finite(vy) || !Finite(dropTimer) || !Finite(rollAge)) return false;
            if(Mathf.Abs(x)>45 || Mathf.Abs(y)>40 || !WithinSpeedLimit(p,vx,vy) || Mathf.Abs(face)!=1 || jumps<0 || jumps>2 || dropTimer<0 || dropTimer>.24f || rollAge< -1 || rollAge>.19f) return false;
            // Trial ownership trusts platform contacts; this is a speed/teleport guard, not rollback validation.
            return Vector2.Distance(new Vector2(x,y),new Vector2(p.x,p.y))<=1.5f+55*Mathf.Clamp(elapsed,0,.3f);
        }
        public static bool Preserve(MatchState previous,MatchState next,int slot)
        {
            var p=previous.players[slot];var n=next.players[slot];
            if(p.motionEpoch!=n.motionEpoch || p.stocks!=n.stocks || !CanMove(previous,slot) || !CanMove(next,slot)) return false;
            Capture(p).Apply(n);
            n.action=p.action;n.actionAge=p.actionAge;n.dashCD=p.dashCD;n.previous=p.previous;
            return true;
        }
    }
}
