using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        enum OrinCue { Silent, Cast, Bind, Pulse1, Pulse2, Pulse3, Pulse4, Implode, Nova }
        AudioSource orinAudio;
        AudioClip[] orinCues;
        OrinCue lastOrinCue;
        bool orinAudioPaused;

        void PrepareOrinAudio()
        {
            if (orinAudio != null) return;
            orinAudio = gameObject.AddComponent<AudioSource>();
            orinAudio.playOnAwake = false;
            orinCues = new AudioClip[(int)OrinCue.Nova+1];
            for (int i=1;i<orinCues.Length;i++) orinCues[i] = MakeOrinCue((OrinCue)i);
        }

        // Advance only on simulation events. A frozen hit frame must never retrigger a voice.
        void OrinAudioTick(Fighter caster)
        {
            if (caster==null || caster.action!=ArenaSimulation.GravityWellAction)
            {
                if (lastOrinCue!=OrinCue.Silent) StopOrinAudio();
                return;
            }
            if (orinAudio == null) PrepareOrinAudio();
            var cue = OrinCue.Cast;
            if (caster.ultimateConnected && caster.actionHit) cue = OrinCue.Nova;
            else if (caster.ultimateTarget>=0)
            {
                cue = caster.actionAge >= ArenaSimulation.OrinWellFinish-.54f ? OrinCue.Implode
                    : (OrinCue)((int)OrinCue.Bind+caster.ultimateHits);
            }
            if (cue<=lastOrinCue) return;
            lastOrinCue = cue;
            orinAudio.pitch = labSpeed;
            orinAudio.PlayOneShot(orinCues[(int)cue]);
        }

        // FixedUpdate stops while training is paused. The audio clock continues independently.
        void LateUpdate()
        {
            if (orinAudio==null || lastOrinCue==OrinCue.Silent) return;
            if (orinAudio.pitch!=labSpeed) orinAudio.pitch = labSpeed;
            if (orinAudioPaused==paused) return;
            orinAudioPaused = paused;
            if (paused) orinAudio.Pause();
            else orinAudio.UnPause();
        }

        void StopOrinAudio()
        {
            if (orinAudio!=null) orinAudio.Stop();
            lastOrinCue = OrinCue.Silent;
            orinAudioPaused = false;
        }

        void DisposeOrinAudio()
        {
            if (orinCues==null) return;
            StopOrinAudio();
            foreach (var clip in orinCues) if (clip!=null) Destroy(clip);
        }

        static AudioClip MakeOrinCue(OrinCue cue)
        {
            const int rate = 24000;
            float duration = cue switch {
                OrinCue.Cast => .47f, OrinCue.Bind => 1.48f, OrinCue.Implode => .48f,
                OrinCue.Nova => .72f, _ => .32f
            };
            float tone = cue switch {
                OrinCue.Pulse1 => 293.66f, OrinCue.Pulse2 => 349.23f,
                OrinCue.Pulse3 => 440f, _ => 587.33f
            };
            static float Wave(float cycles) => Mathf.Sin(2*Mathf.PI*cycles);
            var samples = new float[Mathf.RoundToInt(rate*duration)];
            var random = new System.Random(230+(int)cue);
            float rumble=0, rustle=0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = (float)i/rate, u = t/duration;
                float noise = (float)random.NextDouble()*2-1;
                rustle += .34f*(noise-rustle);
                rumble += .042f*(noise-rumble);
                float air = rustle-rumble;
                float thump = Wave(54*t + 4.8f*(1-Mathf.Exp(-32*t)));
                float value;
                switch (cue)
                {
                    case OrinCue.Cast:
                        value = Wave(u*.5f)*(.25f*air+.10f*Wave(t*(115+215*t))+.04f*Wave(t*(345+640*t)));
                        break;
                    case OrinCue.Bind:
                        value = (.36f*thump+.32f*air)*Mathf.Exp(-10*t)
                            + (1-u)*(.12f*Wave(73.42f*t)+.09f*Wave(110*t)+.18f*rumble+.035f*Wave(220*t+.1f*Wave(t*3)));
                        break;
                    case OrinCue.Implode:
                        // Cut the suction a beat before the nova to leave a pocket of silence.
                        value = u*u*(.47f*air+.19f*Wave(t*(78+372*t))+.08f*Wave(t*(475+1210*t)));
                        break;
                    case OrinCue.Nova:
                        value = .42f*thump*Mathf.Exp(-4*t)+(.6f*rumble+.15f*Wave(96*t))*Mathf.Exp(-3*t)
                            + .53f*air*Mathf.Exp(-12*t)+.07f*Wave(587.33f*t)*Mathf.Exp(-6*t);
                        break;
                    default:
                        value = .28f*thump*Mathf.Exp(-19*t)+.42f*air*Mathf.Exp(-51*t)
                            + (.13f*Wave(tone*t)+.075f*Wave(2.71f*tone*t))*Mathf.Exp(-11*t);
                        break;
                }
                float envelope = Mathf.Clamp01(t*500)*Mathf.Clamp01((duration-t)*44);
                samples[i] = Mathf.Clamp(value*envelope,-.83f,.83f);
            }
            var clip = AudioClip.Create("SFX_Orin"+cue,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
