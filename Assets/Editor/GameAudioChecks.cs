using System;
using System.Collections.Generic;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

// Background music and shared battle sounds must load, and music must stream instead of sitting in memory.
public static class GameAudioChecks
{
    static void Check(bool passed, string context)
    {
        if (!passed) throw new Exception("Game audio: " + context);
    }

    static ArenaSimulation KainMatch(float distance)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true };
        sim.state.map = InkArenaLayout.MapId;
        sim.state.players[0].job = 0;
        sim.StartMatch();
        sim.state.phase = 2;
        sim.state.coreTimer = 999;
        for (int i = 0; i < 2; i++)
        {
            var fighter = sim.state.players[i];
            fighter.x = i * distance; fighter.y = -1.35f; fighter.grounded = true; fighter.invincible = 0;
        }
        return sim;
    }

    // Kain's moves must reach his own sound kit through the same state-driven cues Vesper uses.
    static void CheckKainSfx()
    {
        var kit = FighterSfx.Kain;
        foreach (string clip in kit.Clips) Check(Resources.Load<AudioClip>(kit.Clip(clip)) != null, "Kain sound " + clip);
        var heard = new HashSet<string>();
        var cues = new List<FighterSfx.Cue>();
        void Run(ArenaSimulation sim, int ticks, int buttons, int every)
        {
            var sfx = new FighterSfx();
            sfx.Observe(sim.state, cues);
            for (int i = 0; i < ticks; i++)
            {
                sim.Tick(1f / 60, new Controls(0, i % every == 0 ? buttons : 0), default);
                sfx.Observe(sim.state, cues);
            }
            foreach (var cue in cues) heard.Add(cue.clip);
            cues.Clear();
        }
        bool Heard(params string[] names) { foreach (string name in names) if (!heard.Contains(kit.Clip(name))) return false; return true; }
        Run(KainMatch(2.4f), 150, ArenaSimulation.Attack, 6);
        Check(Heard(FighterSfx.Slash1, FighterSfx.Slash2, FighterSfx.SlashFinish, FighterSfx.Hit, FighterSfx.SmashHit), "Kain combo sounds");
        heard.Clear();
        Run(KainMatch(8), 20, ArenaSimulation.Dash, 40);
        Check(heard.SetEquals(new[] { kit.Clip(FighterSfx.Dash) }), "Kain dash sound only");
        heard.Clear();
        var jump = KainMatch(8);
        jump.Tick(1f / 60, new Controls(0, ArenaSimulation.Jump), default);
        for (int i = 0; i < 8; i++) jump.Tick(1f / 60, default, default);
        Run(jump, 6, ArenaSimulation.Jump, 10);
        Check(Heard(FighterSfx.Roll), "Kain air-jump flip sound");
        heard.Clear();
        var ultimate = KainMatch(2.4f);
        ultimate.state.players[0].ultimate = true;
        Run(ultimate, 220, ArenaSimulation.Ultimate, 300);
        Check(Heard(kit.ultimateStart, FighterSfx.Hit, kit.ultimateCut, FighterSfx.UltimateFinish), "Kain ultimate sounds");
    }

    static void CheckLanSnapshots()
    {
        var sounds = new FighterSfx();
        var cues = new List<FighterSfx.Cue>();
        var state = new MatchState { phase = 2 };
        var actor = state.players[0];

        // Replacing the object alone must neither reset the comparison nor replay an action.
        void Receive(params string[] expected)
        {
            cues.Clear();
            var packet = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(state));
            sounds.Observe(packet, cues);
            Check(cues.Count == expected.Length, $"LAN job {actor.job}, action {actor.action}: expected {expected.Length} cues, got {cues.Count}");
            for (int i = 0; i < expected.Length; i++)
                Check(cues[i].clip == expected[i], "LAN cue " + expected[i]);
        }

        foreach (var kit in FighterSfx.Kits)
        {
            actor.job = kit.job;
            actor.action = 0;
            actor.actionHit = false;
            actor.ultimateHits = 0;
            sounds.Reset(state);
            actor.action = ArenaSimulation.SlashAction;
            actor.comboStep = 1;
            Receive(kit.Clip(FighterSfx.Slash1));
            Receive();
            actor.actionHit = true;
            state.players[1].damage += 5;
            Receive(kit.Clip(FighterSfx.Hit));
            Receive();
            actor.action = ArenaSimulation.DodgeAction;
            Receive(kit.Clip(FighterSfx.Dash));
            Receive();
            actor.action = kit.ultimateAction;
            Receive(kit.Clip(kit.ultimateStart));
            actor.ultimateHits++;
            Receive(kit.Clip(kit.ultimateCut));
            Receive();
            actor.action = ArenaSimulation.DodgeAction;
            sounds.Reset(state);
            Receive();

            // Two host ticks, one packet. A cancelled attack is no longer visible in the final pose.
            actor.action = ArenaSimulation.SlashAction;
            actor.actionHit = false;
            sounds.Observe(state, state.fighterSounds);
            actor.action = 0;
            sounds.Observe(state, state.fighterSounds);
            var next = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(state));
            Check(next.fighterSounds.Count == 1 && next.fighterSounds[0].clip == kit.Clip(FighterSfx.Slash1)
                && next.fighterSounds[0].pitch == 1 && next.fighterSounds[0].volume == kit.swingVolume, "interrupted LAN swing");
            state.fighterSounds.Clear();
            sounds.Observe(state, state.fighterSounds);
            Check(state.fighterSounds.Count == 0, "next LAN packet stays quiet");
        }

        actor.job = ArenaSimulation.OrinJob;
        sounds.Reset(state);
        actor.action = ArenaSimulation.GravityWellAction;
        Receive();
        actor.action = ArenaSimulation.DodgeAction;
        Receive();
    }

    public static void RunChecks()
    {
        CheckKainSfx();
        CheckLanSnapshots();
        foreach (string track in GameMusic.Tracks)
        {
            string path = "Assets/Resources/" + GameMusic.Folder + track;
            var clip = Resources.Load<AudioClip>(GameMusic.Folder + track);
            Check(clip != null, "music " + track);
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            Check(importer.defaultSampleSettings.loadType == AudioClipLoadType.Streaming, "music streams " + track);
        }
        Check(Resources.Load<AudioClip>(TrainingRoom.RingoutSfx) != null, "ring-out blast");
        Check(Resources.Load<AudioClip>(TrainingRoom.RingoutSfx + "_2") != null, "second ring-out take");
        var tear = Resources.Load<AudioClip>(UiSounds.Folder + UiSounds.PaperTear);
        Check(tear != null && tear.length >= UiSounds.PaperTearSeconds, "paper tear lasts the whole title transition");
        Check(Resources.Load<AudioClip>("Audio/SFX/SFX_PaperTearShort") != null, "victory paper tear");
        foreach (string clip in UiSounds.Clips)
            Check(Resources.Load<AudioClip>(UiSounds.Folder + clip) != null, "menu sound " + clip);
        Check(UiSounds.Classify("Button_Start") == UiSound.Confirm && UiSounds.Classify("Button_CreateRoom") == UiSound.Confirm
            && UiSounds.Classify("Button_JoinGame") == UiSound.Confirm && UiSounds.Classify("Button_Connect") == UiSound.Confirm
            && UiSounds.Classify("Rematch") == UiSound.Confirm,
            "start, create, join and rematch confirm");
        Check(UiSounds.Classify("Button_Back") == UiSound.Back && UiSounds.Classify("Button_BackToModes") == UiSound.Back
            && UiSounds.Classify("ESC    BACK") == UiSound.Back && UiSounds.Classify("Return") == UiSound.Back,
            "back buttons");
        Check(UiSounds.Classify("Button_Vesper") == UiSound.Click && UiSounds.Classify("Button_Training") == UiSound.Click
            && UiSounds.Classify("R  초기화") == UiSound.Click, "plain buttons click");
        Debug.Log("Core Brawl: game audio checks passed.");
    }
}
