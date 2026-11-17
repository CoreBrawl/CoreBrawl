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

        public void Initialize(TrainingRoom owner) { room = owner; Refresh(); }
        public void PreviewKain() { previewing = true; Refresh(); }
        public void EndPreview() { previewing = false; Refresh(); }
        void OnDisable() { previewing = false; }
        public void SelectKain() { if (room != null) room.ToggleWarriorSelection(); }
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
            kainArtwork.SetActive(selected || previewing);
            readyStamp.SetActive(selected);
            portraitSelected.SetActive(selected);
            kainName.SetActive(selected || previewing);
            selecting.SetActive(!selected && !previewing);
            startButton.interactable = selected && room.InkAssetsReady;
            startButton.image.sprite = startButton.interactable ? startEnabled : startDisabled;
        }
    }
}
