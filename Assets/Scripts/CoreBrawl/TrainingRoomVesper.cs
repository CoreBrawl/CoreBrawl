using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] Texture2D[] vesperComboPreview;
        bool HasVesperComboPreview => vesperComboPreview != null && vesperComboPreview.Length == 4;

        void Start()
        {
            if (!HasVesperComboPreview) return;
            SelectedJob = ArenaSimulation.VesperJob;
            BotEnabled = false;
            EnterRoom();
        }

        void DrawVesperComboPreview(Fighter p, Vector2 pos)
        {
            var texture = vesperComboPreview[p.comboStep - 1];
            // Stamp on the contact pose. Peel off the trailing edge in the last tick.
            float age = p.actionAge - ArenaSimulation.VesperPreviewContact;
            float duration = (p.comboStep == 4 ? 4f : 3f) / 60f;
            if (texture == null || age < 0 || age >= duration) return;
            bool rising = p.comboStep == 2;
            float width = rising ? 230 : p.comboStep == 4 ? 325 : 295;
            float height = rising ? 255 : p.comboStep == 4 ? 250 : 205;
            float forward = rising ? 45 : 55;
            float lift = rising ? 46 : 29;
            var center = pos + new Vector2(p.face * forward, -lift);
            var rect = new Rect(center.x - width / 2, center.y - height / 2, width, height);
            var uv = p.face > 0 ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            bool breaking = age >= duration - 1f / 60f;
            if (breaking && rising)
            {
                rect.height *= .55f;
                uv.y = .45f;
                uv.height = .55f;
            }
            else if (breaking && p.comboStep != 4)
            {
                if (p.face > 0) rect.x += width * .45f;
                rect.width *= .55f;
                uv.x += uv.width * .45f;
                uv.width *= .55f;
            }
            Color previous = GUI.color;
            GUI.color = new Color(1, 1, 1, breaking ? .5f : 1f);
            // Offset the underlying ink impressions by one canvas pixel to keep thin bristles legible.
            GUI.DrawTextureWithTexCoords(new Rect(rect.x - 1, rect.y - 1, rect.width, rect.height), texture, uv);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), texture, uv);
            GUI.DrawTextureWithTexCoords(rect, texture, uv);
            GUI.color = previous;
        }

        WarriorSprite vesperSprite;
        static readonly Color jade = new Color(.22f,.92f,.7f);
        public bool VesperReady => vesperSprite != null && vesperSprite.IsValid;
        string FighterAnimation(Fighter p)
        {
            if (p.job == ArenaSimulation.OrinJob) return OrinPose(p);
            if (p.job == ArenaSimulation.RuanJob) return RuanPose(p);
            if (p.job == ArenaSimulation.TaekJob) return TaekPose(p);
            return (p.job == ArenaSimulation.VesperJob ? vesperSprite : sprite).Animation(p);
        }

        void DrawVesperFighter(Fighter p,Vector2 pos,Color tint)
        {
            string pose = vesperSprite.Animation(p);
            float age = p.action == 0 ? Simulation.state.time : p.actionAge;
            switch (p.action)
            {
                case ArenaSimulation.MarkCastAction:
                case ArenaSimulation.ShadeStepAction:
                    pose = "DashSlash";
                    break;
                case ArenaSimulation.CrossSealAction:
                    pose = "Slash";
                    age *= .42f;
                    break;
            }
            int frame = -1;
            if (HasVesperComboPreview && p.action == ArenaSimulation.SlashAction)
            {
                int contactPose = p.comboStep switch { 2 => 13, 3 => 20, 4 => 15, _ => 14 };
                float t = p.actionAge - ArenaSimulation.VesperPreviewContact;
                frame = t < -.033f ? (p.comboStep == 3 ? 18 : 12)
                    : t < 0 ? (p.comboStep == 3 ? 19 : 13)
                    : t < .075f ? contactPose : p.comboStep == 3 ? 21 : 16;
            }
            vesperSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,pose,age,tint,null,frame);
        }

        void JadeStroke(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*2.8f,Fade(jade,alpha*.26f));
            Stroke(from,to,width,Fade(new Color(.77f,1,.91f),alpha));
        }

        void JadeLoop(Vector2 center,float horizontal,float vertical,float alpha)
        {
            for (int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12, b=(i+1)*Mathf.PI/12;
                var from=center+new Vector2(Mathf.Cos(a)*horizontal,Mathf.Sin(a)*vertical);
                var to=center+new Vector2(Mathf.Cos(b)*horizontal,Mathf.Sin(b)*vertical);
                JadeStroke(from,to,2.5f,alpha);
            }
        }

        void DrawVesperBlade(Shot shot)
        {
            var pos=World(shot.x,shot.y);
            int face=shot.vx>0?1:-1;
            JadeStroke(pos-new Vector2(face*38,0),pos+new Vector2(face*14,0),3,.85f);
            JadeStroke(pos+new Vector2(-face*7,-7),pos+new Vector2(face*14,0),4,1);
            JadeStroke(pos+new Vector2(-face*7,7),pos+new Vector2(face*14,0),4,1);
        }

        void DrawVesperMark(Fighter p,Vector2 pos)
        {
            if (p.vesperMark<=0) return;
            var anchor=pos+new Vector2(2,-94);
            float fade=Mathf.Clamp01(p.vesperMark*4);
            for (int i=0;i<4;i++)
            {
                float a=i*Mathf.PI/2, b=(i+1)*Mathf.PI/2;
                JadeStroke(anchor+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*12,
                    anchor+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*12,2,fade);
            }
        }

        void DrawVesperEffects(Fighter p)
        {
            if (p.stocks<=0 || p.respawning) return;
            var pos=World(p.x,p.y);
            if (p.action == ArenaSimulation.CrossSealAction)
            {
                var center=World(p.ultimateX,p.ultimateY);
                float radius=p.ultimateConnected?2.6f:2.15f;
                float x=radius*InkArenaLayout.ScaleX, y=radius*InkArenaLayout.ScaleY;
                float progress=Mathf.Clamp01(p.actionAge/ArenaSimulation.SealContact);
                if (p.actionAge < ArenaSimulation.SealContact)
                {
                    JadeLoop(center,x,y,.45f+.4f*progress);
                    JadeLoop(center,x*(1-.4f*progress),y*(1-.4f*progress),.3f);
                }
                else
                {
                    float fade=1-Mathf.InverseLerp(ArenaSimulation.SealContact,.56f,p.actionAge);
                    JadeStroke(center+new Vector2(-x,-y*.8f),center+new Vector2(x,y*.8f),10,fade);
                    JadeStroke(center+new Vector2(-x,y*.8f),center+new Vector2(x,-y*.8f),10,fade);
                }
            }
            else if (p.action == ArenaSimulation.SlashAction && HasVesperComboPreview)
                DrawVesperComboPreview(p, pos);
            else if (p.action == ArenaSimulation.SlashAction && p.actionAge>=.055f && p.actionAge<.22f)
            {
                float t=Mathf.InverseLerp(.055f,.22f,p.actionAge);
                float reverse=p.comboStep==2?-1:1, reach=ArenaSimulation.BasicReach*InkArenaLayout.ScaleX;
                for (int i=0;i<18;i++)
                {
                    float a=reverse*(t*1.75f-1.6f+i*.10f);
                    float b=a+reverse*.10f;
                    var from=pos+new Vector2(p.face*(12+Mathf.Cos(a)*reach*.8f),Mathf.Sin(a)*43);
                    var to=pos+new Vector2(p.face*(12+Mathf.Cos(b)*reach*.8f),Mathf.Sin(b)*43);
                    JadeStroke(from,to,5*Mathf.Sin(Mathf.PI*(i+.5f)/18),Mathf.Sin(t*Mathf.PI));
                }
            }
            else if (p.action == ArenaSimulation.DodgeAction)
            {
                float fade=1-Mathf.Clamp01(p.actionAge/.14f);
                for (int i=0;i<3;i++)
                    JadeStroke(pos+new Vector2(-p.face*(60+i*13),i*15-15),pos+new Vector2(-p.face*12,i*15-15),2,fade);
            }
        }

        void DrawShadeBurst(Pulse pulse)
        {
            var pos=World(pulse.x,pulse.y);
            float age=1-pulse.life/.3f;
            JadeLoop(pos,16+age*42,10+age*28,1-age);
            for (int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                JadeStroke(pos+dir*(12+age*32),pos+dir*(22+age*45),2,1-age);
            }
        }

        void DrawVesperHud(float x,Fighter p,Fighter target)
        {
            if (!battleHud.VesperReady) return;
            battleHud.VesperFighter(x,p);
            string bladeState = target.vesperMark > 0
                ? "K  표식 " + target.vesperMark.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture) + "초"
                : p.specialCD > 0
                    ? "K  " + p.specialCD.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture) + "초"
                    : "K  투척 준비";
            Text(bladeState,x+284,591,106,13,target.vesperMark>0 || p.specialCD<=0 ? jade : paper,true);
            Text(p.ultimate ? "I  궁극기 준비" : "I  코어 필요",x+284,614,104,13,p.ultimate ? jade : paper,true);
        }
    }
}
