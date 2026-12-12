using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool orinLab;
        Texture2D orinBackdrop;
        static readonly string[] orinPreviews = {
            "1  ARC SPARK", "2  TWIN ORBIT", "3  LANCES", "4  RUNE BURST", "5  COMBO",
            "6  SIDE", "7  UP", "8  DOWN", "9  ULT"
        };
        GUIStyle orinButtonLabel;

        // Use the actual combat clock and dummy for previews as well as manual input.
        void PreviewOrinAttack(int step)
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
            else if (step == 6) button = ArenaSimulation.Special;
            else if (step == 7)
            {
                player.x = -.65f;
                dummy.x = .65f;
                button = ArenaSimulation.UpSmash;
            }
            else if (step == 8)
            {
                player.x = 0;
                dummy.x = 2.75f;
                button = ArenaSimulation.DownSmash;
            }
            else if (step == 9) button = ArenaSimulation.Ultimate;
            Step(new Controls(0,button),Time.fixedDeltaTime * labSpeed);
            if (step == 5) player.queuedHits = 3;
        }

        bool UpdateOrinLab(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame)
            {
                paused = false;
                ResetTraining();
                return true;
            }
            if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
            for (int i = 0; i < orinPreviews.Length; i++)
            {
                if (!keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) continue;
                PreviewOrinAttack(i+1);
                return true;
            }
            return false;
        }

        bool OrinLabButton(float x, float width, string caption, bool active=false, bool smash=false)
        {
            var rect = new Rect(x,650,width,42);
            bool hover = rect.Contains(Event.current.mousePosition);
            Box(x,650,width,42,active ? amber : hover ? amethyst : smash ? new Color(.24f,.13f,.28f) : ink);
            orinButtonLabel ??= new GUIStyle(label) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold, fontSize=13, wordWrap=false };
            orinButtonLabel.normal.textColor = active || hover ? ink : paper;
            GUI.Label(rect,caption,orinButtonLabel);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void DrawOrinLab()
        {
            var player = Simulation.state.players[0];
            var dummy = Simulation.state.players[1];
            if (orinBackdrop == null) orinBackdrop = Resources.Load<Texture2D>("CharacterSelect/Image_LobbyBackground");
            GUI.DrawTexture(new Rect(0,0,1280,720),orinBackdrop);
            var matrix = GUI.matrix;
            // The stage stays still throughout a grounded combo. Only high jumps need more headroom.
            float highest = Mathf.Max(player.y,dummy.y);
            float lift = Ramp(.8f,3.5f,highest);
            float rise = (highest+1.35f)*InkArenaLayout.ScaleY;
            float zoom = Mathf.Min(1.80f-.27f*lift,520/(rise+118));
            var center = World(0,-1.35f) + Vector2.down*Mathf.Max(57+56*lift,rise+74-252/zoom);
            bool casting = player.action==ArenaSimulation.GravityWellAction;
            bool cinematic = casting && player.ultimateConnected;
            if (casting) OrinWellCamera(player,ref center,ref zoom);
            if (hitFlash>0)
            {
                float strength = (player.comboStep==4 || OrinSmashPreview(player)!=0 ? 2.7f : .9f)*Mathf.Pow(hitFlash/.13f,2);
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
            if (cinematic)
            {
                var arena = GUI.matrix;
                GUI.matrix = matrix;
                DrawOrinSky(player);
                GUI.matrix = arena;
            }
            DrawSwordEchoes();
            if (casting) DrawOrinWell(player);
            else DrawOrinSmash(player);
            if (casting && player.ultimateTarget==1) DrawOrinCaptive(player,dummy);
            else DrawInkFighter(1);
            DrawInkFighter(0);
            if (casting) DrawOrinWellHighlights(player);
            DrawOrinLabEffects();
            GUI.matrix = matrix;
            if (cinematic && !paused && player.actionAge < ArenaSimulation.OrinWellEnd-.05f)
            {
                float bar = 32*OrinSkyAlpha(player.actionAge);
                Box(0,0,1280,bar,ink);
                Box(0,720-bar,1280,bar,ink);
                return;
            }
            Box(0,0,1280,83,ink);
            Box(0,83,1280,3,new Color(.37f,.18f,.46f));
            Text("ORIN  /  COMBAT FX LAB",32,13,420,24,paper,true);
            Text("A D   Move     W   Jump x2     S   Drop     J   Combo     K   Side     W+K   Up     S+K   Down     I   Ult     L   Dash     H   Shield",32,46,970,15,paper);
            Text("DUMMY",1020,34,90,15,amethyst,true);
            battleHud.Number(BattleHudArt.Damage(dummy.damage),new Rect(1100,25,144,34),hitFlash>0 ? amber : paper);
            int active = casting ? 9 : player.action==ArenaSimulation.ArcSparkAction ? player.comboStep : OrinSmashPreview(player);
            for (int i=0; i<orinPreviews.Length; i++)
            {
                float x = i<5 ? 32+i*116 : 612+(i-5)*88;
                if (OrinLabButton(x,i<5 ? 111 : 83,orinPreviews[i],active==i+1,i>=5)) PreviewOrinAttack(i+1);
            }
            if (OrinLabButton(968,128,paused ? "SPACE  Resume" : "SPACE  Pause",paused)) paused = !paused;
            if (OrinLabButton(1101,60,labSpeed==1 ? "1.0x" : "0.5x")) labSpeed = labSpeed==1 ? .5f : 1f;
            if (OrinLabButton(1166,82,"R  Reset")) { paused = false; ResetTraining(); }
        }

        static int OrinSmashPreview(Fighter player) => player.action switch
        {
            ArenaSimulation.RushAction => 6,
            ArenaSimulation.UpSmashAction => 7,
            ArenaSimulation.DownSmashAction => 8,
            _ => 0
        };
    }
}
