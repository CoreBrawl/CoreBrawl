using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // shortcut: IMGUI placeholder with English text (no Korean font in IMGUI); team member 3's HUD and result screen replace it.
    public sealed class TemporaryMatchHud : MonoBehaviour
    {
        static readonly string[] TeamNames = { "TEAM A", "TEAM B" };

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
            else if (keyboard.lKey.wasPressedThisFrame) game.RequestReturnToLobbyRpc();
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
            bool teams = game.Mode.Value == MatchMode.Teams;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.UpperCenter };
            float column = (Screen.width - 40) / (float)MatchRules.Players;
            foreach (var player in players)
            {
                GUI.Label(new Rect(20 + player.Slot.Value * column, 20, column, 90), "P" + (player.Slot.Value + 1) + (player.IsOwner ? " (YOU)" : "")
                    + (teams ? "  " + TeamNames[player.Team.Value] : "")
                    + "\n" + player.DamagePercent.Value.ToString("0") + "%   STOCK " + player.Stocks.Value
                    + (player.HasUltimate.Value ? "\nULTIMATE READY" + (player.IsOwner ? " [I]" : "") : ""), style);
            }
            string center = "";
            switch (game.Phase.Value)
            {
                case MatchPhase.WaitingForPlayers: center = "WAITING FOR PLAYERS"; break;
                case MatchPhase.Countdown: center = System.Math.Ceiling(game.CountdownRemaining).ToString("0"); break;
                case MatchPhase.MatchOver:
                    int winner = game.WinnerTeam.Value;
                    center = (winner < 0 ? "DRAW" : (teams ? TeamNames[winner] : "P" + (winner + 1)) + " WINS")
                        + "\n" + (voted ? "WAITING FOR OTHERS   L LOBBY" : "R REMATCH   L LOBBY   ESC LEAVE");
                    break;
            }
            style.fontSize = 34;
            GUI.Label(new Rect(0, Screen.height * .3f, Screen.width, 120), center, style);
        }
    }
}
