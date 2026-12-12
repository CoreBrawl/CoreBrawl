using CoreBrawl;
using UnityEditor;
using UnityEngine;
using static OrinComboLabChecks;

public static class OrinUltimateLabChecks
{
    static void Collapse(int face)
    {
        var sim = Match(face);
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        Cast(sim,ArenaSimulation.Ultimate,1);
        Check(p.action==ArenaSimulation.GravityWellAction && !p.ultimateConnected,"lab cast starts without a core");
        int pulses = 0;
        bool released = false;
        for (int i=0;i<240 && p.action!=0;i++)
        {
            bool held = p.ultimateTarget==1;
            Step(sim,false,held && i%2==0 ? ArenaSimulation.Attack : 0);
            if (p.ultimateTarget==1)
            {
                Check(!released && p.ultimateConnected && target.action==0,"vortex restrains the target until the finish");
                if (p.ultimateHits==pulses) continue;
                pulses++;
                Check(p.ultimateHits==pulses && target.damage==4*pulses,"each gravity pulse lands once");
            }
            else if (held)
            {
                Check(pulses==4 && target.damage==50 && target.vx*face>0 && target.vy>0,"star collapse launches after four pulses");
                released = true;
            }
        }
        Check(released && p.action==0 && p.ultimateTarget<0 && sim.state.orinZones.Count==0,"lab well ends without a second zone");
    }

    [MenuItem("Core Brawl/Check Orin Ultimate Lab")]
    public static void RunChecks()
    {
        Collapse(1);
        Collapse(-1);
        var sim = Match();
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        Cast(sim,ArenaSimulation.Ultimate,180,ArenaSimulation.Shield);
        Check(p.action==0 && target.damage==0 && target.x==2,"a facing shield resists the pull and collapse");
        Cast(sim,ArenaSimulation.Ultimate,32);
        Check(p.ultimateTarget==1 && target.stun>0,"casting again after a block can capture");
        p.action = 0;
        for (int i=0;i<8;i++) Step(sim);
        Step(sim,false,ArenaSimulation.Attack);
        Check(target.capturedBy<0 && target.action==ArenaSimulation.SlashAction,"interrupting the caster restores victim control");

        sim = Match();
        p = sim.state.players[0];
        target = sim.state.players[1];
        p.x = 5;
        target.x = 4.5f;
        Cast(sim,ArenaSimulation.Ultimate,180);
        Check(p.action==0 && target.damage==0 && target.x==4.5f,"clamping at a ledge cannot grab behind Orin");

        sim = Match(lab:false);
        p = sim.state.players[0];
        Cast(sim,ArenaSimulation.Ultimate,2);
        Check(p.action==0,"ordinary training requires a core");
        p.ultimate = true;
        Cast(sim,ArenaSimulation.Ultimate,24);
        Check(!p.ultimate && sim.state.orinZones.Count==1 && sim.state.orinZones[0].collapse,"ordinary well spends the core and places a zone");
        for (int i=0;i<60;i++) Step(sim);
        Check(sim.state.players[1].damage==34,"ordinary well damage remains unchanged");
        Debug.Log("Core Brawl: Orin gravity capture, release, counterplay and training isolation passed.");
    }
}
