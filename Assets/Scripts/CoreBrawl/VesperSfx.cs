using System.Collections.Generic;

namespace CoreBrawl
{
    // Turns Vesper's synced fighter state into sound cues, so every LAN client hears the same moves.
    public sealed class VesperSfx
    {
        public const string Folder = "Vesper/Audio/";
        public const int MaxVariants = 4;
        public const string Slash1 = "SFX_Vesper_Slash1", Slash2 = "SFX_Vesper_Slash2", SlashFinish = "SFX_Vesper_SlashFinish";
        public const string Hit = "SFX_Vesper_Hit", SmashHit = "SFX_Vesper_SmashHit", Dash = "SFX_Vesper_Dash", Roll = "SFX_Vesper_Roll";
        public const string Throw = "SFX_Vesper_Throw", BarrageCut = "SFX_Vesper_BarrageCut", UltimateFinish = "SFX_Vesper_UltimateFinish";
        public const string Draw = "SFX_Vesper_Draw";
        public static readonly string[] Clips = { Slash1, Slash2, SlashFinish, Hit, SmashHit, Dash, Roll, Throw, BarrageCut, UltimateFinish, Draw };

        public readonly struct Cue
        {
            public readonly string clip;
            public readonly float pitch, volume;
            public Cue(string clip, float pitch = 1, float volume = 1) { this.clip = clip; this.pitch = pitch; this.volume = volume; }
        }

        struct Snapshot
        {
            public int job, action, comboStep, ultimateHits;
            public bool actionHit, rolling, connected;
            public float actionAge, damage;
        }

        MatchState lastState;
        Snapshot[] last;

        /// <summary>Adds cues for what changed since the previous call; true when a Vesper hit sound replaced the generic impact.</summary>
        public bool Observe(MatchState state, List<Cue> cues)
        {
            var players = state.players;
            if (state != lastState || last == null || last.Length != players.Length)
            {
                lastState = state;
                last = Capture(players, last);
                return false;
            }
            bool hit = false;
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                var was = last[i];
                if (p.job != ArenaSimulation.VesperJob || was.job != ArenaSimulation.VesperJob) continue;
                bool started = p.action != 0 && (p.action != was.action ||
                    p.action == ArenaSimulation.SlashAction && p.comboStep != was.comboStep);
                if (started) StartCue(p, cues);
                if (p.rollAge >= 0 && !was.rolling) cues.Add(new Cue(Roll, 1, .75f));

                bool melee = p.action == ArenaSimulation.SlashAction || p.action == ArenaSimulation.RushAction ||
                    p.action == ArenaSimulation.UpSmashAction || p.action == ArenaSimulation.DownSmashAction;
                if (melee && p.actionHit && (!was.actionHit || started) && EnemyHurt(players, i))
                {
                    bool heavy = p.action != ArenaSimulation.SlashAction || p.comboStep == 4;
                    cues.Add(heavy ? new Cue(SmashHit, p.action == ArenaSimulation.DownSmashAction ? .88f : 1) : new Cue(Hit, 1 + .05f * p.comboStep));
                    hit = true;
                }

                if (p.action != ArenaSimulation.CrossSealAction) continue;
                if (p.ultimateConnected && !was.connected) { cues.Add(new Cue(Hit, .82f)); hit = true; }
                if (p.ultimateHits > was.ultimateHits) { cues.Add(new Cue(BarrageCut, .9f + .045f * p.ultimateHits, .9f)); hit = true; }
                if (p.ultimateConnected && was.action == ArenaSimulation.CrossSealAction &&
                    was.actionAge < ArenaSimulation.EclipseFinish && p.actionAge >= ArenaSimulation.EclipseFinish)
                { cues.Add(new Cue(UltimateFinish)); hit = true; }
            }
            last = Capture(players, last);
            return hit;
        }

        static void StartCue(Fighter p, List<Cue> cues)
        {
            switch (p.action)
            {
                case ArenaSimulation.SlashAction:
                    cues.Add(p.comboStep == 4 ? new Cue(SlashFinish) :
                        new Cue(p.comboStep == 2 ? Slash2 : Slash1, p.comboStep == 3 ? 1.08f : 1, .8f));
                    break;
                case ArenaSimulation.RushAction: cues.Add(new Cue(SlashFinish, .86f)); break;
                case ArenaSimulation.UpSmashAction: cues.Add(new Cue(SlashFinish, 1.04f)); break;
                case ArenaSimulation.DownSmashAction: cues.Add(new Cue(SlashFinish, .78f)); break;
                case ArenaSimulation.DodgeAction: cues.Add(new Cue(Dash, 1, .8f)); break;
                case ArenaSimulation.CrossSealAction: cues.Add(new Cue(Throw)); break;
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
