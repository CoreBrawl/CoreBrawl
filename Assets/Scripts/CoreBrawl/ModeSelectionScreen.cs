using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class ModeSelectionScreen : MonoBehaviour
    {
        public Text status;
        public GameObject lanPage;
        public Text lanStatus;
        LanJoinDialog joinDialog;
        public bool IsJoinDialogOpen => joinDialog != null && joinDialog.gameObject.activeSelf;
        public bool IsLanVisible => lanPage != null && lanPage.activeSelf;
        public void SelectTraining() { status.text = "훈련장 선택됨 · COM 전투 연결은 다음 단계에서 진행합니다"; }
        public void SelectMultiplayer()
        {
            if (lanPage == null) return;
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject == lanPage);
            lanStatus.text = "같은 로컬 네트워크에서 함께 플레이하세요";
        }
        public void ReturnToModes()
        {
            CloseJoinDialog();
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject != lanPage);
        }
        // shortcut: room actions show feedback until the LAN lobby is connected.
        public void CreateRoom() { lanStatus.text = "방 만들기 선택됨 · 대기실 연결은 다음 단계에서 진행합니다"; }
        public void JoinRoom()
        {
            if (IsJoinDialogOpen) return;
            if (joinDialog == null)
            {
                var back = lanPage.transform.Find("Back to Modes").GetComponent<MenuHoverEffect>();
                joinDialog = LanJoinDialog.Create(lanPage.transform, status.font, back.border.sprite);
            }
            joinDialog.Open();
        }
        public void CloseJoinDialog() { if (joinDialog != null) joinDialog.Close(); }
    }
}
