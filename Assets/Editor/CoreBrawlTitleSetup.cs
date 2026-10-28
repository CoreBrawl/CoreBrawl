using System;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CoreBrawlTitleSetup
{
    const string ScenePath = "Assets/Scenes/Title.unity";

    [MenuItem("Core Brawl/Create Title Screen")]
    public static void Create()
    {
        if (EditorApplication.isPlaying) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open Assets/Scenes/Title.unity before creating the title UI.");
        if (GameObject.Find("Title Canvas") != null)
            throw new InvalidOperationException("Title Canvas already exists; edit it in the Inspector.");

        RunChecks();
        foreach (string name in new[] { "Title_Background", "Title_Logo", "Title_Core" })
        {
            string path = "Assets/UI/Title/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = name != "Title_Background";
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var root = new GameObject("Title Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var background = Picture("Background", root.transform, "Title_Background", Vector2.zero, new Vector2(1920, 1080));
        Stretch(background.rectTransform);
        background.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        background.GetComponent<AspectRatioFitter>().aspectRatio = 1672f / 941;

        var core = Picture("Floating Core", root.transform, "Title_Core", new Vector2(0, 280), new Vector2(430, 430));
        var logo = Picture("Core Brawl Logo", root.transform, "Title_Logo", new Vector2(0, -10), new Vector2(1120, 631));
        var prompt = new GameObject("Press Any Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(CanvasGroup));
        prompt.transform.SetParent(root.transform, false);
        var promptRect = (RectTransform)prompt.transform;
        promptRect.anchoredPosition = new Vector2(0, -440);
        promptRect.sizeDelta = new Vector2(1100, 70);
        var text = prompt.GetComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/NanumGothic-Regular.ttf");
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.82f, 1, 1);
        text.text = "아무 버튼이나 눌러 시작하세요";
        text.raycastTarget = false;
        var shadow = prompt.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, .08f, .12f, .9f);
        shadow.effectDistance = new Vector2(0, -2);

        var fade = new GameObject("Intro Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fade.transform.SetParent(root.transform, false);
        Stretch((RectTransform)fade.transform);
        fade.GetComponent<Image>().color = Color.clear;
        fade.GetComponent<Image>().raycastTarget = false;

        var controller = root.AddComponent<TitleScreen>();
        controller.core = core.gameObject.AddComponent<CanvasGroup>();
        controller.logo = logo.gameObject.AddComponent<CanvasGroup>();
        controller.prompt = prompt.GetComponent<CanvasGroup>();
        controller.promptText = text;
        controller.fade = fade.GetComponent<Image>();

        // Remove only the placeholder Canvas created for this new title scene.
        var placeholder = GameObject.Find("Canvas");
        if (placeholder != null) UnityEngine.Object.DestroyImmediate(placeholder);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        Debug.Log("Title screen saved. Press Play to preview; prototype scene is unchanged.");
    }

    static Image Picture(string name, Transform parent, string asset, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Title/" + asset + ".png");
        if (image.sprite == null) throw new InvalidOperationException("Missing sprite: " + asset);
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    [MenuItem("Core Brawl/Run Title Checks")]
    public static void RunChecks()
    {
        if (TitleScreen.Reveal(-1, 0, 1) != 0 || TitleScreen.Reveal(2, 0, 1) != 1
            || Mathf.Abs(TitleScreen.Reveal(.5f, 0, 1) - .5f) > .0001f)
            throw new Exception("Title fade timing check failed.");
        Debug.Log("Title fade timing checks passed.");
    }
}
