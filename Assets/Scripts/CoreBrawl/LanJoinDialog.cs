using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class LanJoinDialog : MonoBehaviour
    {
        InputField address;
        Text message;
        Selectable[] backgroundControls;
        GameObject previousSelection;

        public static bool IsValidAddress(string value)
        {
            var parts = (value ?? "").Trim().Split('.');
            return parts.Length == 4 && parts.All(part => part.Length > 0 && part.Length <= 3
                && part.All(c => c >= '0' && c <= '9')
                && byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out _));
        }

        public static LanJoinDialog Create(Transform parent, Font font, Sprite buttonSprite)
        {
            var root = Rect("Join IP Dialog", parent, Vector2.zero, Vector2.zero);
            root.gameObject.SetActive(false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            var dialog = root.gameObject.AddComponent<LanJoinDialog>();
            root.gameObject.AddComponent<Image>().color = new Color(0, .01f, .025f, .82f);
            var panel = Rect("Dialog Panel", root, Vector2.zero, new Vector2(860, 460));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(.025f, .065f, .09f);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.2f, .85f, .9f, .8f);
            outline.effectDistance = new Vector2(2, -2);
            Label("Heading", panel, font, "게임 참가", new Vector2(0, 155), new Vector2(760, 65), 42);
            Label("Hint", panel, font, "방장의 IPv4 주소를 입력하세요", new Vector2(0, 90), new Vector2(760, 45), 24);
            var field = Rect("IP Address", panel, new Vector2(0, 15), new Vector2(700, 75));
            var fieldImage = field.gameObject.AddComponent<Image>();
            fieldImage.color = new Color(.08f, .17f, .22f);
            dialog.address = field.gameObject.AddComponent<InputField>();
            dialog.address.targetGraphic = fieldImage;
            dialog.address.textComponent = Label("Text", field, font, "", Vector2.zero, new Vector2(650, 65), 30);
            dialog.address.textComponent.alignment = TextAnchor.MiddleLeft;
            var placeholder = Label("Placeholder", field, font, "예: 192.168.0.10", Vector2.zero, new Vector2(650, 65), 28);
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.color = new Color(.5f, .65f, .7f);
            dialog.address.placeholder = placeholder;
            dialog.address.lineType = InputField.LineType.SingleLine;
            dialog.address.characterLimit = 15;
            dialog.message = Label("Message", panel, font, "같은 로컬 네트워크에 연결되어 있어야 합니다", new Vector2(0, -60), new Vector2(780, 60), 21);
            foreach (bool connect in new[] { false, true })
            {
                var rect = Rect(connect ? "Connect" : "Cancel", panel, new Vector2(connect ? 190 : -190, -155), new Vector2(300, 95));
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = buttonSprite;
                image.preserveAspect = true;
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                if (connect) button.onClick.AddListener(dialog.Submit);
                else button.onClick.AddListener(dialog.Close);
                Label("Label", rect, font, connect ? "접속" : "취소", Vector2.zero, new Vector2(270, 65), 27);
                var glow = rect.gameObject.AddComponent<Outline>();
                glow.effectColor = Color.clear;
                glow.effectDistance = new Vector2(3, -3);
                var hover = rect.gameObject.AddComponent<MenuHoverEffect>();
                hover.border = image;
                hover.glow = glow;
            }
            return dialog;
        }

        public void Open()
        {
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            backgroundControls = transform.parent.GetComponentsInChildren<Selectable>()
                .Where(control => control.interactable && !control.transform.IsChildOf(transform)).ToArray();
            foreach (var control in backgroundControls) control.interactable = false;
            message.text = "같은 로컬 네트워크에 연결되어 있어야 합니다";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            address.Select();
            address.ActivateInputField();
        }

        public void Close()
        {
            var connection = ConnectionManager.Instance;
            if (connection != null && connection.State == ConnectionState.Connecting) connection.Leave();
            gameObject.SetActive(false);
        }

        public void ShowMessage(string text) { message.text = text; }

        void OnDisable()
        {
            if (backgroundControls == null) return;
            foreach (var control in backgroundControls) if (control != null) control.interactable = true;
            backgroundControls = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
        }

        public void Submit()
        {
            if (!IsValidAddress(address.text))
            {
                message.text = "올바른 IPv4 주소를 입력하세요. 예: 192.168.0.10";
                address.ActivateInputField();
                return;
            }
            var connection = ConnectionManager.Instance;
            if (connection != null) connection.Join(address.text.Trim());
            else message.text = ModeSelectionScreen.NoNetworkMessage;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Text Label(string name, Transform parent, Font font, string value, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.text = value;
            text.color = new Color(.9f, .98f, 1);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
