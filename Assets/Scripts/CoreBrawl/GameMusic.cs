using UnityEngine;

namespace CoreBrawl
{
    // Background music that survives scene loads and crossfades between tracks in Resources/Audio/Music.
    public sealed class GameMusic : MonoBehaviour
    {
        public const string Folder = "Audio/Music/";
        public const string Title = "BGM_Title", Battle = "BGM_Battle", Victory = "BGM_Victory", Results = "BGM_Results";
        public static readonly string[] Tracks = { Title, Battle, Victory, Results };
        const float Volume = .45f;

        static GameMusic instance;
        static bool quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
        }

        static void MarkQuitting() => quitting = true;
        readonly AudioSource[] decks = new AudioSource[2];
        int active;
        string current, requested, queued;
        float fadeSpeed = 1, startedAt;

        static GameMusic Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = new GameObject("Audio_GameMusic").AddComponent<GameMusic>();
                DontDestroyOnLoad(instance.gameObject);
                for (int i = 0; i < instance.decks.Length; i++)
                {
                    var deck = instance.gameObject.AddComponent<AudioSource>();
                    deck.playOnAwake = false;
                    deck.volume = 0;
                    deck.ignoreListenerPause = true;
                    instance.decks[i] = deck;
                }
                return instance;
            }
        }

        /// <summary>Crossfades to a track; playing the current track again keeps it going. A missing track fades out.
        /// <paramref name="then"/> starts (looping) when a non-looping track ends.</summary>
        public static void Play(string track, bool loop = true, float fade = 1, string then = null)
        {
            if (quitting || !Application.isPlaying) return;
            var music = Instance;
            if (music.requested == track) return;
            var clip = Resources.Load<AudioClip>(Folder + track);
            // Skip straight to the follow-up so the decks flip only once.
            if (clip == null && then != null) { Play(then); return; }
            music.requested = track;
            music.queued = then;
            music.startedAt = Time.unscaledTime;
            music.current = clip != null ? track : null;
            music.fadeSpeed = 1 / Mathf.Max(fade, .01f);
            music.active = 1 - music.active;
            var deck = music.decks[music.active];
            deck.Stop();
            if (clip == null) return;
            deck.clip = clip;
            deck.loop = loop;
            deck.volume = 0;
            deck.Play();
            if (LanSmokeRunner.Active) Debug.Log($"[LAN audio] BGM {track}");
        }

        public static void Stop(float fade = 1)
        {
            if (instance == null) return;
            instance.current = instance.requested = instance.queued = null;
            instance.fadeSpeed = 1 / Mathf.Max(fade, .01f);
            instance.active = 1 - instance.active;
            instance.decks[instance.active].Stop();
        }

        void Update()
        {
            if (queued != null && Time.unscaledTime - startedAt > .5f && !decks[active].isPlaying)
            {
                string next = queued;
                Play(next, true, .4f);
            }
            for (int i = 0; i < decks.Length; i++)
            {
                var deck = decks[i];
                float target = i == active && current != null ? Volume : 0;
                deck.volume = Mathf.MoveTowards(deck.volume, target, Volume * fadeSpeed * Time.unscaledDeltaTime);
                if (i != active && deck.isPlaying && deck.volume <= 0) deck.Stop();
            }
        }
    }
}
