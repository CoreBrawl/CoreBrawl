using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite orinSprite;
        Texture2D orinRoll, orinHurt, orinDash;
        const float orinDashPose = .1f;
        static readonly Color amethyst = new Color(.79f,.55f,1);
        static readonly Color amber = new Color(1,.79f,.43f);
        public bool OrinReady => orinSprite != null && orinSprite.IsValid && orinRoll != null && orinHurt != null
            && battleHud != null && battleHud.OrinReady;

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
            if (KainCombatArt.DrawSpecialPose(p,Simulation.state,pos,orinRoll,orinHurt,tint)) return;
            float elapsed = p.action == 0 ? Simulation.state.time : p.actionAge;
            if (p.action == ArenaSimulation.GravityWellAction) elapsed *= .55f;
            if (p.action == ArenaSimulation.DodgeAction)
            {
                DrawOrinDash(p,pos);
                elapsed = orinDashPose;
            }
            int frame = orinLab ? OrinLabPose(p) : -1;
            orinSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,OrinPose(p),elapsed,tint,frameOverride:frame);
        }

        void DrawOrinDash(Fighter p,Vector2 pos)
        {
            float t = p.actionAge / ArenaSimulation.OrinDashDuration;
            float fade = 1 - Ramp(.6f,1,t);
            // Anchor the wide end at the cloak, including when rising or falling.
            var direction = new Vector2(p.face*Mathf.Abs(p.vx)*InkArenaLayout.ScaleX,-p.vy*InkArenaLayout.ScaleY).normalized;
            float angle = Mathf.Atan2(-direction.y,Mathf.Abs(direction.x))*Mathf.Rad2Deg*p.face;
            float length = Mathf.Lerp(70,184,Ramp(0,.65f,t));
            var center = pos + Vector2.down*7 - direction*(length*.5f-4);
            KainCombatArt.Texture(orinDash,center,length,38+27*fade,p.face,angle,fade,new Rect(0,0,1,1));
        }

        void DrawOrinEcho(SwordEcho echo,Vector2 pos)
        {
            float t = echo.age/.25f;
            orinSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,echo.face,"DashSlash",orinDashPose,
                Fade(amethyst,.4f*(1-Ramp(0,.7f,t))));
            // The glints stay on the path after the brush trail has cleared.
            float light = Ramp(.08f,.32f,t)*(1-Ramp(.35f,1,t));
            if (light <= 0) return;
            float phase = echo.frame*68;
            var spark = pos + new Vector2(-echo.face*13,Mathf.Sin(phase)*17-8-t*9);
            float size = (19+Mathf.Cos(phase)*5)*light;
            // Sample the isolated four-point star below the left stroke of Sprite_OrinDash.
            var star = new Rect(.203f,.174f,.046f,.08f);
            KainCombatArt.Texture(orinDash,spark,size*.8f,size,echo.face,echo.face*(58+24*t),light,star);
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
    }
}
