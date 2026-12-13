using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        void TigerPose(int frame,Vector2 feet,int face,Color tint)
        {
            var uv = new Rect(frame%4*.25f,frame<4 ? .5f : 0,.25f,.5f);
            WarriorSprite.DrawCell(ruanTigerPoses,uv,feet.x,feet.y,InkArenaLayout.FighterSize,face,tint);
        }

        void TigerInk(int cell,Vector2 point,float w,float h,int face,float angle,float opacity)
        {
            var uv = new Rect(cell%2*.5f,cell<2 ? .5f : 0,.5f,.5f);
            KainCombatArt.Texture(ruanTigerFx,point,w,h,face,face*angle,opacity,uv);
        }

        void DrawRuanDash(Fighter p)
        {
            float t = p.actionAge/ArenaSimulation.RuanDashDuration;
            var start = World(p.originX,p.originY-.65f);
            var feet = World(p.x,p.y-.65f);
            float opacity = Ramp(0,.3f,t)*(1-Ramp(.64f,1,t));
            float width = Mathf.Abs(feet.x-start.x)+76;
            var mid = (feet+start)*.5f;
            TigerInk(0,mid+new Vector2(-p.face*24,-35),width,99,p.face,0,opacity);
            TigerInk(0,mid+new Vector2(-p.face*10,-3),width+26,24,p.face,-3,opacity*.78f);
            // Sample the simulation's eased travel so each afterimage stays on the actual path.
            for (int i=3;i>0;i--)
            {
                float past = t-i*.15f;
                if (past<=0) continue;
                var ghost = Vector2.Lerp(start,feet,Ramp(0,1,past)/Ramp(0,1,t));
                TigerPose(past<.22f ? 0 : 1,ghost,p.face,Fade(ruanRed,opacity*(4-i)*.2f));
            }
            TigerPose(t<.22f ? 0 : t<.53f ? 1 : t<.8f ? 2 : 3,feet,p.face,Color.white);
        }

        static float TigerFocus(Fighter p)
        {
            float end = p.ultimateConnected ? ArenaSimulation.RuanTigerEnd : ArenaSimulation.RuanTigerMiss;
            return Ramp(0,.23f,p.actionAge)*(1-Ramp(end-.24f,end,p.actionAge));
        }

        void RuanTigerCamera(Fighter p,ref Vector2 center,ref float zoom)
        {
            float age = p.actionAge, t = age-ArenaSimulation.RuanTigerFinish;
            float focus = TigerFocus(p);
            float wide = Ramp(.25f,.68f,age);
            float hold = p.ultimateConnected ? Ramp(-.28f,-.04f,t)*(1-Ramp(0,.16f,t)) : 0;
            float follow = Ramp(0,.38f,t);
            var target = World(p.originX,p.originY-.65f)+new Vector2(p.face*(35+38*wide+79*follow),-55-51*wide-24*follow);
            center = Vector2.Lerp(center,target,focus);
            zoom = Mathf.Lerp(zoom,3.22f-1.16f*wide+.32f*hold-.44f*follow,focus);
            if (p.actionHit && t>=0)
                center += new Vector2(p.face*Mathf.Cos(t*71),Mathf.Sin(t*96))*(5*(1-Ramp(0,.19f,t)));
        }

        void DrawTigerBackdrop(Fighter p)
        {
            float age = p.actionAge, t = age-ArenaSimulation.RuanTigerFinish;
            float focus = TigerFocus(p);
            float dark = Ramp(.29f,.62f,age);
            if (!p.ultimateConnected) dark *= .45f;
            var shade = Color.Lerp(new Color(.58f,.095f,.05f),new Color(.10f,.035f,.038f),dark);
            Box(0,0,1280,720,Fade(shade,focus*(.44f+.51f*dark)));
            if (!p.ultimateConnected) return;

            float force = Ramp(-.05f,.26f,t);
            float pulse = t<0 ? 0 : 1-Ramp(.025f,.16f,t);
            Box(0,0,1280,720,Fade(paper,.92f*pulse));
            // Scattered dry ink and sparks stream out of the moving print. No random state per draw.
            for (int i=0;i<42;i++)
            {
                int dir = i%2==0 ? 1 : -1;
                float speed = 70+(i%6)*57;
                float x = Mathf.Repeat(i*419+dir*(age*speed+force*265),1536)-128;
                float y = Mathf.Repeat(i*171.8f-age*speed*.27f,720);
                float length = (i%7==0 ? 110 : 2+i%12)*(1+force);
                var a = new Vector2(x,y);
                var b = a+new Vector2(dir*length,(y-340)*length*.00068f);
                Stroke(a,b,1+i%3,Fade(i%5==0 ? paper : ruanRed,.72f*focus*dark));
            }
        }

        void DrawTigerBars(Fighter p)
        {
            float height = 44*TigerFocus(p);
            Box(0,0,1280,height,ink);
            Box(0,720-height,1280,height,ink);
            Box(0,height,1280,2,ruanRed);
            Box(0,718-height,1280,2,ruanRed);
        }

        void DrawRuanTiger(Fighter p,Fighter dummy)
        {
            int face = p.face;
            float age = p.actionAge, stomp = age-ArenaSimulation.RuanTigerGrab;
            float t = age-ArenaSimulation.RuanTigerFinish;
            var feet = World(p.x,p.y-.65f);
            var foot = feet+new Vector2(35*face,0);
            var bite = World(p.ultimateX,p.ultimateY)+new Vector2(0,-13);
            float charge = Ramp(0,.31f,age);
            float ring = 102+65*charge+160*Ramp(0,.36f,stomp);
            TigerInk(2,feet+new Vector2(0,-43),ring,ring,face,110*charge,charge*(1-Ramp(0,.26f,stomp)));
            if (stomp>=0)
            {
                float spread = Ramp(0,.18f,stomp);
                float fade = 1-Ramp(.12f,.45f,stomp);
                float reach = ArenaSimulation.RuanTigerReach*InkArenaLayout.ScaleX;
                RuanStamp(2,foot+new Vector2(face*74,0),reach*(1.38f+.35f*spread),193*fade,face,fade);
                TigerInk(0,foot+new Vector2(face*87,-7),reach*(1+.37f*spread),68,face,0,fade);
            }
            if (p.ultimateConnected) DrawTigerSpirit(p,bite,t);

            if (p.ultimateTarget==1 || p.actionHit) DrawTigerCaptive(p,dummy);
            else DrawRuanDummy(dummy);

            float end = p.ultimateConnected ? ArenaSimulation.RuanTigerEnd : ArenaSimulation.RuanTigerMiss;
            int pose = age<.13f || age>end-.13f ? 4 : stomp<0 ? 5 : stomp<.18f || t>=0 ? 6 : 7;
            TigerPose(pose,feet+new Vector2(face*1.6f,-1),face,Fade(paper,TigerFocus(p)));
            TigerPose(pose,feet,face,Color.white);
            if (!p.ultimateConnected) return;
            if (stomp<.17f)
                RuanStamp(3,World(dummy.x,dummy.y),125,113,face,1-Ramp(.025f,.17f,stomp));
            if (p.ultimateHits>0 && t<0)
            {
                int i = p.ultimateHits-1;
                float since = age-ArenaSimulation.RuanTigerClaw(i);
                float slash = Ramp(0,.14f,since);
                int side = i==1 ? -face : face;
                float width = (i==2 ? 174 : 138)+41*slash;
                var trail = bite+new Vector2(side*(slash*17-3),slash*14);
                TigerInk(1,trail,width,147,side,i==2 ? 34 : -11,1-Ramp(.045f,.18f,since));
                RuanStamp(3,bite,100,100,side,1-Ramp(.02f,.12f,since));
            }
            if (t>=0)
            {
                float wave = Ramp(0,.34f,t);
                float diameter = 209+330*wave;
                TigerInk(3,bite,diameter,diameter,face,9*wave,1-Ramp(.11f,.32f,t));
                RuanStamp(3,bite,159+140*wave,159+140*wave,face,1-Ramp(.035f,.18f,t));
            }
        }

        void DrawTigerCaptive(Fighter p,Fighter dummy)
        {
            int hit = p.ultimateHits;
            float elapsed = p.actionAge-(p.actionHit ? ArenaSimulation.RuanTigerFinish :
                hit==0 ? ArenaSimulation.RuanTigerGrab : ArenaSimulation.RuanTigerClaw(hit-1));
            float recoil = 1-Ramp(.02f,.17f,elapsed);
            var pivot = World(dummy.x,dummy.y)-Vector2.up*13;
            float angle = p.actionHit ? 32+Ramp(0,.38f,elapsed)*42 : 10+(hit%2==0 ? 21 : -32)*recoil;
            // Keep the ground shadow of the original 320px cell out of the airborne silhouette.
            var uv = sprite.FrameUv(hit%2==0 || p.actionHit ? 22 : 23);
            const float crop = 285f/320, size = InkArenaLayout.FighterSize;
            uv.yMin += (1-crop)*uv.height;
            if (p.face>0) { uv.x+=uv.width; uv.width=-uv.width; }
            var matrix = GUI.matrix;
            var previous = GUI.color;
            GUI.matrix = matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,p.face*angle));
            var rect = new Rect(-size*.5f,46.8f-size*.9f,size,size*crop);
            GUI.color = paper;
            for (int i=0;i<8;i++)
            {
                float a = i*Mathf.PI/4;
                var edge = rect;
                edge.position += new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(1.8f+recoil);
                GUI.DrawTextureWithTexCoords(edge,coreArt.warrior,uv,true);
            }
            GUI.color = Color.Lerp(ink,new Color(.34f,.03f,.02f),recoil);
            GUI.DrawTextureWithTexCoords(rect,coreArt.warrior,uv,true);
            GUI.color = previous;
            GUI.matrix = matrix;
        }

        void DrawTigerSpirit(Fighter p,Vector2 bite,float t)
        {
            float emerge = Ramp(ArenaSimulation.RuanTigerGrab,ArenaSimulation.RuanTigerLock,p.actionAge);
            float recoil = p.ultimateHits>0 ? 1-Ramp(0,.16f,p.actionAge-ArenaSimulation.RuanTigerClaw(p.ultimateHits-1)) : 0;
            float breath = Ramp(-.25f,-.05f,t)*(1-Ramp(-.05f,.015f,t));
            float surge = Ramp(-.055f,.04f,t);
            float fade = 1-Ramp(.085f,.35f,t);
            int face = p.face;
            // The jaw sits at 84% across and 53% down the print. Keep it on the capture point.
            float width = 194+186*emerge+8*recoil+44*surge;
            var jaw = bite+new Vector2(face*(-140*(1-emerge)-23*breath+7*recoil+70*Ramp(0,.32f,t)),65*(1-emerge)-9*surge);
            var center = jaw-new Vector2(face*.34f*width,.02f*width);
            float seal = width*.87f;
            TigerInk(2,center,seal,seal,face,12*p.actionAge,.58f*emerge*fade);
            KainCombatArt.Texture(ruanTigerHead,center,width,width*2/3,face,face*(emerge-1)*21,emerge*fade,new Rect(0,0,1,1));
        }
    }
}
