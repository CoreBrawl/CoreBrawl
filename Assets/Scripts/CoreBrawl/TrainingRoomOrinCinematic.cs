using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        static float OrinSkyAlpha(float age) => Ramp(ArenaSimulation.OrinGrabStart,.68f,age)
            *(1-Ramp(ArenaSimulation.OrinWellFinish+.27f,ArenaSimulation.OrinWellEnd,age));

        void DrawOrinSky(Fighter p,bool wide=false)
        {
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            if (!p.ultimateConnected)
            {
                Box(0,0,1280,720,Fade(ink,.19f*Ramp(0,.4f,age)*(1-Ramp(.76f,ArenaSimulation.OrinMissEnd,age))));
                return;
            }
            float fade = OrinSkyAlpha(age);
            float lift = Ramp(.42f,1.35f,age);
            float tension = Ramp(-.53f,0,t)*(1-Ramp(0,.14f,t));
            float scale = 1.09f+.08f*tension;
            KainCombatArt.Texture(orinArt.firmament,new Vector2(640,333+54*lift),1280*scale,720*scale,1,0,fade,new Rect(0,0,1,1));
            // Keep small ink silhouettes readable against the dark edges of the sky.
            if (wide) Box(0,0,1280,720,Fade(amethyst,.12f*fade));
            for (int i=0; i<36; i++)
            {
                float x = Mathf.Repeat(i*489.07f+age*(6+i%4)*p.face,1280);
                float y = Mathf.Repeat(i*223.7f+lift*(32+i%7*11),720);
                float glow = .55f+.42f*Mathf.Sin(i*13+age*4);
                float size = i%5==0 ? 18 : 8;
                OrinStar(3,new Vector2(x,y),size,size*1.36f,i*81,glow*fade);
            }
            // A short breath in the dark, then a single held paper-white impact frame.
            Box(0,0,1280,720,Fade(ink,.62f*tension*fade));
            if (t>=0) Box(0,0,1280,720,Fade(paper,.93f*(1-Ramp(.02f,.155f,t))));
        }

        void DrawOrinBars(Fighter caster)
        {
            float bar = 32*OrinSkyAlpha(caster.actionAge);
            Box(0,0,1280,bar,ink);
            Box(0,720-bar,1280,bar,ink);
        }

        void OrinBinding(int cell,Vector2 center,float w,float h,float angle,float opacity)
        {
            if (w<1 || h<1 || opacity<=0) return;
            KainCombatArt.Texture(orinArt.bindings,center,w,h,1,angle,opacity,OrinCell(cell));
        }

        // Local sprite points down. Its tip lands on the center of the victim.
        void OrinBolt(Vector2 contact,Vector2 outward,float distance,float width,float opacity)
        {
            OrinBinding(1,contact+outward*(distance*.48f),width,distance,AngleOf(-outward)+90,opacity);
        }

        void DrawOrinBonds(Fighter p,Vector2 center,float collapse)
        {
            float age=p.actionAge;
            var victim=Simulation.state.players[p.ultimateTarget];
            var contact=World(victim.x,victim.y+.09f);
            float grow=Ramp(.42f,.91f,age);
            float seal=grow*(1-.67f*collapse);
            float spin=(36*(1-grow)+15*Mathf.Sin(age*3)+88*collapse)*p.face;
            OrinBinding(2,center,268*seal,268*seal,spin,1);
            OrinStar(1,center,326*seal,326*seal,-spin,.8f);
            for (int i=0; i<4; i++)
            {
                float since=age-ArenaSimulation.OrinWellPulse(i);
                float light=Ramp(-.11f,0,since)*(1-Ramp(0,.17f,since));
                float angle=(45+i*90-spin)*Mathf.Deg2Rad;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var anchor=center+dir*(99*seal);
                float extend=Ramp(.44f+i*.045f,.75f+i*.045f,age);
                var end=Vector2.Lerp(contact,anchor,extend);
                var line=end-contact;
                float length=line.magnitude;
                // Four restraints tighten independently while the engraved ring turns.
                OrinBinding(0,(end+contact)*.5f,length*1.05f,Mathf.Min(94,length)*(.85f+.42f*light),
                    AngleOf(line),extend*(1-collapse));
                OrinStar(3,anchor,23+light*69,32+light*88,spin,seal);
                if (light>0)
                {
                    OrinBolt(contact,dir,315,122*light,light);
                    OrinBinding(3,contact,164,164,spin,.86f*light);
                }
            }
            float charge=Ramp(-.32f,-.03f,age-ArenaSimulation.OrinWellFinish);
            if (charge>0) OrinBolt(center,Vector2.down,248,49*charge,charge);
        }
    }
}
