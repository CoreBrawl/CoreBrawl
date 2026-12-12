using System.Globalization;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite orinSprite;
        static readonly Color amethyst = new Color(.79f,.55f,1);
        static readonly Color amber = new Color(1,.79f,.43f);
        public bool OrinReady => orinSprite != null && orinSprite.IsValid && battleHud != null && battleHud.OrinReady;

        string OrinPose(Fighter p)
        {
            switch (p.action)
            {
                case ArenaSimulation.ArcSparkAction: return "Slash";
                case ArenaSimulation.GravityWellAction:
                case ArenaSimulation.RuneTrapAction:
                case ArenaSimulation.DodgeAction: return "DashSlash";
                default: return orinSprite.Animation(p);
            }
        }

        void DrawOrinFighter(Fighter p,Vector2 pos,Color tint)
        {
            float elapsed = p.action == 0 ? Simulation.state.time : p.actionAge;
            if (p.action == ArenaSimulation.GravityWellAction) elapsed *= .55f;
            if (p.action == ArenaSimulation.DodgeAction) elapsed = .1f;
            orinSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,OrinPose(p),elapsed,tint);
        }

        void RuneLine(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*3,Fade(amethyst,alpha*.25f));
            Stroke(from,to,width,Fade(amber,alpha));
        }

        static Vector2 RunePoint(Vector2 center,Vector2 radius,float angle)
            => center+new Vector2(Mathf.Cos(angle)*radius.x,Mathf.Sin(angle)*radius.y);

        void RuneRing(Vector2 center,Vector2 radius,int sides,float phase,float alpha)
        {
            for (int i=0;i<sides;i++)
            {
                float a = i*Mathf.PI*2/sides+phase;
                float b = (i+1)*Mathf.PI*2/sides+phase;
                RuneLine(RunePoint(center,radius,a),RunePoint(center,radius,b),2.5f,alpha);
            }
        }

        void DrawOrinSpark(Shot shot)
        {
            var pos = World(shot.x,shot.y);
            int direction = shot.vx>0?1:-1;
            RuneRing(pos,new Vector2(13,11),6,Simulation.state.time*12,1);
            for(int i=0;i<4;i++)
                RuneLine(pos+new Vector2(-direction*(24+i*11),i*6-9),pos+new Vector2(direction*10,i*3-4),i==2?4:2,.82f);
        }

        void DrawOrinZone(OrinZone zone)
        {
            if (zone.triggered) return;
            var pos=World(zone.x,zone.y);
            var radius=ZonePixels(zone.radius);
            bool ready = zone.age >= zone.armAt;
            float charge=Mathf.Clamp01(zone.age/zone.armAt);
            RuneRing(pos,radius,28,0,ready?.84f:.3f+.42f*charge);
            RuneRing(pos,radius*(zone.collapse?1-.65f*charge:.48f),6,zone.age*2,.75f);
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3+zone.age*(zone.collapse?4:.8f);
                var rim=RunePoint(pos,radius*.93f,angle);
                var ray=RunePoint(pos,radius*(zone.collapse?.5f+.3f*charge:.77f),angle);
                RuneLine(rim,ray,3,.68f);
            }
        }

        static Vector2 ZonePixels(float radius) => new Vector2(radius*InkArenaLayout.ScaleX,radius*InkArenaLayout.ScaleY);

        void DrawOrinCasting(Fighter p)
        {
            if (p.stocks<=0 || p.actionHit || p.action==0 || p.action==ArenaSimulation.DodgeAction) return;
            var pos=World(p.x,p.y)+new Vector2(p.face*28,-27);
            RuneRing(pos,new Vector2(26,22),6,p.actionAge*10,Mathf.Clamp01(p.actionAge*12));
            if (p.action==ArenaSimulation.RuneTrapAction || p.action==ArenaSimulation.GravityWellAction)
            {
                var center=World(p.ultimateX,p.ultimateY);
                float radius=p.action==ArenaSimulation.GravityWellAction ? 3.25f : 1.65f;
                RuneRing(center,ZonePixels(radius),18,0,.32f);
            }
        }

        void DrawOrinBurst(Pulse pulse)
        {
            var pos=World(pulse.x,pulse.y);
            float time=1-Mathf.Clamp01(pulse.life/.3f);
            var radius=ZonePixels(pulse.radius)*Mathf.Lerp(.4f,1.12f,time);
            RuneRing(pos,radius,24,time*.25f,1-time);
            for(int i=0;i<9;i++)
            {
                float angle=i*Mathf.PI*2/9+.4f;
                RuneLine(RunePoint(pos,radius*.53f,angle),RunePoint(pos,radius,angle),3.5f,1-time);
            }
        }

        void DrawOrinHud(float x,Fighter p)
        {
            battleHud.OrinFighter(x,p);
            string rune = p.specialCD>0 ? "K  "+p.specialCD.ToString("0.0",CultureInfo.InvariantCulture)+"초" : "K  룬 준비";
            Text(rune,x+284,591,105,13,p.specialCD>0 ? paper : amethyst,true);
            Text(p.ultimate ? "I  중력장 준비" : "I  코어 필요",x+284,614,105,13,p.ultimate ? amethyst : paper,true);
        }
    }
}
