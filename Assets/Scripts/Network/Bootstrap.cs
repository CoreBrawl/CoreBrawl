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

        [Serializable] class AutoTestReport { public string finalState; public List<string> events = new List<string>(); }

        readonly AutoTestReport report = new AutoTestReport();
        string reportPath;
        bool autoTest;
        float autoTestAge;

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
            reportPath = Argument(args, "-coreReport");
            if (autoTest) connection.StateChanged += Record;
            if (args.Contains("-coreHost")) connection.CreateRoom();
            else if (args.Contains("-coreJoin")) connection.Join(Argument(args, "-coreJoin"));
            SceneManager.LoadScene(SceneFlow.Title);
        }

        void Update()
        {
            if (!autoTest) return;
            autoTestAge += Time.unscaledDeltaTime;
            if (autoTestAge < AutoTestSeconds) return;
            autoTest = false;
            report.finalState = ConnectionManager.Instance.State.ToString();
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

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
