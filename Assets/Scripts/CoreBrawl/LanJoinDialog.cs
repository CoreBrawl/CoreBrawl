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
        static Font bodyFont, headingFont;

        public static bool IsValidAddress(string value)
        {
            var parts = (value ?? "").Trim().Split('.');
            return parts.Length == 4 && parts.All(part => part.Length > 0 && part.Length <= 3
                && part.All(c => c >= '0' && c <= '9')
                && byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out _));
        }

        static readonly Color ink = new Color(.09f, .09f, .075f);
        static readonly Color paper = new Color(.93f, .89f, .81f);
        static readonly Color orange = new Color(.95f, .29f, .085f);

        public static LanJoinDialog Create(Transform parent, Font font, Sprite paperSprite)
        {
            // Match the HTML's Windows fonts; keep the bundled font as a fallback on other systems.
            var installed = Font.GetOSInstalledFontNames();
            if (bodyFont == null && installed.Contains("Arial")) bodyFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
            if (headingFont == null && installed.Contains("Impact")) headingFont = Font.CreateDynamicFontFromOSFont("Impact", 88);
            font = bodyFont != null ? bodyFont : font;
            var root = Rect("Panel_JoinDialog", parent, Vector2.zero, Vector2.zero);
            root.gameObject.SetActive(false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            var dialog = root.gameObject.AddComponent<LanJoinDialog>();
            root.gameObject.AddComponent<Image>().color = new Color(.06f, .06f, .05f, .85f);
            Box("Image_Shadow", root, new Vector2(14, -18), new Vector2(950, 710), new Color(0, 0, 0, .4f));
            var panel = Box("Panel_Paper", root, Vector2.zero, new Vector2(950, 710), paper).rectTransform;
            if (paperSprite != null)
            {
                var grain = Rect("RawImage_PaperGrain", panel, Vector2.zero, new Vector2(950, 710)).gameObject.AddComponent<RawImage>();
                grain.texture = paperSprite.texture;
                grain.uvRect = new UnityEngine.Rect(0, .05f, .4f, .55f);
                grain.color = new Color(1, 1, 1, .35f);
                grain.raycastTarget = false;
            }
            Box("Image_TopRule", panel, new Vector2(0, 350), new Vector2(900, 9), ink);
            Label("Text_Eyebrow", panel, font, "■  LAN MULTIPLAYER / JOIN A MATCH", new Vector2(-20, 295), new Vector2(790, 30), 16);
            var heading = Label("Text_Heading", panel, font, "JOIN GAME", new Vector2(-10, 211), new Vector2(810, 115), 88);
            heading.fontStyle = FontStyle.Bold;
            if (headingFont != null) { heading.font = headingFont; heading.fontStyle = FontStyle.Normal; }
            Box("Image_OrangeRule", panel, new Vector2(-65, 145), new Vector2(700, 6), orange);
            Label("Text_Hint", panel, font, "Enter the host’s IP address to join their room.", new Vector2(0, 106), new Vector2(830, 38), 21);
            Label("Text_FieldLabel", panel, font, "HOST IP ADDRESS", new Vector2(0, 48), new Vector2(830, 30), 18).fontStyle = FontStyle.Bold;
            Box("Image_FieldShadow", panel, new Vector2(4, -15), new Vector2(830, 88), ink);
            var field = Box("Image_IPAddress", panel, new Vector2(0, -11), new Vector2(830, 88), ink).rectTransform;
            Box("Image_FieldPaper", field, Vector2.zero, new Vector2(824, 82), new Color(.96f, .94f, .88f));
            Box("Image_IPTag", field, new Vector2(-375, 0), new Vector2(80, 88), ink);
            var tag = Label("Text_IPTag", field, font, "IP /", new Vector2(-370, 0), new Vector2(60, 70), 21);
            tag.color = paper;
            dialog.address = field.gameObject.AddComponent<InputField>();
            dialog.address.targetGraphic = field.GetComponent<Image>();
            dialog.address.transition = Selectable.Transition.None;
            dialog.address.textComponent = Label("Text_Address", field, font, "", new Vector2(45, 0), new Vector2(690, 70), 36);
            var placeholder = Label("Text_Placeholder", field, font, "192.168.0.10", new Vector2(45, 0), new Vector2(690, 70), 36);
            placeholder.color = new Color(.58f, .55f, .49f);
            dialog.address.placeholder = placeholder;
            dialog.address.caretColor = ink;
            dialog.address.customCaretColor = true;
            dialog.address.selectionColor = new Color(1, .4f, .1f, .3f);
            dialog.address.lineType = InputField.LineType.SingleLine;
            dialog.address.characterLimit = 15;
            Label("Text_Help", panel, font, "Use the address shown on the host’s room screen.\nBoth players must be on the same local network.", new Vector2(0, -95), new Vector2(830, 60), 17);
            dialog.message = Label("Text_Message", panel, font, "", new Vector2(0, -155), new Vector2(830, 50), 17);
            dialog.message.color = new Color(.65f, .18f, .05f);
            ActionButton(panel, font, "Button_Cancel", "← CANCEL", new Vector2(-260, -231), new Vector2(310, 80), paper, dialog.Close);
            ActionButton(panel, font, "Button_Connect", "CONNECT →", new Vector2(175, -231), new Vector2(480, 80), orange, dialog.Submit);
            ActionButton(panel, font, "Button_Close", "×", new Vector2(409, 293), new Vector2(45, 45), paper, dialog.Close);
            Box("Image_FooterRule", panel, new Vector2(0, -298), new Vector2(830, 1), ink);
            Label("Text_Footer", panel, font, "ESC CLOSE   /   ENTER CONNECT                         LOCAL NETWORK ONLY", new Vector2(0, -323), new Vector2(830, 30), 14);
            return dialog;
        }

        static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static void ActionButton(Transform panel, Font font, string name, string caption, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
        {
            Box("Image_" + name + "Shadow", panel, position + new Vector2(5, -5), size, ink);
            var image = Box(name, panel, position, size, color);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .83f, .65f);
            colors.pressedColor = new Color(.85f, .7f, .55f);
            button.colors = colors;
            var border = image.gameObject.AddComponent<Outline>();
            border.effectColor = ink;
            border.effectDistance = new Vector2(2, -2);
            var label = Label("Text_Label", image.transform, font, caption, Vector2.zero, size - new Vector2(10, 4), size.y < 50 ? 30 : 32);
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            if (size.y > 50 && headingFont != null) { label.font = headingFont; label.fontStyle = FontStyle.Normal; }
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == address.gameObject)
                Submit();
        }

        public void Open()
        {
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            backgroundControls = transform.parent.GetComponentsInChildren<Selectable>()
                .Where(control => control.interactable && !control.transform.IsChildOf(transform)).ToArray();
            foreach (var control in backgroundControls) control.interactable = false;
            message.text = "";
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
                message.text = "Enter a valid IPv4 address, e.g. 192.168.0.10.";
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
            text.color = ink;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }
    }
}
