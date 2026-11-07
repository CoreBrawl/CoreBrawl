using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class ModeSelectionScreen : MonoBehaviour
    {
        public Text status;
        public GameObject lanPage;
        public Text lanStatus;
        public Sprite joinDialogButtonSprite;
        LanJoinDialog joinDialog;
        public bool IsJoinDialogOpen => joinDialog != null && joinDialog.gameObject.activeSelf;
        public bool IsLanVisible => lanPage != null && lanPage.activeSelf;
        public void SelectTraining() { status.text = "TRAINING — COM BATTLE COMING NEXT"; }
        public void SelectMultiplayer()
        {
            if (lanPage == null) return;
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject == lanPage);
            lanStatus.text = "LOCAL NETWORK ONLY";
        }
        public void ReturnToModes()
        {
            CloseJoinDialog();
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject != lanPage);
        }
        // shortcut: room actions show feedback until the LAN lobby is connected.
        public void CreateRoom() { lanStatus.text = "CREATE ROOM — LOBBY COMING NEXT"; }
        public void JoinRoom()
        {
            if (IsJoinDialogOpen) return;
            if (joinDialog == null)
            {
                var paper = lanPage.transform.Find("Image_LanBackground")?.GetComponent<Image>();
                joinDialog = LanJoinDialog.Create(lanPage.transform, status.font, paper != null ? paper.sprite : null);
            }
            joinDialog.Open();
        }
        public void CloseJoinDialog() { if (joinDialog != null) joinDialog.Close(); }
    }
}
