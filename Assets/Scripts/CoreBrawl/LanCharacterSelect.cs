using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class LanCharacterSelect : MonoBehaviour
    {
        [Header("Four player slots")]
        public GameObject[] artwork, names, ready, waiting;
        public Text[] captions;
        public GameObject[] hostBadges, youBadges;
        [Header("Selection and match start")]
        public GameObject selected;
        public Button startButton;
        public Sprite startEnabled, startDisabled;
        [Header("IP image lettering below crown")]
        public RectTransform address;
        Sprite[] digits;
        string displayedAddress;
        float nextAddressRefresh;
        Canvas canvas;
        CanvasGroup inputGroup;
        bool preview;
        void Awake() { canvas=GetComponent<Canvas>(); inputGroup=gameObject.AddComponent<CanvasGroup>(); }
        void Update()
        {
            var lobby=LobbyManager.Instance;
            canvas.enabled=lobby!=null && lobby.IsSpawned && !lobby.MatchRunning.Value;
            inputGroup.interactable=inputGroup.blocksRaycasts=canvas.enabled;
            if(!canvas.enabled) return;
            Refresh();
            var k=Keyboard.current;
            if(k==null || !Application.isFocused) return;
            if(k.escapeKey.wasPressedThisFrame) Back();
            if(k.digit1Key.wasPressedThisFrame) SelectKain();
        }
        public void PreviewKain() { preview=true; }
        public void EndPreview() { preview=false; }
        void OnDisable() { preview=false; }
        public void SelectKain()
        {
            var lobby=LobbyManager.Instance;
            if(lobby==null || !lobby.IsSpawned || lobby.MatchRunning.Value) return;
            foreach(var seat in lobby.Slots)
                if(seat.ClientId==NetworkManager.Singleton.LocalClientId) { lobby.RequestSelectKainRpc(!seat.Ready); return; }
        }
        public void StartMatch() { if(LobbyManager.Instance!=null && LobbyManager.Instance.CanStart) LobbyManager.Instance.RequestStartRpc(); }
        public void Back() { ConnectionManager.Instance.Leave(); }
        void Refresh()
        {
            var lobby=LobbyManager.Instance;
            bool mineReady=false;
            for(int i=0;i<4;i++)
            {
                bool filled=false, confirmed=false, mine=false;
                foreach(var seat in lobby.Slots) if(seat.Slot==i)
                { filled=true; confirmed=seat.Ready; mine=seat.ClientId==NetworkManager.Singleton.LocalClientId; }
                bool show=filled && (confirmed || mine && preview);
                artwork[i].SetActive(show); names[i].SetActive(show);
                ready[i].SetActive(confirmed); waiting[i].SetActive(!filled);
                captions[i].text=!filled?"WAITING FOR CONNECTION":"";
                hostBadges[i].SetActive(filled && i==0);
                youBadges[i].SetActive(mine);
                if(mine) mineReady=confirmed;
            }
            selected.SetActive(mineReady);
            startButton.interactable=lobby.CanStart;
            startButton.image.sprite=startButton.interactable?startEnabled:startDisabled;
            if(Time.unscaledTime>=nextAddressRefresh)
            {
                nextAddressRefresh=Time.unscaledTime+1;
                RefreshAddress(lobby.IsServer ? string.Join("\n",ConnectionManager.Instance.LocalAddresses)
                    : NetworkManager.Singleton.GetComponent<UnityTransport>().ConnectionData.Address);
            }
        }
        void RefreshAddress(string value)
        {
            if(value==displayedAddress) return;
            displayedAddress=value;
            foreach(Transform child in address) Destroy(child.gameObject);
            if(string.IsNullOrEmpty(value)) return;
            if(digits==null) digits=Resources.LoadAll<Sprite>("BattleHud/Image_Numbers");
            string[] lines=value.Split('\n');
            float rowHeight=address.rect.height/lines.Length;
            for(int row=0;row<lines.Length;row++)
            {
                string line=lines[row];
                float height=Mathf.Min(rowHeight,address.rect.width/BattleHudArt.Width(line,1));
                float x=(address.rect.width-BattleHudArt.Width(line,height))*.5f;
                foreach(char c in line)
                {
                    int index=BattleHudArt.characters.IndexOf(c);
                    var sprite=System.Array.Find(digits,s=>s.name=="Glyph_"+index);
                    if(sprite==null) continue;
                    float advance=(c=='.'?.22f:.62f)*height;
                    float h=c=='.'?height*.16f:height;
                    float w=Mathf.Min(advance*.94f,h*sprite.rect.width/sprite.rect.height);
                    var go=new GameObject("Image_AddressGlyph",typeof(RectTransform),typeof(Image));
                    go.transform.SetParent(address,false);
                    var rect=(RectTransform)go.transform;
                    rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
                    rect.anchoredPosition=new Vector2(x+(advance-w)*.5f,-row*rowHeight-height+h);
                    rect.sizeDelta=new Vector2(w,h);
                    var image=go.GetComponent<Image>(); image.sprite=sprite; image.color=new Color(.08f,.07f,.06f); image.raycastTarget=false;
                    x+=advance;
                }
            }
        }

    }
}
