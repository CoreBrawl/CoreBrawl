using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class TrainingCharacterSelect : MonoBehaviour
    {
        [Header("Player selection")]
        public GameObject kainArtwork;
        public GameObject vesperArtwork;
        public GameObject orinArtwork;
        public GameObject ruanArtwork;
        public GameObject taekArtwork;
        public GameObject readyStamp;
        public GameObject portraitSelected;
        public GameObject vesperPortraitSelected;
        public GameObject orinPortraitSelected;
        public GameObject ruanPortraitSelected;
        public GameObject taekPortraitSelected;
        public GameObject kainName;
        public GameObject vesperName;
        public GameObject orinName;
        public GameObject ruanName;
        public GameObject taekName;
        public GameObject selecting;

        [Header("Optional COM slots (P3, P4)")]
        public GameObject[] emptySlots;
        public GameObject[] comSlots;

        [Header("Start button")]
        public Button startButton;
        public Sprite startEnabled;
        public Sprite startDisabled;

        TrainingRoom room;
        int previewJob = -1;

        public void Initialize(TrainingRoom owner) { room = owner; Refresh(); }
        public void PreviewKain() { previewJob = 0; Refresh(); }
        public void PreviewVesper() { previewJob = ArenaSimulation.VesperJob; Refresh(); }
        public void PreviewOrin() { previewJob = ArenaSimulation.OrinJob; Refresh(); }
        public void EndOrinPreview() { if (previewJob == ArenaSimulation.OrinJob) ClearPreview(); }
        public void PreviewRuan() { previewJob = ArenaSimulation.RuanJob; Refresh(); }
        public void EndRuanPreview() { if (previewJob == ArenaSimulation.RuanJob) ClearPreview(); }
        public void PreviewTaek() { previewJob = ArenaSimulation.TaekJob; Refresh(); }
        public void EndTaekPreview() { if (previewJob == ArenaSimulation.TaekJob) ClearPreview(); }
        public void EndPreview() { if (previewJob == 0) ClearPreview(); }
        public void EndVesperPreview() { if (previewJob == ArenaSimulation.VesperJob) ClearPreview(); }
        void ClearPreview() { previewJob = -1; Refresh(); }
        void OnDisable() { previewJob = -1; }

        public void SelectKain() { if (room != null) room.ToggleWarriorSelection(); }
        public void SelectVesper() { if (room != null) room.ToggleVesperSelection(); }
        public void SelectOrin() { if (room != null) room.ToggleOrinSelection(); }
        public void SelectRuan() { if (room != null) room.ToggleRuanSelection(); }
        public void SelectTaek() { if (room != null) room.ToggleTaekSelection(); }
        public void Back() { if (room != null) room.Close(); }
        public void AddCom3() => SetCom(0, true);
        public void AddCom4() => SetCom(1, true);
        public void RemoveCom3() => SetCom(0, false);
        public void RemoveCom4() => SetCom(1, false);

        void SetCom(int index, bool occupied)
        {
            if (room == null || room.InArena || comSlots[index].activeSelf == occupied) return;
            comSlots[index].SetActive(occupied);
            emptySlots[index].SetActive(!occupied);
            if (room.SelectionReady) startButton.Select();
            else (occupied ? comSlots[index] : emptySlots[index]).GetComponentInChildren<Button>().Select();
        }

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
            bool showOrin = shown == ArenaSimulation.OrinJob && room.OrinReady;
            bool showRuan = shown == ArenaSimulation.RuanJob && room.RuanReady;
            bool showTaek = shown == ArenaSimulation.TaekJob && room.TaekReady;
            kainArtwork.SetActive(showKain);
            kainName.SetActive(showKain);
            vesperArtwork.SetActive(showVesper);
            vesperName.SetActive(showVesper);
            orinArtwork.SetActive(showOrin);
            orinName.SetActive(showOrin);
            ruanArtwork.SetActive(showRuan);
            ruanName.SetActive(showRuan);
            taekArtwork.SetActive(showTaek);
            taekName.SetActive(showTaek);
            portraitSelected.SetActive(selected == 0);
            vesperPortraitSelected.SetActive(selected == ArenaSimulation.VesperJob);
            orinPortraitSelected.SetActive(selected == ArenaSimulation.OrinJob);
            ruanPortraitSelected.SetActive(selected == ArenaSimulation.RuanJob);
            taekPortraitSelected.SetActive(selected == ArenaSimulation.TaekJob);
            readyStamp.SetActive(room.SelectionReady);
            selecting.SetActive(!showKain && !showVesper && !showOrin && !showRuan && !showTaek);
            startButton.interactable = room.SelectionReady;
            startButton.image.sprite = startButton.interactable ? startEnabled : startDisabled;
        }
    }
}
