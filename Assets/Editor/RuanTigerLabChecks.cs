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

    static void Dash(int face,float dt,bool lab)
    {
        var sim=Match(face,lab:lab);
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
        float[] damage={8,11,14,17,20,23,26,29,32,60};
        Check(ArenaSimulation.RuanTigerClawCount==damage.Length-2,"eight claw strikes between stomp and roar");
        int hits=0;
        for (int i=0;i<(ArenaSimulation.RuanTigerEnd+1)/dt;i++)
        {
            float before=target.damage;
            // Keep I held. A single press must never start a second attack.
            Tick(sim,ArenaSimulation.Ultimate,dt);
            if (i==0) Check(p.action==ArenaSimulation.RuanStompAction,"ground cast without a core");
            if (p.actionAge>=ArenaSimulation.RuanTigerGrab && p.actionAge<ArenaSimulation.RuanTigerFinish)
            {
                Check(p.ultimateConnected && target.capturedBy==0 && p.ultimateTarget==1,"hold through the entire flurry");
                if (p.actionAge>=ArenaSimulation.RuanTigerLock)
                    Check(Mathf.Abs(target.x-p.ultimateX)<.01f && Mathf.Abs(target.y-p.ultimateY)<.01f,
                        "capture point stays fixed between claws and through hit stop");
            }
            if (before==target.damage) continue;
            Check(target.damage==damage[hits],$"damage at hit {hits+1}");
            bool finisher=hits==damage.Length-1;
            float at=hits==0 ? ArenaSimulation.RuanTigerGrab :
                finisher ? ArenaSimulation.RuanTigerFinish : ArenaSimulation.RuanTigerClaw(hits-1);
            Check(p.actionAge>=at && p.actionAge<at+dt+.0001f && sim.state.hitStop>0,$"timing at hit {hits+1}");
            if (!finisher)
                Check(!p.actionHit && p.ultimateHits==hits,$"claw count after hit {hits+1}");
            else
                Check(p.actionHit && target.capturedBy==-1 && p.ultimateTarget==-1 && target.vx*face>10 && target.vy>0,
                    "release and launch on the final roar");
            hits++;
            if (finisher) break;
        }
        Check(hits==damage.Length,"all ten impacts");
        float recovery=ArenaSimulation.RuanTigerEnd-ArenaSimulation.RuanTigerFinish+.22f;
        for (int i=0;i<recovery/dt;i++) Tick(sim,ArenaSimulation.Ultimate,dt);
        Check(p.action==0 && !p.ultimateConnected && p.ultimateHits==0 && target.capturedBy==-1,"held input ends cleanly");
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

    static void EdgeGrab(int face)
    {
        var sim=Match(face,lab:false);
        var caster=sim.state.players[0];
        var victim=sim.state.players[1];
        caster.ultimate=true;
        // Both fighters are still supported by the platform's small edge tolerance.
        caster.x=face*(InkArenaLayout.Width*.5f+.05f);
        victim.x=caster.x+face*.1f;
        Tick(sim,ArenaSimulation.Ultimate);
        for (int i=0;i<210 && caster.ultimateHits<ArenaSimulation.RuanTigerClawCount;i++) Tick(sim);
        Check(victim.capturedBy==0 && victim.damage==32 && victim.stocks==3,
            "capture at the stage edge cannot cause a ring-out before the roar");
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
        p=sim.state.players[0];
        var victim=sim.state.players[1];
        for (int i=0;i<(ArenaSimulation.RuanTigerEnd+1)/Dt && p.ultimateHits<7;i++) Tick(sim);
        Check(p.ultimateHits==7 && victim.damage==29 && sim.state.hitStop>0,"seventh claw before interruption");
        p.stun=.2f;
        Tick(sim);
        Check(p.action==0 && !p.ultimateConnected && p.ultimateHits==0 && p.ultimateTarget==-1 && victim.capturedBy==-1,
            "stun releases the victim even during late hit stop");
        for (int i=0;i<ArenaSimulation.RuanTigerEnd/Dt;i++) Tick(sim);
        Check(victim.damage==29 && victim.capturedBy==-1,"no delayed claw or roar after cancellation");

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
            foreach (float dt in new[]{Dt,Dt*.5f})
            {
                Dash(face,dt,lab:true);
                Dash(face,dt,lab:false);
                Tiger(face,dt);
            }
            Miss(face,-2);
            Miss(face,ArenaSimulation.RuanTigerReach+.05f);
            Miss(face,2.9f,ArenaSimulation.Shield);
            EdgeGrab(face);
        }
        Interrupt();
        var air=Match();
        air.state.players[0].grounded=false;
        air.state.players[0].y=1;
        Tick(air,ArenaSimulation.Ultimate);
        Check(air.state.players[0].action==0,"cannot stomp in the air");
        var regular=Match(gap:-2,lab:false);
        var fighter=regular.state.players[0];
        Tick(regular,ArenaSimulation.Ultimate);
        Check(fighter.action==0,"non-lab ultimate requires a core");
        fighter.ultimate=true;
        fighter.grounded=false;
        fighter.y=1;
        Tick(regular);
        Tick(regular,ArenaSimulation.Ultimate);
        Check(fighter.action==0 && fighter.ultimate,"airborne input preserves the core");
        for (int i=0;i<90 && !fighter.grounded;i++) Tick(regular);
        Tick(regular,ArenaSimulation.Ultimate);
        Check(fighter.action==ArenaSimulation.RuanStompAction && !fighter.ultimate,"a missed cast still consumes the core");
        for (int i=0;i<60;i++) Tick(regular);
        Check(fighter.action==0 && regular.state.players[1].damage==0,"no rear hit from the old ground wave");
        Debug.Log("Core Brawl: Ruan dash, tiger grab, eight claws, launch, interruption and lab isolation passed.");
    }
}
