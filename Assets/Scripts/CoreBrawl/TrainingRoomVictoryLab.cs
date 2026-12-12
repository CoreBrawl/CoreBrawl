using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [SerializeField] bool victoryLab;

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
            // Two eliminated Vespers keep the 3rd and 4th place artwork visible.
            state.players = new[]
            {
                state.players[0], state.players[1],
                new Fighter { job = ArenaSimulation.VesperJob, stocks = 0, placement = 3 },
                new Fighter { job = ArenaSimulation.VesperJob, stocks = 0, placement = 4 }
            };
        }

        void PlayVictoryLab(int winner)
        {
            if (!victoryLab) return;
            if (Simulation.state.phase == 3) ResetVictoryLab();
            // Cross the real blast boundary so the simulation decides the winner and rankings.
            Simulation.state.players[1-winner].y = -8;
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
            else if (keys.rKey.wasPressedThisFrame && state.phase == 3) PlayVictoryLab(state.winner);
            else if (keys.digit1Key.wasPressedThisFrame) PlayVictoryLab(0);
            else if (keys.digit2Key.wasPressedThisFrame) PlayVictoryLab(1);
        }

        void DrawVictoryLabButtons()
        {
            Box(366,40,548,110,ink);
            Text("VICTORY PREVIEW",388,53,460,17,paper,true);
            if (Button("1    VESPER WINS",386,85,248,48,true)) PlayVictoryLab(0);
            Box(644,83,252,52,paper);
            if (Button("2    KAIN WINS",646,85,248,48)) PlayVictoryLab(1);
        }
    }
}
