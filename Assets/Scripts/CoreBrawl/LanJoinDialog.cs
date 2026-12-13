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

        static readonly Color ink = new Color(.09f, .09f, .075f);

        public static LanJoinDialog Create(Transform parent, Font font)
        {
            var root = Rect("Panel_JoinDialog", parent, Vector2.zero, Vector2.zero);
            root.gameObject.SetActive(false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            var dialog = root.gameObject.AddComponent<LanJoinDialog>();
            root.gameObject.AddComponent<Image>().color = new Color(.035f, .03f, .025f, .82f);
            var panel = Picture("Panel_Paper", root, "LanDialog/Image_JoinPaper", Vector2.zero, new Vector2(1040, 780)).rectTransform;
            var field = Box("Image_IPAddress", panel, new Vector2(0, -46), new Vector2(850, 104), new Color(1, .97f, .87f, .65f)).rectTransform;
            var frame = Box("Image_InkFrame", field, Vector2.zero, new Vector2(864, 112), Color.white);
            frame.sprite = Resources.LoadAll<Sprite>("CharacterSelect/Image_PlayerSlotFrame").First(s => s.name == "Image_PlayerSlotFrame");
            frame.raycastTarget = false;
            dialog.address = field.gameObject.AddComponent<InputField>();
            dialog.address.targetGraphic = field.GetComponent<Image>();
            dialog.address.transition = Selectable.Transition.None;
            dialog.address.textComponent = Label("Text_Address", field, font, "", new Vector2(0, 0), new Vector2(786, 80), 42);
            var placeholder = Label("Text_Placeholder", field, font, "192.168.0.10", new Vector2(0, 0), new Vector2(786, 80), 42);
            placeholder.color = new Color(.58f, .55f, .49f);
            dialog.address.placeholder = placeholder;
            dialog.address.caretColor = ink;
            dialog.address.customCaretColor = true;
            dialog.address.selectionColor = new Color(1, .4f, .1f, .3f);
            dialog.address.lineType = InputField.LineType.SingleLine;
            dialog.address.characterLimit = 15;
            Label("Text_Help", panel, font, "SAME NETWORK. SAME FIGHT.", new Vector2(0, -123), new Vector2(850, 32), 21);
            dialog.message = Label("Text_Message", panel, font, "", new Vector2(0, -169), new Vector2(850, 62), 22);
            dialog.message.color = new Color(.65f, .18f, .05f);
            ActionButton(panel, "Button_Cancel", "CharacterSelect/Image_BackButton", new Vector2(-270, -260), new Vector2(310, 105), dialog.Close);
            ActionButton(panel, "Button_Connect", "LanDialog/Image_ConnectButton", new Vector2(215, -260), new Vector2(440, 135), dialog.Submit);
            var close = Box("Button_Close", panel, new Vector2(455, 332), new Vector2(52, 52), Color.clear);
            close.gameObject.AddComponent<Button>().onClick.AddListener(dialog.Close);
            var cross = Label("Text_Close", close.transform, font, "×", Vector2.zero, new Vector2(52, 52), 40);
            cross.alignment = TextAnchor.MiddleCenter;
            Label("Text_Footer", panel, font, "ESC  BACK     /     ENTER  CONNECT", new Vector2(0, -337), new Vector2(850, 28), 18).alignment = TextAnchor.MiddleCenter;
            return dialog;
        }

        static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static Image Picture(string name, Transform parent, string resource, Vector2 position, Vector2 size)
        {
            var image = Box(name, parent, position, size, Color.white);
            image.sprite = Resources.LoadAll<Sprite>(resource).First(s => s.name == resource.Substring(resource.LastIndexOf('/') + 1));
            return image;
        }

        static void ActionButton(Transform panel, string name, string resource, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var image = Picture(name, panel, resource, position, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.clear;
            outline.effectDistance = new Vector2(2, -2);
            var hover = image.gameObject.AddComponent<MenuHoverEffect>();
            hover.border = image; hover.glow = outline; hover.posterStyle = true;
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == address.gameObject)
            {
                UiSounds.Play(UiSound.Confirm);
                Submit();
            }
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
