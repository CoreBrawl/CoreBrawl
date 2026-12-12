using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [Header("Orin combat lab — ink atlases")]
        [SerializeField] Texture2D orinProjectiles;
        [SerializeField] Texture2D orinSigils;
        [SerializeField] Texture2D orinSmashes;
        [SerializeField] Texture2D orinStarCollapse;
        [SerializeField] Texture2D orinFirmament;
        [SerializeField] Texture2D orinBindings;

        // These frames correspond to a two-handed thrust, open palm, raised staff and seal.
        static int OrinCastFrame(Fighter p)
        {
            float t = p.actionAge - ArenaSimulation.OrinRelease(p.comboStep);
            return p.comboStep switch
            {
                1 => t < -.055f ? 18 : t < -.018f ? 15 : t < .14f ? 16 : 17,
                2 => t < -.045f ? 17 : t < .185f ? 12 : 13,
                3 => t < -.055f ? 13 : t < -.018f ? 19 : t < .25f ? 20 : 19,
                _ => t < -.065f ? 19 : t < -.016f ? 13 : t < .21f ? 14 : t < .3f ? 12 : 17
            };
        }

        // Measured center of the staff gem (palm for Twin Orbit) on each pose, relative to World().
        static Vector2 CastFocus(Fighter p)
        {
            var offset = OrinLabPose(p) switch
            {
                12 => new Vector2(28,-15),
                13 => new Vector2(-8,-47),
                14 => new Vector2(3,-50),
                15 => new Vector2(49,-27),
                16 => new Vector2(51,-24),
                17 => new Vector2(38,-22),
                18 => new Vector2(31,-29),
                19 => new Vector2(29,-43),
                _ => new Vector2(28,-51)
            };
            offset.x *= p.face;
            return offset;
        }

        static Rect OrinCell(int index) => new Rect(index%2*.5f, index<2 ? .5f : 0, .5f, .5f);
        static Vector2 SpellPoint(Vector2 point) => InkArenaLayout.World(point.x,point.y);
        static float AngleOf(Vector2 direction) => -Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;

        // The printed circles are centered slightly above the middle of their atlas cells.
        void Sigil(int cell,Vector2 position,float diameter,float angle,float alpha)
        {
            float yOffset = (cell<2 ? .021f : .039f)*diameter;
            var offset = Quaternion.Euler(0,0,-angle)*new Vector3(0,yOffset,0);
            KainCombatArt.Texture(orinSigils,position+(Vector2)offset,diameter,diameter,1,angle,alpha,OrinCell(cell));
        }

        void DrawOrinLabEffects()
        {
            var p = Simulation.state.players[0];
            if (p.action == ArenaSimulation.ArcSparkAction)
            {
                float time = p.actionAge - ArenaSimulation.OrinRelease(p.comboStep);
                if (time < .11f)
                {
                    var focus = World(p.x,p.y)+CastFocus(p);
                    float strength = time<0 ? Mathf.InverseLerp(-.11f,0,time) : 1-time/.11f;
                    Sigil(3,focus,11+strength*34,time*260,strength);
                }
            }

            var spells=Simulation.orinSpells;
            for (int i=0;i<spells.Count;i++)
            {
                var spell=spells[i];
                var pos=SpellPoint(spell.Position);
                float t=spell.Progress;
                switch (spell.kind)
                {
                    case OrinSpellKind.Portal:
                        // Spin in the disc plane, then project it into a horizontal ellipse.
                        var matrix=GUI.matrix;
                        GUI.matrix=matrix*Matrix4x4.TRS(pos,Quaternion.identity,new Vector3(1,.31f,1));
                        float open=Mathf.SmoothStep(0,1,t/.18f)*(1-Mathf.SmoothStep(0,1,(t-.65f)/.35f));
                        Sigil(0,Vector2.zero,151*open,t*148*spell.face,1);
                        Sigil(1,Vector2.zero,172*open,-t*84*spell.face,.85f);
                        GUI.matrix=matrix;
                        break;
                    case OrinSpellKind.Rune:
                        float ring=2*ArenaSimulation.OrinRuneRadius*InkArenaLayout.ScaleY;
                        Sigil(1,pos,ring*(.52f+.48f*Mathf.SmoothStep(0,1,t/.56f)-.18f*t*t),-55*(1-t)*(1-t)*spell.face,1);
                        Sigil(3,pos,21+50*t*t,45*(1-t),t);
                        break;
                    case OrinSpellKind.Impact:
                        float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,1,t));
                        float outwards=1-Mathf.Pow(1-t,3);
                        if (spell.step==4)
                        {
                            Sigil(2,pos,132+147*outwards,spell.face*12*t,fade);
                            Sigil(3,pos,80+94*outwards,0,1-Mathf.SmoothStep(0,1,t*1.85f));
                        }
                        else
                        {
                            float size=spell.step==1 ? 83 : 62;
                            Sigil(3,pos,size*(.54f+.65f*outwards),spell.index*37+spell.step*14,fade);
                        }
                        break;
                    default:
                        DrawOrinMissile(spell,pos);
                        break;
                }
            }
        }

        void DrawOrinMissile(OrinSpell spell,Vector2 pos)
        {
            float t=spell.Progress;
            bool twin=spell.kind==OrinSpellKind.Orbit;
            bool lance=spell.kind==OrinSpellKind.Lance;
            // The two curved trails trace the exact same quadratic arcs used for collision.
            if (twin)
            {
                const int segments=10;
                float from=Mathf.Max(0,t-.58f);
                var previous=SpellPoint(spell.Sample(from));
                for (int i=1;i<=segments;i++)
                {
                    float f=i/(float)segments;
                    var next=SpellPoint(spell.Sample(Mathf.Lerp(from,t,f)));
                    var uv=OrinCell(3);
                    uv.x+=uv.width*(i-1)/segments;
                    uv.width/=segments;
                    var line=next-previous;
                    KainCombatArt.Texture(orinProjectiles,(next+previous)*.5f,line.magnitude+1.6f,43,1,AngleOf(line),.52f+.48f*f,uv);
                    previous=next;
                }
            }
            var direction=(pos-SpellPoint(spell.Sample(t-.04f))).normalized;
            if (direction.sqrMagnitude<.5f) direction=(SpellPoint(spell.end)-pos).normalized;
            float length=twin ? 76 : lance ? 93 : 155;
            float width=twin ? 65 : lance ? 70 : 97;
            float grow=Mathf.SmoothStep(0,1,spell.age/.075f);
            length*=.32f+.68f*grow;
            width*=.62f+.38f*grow;
            // Keep the tip on the collision point while the trail grows out of the focus.
            float tip=twin ? .28f : lance ? .44f : .32f;
            var normal=new Vector2(-direction.y,direction.x);
            var center=pos-direction*(length*tip)-normal*(width*(lance?.005f:.045f));
            KainCombatArt.Texture(orinProjectiles,center,length,width,1,AngleOf(direction),1,OrinCell(lance?2:twin?1:0));
        }
    }
}
