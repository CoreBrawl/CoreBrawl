using System.Linq;

namespace CoreBrawl
{
    public enum MatchPhase { WaitingForPlayers, Countdown, Fighting, MatchOver }

    // Match rules without networking, so the editor checks can run them. Times are NGO server time in seconds.
    public sealed class MatchRules
    {
        public const int Players = 2;
        public const double CountdownSeconds = 3;
        // The host keeps seeing a respawned player at the old spot for a few ticks, so ring-outs are ignored meanwhile.
        public const double RespawnGuardSeconds = 1;

        public MatchPhase Phase { get; private set; }
        public double CountdownEnd { get; private set; }
        public int Winner { get; private set; } = -1;
        public readonly int[] Stocks = new int[Players];
        readonly double[] guardUntil = new double[Players];
        readonly bool[] rematch = new bool[Players];

        public void Start(double now)
        {
            Phase = MatchPhase.Countdown;
            CountdownEnd = now + CountdownSeconds;
            Winner = -1;
            for (int slot = 0; slot < Players; slot++)
            {
                Stocks[slot] = PlayerNetworkState.StartingStocks;
                guardUntil[slot] = 0;
                rematch[slot] = false;
            }
        }

        // True when the phase changed.
        public bool Tick(double now)
        {
            if (Phase != MatchPhase.Countdown || now < CountdownEnd) return false;
            Phase = MatchPhase.Fighting;
            return true;
        }

        // True when the ring-out cost a stock.
        public bool RingOut(int slot, double now)
        {
            if (Phase != MatchPhase.Fighting || !IsSlot(slot) || now < guardUntil[slot]) return false;
            guardUntil[slot] = now + RespawnGuardSeconds;
            if (--Stocks[slot] <= 0)
            {
                Phase = MatchPhase.MatchOver;
                Winner = 1 - slot;
            }
            return true;
        }

        // True once both players asked; the caller then restarts the match.
        public bool VoteRematch(int slot)
        {
            if (Phase != MatchPhase.MatchOver || !IsSlot(slot)) return false;
            rematch[slot] = true;
            return rematch.All(vote => vote);
        }

        static bool IsSlot(int slot) => slot >= 0 && slot < Players;
    }
}
