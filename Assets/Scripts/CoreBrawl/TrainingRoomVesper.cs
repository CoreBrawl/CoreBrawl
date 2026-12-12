using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] Texture2D[] vesperComboPreview;
        [SerializeField] Texture2D[] vesperSmashes;
        [SerializeField] Texture2D eclipseDagger, eclipseSeal, eclipseBreak;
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
            if (keys.iKey.wasPressedThisFrame && labReplay) labReplay = paused = false;
            if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
            if (keys.digit1Key.wasPressedThisFrame) ReplayVesper(1);
            if (keys.digit2Key.wasPressedThisFrame) ReplayVesper(2);
            if (keys.digit3Key.wasPressedThisFrame) ReplayVesper(3);
            if (keys.digit4Key.wasPressedThisFrame) ReplayVesper(4);
            if (keys.digit5Key.wasPressedThisFrame) ReplayVesper(5);
            if (keys.digit6Key.wasPressedThisFrame) ReplayVesper(6);
            if (keys.digit7Key.wasPressedThisFrame) ReplayVesper(7);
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

        // The visible torso sits eight canvas pixels above the fighter collider center.
        Vector2 EclipseCenter(float x,float y) => World(x,y) + Vector2.up*8;

        void DrawVesperLab()
        {
            Box(0,0,1280,720,new Color(.075f,.065f,.06f));
            var matrix = GUI.matrix;
            var player = Simulation.state.players[0];
            var origin = World(labReplay ? 0 : player.x, labReplay ? -1.35f : Mathf.Max(-1.35f,player.y));
            // GUI coordinates grow downward. Leave space above the fighter for jumps.
            var framing = new Vector2(0,-77);
            var cameraFocus = origin + framing;
            bool casting = !labReplay && player.action == ArenaSimulation.CrossSealAction;
            bool sealedTarget = casting && player.ultimateConnected;
            float focus = 0;
            if (sealedTarget)
            {
                float age = player.actionAge;
                focus = Mathf.SmoothStep(0,1,age/ArenaSimulation.EclipseBlink)
                    * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(ArenaSimulation.EclipseFinish+.10f,ArenaSimulation.EclipseEnd,age)));
                var source = World(player.originX,Mathf.Max(-1.35f,player.originY)) + framing;
                var center = EclipseCenter(player.ultimateX,player.ultimateY);
                cameraFocus = Vector2.Lerp(age < ArenaSimulation.EclipseBlink ? source : cameraFocus,center,focus);
            }
            GUI.matrix = matrix * TrainingArenaCamera.Matrix(cameraFocus,1.65f+.51f*focus);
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
                if (labHit >= 5 && labTime < LabDuration)
                {
                    labPose.action = labHit switch
                    {
                        5 => ArenaSimulation.RushAction,
                        6 => ArenaSimulation.UpSmashAction,
                        _ => ArenaSimulation.DownSmashAction
                    };
                    if (labHit == 5) origin.x += labPose.face * (KainComboFxPreview.SideSmashTravel(0,labTime)-1.33f)*InkArenaLayout.ScaleX;
                    if (labHit == 6)
                    {
                        float flight = Mathf.Max(0,labTime-ArenaSimulation.KainContact(5));
                        origin.y -= flight*(13-14*flight)*InkArenaLayout.ScaleY;
                        labPose.vy = 13-28*flight;
                    }
                }
                if (labShowFighter) DrawVesperFighter(labPose,origin,Color.white);
                if (labPose.action == ArenaSimulation.SlashAction) DrawVesperComboPreview(labPose,origin);
                else if (labPose.action != 0) DrawVesperSmash(labPose,origin);
            }
            else
            {
                if (sealedTarget) DrawEclipseSeal(player);
                DrawInkFighter(1);
                if (labShowFighter) DrawInkFighter(0);
                DrawVesperEffects(player);
                foreach (var shot in Simulation.state.shots) DrawVesperBlade(shot);
                foreach (var pulse in Simulation.state.pulses)
                    if (pulse.style == ArenaSimulation.ShadeTrailStyle) DrawShadeBurst(pulse);
                    else DrawSwordImpact(pulse);
            }
            GUI.matrix = matrix;
            if (sealedTarget)
            {
                float finish = player.actionAge - ArenaSimulation.EclipseFinish;
                if (finish >= 0 && finish < .065f) Box(0,0,1280,720,Fade(bladeLight,.27f*(1-finish/.065f)));
            }
            GUILayout.BeginArea(new Rect(16,16,450,290),GUI.skin.box);
            GUILayout.Label("VESPER / COMBO FX LAB");
            GUILayout.Label(casting ? "ECLIPSE BREAK" : player.ultimate ? "I  Eclipse Break   /   READY" : "O  Refill ultimate     R  Reset");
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
            if (GUILayout.Button("5  Side  [K]")) ReplayVesper(5);
            if (GUILayout.Button("6  Up  [W+K]")) ReplayVesper(6);
            if (GUILayout.Button("7  Down  [S+K]")) ReplayVesper(7);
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

        void DrawVesperSmash(Fighter p, Vector2 pos)
        {
            if (p.diving) return;
            int index = ArenaSimulation.KainAttackIndex(p);
            var fx = KainVfxTimeline.Slash(index,p.actionAge);
            if (fx.alpha <= 0) return;
            float t = Mathf.Clamp01((p.actionAge-ArenaSimulation.KainContact(index))/.08f);
            if (index == 4)
            {
                fx.size.x *= Mathf.Lerp(.56f,1.1f,t);
                fx.offset.x = .8f;
            }
            else
            {
                fx.size.y *= Mathf.Lerp(.48f,1.16f,t);
                fx.offset.x = 0;
                fx.offset.y = fx.size.y*.42f;
            }
            KainCombatArt.DrawSlash(vesperSmashes[index-4],pos,fx,p.face,flipY: p.action == ArenaSimulation.UpSmashAction);
        }

        void DrawVesperComboPreview(Fighter p, Vector2 pos)
        {
            int hit = p.comboStep - 1;
            float elapsed = p.actionAge - ArenaSimulation.KainContact(hit);
            float duration = hit == 3 ? .20f : .145f;
            float lead = Mathf.Min(.045f,ArenaSimulation.KainContact(hit));
            if (elapsed <= -lead || elapsed >= duration) return;

            // Draw the leading edge through contact, then erase the trail from the wrist.
            float swing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-lead,.035f,elapsed));
            float release = Mathf.SmoothStep(0,1,Mathf.InverseLerp(duration-.085f,duration,elapsed));
            float alpha = Mathf.Clamp01((elapsed+lead)/.025f) * (1-release);
            float start = .30f*(1-swing) + .72f*release;
            float end = Mathf.Lerp(.43f,1,swing);
            bool rising = hit == 1;
            var uv = rising ? new Rect(0,start,1,end-start) : new Rect(start,0,end-start,1);
            var size = hit switch
            {
                1 => new Vector2(230,252),
                3 => new Vector2(326,250),
                _ => new Vector2(293,206)
            };
            // Rotate around the hand, not the center of the changing visible rectangle.
            float angle = hit switch
            {
                0 => Mathf.Lerp(17,-9,swing),
                1 => Mathf.Lerp(-26,12,swing),
                2 => 0,
                _ => Mathf.Lerp(14,-5,swing)
            };
            var grip = Vector2.Lerp(new Vector2(16,-19),new Vector2(hit==2 ? 55 : 37,-28),swing);
            var offset = new Vector2(rising ? 8 : 20,rising ? -16 : 0);
            offset.x += (uv.center.x-.5f)*size.x;
            offset.y -= (uv.center.y-.5f)*size.y;
            Vector2 center = grip + (Vector2)(Quaternion.Euler(0,0,-angle)*(Vector3)offset);
            center.x *= p.face;
            center += pos;
            float width = size.x*uv.width, height = size.y*uv.height;
            var texture = vesperComboPreview[hit];
            KainCombatArt.Texture(texture,center+Vector2.up,width,height,p.face,angle*p.face,alpha*.75f,uv);
            KainCombatArt.Texture(texture,center+Vector2.down,width,height,p.face,angle*p.face,alpha*.75f,uv);
            KainCombatArt.Texture(texture,center,width,height,p.face,angle*p.face,alpha,uv);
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
            int frame = p.action switch
            {
                ArenaSimulation.CrossSealAction when HasVesperComboPreview => EclipsePose(p),
                ArenaSimulation.RushAction => age < .07f ? 18 : age < .15f ? 19 : age < .31f ? 20 : 21,
                ArenaSimulation.UpSmashAction => age < .12f ? 18 : age < .27f ? 13 : p.vy < 0 ? 5 : 4,
                ArenaSimulation.DownSmashAction => p.diving || age < .09f ? 5 : age < .24f ? 18 : 16,
                _ => -1
            };
            if (HasVesperComboPreview && p.action == ArenaSimulation.SlashAction)
            {
                float elapsed = age - ArenaSimulation.KainContact(p.comboStep-1);
                bool thrust = p.comboStep == 3;
                if (elapsed < -.045f) frame = 12;
                else if (elapsed < 0) frame = thrust ? 19 : 13;
                else if (thrust) frame = elapsed < .085f ? 20 : 21;
                else if (elapsed < .04f) frame = p.comboStep == 2 ? 15 : 14;
                else if (elapsed < (p.comboStep == 4 ? .14f : .09f)) frame = p.comboStep == 2 ? 14 : 15;
                else frame = 16;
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

        static int EclipsePose(Fighter p)
        {
            float t = p.actionAge;
            if (!p.ultimateConnected) return t < ArenaSimulation.EclipseThrow ? 12 : 20;
            if (t < ArenaSimulation.EclipseBlink) return 21;
            if (t >= ArenaSimulation.EclipseFinish) return t < ArenaSimulation.EclipseFinish+.2f ? 20 : 21;
            if (p.ultimateHits == 0 || t >= ArenaSimulation.EclipseFinish-.18f) return 18;
            if (ArenaSimulation.EclipseCutAge(p) > .105f) return 16;
            return (p.ultimateHits % 4) switch { 1 => 14, 2 => 15, 3 => 20, _ => 13 };
        }

        void DrawEclipseSeal(Fighter p)
        {
            float t = p.actionAge;
            if (t >= ArenaSimulation.EclipseFinish) return;
            var center = EclipseCenter(p.ultimateX,p.ultimateY);
            float diameter = Mathf.SmoothStep(48,245,t/.32f) - 38*Mathf.InverseLerp(ArenaSimulation.EclipseFinish-.2f,ArenaSimulation.EclipseFinish,t);
            KainCombatArt.Texture(eclipseSeal,center,diameter,diameter,1,-32*t,1,new Rect(0,0,1,1));
        }

        void DrawEclipseDagger(Vector2 tip,int face,float width,float alpha)
        {
            var center = tip - Vector2.right*(face*width*.48f);
            KainCombatArt.Texture(eclipseDagger,center,width,width/3,face,0,alpha,new Rect(0,0,1,1));
        }

        void DrawEclipseStrike(Fighter p)
        {
            float t = p.actionAge;
            if (!p.ultimateConnected)
            {
                float flight = t-ArenaSimulation.EclipseThrow;
                if (flight < -.065f) return;
                var tip = EclipseCenter(ArenaSimulation.EclipseBladeX(p,t),p.originY);
                float opacity = Mathf.InverseLerp(-.065f,0,flight);
                float width = Mathf.Lerp(64,123,Mathf.InverseLerp(0,.13f,flight));
                DrawEclipseDagger(tip,p.face,width,opacity);
                return;
            }
            var center = EclipseCenter(p.ultimateX,p.ultimateY);
            float finish = t-ArenaSimulation.EclipseFinish;
            if (finish >= 0)
            {
                float fade = 1-Mathf.InverseLerp(.13f,.37f,finish);
                float width = Mathf.SmoothStep(420,540,finish/.12f);
                KainCombatArt.Texture(eclipseBreak,center,width,width*.60f,p.face,0,fade,new Rect(0,0,1,1));
                return;
            }
            if (t < ArenaSimulation.EclipseBlink)
            {
                float fade = 1-t/ArenaSimulation.EclipseBlink;
                DrawEclipseDagger(center,p.face,132,fade);
                JadeStroke(EclipseCenter(p.originX,p.originY),center,3,fade);
            }
            if (p.ultimateHits == 0) return;
            float sinceCut = ArenaSimulation.EclipseCutAge(p);
            float alpha = 1-Mathf.InverseLerp(.055f,.15f,sinceCut);
            float angle = p.ultimateHits switch
            {
                1 => 32, 2 => -36, 3 => 6, 4 => -12,
                5 => -42, 6 => 38, 7 => -8, _ => 0
            };
            int stroke = (p.ultimateHits % 4) switch { 3 => 2, 0 => 3, _ => 0 };
            var texture = vesperComboPreview[stroke];
            var normal = (Vector2)(Quaternion.Euler(0,0,-angle*p.face) * Vector3.up) * .85f;
            var uv = new Rect(0,0,1,1);
            KainCombatArt.Texture(texture,center-normal,310,214,p.face,angle*p.face,alpha*.55f,uv);
            KainCombatArt.Texture(texture,center+normal,310,214,p.face,angle*p.face,alpha*.55f,uv);
            KainCombatArt.Texture(texture,center,310,214,p.face,angle*p.face,alpha,uv);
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
            if (HasVesperComboPreview && (p.action == ArenaSimulation.RushAction ||
                p.action == ArenaSimulation.UpSmashAction || p.action == ArenaSimulation.DownSmashAction))
                DrawVesperSmash(p,pos);
            else if (p.action == ArenaSimulation.CrossSealAction && HasVesperComboPreview)
                DrawEclipseStrike(p);
            else if (p.action == ArenaSimulation.CrossSealAction)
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
