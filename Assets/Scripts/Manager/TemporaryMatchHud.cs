using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // shortcut: IMGUI placeholder with English text (no Korean font in IMGUI); team member 3's HUD and result screen replace it.
    public sealed class TemporaryMatchHud : MonoBehaviour
    {
        PlayerNetworkState[] players = new PlayerNetworkState[0];
        bool voted;

        void Update()
        {
            players = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).OrderBy(player => player.Slot.Value).ToArray();
            var game = GameManager.Instance;
            var keyboard = Keyboard.current;
            if (game == null || keyboard == null || !Application.isFocused) return;
            if (keyboard.escapeKey.wasPressedThisFrame) ConnectionManager.Instance.Leave();
            if (game.Phase.Value != MatchPhase.MatchOver) voted = false;
            else if (!voted && keyboard.rKey.wasPressedThisFrame)
            {
                voted = true;
                game.RequestRematchRpc();
            }
        }

        void OnGUI()
        {
            var game = GameManager.Instance;
            if (game == null) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperCenter };
            foreach (var player in players)
            {
                float x = player.Slot.Value == 0 ? 20 : Screen.width - 260;
                GUI.Label(new Rect(x, 20, 240, 60), "P" + (player.Slot.Value + 1) + (player.IsOwner ? " (YOU)" : "")
                    + "\n" + player.DamagePercent.Value.ToString("0") + "%   STOCK " + player.Stocks.Value, style);
            }
            string center = "";
            switch (game.Phase.Value)
            {
                case MatchPhase.WaitingForPlayers: center = "WAITING FOR PLAYERS"; break;
                case MatchPhase.Countdown: center = System.Math.Ceiling(game.CountdownRemaining).ToString("0"); break;
                case MatchPhase.MatchOver:
                    center = "P" + (game.WinnerSlot.Value + 1) + " WINS\n" + (voted ? "WAITING FOR OPPONENT" : "R  REMATCH     ESC  LEAVE");
                    break;
            }
            style.fontSize = 34;
            GUI.Label(new Rect(0, Screen.height * .3f, Screen.width, 120), center, style);
        }
    }
}
