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

        float age;
        float confirmation;
        Vector2 coreOrigin;
        float modeBlend, ignoreInputUntil;
        public bool IsModeSelectionVisible { get; private set; }

        public static float Reveal(float time, float delay, float duration)
        {
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - delay) / duration));
        }

        void OnEnable()
        {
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

        void Update()
        {
            age += Time.unscaledDeltaTime;
            modeBlend = Mathf.MoveTowards(modeBlend, IsModeSelectionVisible ? 1 : 0, Time.unscaledDeltaTime / .35f);
            float titleAlpha = 1 - Mathf.SmoothStep(0, 1, modeBlend);
            if (posterBackground != null) posterBackground.alpha = titleAlpha;
            if (modeSelection != null)
            {
                modeSelection.alpha = 1 - titleAlpha;
                modeSelection.interactable = IsModeSelectionVisible && modeBlend >= 1;
                modeSelection.blocksRaycasts = IsModeSelectionVisible;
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

            if (IsModeSelectionVisible)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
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
            if (modeSelection != null) ShowModeSelection();
            else if (startRequested.GetPersistentEventCount() > 0) startRequested.Invoke();
            else promptText.text = "모드 선택 화면은 다음 단계에서 연결됩니다";
        }

        public void ShowModeSelection()
        {
            IsModeSelectionVisible = true;
            startRequested.Invoke();
        }

        public void ReturnToTitle()
        {
            IsModeSelectionVisible = false;
            ignoreInputUntil = Time.unscaledTime + .3f;
            if (modeSelection != null) modeSelection.interactable = modeSelection.blocksRaycasts = false;
        }
    }
}
