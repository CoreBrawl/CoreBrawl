using System;
using System.IO;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace CoreBrawl
{
    // Opt-in multi-process integration fixture; never created during normal play.
    public sealed class LanSmokeRunner : MonoBehaviour
    {
        public static bool Active { get; private set; }
        [Serializable] public class Report
        {
            public bool connected, fought, returned, passed, sawCoreOwner, sawUltimate, ownerMovement;
            public bool heldVictoryFrame, sawOrinSpell, continuedKnockback;
            public int players, maxRushHits;
            public MatchState finalMatch;
            public string error;
        }
        Report report=new Report();
        string path;
        int expected, lobbyJob;
        float age, nextAction, finishedAt, returnAt;
        bool fixture, eliminated, verifyVictoryFrame, verifyKnockback;
        float victoryHoldTime;
        // -lanKill <seconds>: a guest kills its own process mid-fight, like a crash or Task Manager (issue #33).
        float killAt=-1, nextTrace;
        int pendingButtons;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(!Environment.GetCommandLineArgs().Contains("-lanSmoke")) return;
            var runner=new GameObject("Controller_LanSmoke").AddComponent<LanSmokeRunner>();
            DontDestroyOnLoad(runner); Active=true;
        }
        void Awake()
        {
            var args=Environment.GetCommandLineArgs();
            path=Argument(args,"-coreReport");
            lobbyJob=args.Contains("-lanTaek") ? LobbyRules.Taek : args.Contains("-lanRuan") ? LobbyRules.Ruan :
                args.Contains("-lanOrin") ? LobbyRules.Orin :
                args.Contains("-lanVesper") ? LobbyRules.Vesper : LobbyRules.Kain;
            verifyVictoryFrame=args.Contains("-verifyVictoryFrame");
            verifyKnockback=args.Contains("-verifyKnockback");
            expected=int.TryParse(Argument(args,"-corePlayers"),out var count)?count:2;
            if(float.TryParse(Argument(args,"-lanKill"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var kill)) killAt=kill;
        }
        static string Argument(string[] args,string flag) { int i=Array.IndexOf(args,flag); return i>=0 && i+1<args.Length?args[i+1]:""; }
        void Update()
        {
            age+=Time.unscaledDeltaTime;
            if(age>55) { Finish("Timed out"); return; }
            var lobby=LobbyManager.Instance;
            if(lobby==null || !lobby.IsSpawned) return;
            report.connected=true; report.players=Math.Max(report.players,lobby.Slots.Count);
            if(!lobby.MatchRunning.Value)
            {
                if(report.fought)
                {
                    report.returned=lobby.Slots.AllReadyFalse();
                    if(returnAt==0) returnAt=age;
                    if(age-returnAt>(lobby.IsServer?3:1)) Finish(null);
                    return;
                }
                if(lobby.Slots.Count<expected) return;
                foreach(var seat in lobby.Slots) if(seat.ClientId==NetworkManager.Singleton.LocalClientId && !seat.Ready) lobby.RequestSelectFighterRpc(lobbyJob,true);
                if(lobby.CanStart) lobby.RequestStartRpc();
                return;
            }
            var arena=lobby.Arena;
            var state=arena.Simulation.state;
            if(age>=nextTrace)
            {
                nextTrace=age+1;
                Debug.Log($"[LAN smoke] t={age:F1} phase={state.phase} snapshots={arena.SnapshotsReceived}");
            }
            if(state.phase==2)
            {
                report.fought=true;
                if(killAt>0 && !lobby.IsServer && state.time>=killAt)
                {
                    Debug.Log("[LAN smoke] killing this guest");
                    report.error="Killed by -lanKill";
                    if(!string.IsNullOrEmpty(path)) File.WriteAllText(path,JsonUtility.ToJson(report,true));
                    // No NGO shutdown: the host only notices through the transport timeout.
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                }
                if (state.players[arena.LocalSlot].job!=LanArenaSession.FighterJob(lobbyJob))
                { Finish("Unexpected fighter in local slot"); return; }
                report.sawOrinSpell|=state.orinSpells.Count>0;
                report.sawCoreOwner|=state.players[0].ultimate;
                report.sawUltimate|=KainVfxTimeline.CastingUltimate(state.players[0]);
                report.maxRushHits=Math.Max(report.maxRushHits,state.players[0].ultimateHits);
                if(lobby.IsServer && state.time<.8f) report.ownerMovement|=state.players[1].x>6.1f;
                if(lobby.IsServer && state.time>=.8f && !fixture)
                {
                    fixture=true;
                    foreach(var p in state.players) { p.motionEpoch++; p.x=2; p.y=-1.35f; p.grounded=true; p.invincible=0; }
                    state.players[0].x=0; state.players[0].face=1;
                    // Kain's finisher at this damage ends stun near x=28 with excess launch speed.
                    if(verifyKnockback)
                    {
                        state.players[1].damage=80;
                        // Spectators must not compete with P2 for the opening grab.
                        for(int i=2;i<state.players.Length;i++) state.players[i].x=-4*i;
                    }
                    state.coreHP=1; state.coreX=.8f; state.coreY=-1.35f;
                }
                if(verifyKnockback && !eliminated)
                {
                    var victim=state.players[1];
                    report.continuedKnockback|=state.players[0].ultimateTarget==1 && victim.damage>80 &&
                        victim.stun<=0 && victim.x>30 && victim.stocks==3;
                }
                // Keep the fixture in reach until the real attack claims it; random drift must not decide test coverage.
                if(lobby.IsServer && fixture && !report.sawCoreOwner && state.coreHP>0)
                { state.coreX=.8f;state.coreY=-1.35f;state.coreVX=state.coreVY=0; }
                int buttons=0;
                if(state.time>1 && age>=nextAction)
                {
                    nextAction=age+.35f;
                    if(arena.LocalSlot==0) buttons=state.players[0].ultimate?ArenaSimulation.Ultimate:ArenaSimulation.Attack;
                    else if(state.time>4 && !verifyKnockback) buttons=ArenaSimulation.Attack;
                }
                pendingButtons|=buttons;
                if(lobby.IsServer && state.time>6 && !eliminated)
                {
                    eliminated=true;
                    for(int i=1;i<4;i++) if(state.players[i].stocks>0) { state.players[i].motionEpoch++; state.players[i].stocks=1; state.players[i].respawning=false; state.players[i].capturedBy=-1; state.players[i].action=0; state.players[i].vy=0; state.players[i].y=-20; }
                }
            }
            if(state.phase==3)
            {
                report.finalMatch=state;
                if(finishedAt==0) finishedAt=age;
                if (verifyVictoryFrame)
                {
                    bool held = TrainingRoom.Instance != null && TrainingRoom.Instance.HoldingVictoryFrame;
                    victoryHoldTime = held ? victoryHoldTime + Time.unscaledDeltaTime : 0;
                    report.heldVictoryFrame = victoryHoldTime >= .5f;
                }
                if(lobby.IsServer && age-finishedAt>(verifyVictoryFrame ? 9f : 6f)) lobby.RequestLobbyRpc();
            }
        }
        void FixedUpdate()
        {
            var lobby=LobbyManager.Instance;
            if(lobby==null || !lobby.IsSpawned || !lobby.MatchRunning.Value || lobby.Arena.Simulation.state.phase!=2) return;
            var arena=lobby.Arena;var p=arena.Simulation.state.players[arena.LocalSlot];float x=p.x;
            bool moving=arena.Simulation.state.time<.5f;
            arena.Submit(new Controls(moving?1:0,pendingButtons));pendingButtons=0;
            if(!lobby.IsServer && moving && p.x>x) report.ownerMovement=true;
        }
        void Finish(string error)
        {
            report.error=error;
            bool orinHost=report.finalMatch!=null && report.finalMatch.players[0].job==ArenaSimulation.OrinJob;
            report.passed=error==null && (!verifyVictoryFrame || report.heldVictoryFrame) && report.ownerMovement
                && (!verifyKnockback || report.continuedKnockback)
                && report.connected && report.players==expected && report.fought && report.returned
                && report.finalMatch!=null && report.finalMatch.winner==0 && report.sawUltimate
                && (orinHost ? report.sawOrinSpell && report.maxRushHits==4 : report.maxRushHits==8);
            if(!string.IsNullOrEmpty(path)) File.WriteAllText(path,JsonUtility.ToJson(report,true));
            Active=false; enabled=false; Application.Quit(report.passed?0:1);
        }
    }
    static class LanSmokeSeats
    {
        public static bool AllReadyFalse(this NetworkList<LobbySlot> seats)
        { foreach(var seat in seats) if(seat.Ready) return false; return true; }
    }
}
