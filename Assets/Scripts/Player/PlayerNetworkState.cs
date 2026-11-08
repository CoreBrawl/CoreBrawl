using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace CoreBrawl
{
    // Values every screen needs about a player. The host writes them, except Facing, which the owner writes.
    public sealed class PlayerNetworkState : NetworkBehaviour
    {
        public const int StartingStocks = 3;

        public readonly NetworkVariable<int> Slot = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<int> JobId = new NetworkVariable<int>();
        public readonly NetworkVariable<int> Team = new NetworkVariable<int>();   // only meaningful in MatchMode.Teams
        public readonly NetworkVariable<int> Stocks = new NetworkVariable<int>(StartingStocks);
        public readonly NetworkVariable<float> DamagePercent = new NetworkVariable<float>();
        public readonly NetworkVariable<bool> HasUltimate = new NetworkVariable<bool>();
        public readonly NetworkVariable<sbyte> Facing = new NetworkVariable<sbyte>(1,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // The host decides, the owner moves: NetworkTransform.Teleport throws anywhere but on the owner.
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        public void RespawnRpc(Vector3 position)
        {
            var body = GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = position;
            GetComponent<NetworkTransform>().Teleport(position, transform.rotation, transform.localScale);
            Facing.Value = (sbyte)(position.x > 0 ? -1 : 1);
        }
    }
}
