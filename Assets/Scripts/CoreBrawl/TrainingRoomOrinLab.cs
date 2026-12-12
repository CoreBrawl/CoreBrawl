using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool orinLab;
        Texture2D orinBackdrop;
        static readonly string[] orinPreviews = {
            "1   ARC SPARK", "2   TWIN ORBIT", "3   ASTRAL LANCES", "4   RUNE BURST", "5   FULL COMBO"
        };

        // Use the actual combat clock and dummy for previews as well as manual input.
        void PreviewOrinCombo(int step)
        {
            paused = false;
            ResetTraining();
            var player = Simulation.state.players[0];
            if (step >= 2 && step <= 4)
            {
                player.comboStep = step - 1;
                player.comboWindow = .25f;
            }
            Step(new Controls(0,ArenaSimulation.Attack),Time.fixedDeltaTime * labSpeed);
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
                PreviewOrinCombo(i+1);
                return true;
            }
            return false;
        }

        bool OrinLabButton(float x, float width, string caption, bool active=false)
        {
            var rect = new Rect(x,650,width,42);
            bool hover = rect.Contains(Event.current.mousePosition);
            Box(x,650,width,42,active ? amber : hover ? amethyst : ink);
            Text(caption,x+10,660,width-12,14,active || hover ? ink : paper,true);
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
            float lift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,3.5f,Mathf.Max(player.y,dummy.y)));
            var center = World(0,-1.35f) + new Vector2(0,-57 - 56*lift);
            if (hitFlash>0)
            {
                float strength = (player.comboStep==4 ? 2.7f : .9f)*Mathf.Pow(hitFlash/.13f,2);
                center += new Vector2(Mathf.Cos(hitFlash*148),Mathf.Sin(hitFlash*110))*strength;
            }
            GUI.matrix = matrix * TrainingArenaCamera.Matrix(center,1.80f - .27f*lift);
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
            DrawInkFighter(1);
            DrawInkFighter(0);
            DrawOrinLabEffects();
            GUI.matrix = matrix;
            Box(0,0,1280,83,ink);
            Box(0,83,1280,3,new Color(.37f,.18f,.46f));
            Text("ORIN  /  COMBO FX LAB",32,13,420,24,paper,true);
            Text("A D   Move       W   Jump x2       S   Drop       J   Combo       L   Dash       H   Shield",32,46,900,15,paper);
            Text("DUMMY",1020,34,90,15,amethyst,true);
            battleHud.Number(BattleHudArt.Damage(dummy.damage),new Rect(1100,25,144,34),hitFlash>0 ? amber : paper);
            for (int i=0; i<orinPreviews.Length; i++)
                if (OrinLabButton(32+i*168,162,orinPreviews[i],player.action==ArenaSimulation.ArcSparkAction && player.comboStep==i+1)) PreviewOrinCombo(i+1);
            if (OrinLabButton(888,164,paused ? "SPACE   Resume" : "SPACE   Pause",paused)) paused = !paused;
            if (OrinLabButton(1058,82,labSpeed==1 ? "1.0x" : "0.5x")) labSpeed = labSpeed==1 ? .5f : 1f;
            if (OrinLabButton(1146,102,"R   Reset")) { paused = false; ResetTraining(); }
        }
    }
}
