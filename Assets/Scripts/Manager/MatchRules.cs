using System.Linq;

namespace CoreBrawl
{
    public enum MatchPhase { WaitingForPlayers, Countdown, Fighting, MatchOver }
    public enum MatchMode { FreeForAll, Teams }

    // Match rules without networking, so the editor checks can run them. Times are NGO server time in seconds.
    // Free-for-all gives every player a team of their own, so one rule covers both modes: the last team standing wins.
    public sealed class MatchRules
    {
        public const int Players = ConnectionRules.MaxPlayers;
        public const double CountdownSeconds = 3;
        // The host keeps seeing a respawned player at the old spot for a few ticks, so ring-outs are ignored meanwhile.
        public const double RespawnGuardSeconds = 1;
        // The prototype's core timings: first core 12 s into the fight, the next one 22 s after it breaks.
        public const double CoreFirstSeconds = 12, CoreRespawnSeconds = 22;

        public MatchPhase Phase { get; private set; }
        public double CountdownEnd { get; private set; }
        public int Winner { get; private set; } = -1;   // winning team; in free-for-all the team is the slot
        public readonly int[] Stocks = new int[Players];
        public readonly int[] Teams = new int[Players];  // -1 = empty slot
        public float CoreHp { get; private set; }   // 0 while the core is down
        double coreSpawnAt;
        readonly double[] guardUntil = new double[Players];
        readonly double[] nextAttack = new double[Players];
        readonly bool[] rematch = new bool[Players];

        public MatchRules() { for (int slot = 0; slot < Players; slot++) Teams[slot] = -1; }

        public void Start(double now, int[] teams)
        {
            Phase = MatchPhase.Countdown;
            CountdownEnd = now + CountdownSeconds;
            Winner = -1;
            CoreHp = 0;
            coreSpawnAt = CountdownEnd + CoreFirstSeconds;
            for (int slot = 0; slot < Players; slot++)
            {
                Teams[slot] = teams[slot];
                Stocks[slot] = IsSeated(slot) ? PlayerNetworkState.StartingStocks : 0;
                guardUntil[slot] = nextAttack[slot] = 0;
                rematch[slot] = false;
            }
        }

        // True when the phase changed or the core came online.
        public bool Tick(double now)
        {
            if (Phase == MatchPhase.Fighting && CoreHp <= 0 && now >= coreSpawnAt)
            {
                CoreHp = CombatRules.CoreMaxHp;
                return true;
            }
            if (Phase != MatchPhase.Countdown || now < CountdownEnd) return false;
            Phase = MatchPhase.Fighting;
            return true;
        }

        // True when the ring-out cost a stock. Players who are out of stocks stay out until the next match.
        public bool RingOut(int slot, double now)
        {
            if (Phase != MatchPhase.Fighting || !IsSeated(slot) || Stocks[slot] <= 0 || now < guardUntil[slot]) return false;
            guardUntil[slot] = now + RespawnGuardSeconds;
            if (--Stocks[slot] > 0) return true;
            var standing = Enumerable.Range(0, Players).Where(other => Stocks[other] > 0).Select(other => Teams[other]).Distinct().ToArray();
            if (standing.Length <= 1)
            {
                Phase = MatchPhase.MatchOver;
                Winner = standing.Length == 1 ? standing[0] : -1;
            }
            return true;
        }

        // True when the swing goes ahead; the host-side cooldown also caps how fast a client can send attacks.
        public bool TryAttack(int slot, double now)
        {
            if (Phase != MatchPhase.Fighting || !IsSeated(slot) || Stocks[slot] <= 0 || now < nextAttack[slot]) return false;
            nextAttack[slot] = now + CombatRules.AttackCooldown;
            return true;
        }

        // A player who just respawned may still stand at the old spot on the host, so hits wait out the ring-out guard.
        public bool Guarded(int slot, double now) => IsSeated(slot) && now < guardUntil[slot];

        // True when this hit broke the core; the caller grants the ultimate to the attacker.
        public bool HitCore(float damage, double now)
        {
            if (Phase != MatchPhase.Fighting || CoreHp <= 0) return false;
            CoreHp = System.Math.Max(0, CoreHp - damage);
            if (CoreHp > 0) return false;
            coreSpawnAt = now + CoreRespawnSeconds;
            return true;
        }

        // True once every seated player asked; the caller then restarts the match.
        public bool VoteRematch(int slot)
        {
            if (Phase != MatchPhase.MatchOver || !IsSeated(slot)) return false;
            rematch[slot] = true;
            return Enumerable.Range(0, Players).All(other => !IsSeated(other) || rematch[other]);
        }

        bool IsSeated(int slot) => slot >= 0 && slot < Players && Teams[slot] >= 0;
    }
}
