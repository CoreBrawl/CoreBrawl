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
        // Coordinates use the same 144 px cell as the arena, with the origin at the feet.
        internal void DrawWind(int hit,float age,int face,Vector2 feet,bool diving)
        {
            float t = age-ArenaSimulation.KainContact(hit);
            if (hit==6 && (diving || t<0))
            {
                var tip = feet+new Vector2(24*face,-47);
                BladeInk.Stamp(inkFx,0,tip,diving ? 172 : 92,54,1,-82*face,
                    Mathf.InverseLerp(-.073f,0,t)*.84f);
                return;
            }
            if (hit<4)
            {
                float through=Mathf.Clamp01((t+.021f)/.148f);
                if (through<=0 || through>=1) return;
                // Sparks peel off the outside of each stroke. No impact star on a whiff.
                float direction=hit==2 ? -1 : 1;
                float bend=hit==1 ? 39 : hit==3 ? 100 : 75;
                float power=Mathf.Sin(through*Mathf.PI);
                var edge=feet+new Vector2(face*(63+73*through),-54+direction*bend*(through-.52f));
                float angle=hit==0 ? 30-106*through : hit==1 ? -22 : hit==2 ? 12+58*through : -53;
                BladeInk.Stamp(inkFx,0,edge,98*power,hit==3 ? 31 : 16,face,face*angle,.68f*power);
                if (hit==3 && t>.035f)
                {
                    float landing=Mathf.Clamp01((t-.035f)/.11f);
                    BladeInk.Stamp(inkFx,2,feet+new Vector2(face*131,-15),130*landing,51,face,0,1-landing);
                }
                return;
            }
            if (hit==4)
            {
                float drive=Mathf.SmoothStep(0,1,(t+.045f)/.084f);
                float fade=1-Mathf.SmoothStep(0,1,(t-.112f)/.176f);
                float travel=KainComboFxPreview.SideSmashTravel(0,age)*InkArenaLayout.ScaleX;
                var tip=feet+new Vector2(face*(31+134*drive-travel*.74f),-37);
                float width=(travel+186*drive+16)*fade;
                BladeInk.Stamp(inkFx,0,tip-Vector2.right*(face*width*.5f),width,84,face,-4*face,drive*fade);
                return;
            }
            if (t<0) return;
            float launch=Mathf.Clamp01(t/(hit==5 ? .32f : .285f));
            float fadeOut=1-Mathf.SmoothStep(0,1,(launch-.27f)/.73f);
            float spread=1-(1-launch)*(1-launch);
            if (hit==5)
            {
                var start=feet+Vector2.up*(Mathf.Max(0,t*(13-14*t))*InkArenaLayout.ScaleY);
                BladeInk.Stamp(inkFx,3,start,157+156*spread,52-40*launch,face,0,fadeOut);
                BladeInk.Stamp(inkFx,2,start-Vector2.up*18,154+94*spread,56,face,0,fadeOut);
                return;
            }
            // The two lateral fronts split off from the point of landing.
            float height=85+72*(4*launch*(1-launch));
            BladeInk.Stamp(inkFx,2,feet-Vector2.up*(height*.35f),178+208*spread,height,face,0,fadeOut);
            BladeInk.Stamp(inkFx,3,feet,234+380*spread,42+52*spread,face,0,fadeOut*.84f);
        }

        internal void DrawSunder(float age,int hits,int face,Vector2 chest)
        {
            float t=age-2.4f;
            float open=Mathf.SmoothStep(0,1,(age-.19f)/.36f);
            float fold=Mathf.SmoothStep(0,1,(t+.31f)/.29f);
            float release=Mathf.SmoothStep(0,1,t/.315f);
            float size=62+137*open-126*fold+310*release;
            float alpha=open*(1-release);
            BladeInk.Stamp(inkFx,3,chest,1.5f*size,size,face,face*(age*64+fold*72),alpha*(.48f+.46f*fold));
            if (hits>0 && t<-.27f)
            {
                float beat=age-(.65f+(hits-1)*.19f);
                float fade=1-Mathf.SmoothStep(0,1,beat/.127f);
                float radius=(hits%4==0 ? 127 : 86)*(1.2f-.3f*fade);
                var recoil=KainVfxTimeline.RushRecoil(age,hits,face);
                var pos=chest+new Vector2(recoil.x,-recoil.y)*(InkArenaLayout.FighterSize/3);
                BladeInk.Stamp(inkFx,1,pos,radius*1.24f,radius,face,KainUltimatePreview.RushAngle(hits-1)*face,fade);
            }
            if (t<-.31f) return;
            float tension=fold*(1-Mathf.SmoothStep(0,1,t/.10f));
            BladeInk.Stamp(inkFx,0,chest,38+120*tension,18,face,face*-34,tension);
            if (t<0) return;
            float radiusOut=93+216*release;
            for (int i=0;i<7;i++)
            {
                float angle=(i*360f/7+21)*Mathf.Deg2Rad;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                BladeInk.Stamp(inkFx,0,chest+dir*radiusOut,(76+18*(i%3))*(1-release),23,1,-angle*Mathf.Rad2Deg,alpha);
            }
        }

        internal void DrawFinisher(Fighter p)
        {
            var fx=KainVfxTimeline.Ultimate(3,p.actionAge,p.ultimateHits,p.ultimateConnected,p.face);
            if(fx.alpha<=0) return;
            SpriteFx(effects[9],InkArenaLayout.World(p.ultimateX,p.ultimateY),fx.offset,
                fx.size.x,fx.size.y,1,fx.angle,fx.alpha);
        }

        public void DrawEffects(Fighter p,MatchState state)
        {
            if(!IsReady || p.action==0 || p.action==ArenaSimulation.DodgeAction) return;
            float t=p.actionAge; int face=p.face;
            if(p.action==ArenaSimulation.UltimateAction)
            {
                if(p.ultimateConnected)
                {
                    var mark=InkArenaLayout.World(p.ultimateX,p.ultimateY);
                    if (p.ultimateTarget>=0 && p.ultimateTarget<state.players.Length)
                    {
                        var victim=state.players[p.ultimateTarget];
                        if (victim.capturedBy>=0) mark=InkArenaLayout.World(victim.x,victim.y);
                    }
                    DrawSunder(t,p.ultimateHits,face,mark+Vector2.up*(33.8f-1.2f*InkArenaLayout.FighterSize/3));
                }
                for(int layer=0;layer<3;layer++)
                {
                    var fx=KainVfxTimeline.Ultimate(layer,t,p.ultimateHits,p.ultimateConnected,face);
                    if (fx.alpha<=0) continue;
                    var origin=new Vector2(p.originX,p.originY);
                    if(layer>0)
                    {
                        // Follow the actual victim, including its rendered recoil, not the planned capture anchor.
                        if(p.ultimateTarget<0 || p.ultimateTarget>=state.players.Length) continue;
                        var victim=state.players[p.ultimateTarget];
                        if(victim.capturedBy<0 || state.players[victim.capturedBy]!=p) continue;
                        origin=new Vector2(victim.x,victim.y);
                    }
                    SpriteFx(effects[layer==0?7:8],InkArenaLayout.World(origin.x,origin.y),fx.offset,fx.size.x,fx.size.y,face,fx.angle,fx.alpha);
                }
                return;
            }
            int index=ArenaSimulation.KainAttackIndex(p);
            var pivot=InkArenaLayout.World(p.x,p.y);
            DrawWind(index,t,face,pivot+Vector2.up*33.8f,p.diving);
            if(p.diving) return;
            DrawSlash(effects[index],pivot,KainVfxTimeline.Slash(index,t),face,index==4);
        }

        internal static void DrawSlash(Texture2D texture,Vector2 position,KainVfxTimeline.Sample sample,int face,bool reverse=false,bool flipY=false)
        {
            var offset=new Vector2(face*sample.offset.x,sample.offset.y);
            SpriteFx(texture,position,offset,sample.size.x,sample.size.y,reverse?-face:face,sample.angle*face,sample.alpha,flipY);
        }
    }
}
