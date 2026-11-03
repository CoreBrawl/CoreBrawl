using System;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CoreBrawlModeSetup;

public static class CoreBrawlLanSetup
{
    [MenuItem("Core Brawl/Connect LAN Page")]
    public static void Connect()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/Title.unity")
            throw new InvalidOperationException("Open Title.unity in edit mode first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ModeSelectionScreen>();
        if (mode == null || mode.lanPage != null)
            throw new InvalidOperationException("Mode screen missing or LAN page already connected.");
        foreach (var name in new[] { "LAN_Host_Art", "LAN_Join_Art" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/UI/LAN/" + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var panel = Rect("LAN Connection", mode.transform, Vector2.zero, new Vector2(1920, 1080));
        mode.lanPage = panel.gameObject;
        Picture("Small Logo", panel, "Assets/UI/Title/Title_Logo.png", new Vector2(-730, 443), new Vector2(340, 192));
        Label("Heading", panel, "LAN 멀티 플레이", new Vector2(0, 422), new Vector2(900, 90), 54);
        Label("Subtitle", panel, "방을 만들거나 친구의 게임에 참가하세요", new Vector2(0, 352), new Vector2(1000, 50), 22).color = new Color(.6f, .85f, .88f);
        Card(panel, -400, "Host Card", "Assets/UI/LAN/LAN_Host_Art.png", "HOST ROOM", "방 만들기", "새로운 방을 만들고 친구들을 초대하세요", mode.CreateRoom);
        Card(panel, 400, "Join Card", "Assets/UI/LAN/LAN_Join_Art.png", "JOIN GAME", "게임 참가", "같은 LAN에서 친구의 방에 참가하세요", mode.JoinRoom);
        var back = Button("Back to Modes", panel, new Vector2(-760, -440), new Vector2(310, 100), mode.ReturnToModes);
        var art = Picture("Button Art", back, "Assets/UI/ModeSelect/Mode_Button.png", Vector2.zero, new Vector2(310, 103));
        Label("Label", back, "‹  뒤로가기", Vector2.zero, new Vector2(270, 70), 26);
        Hover(back, art);
        mode.joinDialogButtonSprite = art.sprite;
        mode.lanStatus = Label("Status", panel, "같은 로컬 네트워크에서 함께 플레이하세요", new Vector2(220, -440), new Vector2(1100, 65), 23);
        mode.lanStatus.color = new Color(.65f, .88f, .9f);
        panel.gameObject.SetActive(false);
        EditorUtility.SetDirty(mode);
        CheckNavigation();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("LAN page connected and saved.");
    }

    [MenuItem("Core Brawl/Run LAN Checks")]
    public static void CheckNavigation()
    {
        var mode = UnityEngine.Object.FindFirstObjectByType<ModeSelectionScreen>();
        if (mode == null || mode.lanPage == null || mode.lanStatus == null)
            throw new Exception("LAN references missing.");
        bool wasVisible = mode.IsLanVisible;
        string previousStatus = mode.lanStatus.text;
        try
        {
            mode.SelectMultiplayer();
            foreach (Transform child in mode.transform)
                if (child.gameObject.activeSelf != (child.gameObject == mode.lanPage))
                    throw new Exception("LAN navigation did not hide the mode menu.");
            mode.CreateRoom();
            if (!mode.lanStatus.text.StartsWith("CREATE ROOM")) throw new Exception("Host feedback missing.");
            foreach (var valid in new[] { "192.168.0.10", "127.0.0.1", " 10.0.0.1 " })
                if (!LanJoinDialog.IsValidAddress(valid)) throw new Exception("Valid IPv4 rejected: " + valid);
            foreach (var invalid in new[] { "", "127.1", "256.1.1.1", "1.2.3.-1", "1..2.3", "host.local", "1.2.3.4:7777" })
                if (LanJoinDialog.IsValidAddress(invalid)) throw new Exception("Invalid IPv4 accepted: " + invalid);
            mode.ReturnToModes();
            foreach (Transform child in mode.transform)
                if (child.gameObject.activeSelf == (child.gameObject == mode.lanPage))
                    throw new Exception("Back navigation did not restore the mode menu.");
            RunChecks();
            Debug.Log("LAN checks passed: forward/back navigation, IPv4 validation, click and hover bindings.");
        }
        finally
        {
            if (wasVisible) mode.SelectMultiplayer();
            else mode.ReturnToModes();
            mode.lanStatus.text = previousStatus;
        }
    }
}
