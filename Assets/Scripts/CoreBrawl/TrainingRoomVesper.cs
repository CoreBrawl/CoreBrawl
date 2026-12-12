using UnityEngine;
using UnityEngine.InputSystem;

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

        bool labReplay, labLoop, labShowFighter = true;
        int labHit;
        float labTime, labSpeed = 1f;
        readonly Fighter labPose = new Fighter { job = ArenaSimulation.VesperJob, grounded = true };

        static float FullComboDuration => KainComboFxPreview.HitStart(3) + KainComboFxPreview.HitDuration(3);
        float LabDuration => labHit == 0 ? FullComboDuration : KainComboFxPreview.HitDuration(labHit-1);

        void ReplayVesper(int hit)
        {
            labPose.face = Simulation.state.players[0].face;
            labHit = hit;
            labTime = 0;
            bufferedButtons = 0;
            paused = false;
            labReplay = true;
        }

        bool UpdateVesperLab(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame)
            {
                labReplay = paused = false;
                ResetTraining();
                return true;
            }
            if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
            if (keys.digit1Key.wasPressedThisFrame) ReplayVesper(1);
            if (keys.digit2Key.wasPressedThisFrame) ReplayVesper(2);
            if (keys.digit3Key.wasPressedThisFrame) ReplayVesper(3);
            if (keys.digit4Key.wasPressedThisFrame) ReplayVesper(4);
            if (!labReplay) return false;
            if (keys.jKey.wasPressedThisFrame) ReplayVesper(0);
            if (!paused)
            {
                labTime += Time.deltaTime * labSpeed;
                if (labLoop && labTime >= LabDuration + .25f) labTime = 0;
                else if (!labLoop) labTime = Mathf.Min(labTime,LabDuration);
            }
            return true;
        }

        void DrawVesperLab()
        {
            Box(0,0,1280,720,new Color(.075f,.065f,.06f));
            var matrix = GUI.matrix;
            var player = Simulation.state.players[0];
            var origin = World(labReplay ? 0 : player.x, labReplay ? -1.35f : Mathf.Max(-1.35f,player.y));
            GUI.matrix = matrix * TrainingArenaCamera.Matrix(origin + new Vector2(0,-77),1.65f);
            foreach (var platform in ArenaSimulation.Platforms(ArenaSimulation.VesperLabMap,0))
            {
                var left = World(platform.x-platform.w*.5f,platform.y);
                Box(left.x,left.y,platform.w*InkArenaLayout.ScaleX,2,new Color(.7f,.35f,.15f));
            }
            if (labReplay)
            {
                labPose.comboStep = labHit == 0 ? 1+KainComboFxPreview.ActiveHit(labTime) : labHit;
                labPose.actionAge = labHit == 0 ? labTime-KainComboFxPreview.HitStart(labPose.comboStep-1) : labTime;
                labPose.action = labTime < LabDuration ? ArenaSimulation.SlashAction : 0;
                if (labShowFighter) DrawVesperFighter(labPose,origin,Color.white);
                if (labPose.action != 0) DrawVesperComboPreview(labPose,origin);
            }
            else
            {
                if (labShowFighter) DrawInkFighter(0);
                DrawInkFighter(1);
                DrawVesperEffects(player);
                foreach (var shot in Simulation.state.shots) DrawVesperBlade(shot);
                foreach (var pulse in Simulation.state.pulses)
                    if (pulse.style == ArenaSimulation.ShadeTrailStyle) DrawShadeBurst(pulse);
                    else DrawSwordImpact(pulse);
            }
            GUI.matrix = matrix;
            GUILayout.BeginArea(new Rect(16,16,450,225),GUI.skin.box);
            GUILayout.Label("VESPER / COMBO FX LAB");
            GUILayout.Label(labReplay ? "1-4  Single hit     J  Full combo     Space  Pause" : "A/D  Move     W  Jump     S  Drop     J  Combo     R  Reset");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Manual + dummy")) { labReplay = paused = false; bufferedButtons = 0; }
            if (GUILayout.Button("Replay combo")) ReplayVesper(0);
            if (GUILayout.Button(paused ? "Resume" : "Pause")) paused = !paused;
            if (GUILayout.Button("Flip")) { if (labReplay) labPose.face *= -1; else player.face *= -1; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i=1;i<=4;i++) if (GUILayout.Button("Hit "+i)) ReplayVesper(i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            labLoop = GUILayout.Toggle(labLoop,"Auto loop");
            labShowFighter = GUILayout.Toggle(labShowFighter,"Show Vesper");
            GUILayout.EndHorizontal();
            GUILayout.Label($"Speed  {labSpeed:0.00}x");
            labSpeed = GUILayout.HorizontalSlider(labSpeed,.1f,1f);
            GUILayout.Label("Timeline");
            float cursor = labReplay ? Mathf.Min(labTime,LabDuration) : 0;
            float scrub = GUILayout.HorizontalSlider(cursor,0,labReplay ? LabDuration : FullComboDuration);
            if (Mathf.Abs(scrub-cursor) > .001f)
            {
                if (!labReplay) ReplayVesper(0);
                labTime = scrub;
                paused = true;
            }
            GUILayout.EndArea();
        }

        void DrawVesperComboPreview(Fighter p, Vector2 pos)
        {
            var texture = vesperComboPreview[p.comboStep - 1];
            // Stamp on the contact pose. Peel off the trailing edge over the last two ticks.
            float age = p.actionAge - ArenaSimulation.KainContact(p.comboStep-1);
            float duration = (p.comboStep == 4 ? 9f : 7f) / 60f;
            if (texture == null || age < 0 || age >= duration) return;
            bool rising = p.comboStep == 2;
            float width = rising ? 230 : p.comboStep == 4 ? 325 : 295;
            float height = rising ? 255 : p.comboStep == 4 ? 250 : 205;
            float forward = rising ? 45 : 55;
            float lift = rising ? 46 : 29;
            var center = pos + new Vector2(p.face * forward, -lift);
            var rect = new Rect(center.x - width / 2, center.y - height / 2, width, height);
            var uv = p.face > 0 ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            bool breaking = age >= duration - 2f / 60f;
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
                float t = p.actionAge - ArenaSimulation.KainContact(p.comboStep-1);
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
