using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CoreBrawl
{
    public sealed class TitleIntroPlayer : MonoBehaviour
    {
        public const string PrefabResourcePath = "TitleIntro/Canvas_TitleIntro";
        public const string IntroSeenPrefKey = "CoreBrawl.IntroSeen";

        static readonly string[] BypassArguments =
        {
            "-batchmode",
            "-nographics",
            "-coreSmoke",
            "-lanSmoke",
            "-coreHost",
            "-coreJoin",
            "-corePrototype",
            "-skipIntro"
        };

        [Header("Video Playback")]
        [Tooltip("StreamingAssets 기준 오프닝 영상 상대 경로")]
        [SerializeField] string relativeVideoPath = "Video/CoreBrawl_Opening.mp4";
        [Tooltip("비디오 준비 대기 최대 시간(초)")]
        [SerializeField, Range(0.5f, 15f)] float prepareTimeoutSeconds = 5f;

        [Header("Skip & Transition")]
        [Tooltip("오프닝 시작 직후 실수 입력을 무시하는 시간(초)")]
        [SerializeField, Range(0f, 2f)] float skipGuardSeconds = 0.3f;
        [Tooltip("스킵 시 타이틀로 전환되는 페이드아웃 시간(초)")]
        [SerializeField, Range(0f, 1f)] float fadeOutSeconds = 0.25f;

        [Header("UI References")]
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] RawImage videoImage;
        [SerializeField] Text skipHintText;
        [SerializeField] VideoPlayer videoPlayer;

        TitleScreen titleScreen;
        RenderTexture videoTexture;
        float elapsed;
        bool finished;
        bool prepared;
        bool allowSkip;

        public static bool HasPlayedThisSession { get; private set; }
        public static bool HasSeenIntroBefore => PlayerPrefs.GetInt(IntroSeenPrefKey, 0) != 0;

        public static void ResetSessionForTests() => HasPlayedThisSession = false;

        public static void MarkIntroSeen()
        {
            PlayerPrefs.SetInt(IntroSeenPrefKey, 1);
            PlayerPrefs.Save();
        }

        public static void ResetIntroSeenState()
        {
            PlayerPrefs.DeleteKey(IntroSeenPrefKey);
            PlayerPrefs.Save();
        }

        public static bool ShouldShowSkipHint(bool allowSkipCurrentRun) => allowSkipCurrentRun;

        public static bool CanSkipIntro(bool allowSkipCurrentRun, float elapsedSeconds, float guardSeconds)
        {
            return allowSkipCurrentRun && CanSkipAt(elapsedSeconds, guardSeconds);
        }

        public static string ResolveVideoPath(string streamingAssetsPath, string relativePath)
        {
            if (string.IsNullOrEmpty(streamingAssetsPath) || string.IsNullOrEmpty(relativePath))
                return string.Empty;
            return Path.Combine(streamingAssetsPath, relativePath);
        }

        public static bool CanSkipAt(float elapsedSeconds, float guardSeconds)
        {
            return elapsedSeconds >= Mathf.Max(0f, guardSeconds);
        }

        public static bool ShouldBypass(string[] args, bool isBatchMode, bool alreadyPlayed, bool isLanReturn, bool videoExists)
        {
            if (isBatchMode || alreadyPlayed || isLanReturn || !videoExists)
                return true;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (string.IsNullOrEmpty(arg)) continue;
                    for (int j = 0; j < BypassArguments.Length; j++)
                    {
                        if (string.Equals(arg, BypassArguments[j], StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }

            return false;
        }

        public static bool TryPlayOn(TitleScreen screen, bool isLanReturn)
        {
            if (screen == null) return false;

            string defaultPath = ResolveVideoPath(Application.streamingAssetsPath, "Video/CoreBrawl_Opening.mp4");
            bool exists = !string.IsNullOrEmpty(defaultPath) && File.Exists(defaultPath);
            if (ShouldBypass(Environment.GetCommandLineArgs(), Application.isBatchMode, HasPlayedThisSession, isLanReturn, exists))
                return false;

            HasPlayedThisSession = true;

            var prefab = Resources.Load<GameObject>(PrefabResourcePath);
            GameObject instance = prefab != null ? Instantiate(prefab) : BuildFallbackObject();
            var player = instance.GetComponent<TitleIntroPlayer>();
            if (player == null) player = instance.AddComponent<TitleIntroPlayer>();

            player.Begin(screen);
            return true;
        }

        public void ConfigureReferences(CanvasGroup group, RawImage image, Text hint, VideoPlayer vp)
        {
            canvasGroup = group;
            videoImage = image;
            skipHintText = hint;
            videoPlayer = vp;
        }

        static GameObject BuildFallbackObject()
        {
            var root = new GameObject("Canvas_TitleIntro", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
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
            backdrop.GetComponent<Image>().color = Color.black;

            var raw = new GameObject("RawImage_Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            raw.transform.SetParent(root.transform, false);
            Stretch((RectTransform)raw.transform);

            var vp = root.AddComponent<VideoPlayer>();
            var intro = root.AddComponent<TitleIntroPlayer>();
            intro.ConfigureReferences(root.GetComponent<CanvasGroup>(), raw.GetComponent<RawImage>(), null, vp);
            return root;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void Begin(TitleScreen screen)
        {
            titleScreen = screen;
            elapsed = 0f;
            finished = false;
            prepared = false;
            allowSkip = HasSeenIntroBefore;

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (skipHintText != null)
            {
                bool showHint = ShouldShowSkipHint(allowSkip);
                skipHintText.gameObject.SetActive(showHint);
                skipHintText.enabled = showHint;
            }

            string fullPath = ResolveVideoPath(Application.streamingAssetsPath, relativeVideoPath);
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
            {
                Finish(skipped: true);
                return;
            }

            if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                Finish(skipped: true);
                return;
            }

            videoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
            {
                name = "RT_TitleIntro"
            };
            videoTexture.Create();

            if (videoImage != null)
            {
                videoImage.texture = videoTexture;
                videoImage.color = Color.white;
            }

            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = new Uri(fullPath).AbsoluteUri;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoTexture;
            videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.skipOnDrop = true;

            videoPlayer.prepareCompleted += OnPrepareCompleted;
            videoPlayer.loopPointReached += OnLoopPointReached;
            videoPlayer.errorReceived += OnVideoError;
            videoPlayer.Prepare();
        }

        void OnPrepareCompleted(VideoPlayer source)
        {
            if (finished) return;
            prepared = true;
            MarkIntroSeen();
            source.Play();
        }

        void OnLoopPointReached(VideoPlayer source)
        {
            MarkIntroSeen();
            Finish(skipped: false);
        }

        void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning("[TitleIntroPlayer] 오프닝 재생 오류로 타이틀로 전환합니다: " + message);
            Finish(skipped: true);
        }

        void Update()
        {
            if (finished) return;

            elapsed += Time.unscaledDeltaTime;

            if (!prepared && elapsed >= prepareTimeoutSeconds)
            {
                Debug.LogWarning("[TitleIntroPlayer] 오프닝 비디오 준비 시간 초과로 타이틀로 전환합니다.");
                Finish(skipped: true);
                return;
            }

            if (!CanSkipIntro(allowSkip, elapsed, skipGuardSeconds)) return;

            bool skipPressed =
                (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
                || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));

            if (skipPressed)
                Finish(skipped: true);
        }

        void Finish(bool skipped)
        {
            if (finished) return;
            finished = true;

            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= OnPrepareCompleted;
                videoPlayer.loopPointReached -= OnLoopPointReached;
                videoPlayer.errorReceived -= OnVideoError;
                if (videoPlayer.isPlaying) videoPlayer.Stop();
            }

            if (titleScreen != null)
                titleScreen.OnIntroCompleted(skipped);

            if (!skipped || fadeOutSeconds <= 0f || canvasGroup == null)
            {
                Destroy(gameObject);
                return;
            }

            StartCoroutine(FadeOutAndDestroy());
        }

        IEnumerator FadeOutAndDestroy()
        {
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
            float t = 0f;
            while (t < fadeOutSeconds)
            {
                t += Time.unscaledDeltaTime;
                if (canvasGroup != null)
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(t / fadeOutSeconds));
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= OnPrepareCompleted;
                videoPlayer.loopPointReached -= OnLoopPointReached;
                videoPlayer.errorReceived -= OnVideoError;
                if (videoPlayer.targetTexture == videoTexture)
                    videoPlayer.targetTexture = null;
            }

            if (videoTexture != null)
            {
                videoTexture.Release();
                Destroy(videoTexture);
                videoTexture = null;
            }
        }
    }
}
