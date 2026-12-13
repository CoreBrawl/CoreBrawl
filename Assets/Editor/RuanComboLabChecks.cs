using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class RuanComboLabChecks
{
    const float Dt=1f/60;

    static void Check(bool valid,string detail)
    {
        if (!valid) throw new Exception("Ruan combo lab: "+detail);
    }

    static ArenaSimulation Match(int face=1,bool lab=true)
    {
        var sim=new ArenaSimulation {training=true, kainCombat=true, ruanComboLab=lab};
        sim.state.map=lab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
        sim.state.players[0].job=ArenaSimulation.RuanJob;
        sim.StartMatch();
        sim.state.phase=2;
        sim.state.coreTimer=float.PositiveInfinity;
        for (int i=0;i<2;i++)
        {
            var p=sim.state.players[i];
            p.face=i==0 ? face : -face;
            p.x=-.65f*p.face;
            p.y=-1.35f;
            p.grounded=true;
            p.invincible=0;
        }
        return sim;
    }

    static void Step(ArenaSimulation sim,bool attack=false)
        => sim.Tick(Dt,new Controls(0,attack ? ArenaSimulation.Attack : 0),default);

    static void CheckChain(int face)
    {
        var sim=Match(face);
        var player=sim.state.players[0];
        var dummy=sim.state.players[1];
        int[] totals={5,12,21,36};
        int hits=0;
        for (int tick=0;tick<100;tick++)
        {
            float damage=dummy.damage;
            // The fourth tap lands inside the jab's hit stop.
            Step(sim,tick<8 && tick%2==0);
            if (damage==dummy.damage) continue;
            hits++;
            Check(hits<=4 && player.comboStep==hits && dummy.damage==totals[hits-1],"one hit per input");
            float contact=ArenaSimulation.RuanComboContact(hits);
            Check(player.actionAge>=contact && player.actionAge<contact+Dt && sim.state.hitStop>0,
                "impact and hit stop match the displayed pose");
            Check(hits<4 ? Mathf.Abs(dummy.vx)<1 : dummy.vx*face>7,"only twin palms launches");
        }
        Check(hits==4 && player.action==0 && player.queuedHits==0,"four buffered taps finish once");
    }

    [MenuItem("Core Brawl/Check Ruan Combo Lab")]
    public static void RunChecks()
    {
        CheckChain(1);
        CheckChain(-1);

        var sim=Match();
        var player=sim.state.players[0];
        for (int i=0;i<45;i++) Step(sim,true);
        Check(sim.state.players[1].damage==5 && player.comboStep==0,"holding the key never repeats");
        Step(sim);
        Step(sim,true);
        Check(player.comboStep==1,"after grace expires the next tap starts a jab");

        sim=Match();
        for (int i=0;i<20;i++) Step(sim,i==0);
        Step(sim,true);
        Check(sim.state.players[0].comboStep==2,"a tap during recovery grace continues with elbow");

        sim=Match();
        sim.state.players[1].x=3;
        for (int i=0;i<90;i++)
        {
            Step(sim,i<8 && i%2==0);
            Check(sim.state.hitStop==0,"misses never freeze the action");
        }
        Check(sim.state.players[1].damage==0,"melee cannot reach a distant dummy");

        sim=Match(lab:false);
        for (int i=0;i<65;i++) Step(sim,i==0 || i==7 || i==21);
        Check(sim.state.players[1].damage==27 && sim.state.players[0].comboStep==0,
            "regular training keeps its original 6 + 8 + 13 chain");
        Debug.Log("Core Brawl: Ruan combo timing, buffering, launch and training isolation passed.");
    }
}
