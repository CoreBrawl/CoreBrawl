using System.Collections.Generic;

namespace CoreBrawl
{
    // Turns fighters' synced state into sound cues, so every LAN client hears the same moves.
    // Kain and Vesper share the combo, smash, dash and air-jump flow; each has its own sound kit.
    public sealed class FighterSfx
    {
        public const int MaxVariants = 4;
        public const string Slash1 = "Slash1", Slash2 = "Slash2", SlashFinish = "SlashFinish", Hit = "Hit", SmashHit = "SmashHit";
        public const string Dash = "Dash", Roll = "Roll", UltimateFinish = "UltimateFinish", Draw = "Draw";

        public sealed class Kit
        {
            public readonly int job, ultimateAction;
            public readonly string folder, prefix, ultimateStart, ultimateCut;
            public readonly float finishAt, swingVolume, hitRise;

            /// <param name="swingVolume">Volume of the first three combo swings.</param>
            /// <param name="hitRise">Pitch added to the combo hit per step; 0 keeps every hit equally heavy.</param>
            public Kit(int job, int ultimateAction, string folder, string prefix, string ultimateStart, string ultimateCut, float finishAt,
                float swingVolume = .8f, float hitRise = .05f)
            {
                this.job = job; this.ultimateAction = ultimateAction; this.folder = folder; this.prefix = prefix;
                this.ultimateStart = ultimateStart; this.ultimateCut = ultimateCut; this.finishAt = finishAt;
                this.swingVolume = swingVolume; this.hitRise = hitRise;
            }

            /// <summary>Resources path of one of this fighter's sounds, e.g. "Vesper/Audio/SFX_Vesper_Hit".</summary>
            public string Clip(string name) => folder + "SFX_" + prefix + "_" + name;
            public string[] Clips => new[] { Slash1, Slash2, SlashFinish, Hit, SmashHit, Dash, Roll, ultimateStart, ultimateCut, UltimateFinish, Draw };
        }

        // Kain's ultimate releases its target at 2.4 s; Vesper's Eclipse Break finishes at EclipseFinish.
        // Kain's basic combo stays as weighty as his smashes: full-volume swings and no rising pitch.
        public static readonly Kit Kain = new Kit(0, ArenaSimulation.UltimateAction, "KainCombat/Audio/", "Kain", "UltimateStart", "UltimateCut", 2.4f,
            1, 0);
        public static readonly Kit Vesper = new Kit(ArenaSimulation.VesperJob, ArenaSimulation.CrossSealAction, "Vesper/Audio/", "Vesper",
            "Throw", "BarrageCut", ArenaSimulation.EclipseFinish);
        public static readonly Kit[] Kits = { Kain, Vesper };

        public static Kit KitFor(int job)
        {
            foreach (var kit in Kits) if (kit.job == job) return kit;
            return null;
        }

        [System.Serializable]
        public struct Cue
        {
            public string clip;
            public float pitch, volume;
            public Cue(string clip, float pitch = 1, float volume = 1) { this.clip = clip; this.pitch = pitch; this.volume = volume; }
        }

        struct Snapshot
        {
            public int job, action, comboStep, ultimateHits;
            public bool actionHit, rolling, connected;
            public float actionAge, damage;
        }

        Snapshot[] last;

        // Each LAN update deserializes a new MatchState. Only a new match resets the comparison.
        public void Reset(MatchState state) => last = Capture(state.players, last);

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
                    p.action == ArenaSimulation.SlashAction && p.comboStep != was.comboStep);
                if (started) StartCue(kit, p, cues);
                if (p.rollAge >= 0 && !was.rolling) cues.Add(new Cue(kit.Clip(Roll), 1, .75f));

                bool melee = p.action == ArenaSimulation.SlashAction || p.action == ArenaSimulation.RushAction ||
                    p.action == ArenaSimulation.UpSmashAction || p.action == ArenaSimulation.DownSmashAction;
                if (melee && p.actionHit && (!was.actionHit || started) && EnemyHurt(players, i))
                {
                    bool heavy = p.action != ArenaSimulation.SlashAction || p.comboStep == 4;
                    cues.Add(heavy ? new Cue(kit.Clip(SmashHit), p.action == ArenaSimulation.DownSmashAction ? .88f : 1)
                        : new Cue(kit.Clip(Hit), 1 + kit.hitRise * p.comboStep));
                    hit = true;
                }

                if (p.action != kit.ultimateAction) continue;
                if (p.ultimateConnected && !was.connected) { cues.Add(new Cue(kit.Clip(Hit), .82f)); hit = true; }
                if (p.ultimateHits > was.ultimateHits) { cues.Add(new Cue(kit.Clip(kit.ultimateCut), .9f + .045f * p.ultimateHits, .9f)); hit = true; }
                if (p.ultimateConnected && was.action == kit.ultimateAction && was.actionAge < kit.finishAt && p.actionAge >= kit.finishAt)
                { cues.Add(new Cue(kit.Clip(UltimateFinish))); hit = true; }
            }
            last = Capture(players, last);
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
                    break;
                case ArenaSimulation.RushAction: cues.Add(new Cue(kit.Clip(SlashFinish), .86f)); break;
                case ArenaSimulation.UpSmashAction: cues.Add(new Cue(kit.Clip(SlashFinish), 1.04f)); break;
                case ArenaSimulation.DownSmashAction: cues.Add(new Cue(kit.Clip(SlashFinish), .78f)); break;
                case ArenaSimulation.DodgeAction: cues.Add(new Cue(kit.Clip(Dash), 1, .8f)); break;
            }
        }

        bool EnemyHurt(Fighter[] players, int self)
        {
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
                    actionHit = p.actionHit, rolling = p.rollAge >= 0, connected = p.ultimateConnected,
                    actionAge = p.actionAge, damage = p.damage
                };
            }
            return into;
        }
    }
}
