using System;
using CoreBrawl;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class CoreBrawlModeSetup
{
    static Font Font => AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/NanumGothic-Regular.ttf");

    [MenuItem("Core Brawl/Connect Mode Selection")]
    public static void Connect()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/Title.unity")
            throw new InvalidOperationException("Open Title.unity in edit mode first.");
        var title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
        if (title == null || title.modeSelection != null) throw new InvalidOperationException("Title missing or mode screen already connected.");

        foreach (string asset in new[] { "Mode_Training_Art", "Mode_Multiplayer_Art", "Mode_Card_Frame", "Mode_Button" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/UI/ModeSelect/" + asset + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = asset == "Mode_Card_Frame" || asset == "Mode_Button";
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        if (title.GetComponent<GraphicRaycaster>() == null) title.gameObject.AddComponent<GraphicRaycaster>();
        var events = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if (events == null) events = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var legacy = events.GetComponent<StandaloneInputModule>();
        if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
        if (events.GetComponent<InputSystemUIInputModule>() == null) events.gameObject.AddComponent<InputSystemUIInputModule>();

        var panel = Rect("Mode Selection", title.transform, Vector2.zero, new Vector2(1920, 1080));
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        title.modeSelection = group;
        var mode = panel.gameObject.AddComponent<ModeSelectionScreen>();
        Picture("Small Logo", panel, "Assets/UI/Title/Title_Logo.png", new Vector2(-730, 443), new Vector2(340, 192));
        Label("Heading", panel, "모드 선택", new Vector2(0, 422), new Vector2(700, 90), 54);
        Label("Subtitle", panel, "플레이할 모드를 선택하세요", new Vector2(0, 352), new Vector2(900, 50), 22).color = new Color(.6f, .85f, .88f);

        Card(panel, -400, "Training Card", "Mode_Training_Art", "SINGLE PLAY", "훈련장", "COM과 대결하며 실력을 연습하세요", mode.SelectTraining);
        Card(panel, 400, "Multiplayer Card", "Mode_Multiplayer_Art", "MULTI PLAY", "멀티 플레이", "같은 LAN에서 친구들과 대결하세요", mode.SelectMultiplayer);
        var back = Button("Back", panel, new Vector2(-760, -440), new Vector2(310, 100), title.ReturnToTitle);
        var backArt = Picture("Button Art", back, "Assets/UI/ModeSelect/Mode_Button.png", Vector2.zero, new Vector2(310, 103));
        Label("Label", back, "‹  뒤로가기", Vector2.zero, new Vector2(270, 70), 26);
        Hover(back, backArt);
        mode.status = Label("Status", panel, "카드를 눌러 모드를 선택하세요", new Vector2(220, -440), new Vector2(1100, 65), 23);
        mode.status.color = new Color(.65f, .88f, .9f);

        // Keep the saved scene readable in edit mode; TitleScreen hides this panel at runtime until requested.
        group.alpha = 0;
        group.interactable = group.blocksRaycasts = false;
        EditorUtility.SetDirty(title);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        RunChecks();
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("Mode selection connected. Any key opens it; Back or Escape returns to title.");
    }

    internal static void Card(Transform parent, float x, string name, string art, string eyebrow, string heading, string description, UnityAction action)
    {
        var card = Button(name, parent, new Vector2(x, -10), new Vector2(730, 700), action);
        var mask = Rect("Artwork Mask", card, new Vector2(0, 123), new Vector2(654, 407));
        mask.gameObject.AddComponent<RectMask2D>();
        Picture("Illustration", mask, art.StartsWith("Assets/") ? art : "Assets/UI/ModeSelect/" + art + ".png", Vector2.zero, new Vector2(654, 436));
        var caption = Rect("Caption Panel", card, new Vector2(0, -202), new Vector2(654, 243)).gameObject.AddComponent<Image>();
        caption.color = new Color(.015f, .045f, .065f, .98f);
        caption.raycastTarget = false;
        var frame = Picture("Metal Frame", card, "Assets/UI/ModeSelect/Mode_Card_Frame.png", Vector2.zero, new Vector2(800, 866));
        frame.preserveAspect = false;
        // Frame source includes transparent padding; its inner border surrounds the 654x650 card content.
        frame.rectTransform.sizeDelta = new Vector2(800, 755);
        Label("Mode Type", card, eyebrow, new Vector2(0, -103), new Vector2(620, 40), 19).color = new Color(.3f, 1, .95f);
        Label("Mode Name", card, heading, new Vector2(0, -159), new Vector2(620, 85), 49);
        Label("Description", card, description, new Vector2(0, -224), new Vector2(610, 50), 22).color = new Color(.7f, .93f, .95f);
        Picture("Select Button Art", card, "Assets/UI/ModeSelect/Mode_Button.png", new Vector2(0, -285), new Vector2(360, 120));
        Label("Select Label", card, "선택하기   ›", new Vector2(0, -285), new Vector2(330, 65), 25);
        Hover(card, frame);
    }

    internal static RectTransform Button(string name, Transform parent, Vector2 position, Vector2 size, UnityAction action)
    {
        var rect = Rect(name, parent, position, size);
        var hit = rect.gameObject.AddComponent<Image>();
        hit.color = new Color(.01f, .025f, .04f, .02f);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return rect;
    }

    internal static void Hover(RectTransform rect, Image frame)
    {
        var glow = frame.gameObject.AddComponent<Outline>();
        glow.effectColor = Color.clear;
        glow.effectDistance = new Vector2(3, -3);
        var hover = rect.gameObject.AddComponent<MenuHoverEffect>();
        hover.border = frame;
        hover.glow = glow;
    }

    internal static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    internal static Image Picture(string name, Transform parent, string path, Vector2 position, Vector2 size)
    {
        var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (image.sprite == null) throw new InvalidOperationException("Missing sprite: " + path);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    internal static Text Label(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
    {
        var text = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
        text.font = Font;
        text.fontSize = fontSize;
        text.text = value;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.92f, .97f, 1);
        text.raycastTarget = false;
        return text;
    }

    [MenuItem("Core Brawl/Run Menu Checks")]
    public static void RunChecks()
    {
        var title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
        if (title == null || title.modeSelection == null || title.GetComponent<GraphicRaycaster>() == null)
            throw new Exception("Title/mode screen connection or raycaster missing.");
        var buttons = Array.FindAll(title.modeSelection.GetComponentsInChildren<UnityEngine.UI.Button>(true),
            button => button.GetComponentInParent<LanJoinDialog>(true) == null);
        if (buttons.Length != (title.modeSelection.GetComponent<ModeSelectionScreen>().lanPage == null ? 3 : 6)) throw new Exception("Unexpected number of menu buttons.");
        foreach (var button in buttons)
        {
            var hover = button.GetComponent<MenuHoverEffect>();
            if (button.onClick.GetPersistentEventCount() != 1 || hover == null || hover.border == null || hover.glow == null)
                throw new Exception("Missing click/hover connection: " + button.name);
        }
        if (MenuHoverEffect.TargetScale(false, false) != 1 || MenuHoverEffect.TargetScale(true, false) <= 1
            || MenuHoverEffect.TargetScale(true, true) >= 1 || MenuHoverEffect.TargetScale(false, true) != 1)
            throw new Exception("Hover/press scale checks failed.");
        Debug.Log("Menu checks passed: click/hover bindings, hover/press/reset scales and title connection.");
    }
}
