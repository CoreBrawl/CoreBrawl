using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    public static class SceneFlow
    {
        public const string Title = "Title";
        public const string Lobby = "Lobby";
        public const string Game = "Game";
        public const string Prototype = "CoreBrawl";

        // Host only. Clients follow through NGO scene synchronization.
        public static bool Load(NetworkManager network, string scene)
        {
            var status = network.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            if (status == SceneEventProgressStatus.Started) return true;
            Debug.LogError("Could not load the " + scene + " scene: " + status);
            return false;
        }

        // Used once the session has ended, so this is a plain local load.
        public static bool ReturnToTitle()
        {
            if (SceneManager.GetActiveScene().name == Title) return false;
            SceneManager.LoadScene(Title);
            return true;
        }
    }
}
