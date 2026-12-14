using System;
using System.Collections.Generic;
using System.Linq;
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

    static ArenaSimulation Match(float distance, int job = 0)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true };
        sim.state.map = InkArenaLayout.MapId;
        sim.state.players[0].job = job;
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
        Run(Match(2.4f), 150, ArenaSimulation.Attack, 6);
        Check(Heard(FighterSfx.Slash1, FighterSfx.Slash2, FighterSfx.SlashFinish, FighterSfx.Hit, FighterSfx.SmashHit), "Kain combo sounds");
        heard.Clear();
        Run(Match(8), 20, ArenaSimulation.Dash, 40);
        Check(heard.SetEquals(new[] { kit.Clip(FighterSfx.Dash) }), "Kain dash sound only");
        heard.Clear();
        var jump = Match(8);
        jump.Tick(1f / 60, new Controls(0, ArenaSimulation.Jump), default);
        for (int i = 0; i < 8; i++) jump.Tick(1f / 60, default, default);
        Run(jump, 6, ArenaSimulation.Jump, 10);
        Check(Heard(FighterSfx.Roll), "Kain air-jump flip sound");
        heard.Clear();
        var ultimate = Match(2.4f);
        ultimate.state.players[0].ultimate = true;
        Run(ultimate, 220, ArenaSimulation.Ultimate, 300);
        Check(Heard(kit.ultimateStart, FighterSfx.Hit, kit.ultimateCut, FighterSfx.UltimateFinish), "Kain ultimate sounds");
    }

    static void CheckSwordLayers(FighterSfx.Kit kit)
    {
        string label = kit.prefix + " ";
        string[] layers = { "Slash3", "SmashSide", "SmashUp", "SmashDown", "UltimateGrab", "UltimateMotion", "UltimateAccent", "UltimateRise" };
        var keys = kit.Clips;
        Check(keys.Distinct().Count() == 19 && keys.Length == 19 && layers.All(key => keys.Contains(key)), label + "layer kit");
        foreach (string key in keys)
            Check(Resources.Load<AudioClip>(kit.Clip(key)) != null && FighterSfx.IsSequencedClip(kit.Clip(key)) == layers.Contains(key),
                label + "asset or variation policy " + key);

        void Run(int button, string[] expected, bool airborne = false, float distance = 14)
        {
            var sim = Match(distance, kit.job);
            var actor = sim.state.players[0];
            actor.ultimate = button == ArenaSimulation.Ultimate;
            if (airborne) { actor.grounded = false; actor.y = 2; }
            var sounds = new FighterSfx();
            sounds.Reset(sim.state);
            var cues = new List<FighterSfx.Cue>();
            int frames = actor.ultimate ? 255 : 100;
            for (int i = 0; i < frames; i++)
            {
                int first = cues.Count;
                bool diving = actor.diving;
                bool tap = i == 0 || (button == ArenaSimulation.Attack && i < 8 && i % 2 == 0);
                sim.Tick(1f / 60, new Controls(0, tap ? button : 0), default);
                sounds.Observe(sim.state, cues);
                if (first == cues.Count) continue;
                var last = cues[cues.Count - 1];
                if (last.clip == kit.Clip("UltimateAccent"))
                {
                    bool finalCut = actor.ultimateHits == 8;
                    Check(cues.Count == first + 2 && actor.ultimateHits is 4 or 8 &&
                        last.pitch == (finalCut ? .94f : 1), label + "accent timing or pitch");
                }
                if (last.clip == kit.Clip("UltimateMotion") || last.clip == kit.Clip("UltimateRise"))
                {
                    float motionAt = kit == FighterSfx.Kain ? .2f : ArenaSimulation.EclipseBlink;
                    float start = last.clip == kit.Clip("UltimateRise") ? kit.riseAt : motionAt;
                    Check(actor.ultimateConnected && actor.actionAge >= start && actor.actionAge < start + 1f / 60,
                        label + "ultimate layer timing " + last.clip);
                }
                if (airborne && last.clip == kit.Clip("SmashDown"))
                    Check(diving && !actor.diving && last.offset == ArenaSimulation.KainContact(6), label + "landing layer");
                else if (button != ArenaSimulation.Ultimate && FighterSfx.IsSequencedClip(last.clip))
                    Check(cues.Count == first + 2 && last.offset == 0, label + "swing layers out of sync");
            }
            Check(cues.Select(c => c.clip).SequenceEqual(expected.Select(kit.Clip)), label + "expected " + string.Join(", ", expected)
                + " but heard " + string.Join(", ", cues.Select(c => c.clip)));
        }

        Run(ArenaSimulation.Attack, new[] { "Slash1", "Slash2", "Slash1", "Slash3", "SlashFinish" });
        Run(ArenaSimulation.Special, new[] { "SlashFinish", "SmashSide" });
        Run(ArenaSimulation.UpSmash, new[] { "SlashFinish", "SmashUp" });
        Run(ArenaSimulation.DownSmash, new[] { "SlashFinish", "SmashDown" });
        Run(ArenaSimulation.DownSmash, new[] { "SlashFinish", "SmashDown" }, airborne: true);
        Run(ArenaSimulation.Ultimate, new[] { kit.ultimateStart });
        string cut = kit.ultimateCut;
        Run(ArenaSimulation.Ultimate, new[] { kit.ultimateStart, "Hit", "UltimateGrab", "UltimateMotion",
            cut, cut, cut, cut, "UltimateAccent", cut, cut, cut, cut, "UltimateAccent", "UltimateRise", "UltimateFinish" }, distance: 2.4f);
    }

    static void CheckLanSnapshots()
    {
        var sounds = new FighterSfx();
        var cues = new List<FighterSfx.Cue>();
        var state = new MatchState { phase = 2 };
        var actor = state.players[0];
        bool landed = false;

        // Replacing the object alone must neither reset the comparison nor replay an action.
        void Receive(params string[] expected)
        {
            cues.Clear();
            var packet = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(state));
            // Contacts are per tick and never sent; the host observes them on its live state.
            packet.players[0].comboContactMask = landed ? 1 : 0;
            sounds.Observe(packet, cues);
            Check(cues.Count == expected.Length, $"LAN job {actor.job}, action {actor.action}: expected {expected.Length} cues, got {cues.Count}");
            for (int i = 0; i < expected.Length; i++)
                Check(cues[i].clip == expected[i], "LAN cue " + expected[i]);
        }

        foreach (var kit in new[] { FighterSfx.Kain, FighterSfx.Vesper })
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
            landed = true;
            Receive(kit.Clip(FighterSfx.Hit));
            landed = false;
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
    }

    static void CheckCombatKit(FighterSfx.Kit kit)
    {
        string label = $"job {kit.job} ";
        var keysInKit = kit.Clips;
        Check(FighterSfx.KitFor(kit.job) == kit && keysInKit.Length == 24 && keysInKit.Distinct().Count() == 24, label + "complete kit");
        foreach (string key in keysInKit)
            Check(Resources.Load<AudioClip>(kit.Clip(key)) != null, label + "missing " + key);

        bool orin = kit.job == ArenaSimulation.OrinJob;
        string spiritClip = kit.Clip(FighterSfx.Spirit);
        var sounds = new FighterSfx();
        var cues = new List<FighterSfx.Cue>();
        ArenaSimulation sim = null;
        void Begin(float distance = 1)
        {
            sim = Match(distance, kit.job);
            sounds.Reset(sim.state);
            cues.Clear();
        }
        void Tick(int frames, int button = 0, bool block = false)
        {
            for (int i = 0; i < frames; i++)
            {
                int count = cues.Count;
                float damage = sim.state.players[1].damage;
                bool connected = sim.state.players[0].ultimateConnected;
                bool frozen = sim.state.hitStop > 0;
                sim.Tick(1f / 60, new Controls(0, i == 0 ? button : 0), new Controls(0, block ? ArenaSimulation.Shield : 0));
                bool hit = sounds.Observe(sim.state, cues);
                if (frozen) Check(cues.Count == count, label + "repeated sound during hit stop");
                if (!connected && sim.state.players[0].ultimateConnected)
                {
                    Check(cues.Count == count + 2 && cues[count].clip == kit.Clip(FighterSfx.Grab)
                        && cues[count + 1].clip == spiritClip && cues[count + 1].offset == 0,
                        label + "signature must start together with the grab");
                }
                if (sim.state.players[1].damage > damage)
                    Check(hit && cues.Count > count, label + "missing damage sound at " + sim.state.time);
            }
        }
        void Expect(params string[] keys)
        {
            var clips = cues.Select(c => c.clip);
            Check(clips.SequenceEqual(keys.Select(kit.Clip)), label + "expected " + string.Join(", ", keys)
                + " but heard " + string.Join(", ", clips));
        }

        Begin(); Tick(20, ArenaSimulation.Dash); Expect("Dash");
        Begin(); Tick(4, ArenaSimulation.Jump); Expect();
        Tick(18, ArenaSimulation.Jump); Expect("Roll");
        Begin(); Tick(45, ArenaSimulation.Special); Expect("SmashSide", "SmashHit");
        Begin(); Tick(45, ArenaSimulation.UpSmash); Expect("SmashUp", "SmashHit");
        Begin(); Tick(45, ArenaSimulation.DownSmash); Expect("SmashDown", "SmashHit");
        Check(cues[0].offset == 0, label + "grounded smash keeps its wind-up");
        Begin();
        sim.state.players[0].grounded = false;
        sim.state.players[0].y = 2;
        Tick(11, ArenaSimulation.DownSmash);
        Check(sim.state.players[0].diving && !cues.Any(c => c.clip == kit.Clip("SmashHit")), label + "no mid-air impact");
        Tick(45); Expect("SmashDown", "SmashHit");
        Check(cues[0].offset > 0 && cues[0].offset < Resources.Load<AudioClip>(cues[0].clip).length,
            label + "landing skips the wind-up and starts inside the clip");

        Begin(orin ? 6 : 2);
        for (int tap = 0; tap < 4; tap++) Tick(2, ArenaSimulation.Attack);
        Tick(115);
        if (orin)
        {
            // The first projectile arrives during the next cast. Orbit and Lance can each hit more than once.
            var clips = cues.Select(c => c.clip).ToList();
            Check(clips.IndexOf(kit.Clip("Hit")) > clips.IndexOf(kit.Clip("Combo2")), label + "delayed arc uses step one");
            Check(clips.Where(c => c.StartsWith(kit.Clip("Combo"))).SequenceEqual(
                new[] { "Combo1", "Combo2", "Combo3", "Combo4" }.Select(kit.Clip)), label + "ordered casts");
            Check(clips.Where(c => c.StartsWith(kit.Clip("Hit"))).Distinct().SequenceEqual(
                new[] { "Hit", "Hit_2", "Hit_3", "Hit_4" }.Select(kit.Clip)), label + "spell impact order");
        }
        else Expect("Combo1", "Hit", "Combo2", "Hit_2", "Combo3", "Hit_3", "Combo4", "Hit_4");
        Begin(orin ? 6 : 2); Tick(50, ArenaSimulation.Attack, block: true); Expect("Combo1");
        Begin(14); Tick(50, ArenaSimulation.Attack); Expect("Combo1");

        Begin(14); sim.state.players[0].ultimate = true;
        Tick(110, ArenaSimulation.Ultimate); Expect("UltimateStart");
        Begin(4); sim.state.players[0].ultimate = true;
        Tick(110, ArenaSimulation.Ultimate, block: true); Expect("UltimateStart");
        Begin(4); sim.state.players[0].ultimate = true;
        Tick(255, ArenaSimulation.Ultimate);
        var sequence = new List<string> { "UltimateStart", "UltimateGrab", "UltimateSpirit" };
        for (int i = 0; i < (orin ? 1 : 2); i++)
            sequence.AddRange(new[] { "UltimateCut", "UltimateCut_2", "UltimateCut_3", "UltimateCut_4" });
        sequence.Add("UltimateRise");
        sequence.Add("UltimateFinish");
        Expect(sequence.ToArray());
    }

    public static void RunChecks()
    {
        CheckKainSfx();
        CheckSwordLayers(FighterSfx.Kain);
        CheckSwordLayers(FighterSfx.Vesper);
        CheckLanSnapshots();
        CheckCombatKit(FighterSfx.Orin);
        CheckCombatKit(FighterSfx.Ruan);
        CheckCombatKit(FighterSfx.Taek);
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
