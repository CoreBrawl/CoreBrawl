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
            if (age < .82f) return age < .38f ? 14 : age < .65f ? 13 : 12;
            if (t < -.36f) return age < 1.03f ? 19 : age < 1.34f ? 20 : age < 1.58f ? 14 : age < 1.88f ? 13 : 12;
            if (t < 0) return t < -.21f ? 13 : t < -.071f ? 14 : 19;
            return t < .33f ? 16 : t < .49f ? 15 : 17;
        }

        Fighter OrinCaster()
        {
            if (!KainVfxTimeline.IsDuel(Simulation.state)) return null;
            foreach (var p in Simulation.state.players)
                if (p.job == ArenaSimulation.OrinJob && p.stocks > 0 && p.action == ArenaSimulation.GravityWellAction) return p;
            return null;
        }

        void OrinWellCamera(Fighter p,ref Vector2 center,ref float zoom)
        {
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            if (!p.ultimateConnected) return;
            float focus = Ramp(.42f,.92f,age)*(1-Ramp(.23f,.73f,t));
            float close = Ramp(-.51f,-.035f,t)*(1-Ramp(0,.17f,t));
            float quake = t<0 ? 0 : 1-Ramp(.01f,.32f,t);
            var caster = World(p.x,p.y+.65f);
            var well = SpellPoint(ArenaSimulation.OrinWellCenter(p));
            var target = Vector2.Lerp(caster,well,.58f+.2f*close);
            target.y = Mathf.Max(well.y+6,caster.y-87);
            center = Vector2.Lerp(center,target,focus);
            center += new Vector2(Mathf.Cos(157*t),Mathf.Sin(189*t))*quake*6.4f;
            zoom = Mathf.Lerp(zoom,2.3f+.48f*close-.58f*Ramp(0,.17f,t),focus);
        }

        void OrinStar(int cell,Vector2 center,float width,float height,float angle,float opacity)
        {
            if (opacity<=0 || width<1 || height<1) return;
            // Keep the long vertical ray of the bottom-right star out of the orbit above it.
            Rect uv = OrinCell(cell);
            if (cell==1) { uv.y+=.012f; uv.height-=.012f; }
            KainCombatArt.Texture(orinArt.starCollapse,center,width,height,1,angle,opacity,uv);
        }

        void DrawOrinWell(Fighter p)
        {
            var center = SpellPoint(ArenaSimulation.OrinWellCenter(p));
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            float open = Ramp(ArenaSimulation.OrinWellOpen,.72f,age);
            if (!p.ultimateConnected) open *= 1-Ramp(ArenaSimulation.OrinWellLock,ArenaSimulation.OrinMissEnd,age);
            float collapse = Ramp(-.51f,-.04f,t);
            float pulse = p.ultimateHits==0 ? 0 : 1-Ramp(0,.16f,age-ArenaSimulation.OrinWellPulse(p.ultimateHits-1));
            float spin = p.face*(age*144+collapse*142);
            if (p.ultimateConnected)
            {
                float power = Ramp(.42f,.87f,age)*(1-Ramp(.13f,.57f,t));
                var feet = World(p.x,p.y-.65f);
                OrinSeal(feet,173*power,37,age*119, power);
                OrinStar(1,feet-Vector2.up*59,147,147,age*44,.85f*power);
                OrinStar(3,feet-Vector2.up*42,125,156,0,.42f*power);
            }
            if (t<0)
            {
                float width = 2*ArenaSimulation.OrinWellRadius*InkArenaLayout.ScaleX*open*(1-.87f*collapse);
                float size = width*(.96f+.06f*pulse);
                OrinStar(0,center,size,size,-spin,1);
                OrinStar(1,center,size*1.1f,size*1.1f,spin*.57f,1);
                if (p.ultimateConnected) DrawOrinBonds(p,center,collapse);
                // Orbiting ink fragments accelerate toward the center just before detonation.
                for (int i=0; i<12; i++)
                {
                    float phase = Mathf.Repeat(age*.92f+i*.38197f,1);
                    float a = i*2.4f+p.face*(phase*2.8f+age+collapse*1.4f);
                    var offset = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    float length = (i%3==0 ? 38 : 24)*open*(1-collapse);
                    var point = center+offset*width*(.65f-.34f*phase);
                    KainCombatArt.Texture(orinArt.projectiles,point,length,length*.72f,1,AngleOf(-offset)-p.face*52,
                        Mathf.Sin(phase*Mathf.PI),OrinCell(2));
                }
                return;
            }

            float burst = 1-Mathf.Pow(1-Mathf.Clamp01(t/.39f),4);
            float fade = 1-Ramp(.24f,.61f,t);
            float diameter = 227+212*burst;
            OrinBinding(3,center,diameter*1.86f,diameter*1.71f,spin*.1f,fade);
            OrinBolt(center,Vector2.down,395,215*(1-Ramp(0,.32f,t)),fade);
            OrinStar(2,center,diameter,diameter*.83f,p.face*(burst*13-7),fade);
            OrinStar(2,center,diameter*.81f,diameter*.78f,p.face*(41-burst*17),.77f*fade);
            // Tip the broad orbital ellipse into the same rising diagonal as the concept art.
            OrinStar(1,center,diameter*1.2f,diameter*.32f,p.face*(13+burst*11),fade);
        }

        (WarriorSprite actor,RenderTexture mask,float size) CaptiveArt(Fighter victim) => victim.job switch
        {
            ArenaSimulation.OrinJob => (orinSprite,coreArt.orin,InkArenaLayout.FighterSize),
            ArenaSimulation.VesperJob => (vesperSprite,coreArt.vesper,InkArenaLayout.FighterSize),
            ArenaSimulation.RuanJob => (ruanSprite,coreArt.ruan,InkArenaLayout.FighterSize),
            ArenaSimulation.TaekJob => (taekSprite,coreArt.taek,TaekFighterSize),
            _ => (sprite,coreArt.warrior,InkArenaLayout.FighterSize)
        };

        void DrawOrinCaptive(Fighter caster,Fighter victim)
        {
            var pos = World(victim.x,victim.y);
            var matrix = GUI.matrix;
            float elapsed = caster.actionAge-(caster.ultimateHits==0 ? .36f : ArenaSimulation.OrinWellPulse(caster.ultimateHits-1));
            float recoil = caster.ultimateHits==0 ? 0 : 1-Ramp(0,.16f,elapsed);
            float angle = caster.face*(Mathf.Sin(caster.actionAge*6)*13 + (caster.ultimateHits%2==0 ? 24 : -24)*recoil);
            GUI.matrix = matrix*Matrix4x4.Translate(pos)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pos);
            var (actor,mask,size) = CaptiveArt(victim);
            if (mask!=null)
            {
                for (int i=0; i<8; i++)
                {
                    float a = i*Mathf.PI/4;
                    var edge = pos+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(1.65f+recoil);
                    actor.Draw(edge.x,edge.y+33.8f,size,victim.face,"Hurt",elapsed,paper,mask);
                }
            }
            actor.Draw(pos.x,pos.y+33.8f,size,victim.face,"Hurt",elapsed,Color.white);
            GUI.matrix = matrix;
        }

        void DrawOrinWellHighlights(Fighter p)
        {
            float age = p.actionAge, t = age-ArenaSimulation.OrinWellFinish;
            var center = SpellPoint(ArenaSimulation.OrinWellCenter(p));
            var tip = World(p.x,p.y)+CastFocus(p);
            float charge = Ramp(0,.18f,age)*(1-Ramp(.1f,.42f,t));
            if (!p.ultimateConnected) charge *= 1-Ramp(.76f,1.02f,age);
            OrinStar(3,tip,37,42,age*70,charge);
            if (t<0)
            {
                float start = 1-Ramp(.25f,.59f,age);
                OrinStar(3,center,92,97,age*83,charge*start);
                if (p.ultimateTarget>=0 && p.ultimateHits>0)
                {
                    float since = age-ArenaSimulation.OrinWellPulse(p.ultimateHits-1);
                    var victim = Simulation.state.players[p.ultimateTarget];
                    var contact = World(victim.x,victim.y+.12f);
                    OrinStar(3,contact,131+since*106,115,p.ultimateHits*31,1-Ramp(0,.16f,since));
                }
                float ignition = Ramp(-.33f,-.015f,t);
                OrinStar(3,center,280*ignition,56,0,ignition);
                OrinStar(3,center,54,275*ignition,0,ignition);
                return;
            }
            float flash = 1-Ramp(.09f,.47f,t);
            float scale = 1+Ramp(0,.1f,t)*.17f;
            OrinStar(3,center,450*scale,340*scale,0,flash);
            OrinStar(3,center,195*scale,195*scale,42,flash*.86f);
        }
    }
}
