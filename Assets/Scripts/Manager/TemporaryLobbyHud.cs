using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // shortcut: IMGUI placeholder with English text (no Korean font in IMGUI); team member 3's character select screen replaces it.
    public sealed class TemporaryLobbyHud : MonoBehaviour
    {
        static readonly string[] JobNames = { "KAIN", "VESPER", "ORIN", "RUAN", "TAEK" };
        static readonly string[] MapNames = { "BASIC" };
        static readonly string[] TeamNames = { "TEAM A", "TEAM B" };

        bool poster;
        void Awake()
        {
            var prefab=Resources.Load<LanCharacterSelect>("CharacterSelect/Canvas_LanCharacterSelect");
            if(prefab==null) { Debug.LogError("LAN character selection prefab missing"); return; }
            Instantiate(prefab); poster=true;
        }

        void Update()
        {
            if(poster) return;
            var lobby = LobbyManager.Instance;
            var keyboard = Keyboard.current;
            if (lobby == null || !lobby.IsSpawned || keyboard == null || !Application.isFocused) return;
            if (keyboard.escapeKey.wasPressedThisFrame) ConnectionManager.Instance.Leave();
            for (int job = 0; job < LobbyRules.JobCount; job++)
                if (keyboard[Key.Digit1 + job].wasPressedThisFrame) lobby.RequestJobRpc(job);
            bool seated = TryGetMine(lobby, out var mine);
            if (keyboard.spaceKey.wasPressedThisFrame && seated) lobby.RequestReadyRpc(!mine.Ready);
            if (keyboard.tKey.wasPressedThisFrame && seated) lobby.RequestTeamRpc((mine.Team + 1) % LobbyRules.TeamCount);
            if (!lobby.IsServer) return;
            if (keyboard.mKey.wasPressedThisFrame) lobby.RequestMapRpc((lobby.MapId.Value + 1) % LobbyRules.MapCount);
            if (keyboard.gKey.wasPressedThisFrame)
                lobby.RequestModeRpc(lobby.Mode.Value == MatchMode.Teams ? MatchMode.FreeForAll : MatchMode.Teams);
        }

        void OnGUI()
        {
            if(poster) return;
            var lobby = LobbyManager.Instance;
            if (lobby == null || !lobby.IsSpawned) return;
            bool teams = lobby.Mode.Value == MatchMode.Teams;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.UpperCenter };
            string text = lobby.IsServer ? "HOST IP " + string.Join("  ", ConnectionManager.Instance.LocalAddresses) + "\n\n" : "\n\n";
            text += "MODE : " + (teams ? "TEAMS" : "FREE FOR ALL") + "     MAP : " + MapNames[lobby.MapId.Value] + "\n\n";
            for (int slot = 0; slot < ConnectionRules.MaxPlayers; slot++)
            {
                text += "P" + (slot + 1) + " : ";
                if (!TryGetSlot(lobby, slot, out var seat)) { text += "WAITING\n"; continue; }
                text += JobNames[seat.JobId] + (teams ? "  " + TeamNames[seat.Team] : "") + (seat.Ready ? " [READY]" : " [SELECTING]")
                    + (seat.ClientId == NetworkManager.Singleton.LocalClientId ? "  (YOU)" : "") + "\n";
            }
            text += "\n1-" + LobbyRules.JobCount + " JOB   " + (teams ? "T TEAM   " : "") + "SPACE READY   " + (lobby.IsServer ? "G MODE   M MAP   " : "") + "ESC LEAVE";
            GUI.Label(new Rect(0, Screen.height * .12f, Screen.width, Screen.height * .85f), text, style);
        }

        static bool TryGetMine(LobbyManager lobby, out LobbySlot mine)
        {
            foreach (var seat in lobby.Slots)
                if (seat.ClientId == NetworkManager.Singleton.LocalClientId) { mine = seat; return true; }
            mine = default;
            return false;
        }

        static bool TryGetSlot(LobbyManager lobby, int slot, out LobbySlot found)
        {
            foreach (var seat in lobby.Slots)
                if (seat.Slot == slot) { found = seat; return true; }
            found = default;
            return false;
        }
    }
}
