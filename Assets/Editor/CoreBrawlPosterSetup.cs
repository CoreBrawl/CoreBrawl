using System;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static CoreBrawlModeSetup;

public static class CoreBrawlPosterSetup
{
    const string assetRoot = "Assets/UI/ModeSelectPoster/";

    [MenuItem("Core Brawl/Apply Poster Mode Menu")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/Title.unity")
            throw new InvalidOperationException("Open Title.unity in edit mode first.");
        var title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
        var mode = title.modeSelection.GetComponent<ModeSelectionScreen>();
        foreach (var name in new[] { "Image_ModeBackground", "Image_TrainingOption", "Image_LanOption", "Image_HoverBrush", "Image_MenuArrow" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetRoot + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = name != "Image_ModeBackground";
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/UI/Title/PaperTear.shader");
        if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception("Paper tear shader failed to compile.");
        Undo.RegisterFullObjectHierarchyUndo(title.gameObject, "Apply poster mode menu");
        for (int i = mode.transform.childCount-1; i >= 0; --i)
        {
            var child = mode.transform.GetChild(i).gameObject;
            if (child != mode.lanPage) UnityEngine.Object.DestroyImmediate(child);
        }
        mode.name = "Panel_ModeSelection";
        var background = Picture("Image_ModeBackground", mode.transform, assetRoot + "Image_ModeBackground.png", Vector2.zero, new Vector2(1920,1080));
        background.transform.SetAsFirstSibling();
        var fit = background.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1672f/941;
        Option(mode.transform, -520, "Button_Training", "Image_TrainingOption", mode.SelectTraining);
        Option(mode.transform, 440, "Button_Multiplayer", "Image_LanOption", mode.SelectMultiplayer);
        var back = Button("Button_Back", mode.transform, new Vector2(-770,-460), new Vector2(280,85), title.ReturnToTitle);
        var brush = Picture("Image_BackHighlight", back, assetRoot+"Image_HoverBrush.png", new Vector2(0,0), new Vector2(290,110));
        var highlight = brush.gameObject.AddComponent<CanvasGroup>();
        highlight.alpha = 0;
        var arrow = Picture("Image_BackArrow", back, assetRoot+"Image_MenuArrow.png", new Vector2(-90,0), new Vector2(115,75));
        var label = Label("Text_Back", back, "BACK", new Vector2(35,0), new Vector2(160,60), 30);
        label.color = new Color(.04f,.035f,.025f);
        label.fontStyle = FontStyle.Bold;
        Hover(back, arrow);
        back.GetComponent<MenuHoverEffect>().posterHighlight = highlight;
        mode.status = Label("Text_Status", mode.transform, "CHOOSE YOUR FIGHT.", new Vector2(100,-460), new Vector2(1150,60), 22);
        mode.status.color = new Color(.08f,.07f,.05f);
        mode.status.alignment = TextAnchor.MiddleLeft;
        mode.lanPage.transform.SetAsLastSibling();
        mode.ReturnToModes();
        var serialized = new SerializedObject(title);
        serialized.FindProperty("paperTearShader").objectReferenceValue = shader;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        title.modeSelection.alpha = 0;
        title.modeSelection.interactable = title.modeSelection.blocksRaycasts = false;
        EditorUtility.SetDirty(mode);
        EditorSceneManager.MarkSceneDirty(scene);
        Check();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Poster mode menu and diagonal paper tear saved to Title.unity.");
    }

    static void Option(Transform parent, float x, string name, string asset, UnityEngine.Events.UnityAction action)
    {
        var card = Button(name, parent, new Vector2(x,25), new Vector2(830,830), action);
        card.GetComponent<Image>().color = Color.clear;
        var brush = Picture("Image_HoverBrush", card, assetRoot+"Image_HoverBrush.png", new Vector2(0,235), new Vector2(860,360));
        var highlight = brush.gameObject.AddComponent<CanvasGroup>();
        highlight.alpha = 0;
        var art = Picture(asset, card, assetRoot+asset+".png", Vector2.zero, new Vector2(900,900));
        Hover(card, art);
        card.GetComponent<MenuHoverEffect>().posterHighlight = highlight;
    }

    [MenuItem("Core Brawl/Run Poster Checks")]
    public static void Check()
    {
        RunChecks();
        var title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
        var mode = title.modeSelection.GetComponent<ModeSelectionScreen>();
        if (mode.transform.Find("Image_ModeBackground") == null) throw new Exception("Poster backdrop missing.");
        foreach (var name in new[] { "Button_Training", "Button_Multiplayer", "Button_Back" })
        {
            var hover = mode.transform.Find(name).GetComponent<MenuHoverEffect>();
            if (hover.posterHighlight == null) throw new Exception("Poster hover missing: " + name);
        }
        var serialized = new SerializedObject(title);
        var shader = serialized.FindProperty("paperTearShader").objectReferenceValue as Shader;
        if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new Exception("Invalid tear shader.");
        CheckShader(shader);
        CoreBrawlLanSetup.CheckNavigation();
        Debug.Log("Poster checks passed: menu bindings, hover, navigation and GPU tear start/middle/end alpha.");
    }

    static void CheckShader(Shader shader)
    {
        var material = new Material(shader);
        var target = RenderTexture.GetTemporary(128,72,0,RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(128,72,TextureFormat.RGBA32,false);
        var previous = RenderTexture.active;
        try
        {
            foreach (var progress in new[] { 0f,.45f,1f })
            {
                RenderTexture.active = target;
                GL.Clear(true,true,Color.clear);
                material.SetFloat("_Progress",progress);
                Graphics.Blit(Texture2D.whiteTexture,target,material);
                pixels.ReadPixels(new Rect(0,0,128,72),0,0);
                pixels.Apply();
                int visible = 0;
                foreach (var color in pixels.GetPixels32()) if (color.a > 127) visible++;
                if (progress == 0 && visible != 128*72 || progress == 1 && visible != 0
                    || progress == .45f && (visible == 0 || visible == 128*72))
                    throw new Exception("Unexpected tear coverage at " + progress + ": " + visible);
            }
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(material);
        }
    }
}
