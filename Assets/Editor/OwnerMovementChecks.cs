using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class OwnerMovementChecks
{
    static OwnerMovementChecks() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/OwnerMovement.request")) return;
        string command=File.ReadAllText("Temp/OwnerMovement.request").Trim();File.Delete("Temp/OwnerMovement.request");
        try
        {
            Run();KainCombatIntegrationChecks.Run();LanGameIntegrationSetup.RunChecks();
            if(command=="build")
            {
                CoreBrawlBuild.BuildAt("Builds/OwnerMovementTrial");
                if(!File.ReadAllText("Builds/build-result.txt").StartsWith("Succeeded")) throw new Exception(File.ReadAllText("Builds/build-result.txt"));
            }
            File.WriteAllText("Temp/OwnerMovement.result","PASS");
        }
        catch(Exception e) { File.WriteAllText("Temp/OwnerMovement.result",e.ToString());Debug.LogException(e); }
    }
    static void Check(bool ok,string name) { if(!ok) throw new Exception("Owner movement: "+name); }
    static ArenaSimulation Fresh()
    {
        var sim=new ArenaSimulation {training=true,kainCombat=true};sim.StartMatch(4);sim.state.phase=2;
        foreach(var p in sim.state.players) { p.x=0;p.y=-1.35f;p.vx=p.vy=0;p.grounded=true;p.invincible=0; }
        return sim;
    }
    public static void Run()
    {
        var sim=Fresh();var p=sim.state.players[1];
        sim.StepOwnerMovement(1,new Controls(1,ArenaSimulation.Jump),.02f);
        Check(p.x>0 && p.y> -1.35f && p.jumps==1,"movement/jump immediate without host response");
        Check(p.action==0 && sim.state.players[0].damage==0,"local movement cannot start attacks or cause damage");
        sim.StepOwnerMovement(1,new Controls(0,ArenaSimulation.Jump),.02f);
        Check(p.jumps==2 && p.rollAge>=0,"double jump retains roll");
        sim.StepOwnerMovement(1,new Controls(0,ArenaSimulation.Jump),.02f);
        Check(p.jumps==2,"third jump blocked");
        var priority=Fresh();priority.StepOwnerMovement(1,new Controls(0,ArenaSimulation.Attack|ArenaSimulation.Jump),.02f);
        Check(priority.state.players[1].jumps==0 && priority.state.players[1].action==0,"attack retains priority without local damage simulation");
        var next=JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.state));next.players[1].x=-1;
        Check(OwnerMotion.Preserve(sim.state,next,1) && next.players[1].x==p.x,"delayed snapshot does not rewind local movement");
        next.players[1].motionEpoch++;
        Check(!OwnerMotion.Preserve(sim.state,next,1),"new authority epoch corrects movement");
        var packet=OwnerMotion.Capture(p);Check(packet.Valid(p,.02f),"valid movement accepted");
        packet.x=float.NaN;Check(!packet.Valid(p,.02f),"NaN rejected");
        packet.x=30;Check(!packet.Valid(p,.02f),"teleport rejected");
        packet=OwnerMotion.Capture(p);p.motionEpoch++;
        Check(!packet.Valid(p,.02f),"stale pre-hit packet rejected");
        p.stun=.5f;float x=p.x;sim.StepOwnerMovement(1,new Controls(1,ArenaSimulation.Jump),.02f);
        Check(p.x==x && !OwnerMotion.Capture(p).Valid(p,.02f),"host knockback cannot be overwritten");
        p.stun=0;p.capturedBy=0;Check(!OwnerMotion.CanMove(p),"ultimate victim stays host-owned");
        p.capturedBy=-1;p.action=ArenaSimulation.UltimateAction;Check(!OwnerMotion.CanMove(p),"ultimate attacker stays host-owned");
        p.action=0;p.respawning=true;Check(!OwnerMotion.CanMove(p),"respawn stays host-owned");
        sim=Fresh();sim.ownerMovement=new bool[]{false,true,false,false};p=sim.state.players[1];
        p.x=4;p.vx=6;p.vy=5;p.recoveryUsed=true;x=p.x;float y=p.y;
        sim.Tick(.02f,new Controls[4]);Check(p.x==x && p.y==y,"host does not integrate owner motion twice");
        Check(!p.recoveryUsed,"owner landing restores host up-smash availability");
        sim=Fresh();var offline=Fresh();sim.ownerMovement=new bool[4];
        for(int i=0;i<180;i++)
        {
            var inputs=new Controls[4];inputs[0]=new Controls(0,i%12==0?ArenaSimulation.Attack:0);
            sim.Tick(.02f,inputs);offline.Tick(.02f,inputs);
        }
        Check(JsonUtility.ToJson(sim.state)==JsonUtility.ToJson(offline.state),"host/offline combat remains identical");
        Directory.CreateDirectory("Builds");File.WriteAllText("Builds/owner-movement-checks.txt","PASS: immediate movement, double jump, snapshots, validation, authority handoff, unchanged combat");
    }
}
