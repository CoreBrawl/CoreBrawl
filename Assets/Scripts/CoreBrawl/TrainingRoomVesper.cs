using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool vesperLab;
        VesperCombatArt vesperArt;

        bool labReplay, labLoop, labShowFighter = true;
        int labHit;
        float labTime, labSpeed = 1f;
        readonly Fighter labPose = new Fighter { job = ArenaSimulation.VesperJob, grounded = true };

        static float FullComboDuration => KainVfxTimeline.KainHitStart(3) + ArenaSimulation.KainHitDuration(3);
        float LabDuration => labHit == 0 ? FullComboDuration : ArenaSimulation.KainHitDuration(labHit-1);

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
        Vector2 EclipseCenter(float x,float y) => World(x,y) - Vector2.up*8;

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
            if (casting) Box(0,0,InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight,new Color(.025f,.02f,.015f,ultimateDim));
            if (sealedTarget)
            {
                var arena=GUI.matrix;
                GUI.matrix=matrix;
                DrawBladeBackdrop(player);
                GUI.matrix=arena;
            }
            if (labReplay)
            {
                labPose.comboStep = labHit == 0 ? 1+KainVfxTimeline.KainActiveHit(labTime) : labHit;
                labPose.actionAge = labHit == 0 ? labTime-KainVfxTimeline.KainHitStart(labPose.comboStep-1) : labTime;
                labPose.action = labTime < LabDuration ? ArenaSimulation.SlashAction : 0;
                if (labHit >= 5 && labTime < LabDuration)
                {
                    labPose.action = labHit switch
                    {
                        5 => ArenaSimulation.RushAction,
                        6 => ArenaSimulation.UpSmashAction,
                        _ => ArenaSimulation.DownSmashAction
                    };
                    if (labHit == 5) origin.x += labPose.face * (ArenaSimulation.KainSideSmashTravel(0,labTime)-1.33f)*InkArenaLayout.ScaleX;
                    if (labHit == 6)
                    {
                        float flight = Mathf.Max(0,labTime-ArenaSimulation.KainContact(5));
                        origin.y -= flight*(13-14*flight)*InkArenaLayout.ScaleY;
                        labPose.vy = 13-28*flight;
                    }
                }
                if (labShowFighter) DrawVesperFighter(labPose,origin,Color.white);
                if (labPose.action == ArenaSimulation.SlashAction) DrawVesperCombo(labPose,origin);
                else if (labPose.action != 0) DrawVesperSmash(labPose,origin);
            }
            else
            {
                DrawSwordEchoes();
                if (sealedTarget) DrawEclipseSeal(player);
                DrawInkFighter(1,sealedTarget);
                if (labShowFighter) DrawInkFighter(0,sealedTarget);
                DrawVesperEffects(player);
                foreach (var pulse in Simulation.state.pulses)
                    if (pulse.style == ArenaSimulation.ShadeTrailStyle) DrawShadeBurst(pulse);
                    else DrawSwordImpact(pulse);
            }
            GUI.matrix = matrix;
            if (sealedTarget) { DrawEclipseFlash(player); BladeInk.Bars(player.actionAge,true); }
            GUILayout.BeginArea(new Rect(16,16,450,290),GUI.skin.box);
            GUILayout.Label("VESPER / COMBO FX LAB");
            GUILayout.Label(casting ? "ECLIPSE BREAK" : player.ultimate ? "I  Eclipse Break   /   READY" : "R  Reset");
            GUILayout.Label(labReplay ? "1-4  Single hit     J  Full combo     Space  Pause" : "A/D Move   W Jump   S Drop   J Combo   L Dash   R Reset");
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

        // The bright point of every stroke is measured in top-left image coordinates.
        // Rotate the print around that point so its edge stays on the blade (or the victim).
        static readonly Vector2[] vesperTips = {
            new Vector2(.795f,.52f), new Vector2(.775f,.255f),
            new Vector2(.827f,.532f), new Vector2(.619f,.461f)
        };

        static void VesperPrint(Texture2D texture,Vector2 point,Vector2 pivot,float width,float height,
            int face,float angle,float alpha,bool flipY=false)
        {
            if (alpha<=0 || width<=0 || height<=0) return;
            var delta = new Vector2((.5f-pivot.x)*width*face,(.5f-pivot.y)*height);
            var center = point+(Vector2)(Quaternion.Euler(0,0,-angle*face)*(Vector3)delta);
            KainCombatArt.Texture(texture,center,width,height,face,angle*face,alpha,
                flipY ? new Rect(0,1,1,-1) : new Rect(0,0,1,1));
        }

        void DrawVesperSmash(Fighter p,Vector2 pos)
        {
            int index = ArenaSimulation.KainAttackIndex(p);
            int face = p.face;
            float t = p.actionAge-ArenaSimulation.KainContact(index);
            var texture = vesperArt.smashes[index-4];
            var feet = pos+Vector2.up*33.8f;
            if (index==4)
            {
                // Lengthen the wake behind the lunge, leaving the tip near the contact plane.
                float travel = ArenaSimulation.KainSideSmashTravel(0,p.actionAge)*InkArenaLayout.ScaleX;
                float reach = 4.4f*InkArenaLayout.ScaleX;
                float drive = Ramp(-.057f,.012f,t);
                float release = Ramp(.134f,.30f,t);
                var tip = pos+new Vector2(face*(26+drive*(reach-26)-travel*.64f),-11);
                float width = (95+drive*195+travel*.76f)*(1-release*.69f);
                float opacity = drive*(1-release);
                BladeInk.Stamp(vesperArt.inkFx,0,tip-new Vector2(face*width*.49f,0),
                    width,78,-face,0,opacity*.78f);
                VesperPrint(texture,tip,new Vector2(.95f,.54f),width,72+drive*141-89*release,face,0,opacity);
                if (t>=0) JadeSplinters(tip,t/.21f,face,76,7);
            }
            else if (index==5)
            {
                // The lab uses the same rise as the simulation. Reconstruct the takeoff
                // rather than using originY, which this move does not write.
                float lift = Ramp(-.058f,.018f,t);
                float release = Ramp(.15f,.41f,t);
                float rise = Mathf.Max(0,t*(13-14*t))*InkArenaLayout.ScaleY;
                float height = (75+lift*131+rise)*(1-.76f*release);
                var tip = feet+new Vector2(face*18,-(50+139*lift));
                VesperPrint(texture,tip,new Vector2(.5f,.03f),104+97*lift-70*release,
                    height,face,0,lift*(1-release),true);
                if (t>=0)
                {
                    var launch = feet+Vector2.up*rise;
                    float w = 100+112*Ramp(0,.15f,t);
                    VesperPrint(vesperArt.smashes[2],launch,new Vector2(.5f,.92f),w,63,face,0,
                        .85f*(1-Ramp(.032f,.17f,t)));
                    float swirl = Ramp(0,.31f,t);
                    BladeInk.Stamp(vesperArt.inkFx,2,launch-Vector2.up*(23+138*swirl),
                        182,118+85*swirl,face,-face*swirl*55,lift*(1-swirl));
                    JadeSplinters(launch,t/.29f,face,83,7,true);
                }
            }
            else
            {
                if (p.diving || t<0)
                {
                    // The action clock is held at contact while falling. No blast until landing.
                    float drop = Ramp(-.085f,0,t);
                    VesperPrint(vesperArt.combo[2],feet+Vector2.right*(face*21),vesperTips[2],
                        p.diving ? 184 : 86,146,face,-82,drop*.87f);
                    return;
                }
                float spread = Ramp(0,.09f,t), release = Ramp(.105f,.285f,t);
                float radius = 4.5f*InkArenaLayout.ScaleX;
                VesperPrint(texture,feet,new Vector2(.5f,.92f),radius*(1.74f+.84f*spread),
                    (60+133*spread)*(1-release*.68f),face,0,1-release);
                float peel = Ramp(0,.155f,t);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    var edge = feet+new Vector2(sign*radius*(.18f+.8f*peel),-3);
                    VesperPrint(vesperArt.combo[2],edge,vesperTips[2],radius*peel,128,sign,1,
                        1-Ramp(.06f,.21f,t));
                }
                float jump = t/.29f;
                BladeInk.Stamp(vesperArt.inkFx,2,feet-Vector2.up*(15+217*jump*(1-jump)),
                    radius*(1+1.35f*peel),131,face,0,spread*(1-release));
                JadeSplinters(feet,t/.285f,face,158,12,true);
            }
        }

        void DrawVesperCombo(Fighter p,Vector2 pos)
        {
            int hit = p.comboStep-1;
            int face = p.face;
            float t = p.actionAge-ArenaSimulation.KainContact(hit);
            float lead = Mathf.Min(.053f,ArenaSimulation.KainContact(hit));
            float duration = hit==3 ? .235f : .154f;
            if (t<=-lead || t>=duration) return;
            float reach = 3.2f*InkArenaLayout.ScaleX;
            float drive = Ramp(-lead,.008f,t);
            float through = Ramp(0,hit==3 ? .125f : .087f,t);
            float release = Ramp(duration-.094f,duration,t);
            float alpha = drive*(1-release);
            Vector2 offset;
            float width,height,angle;
            switch (hit)
            {
                case 0:
                    // A quick draw across the torso.
                    offset = new Vector2(40+(reach-40)*drive,-34+15*drive+13*through);
                    angle = 23-22*drive-13*through;
                    width = 103+166*drive;
                    height = 135+144*drive;
                    break;
                case 1:
                    // Reverse the wrist, carrying the lower edge into the rising cut.
                    offset = new Vector2(46+64*drive,-1-52*drive-27*through);
                    angle = -39+34*drive+14*through;
                    width = 101+110*drive;
                    height = 64+101*drive+46*through;
                    break;
                case 2:
                    // The thrust shares the height of frame 20's extended hand.
                    offset = new Vector2(49+(reach-49)*drive+8*through,-8);
                    angle = 0;
                    width = 74+168*drive;
                    height = 137+194*drive;
                    break;
                default:
                    // Lead the crossed finish with the first knife, then snap the second over it.
                    offset = new Vector2(42+52*drive,-21+8*through);
                    angle = -17+14*drive+8*through;
                    width = 142+128*drive+33*through;
                    height = 111+103*drive+24*through;
                    var first = pos+new Vector2(face*(46+86*drive),-24-17*drive);
                    VesperPrint(vesperArt.combo[0],first,vesperTips[0],221,205,face,23,
                        drive*(1-Ramp(.01f,.077f,t)));
                    alpha *= Ramp(-.018f,.02f,t);
                    break;
            }
            var tip = pos+new Vector2(face*offset.x,offset.y);
            if (hit==0 || hit==2)
            {
                float length = offset.x-12;
                var stroke = tip-new Vector2(face*length*.5f,hit==0 ? 8 : 0);
                BladeInk.Stamp(vesperArt.inkFx,0,stroke,length*1.33f,hit==0 ? 53 : 36,
                    -face,face*(hit==0 ? -8 : 0),alpha*.65f);
            }
            else
            {
                var leaves = pos+new Vector2(face*(39+49*through),-21-36*through);
                BladeInk.Stamp(vesperArt.inkFx,2,leaves,206+55*through,140+58*through,face,
                    face*(hit==1 ? 45 : -21),alpha*through*.85f);
            }
            // The brush dries towards its point, never cropping a rectangular hole in the arc.
            float erase = 1-release*.54f;
            VesperPrint(vesperArt.combo[hit],tip,vesperTips[hit],width*erase,height*erase,face,angle,alpha);
            if (t<0) return;
            if (hit==2)
                JadeStroke(pos+new Vector2(face*37,-8),tip,3.1f,alpha*(1-through*.55f));
            JadeSplinters(tip,t/duration,face,hit==3 ? 66 : 39,hit==3 ? 9 : 5);
        }

        WarriorSprite vesperSprite;
        Texture2D vesperRoll;
        static readonly Color jade = new Color(.22f,.92f,.7f);
        public bool VesperReady => vesperSprite != null && vesperSprite.IsValid && vesperArt != null && vesperArt.IsReady;
        string FighterAnimation(Fighter p)
        {
            if (p.job == ArenaSimulation.OrinJob) return OrinPose(p);
            if (p.job == ArenaSimulation.RuanJob) return RuanPose(p);
            if (p.job == ArenaSimulation.TaekJob) return TaekPose(p);
            return (p.job == ArenaSimulation.VesperJob ? vesperSprite : sprite).Animation(p);
        }

        void DrawVesperFighter(Fighter p,Vector2 pos,Color tint)
        {
            int roll = ArenaSimulation.DoubleJumpFrame(p.rollAge);
            if (roll >= 0 && !p.grounded && p.action == 0 && p.capturedBy < 0 && p.stun <= 0 && vesperRoll != null)
            {
                var uv = new Rect(roll%3/3f,(1-roll/3)*.5f,1f/3,.5f);
                if (p.ultimate) DrawUltimateOutline(p,pos,"Jump",p.rollAge,rollUv:uv);
                WarriorSprite.DrawCell(vesperRoll,uv,pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,tint);
                return;
            }
            string pose = vesperSprite.Animation(p);
            float age = p.action == 0 ? Simulation.state.time : p.actionAge;
            int frame = p.action switch
            {
                ArenaSimulation.CrossSealAction => EclipsePose(p),
                ArenaSimulation.RushAction => age < .07f ? 18 : age < .15f ? 19 : age < .31f ? 20 : 21,
                ArenaSimulation.UpSmashAction => age < .12f ? 18 : age < .27f ? 13 : p.vy < 0 ? 5 : 4,
                ArenaSimulation.DownSmashAction => p.diving || age < .09f ? 5 : age < .24f ? 18 : 16,
                _ => -1
            };
            if (p.action == ArenaSimulation.SlashAction)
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
            if (p.capturedBy >= 0)
            {
                var owner = Simulation.state.players[p.capturedBy];
                int hit = Mathf.Max(0,owner.ultimateHits-1);
                var recoil = KainCombatArt.CaptureRecoil(owner,hit);
                pos += new Vector2(recoil.x,-recoil.y)*(InkArenaLayout.FighterSize/3);
                frame = 22 + hit%2;
            }
            if (p.ultimate) DrawUltimateOutline(p,pos,pose,age,frame);
            vesperSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,pose,age,tint,null,frame);
        }

        void JadeStroke(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*2.8f,Fade(jade,alpha*.26f));
            Stroke(from,to,width,Fade(new Color(.77f,1,.91f),alpha));
        }

        // Deterministic fragments stay frozen with hit-stop and replay scrubbing.
        void JadeSplinters(Vector2 origin,float t,int face,float radius,int count,bool ground=false)
        {
            if (t<0 || t>=1) return;
            float speed = 1-(1-t)*(1-t);
            float fade = 1-Ramp(.38f,1,t);
            for (int i=0;i<count;i++)
            {
                float a = i*2.399963f+.42f;
                var direction = new Vector2(face*Mathf.Cos(a),Mathf.Sin(a));
                if (ground) direction.y=-Mathf.Abs(direction.y)*.64f;
                float distance = radius*(.59f+(i*3%7)*.08f);
                var point = origin+direction*(6+distance*speed);
                if (ground) point.y+=distance*.24f*t*t;
                var tail = point-direction*((.24f+.09f*(i%3))*distance*(1-t));
                float weight = (i%3==0 ? 3.5f : 2.1f)*(1-.8f*t);
                Stroke(tail,point,weight,Fade(i%3==0 ? ink : jade,fade));
                if (i%2==0) Stroke(point,point+direction*5,weight*.62f,Fade(paper,fade));
            }
        }

        void DrawVesperImpact(Pulse pulse)
        {
            float age = .3f-pulse.life;
            var point = EclipseCenter(pulse.x,pulse.y);
            bool heavy = pulse.radius>1;
            float flash = 1-Ramp(.018f,.107f,age);
            float length = (heavy ? 96 : 46)*(.8f+Ramp(0,.09f,age)*.4f);
            BladeInk.Stamp(vesperArt.inkFx,1,point,length*2.5f,length*2.1f,1,
                -21+16*Ramp(0,.13f,age),flash);
            JadeSplinters(point,age/.26f,1,heavy ? 135 : 59,heavy ? 15 : 8);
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

        void DrawEclipseFlash(Fighter p)
        {
            float finish = p.actionAge - ArenaSimulation.EclipseFinish;
            if (finish >= 0 && finish < .065f) Box(0,0,1280,720,Fade(bladeLight,.27f*(1-finish/.065f)));
        }

        void DrawEclipseSeal(Fighter p)
        {
            float age = p.actionAge;
            float finish = age-ArenaSimulation.EclipseFinish;
            var center = EclipseCenter(p.ultimateX,p.ultimateY);
            if (finish>=0)
            {
                // Put the broad eclipse behind both silhouettes, leaving the bright edge in front.
                float release=Ramp(0,.157f,finish);
                float width=353+231*release;
                VesperPrint(vesperArt.eclipseBreak,center,new Vector2(.50f,.49f),
                    width,width*(.63f-.16f*release),p.face,0,1-Ramp(.104f,.38f,finish));
                if (finish>=.16f) return;
            }
            float opening = Ramp(0,.34f,age);
            float drawIn = Ramp(-.29f,-.02f,finish);
            float cut = p.ultimateHits>0 ? 1-Ramp(.01f,.124f,ArenaSimulation.EclipseCutAge(p)) : 0;
            float shatter = Ramp(0,.16f,finish);
            float diameter = 66+198*opening+cut*16-120*drawIn+289*shatter;
            float spin = -31*age-55*drawIn;
            KainCombatArt.Texture(vesperArt.eclipseSeal,center,diameter,diameter,1,spin,
                (1-shatter)*opening*.34f,new Rect(0,0,1,1));
            float halo = diameter*(1.06f+cut*.11f);
            BladeInk.Stamp(vesperArt.inkFx,3,center,halo*1.5f,halo,1,-spin*1.5f,(1-shatter)*opening*(.66f+.22f*cut));
            // Eight knives close on the mark. Each cut spends one, in simulation order.
            for (int i=p.ultimateHits;i<eclipseCutAngles.Length;i++)
            {
                float angle = spin+i*135;
                var radial = new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),-Mathf.Sin(angle*Mathf.Deg2Rad));
                var tip = center+radial*(diameter*.45f-11*cut);
                float width = i==p.ultimateHits ? 69 : 46;
                VesperPrint(vesperArt.eclipseDagger,tip,new Vector2(.97f,.5f),width,width*.4f,
                    1,180+angle,opening*(i==p.ultimateHits ? 1 : .67f));
            }
        }

        void DrawEclipseStrike(Fighter p)
        {
            int face = p.face;
            float age = p.actionAge;
            var origin = EclipseCenter(p.originX,p.originY);
            if (!p.ultimateConnected)
            {
                float flight = age-ArenaSimulation.EclipseThrow;
                float draw = Ramp(-ArenaSimulation.EclipseThrow,0,flight);
                var tip = EclipseCenter(ArenaSimulation.EclipseBladeX(p,age),p.originY);
                float travel = Mathf.Abs(tip.x-origin.x);
                float width = 42+27*draw+64*Ramp(0,.13f,flight);
                float opacity = draw*(1-Ramp(.54f,.60f,flight));
                if (flight>0)
                {
                    var trail = tip-new Vector2(face*(width*.6f),0);
                    float length = Mathf.Min(184,travel);
                    BladeInk.Stamp(vesperArt.inkFx,0,trail-Vector2.right*(face*length*.42f),
                        length,37,-face,0,opacity*.91f);
                    JadeSplinters(origin+Vector2.right*(face*30),flight/.17f,-face,42,6);
                }
                VesperPrint(vesperArt.eclipseDagger,tip,new Vector2(.97f,.5f),width,width*.37f,
                    face,48*(1-draw),opacity);
                return;
            }

            var center = EclipseCenter(p.ultimateX,p.ultimateY);
            float finish = age-ArenaSimulation.EclipseFinish;
            if (finish>=0)
            {
                // The launch leaves the slash on the seal instead of dragging it with the victim.
                float release = Ramp(0,.157f,finish);
                float fade = 1-Ramp(.104f,.38f,finish);
                float width = 353+231*release;
                var vector = new Vector2(face*292,-153);
                JadeStroke(center-vector*(1-release),center+vector*(.42f+release),4,1-release);
                BladeInk.Stamp(vesperArt.inkFx,2,center,width*1.22f,width*.66f,face,
                    face*release*18,fade*release);
                JadeSplinters(center,finish/.405f,face,215,15);
                return;
            }
            if (age<ArenaSimulation.EclipseBlink)
            {
                float fade = 1-Ramp(0,ArenaSimulation.EclipseBlink,age);
                VesperPrint(vesperArt.eclipseDagger,center,new Vector2(.97f,.5f),132,48,face,0,fade);
                JadeStroke(Vector2.Lerp(center,origin,fade),center,3,fade);
            }
            if (p.ultimateHits==0)
            {
                JadeSplinters(center,age/.255f,face,89,12);
                return;
            }
            if (finish>-.15f)
            {
                // Hold a thin diagonal in the quiet beat before the final rupture.
                float charge = Ramp(-.15f,0,finish);
                var edge = new Vector2(face*118,-58)*(1-.68f*charge);
                JadeStroke(center-edge,center+edge,1+charge,charge);
                return;
            }
            float since = ArenaSimulation.EclipseCutAge(p);
            bool heavy = p.ultimateHits%4==0;
            float sweep = Ramp(0,heavy ? .17f : .13f,since);
            if (sweep>=1) return;
            var recoil = KainCombatArt.CaptureRecoil(p,p.ultimateHits-1);
            center += new Vector2(recoil.x,-recoil.y)*(InkArenaLayout.FighterSize/3);
            int hit = p.ultimateHits-1;
            int brush = heavy ? 3 : hit%4==2 ? 2 : 0;
            int side = hit%2==0 ? face : -face;
            float angle = eclipseCutAngles[hit]+13*sweep;
            float scale = heavy ? 1.19f : 1;
            float alpha = 1-Ramp(.30f,1,sweep);
            if (heavy)
                BladeInk.Stamp(vesperArt.inkFx,1,center,140+74*sweep,118+23*sweep,side,angle*side,alpha);
            VesperPrint(vesperArt.combo[brush],center,vesperTips[brush],
                (275+62*sweep)*scale,(heavy ? 214 : 294)*scale,side,angle,alpha);
            float rad = angle*Mathf.Deg2Rad;
            var axis = new Vector2(side*Mathf.Cos(rad),-Mathf.Sin(rad));
            JadeStroke(center-axis*(96*(1-sweep)),center+axis*(22+104*sweep),heavy ? 3.3f : 2,alpha);
            JadeSplinters(center,sweep,side,heavy ? 103 : 69,heavy ? 12 : 7);
        }

        static readonly float[] eclipseCutAngles = { 24,39,-8,6,-48,-31,11,-19 };

        void DrawVesperEffects(Fighter p)
        {
            if (p.stocks<=0 || p.respawning) return;
            var pos=World(p.x,p.y);
            if (p.action == ArenaSimulation.RushAction || p.action == ArenaSimulation.UpSmashAction ||
                p.action == ArenaSimulation.DownSmashAction) DrawVesperSmash(p,pos);
            else if (p.action == ArenaSimulation.CrossSealAction) DrawEclipseStrike(p);
            else if (p.action == ArenaSimulation.SlashAction) DrawVesperCombo(p,pos);
        }

        void DrawShadeBurst(Pulse pulse)
        {
            float t = Mathf.Clamp01(1-pulse.life/.3f);
            var center = EclipseCenter(pulse.x,pulse.y);
            float spread = 1-(1-t)*(1-t);
            float fade = 1-Ramp(.18f,.94f,t);
            // A narrow, rising afterprint marks both ends of the blink.
            BladeInk.Stamp(vesperArt.inkFx,2,center-Vector2.up*(24*spread),80+93*spread,
                141+51*spread,1,-29*spread,fade);
            VesperPrint(vesperArt.combo[1],center,new Vector2(.61f,.54f),
                52+57*spread,116+64*spread,1,-14,fade);
            JadeSplinters(center,t,-1,81,8);
        }
    }
}
