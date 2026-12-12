using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class OrinComboLabChecks
{
    const float Dt = 1f/60;

    static void Check(bool condition,string message)
    {
        if (!condition) throw new Exception("Orin combo lab: "+message);
    }

    static ArenaSimulation Match(int face=1,bool lab=true)
    {
        var sim = new ArenaSimulation { training=true, kainCombat=true, orinComboLab=lab };
        sim.state.map = lab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
        sim.state.players[0].job = ArenaSimulation.OrinJob;
        sim.StartMatch();
        sim.state.phase = 2;
        for (int i=0;i<2;i++)
        {
            var p = sim.state.players[i];
            p.face = i==0 ? face : -face;
            p.x = i==0 ? -4*face : 2*face;
            p.y = -1.35f;
            p.grounded = true;
            p.invincible = 0;
        }
        return sim;
    }

    static void Step(ArenaSimulation sim,bool tap=false,int defense=0)
        => sim.Tick(Dt,new Controls(0,tap ? ArenaSimulation.Attack : 0),new Controls(0,defense));

    static void Combo(int face,int defense=0)
    {
        var sim = Match(face);
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        int casts=0;
        for (int frame=0;frame<120;frame++)
        {
            Step(sim,frame<8 && frame%2==0,defense);
            if (p.action==ArenaSimulation.ArcSparkAction) casts |= 1 << (p.comboStep-1);
        }
        Check(casts==15 && p.action==0 && p.queuedHits==0,"four early taps play four casts and stop");
        Check(sim.orinSpells.Count==0,"all spell visuals expire");
        if (defense!=0) Check(target.damage==0,"a facing shield blocks all four casts");
        else
        {
            Check(sim.state.eventId==7 && target.damage==40,"1 + 2 + 3 + 1 contacts deal 40 damage");
            Check(target.x*face>4,"Rune Burst launches away from the caster");
        }
    }

    [MenuItem("Core Brawl/Check Orin Combo Lab")]
    public static void RunChecks()
    {
        Combo(1);
        Combo(-1);
        Combo(1,ArenaSimulation.Shield);
        var sim = Match();
        for (int i=0;i<42;i++) Step(sim,true);
        Check(sim.state.players[1].damage==7 && sim.state.eventId==1,"holding J casts once");
        Step(sim);
        Step(sim,true);
        Check(sim.state.players[0].comboStep==1,"late press starts a new combo");

        int[] damage = { 7,8,9,16 };
        for (int step=1;step<=4;step++)
        {
            sim = Match();
            var p = sim.state.players[0];
            p.comboStep = step-1;
            p.comboWindow = .25f;
            for (int i=0;i<60;i++) Step(sim,i==0);
            Check(sim.state.players[1].damage==damage[step-1],"single cast "+step);
        }

        sim = Match();
        sim.state.players[0].face = -1;
        for (int i=0;i<120;i++) Step(sim,i<8 && i%2==0);
        Check(sim.state.players[1].damage==0,"casts cannot target an enemy behind the caster");

        sim = Match(lab:false);
        for (int i=0;i<12;i++) Step(sim,i==0 || i==2);
        Check(sim.state.shots.Count==1 && sim.orinSpells.Count==0,"ordinary training retains its spark");
        for (int i=0;i<48;i++) Step(sim);
        Check(sim.state.players[1].damage==8,"ordinary spark damage remains unchanged");
        Debug.Log("Core Brawl: Orin combo inputs, impacts, defenses and training isolation passed.");
    }
}
