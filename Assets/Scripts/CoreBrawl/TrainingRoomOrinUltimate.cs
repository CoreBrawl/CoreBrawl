using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        // Both phases use the simulation clock so the pose, pull, screen shake and flash share hit-stop.
        static int OrinWellPose(float age)
        {
            float t = age - ArenaSimulation.OrinWellFinish;
            if (age < .24f) return age < .075f ? 18 : age < .15f ? 19 : 20;
            if (t < -.36f) return age < .38f ? 14 : age < .52f ? 13 : 12;
            if (t < 0) return t < -.21f ? 13 : t < -.071f ? 14 : 19;
            return t < .37f ? 20 : t < .49f ? 19 : 17;
        }

        void OrinWellCamera(Fighter p,ref Vector2 center,ref float zoom)
        {
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            float focus = Ramp(0,.48f,age)*(1-Ramp(.1f,.64f,t));
            float close = Ramp(-.33f,-.035f,t)*(1-Ramp(0,.16f,t));
            float quake = t<0 ? 0 : 1-Ramp(.02f,.25f,t);
            var caster = World(p.x,p.y+.65f);
            var well = World(p.ultimateX,p.ultimateY);
            var target = Vector2.Lerp(caster,well,.58f);
            // Keep the outer orbit below the header without losing the caster on high casts.
            target.y = Mathf.Max(well.y-2,caster.y-106);
            center = Vector2.Lerp(center,target,focus);
            center += new Vector2(Mathf.Cos(157*t),Mathf.Sin(189*t))*quake*4.6f;
            zoom = Mathf.Lerp(zoom,1.95f+.19f*close-.16f*Ramp(0,.16f,t),focus);
            Box(0,0,1280,720,Fade(ink,focus*(.22f+.15f*close)));
            if (quake>0) Box(0,0,1280,720,Fade(paper,.47f*quake*quake));
        }

        void OrinStar(int cell,Vector2 center,float width,float height,float angle,float opacity)
        {
            if (opacity<=0 || width<1 || height<1) return;
            // Keep the long vertical ray of the bottom-right star out of the orbit above it.
            Rect uv = OrinCell(cell);
            if (cell==1) { uv.y+=.012f; uv.height-=.012f; }
            KainCombatArt.Texture(orinStarCollapse,center,width,height,1,angle,opacity,uv);
        }

        void DrawOrinWell(Fighter p)
        {
            var center = World(p.ultimateX,p.ultimateY);
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            float open = Ramp(ArenaSimulation.OrinWellOpen,.72f,age);
            float collapse = Ramp(-.3f,0,t);
            float pulse = p.ultimateHits==0 ? 0 : 1-Ramp(0,.16f,age-ArenaSimulation.OrinWellPulse(p.ultimateHits-1));
            float spin = p.face*(age*144+collapse*142);
            if (t<0)
            {
                float width = 2*ArenaSimulation.OrinWellRadius*InkArenaLayout.ScaleX*open*(1-.87f*collapse);
                float size = width*(.96f+.06f*pulse);
                OrinStar(0,center,size,size,-spin,1);
                OrinStar(1,center,size*1.1f,size*1.1f,spin*.57f,1);
                // Orbiting ink fragments accelerate toward the center just before detonation.
                for (int i=0; i<12; i++)
                {
                    float phase = Mathf.Repeat(age*.92f+i*.38197f,1);
                    float a = i*2.4f+p.face*(phase*2.8f+age+collapse*1.4f);
                    var offset = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    float length = (i%3==0 ? 38 : 24)*open*(1-collapse);
                    var point = center+offset*width*(.65f-.34f*phase);
                    KainCombatArt.Texture(orinProjectiles,point,length,length*.72f,1,AngleOf(-offset)-p.face*52,
                        Mathf.Sin(phase*Mathf.PI),OrinCell(2));
                }
                return;
            }

            float burst = 1-Mathf.Pow(1-Mathf.Clamp01(t/.39f),4);
            float fade = 1-Ramp(.24f,.61f,t);
            float diameter = 185+159*burst;
            OrinStar(2,center,diameter,diameter*.83f,p.face*(burst*13-7),fade);
            OrinStar(2,center,diameter*.81f,diameter*.78f,p.face*(41-burst*17),.77f*fade);
            // Tip the broad orbital ellipse into the same rising diagonal as the concept art.
            OrinStar(1,center,diameter*1.2f,diameter*.32f,p.face*(13+burst*11),fade);
        }

        void DrawOrinCaptive(Fighter caster,Fighter dummy)
        {
            var pos = World(dummy.x,dummy.y);
            var matrix = GUI.matrix;
            float elapsed = caster.actionAge-(caster.ultimateHits==0 ? .36f : ArenaSimulation.OrinWellPulse(caster.ultimateHits-1));
            float recoil = caster.ultimateHits==0 ? 0 : 1-Ramp(0,.16f,elapsed);
            float angle = caster.face*(Mathf.Sin(caster.actionAge*6)*13 + (caster.ultimateHits%2==0 ? 24 : -24)*recoil);
            GUI.matrix = matrix*Matrix4x4.Translate(pos)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pos);
            if (coreArt.warrior!=null)
            {
                for (int i=0; i<8; i++)
                {
                    float a = i*Mathf.PI/4;
                    var edge = pos+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(1.65f+recoil);
                    sprite.Draw(edge.x,edge.y+33.8f,InkArenaLayout.FighterSize,dummy.face,"Hurt",elapsed,paper,coreArt.warrior);
                }
            }
            sprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,dummy.face,"Hurt",elapsed,Color.white);
            GUI.matrix = matrix;
        }

        void DrawOrinWellHighlights(Fighter p)
        {
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            var center = World(p.ultimateX,p.ultimateY);
            var tip = World(p.x,p.y)+CastFocus(p);
            float charge = Ramp(0,.18f,age)*(1-Ramp(.1f,.42f,t));
            OrinStar(3,tip,37,42,age*70,charge);
            if (t<0)
            {
                float start = 1-Ramp(.25f,.59f,age);
                OrinStar(3,center,92,97,age*83,charge*start);
                if (p.ultimateTarget==1 && p.ultimateHits>0)
                {
                    float since = age-ArenaSimulation.OrinWellPulse(p.ultimateHits-1);
                    var victim = Simulation.state.players[1];
                    var contact = World(victim.x,victim.y+.12f);
                    OrinStar(3,contact,98+since*125,86,p.ultimateHits*31,1-Ramp(0,.14f,since));
                }
                float ignition = Ramp(-.19f,0,t);
                OrinStar(3,center,84,52+120*ignition,0,ignition);
                return;
            }
            float flash = 1-Ramp(.09f,.47f,t);
            float scale = 1+Ramp(0,.1f,t)*.17f;
            OrinStar(3,center,345*scale,239*scale,0,flash);
            OrinStar(3,center,195*scale,195*scale,42,flash*.86f);
        }
    }
}
