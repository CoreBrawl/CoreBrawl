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
        public Text help;
        TrainingRoom room;

        public void Initialize(TrainingRoom owner) { room = owner; Refresh(); }
        public void PreviewKain() { if (room != null) { kainArtwork.SetActive(true); kainName.SetActive(true); } }
        public void EndPreview() { Refresh(); }
        public void SelectKain() { if (room != null) room.SelectWarrior(); }
        public void Back() { if (room != null) room.Close(); }
        public void StartTraining()
        {
            if (room == null || !room.WarriorSelected || !room.InkAssetsReady) return;
            room.EnterRoom();
        }
        public void Refresh()
        {
            if (room == null) return;
            bool selected = room.WarriorSelected;
            kainArtwork.SetActive(selected);
            readyStamp.SetActive(selected);
            portraitSelected.SetActive(selected);
            kainName.SetActive(selected);
            selecting.SetActive(!selected);
            startButton.interactable = selected && room.InkAssetsReady;
            startButton.image.sprite = startButton.interactable ? startEnabled : startDisabled;
            help.text = !room.InkAssetsReady ? "TRAINING ASSETS MISSING"
                : selected ? "READY  /  ENTER TO START" : "SELECT KAIN  /  CLICK PORTRAIT OR PRESS 1";
        }
    }
}
