namespace CoreBrawl
{
    // Host only. What the lobby chose, kept while the Lobby scene is unloaded so Game can spawn it and Lobby can restore it.
    public static class MatchConfig
    {
        // index = slot
        public static readonly bool[] Filled = new bool[MatchRules.Players];
        public static readonly ulong[] Clients = new ulong[MatchRules.Players];
        public static readonly int[] Jobs = new int[MatchRules.Players];
        public static readonly int[] Teams = new int[MatchRules.Players];
        public static int MapId;
        public static MatchMode Mode;
        public static bool HasValue;

        public static int PlayerCount => System.Array.FindAll(Filled, filled => filled).Length;

        public static void Save(LobbyRules rules, ulong[] clients)
        {
            rules.Filled.CopyTo(Filled, 0);
            clients.CopyTo(Clients, 0);
            rules.Jobs.CopyTo(Jobs, 0);
            rules.Teams.CopyTo(Teams, 0);
            MapId = rules.Map;
            Mode = rules.Mode;
            HasValue = true;
        }

        public static int SlotOf(ulong clientId)
        {
            for (int slot = 0; slot < Filled.Length; slot++)
                if (Filled[slot] && Clients[slot] == clientId) return slot;
            return -1;
        }

        public static void Clear()
        {
            System.Array.Clear(Filled, 0, Filled.Length);
            System.Array.Clear(Jobs, 0, Jobs.Length);
            System.Array.Clear(Teams, 0, Teams.Length);
            MapId = 0;
            Mode = MatchMode.FreeForAll;
            HasValue = false;
        }
    }
}
