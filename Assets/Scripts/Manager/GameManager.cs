using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Host runs the match through MatchRules and publishes the result; everyone reads the NetworkVariables.
    public sealed class GameManager : NetworkBehaviour
    {
        public static GameManager Instance { get; private set; }
        // Movement and attacks check this, so nobody acts during the countdown or after the match.
        public static bool CanAct => Instance != null && Instance.Phase.Value == MatchPhase.Fighting;

        public PlayerSpawner spawner;
        public GameObject[] mapPrefabs;   // index = map id, length = LobbyRules.MapCount

        public readonly NetworkVariable<MatchPhase> Phase = new NetworkVariable<MatchPhase>();
        // Winning team, -1 while undecided. In free-for-all every player is their own team, so this is the slot.
        public readonly NetworkVariable<int> WinnerTeam = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<MatchMode> Mode = new NetworkVariable<MatchMode>();
        public readonly NetworkVariable<double> CountdownEndTime = new NetworkVariable<double>();
        public readonly NetworkVariable<int> MapId = new NetworkVariable<int>();

        readonly MatchRules rules = new MatchRules();
        bool returning;

        public double CountdownRemaining => System.Math.Max(0, CountdownEndTime.Value - NetworkManager.ServerTime.Time);

        void Awake() { Instance = this; }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        // The map is static ground, so each side builds it locally (D3). MapId arrives with the spawn on clients.
        // shortcut: spawn points stay in the Game scene; move them into the map prefabs once maps differ in layout.
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                MapId.Value = MatchConfig.MapId;
                Mode.Value = MatchConfig.Mode;
            }
            var map = Instantiate(mapPrefabs[MapId.Value]);
            SceneManager.MoveGameObjectToScene(map, gameObject.scene);
        }

        // Host only. Fresh players already stand on their spawn points, so only a rematch moves them back.
        public void ServerStartMatch(bool respawn)
        {
            if (!IsServer) return;
            var teams = new int[MatchRules.Players];
            for (int slot = 0; slot < teams.Length; slot++) teams[slot] = -1;
            foreach (var player in Players()) teams[player.Slot.Value] = TeamOf(player);
            rules.Start(NetworkManager.ServerTime.Time, teams);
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
            // shortcut: a player out of stocks keeps falling off-screen; add a spectator state when the real HUD arrives.
            if (rules.Phase != MatchPhase.MatchOver && player.Stocks.Value > 0) player.RespawnRpc(SpawnPoint(player));
            Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestRematchRpc(RpcParams rpcParams = default)
        {
            var playerObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(rpcParams.Receive.SenderClientId);
            if (playerObject != null && rules.VoteRematch(playerObject.GetComponent<PlayerNetworkState>().Slot.Value))
                ServerStartMatch(respawn: true);
        }

        // One player is enough; unlike a rematch there is nothing to agree on.
        [Rpc(SendTo.Server)]
        public void RequestReturnToLobbyRpc()
        {
            if (returning || rules.Phase != MatchPhase.MatchOver) return;
            returning = ConnectionManager.Instance.LoadScene(SceneFlow.Lobby);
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
            WinnerTeam.Value = rules.Winner;
            CountdownEndTime.Value = rules.CountdownEnd;
        }

        public int TeamOf(PlayerNetworkState player) => Mode.Value == MatchMode.Teams ? player.Team.Value : player.Slot.Value;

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
