using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class TrainingCharacterSelect : MonoBehaviour
    {
        [Header("Player selection")]
        public GameObject kainArtwork;
        public GameObject readyStamp;
        public GameObject portraitSelected;
        public GameObject kainName;
        public GameObject selecting;
        [Header("Start button")]
        public Button startButton;
        public Sprite startEnabled;
        public Sprite startDisabled;
        TrainingRoom room;
        bool previewing;
        GameObject vesperPreview;
        Image vesperButton;
        Sprite vesperPortrait;
        static readonly Color vesperAccent = new Color(.16f,.72f,.59f);

        public void Initialize(TrainingRoom owner)
        {
            room = owner;
            Refresh();
        }

        void AddVesperTile()
        {
            vesperPortrait = room.CreateVesperPortrait();
            var kainTile = (RectTransform)portraitSelected.transform.parent;
            var content = kainTile.parent;
            var tile = Rect("Button_Vesper",content,715,570,110,110);
            vesperButton = tile.gameObject.AddComponent<Image>();
            vesperButton.color = new Color(.10f,.13f,.12f);
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = vesperButton;
            button.onClick.AddListener(room.ToggleVesperSelection);
            var portrait = Rect("Image_Vesper",tile,5,0,100,92).gameObject.AddComponent<Image>();
            portrait.sprite = vesperPortrait;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            Label("Text_Vesper",tile,"2  VESPER",0,83,110,26,15,Color.white,TextAnchor.MiddleCenter);
            var kainButton = kainTile.GetComponent<Button>();
            var nav = button.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = kainButton;
            nav.selectOnRight = startButton;
            nav.selectOnUp = startButton;
            button.navigation = nav;

            var panel = Rect("Panel_VesperPreview",content,84,114,547,218);
            vesperPreview = panel.gameObject;
            var backing = panel.gameObject.AddComponent<Image>();
            backing.color = new Color(.075f,.105f,.10f);
            backing.raycastTarget = false;
            var full = Rect("Image_VesperPreview",panel,43,8,193,200).gameObject.AddComponent<Image>();
            full.sprite = vesperPortrait;
            full.preserveAspect = true;
            full.raycastTarget = false;
            Label("Text_VesperName",panel,"VESPER",245,24,285,45,34,vesperAccent,TextAnchor.MiddleLeft);
            Label("Text_VesperMoves",panel,"J  쌍단검 2연격\nK  표식 투척 / 재입력으로 후방 침투\nI  교차 봉인 / 표식 소모로 강화",245,80,294,111,16,Color.white,TextAnchor.UpperLeft);
        }

        static RectTransform Rect(string name,Transform parent,float x,float y,float width,float height)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        static void Label(string name,Transform parent,string value,float x,float y,float width,float height,int size,Color color,TextAnchor alignment)
        {
            var label = Rect(name,parent,x,y,width,height).gameObject.AddComponent<Text>();
            label.font = Resources.Load<Font>("Training/Font_Training");
            label.fontStyle = FontStyle.Bold;
            label.text = value; label.fontSize = size; label.color = color;
            label.alignment = alignment; label.raycastTarget = false;
        }

        void OnDestroy()
        {
            if (vesperPortrait == null) return;
            if (Application.isPlaying) Destroy(vesperPortrait);
            else DestroyImmediate(vesperPortrait);
        }

        public void PreviewKain() { previewing = true; Refresh(); }
        public void EndPreview() { previewing = false; Refresh(); }
        void OnDisable() { previewing = false; }
        public void SelectKain() { if (room != null) room.ToggleWarriorSelection(); }
        public void Back() { if (room != null) room.Close(); }
        public void StartTraining()
        {
            if (room == null || !room.SelectionReady) return;
            room.EnterRoom();
        }
        public void Refresh()
        {
            if (room == null) return;
            if (vesperButton == null && room.VesperReady) AddVesperTile();
            bool selected = room.WarriorSelected;
            bool vesperSelected = room.SelectedJob == ArenaSimulation.VesperJob;
            if (vesperPreview != null) vesperPreview.SetActive(vesperSelected);
            if (vesperButton != null) vesperButton.color = vesperSelected ? new Color(.15f,.42f,.35f) : new Color(.10f,.13f,.12f);
            bool showKain = !vesperSelected && (selected || previewing);
            kainArtwork.SetActive(showKain);
            readyStamp.SetActive(selected);
            portraitSelected.SetActive(selected);
            kainName.SetActive(showKain);
            selecting.SetActive(!selected && !previewing && !vesperSelected);
            startButton.interactable = room.SelectionReady;
            startButton.image.sprite = startButton.interactable ? startEnabled : startDisabled;
        }
    }
}
