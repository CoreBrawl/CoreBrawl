using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {

        void DrawBladeBackdrop(Fighter p)
        {
            bool eclipse=p.job==ArenaSimulation.VesperJob;
            float age=p.actionAge;
            float cover=BladeInk.Cover(age,eclipse);
            if (cover<=0) return;
            float t=age-(eclipse ? ArenaSimulation.EclipseFinish : 2.4f);
            float launch=Ramp(0,.26f,t);
            float tension=Ramp(-.29f,-.055f,t)*(1-Ramp(-.04f,.075f,t));
            float edge=BladeInk.Bleed(age,eclipse);
            var background=eclipse ? vesperArt.ultimateBackdrop : kainArt.ultimateBackdrop;
            KainCombatArt.Texture(background,new Vector2(640,360),1280+2*edge,720+1.125f*edge,1,0,cover,new Rect(0,0,1,1));
            Box(0,0,1280,720,Fade(ink,cover*(.13f+.48f*tension)));
            // Sheet movement and particles follow action time, including hit-stop.
            for(int i=0;i<24;i++)
            {
                float flow=(38+19*(i%4))*age+244*launch;
                float x=Mathf.Repeat(i*359+flow,1440)-80;
                float y=Mathf.Repeat(i*619+(eclipse ? 1 : -1)*(age*(26+i%6*11)+105*launch),756)-18;
                var a=new Vector2(x,y);
                float size=(eclipse ? 12 : 6)+i%5+launch*(i%4==0 ? 83 : 12);
                var direction=new Vector2(size,(eclipse ? .36f : -.68f)*size);
                var color=i%3==0 ? paper : eclipse ? ink : orange;
                Stroke(a,a+direction,1.2f+i%3,Fade(color,cover*.79f));
            }
        }

        void DrawDashTrail(Fighter p, Vector2 pos)
        {
            bool vesper=p.job==ArenaSimulation.VesperJob;
            float t=p.actionAge/(vesper ? .14f : .16f);
            var sample=KainVfxTimeline.Dash(t);
            var atlas=vesper ? vesperArt.inkFx : kainArt.inkFx;
            float scale=InkArenaLayout.FighterSize/3;
            var point=pos+new Vector2(p.face*sample.offset.x*scale,33.8f-sample.offset.y*scale);
            int direction=vesper ? -p.face : p.face;
            BladeInk.Stamp(atlas,0,point,sample.size.x*scale,sample.size.y*scale,direction,0,sample.alpha);
            // Leave the dust at takeoff as the fighter exits the brush stroke.
            var start=pos+new Vector2(-p.face*p.actionAge*(vesper ? 22 : 18)*InkArenaLayout.ScaleX,31);
            float airborne=Mathf.Clamp01(t);
            float h=vesper ? 98 : 48;
            BladeInk.Stamp(atlas,2,start-Vector2.up*(h*(.29f+.39f*airborne)),91+101*airborne,h,
                p.face,p.face*(vesper ? -32 : 0),.88f*(1-airborne));
        }

        struct SwordEcho
        {
            public float x, y, age, frame;
            public int face, job;
        }
        readonly List<SwordEcho> swordEchoes = new List<SwordEcho>(24);
        float echoClock;
        static readonly Color bladeLight = new Color(1f, .96f, .78f);

        void UpdateSwordEffects(float dt)
        {
            for (int i=swordEchoes.Count-1;i>=0;i--)
            {
                var echo=swordEchoes[i]; echo.age+=dt;
                if(echo.age>=.25f) swordEchoes.RemoveAt(i); else swordEchoes[i]=echo;
            }
            echoClock+=dt;
            if(echoClock<.025f) return;
            echoClock=0;
            foreach(var p in Simulation.state.players)
                if ((p.job==0 || p.job==ArenaSimulation.VesperJob || p.job==ArenaSimulation.OrinJob) && p.action==ArenaSimulation.DodgeAction)
                    swordEchoes.Add(new SwordEcho {x=p.x,y=p.y,face=p.face,job=p.job,frame=p.job==0 ? .12f : p.actionAge});
        }

        void Stroke(Vector2 from, Vector2 to, float width, Color color)
        {
            var delta=to-from;
            if(delta.sqrMagnitude<.01f || color.a<=0) return;
            var matrix=GUI.matrix;
            try
            {
                GUI.matrix=InkEffectGeometry.StrokeMatrix(matrix,from,to);
                Box(0,-width*.5f,delta.magnitude+1,width,color);
            }
            finally { GUI.matrix=matrix; }
        }
        Color Fade(Color color,float alpha) { color.a=Mathf.Clamp01(alpha); return color; }
        void Beam(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*4,Fade(orange,alpha*.14f));
            Stroke(from,to,width*2,Fade(orange,alpha*.75f));
            Stroke(from,to,width,Fade(bladeLight,alpha));
        }
        void Crescent(Vector2 center,int face,float rx,float ry,float begin,float end,float width,float alpha)
        {
            const int segments=32;
            for(int i=0;i<segments;i++)
            {
                float t=i/(float)segments;
                float a=Mathf.Lerp(begin,end,t)*Mathf.Deg2Rad;
                float b=Mathf.Lerp(begin,end,(i+1f)/segments)*Mathf.Deg2Rad;
                var from=center+new Vector2(Mathf.Cos(a)*rx*face,Mathf.Sin(a)*ry);
                var to=center+new Vector2(Mathf.Cos(b)*rx*face,Mathf.Sin(b)*ry);
                float taper=Mathf.Pow(Mathf.Sin((t+.015f)*Mathf.PI),.65f);
                Beam(from,to,width*taper,alpha);
            }
        }
        void DrawSwordEchoes()
        {
            foreach(var echo in swordEchoes)
            {
                var pos=World(echo.x,echo.y);
                if (echo.job == ArenaSimulation.OrinJob)
                {
                    DrawOrinEcho(echo,pos);
                    continue;
                }
                bool vesper = echo.job == ArenaSimulation.VesperJob;
                var actor = vesper ? vesperSprite : sprite;
                float life=1-echo.age/.25f;
                actor.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,echo.face,"DashSlash",echo.frame,
                    Fade(vesper ? jade : orange,life*life*(vesper ? .6f : .46f)));
            }
        }
        void DrawSwordWave(Shot shot)
        {
            var pos=World(shot.x,shot.y); int face=shot.vx<0?-1:1;
            float shimmer=.88f+.12f*Mathf.Sin(Simulation.state.time*34);
            Crescent(pos,face,45,80,-100,100,17,shimmer);
            Crescent(pos,face,50,88,-95,95,3,shimmer*.7f);
            Crescent(pos+new Vector2(-face*23,0),face,40,69,-94,94,7,.85f);
            BladeSparks(pos, -face, Mathf.Repeat(Simulation.state.time,.24f),100,.8f,18);
            for(int i=0;i<5;i++)
            {
                float y=(i-2)*19;
                Beam(pos+new Vector2(-face*(88+12*Mathf.Sin(i*4)),y),pos+new Vector2(face*20,y*.8f),i==2?3:1.5f,.7f);
            }
        }
        void BladeSparks(Vector2 origin,int face,float age,float radius,float alpha,int count)
        {
            for(int i=0;i<count;i++)
            {
                float phase=i*2.39996f;
                float travel=age*(140+(i%4)*38);
                var direction=new Vector2(Mathf.Cos(phase)*.5f+.5f,Mathf.Sin(phase));
                var at=origin+new Vector2(face*(radius*.35f+direction.x*travel),direction.y*(18+travel*.55f));
                var tail=at-new Vector2(face*(5+(i%3)*4),direction.y*5);
                Beam(tail,at,i%3==0?2.7f:1.4f,alpha*(.5f+.5f*Mathf.Sin(phase+1)));
            }
        }
        void DrawSwordImpact(Pulse pulse)
        {
            // Melee and area previews also use style numbers. Only the two hit radii encode a source slot.
            var players=Simulation.state.players;
            bool strike=Mathf.Approximately(pulse.radius,.9f) || Mathf.Approximately(pulse.radius,2);
            if (strike && pulse.style>=0 && pulse.style<players.Length)
            {
                int job=players[pulse.style].job;
                if (job==ArenaSimulation.VesperJob) { DrawVesperImpact(pulse); return; }
                if (job==0)
                {
                    float age=.3f-pulse.life;
                    bool heavy=pulse.radius>1;
                    float flash=1-Ramp(.024f,.127f,age);
                    float width=(heavy ? 214 : 132)*(.77f+.5f*Ramp(0,.096f,age));
                    var point=World(pulse.x,pulse.y)-Vector2.up*9;
                    BladeInk.Stamp(kainArt.inkFx,1,point,width,width*.78f,1,-19,flash);
                    float t=Mathf.Clamp01(age/.275f);
                    for(int i=0;i<(heavy ? 13 : 8);i++)
                    {
                        float a=i*2.4f+.28f;
                        var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        float reach=(heavy ? 134 : 58)*(1+.18f*(i%3));
                        var tip=point+ray*(12+reach*t*(2-t))+Vector2.up*(27*t*t);
                        Stroke(tip-ray*(19*(1-t)),tip,(i%3==0?4:2)*(1-t),Fade(i%3==1 ? ink : orange,1-t));
                    }
                    return;
                }
            }
            if (pulse.style > 1) return;
            var pos=World(pulse.x,pulse.y);
            float progress=1-pulse.life/.3f, alpha=(1-progress)*(1-progress);
            Crescent(pos,1,18+progress*62,12+progress*40,-180,180,4,alpha*.8f);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI*2/16+.37f;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=(17+progress*75)*(i%2==0?1:.63f);
                Beam(pos+direction*radius*.35f,pos+direction*radius,i%2==0?5:2,alpha);
            }
            Beam(pos+new Vector2(-46,-29)*(1+progress),pos+new Vector2(46,29)*(1+progress),5,alpha);
            Beam(pos+new Vector2(-27,37)*(1+progress),pos+new Vector2(27,-37)*(1+progress),3,alpha);
        }
    }
}
