using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool orinLab;
        Texture2D labBackdrop;
        static readonly string[] orinPreviews = {
            "1  ARC SPARK", "2  TWIN ORBIT", "3  LANCES", "4  RUNE BURST", "5  COMBO",
            "6  SIDE", "7  UP", "8  DOWN", "9  ULT"
        };
        GUIStyle labButtonLabel;
        static readonly float[] taekButtonWidths = { 91, 111, 133, 98, 84, 74, 61, 83, 65, 84 };
        string[] LabPreviews => taekComboLab ? taekPreviews : ruanLab ? ruanPreviews : orinPreviews;

        // Use the actual combat clock and dummy for previews as well as manual input.
        void PreviewLabAttack(int step)
        {
            paused = false;
            ResetTraining();
            var player = Simulation.state.players[0];
            var dummy = Simulation.state.players[1];
            int button = ArenaSimulation.Attack;
            if (step >= 2 && step <= 4)
            {
                player.comboStep = step - 1;
                player.comboWindow = .25f;
            }
            else if (step == 6)
            {
                if (taekComboLab)
                {
                    player.x = -2.8f;
                    dummy.x = 2.8f;
                }
                button = ArenaSimulation.Special;
            }
            else if (step == 7)
            {
                player.x = -.65f;
                dummy.x = .65f;
                button = ArenaSimulation.UpSmash;
            }
            else if (step == 8)
            {
                if (taekComboLab)
                {
                    // Start clear of the raised platform so the dive lands on the dummy's floor.
                    player.x = -2.6f;
                    player.y = 1.3f;
                    player.grounded = false;
                    player.jumps = 1;
                }
                else player.x = 0;
                dummy.x = player.x+2.75f;
                button = ArenaSimulation.DownSmash;
            }
            else if (step == 9)
            {
                if (taekComboLab)
                {
                    player.x = -1.7f;
                    dummy.x = 1.7f;
                }
                button = ArenaSimulation.Ultimate;
            }
            else if (MeleeLab && step == 10)
            {
                player.x = -2.7f;
                dummy.x = 2.7f;
                button = ArenaSimulation.Dash;
            }
            Step(new Controls(0,button),Time.fixedDeltaTime * labSpeed);
            if (step == 5) player.queuedHits = 3;
        }

        bool UpdateComboLab(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame)
            {
                paused = false;
                ResetTraining();
                return true;
            }
            if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
            for (int i = 0; i < LabPreviews.Length; i++)
            {
                var key = i==9 ? Key.Digit0 : (Key)((int)Key.Digit1+i);
                if (!keys[key].wasPressedThisFrame) continue;
                PreviewLabAttack(i+1);
                return true;
            }
            return false;
        }

        bool LabButton(float x, float width, string caption, bool active=false, bool smash=false)
        {
            var rect = new Rect(x,650,width,42);
            bool hover = rect.Contains(Event.current.mousePosition);
            var fill = taekComboLab ? active ? taekBlue : hover ? taekHover : smash ? new Color(.07f,.12f,.21f) : ink
                : ruanLab ? active ? ruanRed : hover ? ruanHover : smash ? new Color(.22f,.09f,.08f) : ink
                : active ? amber : hover ? amethyst : smash ? new Color(.24f,.13f,.28f) : ink;
            Box(x,650,width,42,fill);
            labButtonLabel ??= new GUIStyle(label) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold, fontSize=13, wordWrap=false };
            labButtonLabel.normal.textColor = !MeleeLab && (active || hover) ? ink : paper;
            GUI.Label(rect,caption,labButtonLabel);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void DrawComboLab()
        {
            var player = Simulation.state.players[0];
            var dummy = Simulation.state.players[1];
            if (labBackdrop == null) labBackdrop = Resources.Load<Texture2D>("CharacterSelect/Image_LobbyBackground");
            GUI.DrawTexture(new Rect(0,0,1280,720),labBackdrop);
            var matrix = GUI.matrix;
            // The stage stays still throughout a grounded combo. Only high jumps need more headroom.
            float highest = Mathf.Max(player.y,dummy.y);
            float lift = Ramp(.8f,3.5f,highest);
            float rise = (highest+1.35f)*InkArenaLayout.ScaleY;
            float zoom = Mathf.Min(1.80f-.27f*lift,520/(rise+118));
            var center = World(0,-1.35f) + Vector2.down*Mathf.Max(57+56*lift,rise+74-252/zoom);
            if (MeleeLab) FrameMeleeLab(player,dummy,ref center,ref zoom);
            bool tiger = ruanLab && player.action==ArenaSimulation.RuanStompAction;
            if (tiger) RuanTigerCamera(player,ref center,ref zoom);
            bool dragon = taekComboLab && player.action==ArenaSimulation.TaekDragonAction;
            if (dragon) TaekDragonCamera(player,ref center,ref zoom);
            bool casting = orinLab && player.action==ArenaSimulation.GravityWellAction;
            bool cinematic = casting && player.ultimateConnected;
            if (casting) OrinWellCamera(player,ref center,ref zoom);
            if (hitFlash>0)
            {
                float strength = (player.comboStep==4 || LabSmashPreview(player)!=0 ? 2.7f : .9f)*Mathf.Pow(hitFlash/.13f,2);
                center += new Vector2(Mathf.Cos(hitFlash*148),Mathf.Sin(hitFlash*110))*strength;
            }
            GUI.matrix = matrix * TrainingArenaCamera.Matrix(center,zoom);
            foreach (var platform in ArenaSimulation.Platforms(Simulation.state.map,0))
            {
                var left = World(platform.x-platform.w*.5f,platform.y);
                float width = platform.w*InkArenaLayout.ScaleX;
                if (platform.y > -1.9f)
                {
                    Box(left.x,left.y,width,1.5f,Fade(ink,.35f));
                    Box(left.x,left.y-1,4,3,ink);
                    Box(left.x+width-4,left.y-1,4,3,ink);
                }
                else
                {
                    Box(left.x,left.y,width,3,ink);
                    Box(left.x,left.y+4,width,1,Fade(ink,.4f));
                }
            }
            if (casting || tiger || dragon)
            {
                var arena = GUI.matrix;
                GUI.matrix = matrix;
                if (tiger) DrawTigerBackdrop(player);
                else if (dragon) DrawDragonBackdrop(player);
                else DrawOrinSky(player);
                GUI.matrix = arena;
            }
            DrawSwordEchoes();
            if (casting) DrawOrinWell(player);
            else if (orinLab) DrawOrinSmash(player);
            if (MeleeLab) DrawMeleeLabFighters(player,dummy);
            else
            {
                if (casting && player.ultimateTarget==1) DrawOrinCaptive(player,dummy);
                else DrawInkFighter(1);
                DrawInkFighter(0);
                DrawOrinHighlights(player);
                DrawOrinSpells();
            }
            GUI.matrix = matrix;
            if ((tiger || dragon) && !paused)
            {
                if (dragon) DrawDragonBars(player);
                else DrawTigerBars(player);
                return;
            }
            if (cinematic && !paused && player.actionAge < ArenaSimulation.OrinWellEnd-.05f)
            {
                DrawOrinBars(player);
                return;
            }
            Box(0,0,1280,83,ink);
            Box(0,83,1280,3,taekComboLab ? taekBlue : ruanLab ? ruanRed : new Color(.37f,.18f,.46f));
            string title = taekComboLab ? "TAEK  /  COMBAT FX LAB" : ruanLab ? "RUAN  /  COMBAT FX LAB" : "ORIN  /  COMBAT FX LAB";
            Text(title,32,13,420,24,paper,true);
            string controls = taekComboLab
                ? "A D   Move     W   Jump x2     S   Drop     J   4-Hit Combo     K   Side     W+K   Up     S+K   Down     I   Ult     L   Dash     H   Shield"
                : "A D   Move     W   Jump x2     S   Drop     J   Combo     K   Side     W+K   Up     S+K   Down     I   Ult     L   Dash     H   Shield";
            Text(controls,32,46,970,15,paper);
            var accent = taekComboLab ? BattleHudArt.TaekAccent : ruanLab ? new Color(.96f,.39f,.31f) : amethyst;
            Text("DUMMY",1020,34,90,15,accent,true);
            battleHud.Number(BattleHudArt.Damage(dummy.damage),new Rect(1100,25,144,34),hitFlash>0 ? (MeleeLab ? accent : amber) : paper);
            int active = casting || tiger || dragon ? 9 : MeleeLab && player.action==ArenaSimulation.DodgeAction ? 10 :
                player.action==ArenaSimulation.ArcSparkAction || player.action==ArenaSimulation.RuanComboAction ||
                (taekComboLab && player.action==ArenaSimulation.TaekThrustAction)
                ? player.comboStep : LabSmashPreview(player);
            float x = 32;
            for (int i=0; i<LabPreviews.Length; i++)
            {
                float width = taekComboLab ? taekButtonWidths[i] : ruanLab ? ruanButtonWidths[i] : i<5 ? 111 : 83;
                if (LabButton(x,width,LabPreviews[i],active==i+1,i>=5)) PreviewLabAttack(i+1);
                x += width+5;
            }
            if (LabButton(968,128,paused ? "SPACE  Resume" : "SPACE  Pause",paused)) paused = !paused;
            if (LabButton(1101,60,labSpeed==1 ? "1.0x" : "0.5x")) labSpeed = labSpeed==1 ? .5f : 1f;
            if (LabButton(1166,82,"R  Reset")) { paused = false; ResetTraining(); }
        }

        static int LabSmashPreview(Fighter player) => player.action switch
        {
            ArenaSimulation.RushAction => 6,
            ArenaSimulation.UpSmashAction => 7,
            ArenaSimulation.DownSmashAction => 8,
            _ => 0
        };
    }
}
