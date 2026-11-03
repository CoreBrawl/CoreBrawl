using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    public static class SceneFlow
    {
        public const string Title = "Title";
        public const string Game = "Game";
        public const string Prototype = "CoreBrawl";

        // Host only. Clients follow through NGO scene synchronization.
        public static bool LoadGame(NetworkManager network)
        {
            var status = network.SceneManager.LoadScene(Game, LoadSceneMode.Single);
            if (status == SceneEventProgressStatus.Started) return true;
            Debug.LogError("Could not load the Game scene: " + status);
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
