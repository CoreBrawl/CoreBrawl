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

        // Owner only, in local Time.time: the owner's movement leaves the knockback alone until then.
        public bool Stunned => Time.time < stunnedUntil;
        float stunnedUntil;

        // Face travels with the request: the owner's Facing update may reach the host after the RPC.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void AttackRpc(bool ultimate, sbyte face)
        {
            if (GameManager.Instance != null) GameManager.Instance.ServerAttack(this, ultimate, face);
        }

        // The host judged the hit; only the owner can move this body (D2).
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        public void KnockbackRpc(Vector2 launch, float stun)
        {
            GetComponent<Rigidbody2D>().linearVelocity = launch;
            stunnedUntil = Time.time + stun;
        }

        // The host decides, the owner moves: NetworkTransform.Teleport throws anywhere but on the owner.
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        public void RespawnRpc(Vector3 position)
        {
            var body = GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            stunnedUntil = 0;
            body.position = position;
            GetComponent<NetworkTransform>().Teleport(position, transform.rotation, transform.localScale);
            Facing.Value = (sbyte)(position.x > 0 ? -1 : 1);
        }
    }
}
