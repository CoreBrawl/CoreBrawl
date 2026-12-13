using System.Collections.Generic;
using System.Linq;

namespace CoreBrawl
{
    // Turns fighters' synced state into sound cues, so every LAN client hears the same moves.
    // Sword kits retain their random takes underneath fixed, animation-timed layers.
    public sealed class FighterSfx
    {
        public const int MaxVariants = 4;
        public const string Slash1 = "Slash1", Slash2 = "Slash2", SlashFinish = "SlashFinish", Hit = "Hit", SmashHit = "SmashHit";
        public const string Dash = "Dash", Roll = "Roll", UltimateFinish = "UltimateFinish", Draw = "Draw";
        public const string SmashSide = "SmashSide", SmashUp = "SmashUp", SmashDown = "SmashDown";
        public const string Grab = "UltimateGrab", Spirit = "UltimateSpirit", Rise = "UltimateRise";
        const string Slash3 = "Slash3", Motion = "UltimateMotion", Accent = "UltimateAccent";
        static readonly string[] swordLayers = { Slash3, SmashSide, SmashUp, SmashDown, Grab, Motion, Accent, Rise };
        static readonly string[] swings = { "Combo1", "Combo2", "Combo3", "Combo4" };
        static readonly string[] hits = { Hit, "Hit_2", "Hit_3", "Hit_4" };
        static readonly string[] cuts = { "UltimateCut", "UltimateCut_2", "UltimateCut_3", "UltimateCut_4" };
        const string CoreFolder = "UltimateCore/Audio/";
        static readonly (string clip, float volume)[] coreHits =
        {
            (CoreFolder + "SFX_CoreHitNormal", .78f),
            (CoreFolder + "SFX_CoreHitDamaged", .82f),
            (CoreFolder + "SFX_CoreHitCritical", .87f)
        };
        static readonly string[] coreTakes = { "", "_2", "_3" };
        readonly int[] nextCoreTake = new int[coreHits.Length];

        public sealed class Kit
        {
            public readonly int job, ultimateAction, comboAction;
            public readonly float riseAt;
            public bool Sequenced => comboAction != ArenaSimulation.SlashAction;
            public readonly string folder, prefix, ultimateStart, ultimateCut;
            public readonly float finishAt, swingVolume, hitRise;

            /// <param name="swingVolume">Volume of the first three combo swings.</param>
            /// <param name="hitRise">Pitch added to the combo hit per step; 0 keeps every hit equally heavy.</param>
            public Kit(int job, int ultimateAction, string folder, string prefix, string ultimateStart, string ultimateCut, float finishAt,
                float swingVolume = .8f, float hitRise = .05f, int comboAction = ArenaSimulation.SlashAction, float riseAt = 0)
            {
                this.job = job; this.ultimateAction = ultimateAction; this.folder = folder; this.prefix = prefix;
                this.ultimateStart = ultimateStart; this.ultimateCut = ultimateCut; this.finishAt = finishAt;
                this.swingVolume = swingVolume; this.hitRise = hitRise;
                this.comboAction = comboAction; this.riseAt = riseAt;
            }

            /// <summary>Resources path of one of this fighter's sounds, e.g. "Vesper/Audio/SFX_Vesper_Hit".</summary>
            public string Clip(string name) => folder + "SFX_" + prefix + "_" + name;
            public string[] Clips => Sequenced
                ? new[] { Draw, Dash, Roll, swings[0], swings[1], swings[2], swings[3], hits[0], hits[1], hits[2], hits[3],
                    SmashSide, SmashUp, SmashDown, SmashHit, ultimateStart, Grab, Spirit, cuts[0], cuts[1], cuts[2], cuts[3], Rise, UltimateFinish }
                : new[] { Slash1, Slash2, SlashFinish, Hit, SmashHit, Dash, Roll, ultimateStart, ultimateCut, UltimateFinish, Draw }
                    .Concat(swordLayers).ToArray();
        }

        // Kain's ultimate releases its target at 2.4 s; Vesper's Eclipse Break finishes at EclipseFinish.
        // Kain's basic combo stays as weighty as his smashes: full-volume swings and no rising pitch.
        public static readonly Kit Kain = new Kit(0, ArenaSimulation.UltimateAction, "KainCombat/Audio/", "Kain", "UltimateStart", "UltimateCut", 2.4f,
            1, 0, riseAt: 2.15f);
        public static readonly Kit Vesper = new Kit(ArenaSimulation.VesperJob, ArenaSimulation.CrossSealAction, "Vesper/Audio/", "Vesper",
            "Throw", "BarrageCut", ArenaSimulation.EclipseFinish, riseAt: 1.99f);
        public static readonly Kit Orin = new Kit(ArenaSimulation.OrinJob, ArenaSimulation.GravityWellAction, "Orin/Audio/", "Orin",
            "UltimateStart", cuts[0], ArenaSimulation.OrinWellFinish, comboAction: ArenaSimulation.ArcSparkAction, riseAt: 2.05f);
        public static readonly Kit Ruan = new Kit(ArenaSimulation.RuanJob, ArenaSimulation.RuanStompAction, "Ruan/Audio/", "Ruan",
            "UltimateStart", cuts[0], ArenaSimulation.RuanTigerFinish, comboAction: ArenaSimulation.RuanComboAction, riseAt: 1.93f);
        public static readonly Kit Taek = new Kit(ArenaSimulation.TaekJob, ArenaSimulation.TaekDragonAction, "Taek/Audio/", "Taek",
            "UltimateStart", cuts[0], ArenaSimulation.TaekDragonFinish, comboAction: ArenaSimulation.TaekThrustAction, riseAt: 1.92f);
        public static readonly Kit[] Kits = { Kain, Vesper, Orin, Ruan, Taek };
        static readonly HashSet<string> swordLayerPaths = new HashSet<string>(
            swordLayers.Select(Kain.Clip).Concat(swordLayers.Select(Vesper.Clip)));

        public static bool IsSequencedClip(string path)
        {
            if (swordLayerPaths.Contains(path) || path.StartsWith(CoreFolder, System.StringComparison.Ordinal)) return true;
            foreach (var kit in Kits)
                if (kit.Sequenced && path.StartsWith(kit.folder, System.StringComparison.Ordinal)) return true;
            return false;
        }

        public static Kit KitFor(int job)
        {
            foreach (var kit in Kits) if (kit.job == job) return kit;
            return null;
        }

        [System.Serializable]
        public struct Cue
        {
            public string clip;
            public float pitch, volume, offset;
            public Cue(string clip, float pitch = 1, float volume = 1, float offset = 0)
            { this.clip = clip; this.pitch = pitch; this.volume = volume; this.offset = offset; }
        }

        struct Snapshot
        {
            public int job, action, comboStep, ultimateHits;
            public bool actionHit, rolling, connected, diving;
            public float actionAge, damage;
        }

        Snapshot[] last;

        // Each LAN update deserializes a new MatchState. Only a new match resets the comparison.
        public void Reset(MatchState state)
        {
            last = Capture(state.players, last);
            System.Array.Clear(nextCoreTake, 0, nextCoreTake.Length);
            state.coreHitThisTick = false;
        }

        Cue CoreCue(float health)
        {
            if (health <= 0) return new Cue(CoreFolder + "SFX_CoreBreak");
            int stage = UltimateCoreArt.DamageStage(health);
            var hit = coreHits[stage];
            int take = nextCoreTake[stage];
            nextCoreTake[stage] = (take + 1) % coreTakes.Length;
            return new Cue(hit.clip + coreTakes[take], volume: hit.volume);
        }

        /// <summary>Adds cues for what changed since the previous call; true when a fighter hit sound replaced the generic impact.</summary>
        public bool Observe(MatchState state, List<Cue> cues)
        {
            var players = state.players;
            if (last == null || last.Length != players.Length)
            {
                Reset(state);
                return false;
            }
            bool hit = false;
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                var was = last[i];
                var kit = KitFor(p.job);
                if (kit == null || was.job != p.job) continue;
                bool started = p.action != 0 && (p.action != was.action ||
                    p.action == kit.comboAction && p.comboStep != was.comboStep);
                if (p.rollAge >= 0 && !was.rolling) cues.Add(new Cue(kit.Clip(Roll), 1, .75f));
                if (kit.Sequenced)
                {
                    hit |= ObserveSequence(kit, p, was, started, cues);
                    continue;
                }
                if (started) StartCue(kit, p, cues);
                // Keep the original swing at takeoff. Only the added ground impact waits for landing.
                if (p.action == ArenaSimulation.DownSmashAction && !p.diving && (started || was.diving))
                    cues.Add(new Cue(kit.Clip(SmashDown), volume: kit == Kain ? .595f : .575f,
                        offset: was.diving ? ArenaSimulation.KainContact(6) : 0));

                bool melee = p.action == ArenaSimulation.SlashAction || p.action == ArenaSimulation.RushAction ||
                    p.action == ArenaSimulation.UpSmashAction || p.action == ArenaSimulation.DownSmashAction;
                if (melee && p.actionHit && (!was.actionHit || started) && EnemyHurt(state, i))
                {
                    bool heavy = p.action != ArenaSimulation.SlashAction || p.comboStep == 4;
                    cues.Add(heavy ? new Cue(kit.Clip(SmashHit), p.action == ArenaSimulation.DownSmashAction ? .88f : 1)
                        : new Cue(kit.Clip(Hit), 1 + kit.hitRise * p.comboStep));
                    hit = true;
                }

                if (p.action != kit.ultimateAction) continue;
                bool kain = kit == Kain;
                if (p.ultimateConnected && !was.connected)
                {
                    cues.Add(new Cue(kit.Clip(Hit), .82f));
                    cues.Add(new Cue(kit.Clip(Grab), volume: kain ? .47f : .535f));
                    hit = true;
                }
                // Kain rises on his cast clock. Eclipse restarts its clock when the throw connects.
                float motionAt = kain ? .2f : ArenaSimulation.EclipseBlink;
                if (p.ultimateConnected && was.actionAge < motionAt && p.actionAge >= motionAt)
                    cues.Add(new Cue(kit.Clip(Motion), volume: kain ? .49f : .605f));
                if (p.ultimateHits > was.ultimateHits)
                {
                    int strike = p.ultimateHits;
                    cues.Add(new Cue(kit.Clip(kit.ultimateCut), .9f + .045f * strike, .9f));
                    if (p.ultimateConnected && (strike == 4 || strike == 8))
                        cues.Add(new Cue(kit.Clip(Accent), strike == 8 ? .94f : 1,
                            (kain ? .445f : .46f) * (strike == 8 ? 1.12f : 1)));
                    hit = true;
                }
                if (!p.ultimateConnected || was.action != kit.ultimateAction) continue;
                if (was.actionAge < kit.riseAt && p.actionAge >= kit.riseAt)
                    cues.Add(new Cue(kit.Clip(Rise), volume: kain ? .5f : .535f));
                if (was.actionAge < kit.finishAt && p.actionAge >= kit.finishAt)
                { cues.Add(new Cue(kit.Clip(UltimateFinish))); hit = true; }
            }
            // Resolve once after all contacts so a breaking blow replaces the hit, even in a multi-hit tick.
            if (state.coreHitThisTick)
            {
                cues.Add(CoreCue(state.coreHP));
                state.coreHitThisTick = false;
            }
            last = Capture(players, last);
            return hit;
        }

        // Relative levels from the approved previews. Contacts are independent of the current pose.
        static readonly float[] orinSwing = { .575f, .573f, .545f, .559f };
        static readonly float[] staffAndFistSwing = { .34f, .35f, .39f, .43f };
        static readonly float[] orinHit = { .45f, .5f, .375f, .79f };
        static readonly float[] staffAndFistHit = { .56f, .62f, .69f, .81f };
        static readonly float[] ruanSecondFlurry = { 1.065f, 1.11f, 1.17f, .913f };
        static readonly float[] taekSecondFlurry = { 1.02f, .994f, 1.034f, .96f };

        static bool ObserveSequence(Kit kit, Fighter p, Snapshot was, bool started, List<Cue> cues)
        {
            bool orin = kit == Orin;
            if (started)
            {
                if (p.action == kit.comboAction && p.comboStep is >= 1 and <= 4)
                {
                    int index = p.comboStep - 1;
                    cues.Add(new Cue(kit.Clip(swings[index]), volume: (orin ? orinSwing : staffAndFistSwing)[index]));
                }
                else if (p.action == kit.ultimateAction)
                    cues.Add(new Cue(kit.Clip(kit.ultimateStart), volume: orin ? .55f : .48f));
                else if (p.action == ArenaSimulation.DodgeAction)
                    cues.Add(new Cue(kit.Clip(Dash), volume: orin ? .42f : .43f));
                else if (p.action == ArenaSimulation.RushAction)
                    cues.Add(new Cue(kit.Clip(SmashSide), volume: orin ? .54f : .49f));
                else if (p.action == ArenaSimulation.UpSmashAction)
                    cues.Add(new Cue(kit.Clip(SmashUp), volume: orin ? .73f : .53f));
            }
            // Airborne plunges have variable travel time. Skip the baked wind-up on landing.
            if (p.action == ArenaSimulation.DownSmashAction && !p.diving && (started || was.diving))
            {
                float contact = orin ? ArenaSimulation.OrinDownContact :
                    kit == Taek ? ArenaSimulation.TaekDownContact : ArenaSimulation.RuanDownContact;
                cues.Add(new Cue(kit.Clip(SmashDown), volume: orin ? .59f : .51f, offset: was.diving ? contact : 0));
            }

            int mask = p.comboContactMask, smash = p.smashContactAction;
            p.comboContactMask = p.smashContactAction = 0;
            for (int i = 0; i < hits.Length; i++)
                if ((mask & (1 << i)) != 0)
                    cues.Add(new Cue(kit.Clip(hits[i]), volume: (orin ? orinHit : staffAndFistHit)[i]));
            if (smash != 0)
            {
                bool down = smash == ArenaSimulation.DownSmashAction, up = smash == ArenaSimulation.UpSmashAction;
                cues.Add(new Cue(kit.Clip(SmashHit), down ? .87f : up ? 1.135f : 1, down ? .79f : up ? .63f : .69f));
            }
            bool hit = mask != 0 || smash != 0;
            if (p.action != kit.ultimateAction || !p.ultimateConnected) return hit;

            if (!was.connected || started)
            {
                cues.Add(new Cue(kit.Clip(Grab), volume: orin ? .617f : .67f));
                // The call starts on capture and fades back before the flurry in the clip itself.
                cues.Add(new Cue(kit.Clip(Spirit), volume: orin ? .36f : kit == Ruan ? .60f : .66f));
                hit = true;
            }
            for (int i = started ? 0 : was.ultimateHits; i < p.ultimateHits; i++)
            {
                int index = i % cuts.Length;
                float pitch = orin || i < cuts.Length ? 1 : (kit == Taek ? taekSecondFlurry : ruanSecondFlurry)[index];
                cues.Add(new Cue(kit.Clip(cuts[index]), pitch, orin ? .62f + .035f * i : .5f + .021f * i));
                hit = true;
            }
            if (was.actionAge < kit.riseAt && p.actionAge >= kit.riseAt)
                cues.Add(new Cue(kit.Clip(Rise), volume: orin ? .472f : .407f));
            if (was.actionAge < kit.finishAt && p.actionAge >= kit.finishAt)
            {
                cues.Add(new Cue(kit.Clip(UltimateFinish), volume: orin ? 1.046f : 1));
                hit = true;
            }
            return hit;
        }

        static void StartCue(Kit kit, Fighter p, List<Cue> cues)
        {
            if (p.action == kit.ultimateAction) { cues.Add(new Cue(kit.Clip(kit.ultimateStart))); return; }
            switch (p.action)
            {
                case ArenaSimulation.SlashAction:
                    cues.Add(p.comboStep == 4 ? new Cue(kit.Clip(SlashFinish)) :
                        new Cue(kit.Clip(p.comboStep == 2 ? Slash2 : Slash1), p.comboStep == 3 ? 1 + kit.hitRise * 1.6f : 1, kit.swingVolume));
                    if (p.comboStep == 3) cues.Add(new Cue(kit.Clip(Slash3), volume: kit == Kain ? .47f : .514f));
                    break;
                case ArenaSimulation.RushAction:
                    cues.Add(new Cue(kit.Clip(SlashFinish), .86f));
                    cues.Add(new Cue(kit.Clip(SmashSide), volume: kit == Kain ? .51f : .59f));
                    break;
                case ArenaSimulation.UpSmashAction:
                    cues.Add(new Cue(kit.Clip(SlashFinish), 1.04f));
                    cues.Add(new Cue(kit.Clip(SmashUp), volume: .55f));
                    break;
                case ArenaSimulation.DownSmashAction: cues.Add(new Cue(kit.Clip(SlashFinish), .78f)); break;
                case ArenaSimulation.DodgeAction: cues.Add(new Cue(kit.Clip(Dash), 1, .8f)); break;
            }
        }

        bool EnemyHurt(MatchState state, int self)
        {
            var players = state.players;
            // Another fighter may deal damage in the same tick as a sword strikes only the core.
            if (state.coreHitThisTick)
                return players[self].comboContactMask != 0 || players[self].smashContactAction != 0;
            for (int j = 0; j < players.Length; j++)
                if (j != self && players[j].damage > last[j].damage) return true;
            return false;
        }

        static Snapshot[] Capture(Fighter[] players, Snapshot[] into)
        {
            if (into == null || into.Length != players.Length) into = new Snapshot[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                into[i] = new Snapshot
                {
                    job = p.job, action = p.action, comboStep = p.comboStep, ultimateHits = p.ultimateHits,
                    actionHit = p.actionHit, rolling = p.rollAge >= 0, connected = p.ultimateConnected, diving = p.diving,
                    actionAge = p.actionAge, damage = p.damage
                };
            }
            return into;
        }
    }
}
