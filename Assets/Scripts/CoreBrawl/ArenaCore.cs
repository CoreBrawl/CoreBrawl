using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        // Enabled by the local training room; the legacy arena keeps its existing core rules.
        public bool floatingCore;
        readonly System.Random coreRandom = new System.Random();
        float coreTargetX, coreTargetY, coreTargetAge;
        public const float CoreWindup = 1.5f;
        float NextCoreDelay() => 15 + (float)coreRandom.NextDouble()*10;
        void TickCore(float dt)
        {
            state.coreHitFlash=Mathf.Max(0,state.coreHitFlash-dt);
            state.coreBurst=Mathf.Max(0,state.coreBurst-dt);
            if(state.coreOwner>=0)
            {
                if(state.players[state.coreOwner].ultimate) return;
                state.coreOwner=-1; state.coreTimer=NextCoreDelay();
                return;
            }
            foreach(var player in state.players) if(player.ultimate) return;
            if(state.coreHP<=0)
            {
                if(state.coreWindup>0)
                {
                    state.coreWindup=Mathf.Max(0,state.coreWindup-dt);
                    if(state.coreWindup==0)
                    {
                        state.coreHP=100; state.coreX=0; state.coreY=.4f;
                        state.coreVX=state.coreVY=0; coreTargetAge=0;
                        Event("CORE ONLINE");
                    }
                }
                else
                {
                    state.coreTimer-=dt;
                    if(state.coreTimer<=0) { state.coreWindup=CoreWindup; Event("CORE FORMING"); }
                }
                return;
            }
            coreTargetAge-=dt;
            if(coreTargetAge<=0)
            {
                coreTargetAge=3+(float)coreRandom.NextDouble()*2;
                coreTargetX=((float)coreRandom.NextDouble()*2-1)*16;
                coreTargetY=-.4f+(float)coreRandom.NextDouble()*4;
            }
            var position=new Vector2(state.coreX,state.coreY);
            var target=new Vector2(coreTargetX,coreTargetY);
            var drift=Vector2.ClampMagnitude(target-position,1.25f);
            var velocity=new Vector2(state.coreVX,state.coreVY);
            position+=(drift+velocity)*dt;
            velocity*=Mathf.Exp(-3*dt);
            position.x=Mathf.Clamp(position.x,-18,18);
            position.y=Mathf.Clamp(position.y,-.5f,4.3f);
            state.coreX=position.x; state.coreY=position.y;
            state.coreVX=velocity.x; state.coreVY=velocity.y;
        }
    }
}
