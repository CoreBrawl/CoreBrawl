using Unity.Netcode;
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
        public Text address, addressTitle, playerCount;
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
            addressTitle.text=lobby.IsServer?"HOST IP / JOIN ADDRESS":"CONNECTION";
            address.text=lobby.IsServer?string.Join("\n",ConnectionManager.Instance.LocalAddresses):"LAN CONNECTED";
            if(string.IsNullOrEmpty(address.text)) address.text="NO LAN ADDRESS";
            playerCount.text=lobby.Slots.Count+" / 4";
        }
    }
}
