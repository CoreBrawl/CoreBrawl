using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CoreBrawlJoinDialogChecks
{
    [MenuItem("Core Brawl/Run Join Dialog Checks")]
    public static void Check()
    {
        if (!EditorApplication.isPlaying) throw new Exception("Run in Play mode.");
        UnityEngine.Object.FindFirstObjectByType<TitleScreen>().ShowModeSelection();
        var mode = UnityEngine.Object.FindFirstObjectByType<ModeSelectionScreen>();
        mode.SelectMultiplayer();
        mode.CloseJoinDialog();
        mode.JoinRoom();
        var dialog = mode.lanPage.GetComponentInChildren<LanJoinDialog>();
        var input = dialog.GetComponentInChildren<InputField>();
        var message = dialog.transform.Find("Panel_Paper/Text_Message").GetComponent<Text>();
        if (dialog.GetComponentsInChildren<Button>().Length != 3) throw new Exception("Dialog buttons missing.");
        input.text = "256.1.1.1";
        dialog.Submit();
        if (!message.text.StartsWith("Enter a valid")) throw new Exception("Invalid IP accepted.");
        input.text = "192.168.0.10";
        dialog.Submit();
        if (message.text.Length == 0 || message.text.StartsWith("Enter a valid")) throw new Exception("Valid IP rejected.");
        foreach (var control in mode.lanPage.GetComponentsInChildren<Selectable>())
            if (!control.transform.IsChildOf(dialog.transform) && control.interactable)
                throw new Exception("Background control still enabled.");
        dialog.Close();
        foreach (var control in mode.lanPage.GetComponentsInChildren<Selectable>())
            if (!control.interactable) throw new Exception("Background control not restored.");
        input.text = "";
        mode.JoinRoom();
        if (message.text.Length != 0) throw new Exception("Old validation message retained.");
        Debug.Log("Join dialog checks passed: creation, IPv4 feedback, background input blocking, close and reopen.");
    }
}
