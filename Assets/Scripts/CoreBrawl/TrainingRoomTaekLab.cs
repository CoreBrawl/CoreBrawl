using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [Header("Taek combo lab")]
        [SerializeField] bool taekComboLab;

        static readonly string[] taekPreviews = {
            "1  THRUST", "2  LOW SWEEP", "3  WHEEL STRIKE", "4  BREAKER", "5  COMBO",
            "6  SIDE", "7  UP", "8  DOWN", "9  ULT", "0  DASH"
        };
        static readonly Color taekBlue = new Color(.14f,.28f,.56f);
        static readonly Color taekHover = new Color(.10f,.18f,.32f);

        // Pixel anchors from the top left of a 384px pose and a 768 x 512 ink cell.
        static readonly (Vector2 tip, Vector2 spark, Vector2 brush, float drive)[] taekHits =
        {
            (new Vector2(366,202), new Vector2(640,253), new Vector2(134,94), 16),
            (new Vector2(366,331), new Vector2(610,318), new Vector2(177,72), 20),
            (new Vector2(347,133), new Vector2(559,138), new Vector2(210,144), 24),
            (new Vector2(360,338), new Vector2(470,411), new Vector2(202,154), 25)
        };

        // Follow the farthest valid contact, independent of player slot, then hold it through knockback.
        float TaekTrailReach(Fighter player)
        {
            float reach = ArenaSimulation.TaekComboReach(player.comboStep);
            if (player.ruanContactAge>0)
                return Mathf.Clamp((player.ruanContactX-player.x)*player.face,0,reach);
            if (player.actionHit) return reach;
            var state = Simulation.state;
            float distance = 0;
            foreach (var other in state.players)
            {
                if (other==player || other.stocks<=0 || other.respawning || other.capturedBy>=0 || other.invincible>0) continue;
                if (ArenaSimulation.InTaekComboRange(player,other.x,other.y))
                    distance = Mathf.Max(distance,(other.x-player.x)*player.face);
            }
            if (distance==0 && state.coreHP>0 && ArenaSimulation.InTaekComboRange(player,state.coreX,state.coreY,.3f))
                distance = Mathf.Clamp((state.coreX-player.x)*player.face,0,reach);
            return distance>0 ? distance : reach;
        }

        void DrawTaekCombo(Fighter player,Vector2 pos,Color tint)
        {
            int step = player.comboStep;
            var hit = taekHits[step-1];
            float contact = ArenaSimulation.TaekComboContact(step);
            float windup = player.actionAge/contact;
            float recovery = Mathf.InverseLerp(contact,ArenaSimulation.TaekComboDuration(step),player.actionAge);
            int pose = !player.actionHit ? (windup < .5f ? 0 : 1) : (recovery < .57f ? 2 : 3);
            int face = player.face;
            const float pixel = TaekFighterSize/384;
            float tip = (hit.tip.x-192)*pixel;
            float distance = TaekTrailReach(player);
            float drive = Mathf.Clamp(distance*InkArenaLayout.ScaleX-tip,0,hit.drive);
            float offset = drive * Ramp(.1f,1,windup)*(1-Ramp(.35f,1,recovery));
            float feet = pos.y+33.8f;
            float extra = Mathf.Max(0,distance*InkArenaLayout.ScaleX-drive-tip);
            var point = new Vector2(pos.x+face*(drive+tip+extra),feet+(hit.tip.y-345.6f)*pixel);
            if (step==2) point.y-=8;
            float progress = Ramp(.36f,1,windup);
            if (progress>0 && recovery<.94f)
            {
                float fade = Ramp(.28f,.94f,recovery);
                var size = hit.brush+new Vector2(extra*.82f,0);
                var oldColor = GUI.color;
                float alpha = player.actionHit && player.ruanContactAge<=0 ? .52f : 1;
                GUI.color = new Color(.96f,.91f,.85f,progress*(1-fade)*alpha);
                DrawTaekTrail(step,face,point,size,progress,fade,extra);
                GUI.color = oldColor;
            }
            var uv = new Rect(pose*.25f,1-step*.25f,.25f,.25f);
            pos.x += face*offset;
            DrawUltimateOutline(player,pos,"Slash",player.actionAge,rollUv:uv,poseMask:coreArt.taekCombo);
            WarriorSprite.DrawCell(taekArt.comboPoses,uv,pos.x,feet,TaekFighterSize,face,tint);
        }

        void DrawTaekTrail(int step,int face,Vector2 point,Vector2 size,float progress,float fade,float extra)
        {
            // Swing a single intact ink arc about its hub. The opposite rotation brings the finisher down.
            Vector2 spark = taekHits[step-1].spark;
            float wind = 1-progress;
            size *= 1-.24f*wind+.055f*fade;
            float x = point.x-face*size.x*spark.x/768;
            float y = point.y-size.y*spark.y/512;
            float angle = step switch { 2 => 7, 3 => 74, 4 => -58, _ => 0 };
            var hub = new Vector2(x+face*size.x*.46f,y+size.y*(step==4 ? .72f : .5f));
            var matrix = GUI.matrix;
            GUI.matrix = matrix*Matrix4x4.Translate(hub)*Matrix4x4.Rotate(Quaternion.Euler(0,0,face*angle*(wind-fade*.14f)))
                *Matrix4x4.Translate(-hub);
            float u = (step-1)%2*.5f;
            var uv = new Rect(face>0 ? u : u+.5f,step<=2 ? .5f : 0,face*.5f,.5f);
            var area = new Rect(face>0 ? x : x-size.x,y,size.x,size.y);
            if (step<=2) area.x-=face*wind*size.x*.48f;
            GUI.DrawTextureWithTexCoords(area,taekArt.comboFx,uv,true);
            GUI.matrix = matrix;

            // Bridge longer reaches with only the dry bristles from the thrust, without a second spark.
            if (step==1 || extra<=0 || progress<.5f) return;
            float length = (extra+12)*progress;
            float height = Mathf.Min(43,length*.72f);
            var trail = new Rect(face>0 ? point.x-length : point.x,point.y-height*.5f,length,height);
            var streak = new Rect(face>0 ? .05f : .39f,.5f,face*.34f,.5f);
            GUI.DrawTextureWithTexCoords(trail,taekArt.comboFx,streak,true);
        }
    }
}
