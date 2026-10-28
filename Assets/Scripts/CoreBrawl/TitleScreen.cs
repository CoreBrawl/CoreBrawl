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
        public UnityEvent startRequested = new UnityEvent();

        float age;
        float confirmation;
        Vector2 coreOrigin;

        public static float Reveal(float time, float delay, float duration)
        {
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - delay) / duration));
        }

        void OnEnable()
        {
            age = 0;
            confirmation = 0;
            coreOrigin = ((RectTransform)core.transform).anchoredPosition;
            logo.alpha = core.alpha = prompt.alpha = 0;
            fade.color = Color.black;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float reveal = Reveal(age, .35f, 1.1f);
            logo.alpha = reveal;
            logo.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1, reveal);
            core.alpha = Reveal(age, .2f, 1.2f);
            ((RectTransform)core.transform).anchoredPosition = coreOrigin + Vector2.up * (Mathf.Sin(age * 2 * Mathf.PI / 3) * 12);
            core.transform.localScale = Vector3.one * (1 + .015f * Mathf.Sin(age * 2));
            fade.color = new Color(0, 0, 0, 1 - Reveal(age, 0, .8f));
            confirmation = Mathf.Max(0, confirmation - Time.unscaledDeltaTime);
            prompt.alpha = Reveal(age, 1.6f, .6f) * (confirmation > 0 ? 1 : .72f + .28f * Mathf.Cos(age * 2.4f));

            bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
                || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
            if (age < 1.8f || !pressed) return;
            confirmation = 1;
            if (startRequested.GetPersistentEventCount() > 0) startRequested.Invoke();
            else promptText.text = "모드 선택 화면은 다음 단계에서 연결됩니다";
        }
    }
}
