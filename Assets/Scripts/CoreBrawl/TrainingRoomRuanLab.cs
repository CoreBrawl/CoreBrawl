using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [Header("Ruan combo lab")]
        [SerializeField] bool ruanLab;

        const float ruanLabOffset = 1.45f;
        static readonly string[] ruanPreviews = {
            "1  JAB", "2  ELBOW", "3  ROUNDHOUSE", "4  TWIN PALMS", "5  COMBO",
            "6  SIDE", "7  UP", "8  DOWN", "9  ULT", "0  DASH"
        };
        static readonly float[] ruanButtonWidths = { 69, 83, 136, 115, 88, 76, 65, 87, 67, 90 };
        static readonly Color ruanRed = new Color(.72f,.14f,.12f);
        static readonly Color ruanHover = new Color(.44f,.10f,.09f);

        // The body uses 320px cells. Each 768 x 512 ink stamp has its own impact point.
        // Both coordinate systems start at the top left, before facing is applied.
        static readonly (Vector2 limb, Vector2 flash, Vector2 size, float stepIn)[] ruanHits =
        {
            (new Vector2(267,149), new Vector2(630,257), new Vector2(75,49),  3),
            (new Vector2(236,154), new Vector2(537,246), new Vector2(86,61), 15),
            (new Vector2(260,115), new Vector2(636,205), new Vector2(122,92), 15),
            (new Vector2(256,147), new Vector2(410,246), new Vector2(148,99),  9)
        };

        void FrameMeleeLab(Fighter player,Fighter dummy,ref Vector2 center,ref float zoom)
        {
            var from = World(player.x,player.y);
            var to = World(dummy.x,dummy.y);
            var floor = World(0,-1.35f);
            float rise = Mathf.Max(0,floor.y-Mathf.Min(from.y,to.y));
            // Hold the framing through all four strikes. Widen only for jumps and long launches.
            zoom = Mathf.Min(2.85f,Mathf.Min(488/(rise+130),1100/(Mathf.Abs(from.x-to.x)+170)));
            center = new Vector2((from.x+to.x)*.5f,floor.y-26-rise*.5f);
            if (taekComboLab) FrameTaekSmashLab(player,from,to,rise,ref center,ref zoom);
            if (ruanLab && player.action==ArenaSimulation.DownSmashAction)
            {
                float wide = Ramp(0,ArenaSimulation.RuanDownContact,player.actionAge)*(1-Ramp(.30f,ArenaSimulation.RuanDownDuration,player.actionAge));
                center.x = Mathf.Lerp(center.x,from.x,wide);
                zoom = Mathf.Lerp(zoom,Mathf.Min(zoom,2.32f),wide);
            }
        }

        static void FrameTaekSmashLab(Fighter player,Vector2 from,Vector2 to,float rise,ref Vector2 center,ref float zoom)
        {
            float age = player.actionAge;
            float weight, left, right;
            if (player.action==ArenaSimulation.UpSmashAction)
            {
                weight = Ramp(0,ArenaSimulation.TaekUpContact,age)*(1-Ramp(.34f,ArenaSimulation.TaekUpDuration,age));
                center.y -= 12*weight;
                zoom = Mathf.Lerp(zoom,Mathf.Min(zoom,488/(rise+150)),weight);
                return;
            }
            if (player.action==ArenaSimulation.RushAction)
            {
                // Keep the original brush tail and the final tip in view as the fighter dashes.
                float start = InkArenaLayout.World(player.originX,player.originY).x;
                float tail = start-player.face*90;
                float tip = start+player.face*(ArenaSimulation.TaekSideReach*InkArenaLayout.ScaleX+50);
                left = Mathf.Min(tail,tip);
                right = Mathf.Max(tail,tip);
                weight = Ramp(0,ArenaSimulation.TaekSideContact,age)*(1-Ramp(ArenaSimulation.TaekSideEnd,ArenaSimulation.TaekSideDuration,age));
            }
            else if (player.action==ArenaSimulation.DownSmashAction)
            {
                float radius = 1.15f*ArenaSimulation.TaekDownRadius*InkArenaLayout.ScaleX;
                left = from.x-radius;
                right = from.x+radius;
                weight = Ramp(0,ArenaSimulation.TaekDownContact,age)*(1-Ramp(.30f,ArenaSimulation.TaekDownDuration,age));
            }
            else return;
            left = Mathf.Min(left,to.x-80);
            right = Mathf.Max(right,to.x+80);
            center.x = Mathf.Lerp(center.x,(left+right)*.5f,weight);
            zoom = Mathf.Lerp(zoom,Mathf.Min(zoom,1100/(right-left)),weight);
        }

        void DrawMeleeLabFighters(Fighter player,Fighter dummy)
        {
            if (taekComboLab && player.action==ArenaSimulation.TaekDragonAction)
            {
                DrawTaekDragon(player,dummy);
                return;
            }
            if (ruanLab && player.action==ArenaSimulation.RuanStompAction)
            {
                DrawRuanTiger(player,dummy);
                return;
            }
            DrawLabDummy(dummy);
            DrawInkFighter(0);
        }

        void DrawLabDummy(Fighter dummy)
        {
            var target = World(dummy.x,dummy.y);
            // Hold the receiving pose through impact. Recoil starts when the hit stop releases.
            bool impact = dummy.stun>0 && Simulation.state.hitStop>0;
            var hitTint = taekComboLab ? new Color(.10f,.16f,.30f,.88f) : new Color(.24f,.13f,.11f,.88f);
            var dummyTint = Color.Lerp(new Color(.27f,.25f,.23f,.64f),hitTint,Ramp(.03f,.13f,hitFlash));
            float elapsed = dummy.stun>0 ? comboAge : Simulation.state.time;
            sprite.Draw(target.x,target.y+33.8f,InkArenaLayout.FighterSize,dummy.face,
                impact ? "Idle" : sprite.Animation(dummy),elapsed,dummyTint,coreArt.warrior);
        }

        void DrawRuanCombo(Fighter player,Color tint)
        {
            int step = player.comboStep;
            var hit = ruanHits[step-1];
            float contact = ArenaSimulation.RuanComboContact(step);
            float t = player.actionAge-contact;
            float recovery = ArenaSimulation.RuanComboDuration(step)-contact;
            float follow = t/recovery;
            float drive = Ramp(-contact,0,t)*(1-Ramp(.24f,.95f,follow));
            var pos = World(player.x,player.y);
            pos.x += player.face*hit.stepIn*drive;
            float feet = pos.y+33.8f;
            const float size = InkArenaLayout.FighterSize;
            float limb = (hit.limb.x-160)*size/320;
            float distance = RuanTrailReach(player);
            float extension = Mathf.Max(0,distance*InkArenaLayout.ScaleX-hit.stepIn-limb);
            var point = new Vector2(pos.x+player.face*(limb+extension),
                feet+(hit.limb.y-288)*size/320);
            var brush = hit.size+new Vector2(extension*1.15f,extension*.32f);
            // Put the trailing ink behind the head and the contact spark in front of the limb.
            float split = step==4 ? 0 : hit.flash.x/768-.14f;
            if (split>0) DrawRuanBrush(step,player.face,point,brush,t,follow,0,split);
            if (step==2 || step==3)
            {
                int column = t<0 ? 0 : follow<.54f ? 1 : 2;
                var uv = new Rect(column/3f,step==2 ? .5f : 0,1f/3f,.5f);
                DrawUltimateOutline(player,pos,"Slash",0,rollUv:uv,poseMask:coreArt.ruanCombo);
                WarriorSprite.DrawCell(ruanArt.comboPoses,uv,pos.x,feet,size,player.face,tint);
            }
            else
            {
                int frame = step==1
                    ? t<-.045f ? 12 : t<0 ? 13 : follow<.59f ? 14 : 17
                    : t<-.075f ? 18 : t<0 ? 19 : follow<.65f ? 20 : 21;
                DrawUltimateOutline(player,pos,"Slash",0,frame);
                ruanSprite.Draw(pos.x,feet,size,player.face,"Slash",0,tint,frameOverride:frame);
            }
            // At long range, join the limb to the curved strike with the jab's ink trail only.
            if (step>1 && extension>0)
            {
                var trail = new Vector2(extension*1.5f,Mathf.Min(extension,step==4 ? 64 : 44));
                DrawRuanBrush(1,player.face,point,trail,t,follow,0,.78f);
            }
            DrawRuanBrush(step,player.face,point,brush,t,follow,split,1);
        }

        void DrawRuanBrush(int step,int face,Vector2 point,Vector2 brush,float t,float follow,float from,float to)
        {
            var hit = ruanHits[step-1];
            float lead = step==3 ? .07f : .043f;
            if (t<=-lead || follow>=.89f) return;
            // The ink unfurls toward the impact point as the strike lands.
            float reveal = Ramp(-lead,0,t);
            float fade = Ramp(.24f,.89f,follow);
            float start = Mathf.Max(from,fade*.42f);
            float end = Mathf.Min(to,t<0 ? reveal*hit.flash.x/768 : 1);
            if (end<=start) return;
            float scale = 1+.10f*Ramp(0,.55f,follow);
            Vector2 size = brush*scale;
            float x = point.x+face*(start-hit.flash.x/768)*size.x;
            float w = size.x*(end-start);
            var dest = new Rect(face>0 ? x : x-w,point.y-hit.flash.y/512*size.y,w,size.y);
            float u = (step-1)%2*.5f;
            var uv = new Rect(u+(face>0 ? start : end)*.5f,step<=2 ? .5f : 0,face*(end-start)*.5f,.5f);
            var previous = GUI.color;
            GUI.color = new Color(.94f,.86f,.76f,reveal*(1-fade));
            GUI.DrawTextureWithTexCoords(dest,ruanArt.comboFx,uv,true);
            GUI.color = previous;
        }
    }
}
