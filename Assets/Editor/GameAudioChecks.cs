using System;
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

    public static void RunChecks()
    {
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
            && UiSounds.Classify("Button_JoinGame") == UiSound.Confirm && UiSounds.Classify("Rematch") == UiSound.Confirm,
            "start, create, join and rematch confirm");
        Check(UiSounds.Classify("Button_Back") == UiSound.Back && UiSounds.Classify("Button_BackToModes") == UiSound.Back
            && UiSounds.Classify("ESC    BACK") == UiSound.Back && UiSounds.Classify("Return") == UiSound.Back,
            "back buttons");
        Check(UiSounds.Classify("Button_Vesper") == UiSound.Click && UiSounds.Classify("Button_Training") == UiSound.Click
            && UiSounds.Classify("R  초기화") == UiSound.Click, "plain buttons click");
        Debug.Log("Core Brawl: game audio checks passed.");
    }
}
