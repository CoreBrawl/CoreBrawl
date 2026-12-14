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
        if (mode.lanStatus.gameObject.activeSelf || mode.lanStatus.text.Length != 0)
            throw new Exception("Idle LAN status should be hidden.");
        mode.JoinRoom();
        var dialog = mode.lanPage.GetComponentInChildren<LanJoinDialog>();
        var input = dialog.GetComponentInChildren<InputField>();
        var message = dialog.transform.Find("Panel_Paper/Text_Message").GetComponent<Text>();
        if (dialog.GetComponentsInChildren<Button>().Length != 3) throw new Exception("Dialog buttons missing.");
        input.text = "256.1.1.1";
        dialog.Submit();
        string validationError = message.text;
        if (!validationError.Contains("IPv4")) throw new Exception("Invalid IP feedback missing.");
        input.text = "127.0.0.1";
        dialog.Submit();
        if (message.text.Length == 0 || message.text == validationError) throw new Exception("Valid IP rejected.");
        if (mode.lanStatus.gameObject.activeSelf) throw new Exception("Dialog feedback duplicated on the LAN page.");
        foreach (var control in mode.lanPage.GetComponentsInChildren<Selectable>())
            if (!control.transform.IsChildOf(dialog.transform) && control.interactable)
                throw new Exception("Background control still enabled.");
        dialog.Close();
        foreach (var control in mode.lanPage.GetComponentsInChildren<Selectable>())
            if (!control.interactable) throw new Exception("Background control not restored.");
        input.text = "";
        mode.JoinRoom();
        if (message.text.Length != 0 || mode.lanStatus.gameObject.activeSelf)
            throw new Exception("Old message retained after reopening.");
        Debug.Log("Join dialog checks passed: creation, IPv4 feedback, background input blocking, close and reopen.");
    }
}
