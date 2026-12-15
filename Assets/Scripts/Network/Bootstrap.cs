using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Lives on the NetworkManager root, so it survives the move to Title.
    public sealed class Bootstrap : MonoBehaviour
    {
        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var connection = ConnectionManager.Instance;
            if (args.Contains("-coreHost")) connection.CreateRoom();
            else if (args.Contains("-coreJoin")) connection.Join(Argument(args, "-coreJoin"));
            SceneManager.LoadScene(SceneFlow.Title);
        }

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
