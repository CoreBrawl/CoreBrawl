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
        const float AutoTestSeconds = 26, AutoRematchAt = 20;

        [Serializable]
        class AutoTestReport
        {
            public string finalState, finalScene, finalPlayers;
            public List<string> events = new List<string>();
            public List<string> samples = new List<string>();
        }

        readonly AutoTestReport report = new AutoTestReport();
        string reportPath;
        bool autoTest, autoHost, autoVoted;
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
            TemporaryPlayerMover.AutomatedMove = AutoMove(autoTestAge, autoHost);
            var game = GameManager.Instance;
            if (!autoVoted && autoTestAge >= AutoRematchAt && game != null && game.Phase.Value == MatchPhase.MatchOver)
            {
                autoVoted = true;
                game.RequestRematchRpc();
            }
            if (autoTestAge >= nextSample)
            {
                nextSample += 1;
                report.samples.Add(autoTestAge.ToString("F2") + "s " + SceneManager.GetActiveScene().name + " " + DescribeMatch() + " " + DescribePlayers());
            }
            if (autoTestAge < AutoTestSeconds) return;
            autoTest = false;
            report.finalState = ConnectionManager.Instance.State.ToString();
            report.finalScene = SceneManager.GetActiveScene().name;
            report.finalPlayers = DescribeMatch() + " " + DescribePlayers();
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

        // Both players walk toward the centre once so the reports can compare resting positions,
        // then the host walks off the left edge three times to lose the match.
        static float AutoMove(float age, bool host)
        {
            if (age >= 9 && age < 9.4f) return host ? 1 : -1;
            bool walkOff = age >= 10.5f && age < 11.7f || age >= 13 && age < 14.2f || age >= 15.5f && age < 16.7f;
            return host && walkOff ? -1 : 0;
        }

        static string DescribeMatch()
        {
            var game = GameManager.Instance;
            return game == null ? "-" : game.Phase.Value + (game.WinnerSlot.Value >= 0 ? " winner P" + (game.WinnerSlot.Value + 1) : "");
        }

        // "P1*" marks the player this process owns.
        static string DescribePlayers()
        {
            var players = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).OrderBy(player => player.Slot.Value);
            return string.Join(" ", players.Select(player =>
                "P" + (player.Slot.Value + 1) + (player.IsOwner ? "*" : "")
                + "(" + player.transform.position.x.ToString("F2") + "," + player.transform.position.y.ToString("F2") + ")"
                + " stock " + player.Stocks.Value));
        }

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
