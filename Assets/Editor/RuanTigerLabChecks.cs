using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class RuanTigerLabChecks
{
    const float Dt=1f/60;

    static void Check(bool valid,string detail)
    {
        if (!valid) throw new Exception("Ruan tiger lab: "+detail);
    }

    static ArenaSimulation Match(int face=1,float gap=2.9f,bool lab=true,int players=2)
    {
        var sim=new ArenaSimulation { training=true, kainCombat=true, ruanComboLab=lab };
        sim.state.map=lab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
        sim.state.players[0].job=ArenaSimulation.RuanJob;
        sim.StartMatch(players);
        sim.state.phase=2;
        sim.state.coreTimer=float.PositiveInfinity;
        for (int i=0;i<2;i++)
        {
            var p=sim.state.players[i];
            p.face=i==0 ? face : -face;
            p.x=face*(i==0 ? -1.45f : gap-1.45f);
            p.y=-1.35f;
            p.invincible=0;
            p.grounded=true;
        }
        return sim;
    }

    static void Tick(ArenaSimulation sim,int buttons=0,float dt=Dt,int other=0)
        => sim.Tick(dt,new Controls(0,buttons),new Controls(0,other));

    static void Dash(int face,float dt)
    {
        var sim=Match(face);
        var p=sim.state.players[0];
        float start=p.x;
        Tick(sim,ArenaSimulation.Dash,dt);
        Check(p.action==ArenaSimulation.DodgeAction && p.invincible>0 && p.originX==start,"dash start");
        for (int i=0;i<40 && p.action!=0;i++) Tick(sim,0,dt);
        Check(p.action==0 && Mathf.Abs((p.x-start)*face-ArenaSimulation.RuanDashTravel)<.04f &&
            Mathf.Abs(p.vx)<1 && p.invincible<=0 && sim.state.players[1].damage==0,"dash travel and recovery");
        Tick(sim,ArenaSimulation.Dash,dt);
        Check(p.action==0,"dash cooldown");
    }

    static void Tiger(int face,float dt)
    {
        var sim=Match(face,ArenaSimulation.RuanTigerReach-.05f);
        var p=sim.state.players[0];
        var target=sim.state.players[1];
        float[] damage={8,14,20,26,60};
        int hits=0;
        for (int i=0;i<4/dt;i++)
        {
            float before=target.damage;
            // Keep I held. A single press must never start a second attack.
            Tick(sim,ArenaSimulation.Ultimate,dt);
            if (i==0) Check(p.action==ArenaSimulation.RuanStompAction,"ground cast without a core");
            if (before==target.damage) continue;
            Check(hits<damage.Length && target.damage==damage[hits],$"damage at hit {hits+1}");
            float at=hits==0 ? ArenaSimulation.RuanTigerGrab :
                hits==4 ? ArenaSimulation.RuanTigerFinish : ArenaSimulation.RuanTigerClaw(hits-1);
            Check(p.actionAge>=at && p.actionAge<at+dt+.0001f && sim.state.hitStop>0,$"timing at hit {hits+1}");
            if (hits<4)
            {
                Check(target.capturedBy==0 && p.ultimateTarget==1 && p.ultimateHits==hits,"grab and three claws");
                if (hits>0) Check(Mathf.Abs(target.x-p.ultimateX)<.01f && Mathf.Abs(target.y-p.ultimateY)<.01f,
                    "claws connect at the same capture point");
            }
            else
                Check(target.capturedBy==-1 && p.ultimateTarget==-1 && target.vx*face>10 && target.vy>0,
                    "release and launch on the final roar");
            hits++;
            if (hits==5) break;
        }
        Check(hits==5,"all five impacts");
        for (int i=0;i<.65f/dt;i++) Tick(sim,ArenaSimulation.Ultimate,dt);
        Check(p.action==0 && !p.ultimateConnected && target.capturedBy==-1,"held input ends cleanly");
        Tick(sim,0,dt);
        Tick(sim,ArenaSimulation.Ultimate,dt);
        Check(p.action==ArenaSimulation.RuanStompAction,"fresh input can repeat the lab ultimate");
    }

    static void Miss(int face,float gap,int defense=0)
    {
        var sim=Match(face,gap);
        var p=sim.state.players[0];
        for (int i=0;i<60;i++)
        {
            Tick(sim,i==0 ? ArenaSimulation.Ultimate : 0,Dt,defense);
            if (i==0) Check(p.action==ArenaSimulation.RuanStompAction,"miss still casts");
            Check(sim.state.players[1].capturedBy<0 && sim.state.players[1].damage==0,"miss never captures or hits");
        }
        Check(p.action==0 && !p.ultimateConnected,"miss recovers before the finisher");
    }

    static ArenaSimulation Grab()
    {
        var sim=Match(players:3);
        var target=sim.state.players[1];
        for (int i=0;i<60 && target.capturedBy<0;i++) Tick(sim,i==0 ? ArenaSimulation.Ultimate : 0);
        Check(target.capturedBy==0,"grab before interruption");
        return sim;
    }

    static void Interrupt()
    {
        var sim=Grab();
        sim.Lobby();
        Check(sim.state.players[1].capturedBy==-1 && sim.state.players[0].ultimateTarget==-1,"lobby release");

        sim=Grab();
        var p=sim.state.players[0];
        p.action=0;
        Tick(sim);
        Check(!p.ultimateConnected && p.ultimateTarget==-1 && sim.state.players[1].capturedBy==-1,
            "interrupted during hit stop");

        sim=Grab();
        sim.state.players[1].capturedBy=2;
        Tick(sim);
        Check(sim.state.players[0].ultimateTarget==-1 && sim.state.players[1].capturedBy==2,
            "cleanup preserves a new owner's grab");
    }

    [MenuItem("Core Brawl/Check Ruan Tiger Lab")]
    public static void RunChecks()
    {
        foreach (int face in new[]{1,-1})
        {
            foreach (float dt in new[]{Dt,Dt*.5f}) { Dash(face,dt); Tiger(face,dt); }
            Miss(face,-2);
            Miss(face,ArenaSimulation.RuanTigerReach+.05f);
            Miss(face,2.9f,ArenaSimulation.Shield);
        }
        Interrupt();
        var air=Match();
        air.state.players[0].grounded=false;
        air.state.players[0].y=1;
        Tick(air,ArenaSimulation.Ultimate);
        Check(air.state.players[0].action==0,"cannot stomp in the air");
        var regular=Match(lab:false);
        Tick(regular,ArenaSimulation.Ultimate);
        Check(regular.state.players[0].action==0,"non-lab ultimate requires a core");
        Tick(regular);
        regular.state.players[0].ultimate=true;
        Tick(regular,ArenaSimulation.Ultimate);
        for (int i=0;i<45;i++) Tick(regular);
        Check(!regular.state.players[0].ultimate && regular.state.players[1].damage==36,"original stomp remains intact");
        Debug.Log("Core Brawl: Ruan dash, tiger grab, claws, launch, release and lab isolation passed.");
    }
}
