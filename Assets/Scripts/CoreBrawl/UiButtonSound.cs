using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoreBrawl
{
    // Added to every button by UiSounds: a tick on hover or keyboard focus, and a click by button role.
    public sealed class UiButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
            var sound = UiSounds.Classify(name);
            if (button != null) button.onClick.AddListener(() => UiSounds.Play(sound));
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.IsInteractable()) UiSounds.Play(UiSound.Hover);
        }

        public void OnSelect(BaseEventData eventData)
        {
            // Only arrow-key or pad navigation; screens selecting their default button stay quiet.
            if (eventData is AxisEventData && button != null && button.IsInteractable()) UiSounds.Play(UiSound.Hover);
        }
    }
}
