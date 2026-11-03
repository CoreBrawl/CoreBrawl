using Unity.Netcode;

namespace CoreBrawl
{
    // Values every screen needs about a player. The host writes them, except Facing, which the owner writes.
    public sealed class PlayerNetworkState : NetworkBehaviour
    {
        public const int StartingStocks = 3;

        public readonly NetworkVariable<int> Slot = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<int> JobId = new NetworkVariable<int>();
        public readonly NetworkVariable<int> Stocks = new NetworkVariable<int>(StartingStocks);
        public readonly NetworkVariable<float> DamagePercent = new NetworkVariable<float>();
        public readonly NetworkVariable<bool> HasUltimate = new NetworkVariable<bool>();
        public readonly NetworkVariable<sbyte> Facing = new NetworkVariable<sbyte>(1,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    }
}
