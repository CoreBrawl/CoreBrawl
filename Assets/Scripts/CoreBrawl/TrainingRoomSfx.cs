using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        const float SfxVolume = .5f;
        readonly FighterSfx fighterSfx = new FighterSfx();
        readonly List<FighterSfx.Cue> sfxCues = new List<FighterSfx.Cue>();
        readonly Dictionary<string, AudioClip[]> sfxClips = new Dictionary<string, AudioClip[]>();
        AudioSource[] sfxVoices;
        int nextVoice;
        readonly List<Vector2> heardRingouts = new List<Vector2>();
        public const string RingoutSfx = "Audio/SFX/SFX_Ringout";

        /// <summary>Plays fighter sounds for the latest simulation state; true when they already covered the hit.</summary>
        bool PlayFighterSfx()
        {
            sfxCues.Clear();
            bool hit = fighterSfx.Observe(Simulation.state, sfxCues);
            PlayBattleSounds(sfxCues);
            return hit;
        }

        internal void PlayBattleSounds(List<FighterSfx.Cue> cues)
        {
            if (cues != null)
                foreach (var cue in cues) PlaySfx(cue.clip, cue.pitch, cue.volume);
            PlayRingouts();
        }

        // Ring-out bursts are matched by position so a LAN snapshot of the same burst does not replay it.
        void PlayRingouts()
        {
            var bursts = Simulation.state.ringouts;
            var seen = new List<Vector2>(bursts.Count);
            foreach (var burst in bursts)
            {
                var at = new Vector2(burst.x, burst.y);
                seen.Add(at);
                if (heardRingouts.Exists(old => (old - at).sqrMagnitude < .01f)) continue;
                PlaySfx(RingoutSfx, 1, 1.3f);
            }
            heardRingouts.Clear();
            heardRingouts.AddRange(seen);
        }

        // A sound may ship extra takes named _2, _3 ... so repeated hits don't sound identical.
        static AudioClip[] LoadVariants(string clipName)
        {
            var found = new List<AudioClip>();
            for (int take = 1; take <= FighterSfx.MaxVariants; take++)
            {
                var clip = Resources.Load<AudioClip>(clipName + (take == 1 ? "" : "_" + take));
                if (clip == null) break;
                found.Add(clip);
            }
            return found.ToArray();
        }

        /// <summary>Plays a clip by its Resources path, picking one of its takes at random.</summary>
        void PlaySfx(string clipName, float pitch = 1, float volume = 1)
        {
            if (!sfxClips.TryGetValue(clipName, out var variants))
                sfxClips[clipName] = variants = LoadVariants(clipName);
            if (variants.Length == 0) return;
            var clip = variants[Random.Range(0, variants.Length)];
            if (sfxVoices == null)
            {
                // Separate voices so overlapping cuts keep their own pitch.
                sfxVoices = new AudioSource[8];
                for (int i = 0; i < sfxVoices.Length; i++)
                {
                    sfxVoices[i] = gameObject.AddComponent<AudioSource>();
                    sfxVoices[i].playOnAwake = false;
                }
            }
            var voice = sfxVoices[nextVoice];
            nextVoice = (nextVoice + 1) % sfxVoices.Length;
            voice.clip = clip;
            voice.pitch = pitch * Random.Range(.97f, 1.03f);
            voice.volume = volume * SfxVolume;
            voice.Play();
            if (LanSmokeRunner.Active) Debug.Log($"[LAN audio] SFX {clip.name}");
        }
    }
}
