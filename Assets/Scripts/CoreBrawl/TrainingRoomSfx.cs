using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        const float SfxVolume = .5f;
        // Four layered combos can overlap 20 voices. Reserve the remaining mixer slots for music and UI.
        const int MaxSfxVoices = 24;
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
                foreach (var cue in cues) PlaySfx(cue.clip, cue.pitch, cue.volume, cue.offset);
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
        static AudioClip[] LoadVariants(string clipName, bool sequenced)
        {
            var found = new List<AudioClip>();
            // In a sequenced kit, Hit_2 means the second strike, not a random alternate.
            int count = sequenced ? 1 : FighterSfx.MaxVariants;
            for (int take = 1; take <= count; take++)
            {
                var clip = Resources.Load<AudioClip>(clipName + (take == 1 ? "" : "_" + take));
                if (clip == null) break;
                found.Add(clip);
            }
            return found.ToArray();
        }

        void StopBattleSounds()
        {
            if (sfxVoices != null)
                foreach (var voice in sfxVoices) if (voice != null) voice.Stop();
            if (audioSource != null) audioSource.Stop();
        }

        void PlaySfx(string clipName, float pitch = 1, float volume = 1, float offset = 0)
        {
            bool sequenced = FighterSfx.IsSequencedClip(clipName);
            if (!sfxClips.TryGetValue(clipName, out var variants))
                sfxClips[clipName] = variants = LoadVariants(clipName, sequenced);
            if (variants.Length == 0) return;
            var clip = sequenced ? variants[0] : variants[Random.Range(0, variants.Length)];
            // Reuse a finished voice before creating another. Only steal when every slot is busy.
            sfxVoices ??= new AudioSource[MaxSfxVoices];
            int free = -1;
            for (int i = 0; i < sfxVoices.Length; i++)
            {
                int slot = (nextVoice + i) % sfxVoices.Length;
                if (sfxVoices[slot] == null)
                {
                    if (free < 0) free = slot;
                }
                else if (!sfxVoices[slot].isPlaying) { free = slot; break; }
            }
            if (free >= 0) nextVoice = free;
            if (sfxVoices[nextVoice] == null)
            {
                sfxVoices[nextVoice] = gameObject.AddComponent<AudioSource>();
                sfxVoices[nextVoice].playOnAwake = false;
            }
            var voice = sfxVoices[nextVoice];
            nextVoice = (nextVoice + 1) % sfxVoices.Length;
            voice.Stop();
            voice.clip = clip;
            voice.pitch = sequenced ? pitch : pitch * Random.Range(.97f, 1.03f);
            voice.time = offset;
            voice.volume = volume * SfxVolume;
            voice.Play();
            if (LanSmokeRunner.Active) Debug.Log($"[LAN audio] SFX {clip.name}");
        }
    }
}
