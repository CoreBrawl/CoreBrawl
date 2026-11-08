using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    // Lives on the NetworkManager root, so it survives the move to Title.
    public sealed class Bootstrap : MonoBehaviour
    {
        // The lobby makes every Game entry time different, so the automated run follows the match phases instead of the clock.
        const float AutoTestTimeout = 120, ActDelay = 1, FinalFightSeconds = 2, SoloSeconds = 5;

        [Serializable]
        class AutoTestReport
        {
            public string finalState, finalScene, finalPlayers;
            public List<string> events = new List<string>();
            public List<string> samples = new List<string>();
        }

        readonly AutoTestReport report = new AutoTestReport();
        string reportPath;
        bool autoTest, autoHost, autoJoin, autoTeams, wasInLobby, lobbyActed, overActed, wasConnected;
        float autoTestAge, nextSample, lobbyAt, fightAt, overAt, offlineAt = -1;
        int lobbyVisits, fights, matchOvers, expectedPlayers;
        MatchPhase? lastPhase;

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
            // Every process of a run gets the same -corePlayers, so nobody readies before the room is full.
            expectedPlayers = int.TryParse(Argument(args, "-corePlayers"), out int players) ? players : ConnectionRules.MinPlayers;
            autoTeams = args.Contains("-coreTeams");
            if (autoTest) connection.StateChanged += Record;
            if (autoHost) connection.CreateRoom();
            else if (autoJoin = args.Contains("-coreJoin")) connection.Join(Argument(args, "-coreJoin"));
            SceneManager.LoadScene(SceneFlow.Title);
        }

        // Scenario for -corePlayers N players (-coreTeams: the host switches to team mode, default teams alternate A/B):
        // Lobby (host warrior, clients mage, all ready) → fight, every loser falls three times → rematch
        // → losers fall three times again → clients return to the Lobby → clients switch to gunner, all ready → host quits.
        // Losers: in free-for-all everyone but the last slot, in team mode team A.
        void Update()
        {
            if (!autoTest) return;
            autoTestAge += Time.unscaledDeltaTime;
            TrackLobby();
            TrackMatch();
            var mine = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).FirstOrDefault(player => player.IsOwner);
            TemporaryPlayerMover.AutomatedMove = fights > 0 && mine != null ? AutoMove(autoTestAge - fightAt, mine.Slot.Value, IsLoser(mine)) : 0;
            if (autoTestAge >= nextSample)
            {
                nextSample += 1;
                report.samples.Add(autoTestAge.ToString("F2") + "s " + SceneManager.GetActiveScene().name + " " + DescribeLobby() + DescribeMatch() + " " + DescribePlayers());
            }
            var state = ConnectionManager.Instance.State;
            wasConnected |= state == ConnectionState.Connected;
            if (wasConnected && state == ConnectionState.Offline && offlineAt < 0) offlineAt = autoTestAge;
            // Without -coreHost or -coreJoin there is no session to follow, so the run only checks that the game starts.
            bool done = autoHost ? fights >= 3 && GameManager.Instance != null && autoTestAge - fightAt >= FinalFightSeconds
                : autoJoin ? offlineAt >= 0 && autoTestAge - offlineAt >= ActDelay
                : autoTestAge >= SoloSeconds;
            if (done || autoTestAge >= AutoTestTimeout) Finish();
        }

        void TrackLobby()
        {
            var lobby = LobbyManager.Instance;
            bool inLobby = lobby != null && lobby.IsSpawned;
            if (inLobby && !wasInLobby)
            {
                lobbyVisits++;
                lobbyAt = autoTestAge;
                lobbyActed = false;
                // Before anyone readies, because a mode change clears every Ready.
                if (autoHost && autoTeams && lobbyVisits == 1) lobby.RequestModeRpc(MatchMode.Teams);
            }
            wasInLobby = inLobby;
            if (!inLobby || lobbyActed || lobby.Slots.Count < expectedPlayers || autoTestAge - lobbyAt < ActDelay) return;
            lobbyActed = true;
            // Logged before acting, so the second visit shows whether jobs were kept and Ready was cleared.
            report.events.Add(autoTestAge.ToString("F2") + "s Lobby visit " + lobbyVisits + " " + DescribeLobby());
            int job = lobbyVisits == 1 ? (autoHost ? 0 : 2) : (autoHost ? 0 : 3);
            lobby.RequestJobRpc(job);
            lobby.RequestReadyRpc(true);
        }

        void TrackMatch()
        {
            var game = GameManager.Instance;
            MatchPhase? phase = game != null && game.IsSpawned ? game.Phase.Value : (MatchPhase?)null;
            if (phase == MatchPhase.Fighting && lastPhase != MatchPhase.Fighting)
            {
                fights++;
                fightAt = autoTestAge;
                report.events.Add(autoTestAge.ToString("F2") + "s Fighting " + fights + " " + DescribePlayers());
            }
            if (phase == MatchPhase.MatchOver && lastPhase != MatchPhase.MatchOver)
            {
                matchOvers++;
                overAt = autoTestAge;
                overActed = false;
            }
            lastPhase = phase;
            if (phase != MatchPhase.MatchOver || overActed || autoTestAge - overAt < ActDelay) return;
            overActed = true;
            if (matchOvers == 1) game.RequestRematchRpc();
            else if (!autoHost) game.RequestReturnToLobbyRpc();
        }

        void Finish()
        {
            autoTest = false;
            report.finalState = ConnectionManager.Instance.State.ToString();
            report.finalScene = SceneManager.GetActiveScene().name;
            report.finalPlayers = DescribeMatch() + " " + DescribePlayers();
            if (autoTestAge >= AutoTestTimeout) report.events.Add("timed out");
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

        bool IsLoser(PlayerNetworkState player)
        {
            var game = GameManager.Instance;
            return game != null && game.Mode.Value == MatchMode.Teams ? player.Team.Value == 0 : player.Slot.Value != expectedPlayers - 1;
        }

        // Seconds since Fighting began. P1 and P2 walk toward the centre once so the reports can compare resting
        // positions, then each loser walks off the edge on its spawn side three times (even slots spawn left).
        // The side is fixed because players collide: heading for the nearer edge can run into someone standing there.
        static float AutoMove(float sinceFight, int slot, bool loser)
        {
            int outward = slot % 2 == 0 ? -1 : 1;
            if (sinceFight >= 3 && sinceFight < 3.4f) return slot < 2 ? -outward : 0;
            bool walkOff = sinceFight >= 4.5f && sinceFight < 6.1f || sinceFight >= 7 && sinceFight < 8.6f || sinceFight >= 9.5f && sinceFight < 11.1f;
            return loser && walkOff ? outward : 0;
        }

        static string DescribeLobby()
        {
            var lobby = LobbyManager.Instance;
            if (lobby == null || !lobby.IsSpawned) return "";
            return lobby.Mode.Value + " map " + lobby.MapId.Value + " " + string.Join(" ", Enumerable.Range(0, lobby.Slots.Count).Select(index => lobby.Slots[index]).Select(seat =>
                "P" + (seat.Slot + 1) + (seat.ClientId == NetworkManager.Singleton.LocalClientId ? "*" : "")
                + " job " + seat.JobId + " team " + seat.Team + (seat.Ready ? " ready" : " selecting"))) + " ";
        }

        static string DescribeMatch()
        {
            var game = GameManager.Instance;
            return game == null ? "-" : game.Phase.Value + " " + game.Mode.Value + (game.WinnerTeam.Value >= 0 ? " winner " + game.WinnerTeam.Value : "") + " map " + game.MapId.Value;
        }

        // "P1*" marks the player this process owns.
        static string DescribePlayers()
        {
            var players = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).OrderBy(player => player.Slot.Value);
            return string.Join(" ", players.Select(player =>
                "P" + (player.Slot.Value + 1) + (player.IsOwner ? "*" : "")
                + "(" + player.transform.position.x.ToString("F2") + "," + player.transform.position.y.ToString("F2") + ")"
                + " stock " + player.Stocks.Value + " job " + player.JobId.Value + " team " + player.Team.Value));
        }

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
