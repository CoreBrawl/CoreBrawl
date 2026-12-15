using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class MenuHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        public Image border;
        public Outline glow;
        public CanvasGroup posterHighlight;
        public bool posterStyle;
        bool hovered, pressed, initialized;
        Color normalColor;
        Vector3 normalScale;

        public static float TargetScale(bool hover, bool down) => down && hover ? .99f : hover ? 1.025f : 1;

        void Awake()
        {
            normalScale = transform.localScale;
            normalColor = border.color;
            initialized = true;
        }

        void Update()
        {
            float blend = 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, normalScale * TargetScale(hovered, pressed), blend);
            if (posterHighlight != null)
                posterHighlight.alpha = Mathf.Lerp(posterHighlight.alpha, hovered ? 1 : 0, blend);
            else
            {
                var tint = posterStyle ? new Color(1, .87f, .7f) : new Color(.48f, 1, 1);
                var outline = posterStyle ? new Color(1, .22f, .02f, hovered ? .75f : 0) : new Color(0, 1, 1, hovered ? .75f : 0);
                border.color = Color.Lerp(border.color, hovered ? tint : normalColor, blend);
                glow.effectColor = Color.Lerp(glow.effectColor, outline, blend);
            }
        }

        public void OnPointerEnter(PointerEventData e) { hovered = true; }
        public void OnPointerExit(PointerEventData e) { hovered = pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        void OnDisable()
        {
            hovered = pressed = false;
            if (posterHighlight != null) posterHighlight.alpha = 0;
            if (!initialized || border == null || glow == null) return;
            transform.localScale = normalScale;
            border.color = normalColor;
            glow.effectColor = Color.clear;
        }
    }
}
