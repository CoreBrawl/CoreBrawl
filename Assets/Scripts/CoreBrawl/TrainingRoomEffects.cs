using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D dashTrail;

        void DrawDashTrail(Fighter p, Vector2 pos)
        {
            if (dashTrail == null) return;
            bool vesper = p.job == ArenaSimulation.VesperJob;
            float progress = p.actionAge / (vesper ? .14f : .16f);
            var trail = KainVfxTimeline.Dash(progress);
            float scale = InkArenaLayout.FighterSize / 3f;
            var center = pos + new Vector2(p.face * trail.offset.x * scale,-10);
            var size = trail.size * scale;
            var previous = GUI.color;
            GUI.color = Fade(vesper ? jade : orange,trail.alpha);
            var uv = p.face > 0 ? new Rect(0,0,1,1) : new Rect(1,0,-1,1);
            GUI.DrawTextureWithTexCoords(new Rect(center-size*.5f,size),dashTrail,uv);
            GUI.color = previous;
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
                actor.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,echo.face,"DashSlash",echo.frame,Fade(vesper ? jade : orange,(1-echo.age/.25f)*.4f));
            }
        }
        void DrawSwordAction(Fighter p,Vector2 pos)
        {
            if(p.action==0) return;
            int face=p.face;
            float age=p.actionAge;
            var hand=pos+new Vector2(face*16,-12);
            if(p.action==ArenaSimulation.DodgeAction)
            {
                float fade=1-age/.18f;
                for(int i=0;i<3;i++)
                    Beam(pos+new Vector2(-face*(50+i*12),i*13-16),pos+new Vector2(-face*8,i*13-16),1,fade*.6f);
                return;
            }
            bool ultimate=p.action==ArenaSimulation.UltimateAction;
            float impact=p.action==ArenaSimulation.RushAction?ArenaSimulation.RushImpact:p.action==ArenaSimulation.SlashAction?ArenaSimulation.SlashContact(p):ArenaSimulation.UltimateImpact;
            if(ultimate && age<impact)
            {
                float charge=age/impact;
                Crescent(hand,face,68-38*charge,68-38*charge,-180,180,4,charge);
                Crescent(hand,face,85-41*charge,35-17*charge,-180,180,2,charge*.7f);
                for(int i=0;i<7;i++)
                {
                    float a=i*Mathf.PI*2/7+age*8;
                    var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    Beam(hand+direction*(70-40*charge),hand+direction*(49-29*charge),1.5f,charge);
                }
            }
            if(p.action==ArenaSimulation.RushAction && age>=.12f && age<.4f)
            {
                float fade=1-Mathf.InverseLerp(.22f,.4f,age);
                float reach=ArenaSimulation.RushRange*InkArenaLayout.ScaleX-16;
                Beam(hand+new Vector2(-face*145,12),hand+new Vector2(face*reach,-4),7,fade);
                Crescent(pos+new Vector2(-face*35,15),face,42,52,-90,90,5,fade*.8f);
                BladeSparks(hand,face,age-.12f,reach,fade,14);
                for(int i=0;i<4;i++)
                    Stroke(pos+new Vector2(-face*(90+i*14),i*17-30),pos+new Vector2(face*(20+i*8),i*17-34),2,Fade(orange,fade*.65f));
            }
            float swing=(age-impact+.04f)/.23f;
            if(swing<0 || swing>1) return;
            float strength=Mathf.Sin(Mathf.PI*Mathf.Pow(swing,.65f));
            bool reverse=p.action==ArenaSimulation.SlashAction && p.comboStep==2;
            bool finisher=p.action==ArenaSimulation.SlashAction && p.comboStep==3;
            float head=reverse ? Mathf.Lerp(95,-130,swing) : Mathf.Lerp(-90,135,swing);
            float arcStart=reverse ? head+145 : head-145;
            float reachPixels=(p.action==ArenaSimulation.RushAction?ArenaSimulation.RushRange:ArenaSimulation.SlashRange)*InkArenaLayout.ScaleX-16;
            if(ultimate) reachPixels*=1.35f;
            float height=ultimate?103:73;
            Crescent(hand,face,reachPixels,height,arcStart,head,ultimate?16:finisher?15:11,strength);
            Crescent(hand+new Vector2(-face*7,4),face,reachPixels*.8f,height*.85f,reverse?head+161:head-161,reverse?head+10:head-10,5,strength*.85f);
            Crescent(hand,face,reachPixels*.95f,height*.97f,reverse?head+140:head-140,head,2,strength);
            if(age>=impact) BladeSparks(hand,face,age-impact,reachPixels,strength,ultimate||finisher?22:12);
            if(ultimate || finisher)
                Beam(hand+new Vector2(-face*38,55),hand+new Vector2(face*reachPixels,-65),4,strength);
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
            if (pulse.style > 1) return;
            var pos=World(pulse.x,pulse.y);
            float t=1-pulse.life/.3f, alpha=(1-t)*(1-t);
            Crescent(pos,1,18+t*62,12+t*40,-180,180,4,alpha*.8f);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI*2/16+.37f;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=(17+t*75)*(i%2==0?1:.63f);
                Beam(pos+direction*radius*.35f,pos+direction*radius,i%2==0?5:2,alpha);
            }
            Beam(pos+new Vector2(-46,-29)*(1+t),pos+new Vector2(46,29)*(1+t),5,alpha);
            Beam(pos+new Vector2(-27,37)*(1+t),pos+new Vector2(27,-37)*(1+t),3,alpha);
        }
    }
}
