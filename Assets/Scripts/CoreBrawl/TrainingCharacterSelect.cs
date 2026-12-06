using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class TrainingCharacterSelect : MonoBehaviour
    {
        [Header("Player selection")]
        public GameObject kainArtwork;
        public GameObject vesperArtwork;
        public GameObject readyStamp;
        public GameObject portraitSelected;
        public GameObject vesperPortraitSelected;
        public GameObject kainName;
        public GameObject vesperName;
        public GameObject selecting;

        [Header("Start button")]
        public Button startButton;
        public Sprite startEnabled;
        public Sprite startDisabled;

        TrainingRoom room;
        int previewJob = -1;

        public void Initialize(TrainingRoom owner) { room = owner; Refresh(); }
        public void PreviewKain() { previewJob = 0; Refresh(); }
        public void PreviewVesper() { previewJob = ArenaSimulation.VesperJob; Refresh(); }
        public void EndPreview() { if (previewJob == 0) ClearPreview(); }
        public void EndVesperPreview() { if (previewJob == ArenaSimulation.VesperJob) ClearPreview(); }
        void ClearPreview() { previewJob = -1; Refresh(); }
        void OnDisable() { previewJob = -1; }

        public void SelectKain() { if (room != null) room.ToggleWarriorSelection(); }
        public void SelectVesper() { if (room != null) room.ToggleVesperSelection(); }
        public void Back() { if (room != null) room.Close(); }
        public void StartTraining()
        {
            if (room == null || !room.SelectionReady) return;
            room.EnterRoom();
        }

        public void Refresh()
        {
            if (room == null) return;
            int selected = room.SelectedJob;
            int shown = selected >= 0 ? selected : previewJob;
            bool showKain = shown == 0;
            bool showVesper = shown == ArenaSimulation.VesperJob && room.VesperReady;
            kainArtwork.SetActive(showKain);
            kainName.SetActive(showKain);
            vesperArtwork.SetActive(showVesper);
            vesperName.SetActive(showVesper);
            portraitSelected.SetActive(selected == 0);
            vesperPortraitSelected.SetActive(selected == ArenaSimulation.VesperJob);
            readyStamp.SetActive(room.SelectionReady);
            selecting.SetActive(!showKain && !showVesper);
            startButton.interactable = room.SelectionReady;
            startButton.image.sprite = startButton.interactable ? startEnabled : startDisabled;
        }
    }
}
