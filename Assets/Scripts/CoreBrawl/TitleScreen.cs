using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class TitleScreen : MonoBehaviour
    {
        public CanvasGroup logo;
        public CanvasGroup core;
        public CanvasGroup prompt;
        public Image fade;
        public Text promptText;
        public CanvasGroup modeSelection;
        public CanvasGroup posterBackground;
        public UnityEvent startRequested = new UnityEvent();
        [Header("Paper transition")]
        [SerializeField] Shader paperTearShader;
        [SerializeField, Range(.5f, 5f)] float tearDuration = 2.6f;

        bool transitioning;
        RawImage tearOverlay;
        Texture2D capturedTitle;
        Material tearMaterial;
        public bool IsTransitioning => transitioning;

        float age;
        float confirmation;
        Vector2 coreOrigin;
        float modeBlend, ignoreInputUntil;
        bool waitingForIntro;
        public bool IsModeSelectionVisible { get; private set; }
        public bool IsWaitingForIntro => waitingForIntro;

        public static float Reveal(float time, float delay, float duration)
        {
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - delay) / duration));
        }

        void OnEnable()
        {
            waitingForIntro = false;
            age = 0;
            confirmation = 0;
            modeBlend = 0;
            IsModeSelectionVisible = false;
            if (posterBackground != null) posterBackground.alpha = 1;
            if (modeSelection != null)
            {
                modeSelection.alpha = 0;
                modeSelection.interactable = modeSelection.blocksRaycasts = false;
            }
            coreOrigin = ((RectTransform)core.transform).anchoredPosition;
            logo.alpha = core.alpha = prompt.alpha = 0;
            fade.color = Color.black;
        }

        void Start()
        {
            var connection = ConnectionManager.Instance;
            bool isLanReturn = connection != null && connection.TakeLanMenuReturn();
            // Begin may report a playback failure synchronously through OnIntroCompleted.
            waitingForIntro = true;
            if (TitleIntroPlayer.TryPlayOn(this, isLanReturn)) return;
            waitingForIntro = false;
            GameMusic.Play(GameMusic.Title);
            if (!isLanReturn) return;
            // Returning from a room skips the title reveal and paper transition.
            age = 3;
            modeBlend = 1;
            IsModeSelectionVisible = true;
            modeSelection.alpha = 1;
            modeSelection.interactable = modeSelection.blocksRaycasts = true;
            modeSelection.GetComponent<ModeSelectionScreen>().SelectMultiplayer();
        }

        void Update()
        {
            if (TrainingRoom.Instance != null || waitingForIntro) return;
            age += Time.unscaledDeltaTime;
            modeBlend = Mathf.MoveTowards(modeBlend, IsModeSelectionVisible ? 1 : 0, Time.unscaledDeltaTime / .35f);
            float titleAlpha = 1 - Mathf.SmoothStep(0, 1, modeBlend);
            if (posterBackground != null) posterBackground.alpha = titleAlpha;
            if (modeSelection != null)
            {
                modeSelection.alpha = 1 - titleAlpha;
                modeSelection.interactable = IsModeSelectionVisible && modeBlend >= 1 && !transitioning;
                modeSelection.blocksRaycasts = IsModeSelectionVisible && !transitioning;
            }
            float reveal = Reveal(age, .35f, 1.1f);
            logo.alpha = reveal * titleAlpha;
            logo.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1, reveal);
            core.alpha = Reveal(age, .2f, 1.2f) * titleAlpha;
            ((RectTransform)core.transform).anchoredPosition = coreOrigin + Vector2.up * (Mathf.Sin(age * 2 * Mathf.PI / 3) * 12);
            core.transform.localScale = Vector3.one * (1 + .015f * Mathf.Sin(age * 2));
            fade.color = new Color(0, 0, 0, 1 - Reveal(age, 0, .8f));
            confirmation = Mathf.Max(0, confirmation - Time.unscaledDeltaTime);
            prompt.alpha = Reveal(age, 1.6f, .6f) * (confirmation > 0 ? 1 : .72f + .28f * Mathf.Cos(age * 2.4f)) * titleAlpha;

            if (transitioning) return;
            if (IsModeSelectionVisible)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    UiSounds.Play(UiSound.Back);
                    var modes = modeSelection.GetComponent<ModeSelectionScreen>();
                    if (modes != null && modes.IsJoinDialogOpen) modes.CloseJoinDialog();
                    else if (modes != null && modes.IsLanVisible) modes.ReturnToModes();
                    else ReturnToTitle();
                }
                return;
            }

            bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
                || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
            if (age < 1.8f || Time.unscaledTime < ignoreInputUntil || !pressed) return;
            confirmation = 1;
            if (modeSelection == null) UiSounds.Play(UiSound.Confirm);
            if (modeSelection != null) ShowModeSelection();
            else if (startRequested.GetPersistentEventCount() > 0) startRequested.Invoke();
            else promptText.text = "모드 선택 화면은 다음 단계에서 연결됩니다";
        }

        public void ShowModeSelection()
        {
            if (transitioning || IsModeSelectionVisible) return;
            if (paperTearShader != null && paperTearShader.isSupported)
            {
                transitioning = true;
                UiSounds.PlayPaperTear(tearDuration);
                StartCoroutine(TearToModes());
                return;
            }
            UiSounds.Play(UiSound.Confirm);
            IsModeSelectionVisible = true;
            startRequested.Invoke();
        }

        IEnumerator TearToModes()
        {
            // Capture the final composed title, including its live text, before revealing the next screen.
            yield return new WaitForEndOfFrame();
            capturedTitle = ScreenCapture.CaptureScreenshotAsTexture();
            if (capturedTitle == null)
            {
                transitioning = false;
                IsModeSelectionVisible = true;
                startRequested.Invoke();
                yield break;
            }
            capturedTitle.wrapMode = TextureWrapMode.Clamp;
            tearMaterial = new Material(paperTearShader);
            tearMaterial.SetFloat("_Aspect", (float)capturedTitle.width / capturedTitle.height);
            var overlay = new GameObject("RawImage_PaperTear", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            overlay.transform.SetParent(transform, false);
            tearOverlay = overlay.GetComponent<RawImage>();
            tearOverlay.rectTransform.anchorMin = Vector2.zero;
            tearOverlay.rectTransform.anchorMax = Vector2.one;
            tearOverlay.rectTransform.offsetMin = tearOverlay.rectTransform.offsetMax = Vector2.zero;
            tearOverlay.texture = capturedTitle;
            tearOverlay.material = tearMaterial;
            tearOverlay.raycastTarget = true;
            modeBlend = 1;
            IsModeSelectionVisible = true;
            modeSelection.interactable = modeSelection.blocksRaycasts = false;
            startRequested.Invoke();
            float elapsed = 0;
            while (elapsed < tearDuration)
            {
                tearMaterial.SetFloat("_Progress", Mathf.Clamp01(elapsed / tearDuration));
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            ClearTransition();
        }

        void ClearTransition()
        {
            if (tearOverlay != null) Destroy(tearOverlay.gameObject);
            if (tearMaterial != null) Destroy(tearMaterial);
            if (capturedTitle != null) Destroy(capturedTitle);
            tearOverlay = null;
            tearMaterial = null;
            capturedTitle = null;
            transitioning = false;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            ClearTransition();
        }

        public void OnIntroCompleted(bool skipped)
        {
            waitingForIntro = false;
            GameMusic.Play(GameMusic.Title);
            age = 1.6f;
            ignoreInputUntil = Time.unscaledTime + .35f;
            if (fade != null) fade.color = Color.clear;
            if (logo != null)
            {
                logo.alpha = 1f;
                logo.transform.localScale = Vector3.one;
            }
            if (posterBackground != null) posterBackground.alpha = 1f;
        }

        public void ReturnToTitle()
        {
            if (transitioning) return;
            IsModeSelectionVisible = false;
            ignoreInputUntil = Time.unscaledTime + .3f;
            if (modeSelection != null) modeSelection.interactable = modeSelection.blocksRaycasts = false;
        }
    }
}
