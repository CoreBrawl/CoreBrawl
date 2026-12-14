using System.IO;
using UnityEditor;

// Consolidates all Temp/*request editor file watchers into one 0.5 s poll.
[InitializeOnLoad]
public static class CoreBrawlRequestWatcher
{
    const double PollInterval = 0.5;
    static double nextCheck;

    static CoreBrawlRequestWatcher() { EditorApplication.update += Poll; }

    static void Poll()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < nextCheck) return;
        nextCheck = now + PollInterval;

        if (EditorApplication.isPlaying)
        {
            if (File.Exists("Temp/KainCombat.preview-request"))
                KainCombatIntegrationChecks.PollPreview();
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Directory.Exists("Temp")) return;

        foreach (string path in Directory.GetFiles("Temp", "*request"))
        {
            switch (Path.GetFileName(path))
            {
                case "BattleHud.request": BattleHudSetup.Poll(); break;
                case "CoreBrawl.build-request": CoreBrawlBuild.Poll(); break;
                case "CoreBrawl.network-setup-request": CoreBrawlNetworkSetup.Poll(); break;
                case "KainCombat.request": KainCombatIntegrationChecks.Poll(); break;
                case "KainComboFX.request": KainComboFxSetup.Poll(); break;
                case "LanGame.request": LanGameIntegrationSetup.Poll(); break;
                case "OwnerMovement.request": OwnerMovementChecks.Poll(); break;
                case "CharacterSelect.setup-request": TrainingCharacterSelectSetup.Poll(); break;
                case "Core.request": UltimateCoreChecks.Poll(); break;
                case "Warrior.check-request": WarriorTrainingChecks.Poll(); break;
            }
        }
    }
}
