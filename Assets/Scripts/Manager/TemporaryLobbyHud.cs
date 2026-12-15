using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // shortcut: IMGUI fallback when the LAN character selection prefab is missing.
    public sealed class TemporaryLobbyHud : MonoBehaviour
    {
        static readonly string[] JobNames = { "KAIN", "VESPER", "ORIN", "RUAN", "TAEK" };

        bool poster;
        void Awake()
        {
            var prefab = Resources.Load<LanCharacterSelect>("CharacterSelect/Canvas_LanCharacterSelect");
            if (prefab == null) { Debug.LogError("LAN character selection prefab missing"); return; }
            Instantiate(prefab); poster = true;
        }

        void Update()
        {
            if (poster) return;
            var lobby = LobbyManager.Instance;
            var keyboard = Keyboard.current;
            if (lobby == null || !lobby.IsSpawned || keyboard == null || !Application.isFocused) return;
            if (keyboard.escapeKey.wasPressedThisFrame) ConnectionManager.Instance.Leave();
            for (int job = 0; job < LobbyRules.JobCount; job++)
                if (keyboard[Key.Digit1 + job].wasPressedThisFrame) lobby.RequestJobRpc(job);
            if (keyboard.spaceKey.wasPressedThisFrame && lobby.TryGetSlot(lobby.LocalSlot, out var mine))
                lobby.RequestReadyRpc(!mine.Ready);
            if (lobby.CanStart && keyboard.enterKey.wasPressedThisFrame) lobby.RequestStartRpc();
        }

        void OnGUI()
        {
            if (poster) return;
            var lobby = LobbyManager.Instance;
            if (lobby == null || !lobby.IsSpawned) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.UpperCenter };
            string text = lobby.IsServer ? "HOST IP " + string.Join("  ", ConnectionManager.Instance.LocalAddresses) + "\n\n" : "\n\n";
            for (int slot = 0; slot < ConnectionRules.MaxPlayers; slot++)
            {
                text += "P" + (slot + 1) + " : ";
                if (!lobby.TryGetSlot(slot, out var seat)) { text += "WAITING\n"; continue; }
                text += JobNames[seat.JobId] + (seat.Ready ? " [READY]" : " [SELECTING]")
                    + (slot == lobby.LocalSlot ? "  (YOU)" : "") + "\n";
            }
            text += "\n1-" + LobbyRules.JobCount + " JOB   SPACE READY   " + (lobby.CanStart ? "ENTER START   " : "") + "ESC LEAVE";
            GUI.Label(new Rect(0, Screen.height * .12f, Screen.width, Screen.height * .85f), text, style);
        }
    }
}
