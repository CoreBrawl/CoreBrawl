using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        // Impact points measured in each 627px cell from its top left.
        static readonly Vector2[] ruanSmashAnchors = {
            new Vector2(569,301), new Vector2(411,123), new Vector2(315,465), new Vector2(317,300)
        };

        void RuanStamp(int cell,Vector2 point,float width,float height,int face,float opacity)
        {
            if (opacity<=0 || width<=0 || height<=0) return;
            Vector2 anchor = ruanSmashAnchors[cell]/627f;
            var uv = new Rect(cell%2*.5f,cell<2 ? .5f : 0,.5f,.5f);
            if (face<0) { anchor.x=1-anchor.x; uv.x+=.5f; uv.width=-.5f; }
            var rect = new Rect(point.x-anchor.x*width,point.y-anchor.y*height,width,height);
            var previous = GUI.color;
            GUI.color = new Color(.94f,.86f,.76f,opacity);
            GUI.DrawTextureWithTexCoords(rect,ruanArt.smashFx,uv,true);
            GUI.color = previous;
        }

        void DrawRuanSmash(Fighter player,Color tint)
        {
            int face = player.face;
            float age = player.actionAge;
            var feet = World(player.x,player.y-.65f);
            var contact = World(player.ruanContactX,player.ruanContactY);
            float elapsed = age-player.ruanContactAge;
            float flash = player.ruanContactAge>0 ? 1-Ramp(.025f,.13f,elapsed) : 0;
            const float size = InkArenaLayout.FighterSize;
            const float pixel = size/320;
            int row, column;
            switch (player.action)
            {
                case ArenaSimulation.RushAction:
                {
                    row = 0;
                    float t = age-ArenaSimulation.RuanSideContact;
                    column = t<-.045f ? 0 : t<.17f ? 1 : 2;
                    float thrust = Ramp(-.085f,0,t);
                    float fade = 1-Ramp(.095f,.235f,t);
                    float travel = Mathf.Abs(player.x-player.originX)*InkArenaLayout.ScaleX;
                    var heel = feet+new Vector2(face*(115*pixel+9),-130*pixel);
                    // The trailing end stays near the launch point until the kick retracts.
                    RuanStamp(0,heel,(122+travel)*thrust*fade,160*thrust,face,thrust*fade);
                    break;
                }
                case ArenaSimulation.UpSmashAction:
                {
                    row = 1;
                    float t = age-ArenaSimulation.RuanUpContact;
                    column = t<0 ? 0 : t<.26f ? 1 : 2;
                    var ground = World(player.originX,player.originY-.65f);
                    var fist = feet+new Vector2(face*(column==2 ? 80 : 51)*pixel,-231*pixel);
                    float lift = Ramp(-.055f,0,t);
                    float fade = 1-Ramp(.22f,.41f,t);
                    // The base splash and the raised fist are 453 pixels apart on the sheet.
                    float height = (ground.y-fist.y)*627/453;
                    var tip = Vector2.Lerp(ground,fist,lift);
                    RuanStamp(1,tip,226*lift,height*lift*fade,face,lift*fade);
                    contact.y -= 21;
                    // Bridge a long-range launch to the outside of the rising arc.
                    float gap = (contact.x-fist.x)*face;
                    if (flash>0 && gap>54)
                        DrawRuanBrush(1,face,contact,new Vector2(gap*1.45f,52),0,elapsed/.14f,0,.78f);
                    break;
                }
                default:
                {
                    row = 2;
                    float t = age-ArenaSimulation.RuanDownContact;
                    column = player.diving || t<0 ? 0 : t<.21f ? 1 : 2;
                    if (player.diving || t<0) break;
                    float spread = Ramp(0,.085f,t);
                    float fade = 1-Ramp(.13f,.34f,t);
                    float diameter = 2*ArenaSimulation.RuanDownRadius*InkArenaLayout.ScaleX;
                    var impact = World(player.originX,player.originY-.65f)+new Vector2(face*18*pixel,0);
                    RuanStamp(2,impact,diameter*(1.07f+.11f*spread),(178+86*spread)*fade,face,fade);
                    contact.y += 24;
                    break;
                }
            }

            var uv = new Rect(column/3f,(2-row)/3f,1f/3f,1f/3f);
            DrawUltimateOutline(player,World(player.x,player.y),"DashSlash",age,rollUv:uv,poseMask:coreArt.ruanSmash);
            WarriorSprite.DrawCell(ruanArt.smashPoses,uv,feet.x,feet.y,size,face,tint);
            if (flash<=0) return;
            float burst = 110+48*(1-flash);
            RuanStamp(3,contact,burst,burst,face,flash);
        }
    }
}
