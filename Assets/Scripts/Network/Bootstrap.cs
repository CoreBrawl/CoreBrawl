using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Lives on the NetworkManager root, so it survives the move to Title.
    public sealed class Bootstrap : MonoBehaviour
    {
        const float AutoTestSeconds = 16;
        // Both players walk toward the centre once, then stop, so both reports can compare resting positions.
        const float AutoMoveStart = 6, AutoMoveEnd = 6.4f;

        [Serializable]
        class AutoTestReport
        {
            public string finalState, finalScene, finalPlayers;
            public List<string> events = new List<string>();
            public List<string> samples = new List<string>();
        }

        readonly AutoTestReport report = new AutoTestReport();
        string reportPath;
        bool autoTest, autoHost;
        float autoTestAge, nextSample;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-corePrototype"))
            {
                // CoreBrawlGame builds its own NetworkManager until M3 replaces the prototype.
                Destroy(gameObject);
                SceneManager.LoadScene(SceneFlow.Prototype);
                return;
            }

            var connection = ConnectionManager.Instance;
            autoTest = args.Contains("-coreSmoke");
            autoHost = args.Contains("-coreHost");
            reportPath = Argument(args, "-coreReport");
            if (autoTest) connection.StateChanged += Record;
            if (autoHost) connection.CreateRoom();
            else if (args.Contains("-coreJoin")) connection.Join(Argument(args, "-coreJoin"));
            SceneManager.LoadScene(SceneFlow.Title);
        }

        void Update()
        {
            if (!autoTest) return;
            autoTestAge += Time.unscaledDeltaTime;
            bool moving = autoTestAge >= AutoMoveStart && autoTestAge < AutoMoveEnd;
            TemporaryPlayerMover.AutomatedMove = moving ? (autoHost ? 1 : -1) : 0;
            if (autoTestAge >= nextSample)
            {
                nextSample += 1;
                report.samples.Add(autoTestAge.ToString("F2") + "s " + SceneManager.GetActiveScene().name + " " + DescribePlayers());
            }
            if (autoTestAge < AutoTestSeconds) return;
            autoTest = false;
            report.finalState = ConnectionManager.Instance.State.ToString();
            report.finalScene = SceneManager.GetActiveScene().name;
            report.finalPlayers = DescribePlayers();
            if (!string.IsNullOrEmpty(reportPath)) File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            Application.Quit();
        }

        void OnDestroy()
        {
            if (ConnectionManager.Instance != null) ConnectionManager.Instance.StateChanged -= Record;
        }

        void Record(ConnectionState state, string reason)
        {
            report.events.Add(autoTestAge.ToString("F2") + "s " + state + " " + reason);
        }

        // "P1*" marks the player this process owns.
        static string DescribePlayers()
        {
            var players = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).OrderBy(player => player.Slot.Value);
            return string.Join(" ", players.Select(player =>
                "P" + (player.Slot.Value + 1) + (player.IsOwner ? "*" : "")
                + "(" + player.transform.position.x.ToString("F2") + "," + player.transform.position.y.ToString("F2") + ")"));
        }

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
