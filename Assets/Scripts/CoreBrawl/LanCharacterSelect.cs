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
        public GameObject[] vesperArtwork, vesperNames;
        public GameObject[] orinArtwork, orinNames;
        public GameObject[] ruanArtwork, ruanNames;
        public GameObject[] taekArtwork, taekNames;
        public Text[] captions;
        public GameObject[] hostBadges, youBadges;
        [Header("Selection and match start")]
        public GameObject selected, vesperSelected, orinSelected, ruanSelected, taekSelected;
        public Button startButton;
        public Sprite startEnabled, startDisabled;
        [Header("IP image lettering below crown")]
        public RectTransform address;
        Sprite[] digits;
        string displayedAddress;
        float nextAddressRefresh;
        Canvas canvas;
        CanvasGroup inputGroup;
        int preview = -1;
        void Awake() { canvas=GetComponent<Canvas>(); inputGroup=gameObject.AddComponent<CanvasGroup>(); }
        void Update()
        {
            var lobby=LobbyManager.Instance;
            canvas.enabled=lobby!=null && lobby.IsSpawned && !lobby.MatchRunning.Value;
            inputGroup.interactable=inputGroup.blocksRaycasts=canvas.enabled;
            if(!canvas.enabled) { preview=-1; return; }
            Refresh();
            var k=Keyboard.current;
            if(k==null || !Application.isFocused) return;
            if(k.escapeKey.wasPressedThisFrame) { UiSounds.Play(UiSound.Back); Back(); return; }
            if(k.digit1Key.wasPressedThisFrame) { UiSounds.Play(UiSound.Click); SelectKain(); }
            if(k.digit2Key.wasPressedThisFrame) { UiSounds.Play(UiSound.Click); SelectVesper(); }
            if(k.digit3Key.wasPressedThisFrame) { UiSounds.Play(UiSound.Click); SelectOrin(); }
            if(k.digit4Key.wasPressedThisFrame) { UiSounds.Play(UiSound.Click); SelectRuan(); }
            if(k.digit5Key.wasPressedThisFrame) { UiSounds.Play(UiSound.Click); SelectTaek(); }
        }
        public void PreviewKain() => preview=LobbyRules.Kain;
        public void PreviewVesper() => preview=LobbyRules.Vesper;
        public void PreviewOrin() => preview=LobbyRules.Orin;
        public void PreviewRuan() => preview=LobbyRules.Ruan;
        public void PreviewTaek() => preview=LobbyRules.Taek;
        public void EndPreview() { if(preview==LobbyRules.Kain) preview=-1; }
        public void EndVesperPreview() { if(preview==LobbyRules.Vesper) preview=-1; }
        public void EndOrinPreview() { if(preview==LobbyRules.Orin) preview=-1; }
        public void EndRuanPreview() { if(preview==LobbyRules.Ruan) preview=-1; }
        public void EndTaekPreview() { if(preview==LobbyRules.Taek) preview=-1; }
        void OnDisable() => preview=-1;
        public void SelectKain() => SelectFighter(LobbyRules.Kain);
        public void SelectVesper() => SelectFighter(LobbyRules.Vesper);
        public void SelectOrin() => SelectFighter(LobbyRules.Orin);
        public void SelectRuan() => SelectFighter(LobbyRules.Ruan);
        public void SelectTaek() => SelectFighter(LobbyRules.Taek);
        void SelectFighter(int job)
        {
            var lobby=LobbyManager.Instance;
            if(lobby==null || !lobby.IsSpawned || lobby.MatchRunning.Value) return;
            foreach(var seat in lobby.Slots)
                if(seat.ClientId==NetworkManager.Singleton.LocalClientId) { lobby.RequestSelectFighterRpc(job,!seat.Ready || seat.JobId!=job); return; }
        }
        public void StartMatch() { if(LobbyManager.Instance!=null && LobbyManager.Instance.CanStart) LobbyManager.Instance.RequestStartRpc(); }
        public void Back() { ConnectionManager.Instance.Leave(); }
        void Refresh()
        {
            var lobby=LobbyManager.Instance;
            int confirmedJob=-1;
            for(int i=0;i<4;i++)
            {
                bool filled=false, confirmed=false, mine=false;
                int job=-1;
                foreach(var seat in lobby.Slots) if(seat.Slot==i)
                { filled=true; job=seat.JobId; confirmed=seat.Ready; mine=seat.ClientId==NetworkManager.Singleton.LocalClientId; }
                int shown=confirmed ? job : mine ? preview : -1;
                artwork[i].SetActive(shown==LobbyRules.Kain); names[i].SetActive(shown==LobbyRules.Kain);
                vesperArtwork[i].SetActive(shown==LobbyRules.Vesper); vesperNames[i].SetActive(shown==LobbyRules.Vesper);
                orinArtwork[i].SetActive(shown==LobbyRules.Orin); orinNames[i].SetActive(shown==LobbyRules.Orin);
                ruanArtwork[i].SetActive(shown==LobbyRules.Ruan); ruanNames[i].SetActive(shown==LobbyRules.Ruan);
                taekArtwork[i].SetActive(shown==LobbyRules.Taek); taekNames[i].SetActive(shown==LobbyRules.Taek);
                ready[i].SetActive(confirmed); waiting[i].SetActive(!filled);
                captions[i].text=!filled?"WAITING FOR CONNECTION":"";
                hostBadges[i].SetActive(filled && i==0);
                youBadges[i].SetActive(mine);
                if(mine && confirmed) confirmedJob=job;
            }
            selected.SetActive(confirmedJob==LobbyRules.Kain);
            vesperSelected.SetActive(confirmedJob==LobbyRules.Vesper);
            orinSelected.SetActive(confirmedJob==LobbyRules.Orin);
            ruanSelected.SetActive(confirmedJob==LobbyRules.Ruan);
            taekSelected.SetActive(confirmedJob==LobbyRules.Taek);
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
