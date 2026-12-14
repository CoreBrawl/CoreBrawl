using System.Linq;

namespace CoreBrawl
{
    // Lobby rules without networking, so the editor checks can run them. Slot 0 is the host.
    public sealed class LobbyRules
    {
        // Portrait order in the LAN lobby. LanArenaSession maps these to the arena roster.
        // MapCount must match GameManager.mapPrefabs; the setup checks compare them.
        public const int Kain = 0, Vesper = 1, Orin = 2, Ruan = 3, Taek = 4;
        public const int JobCount = 5, MapCount = 1, TeamCount = 2;

        public readonly bool[] Filled = new bool[ConnectionRules.MaxPlayers];
        public readonly bool[] Ready = new bool[ConnectionRules.MaxPlayers];
        public readonly int[] Jobs = new int[ConnectionRules.MaxPlayers];
        public readonly int[] Teams = new int[ConnectionRules.MaxPlayers];
        public int Map { get; private set; }
        public MatchMode Mode { get; private set; }

        // Uneven teams (2 v 1) are allowed, but one team alone would win before the match began.
        public bool AllReady
        {
            get
            {
                var seated = Enumerable.Range(0, ConnectionRules.MaxPlayers).Where(slot => Filled[slot]).ToArray();
                return seated.Length >= ConnectionRules.MinPlayers && seated.All(slot => Ready[slot])
                    && (Mode != MatchMode.Teams || seated.Select(slot => Teams[slot]).Distinct().Count() > 1);
            }
        }

        // Alternating teams keep a fresh 2 or 4 player team match even without anyone choosing.
        public void Join(int slot)
        {
            if (!IsSlot(slot)) return;
            Filled[slot] = true;
            Ready[slot] = false;
            Jobs[slot] = 0;
            Teams[slot] = slot % TeamCount;
        }

        // Everyone who stays must confirm again, so a changed room never starts on a stale Ready.
        public void Leave(int slot)
        {
            if (!IsSlot(slot)) return;
            Filled[slot] = false;
            ClearReady();
        }

        // Each call returns true when it was accepted.
        public bool SetJob(int slot, int job)
        {
            if (!IsFilled(slot) || job < 0 || job >= JobCount) return false;
            if (Jobs[slot] != job) Ready[slot] = false;
            Jobs[slot] = job;
            return true;
        }

        public bool SetTeam(int slot, int team)
        {
            if (Mode != MatchMode.Teams || !IsFilled(slot) || team < 0 || team >= TeamCount) return false;
            if (Teams[slot] != team) Ready[slot] = false;
            Teams[slot] = team;
            return true;
        }

        public bool SetReady(int slot, bool ready)
        {
            if (!IsFilled(slot)) return false;
            Ready[slot] = ready;
            return true;
        }

        public bool SetMap(int map)
        {
            if (map < 0 || map >= MapCount) return false;
            if (Map != map) ClearReady();
            Map = map;
            return true;
        }

        public bool SetMode(MatchMode mode)
        {
            if (mode != MatchMode.FreeForAll && mode != MatchMode.Teams) return false;
            if (Mode != mode) ClearReady();
            Mode = mode;
            return true;
        }

        void ClearReady()
        {
            for (int slot = 0; slot < Ready.Length; slot++) Ready[slot] = false;
        }

        bool IsFilled(int slot) => IsSlot(slot) && Filled[slot];
        static bool IsSlot(int slot) => slot >= 0 && slot < ConnectionRules.MaxPlayers;
    }
}
