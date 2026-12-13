using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class TaekComboLabChecks
{
    const float Dt = 1f / 60;

    static void Check(bool valid, string detail)
    {
        if (!valid) throw new Exception("Taek combo lab: " + detail);
    }

    static ArenaSimulation Match(int face, float distance, bool lab=true)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true, taekComboLab = lab };
        sim.state.map = lab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
        sim.state.players[0].job = ArenaSimulation.TaekJob;
        sim.StartMatch();
        sim.state.phase = 2;
        sim.state.coreTimer = float.PositiveInfinity;
        for (int i = 0; i < 2; i++)
        {
            var p = sim.state.players[i];
            p.face = i == 0 ? face : -face;
            p.x = -distance * p.face * .5f;
            p.y = -1.35f;
            p.grounded = true;
            p.invincible = 0;
        }
        return sim;
    }

    static void Tick(ArenaSimulation sim, bool tap)
        => sim.Tick(Dt, new Controls(0, tap ? ArenaSimulation.Attack : 0), default);

    static void Chain(int face, float distance, int interval, bool lab=true)
    {
        var sim = Match(face, distance, lab);
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        int[] totals = { 6, 13, 22, 37 };
        int hits = 0;
        for (int i = 0; i < 104; i++)
        {
            float damage = target.damage;
            Tick(sim, i % interval == 0 && i / interval < 4);
            if (target.damage == damage) continue;
            hits++;
            Check(hits <= 4 && p.comboStep == hits && target.damage == totals[hits-1], "ordered hits");
            float time = ArenaSimulation.TaekComboContact(hits);
            Check(p.actionAge >= time && p.actionAge < time + Dt && sim.state.hitStop > 0, "contact timing");
            Check(hits < 4 ? Mathf.Abs(target.vx) < 1 : target.vx * face > 7, "only breaker launches");
        }
        Check(hits == 4 && p.action == 0 && p.queuedHits == 0, "buffer consumed once per tap");
    }

    static void CheckSmashes(bool lab=true)
    {
        var moves = new[] {
            (button:ArenaSimulation.Special, action:ArenaSimulation.RushAction, reach:ArenaSimulation.TaekSideReach, damage:22),
            (button:ArenaSimulation.UpSmash, action:ArenaSimulation.UpSmashAction, reach:ArenaSimulation.TaekUpReach, damage:20),
            (button:ArenaSimulation.DownSmash, action:ArenaSimulation.DownSmashAction, reach:ArenaSimulation.TaekDownRadius, damage:24)
        };
        foreach (var move in moves)
        foreach (int face in new[] { 1, -1 })
        foreach (float distance in new[] { 1, move.reach-.05f, move.reach+.05f, -3 })
        {
            var sim = Match(face,distance,lab);
            var p = sim.state.players[0];
            var dummy = sim.state.players[1];
            bool hit = distance<=move.reach && (distance>0 || move.button==ArenaSimulation.DownSmash);
            string label = $"smash {move.action} face {face} at {distance}";
            for (int i=0;i<60;i++)
            {
                float before = dummy.damage;
                sim.Tick(Dt,new Controls(0,i==0 ? move.button : 0),default);
                if (i==0) Check(p.action==move.action,label+" starts");
                if (!hit) Check(sim.state.hitStop==0 && p.ruanContactAge==0,label+" misses cleanly");
                if (dummy.damage!=before)
                {
                    Check(hit && before==0 && dummy.damage==move.damage && sim.state.hitStop>0,label+" hits once");
                    Check(p.ruanContactAge==p.actionAge && Mathf.Abs(p.ruanContactX-face*distance*.5f)<.01f,label+" impact");
                    Check(move.button==ArenaSimulation.UpSmash ? dummy.vy>Mathf.Abs(dummy.vx) :
                        dummy.vx*face*distance>0,label+" launches");
                    if (move.button==ArenaSimulation.Special && distance>6)
                        Check(p.actionAge>ArenaSimulation.TaekSideContact,label+" waits for staff");
                }
                if (p.action==0) break;
            }
            Check(p.action==0 && dummy.damage==(hit ? move.damage : 0),label+" finishes");
            if (move.button==ArenaSimulation.Special)
                Check(Mathf.Abs((p.x-p.originX)*face-ArenaSimulation.TaekSideTravel)<.01f,label+" travel");
        }

        var air = Match(1,5,lab);
        var fighter = air.state.players[0];
        fighter.y=1;
        fighter.grounded=false;
        fighter.jumps=2;
        air.Tick(Dt,new Controls(0,ArenaSimulation.UpSmash),default);
        for (int i=0;i<60 && fighter.action!=0;i++) Tick(air,false);
        Check(fighter.y>3 && fighter.recoveryUsed && fighter.specialCD<=0,"recovery after two jumps");
        air.Tick(Dt,new Controls(0,ArenaSimulation.UpSmash),default);
        Check(fighter.action==0,"no repeated recovery in the air");
        for (int i=0;i<90 && !fighter.grounded;i++) Tick(air,false);
        Check(fighter.grounded && !fighter.recoveryUsed,"landing restores recovery");

        var dive = Match(1,3,lab);
        var attacker = dive.state.players[0];
        attacker.x=-3;
        attacker.y=1.3f;
        attacker.grounded=false;
        dive.Tick(Dt,new Controls(0,ArenaSimulation.DownSmash|ArenaSimulation.Drop),default);
        Check(attacker.diving,"plunge begins");
        for (int i=0;i<60 && !attacker.grounded;i++)
        {
            Check(dive.state.players[1].damage==0 && dive.state.hitStop==0,"no airborne shockwave");
            Tick(dive,false);
        }
        Check(attacker.grounded && !attacker.diving && dive.state.players[1].damage==24,"shockwave on landing");
    }

    static void CheckDragon(int face)
    {
        var sim = Match(face,3.4f);
        var p = sim.state.players[0];
        var target = sim.state.players[1];
        int events = 0;
        for (int tick=0;tick<240;tick++)
        {
            float before = target.damage;
            sim.Tick(Dt,new Controls(0,tick==0 ? ArenaSimulation.Ultimate : 0),default);
            if (tick==0) Check(p.action==ArenaSimulation.TaekDragonAction,"lab casts without a core");
            if (target.damage!=before)
            {
                Check(sim.state.hitStop>0,"dragon contact pauses");
                if (p.actionHit)
                {
                    Check(target.capturedBy<0 && p.ultimateTarget<0 && p.ultimateHits==8,"release before launch");
                    Check(target.damage==60 && target.vx*face>10 && target.vy>0,"single outward finish");
                }
                else
                {
                    Check(target.capturedBy==0 && p.ultimateTarget==1 && p.ultimateConnected,"dragon hold");
                    Check(target.damage==8+events*3 && p.ultimateHits==events,"ordered dragon strikes");
                    if (events>0)
                        Check(Mathf.Abs(target.x-p.ultimateX)<.01f && Mathf.Abs(target.y-p.ultimateY)<.01f,
                            "strikes track the capture point");
                }
                events++;
            }
            if (p.action==0) break;
        }
        Check(p.action==0 && events==10 && target.capturedBy<0 && !p.ultimateConnected,"dragon cleanup");

        foreach (float gap in new[] {-1f,ArenaSimulation.TaekDragonReach+.05f})
        {
            var miss = Match(face,gap);
            miss.Tick(Dt,new Controls(0,ArenaSimulation.Ultimate),default);
            for (int i=0;i<60;i++) Tick(miss,false);
            Check(miss.state.players[0].action==0 && miss.state.players[1].damage==0 &&
                miss.state.players[1].capturedBy<0,"miss ends without a grab");
        }
        var cancel = Match(face,3);
        cancel.Tick(Dt,new Controls(0,ArenaSimulation.Ultimate),default);
        for (int i=0;i<33;i++) Tick(cancel,false);
        Check(cancel.state.players[1].capturedBy==0,"interrupt setup");
        cancel.state.players[0].stun=.3f;
        Tick(cancel,false);
        Check(cancel.state.players[1].capturedBy<0 && cancel.state.players[0].ultimateTarget<0,
            "interrupt frees both fighters");
    }

    static void CheckDash(int face, bool lab=true)
    {
        var sim = Match(face,5.4f,lab);
        var p = sim.state.players[0];
        float start = p.x;
        sim.Tick(Dt,new Controls(0,ArenaSimulation.Dash),default);
        Check(p.action==ArenaSimulation.DodgeAction && p.invincible>0,"dash opening");
        for (int i=0;i<16 && p.action!=0;i++) Tick(sim,false);
        Check(p.action==0 && Mathf.Abs((p.x-start)*face-ArenaSimulation.TaekDashTravel)<.001f &&
            p.invincible<=0 && sim.state.players[1].damage==0,"dash travel and recovery");
        sim.Tick(Dt,new Controls(0,ArenaSimulation.Dash),default);
        Check(p.action==0,"dash cooldown");
    }

    public static void CheckMainCombat()
    {
        foreach (int face in new[] { 1, -1 })
        {
            Chain(face,3.1f,2,lab:false);
            Chain(face,3.1f,12,lab:false);
            CheckDash(face,lab:false);
        }
        CheckSmashes(lab:false);
    }

    [MenuItem("Core Brawl/Check Taek Combo Lab")]
    public static void RunChecks()
    {
        foreach (int face in new[] { 1, -1 })
        {
            CheckDash(face);
            CheckDragon(face);
            Chain(face, 1, 2);
            Chain(face, 3.1f, 2);
            Chain(face, 3.1f, 12);
            for (int step = 1; step <= 4; step++)
            {
                float reach = ArenaSimulation.TaekComboReach(step);
                foreach (float distance in new[] { -1, reach - .05f, reach + .05f })
                {
                    var sim = Match(face, distance);
                    var player = sim.state.players[0];
                    player.comboStep = step-1;
                    player.comboWindow = .24f;
                    for (int i = 0; i < 20 && !player.actionHit; i++) Tick(sim, i == 0);
                    bool hit = distance > 0 && distance < reach;
                    Check(player.actionHit && player.comboStep == step && (sim.state.players[1].damage > 0) == hit
                        && (sim.state.hitStop > 0) == hit, $"step {step}, distance {distance}, face {face}");
                }
            }
        }
        var held = Match(1, 3.1f);
        for (int i = 0; i < 50; i++) Tick(held, true);
        Check(held.state.players[1].damage == 6 && held.state.players[0].comboStep == 0, "hold and timeout");
        Tick(held, false);
        Tick(held, true);
        Check(held.state.players[0].comboStep == 1, "fresh tap after timeout");
        var late = Match(1, 3.1f);
        for (int i = 0; i <= 20; i++) Tick(late, i == 0 || i == 20);
        Check(late.state.players[0].comboStep == 2, "tap during recovery grace");
        CheckSmashes();
        Debug.Log("Core Brawl: Taek lab combo, smashes, dash and Azure Dragon passed.");
    }
}
