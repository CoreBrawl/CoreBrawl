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

    static ArenaSimulation Match(int face, float distance)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true, taekComboLab = true };
        sim.state.map = ArenaSimulation.VesperLabMap;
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

    static void Chain(int face, float distance, int interval)
    {
        var sim = Match(face, distance);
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

    [MenuItem("Core Brawl/Check Taek Combo Lab")]
    public static void RunChecks()
    {
        foreach (int face in new[] { 1, -1 })
        {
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
        Debug.Log("Core Brawl: Taek lab chain, buffering, facing, hit stop and reach passed.");
    }
}
