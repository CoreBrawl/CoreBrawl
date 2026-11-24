using UnityEngine;

namespace CoreBrawl
{
    // Resource references retain the original preview textures in player builds without duplicating PNGs.
    public sealed class KainCombatArt : ScriptableObject
    {
        [Header("Combo, side/up/down smash, ultimate opening/rush/finish")]
        public Texture2D[] effects;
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
        static void Texture(Texture2D texture,Vector2 center,float w,float h,int face,float angle,float alpha,Rect uv)
        {
            if(texture==null || alpha<=0) return;
            var matrix=GUI.matrix; var color=GUI.color;
            GUIUtility.RotateAroundPivot(-angle,center);
            if(face<0) { uv.x+=uv.width; uv.width=-uv.width; }
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(center.x-w/2,center.y-h/2,w,h),texture,uv,true);
            GUI.matrix=matrix; GUI.color=color;
        }
        void Fx(int index,Vector2 world,float width,float height,int face,float angle=0,float alpha=1)
            => Texture(effects[index],InkArenaLayout.World(world.x,world.y),width*InkArenaLayout.ScaleX,height*InkArenaLayout.ScaleY,face,angle,alpha,new Rect(0,0,1,1));
        // Preview sprites use three world units per character cell. Keep that same aspect ratio,
        // independent of the arena's different horizontal/vertical collision projection scales.
        void UltimateFx(int index,Vector2 anchor,Vector2 offset,float width,float height,int face,float angle=0,float alpha=1)
        {
            float scale=InkArenaLayout.FighterSize/3f;
            var center=InkArenaLayout.World(anchor.x,anchor.y)+new Vector2(offset.x*scale,33.8f-offset.y*scale);
            Texture(effects[index],center,width*scale,height*scale,face,angle,alpha,new Rect(0,0,1,1));
        }
        public bool DrawSpecialPose(Fighter p,MatchState state,Vector2 pos)
        {
            float size=InkArenaLayout.FighterSize;
            var center=new Vector2(pos.x,pos.y+33.8f-size*.4f);
            if(p.capturedBy>=0)
            {
                var owner=state.players[p.capturedBy]; int hit=Mathf.Max(0,owner.ultimateHits-1);
                float recoil=owner.ultimateHits>0?KainUltimatePreview.RushAlpha(owner.actionAge-(.65f+hit*.19f)):0;
                center+=new Vector2(owner.face*.3f,hit%4==1?-.3f:hit%4==2?.22f:-.06f)*(size/3f)*recoil;
                Texture(hurt,center,size,size,-owner.face,0,1,new Rect(hit%4*.25f,0,.25f,1));
                return true;
            }
            int frame=KainComboFxPreview.DoubleJumpFrame(p.rollAge);
            if(frame<0 || p.action!=0) return false;
            Texture(roll,center,size,size,p.face,0,1,new Rect(frame%3/3f,(1-frame/3)/2f,1f/3,.5f));
            return true;
        }
        public void DrawEffects(Fighter p)
        {
            if(!IsReady || p.action==0 || p.action==ArenaSimulation.DodgeAction) return;
            float t=p.actionAge; int face=p.face;
            if(p.action==ArenaSimulation.UltimateAction)
            {
                if(t>=.16f && t<.4f) UltimateFx(7,new Vector2(p.originX,p.originY),new Vector2(face*2,1.25f),8.5f,3.8f,face,Mathf.Lerp(-10,8,Mathf.InverseLerp(.16f,.4f,t))*face,1-Mathf.InverseLerp(.3f,.4f,t));
                if(p.ultimateConnected && p.ultimateHits>0 && t<2.15f)
                {
                    int hit=p.ultimateHits-1; float age=t-(.65f+hit*.19f);
                    var center=new Vector2(p.ultimateX,p.ultimateY);
                    var offset=new Vector2(.2f,.9f+(hit%2==0?.12f:-.12f));
                    float angle=KainUltimatePreview.RushAngle(hit)*face;
                    UltimateFx(8,center,offset,6,2.1f,face,angle,KainUltimatePreview.RushAlpha(age));
                    UltimateFx(8,center,offset+Vector2.up*.15f,6.4f,2,face,angle-8*face,KainUltimatePreview.RushAlpha(age-.025f)*.32f);
                }
                if(p.ultimateConnected && t>=2.4f && t<2.75f) UltimateFx(9,new Vector2(p.ultimateX,p.ultimateY),Vector2.up,11,6,1,0,1-Mathf.InverseLerp(2.55f,2.75f,t));
                return;
            }
            int index=ArenaSimulation.KainAttackIndex(p);
            float start=ArenaSimulation.KainContact(index);
            float end=index==0?.24f:index==1 || index==2?.204f:index==3?.252f:index==4?.33f:index==5?.46f:.29f;
            if(t<start || t>=end || p.diving) return;
            int frame=Pose(p);
            var grip=frame==14?new Vector2(-.14f,1.67f):frame==15?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
            float angle2=index==0?(frame==15?0:-35):index==1?(frame==15?20:0):index==2?(frame==15?-15:15):(frame==15?15:0);
            if(index==3) grip+=new Vector2(.55f,.35f);
            if(index>=4) { grip=index==4?new Vector2(.35f,1.3f):index==5?new Vector2(.65f,2.05f):new Vector2(0,1.3f); angle2=0; }
            float width=index==6?11:index==4?8.5f:index==5?4.2f:index==3?5.2f:4.6f;
            float height=index==6?3.2f:index==4?3.8f:index==5?4.8f:index<2?3.5f:4.2f;
            float progress=Mathf.InverseLerp(start,end,t);
            float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress));
            Fx(index,new Vector2(p.x+face*grip.x,p.y-.65f+grip.y),width,height,index==4?-face:face,angle2*face,alpha);
        }
    }
}
