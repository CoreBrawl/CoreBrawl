using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public static class TitleIntroChecks
{
    const string VideoAssetPath = "Assets/StreamingAssets/Video/CoreBrawl_Opening.mp4";
    const long MinVideoBytes = 100 * 1024;

    [MenuItem("Core Brawl/Run Intro Checks")]
    public static void RunChecks()
    {
        // 1. 우회 조건 검증
        if (!TitleIntroPlayer.ShouldBypass(Array.Empty<string>(), isBatchMode: true, alreadyPlayed: false, isLanReturn: false, videoExists: true))
            throw new Exception("Intro check failed: batchmode must bypass.");
        if (!TitleIntroPlayer.ShouldBypass(Array.Empty<string>(), isBatchMode: false, alreadyPlayed: true, isLanReturn: false, videoExists: true))
            throw new Exception("Intro check failed: second visit in same session must bypass.");
        if (!TitleIntroPlayer.ShouldBypass(Array.Empty<string>(), isBatchMode: false, alreadyPlayed: false, isLanReturn: true, videoExists: true))
            throw new Exception("Intro check failed: LAN return must bypass.");
        if (!TitleIntroPlayer.ShouldBypass(Array.Empty<string>(), isBatchMode: false, alreadyPlayed: false, isLanReturn: false, videoExists: false))
            throw new Exception("Intro check failed: missing video file must bypass.");

        foreach (string flag in new[] { "-batchmode", "-coreSmoke", "-lanSmoke", "-coreHost", "-coreJoin", "-corePrototype", "-skipIntro" })
        {
            if (!TitleIntroPlayer.ShouldBypass(new[] { "CoreBrawl.exe", flag }, isBatchMode: false, alreadyPlayed: false, isLanReturn: false, videoExists: true))
                throw new Exception("Intro check failed: flag must bypass: " + flag);
        }

        if (TitleIntroPlayer.ShouldBypass(new[] { "CoreBrawl.exe" }, isBatchMode: false, alreadyPlayed: false, isLanReturn: false, videoExists: true))
            throw new Exception("Intro check failed: normal launch should play intro.");

        // 2. 스킵 가드 타이밍 및 1·2회차 스킵 정책 검증
        if (TitleIntroPlayer.CanSkipAt(0.29f, 0.3f) || !TitleIntroPlayer.CanSkipAt(0.3f, 0.3f))
            throw new Exception("Intro check failed: skip guard boundary mismatch.");
        if (TitleIntroPlayer.ShouldShowSkipHint(false) || !TitleIntroPlayer.ShouldShowSkipHint(true))
            throw new Exception("Intro check failed: skip hint visibility policy mismatch.");
        if (TitleIntroPlayer.CanSkipIntro(allowSkipCurrentRun: false, elapsedSeconds: 10f, guardSeconds: 0.3f))
            throw new Exception("Intro check failed: first-run intro must not be skippable.");
        if (TitleIntroPlayer.CanSkipIntro(allowSkipCurrentRun: true, elapsedSeconds: 0.2f, guardSeconds: 0.3f)
            || !TitleIntroPlayer.CanSkipIntro(allowSkipCurrentRun: true, elapsedSeconds: 0.35f, guardSeconds: 0.3f))
            throw new Exception("Intro check failed: repeat-run skip guard mismatch.");

        // 3. 오프닝 MP4 파일 존재 및 크기 검증
        if (!File.Exists(VideoAssetPath))
            throw new Exception("Intro check failed: missing opening video at " + VideoAssetPath);
        long size = new FileInfo(VideoAssetPath).Length;
        if (size < MinVideoBytes)
            throw new Exception("Intro check failed: opening video too small (" + size + " bytes).");

        // 4. 프리팹 및 레퍼런스 바인딩 검증
        var prefab = Resources.Load<GameObject>(TitleIntroPlayer.PrefabResourcePath);
        if (prefab == null)
            throw new Exception("Intro check failed: missing prefab at Resources/" + TitleIntroPlayer.PrefabResourcePath);
        var intro = prefab.GetComponent<TitleIntroPlayer>();
        if (intro == null
            || prefab.GetComponent<VideoPlayer>() == null
            || prefab.GetComponent<CanvasGroup>() == null
            || prefab.transform.Find("RawImage_Video")?.GetComponent<RawImage>() == null
            || prefab.transform.Find("Text_SkipHint")?.GetComponent<Text>() == null)
            throw new Exception("Intro check failed: prefab references incomplete.");
        using (var serialized = new SerializedObject(intro))
        {
            if (serialized.FindProperty("relativeVideoPath").stringValue != "Video/CoreBrawl_Opening.mp4"
                || serialized.FindProperty("prepareTimeoutSeconds").floatValue < 5f)
                throw new Exception("Intro check failed: verify the opening path and 5-second prepare timeout.");
            foreach (var field in new[] { "canvasGroup", "videoImage", "skipHintText", "videoPlayer" })
                if (serialized.FindProperty(field).objectReferenceValue == null)
                    throw new Exception("Intro check failed: unassigned prefab field " + field);
        }

        // 5. TitleScreen.OnIntroCompleted 상태 전이 검증
        var host = new GameObject("Temp_TitleIntroCheck", typeof(RectTransform), typeof(Canvas));
        host.SetActive(false);
        try
        {
            var title = host.AddComponent<TitleScreen>();
            title.logo = CreateChildGroup(host.transform, "Logo");
            title.core = CreateChildGroup(host.transform, "Core");
            title.prompt = CreateChildGroup(host.transform, "Prompt");
            title.posterBackground = CreateChildGroup(host.transform, "PosterBg");
            var fadeGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(host.transform, false);
            title.fade = fadeGo.GetComponent<Image>();

            host.SetActive(true);
            title.posterBackground.alpha = 0f;
            title.logo.alpha = 0f;
            title.logo.transform.localScale = Vector3.one * 1.1f;

            title.OnIntroCompleted(skipped: false);

            if (title.IsWaitingForIntro)
                throw new Exception("Intro check failed: waitingForIntro must clear after OnIntroCompleted.");
            if (Mathf.Abs(title.logo.alpha - 1f) > 0.001f || Mathf.Abs(title.posterBackground.alpha - 1f) > 0.001f)
                throw new Exception("Intro check failed: title logo/backdrop must be visible after intro completion.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }

        Debug.Log("Title intro checks passed: bypass flags, skip guard, MP4 asset, prefab bindings, and TitleScreen handoff.");
    }

    static CanvasGroup CreateChildGroup(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        return go.GetComponent<CanvasGroup>();
    }
}
