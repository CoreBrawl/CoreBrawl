using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool victoryLab;
        int victoryLabPreview;

        void ResetVictoryLab()
        {
            SelectedJob = ArenaSimulation.VesperJob;
            InArena = true;
            ResetTraining();
            var state = Simulation.state;
            state.phase = 2;
            state.time = 10;
            state.players[0].ultimate = false;
            state.players[0].stocks = state.players[1].stocks = 1;
            // Keep two eliminated fighters for the third and fourth place portraits.
            state.players = new[]
            {
                state.players[0], state.players[1],
                new Fighter { job = ArenaSimulation.VesperJob, stocks = 0, placement = 3 },
                new Fighter { job = ArenaSimulation.VesperJob, stocks = 0, placement = 4 }
            };
        }

        void ReplayVictoryLab() => PlayVictoryLab(victoryLabPreview);

        void PlayVictoryLab(int preview)
        {
            if (!victoryLab) return;
            if (Simulation.state.phase == 3) ResetVictoryLab();
            victoryLabPreview = preview;
            var players = Simulation.state.players;
            // Orin shares P1 with Vesper. Show all three Orin portraits in this preview.
            if (preview == 2)
                foreach (var player in players) player.job = ArenaSimulation.OrinJob;

            // Cross the real blast boundary so the simulation decides the winner and rankings.
            int loser = preview == 1 ? 0 : 1;
            players[loser].y = -8;
            Simulation.Tick(Time.fixedDeltaTime, default, default);
        }

        void UpdateVictoryLab()
        {
            if (!InArena) ResetVictoryLab();
            var state = Simulation.state;
            if (state.phase == 3)
            {
                Simulation.Tick(Time.unscaledDeltaTime, default, default);
                UpdateVictory();
            }
            else state.time += Time.unscaledDeltaTime;

            var keys = Keyboard.current;
            if (keys == null || !Application.isFocused) return;
            if (keys.escapeKey.wasPressedThisFrame) ResetVictoryLab();
            else if (keys.rKey.wasPressedThisFrame && state.phase == 3) ReplayVictoryLab();
            else if (keys.digit1Key.wasPressedThisFrame) PlayVictoryLab(0);
            else if (keys.digit2Key.wasPressedThisFrame) PlayVictoryLab(1);
            else if (keys.digit3Key.wasPressedThisFrame) PlayVictoryLab(2);
        }

        void DrawVictoryLabButtons()
        {
            Box(236,40,808,110,ink);
            Text("VICTORY PREVIEW",258,53,460,17,paper,true);
            if (Button("1    VESPER WINS",256,85,248,48,true)) PlayVictoryLab(0);
            Box(514,83,252,52,paper);
            if (Button("2    KAIN WINS",516,85,248,48)) PlayVictoryLab(1);
            Box(774,83,252,52,paper);
            if (Button("3    ORIN WINS",776,85,248,48)) PlayVictoryLab(2);
        }
    }
}
