using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public static class TitleIntroSetup
{
    const string PrefabPath = "Assets/Resources/TitleIntro/Canvas_TitleIntro.prefab";
    const string FontPath = "Assets/UI/Fonts/NanumGothic-Regular.ttf";

    [MenuItem("Core Brawl/Build Title Intro Prefab")]
    public static void BuildPrefab()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Exit play mode first.");

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

        var root = new GameObject(
            "Canvas_TitleIntro",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup)
        );

        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backdrop = new GameObject("Image_Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backdrop.transform.SetParent(root.transform, false);
            Stretch((RectTransform)backdrop.transform);
            var backdropImage = backdrop.GetComponent<Image>();
            backdropImage.color = Color.black;
            backdropImage.raycastTarget = true;

            var rawVideo = new GameObject("RawImage_Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            rawVideo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)rawVideo.transform);
            var rawImage = rawVideo.GetComponent<RawImage>();
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;

            var skipHint = new GameObject("Text_SkipHint", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            skipHint.transform.SetParent(root.transform, false);
            var hintRect = (RectTransform)skipHint.transform;
            hintRect.anchorMin = new Vector2(1f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(1f, 0f);
            hintRect.anchoredPosition = new Vector2(-44f, 34f);
            hintRect.sizeDelta = new Vector2(460f, 44f);

            var hintText = skipHint.GetComponent<Text>();
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null) hintText.font = font;
            hintText.fontSize = 22;
            hintText.alignment = TextAnchor.LowerRight;
            hintText.color = new Color(0.94f, 0.91f, 0.85f, 0.78f);
            hintText.text = "SKIP [ESC / SPACE]";
            hintText.raycastTarget = false;

            var shadow = skipHint.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            var videoPlayer = root.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

            var introPlayer = root.AddComponent<TitleIntroPlayer>();
            introPlayer.ConfigureReferences(
                root.GetComponent<CanvasGroup>(),
                rawImage,
                hintText,
                videoPlayer
            );

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Title intro prefab saved at " + PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    [MenuItem("Core Brawl/Reset Intro First-Run State")]
    public static void ResetFirstRunState()
    {
        TitleIntroPlayer.ResetIntroSeenState();
        TitleIntroPlayer.ResetSessionForTests();
        Debug.Log("Intro first-run state reset: next launch will disallow skipping.");
    }
}
