using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace CoreBrawl
{
    // Host runs the match through MatchRules and publishes the result; everyone reads the NetworkVariables.
    public sealed class GameManager : NetworkBehaviour
    {
        public static GameManager Instance { get; private set; }
        // Movement and attacks check this, so nobody acts during the countdown or after the match.
        public static bool CanAct => Instance != null && Instance.Phase.Value == MatchPhase.Fighting;

        public PlayerSpawner spawner;

        public readonly NetworkVariable<MatchPhase> Phase = new NetworkVariable<MatchPhase>();
        public readonly NetworkVariable<int> WinnerSlot = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<double> CountdownEndTime = new NetworkVariable<double>();

        readonly MatchRules rules = new MatchRules();

        public double CountdownRemaining => System.Math.Max(0, CountdownEndTime.Value - NetworkManager.ServerTime.Time);

        void Awake() { Instance = this; }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        // Host only. Fresh players already stand on their spawn points, so only a rematch moves them back.
        public void ServerStartMatch(bool respawn)
        {
            if (!IsServer) return;
            rules.Start(NetworkManager.ServerTime.Time);
            foreach (var player in Players())
            {
                player.Stocks.Value = rules.Stocks[player.Slot.Value];
                player.DamagePercent.Value = 0;
                player.HasUltimate.Value = false;
                if (respawn) player.RespawnRpc(SpawnPoint(player));
            }
            Publish();
        }

        // Host only. Team member 2's death zone calls this; repeats while the player respawns are ignored.
        public void ServerReportRingOut(ulong clientId)
        {
            if (!IsServer) return;
            var playerObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(clientId);
            var player = playerObject != null ? playerObject.GetComponent<PlayerNetworkState>() : null;
            if (player == null || !rules.RingOut(player.Slot.Value, NetworkManager.ServerTime.Time)) return;
            player.Stocks.Value = rules.Stocks[player.Slot.Value];
            player.DamagePercent.Value = 0;
            if (rules.Phase != MatchPhase.MatchOver) player.RespawnRpc(SpawnPoint(player));
            Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestRematchRpc(RpcParams rpcParams = default)
        {
            var playerObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(rpcParams.Receive.SenderClientId);
            if (playerObject != null && rules.VoteRematch(playerObject.GetComponent<PlayerNetworkState>().Slot.Value))
                ServerStartMatch(respawn: true);
        }

        void FixedUpdate()
        {
            if (!IsServer || !IsSpawned) return;
            if (rules.Tick(NetworkManager.ServerTime.Time)) Publish();
            // shortcut: fixed out-of-arena bounds from the prototype; replace with team member 2's death zone triggers.
            foreach (var player in Players())
            {
                var position = player.transform.position;
                if (Mathf.Abs(position.x) > 13.8f || position.y < -7.5f || position.y > 11) ServerReportRingOut(player.OwnerClientId);
            }
        }

        void Publish()
        {
            Phase.Value = rules.Phase;
            WinnerSlot.Value = rules.Winner;
            CountdownEndTime.Value = rules.CountdownEnd;
        }

        Vector3 SpawnPoint(PlayerNetworkState player) => spawner.spawnPoints[player.Slot.Value].position;

        IEnumerable<PlayerNetworkState> Players()
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerNetworkState>() : null;
                if (player != null) yield return player;
            }
        }
    }
}
