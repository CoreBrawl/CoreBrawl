using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Host only: spawns each player after every client has finished loading this scene.
    public sealed class PlayerSpawner : MonoBehaviour
    {
        public NetworkObject playerPrefab;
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
            foreach (ulong clientId in completed)
            {
                // M4 replaces this with the slot chosen in the lobby.
                int slot = clientId == NetworkManager.ServerClientId ? 0 : 1;
                var player = Instantiate(playerPrefab, spawnPoints[slot].position, Quaternion.identity);
                // destroyWithScene defaults to false, which would keep players alive after leaving the Game scene.
                player.SpawnAsPlayerObject(clientId, destroyWithScene: true);
                player.GetComponent<PlayerNetworkState>().Slot.Value = slot;
            }
            foreach (ulong clientId in timedOut) Debug.LogWarning("Client " + clientId + " did not finish loading " + sceneName);
            // A client that timed out is dropped by ConnectionManager, so the match only starts with both players.
            if (completed.Count == ConnectionRules.MaxPlayers) GameManager.Instance.ServerStartMatch(respawn: false);
        }
    }
}
