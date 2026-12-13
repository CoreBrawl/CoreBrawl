using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class RuanSmashLabChecks
{
    const float Dt=1f/60;

    static void Check(bool valid,string detail)
    {
        if (!valid) throw new Exception("Ruan smash lab: "+detail);
    }

    static ArenaSimulation Match(int face,float distance,bool lab=true)
    {
        var sim=new ArenaSimulation {training=true,kainCombat=true,ruanComboLab=lab};
        sim.state.map=lab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
        sim.state.players[0].job=ArenaSimulation.RuanJob;
        sim.StartMatch();
        sim.state.phase=2;
        sim.state.coreTimer=float.PositiveInfinity;
        for (int i=0;i<2;i++)
        {
            var p=sim.state.players[i];
            p.face=i==0 ? face : -face;
            p.x=i==0 ? 0 : face*distance;
            p.y=-1.35f;
            p.grounded=true;
            p.invincible=0;
        }
        return sim;
    }

    static void Tick(ArenaSimulation sim,int input=0) => sim.Tick(Dt,new Controls(0,input),default);

    static void CheckStrike(int face,int button,int action,float distance,int expected,bool lab=true)
    {
        var sim=Match(face,distance,lab);
        var ruan=sim.state.players[0];
        var dummy=sim.state.players[1];
        string label=$"action {action}, face {face}, distance {distance}, lab {lab}";
        for (int tick=0;tick<50;tick++)
        {
            float before=dummy.damage;
            Tick(sim,tick==0 ? button : 0);
            if (tick==0) Check(ruan.action==action,label+" starts");
            if (expected==0) Check(sim.state.hitStop==0 && ruan.ruanContactAge==0,label+" miss has no hit stop or contact");
            if (dummy.damage==before) continue;
            Check(before==0 && dummy.damage==expected && sim.state.hitStop>0,label+" hits once");
            Check(ruan.ruanContactAge==ruan.actionAge && Mathf.Abs(ruan.ruanContactX-face*distance)<.01f &&
                Mathf.Abs(ruan.ruanContactY+1.35f)<.01f,label+" contact matches the target before launch");
            if (button==ArenaSimulation.UpSmash)
                Check(dummy.vy>Mathf.Abs(dummy.vx) && ruan.vy>0,label+" lifts the target");
            else
                Check(dummy.vx*face*distance>0,label+" launches away");
        }
        Check(dummy.damage==expected && ruan.action==0,label+" damage and recovery");
        if (button==ArenaSimulation.Special) Check(ruan.x*face>2,label+" travels forward");
    }

    static void CheckRecovery(bool lab)
    {
        var sim=Match(1,5,lab);
        var ruan=sim.state.players[0];
        ruan.y=1;
        ruan.grounded=false;
        ruan.jumps=2;
        Tick(sim,ArenaSimulation.UpSmash);
        for (int i=0;i<60 && ruan.action!=0;i++) Tick(sim);
        Check(ruan.y>3 && !ruan.grounded && ruan.specialCD<=0 && ruan.recoveryUsed,
            "uppercut recovers after a double jump");
        Tick(sim,ArenaSimulation.UpSmash);
        Check(ruan.action==0,"cannot repeat uppercut before landing even after cooldown");
        for (int i=0;i<90 && !ruan.grounded;i++) Tick(sim);
        Check(ruan.grounded && !ruan.recoveryUsed,"landing restores recovery");
        Tick(sim,ArenaSimulation.UpSmash);
        Check(ruan.action==ArenaSimulation.UpSmashAction,"uppercut works after landing");
    }

    static void CheckDive(bool lab)
    {
        var sim=Match(1,0,lab);
        var ruan=sim.state.players[0];
        var dummy=sim.state.players[1];
        ruan.x=-3; // Clear the raised platform on the way down.
        ruan.y=3;
        ruan.grounded=false;
        Tick(sim,ArenaSimulation.DownSmash | ArenaSimulation.Drop);
        Check(ruan.diving,"down smash starts a plunge");
        for (int i=0;i<60 && !ruan.grounded;i++)
        {
            Check(dummy.damage==0,"plunge waits for the ground");
            Tick(sim);
        }
        Check(ruan.grounded && !ruan.diving && dummy.damage==24,"impact on the landing frame");
    }

    [MenuItem("Core Brawl/Check Ruan Smash Lab")]
    public static void RunChecks()
    {
        var attacks=new[] {
            (button:ArenaSimulation.Special, action:ArenaSimulation.RushAction, reach:ArenaSimulation.RuanSideReach, damage:22),
            (button:ArenaSimulation.UpSmash, action:ArenaSimulation.UpSmashAction, reach:ArenaSimulation.RuanUpReach, damage:20),
            (button:ArenaSimulation.DownSmash, action:ArenaSimulation.DownSmashAction, reach:ArenaSimulation.RuanDownRadius, damage:24)
        };
        foreach (var attack in attacks)
        {
            foreach (int face in new[]{1,-1})
            {
                CheckStrike(face,attack.button,attack.action,2.9f,attack.damage);
                CheckStrike(face,attack.button,attack.action,2.9f,attack.damage,lab:false);
                CheckStrike(face,attack.button,attack.action,attack.reach-.05f,attack.damage);
                CheckStrike(face,attack.button,attack.action,attack.reach+.05f,0);
                CheckStrike(face,attack.button,attack.action,-2.9f,attack.button==ArenaSimulation.DownSmash ? attack.damage : 0);
            }
        }
        foreach (bool lab in new[]{true,false})
        {
            CheckRecovery(lab);
            CheckDive(lab);
        }
        Debug.Log("Core Brawl: Ruan smashes, range, recovery and plunge passed in training and lab.");
    }
}
