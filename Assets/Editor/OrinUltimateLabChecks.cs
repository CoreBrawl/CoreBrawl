using CoreBrawl;
using UnityEditor;
using UnityEngine;
using static OrinComboLabChecks;

public static class OrinUltimateLabChecks
{
    static void Collapse(bool lab,int face,bool late=false)
    {
        var sim = Match(face,lab);
        var neutral = Match(face,lab);
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        var idle = neutral.state.players[1];
        p.ultimate = neutral.state.players[0].ultimate = !lab;
        if (late) target.invincible = idle.invincible = .675f;
        Cast(sim,ArenaSimulation.Ultimate,1);
        Cast(neutral,ArenaSimulation.Ultimate,1);
        Check(p.action==ArenaSimulation.GravityWellAction && !p.ultimateConnected && !p.ultimate,
            lab ? "lab casts without a core" : "training spends its core at cast start");
        int[] escape = { ArenaSimulation.Dash,0,ArenaSimulation.Jump,0,ArenaSimulation.Attack,0 };
        int pulses = 0;
        bool released = false, lifted = false;
        for (int i=0;i<240 && p.action!=0;i++)
        {
            bool held = target.capturedBy==0;
            Step(neutral);
            sim.Tick(1f/60,default,held ? new Controls(face,escape[i%escape.Length]) : default);
            Check((target.capturedBy==0)==(p.ultimateTarget==1),"caster and captive have reciprocal grab links");
            if (target.capturedBy==0)
            {
                if (!held) Check(!released && p.actionAge<=ArenaSimulation.OrinWellLock && (!late || i>=39),"the well catches a vulnerable target only once");
                Check(p.ultimateConnected && target.action==0 && target.vx==0 && target.vy==0,"victim cannot dash, jump or attack");
                Check(target.x==idle.x && target.y==idle.y,"movement input cannot steer a captured fighter");
                lifted |= target.y>1.3f;
                if (p.ultimateHits==pulses) continue;
                Check(pulses<4 && Mathf.Abs(p.actionAge-ArenaSimulation.OrinWellPulse(pulses))<=1f/60,"each pulse matches its effect");
                pulses++;
                Check(p.ultimateHits==pulses && target.damage==4*pulses,"each gravity pulse lands once");
            }
            else if (held)
            {
                Check(Mathf.Abs(p.actionAge-ArenaSimulation.OrinWellFinish)<=1f/60,"the grab lasts through the final windup");
                Check(lifted && pulses==4 && target.damage==50 && target.vx*face>0 && target.vy>0,"collapse launches the lifted victim after four pulses");
                released = true;
            }
        }
        Check(released && p.action==0 && target.capturedBy<0 && p.ultimateTarget<0,"well ends without a lingering grab");
        Cast(sim,ArenaSimulation.Ultimate,1);
        Check(p.action==(lab ? ArenaSimulation.GravityWellAction : 0),"only the lab can recast without another core");
    }

    static void Grab(ArenaSimulation sim)
    {
        Cast(sim,ArenaSimulation.Ultimate,1);
        for (int i=0;i<48 && sim.state.players[1].capturedBy<0;i++) Step(sim);
        Check(sim.state.players[1].capturedBy==0 && sim.state.players[0].ultimateTarget==1,"gravity well establishes a grab");
    }

    static void Interrupt(System.Action<Fighter> interrupt)
    {
        var sim = Match();
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        Grab(sim);
        interrupt(p);
        for (int i=0;i<8;i++) Step(sim);
        Check(target.capturedBy<0 && p.ultimateTarget<0 && target.damage==0,"interruption frees the victim without a finish");
        if (p.stocks==0) return; // The last stock ends the simulation.
        Step(sim,false,ArenaSimulation.Attack);
        Check(target.action==ArenaSimulation.SlashAction,"the freed victim regains control");
    }

    [MenuItem("Core Brawl/Check Orin Ultimate Lab")]
    public static void RunChecks()
    {
        foreach (bool lab in new[] { false,true })
        {
            Collapse(lab,1);
            Collapse(lab,-1,late:true);
        }
        Interrupt(caster=>caster.action=0);
        Interrupt(caster=>{ caster.respawning=true; caster.invincible=ArenaSimulation.RespawnDuration; });
        Interrupt(caster=>caster.stocks=0);
        var sim = Match();
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        Cast(sim,ArenaSimulation.Ultimate,1,ArenaSimulation.Shield);
        for (int i=0;i<84;i++)
        {
            Step(sim,false,ArenaSimulation.Shield);
            Check(target.capturedBy<0 && p.ultimateTarget<0,"a facing shield prevents the grab");
        }
        Check(p.action==0 && target.damage==0 && target.x==2,"blocked cast recovers without pulling the victim");
        Grab(sim); // A fresh cast after the block can still connect.
        target.capturedBy = 2;
        p.action = 0;
        Step(sim);
        Check(target.capturedBy==2,"aborting cannot release another caster's grab");
        Cast(sim,ArenaSimulation.Ultimate,84);
        Check(target.capturedBy==2 && target.damage==0 && p.ultimateTarget<0,"a new cast cannot claim another caster's grab");

        sim = Match();
        p = sim.state.players[0];
        target = sim.state.players[1];
        p.x = 5;
        target.x = 4.5f;
        Cast(sim,ArenaSimulation.Ultimate,84);
        Check(p.action==0 && target.capturedBy<0 && target.damage==0 && target.x==4.5f,"clamping at a ledge cannot grab behind Orin");

        sim = Match(lab:false);
        p = sim.state.players[0];
        Cast(sim,ArenaSimulation.Ultimate,2);
        Check(p.action==0,"ordinary training requires a core");
        p.ultimate = true;
        Cast(sim,ArenaSimulation.Ultimate,21);
        target = sim.state.players[1];
        target.x = 11;
        for (int i=0;i<68;i++) Step(sim);
        Check(!p.ultimate && p.action==0 && target.damage==0 && target.capturedBy<0,"escaping the well avoids capture and still spends the core");
        Debug.Log("Core Brawl: Orin gravity capture, release, counterplay and core gating passed.");
    }
}
