using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public enum UiSound { Hover, Click, Confirm, Back }

    // Menu sounds for every uGUI button in every scene, plus a Play entry point for IMGUI buttons.
    public sealed class UiSounds : MonoBehaviour
    {
        public const string Folder = "Audio/UI/";
        public static readonly string[] Clips = { "UI_Hover", "UI_Click", "UI_Confirm", "UI_Back" };
        // Built for the title's 2.6 s tear (Tools/Audio/build_game_audio.py paper_tear).
        public const string PaperTear = "UI_PaperTear";
        public const float PaperTearSeconds = 2.6f;
        static readonly string[] confirmWords = { "start", "create", "join", "connect", "rematch", "replay", "host" };
        static readonly string[] backWords = { "back", "return", "esc", "cancel", "leave", "close", "select", "선택" };
        const float Volume = .55f;

        static UiSounds instance;
        static bool quitting;
        readonly AudioClip[] clips = new AudioClip[Clips.Length];
        AudioSource source, tearSource;
        float lastHover = -1, nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
        }

        static void MarkQuitting() => quitting = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => _ = Instance;

        static UiSounds Instance
        {
            get
            {
                if (instance != null || quitting || !Application.isPlaying) return instance;
                instance = new GameObject("Audio_UiSounds").AddComponent<UiSounds>();
                DontDestroyOnLoad(instance.gameObject);
                instance.source = instance.gameObject.AddComponent<AudioSource>();
                instance.source.playOnAwake = false;
                instance.source.ignoreListenerPause = true;
                // The tear keeps its own pitch while hover ticks retune the shared source.
                instance.tearSource = instance.gameObject.AddComponent<AudioSource>();
                instance.tearSource.playOnAwake = false;
                for (int i = 0; i < Clips.Length; i++) instance.clips[i] = Resources.Load<AudioClip>(Folder + Clips[i]);
                return instance;
            }
        }

        public static void Play(UiSound sound)
        {
            var ui = Instance;
            if (ui == null) return;
            if (sound == UiSound.Hover)
            {
                // Sweeping across several buttons should tick, not buzz.
                if (Time.unscaledTime - ui.lastHover < .06f) return;
                ui.lastHover = Time.unscaledTime;
            }
            var clip = ui.clips[(int)sound];
            if (clip == null) return;
            ui.source.pitch = sound == UiSound.Hover ? Random.Range(.95f, 1.08f) : Random.Range(.98f, 1.02f);
            ui.source.PlayOneShot(clip, sound == UiSound.Hover ? Volume * .6f : Volume);
        }

        /// <summary>Plays the title tear sound stretched to the transition's length.</summary>
        public static void PlayPaperTear(float seconds)
        {
            var ui = Instance;
            if (ui == null) return;
            var clip = Resources.Load<AudioClip>(Folder + PaperTear);
            if (clip == null) return;
            ui.tearSource.pitch = Mathf.Clamp(PaperTearSeconds / Mathf.Max(seconds, .01f), .7f, 1.4f);
            ui.tearSource.PlayOneShot(clip, Volume * 1.3f);
        }

        /// <summary>Picks the sound for a button from its object name or label.</summary>
        public static UiSound Classify(string label)
        {
            string key = label.ToLowerInvariant();
            foreach (string word in backWords) if (key.Contains(word)) return UiSound.Back;
            foreach (string word in confirmWords) if (key.Contains(word)) return UiSound.Confirm;
            return UiSound.Click;
        }

        void Update()
        {
            // Screens and dialogs are built at runtime, so keep picking up new buttons.
            // Battles draw everything with IMGUI, so there is nothing new to pick up mid-fight.
            if (Time.unscaledTime < nextScan || TrainingRoom.Instance != null && TrainingRoom.Instance.InArena) return;
            nextScan = Time.unscaledTime + .5f;
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (button.GetComponent<UiButtonSound>() == null) button.gameObject.AddComponent<UiButtonSound>();
        }
    }
}
