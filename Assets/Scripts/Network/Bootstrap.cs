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
        // P1 swings once per fight after walking in, so the reports show the host-judged hit and the owner-applied knockback.
        const float AttackSeconds = 3.8f;

        [Serializable]
        class AutoTestReport
        {
            public string finalState, finalScene, finalPlayers;
            public List<string> events = new List<string>();
            public List<string> samples = new List<string>();
        }

        // -coreCase variants of the run, each acted out by one process picked by its slot:
        // FightQuit: the last slot kills its process 2 s into the first fight (§8 scenario 7, host back to the Lobby).
        // LoadQuit: the last slot leaves as soon as the Game load starts.
        // LobbyRejoin: P2 leaves the first Lobby and joins again into its empty slot as a new client (scenario 6).
        // ReadySpam: every client sends Ready and then two job changes in one frame (scenario 10).
        const string FightQuit = "fightQuit", LoadQuit = "loadQuit", LobbyRejoin = "lobbyRejoin", ReadySpam = "readySpam";
        // QuitLobbySeconds gives the remaining clients time to finish loading the Lobby before the host ends the run.
        const float FightQuitSeconds = 2, QuitLobbySeconds = 4;

        readonly AutoTestReport report = new AutoTestReport();
        string reportPath, autoCase, joinAddress;
        bool autoTest, autoHost, autoJoin, autoTeams, wasInLobby, overActed, wasConnected, caseActed, rejoinPending;
        float autoTestAge, nextSample, lobbyAt, fightAt, overAt, offlineAt = -1;
        int lobbyVisits, fights, matchOvers, expectedPlayers, teamASize, lobbySlot = -1, attackedFight;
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
            teamASize = int.TryParse(Argument(args, "-coreTeamA"), out int teamA) ? teamA : 0;
            autoCase = Argument(args, "-coreCase");
            joinAddress = Argument(args, "-coreJoin");
            if (autoTest) connection.StateChanged += Record;
            if (autoHost) connection.CreateRoom();
            else if (autoJoin = args.Contains("-coreJoin")) connection.Join(joinAddress);
            SceneManager.LoadScene(SceneFlow.Title);
        }

        // Scenario for -corePlayers N players (-coreTeams: the host switches to team mode, default teams alternate A/B):
        // Lobby (host warrior, clients mage, all ready) → fight, every loser falls three times → rematch
        // → losers fall three times again → clients return to the Lobby → clients switch to gunner, all ready → host quits.
        // Losers: in free-for-all everyone but the last slot, in team mode team A.
        // -coreTeamA N puts the first N slots on team A instead of alternating (4 players, 3 → a 3:1 match).
        void Update()
        {
            if (!autoTest) return;
            autoTestAge += Time.unscaledDeltaTime;
            TrackLobby();
            TrackMatch();
            var mine = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None).FirstOrDefault(player => player.IsOwner);
            TemporaryPlayerMover.AutomatedMove = fights > 0 && mine != null ? AutoMove(autoTestAge - fightAt, mine.Slot.Value, IsLoser(mine)) : 0;
            if (mine != null && mine.Slot.Value == 0 && attackedFight != fights && autoTestAge - fightAt >= AttackSeconds)
            {
                attackedFight = fights;
                report.events.Add(autoTestAge.ToString("F2") + "s attack " + DescribePlayers());
                mine.AttackRpc(false, mine.Facing.Value);
            }
            if (autoCase == FightQuit && !caseActed && fights == 1 && mine != null && mine.Slot.Value == expectedPlayers - 1 && autoTestAge - fightAt >= FightQuitSeconds)
            {
                caseActed = true;
                report.events.Add(autoTestAge.ToString("F2") + "s killing this process mid-fight");
                Finish(kill: true);
                return;
            }
            if (autoTestAge >= nextSample)
            {
                nextSample += 1;
                report.samples.Add(autoTestAge.ToString("F2") + "s " + SceneManager.GetActiveScene().name + " " + DescribeLobby() + DescribeMatch() + " " + DescribePlayers());
            }
            var connection = ConnectionManager.Instance;
            // Wait for Title so the rejoin does not race the scene load that ended the old session.
            if (rejoinPending && connection.State == ConnectionState.Offline && SceneManager.GetActiveScene().name == SceneFlow.Title)
            {
                rejoinPending = false;
                wasConnected = false;
                offlineAt = -1;
                connection.Join(joinAddress);
            }
            var state = connection.State;
            wasConnected |= state == ConnectionState.Connected;
            if (wasConnected && state == ConnectionState.Offline && offlineAt < 0) offlineAt = autoTestAge;
            // Without -coreHost or -coreJoin there is no session to follow, so the run only checks that the game starts.
            // In the quit cases the host stops once the remaining players are back in the Lobby.
            bool quitCase = autoCase == FightQuit || autoCase == LoadQuit;
            bool done = autoHost ? quitCase ? lobbyVisits >= 2 && wasInLobby && autoTestAge - lobbyAt >= QuitLobbySeconds
                    : fights >= 3 && GameManager.Instance != null && autoTestAge - fightAt >= FinalFightSeconds
                : autoJoin ? !rejoinPending && offlineAt >= 0 && autoTestAge - offlineAt >= ActDelay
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
                report.events.Add(autoTestAge.ToString("F2") + "s entered Lobby " + lobbyVisits);
                // Before anyone readies, because a mode change clears every Ready.
                if (autoHost && autoTeams && lobbyVisits == 1) lobby.RequestModeRpc(MatchMode.Teams);
            }
            // A client never sees the all-ready list: the Lobby despawns as soon as the Game load starts, so that is the cue.
            if (autoCase == LoadQuit && !caseActed && wasInLobby && !inLobby && lobbySlot == expectedPlayers - 1)
            {
                caseActed = true;
                report.events.Add(autoTestAge.ToString("F2") + "s leaving while Game loads");
                ConnectionManager.Instance.Leave();
            }
            wasInLobby = inLobby;
            if (!inLobby || lobby.Slots.Count < expectedPlayers) return;
            var seats = Enumerable.Range(0, lobby.Slots.Count).Select(index => lobby.Slots[index]).ToArray();
            int mine = Array.FindIndex(seats, seat => seat.ClientId == NetworkManager.Singleton.LocalClientId);
            if (mine < 0) return;
            int slot = lobbySlot = seats[mine].Slot;
            if (autoTestAge - lobbyAt < ActDelay || autoTeams && lobby.Mode.Value != MatchMode.Teams) return;
            // Acting again whenever this seat is not ready covers Ready cleared by someone leaving or joining.
            if (seats[mine].Ready) return;
            lobbyAt = autoTestAge;
            // Logged before acting, so the second visit shows whether jobs were kept and Ready was cleared.
            report.events.Add(autoTestAge.ToString("F2") + "s Lobby visit " + lobbyVisits + " " + DescribeLobby());
            if (autoCase == LobbyRejoin && !caseActed && slot == 1)
            {
                caseActed = true;
                rejoinPending = true;
                ConnectionManager.Instance.Leave();
                return;
            }
            int job = fights == 0 ? (autoHost ? 0 : 2) : (autoHost ? 0 : 3);
            if (teamASize > 0) lobby.RequestTeamRpc(slot < teamASize ? 0 : 1);
            lobby.RequestJobRpc(job);
            lobby.RequestReadyRpc(true);
            if (autoCase == ReadySpam && !autoHost && !caseActed)
            {
                // The host either starts on the Ready (later changes are ignored) or the first change clears it; both must spawn `job`.
                // Once only: clients that kept clearing each other's Ready would never start.
                caseActed = true;
                lobby.RequestJobRpc(1);
                lobby.RequestJobRpc(job);
            }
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

        // kill skips NGO's disconnect message, so the host only notices through the transport timeout, like a crash.
        void Finish(bool kill = false)
        {
            autoTest = false;
            report.finalState = ConnectionManager.Instance.State.ToString();
            report.finalScene = SceneManager.GetActiveScene().name;
            report.finalPlayers = DescribeLobby() + DescribeMatch() + " " + DescribePlayers();
            if (autoTestAge >= AutoTestTimeout) report.events.Add("timed out");
            if (!string.IsNullOrEmpty(reportPath)) File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            if (kill) System.Diagnostics.Process.GetCurrentProcess().Kill();
            else Application.Quit();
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

        // Seconds since Fighting began. P1 and P2 walk toward the centre once, into P1's reach, so the reports can compare resting
        // positions and the hit, then each loser walks off the edge on its spawn side three times (even slots spawn left).
        // The side is fixed because players collide: heading for the nearer edge can run into someone standing there.
        static float AutoMove(float sinceFight, int slot, bool loser)
        {
            int outward = slot % 2 == 0 ? -1 : 1;
            if (sinceFight >= 3 && sinceFight < 3.5f) return slot < 2 ? -outward : 0;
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
                + " stock " + player.Stocks.Value + " dmg " + player.DamagePercent.Value.ToString("0") + " job " + player.JobId.Value + " team " + player.Team.Value));
        }

        static string Argument(string[] args, string flag)
        {
            int index = Array.IndexOf(args, flag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }
    }
}
