using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        void TigerPose(int frame,Vector2 feet,int face,Color tint)
        {
            var uv = new Rect(frame%4*.25f,frame<4 ? .5f : 0,.25f,.5f);
            WarriorSprite.DrawCell(ruanArt.tigerPoses,uv,feet.x,feet.y,InkArenaLayout.FighterSize,face,tint);
        }

        void TigerInk(int cell,Vector2 point,float w,float h,int face,float angle,float opacity)
        {
            var uv = new Rect(cell%2*.5f,cell<2 ? .5f : 0,.5f,.5f);
            KainCombatArt.Texture(ruanArt.tigerFx,point,w,h,face,face*angle,opacity,uv);
        }

        void DrawRuanDash(Fighter p,Color tint)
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
            int frame = t<.22f ? 0 : t<.53f ? 1 : t<.8f ? 2 : 3;
            DrawUltimateOutline(p,World(p.x,p.y),"DashSlash",p.actionAge,rollUv:new Rect(frame*.25f,.5f,.25f,.5f),poseMask:coreArt.ruanTiger);
            TigerPose(frame,feet,p.face,tint);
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

        void DrawRuanTiger(Fighter p,Fighter victim)
        {
            int face = p.face;
            float age = p.actionAge, stomp = age-ArenaSimulation.RuanTigerGrab;
            float t = age-ArenaSimulation.RuanTigerFinish;
            var feet = World(p.x,p.y-.65f);
            var foot = feet+new Vector2(9*face,0);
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

            if (victim!=null)
            {
                if (p.ultimateTarget>=0 || p.actionHit) DrawSummonCaptive(p,victim,new Color(.34f,.03f,.02f));
                else if (ruanLab) DrawLabDummy(victim);
            }

            DrawTigerCaster(p,feet,stomp,t);
            if (!p.ultimateConnected) return;
            if (victim!=null && stomp<.17f)
                RuanStamp(3,World(victim.x,victim.y),125,113,face,1-Ramp(.025f,.17f,stomp));
            if (p.ultimateHits>0 && t<0) DrawTigerClaws(p,bite);
            if (t>=0)
            {
                float wave = Ramp(0,.34f,t);
                float diameter = 209+330*wave;
                TigerInk(3,bite,diameter,diameter,face,9*wave,1-Ramp(.11f,.32f,t));
                RuanStamp(3,bite,159+140*wave,159+140*wave,face,1-Ramp(.035f,.18f,t));
            }
        }

        // Pairs of windup and contact frames on the original Ruan sheet, timed by the actual hits.
        static readonly (int windup,int strike,float angle)[] tigerStrikes = {
            (13,14, -9), (13,15, 18), (12,14,-32), (13,16, 37),
            (13,15, 26), (12,14, -8), (13,15,-25), (12,16, 42)
        };

        void DrawTigerCaster(Fighter p,Vector2 feet,float stomp,float t)
        {
            const float size = InkArenaLayout.FighterSize;
            float age = p.actionAge;
            if (age>=.14f && stomp<0)
            {
                TigerPose(5,feet,p.face,Color.white);
                return;
            }
            if (stomp>=0 && stomp<.17f)
            {
                // The down smash's planted fist matches the ground break. Recover before the first claw.
                var uv = new Rect((stomp<.09f ? 1 : 2)/3f,0,1f/3,1f/3);
                WarriorSprite.DrawCell(ruanArt.smashPoses,uv,feet.x,feet.y,size,p.face,Color.white);
                return;
            }

            int frame = age<.07f ? 1 : 2;
            if (p.ultimateConnected)
            {
                int count = p.ultimateHits;
                if (t>=0)
                    frame = t<.24f ? 20 : t<.33f ? 19 : 21;
                else if (count>0 && age-ArenaSimulation.RuanTigerClaw(count-1)<.083f)
                    frame = tigerStrikes[count-1].strike;
                else if (count==ArenaSimulation.RuanTigerClawCount)
                    frame = t<-.12f ? 18 : 19;
                else if (count%4!=0 || age>=ArenaSimulation.RuanTigerClaw(count)-.094f)
                    frame = tigerStrikes[count].windup;
                else frame = count==0 ? 2 : 17;
            }
            // A narrow paper edge on the lit side keeps the arms legible over the tiger's mane.
            float edge = Ramp(.39f,.62f,age)*(1-Ramp(.15f,.36f,t));
            if (p.ultimateConnected && coreArt.ruan!=null && edge>0)
            {
                ruanSprite.Draw(feet.x+1.4f*p.face,feet.y-1.4f,size,p.face,"Slash",0,Fade(paper,.98f*edge),coreArt.ruan,frame);
                ruanSprite.Draw(feet.x-1.25f*p.face,feet.y,size,p.face,"Slash",0,Fade(ruanRed,.9f*edge),coreArt.ruan,frame);
            }
            ruanSprite.Draw(feet.x,feet.y,size,p.face,"Slash",0,Color.white,frameOverride:frame);
        }

        void DrawTigerClaws(Fighter p,Vector2 bite)
        {
            int i = p.ultimateHits-1;
            float since = p.actionAge-ArenaSimulation.RuanTigerClaw(i);
            bool heavy = i%4==3;
            float duration = heavy ? .19f : .13f;
            if (since>=duration) return;
            float slash = Ramp(0,duration,since);
            int side = i%2==0 ? p.face : -p.face;
            float width = (heavy ? 172 : 126)+35*slash;
            Vector2 trail = bite+new Vector2(side*(slash*23-4),slash*17);
            float opacity = 1-Ramp(.021f,duration,since);
            TigerInk(1,trail,width,heavy ? 155 : 124,side,tigerStrikes[i].angle,opacity);
            if (heavy) TigerInk(1,bite,width*.88f,148,-side,14,.75f*opacity);
            float burst = heavy ? 135 : 95;
            RuanStamp(3,bite,burst,burst,side,1-Ramp(.014f,.095f,since));
        }

        void DrawSummonCaptive(Fighter p,Fighter victim,Color hitColor)
        {
            int hit = p.ultimateHits;
            float elapsed = p.actionAge-(p.actionHit ? ArenaSimulation.RuanTigerFinish :
                hit==0 ? ArenaSimulation.RuanTigerGrab : ArenaSimulation.RuanTigerClaw(hit-1));
            float recoil = 1-Ramp(.012f,.13f,elapsed);
            var pivot = World(victim.x,victim.y)-Vector2.up*13;
            float angle = p.actionHit ? 26*(1-Ramp(.09f,.4f,elapsed)) : 5+(hit%2==0 ? 10 : -12)*recoil;
            if (hit>0 && !p.actionHit)
                pivot += new Vector2(p.face*(hit%2==0 ? -4 : 4),-3)*recoil;
            var (actor,mask,size) = CaptiveArt(victim);
            bool alternate = hit>0 && hit%2!=0 && !p.actionHit;
            int frame = actor.FrameAt("Hurt",alternate ? 1 : 0,false);
            if (mask==null)
            {
                actor.Draw(pivot.x,pivot.y+46.8f,size,-p.face,"Hurt",elapsed,paper,frameOverride:frame);
                return;
            }
            // The 320px sheets have a ground shadow. Taek's 384px hurt cells end at the feet.
            var uv = actor.FrameUv(frame);
            float crop = victim.job==ArenaSimulation.TaekJob ? 1 : 285f/320;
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
                edge.position += new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(1.35f+.55f*recoil);
                GUI.DrawTextureWithTexCoords(edge,mask,uv,true);
            }
            GUI.color = Color.Lerp(ink,hitColor,recoil);
            GUI.DrawTextureWithTexCoords(rect,mask,uv,true);
            GUI.color = previous;
            GUI.matrix = matrix;
        }

        void DrawTigerSpirit(Fighter p,Vector2 bite,float t)
        {
            float emerge = Ramp(ArenaSimulation.RuanTigerGrab,ArenaSimulation.RuanTigerLock,p.actionAge);
            float recoil = p.ultimateHits>0 ? 1-Ramp(.01f,.13f,p.actionAge-ArenaSimulation.RuanTigerClaw(p.ultimateHits-1)) : 0;
            float breath = Ramp(-.25f,-.05f,t)*(1-Ramp(-.05f,.015f,t));
            float surge = Ramp(-.055f,.04f,t);
            float fade = 1-Ramp(.085f,.35f,t);
            int face = p.face;
            // The jaw sits at 84% across and 53% down the print. Keep it on the capture point.
            float width = 194+186*emerge+6*recoil+44*surge;
            float biteHeight = p.ultimateHits%2==0 ? -5 : 5;
            var jaw = bite+new Vector2(face*(-140*(1-emerge)-23*breath+11*recoil+70*Ramp(0,.32f,t)),65*(1-emerge)+biteHeight*recoil-9*surge);
            var center = jaw-new Vector2(face*.34f*width,.02f*width);
            float seal = width*.87f;
            TigerInk(2,center,seal,seal,face,12*p.actionAge,.58f*emerge*fade);
            KainCombatArt.Texture(ruanArt.tigerHead,center,width,width*2/3,face,face*(emerge-1)*21,emerge*fade,new Rect(0,0,1,1));
        }
    }
}
