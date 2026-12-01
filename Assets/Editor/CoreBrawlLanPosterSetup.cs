using System;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static CoreBrawlModeSetup;

public static class CoreBrawlLanPosterSetup
{
    const string assetRoot = "Assets/UI/LanPoster/";

    [MenuItem("Core Brawl/Apply Poster LAN Page")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/Title.unity")
            throw new InvalidOperationException("Open Title.unity in edit mode first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ModeSelectionScreen>();
        if (mode == null || mode.lanPage == null) throw new Exception("LAN page missing.");
        foreach (var name in new[] { "Image_LanBackground", "Image_LanTitle", "Image_CreateRoom", "Image_JoinGame", "Image_Back" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetRoot + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = name != "Image_LanBackground";
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        Undo.RegisterFullObjectHierarchyUndo(mode.gameObject, "Apply poster LAN page");
        var panel = mode.lanPage.transform;
        for (int i = panel.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(panel.GetChild(i).gameObject);
        panel.name = "Panel_LanConnection";
        var background = Picture("Image_LanBackground", panel, assetRoot + "Image_LanBackground.png", Vector2.zero, new Vector2(1920, 1080));
        var fit = background.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1672f / 941;
        Picture("Image_LanTitle", panel, assetRoot + "Image_LanTitle.png", new Vector2(-40, 345), new Vector2(1280, 425));
        Card(panel, "Button_CreateRoom", "Image_CreateRoom", new Vector2(-230, 0), new Vector2(1410, 455), mode.CreateRoom);
        Card(panel, "Button_JoinGame", "Image_JoinGame", new Vector2(275, -325), new Vector2(1300, 385), mode.JoinRoom);
        Card(panel, "Button_BackToModes", "Image_Back", new Vector2(-745, -450), new Vector2(320, 106), mode.ReturnToModes);
        mode.lanStatus = Label("Text_LanStatus", panel, "같은 로컬 네트워크에서 함께 플레이하세요", new Vector2(-550, -299), new Vector2(550, 160), 30);
        mode.lanStatus.gameObject.SetActive(false);
        mode.lanStatus.color = new Color(.06f, .05f, .04f);
        mode.lanStatus.alignment = TextAnchor.MiddleLeft;
        mode.lanStatus.fontStyle = FontStyle.Bold;
        mode.lanStatus.resizeTextForBestFit = true;
        mode.lanStatus.resizeTextMinSize = 20;
        mode.lanStatus.resizeTextMaxSize = 30;
        mode.joinDialogButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ModeSelect/Mode_Button.png");
        mode.ReturnToModes();
        EditorUtility.SetDirty(mode);
        CoreBrawlLanSetup.CheckNavigation();
        if (mode.joinDialogButtonSprite == null) throw new Exception("IP dialog button sprite missing.");
        foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            if (!button.GetComponent<MenuHoverEffect>().posterStyle) throw new Exception("Poster hover missing.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Poster LAN page saved; navigation, dialog sprite and hover checks passed.");
    }

    static void Card(Transform parent, string name, string asset, Vector2 position, Vector2 size, UnityAction action)
    {
        var button = Button(name, parent, position, size, action);
        button.GetComponent<Image>().color = Color.clear;
        var art = Picture(asset, button, assetRoot + asset + ".png", Vector2.zero, size);
        Hover(button, art);
        button.GetComponent<MenuHoverEffect>().posterStyle = true;
    }
}
