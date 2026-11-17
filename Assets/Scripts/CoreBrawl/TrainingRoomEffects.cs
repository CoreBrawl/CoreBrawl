using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        struct SwordEcho
        {
            public float x, y, age, frame;
            public int face;
        }
        readonly List<SwordEcho> swordEchoes = new List<SwordEcho>(24);
        float echoClock;
        static readonly Color bladeLight = new Color(1f, .96f, .78f);

        void UpdateSwordEffects(float dt)
        {
            for (int i=swordEchoes.Count-1;i>=0;i--)
            {
                var echo=swordEchoes[i]; echo.age+=dt;
                if(echo.age>=.19f) swordEchoes.RemoveAt(i); else swordEchoes[i]=echo;
            }
            echoClock+=dt;
            if(echoClock<.028f) return;
            echoClock=0;
            foreach(var p in Simulation.state.players)
                if(p.action==ArenaSimulation.DodgeAction || p.action==ArenaSimulation.RushAction && p.actionAge>=.12f && p.actionAge<.31f)
                    swordEchoes.Add(new SwordEcho {x=p.x,y=p.y,face=p.face,frame=p.actionAge});
        }

        void Stroke(Vector2 from, Vector2 to, float width, Color color)
        {
            var delta=to-from;
            if(delta.sqrMagnitude<.01f || color.a<=0) return;
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,from);
            Box(from.x,from.y-width*.5f,delta.magnitude+1,width,color);
            GUI.matrix=matrix;
        }
        Color Fade(Color color,float alpha) { color.a=Mathf.Clamp01(alpha); return color; }
        void Beam(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*3,Fade(orange,alpha*.12f));
            Stroke(from,to,width*1.5f,Fade(orange,alpha*.5f));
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
                sprite.Draw(pos.x,pos.y+33.8f,160,echo.face,"DashSlash",echo.frame,Fade(orange,(1-echo.age/.19f)*.35f));
            }
        }
        void DrawSwordAction(Fighter p,Vector2 pos)
        {
            if(p.action==0) return;
            int face=p.face;
            float age=p.actionAge;
            var hand=pos+new Vector2(face*19,-12);
            if(p.action==ArenaSimulation.DodgeAction)
            {
                float fade=1-age/.18f;
                for(int i=0;i<3;i++)
                    Beam(pos+new Vector2(-face*(50+i*12),i*13-16),pos+new Vector2(-face*8,i*13-16),1,fade*.6f);
                return;
            }
            bool ultimate=p.action==ArenaSimulation.UltimateAction;
            float impact=p.action==ArenaSimulation.RushAction?ArenaSimulation.RushImpact:ArenaSimulation.SlashImpact;
            if(ultimate && age<impact)
            {
                float charge=age/impact;
                Crescent(hand,face,54-28*charge,54-28*charge,-180,180,2,charge*.8f);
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
                Beam(hand+new Vector2(-face*145,12),hand+new Vector2(face*150,-4),4,fade);
                for(int i=0;i<4;i++)
                    Stroke(pos+new Vector2(-face*(90+i*14),i*17-30),pos+new Vector2(face*(20+i*8),i*17-34),2,Fade(orange,fade*.65f));
            }
            float swing=(age-impact+.04f)/.23f;
            if(swing<0 || swing>1) return;
            float strength=Mathf.Sin(Mathf.PI*Mathf.Pow(swing,.65f));
            float head=Mathf.Lerp(-90,135,swing);
            float size=ultimate?1.38f:1;
            Crescent(hand,face,132*size,79*size,head-145,head,ultimate?9:6,strength);
            Crescent(hand+new Vector2(-face*12,4),face,113*size,70*size,head-155,head-14,2,strength*.6f);
            if(ultimate)
                Beam(hand+new Vector2(-face*38,55),hand+new Vector2(face*149,-65),4,strength);
        }
        void DrawSwordWave(Shot shot)
        {
            var pos=World(shot.x,shot.y); int face=shot.vx<0?-1:1;
            float shimmer=.88f+.12f*Mathf.Sin(Simulation.state.time*34);
            Crescent(pos,face,39,74,-100,100,10,shimmer);
            Crescent(pos+new Vector2(-face*17,0),face,35,65,-94,94,4,.75f);
            for(int i=0;i<5;i++)
            {
                float y=(i-2)*19;
                Beam(pos+new Vector2(-face*(88+12*Mathf.Sin(i*4)),y),pos+new Vector2(face*20,y*.8f),i==2?3:1.5f,.7f);
            }
        }
        void DrawSwordImpact(Pulse pulse)
        {
            // Styles 0/1 are actual contact sparks; style 2 is the warrior's empty swing.
            if(pulse.style>1) return;
            var pos=World(pulse.x,pulse.y);
            float t=1-pulse.life/.3f, alpha=(1-t)*(1-t);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI*2/10+.37f;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=(17+t*75)*(i%2==0?1:.63f);
                Beam(pos+direction*radius*.35f,pos+direction*radius,i%2==0?3:1.5f,alpha);
            }
            Beam(pos+new Vector2(-46,-29)*(1+t),pos+new Vector2(46,29)*(1+t),5,alpha);
            Beam(pos+new Vector2(-27,37)*(1+t),pos+new Vector2(27,-37)*(1+t),3,alpha);
        }
    }
}
