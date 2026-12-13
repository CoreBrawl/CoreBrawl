using UnityEngine;

namespace CoreBrawl
{
    // Resource references retain the original preview textures in player builds without duplicating PNGs.
    public sealed class KainCombatArt : ScriptableObject
    {
        [Header("Combo, side/up/down smash, ultimate opening/rush/finish")]
        public Texture2D[] effects;
        [Header("Dash, impact, debris and sun")]
        public Texture2D inkFx, ultimateBackdrop;
        [Header("Character pose sheets")]
        public Texture2D roll, hurt;
        public bool IsReady => effects!=null && effects.Length==10 && System.Array.TrueForAll(effects,t=>t!=null) && roll!=null && hurt!=null;
        public static int Pose(Fighter p)
        {
            if(p.action==ArenaSimulation.UltimateAction)
                return KainUltimatePreview.FighterPose(p.actionAge,p.ultimateConnected);
            if(p.action==ArenaSimulation.SlashAction || p.action==ArenaSimulation.RushAction || p.action==ArenaSimulation.UpSmashAction || p.action==ArenaSimulation.DownSmashAction)
                return KainComboFxPreview.AttackFrame(ArenaSimulation.KainAttackIndex(p),p.actionAge);
            return -1;
        }
        internal static void Texture(Texture2D texture,Vector2 center,float w,float h,int face,float angle,float alpha,Rect uv)
        {
            if(texture==null || alpha<=0) return;
            var matrix=GUI.matrix; var color=GUI.color;
            // Rotate in arena-local space before the camera/resolution transform.
            GUI.matrix=matrix*Matrix4x4.Translate(center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,-angle))*Matrix4x4.Translate(-center);
            if(face<0) { uv.x+=uv.width; uv.width=-uv.width; }
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(center.x-w/2,center.y-h/2,w,h),texture,uv,true);
            GUI.matrix=matrix; GUI.color=color;
        }
        // Preview sprites use three world units per character cell. Keep that same aspect ratio,
        // independent of the arena's different horizontal/vertical collision projection scales.
        static void SpriteFx(Texture2D texture,Vector2 position,Vector2 offset,float width,float height,int face,float angle=0,float alpha=1,bool flipY=false)
        {
            float scale=InkArenaLayout.FighterSize/3f;
            var center=position+new Vector2(offset.x*scale,33.8f-offset.y*scale);
            Texture(texture,center,width*scale,height*scale,face,angle,alpha,flipY ? new Rect(0,1,1,-1) : new Rect(0,0,1,1));
        }
        internal static Vector2 CaptureRecoil(Fighter owner,int hit) =>
            owner.action == ArenaSimulation.CrossSealAction
                ? new Vector2(owner.face*.3f,hit%2==0 ? .22f : -.12f) * KainUltimatePreview.RushAlpha(ArenaSimulation.EclipseCutAge(owner))
                : KainVfxTimeline.RushRecoil(owner.actionAge,owner.ultimateHits,owner.face);

        public bool DrawSpecialPose(Fighter p,MatchState state,Vector2 pos)
            => DrawSpecialPose(p,state,pos,roll,hurt,Color.white);

        internal static bool DrawSpecialPose(Fighter p,MatchState state,Vector2 pos,Texture2D roll,Texture2D hurt,Color tint,
            float size=InkArenaLayout.FighterSize)
        {
            if(p.capturedBy>=0)
            {
                if(hurt==null) return false;
                var owner=state.players[p.capturedBy]; int hit=Mathf.Max(0,owner.ultimateHits-1);
                var recoil = CaptureRecoil(owner,hit);
                pos+=new Vector2(recoil.x,-recoil.y)*(size/3f);
                WarriorSprite.DrawCell(hurt,new Rect(hit%4*.25f,0,.25f,1),pos.x,pos.y+33.8f,size,-owner.face,tint);
                return true;
            }
            int frame=KainComboFxPreview.DoubleJumpFrame(p.rollAge);
            if(frame<0 || p.action!=0 || roll==null) return false;
            WarriorSprite.DrawCell(roll,new Rect(frame%3/3f,(1-frame/3)/2f,1f/3,.5f),pos.x,pos.y+33.8f,size,p.face,tint);
            return true;
        }
        public void DrawEffects(Fighter p,MatchState state)
        {
            if(!IsReady || p.action==0 || p.action==ArenaSimulation.DodgeAction) return;
            float t=p.actionAge; int face=p.face;
            if(p.action==ArenaSimulation.UltimateAction)
            {
                for(int layer=0;layer<4;layer++)
                {
                    var fx=KainVfxTimeline.Ultimate(layer,t,p.ultimateHits,p.ultimateConnected,face);
                    var origin=layer==0?new Vector2(p.originX,p.originY):new Vector2(p.ultimateX,p.ultimateY);
                    if(layer==1 || layer==2)
                    {
                        // Follow the actual victim, including its rendered recoil, not the planned capture anchor.
                        Fighter victim=null;
                        foreach(var candidate in state.players)
                            if(candidate.capturedBy>=0 && state.players[candidate.capturedBy]==p) { victim=candidate; break; }
                        if(victim==null) continue;
                        origin=new Vector2(victim.x,victim.y);
                    }
                    SpriteFx(effects[layer==0?7:layer==3?9:8],InkArenaLayout.World(origin.x,origin.y),fx.offset,fx.size.x,fx.size.y,layer==3?1:face,fx.angle,fx.alpha);
                }
                return;
            }
            if(p.diving) return;
            int index=ArenaSimulation.KainAttackIndex(p);
            DrawSlash(effects[index],InkArenaLayout.World(p.x,p.y),KainVfxTimeline.Slash(index,t),face,index==4);
        }

        internal static void DrawSlash(Texture2D texture,Vector2 position,KainVfxTimeline.Sample sample,int face,bool reverse=false,bool flipY=false)
        {
            var offset=new Vector2(face*sample.offset.x,sample.offset.y);
            SpriteFx(texture,position,offset,sample.size.x,sample.size.y,reverse?-face:face,sample.angle*face,sample.alpha,flipY);
        }
    }
}
