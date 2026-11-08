using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Host only: spawns each player after every client has finished loading this scene.
    public sealed class PlayerSpawner : MonoBehaviour
    {
        public NetworkObject[] jobPrefabs;   // index = LobbyRules job id
        public Transform[] spawnPoints;   // index = slot
        NetworkManager network;

        void OnEnable()
        {
            network = NetworkManager.Singleton;
            if (network != null && network.IsServer) network.SceneManager.OnLoadEventCompleted += SpawnPlayers;
        }

        void OnDisable()
        {
            if (network != null && network.SceneManager != null) network.SceneManager.OnLoadEventCompleted -= SpawnPlayers;
        }

        void SpawnPlayers(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName != gameObject.scene.name) return;
            foreach (ulong clientId in timedOut) Debug.LogWarning("Client " + clientId + " did not finish loading " + sceneName);
            // A client that timed out or left during the load is gone, so the host waits in the Lobby again.
            // NGO clears its scene-event lock once the host itself has loaded, so this load is accepted here.
            // MatchInProgress is already false when ConnectionManager started that Lobby load on the disconnect.
            if (completed.Count != MatchConfig.PlayerCount)
            {
                if (ConnectionManager.Instance.MatchInProgress) ConnectionManager.Instance.LoadScene(SceneFlow.Lobby);
                return;
            }
            foreach (ulong clientId in completed)
            {
                // Joining is refused while Game loads, so everyone here was seated by the lobby.
                int slot = MatchConfig.SlotOf(clientId);
                int job = MatchConfig.Jobs[slot];
                var player = Instantiate(jobPrefabs[job], spawnPoints[slot].position, Quaternion.identity);
                // destroyWithScene defaults to false, which would keep players alive after leaving the Game scene.
                player.SpawnAsPlayerObject(clientId, destroyWithScene: true);
                var state = player.GetComponent<PlayerNetworkState>();
                state.Slot.Value = slot;
                state.JobId.Value = job;
                state.Team.Value = MatchConfig.Teams[slot];
            }
            GameManager.Instance.ServerStartMatch(respawn: false);
        }
    }
}
