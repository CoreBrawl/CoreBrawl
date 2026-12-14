using System.Linq;

namespace CoreBrawl
{
    // Lobby rules without networking, so the editor checks can run them. Slot 0 is the host.
    public sealed class LobbyRules
    {
        // Portrait order in the LAN lobby. LanArenaSession maps these to the arena roster.
        public const int Kain = 0, Vesper = 1, Orin = 2, Ruan = 3, Taek = 4;
        public const int JobCount = 5;

        public readonly bool[] Filled = new bool[ConnectionRules.MaxPlayers];
        public readonly bool[] Ready = new bool[ConnectionRules.MaxPlayers];
        public readonly int[] Jobs = new int[ConnectionRules.MaxPlayers];

        public bool AllReady
        {
            get
            {
                var seated = Enumerable.Range(0, ConnectionRules.MaxPlayers).Where(slot => Filled[slot]).ToArray();
                return seated.Length >= ConnectionRules.MinPlayers && seated.All(slot => Ready[slot]);
            }
        }

        public void Join(int slot)
        {
            if (!IsSlot(slot)) return;
            Filled[slot] = true;
            Ready[slot] = false;
            Jobs[slot] = 0;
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

        public bool SetReady(int slot, bool ready)
        {
            if (!IsFilled(slot)) return false;
            Ready[slot] = ready;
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
