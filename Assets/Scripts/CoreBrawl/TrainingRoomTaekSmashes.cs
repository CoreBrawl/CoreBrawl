using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        // Contact anchors in each 768 x 512 ink cell, measured from the top left.
        static readonly Vector2[] taekSmashAnchors = {
            new Vector2(697,247), new Vector2(494,34), new Vector2(385,422), new Vector2(384,444)
        };

        void TaekStamp(int cell,Vector2 point,float width,float height,int face,float opacity)
        {
            if (opacity<=0 || width<=0 || height<=0) return;
            var anchor = taekSmashAnchors[cell];
            float u = cell%2*.5f;
            var uv = new Rect(face>0 ? u : u+.5f,cell<2 ? .5f : 0,face*.5f,.5f);
            float x = point.x-face*width*anchor.x/768;
            var area = new Rect(face>0 ? x : x-width,point.y-height*anchor.y/512,width,height);
            var color = GUI.color;
            GUI.color = new Color(.94f,.90f,.85f,opacity);
            GUI.DrawTextureWithTexCoords(area,taekArt.smashFx,uv,true);
            GUI.color = color;
        }

        void DrawTaekSmash(Fighter p,Vector2 pos,Color tint)
        {
            int face = p.face;
            float age = p.actionAge;
            var feet = new Vector2(pos.x,pos.y+33.8f);
            const float pixel = TaekFighterSize/384;
            int row, column;
            switch (p.action)
            {
                case ArenaSimulation.RushAction:
                {
                    row = 0;
                    float t = age-ArenaSimulation.TaekSideContact;
                    column = age<ArenaSimulation.TaekSideStart ? 0 : t<0 ? 1 : t<.18f ? 2 : 3;
                    float drive = Ramp(ArenaSimulation.TaekSideStart,ArenaSimulation.TaekSideContact,age);
                    float fade = 1-Ramp(ArenaSimulation.TaekSideEnd,.40f,age);
                    float travel = Mathf.Abs(p.x-p.originX)*InkArenaLayout.ScaleX;
                    // The wake stretches back to takeoff. Pin its leading star to the staff until contact.
                    float reach = (ArenaSimulation.TaekSideReach-ArenaSimulation.TaekSideTravel)*InkArenaLayout.ScaleX;
                    float extension = p.ruanContactAge>0 ? (p.ruanContactX-p.x)*face*InkArenaLayout.ScaleX : reach;
                    float tip = Mathf.Clamp(extension,(366-192)*pixel,reach)*drive;
                    var end = feet+new Vector2(face*tip,(229-345.6f)*pixel);
                    TaekStamp(0,end,(travel+tip+96)*1.13f*fade,119*drive,face,drive*fade);
                    break;
                }
                case ArenaSimulation.UpSmashAction:
                {
                    row = 1;
                    float t = age-ArenaSimulation.TaekUpContact;
                    column = t<-.05f ? 0 : t<0 ? 1 : t<.29f ? 2 : 3;
                    float lift = Ramp(-.05f,0,t);
                    float fade = 1-Ramp(.22f,.41f,t);
                    // The lower splash stays at launch height as the staff sweeps up.
                    var start = World(p.originX,p.originY-.65f);
                    var tip = feet+new Vector2(face*(274-192)*pixel,(62-345.6f)*pixel);
                    float height = (start.y-tip.y)*512/(470-34);
                    float width = 187+Mathf.Abs(pos.x-start.x)*.65f;
                    TaekStamp(1,Vector2.Lerp(start,tip,lift),width*lift,height*lift*fade,face,lift*fade);
                    if (p.ruanContactAge>0)
                    {
                        // Bridge the outer edge of the arc to the impact, even on a late catch.
                        var contact = World(p.ruanContactX,p.ruanContactY);
                        contact.y -= 17;
                        float gap = contact.x-tip.x;
                        float flash = 1-Ramp(.02f,.115f,age-p.ruanContactAge);
                        TaekStamp(0,contact,Mathf.Max(48,Mathf.Abs(gap)*1.14f),57,
                            gap<0 ? -1 : 1,flash);
                    }
                    break;
                }
                default:
                {
                    row = 2;
                    float t = age-ArenaSimulation.TaekDownContact;
                    column = t<-.08f ? 0 : p.diving || t<0 ? 1 : t<.22f ? 2 : 3;
                    if (p.diving || t<0) break;
                    var impact = World(p.originX,p.originY-.65f);
                    float width = 2*ArenaSimulation.TaekDownRadius*InkArenaLayout.ScaleX;
                    float spread = Ramp(0,.095f,t);
                    float fade = 1-Ramp(.12f,.34f,t);
                    TaekStamp(2,impact,width*(1.04f+.12f*spread),(142+56*spread)*fade,face,fade);
                    // Chips leave the ground after impact, then fall back independently of the brush.
                    float flight = Mathf.Clamp01(t/.35f);
                    float arc = 4*flight*(1-flight);
                    float chips = Ramp(0,.045f,t)*(1-Ramp(.20f,.35f,t));
                    TaekStamp(3,new Vector2(impact.x,impact.y-26*arc),width*(.68f+.51f*Ramp(0,.27f,t)),
                        48+95*arc,face,chips);
                    break;
                }
            }
            var pose = new Rect(column*.25f,(2-row)/3f,.25f,1f/3);
            DrawUltimateOutline(p,pos,"DashSlash",age,rollUv:pose,poseMask:coreArt.taekSmash);
            WarriorSprite.DrawCell(taekArt.smashPoses,pose,feet.x,feet.y,TaekFighterSize,face,tint);
        }
    }
}
