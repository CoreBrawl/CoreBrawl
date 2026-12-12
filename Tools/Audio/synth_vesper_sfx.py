"""Synthesize Vesper's sound effects (twin-dagger assassin) as 44.1 kHz 16-bit WAV files.

Each sound is layered like a sound designer would build it: a transient, a body and a tail.
  - air:    band-passed noise whose centre sweeps (blade whoosh, dash, throw spin)
  - metal:  inharmonic decaying partials with slight detune beating (dagger ring, clash)
  - impact: pitched-down sine thump + filtered crack (hit on a body)
  - room:   small Schroeder reverb so everything sits in the industrial arena

Run from the repository root:  python Tools/Audio/synth_vesper_sfx.py [output folder]
"""
import os
import sys
import wave

import numpy as np

SR = 44100
rng = np.random.default_rng(7)


def t_axis(seconds):
    return np.arange(int(SR * seconds)) / SR


def taper(sig, portion=.2):
    """Fade the last part of a layer to silence so no layer ends with a click."""
    n = max(1, int(len(sig) * portion))
    sig = sig.copy()
    sig[-n:] *= .5 + .5 * np.cos(np.linspace(0, np.pi, n))
    return sig


def env(n, attack, decay, hold=0.0, curve=4.0):
    """Attack-hold-exponential decay envelope, times in seconds."""
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1) ** 1.5
    d = np.exp(-np.clip(t - attack - hold, 0, None) * curve / max(decay, 1e-4))
    return a * d


def biquad_bandpass(x, centre, q):
    """Time-varying band-pass (RBJ cookbook); centre may be an array per sample."""
    centre = np.broadcast_to(np.asarray(centre, float), x.shape)
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        w = 2 * np.pi * min(centre[i], SR * .45) / SR
        alpha = np.sin(w) / (2 * q)
        cw = np.cos(w)
        a0 = 1 + alpha
        b0, b2 = alpha / a0, -alpha / a0
        a1, a2 = -2 * cw / a0, (1 - alpha) / a0
        out = b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, x[i], y1, out
        y[i] = out
    return y


def lowpass(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.zeros_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a) * x[i] + a * acc
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def comb(x, delay, gain):
    y = x.copy()
    for start in range(delay, len(y), delay):
        end = min(start + delay, len(y))
        y[start:end] += gain * y[start - delay:end - delay]
    return y


def allpass(x, delay, gain):
    y = np.zeros_like(x)
    buf = np.concatenate([np.zeros(delay), x])
    out = np.concatenate([np.zeros(delay), y])
    for start in range(0, len(x), delay):
        end = min(start + delay, len(x))
        idx = np.arange(start, end)
        out[idx + delay] = -gain * buf[idx + delay] + buf[idx] + gain * out[idx]
    return out[delay:]


def room(x, size=1.0, mix=.18, tail=.6):
    pad = np.concatenate([x, np.zeros(int(SR * tail))])
    wet = sum(comb(pad, int(d * size), g) for d, g in ((1557, .78), (1617, .77), (1491, .79), (1422, .76)))
    wet = allpass(allpass(wet / 4, 225, .7), 556, .7)
    wet = lowpass(wet, 5200)
    return pad * (1 - mix) + wet * mix


def air(seconds, f0, f1, q=1.6, attack=.03, decay=.18, curve=5.0, peak=.45):
    """Whoosh: noise through a band-pass whose centre rises and falls like a blade passing."""
    n = int(SR * seconds)
    t = np.linspace(0, 1, n)
    centre = f0 + (f1 - f0) * np.sin(np.pi * np.clip(t * 1.15, 0, 1)) ** 1.3
    body = biquad_bandpass(rng.standard_normal(n), centre, q)
    return taper(body * env(n, attack, decay, curve=curve) / max(np.abs(body).max(), 1e-6) * peak)


def metal(seconds, base, partials=((1, 1.0, .5), (2.76, .7, .32), (5.4, .45, .2), (8.93, .3, .12)), detune=1.6, peak=.4):
    """Ringing steel: inharmonic modes, each with its own decay, doubled with a small detune."""
    t = t_axis(seconds)
    out = np.zeros_like(t)
    for ratio, amp, decay in partials:
        f = base * ratio
        for d in (-detune, detune):
            out += amp * np.sin(2 * np.pi * (f + d) * t + rng.random() * 6.28) * np.exp(-t / decay)
    click = highpass(rng.standard_normal(len(t)), 3000) * np.exp(-t / .004) * .8
    out = out / np.abs(out).max() + click
    return taper(out / np.abs(out).max() * peak, .5)


def thump(seconds, f_start, f_end, decay=.09, peak=.7):
    t = t_axis(seconds)
    f = f_end + (f_start - f_end) * np.exp(-t / .03)
    phase = 2 * np.pi * np.cumsum(f) / SR
    return taper(np.sin(phase) * np.exp(-t / decay) * peak)


def crack(seconds, cutoff=2600, decay=.025, peak=.5):
    t = t_axis(seconds)
    n = highpass(lowpass(rng.standard_normal(len(t)), cutoff), 300)
    return taper(n * np.exp(-t / decay) / max(np.abs(n).max(), 1e-6) * peak)


def mix(length, *layers):
    out = np.zeros(int(SR * length))
    for offset, sig in layers:
        start = int(SR * offset)
        end = min(len(out), start + len(sig))
        out[start:end] += taper(sig[:end - start], .08) if end - start < len(sig) else sig
    return out


def pitch(sig, ratio):
    """Resample for quick variations (ratio > 1 is higher)."""
    idx = np.arange(0, len(sig) - 1, ratio)
    return np.interp(idx, np.arange(len(sig)), sig)


def finish(sig, peak_db=-1.0, fade=.04):
    sig = sig - np.mean(sig)
    n = int(SR * fade)
    sig[-n:] *= np.linspace(1, 0, n)
    peak = np.abs(sig).max()
    return sig / max(peak, 1e-9) * 10 ** (peak_db / 20)


def save(path, sig):
    data = (np.clip(sig, -1, 1) * 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def sounds():
    s = {}
    # 1-2. Light dagger slashes: thin, fast whoosh with a faint steel shimmer at the edge.
    for i, (lo, hi, ring) in enumerate(((1400, 5200, 3100), (1700, 6400, 3500)), 1):
        swing = air(.22, lo, hi, q=2.2, attack=.018, decay=.12, curve=6)
        shimmer = metal(.18, ring, detune=2.5, peak=.08)
        s[f'SFX_Vesper_Slash{i}'] = room(mix(.26, (0, swing), (.04, shimmer)), size=.8, mix=.12, tail=.25)
    # 3. Combo finisher: double cross-cut, heavier and lower.
    a = air(.24, 900, 4200, q=1.8, attack=.02, decay=.14)
    b = air(.26, 1100, 4800, q=1.8, attack=.02, decay=.16)
    s['SFX_Vesper_SlashFinish'] = room(mix(.42, (0, a), (.07, b), (.1, metal(.3, 2650, peak=.12))), mix=.16, tail=.35)
    # 4. Dagger hit on a body: sharp crack + small thump + short steel bite.
    s['SFX_Vesper_Hit'] = room(mix(.3, (0, crack(.12, 3200, .018, .6)), (0, thump(.2, 180, 70, .06, .55)),
                                   (.002, metal(.16, 4100, detune=3, peak=.18))), mix=.1, tail=.2)
    # 5. Heavy smash hit: deeper thump, wider crack, longer ring.
    s['SFX_Vesper_SmashHit'] = room(mix(.55, (0, crack(.2, 2200, .035, .7)), (0, thump(.45, 140, 42, .16, .9)),
                                        (.004, metal(.45, 1850, peak=.2))), size=1.1, mix=.2, tail=.5)
    # 6. L dash: airy burst with cloth flutter.
    flutter = rng.standard_normal(int(SR * .34)) * (.5 + .5 * np.sign(np.sin(2 * np.pi * 26 * t_axis(.34))))
    flutter = biquad_bandpass(flutter, 900, 1.2) * env(len(flutter), .02, .25, curve=4)
    s['SFX_Vesper_Dash'] = room(mix(.4, (0, air(.36, 500, 2600, q=1.1, attack=.03, decay=.24, peak=.55)),
                                    (.01, flutter / np.abs(flutter).max() * .25)), mix=.12, tail=.25)
    # 7. Double-jump roll: two quick tumbling whooshes.
    s['SFX_Vesper_Roll'] = room(mix(.38, (0, air(.16, 700, 2400, q=1.5, attack=.02, decay=.1, peak=.4)),
                                    (.12, air(.18, 800, 2900, q=1.5, attack=.02, decay=.12, peak=.45))), mix=.1, tail=.2)
    # 8. Dagger throw: whip release plus spinning blade (whoosh amplitude-modulated at spin rate).
    spin = air(.5, 1800, 3600, q=2.4, attack=.01, decay=.4, curve=3, peak=.4)
    spin *= .55 + .45 * np.sin(2 * np.pi * 21 * t_axis(.5)) ** 2
    s['SFX_Vesper_Throw'] = room(mix(.55, (0, crack(.05, 5000, .01, .35)), (0, spin)), mix=.14, tail=.3)
    # 9. Ultimate barrage cut (one of eight, pitched per hit in game).
    s['SFX_Vesper_BarrageCut'] = room(mix(.2, (0, air(.12, 2000, 7000, q=2.6, attack=.006, decay=.07, curve=7, peak=.5)),
                                          (.01, crack(.06, 4500, .012, .4)), (.01, metal(.12, 4600, detune=4, peak=.14))),
                                      mix=.12, tail=.2)
    # 10. Ultimate final blow: sub boom, big crack, long ringing steel and arena tail.
    boom = thump(1.0, 110, 32, .35, 1.0)
    s['SFX_Vesper_UltimateFinish'] = room(mix(1.2, (0, air(.3, 600, 5200, q=1.4, attack=.05, decay=.2, peak=.5)),
                                              (.22, crack(.3, 2000, .05, .9)), (.22, boom),
                                              (.23, metal(.9, 1320, peak=.3))), size=1.4, mix=.28, tail=1.0)
    # 11. Dagger draw / ready: short steel scrape into a ring.
    scrape = biquad_bandpass(rng.standard_normal(int(SR * .22)), np.linspace(2500, 6000, int(SR * .22)), 3)
    scrape *= env(len(scrape), .06, .12, curve=3)
    s['SFX_Vesper_Draw'] = room(mix(.75, (0, scrape / np.abs(scrape).max() * .35),
                                    (.18, metal(.55, 2950, ((1, 1.0, .16), (2.76, .6, .1), (5.4, .4, .06)), peak=.22))), mix=.14, tail=.3)
    return {k: finish(v) for k, v in s.items()}


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Audio/Vesper'
    os.makedirs(out, exist_ok=True)
    for name, sig in sounds().items():
        save(f'{out}/{name}.wav', sig)
        print(f'{name}.wav  {len(sig) / SR:.2f}s')
