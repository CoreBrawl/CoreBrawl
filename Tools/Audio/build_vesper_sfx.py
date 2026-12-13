"""Build Vesper's sound effects from recorded Kenney sounds (CC0).

Sources (all CC0 / public domain, credit optional) are listed in Tools/Audio/Credits.md.
The packs ship as .ogg/.flac. Decode them to 16-bit .wav files first, renamed as below:
  Independent.nu hitNN.mp3.flac -> ind_hitNN.wav      StarNinjas sword.N.ogg -> sword_N.wav
  StarNinjas sword_clash.N.ogg  -> sword_clash_N.wav  qubodup Impact *.flac  -> same name .wav
  remaxim "sword sound.wav"     -> melee_sword.wav    Kenney packs           -> same name .wav
Then run from the repository root:
    python Tools/Audio/build_vesper_sfx.py <wav folder> [<wav folder> ...] [--out folder]

Each Vesper sound layers several recordings: a sword swing or slice, cloth, and a punch-and-flesh
impact with a low thump for weight, plus a short arena reverb so they sit together.
"""
import os
import sys
import wave

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
from synth_vesper_sfx import SR, finish, lowpass, room, save  # noqa: E402

SOURCES = ['.']


def parse_args(default_out):
    """<wav folder> [<wav folder> ...] [--out folder] -> output folder; also sets SOURCES."""
    args = sys.argv[1:]
    out = args[args.index('--out') + 1] if '--out' in args else default_out
    SOURCES[:] = [a for i, a in enumerate(args) if a != '--out' and (i == 0 or args[i - 1] != '--out')] or ['.']
    return out


def source(name):
    for folder in SOURCES:
        path = os.path.join(folder, name + '.wav')
        if os.path.exists(path):
            return path
    raise FileNotFoundError(name)


def load(name, gain=1.0, pitch=1.0, trim=True, length=None, fade=.04, align=None):
    """Mono, 44.1 kHz, peak-normalized recording; pitch > 1 is higher and shorter.

    align: seconds at which the loudest part should land (moves a late slice up to the swing)."""
    with wave.open(source(name)) as w:
        rate, channels, width = w.getframerate(), w.getnchannels(), w.getsampwidth()
        raw = w.readframes(w.getnframes())
    x = (np.frombuffer(raw, '<i2').astype(float) if width == 2 else (np.frombuffer(raw, np.uint8).astype(float) - 128) * 256) / 32768
    x = x.reshape(-1, channels).mean(axis=1)
    step = rate / SR * pitch
    x = np.interp(np.arange(0, len(x) - 1, step), np.arange(len(x)), x)
    if trim:
        loud = np.flatnonzero(np.abs(x) > np.abs(x).max() * .03)
        x = x[max(0, loud[0] - int(SR * .004)):]
    if align is not None:
        window = int(SR * .015)
        energy = np.convolve(x ** 2, np.ones(window), 'same')
        cut = int(np.argmax(energy)) - int(SR * align)
        if cut > 0:
            x = x[cut:].copy()
            n = int(SR * .025)
            x[:n] *= np.linspace(0, 1, n)
    if length:
        x = x[:int(SR * length)]
    n = min(len(x), int(SR * fade))
    x[-n:] *= np.linspace(1, 0, n) ** 2
    return x / max(np.abs(x).max(), 1e-9) * gain


def mix(*layers):
    end = max(int(SR * offset) + len(sig) for offset, sig in layers)
    out = np.zeros(end)
    for offset, sig in layers:
        start = int(SR * offset)
        out[start:start + len(sig)] += sig
    return out


def trim_tail(sig, floor_db=-48, fade=.06):
    """Cut the recordings' faint noise floor after the sound has died away."""
    window = int(SR * .02)
    level = np.sqrt(np.convolve(sig ** 2, np.ones(window) / window, 'same'))
    end = min(len(sig), int(np.flatnonzero(level > 10 ** (floor_db / 20))[-1]) + int(SR * fade))
    sig = sig[:end].copy()
    n = min(len(sig), int(SR * fade))
    sig[-n:] *= np.linspace(1, 0, n) ** 2
    return sig


def sounds():
    s = {}

    def takes(name, builds):
        for i, sig in enumerate(builds):
            s[name + ('' if i == 0 else f'_{i + 1}')] = sig

    # Combo slashes: a real sword swing for the edge, a cloth swish for the arm.
    s['SFX_Vesper_Slash1'] = room(mix((0, load('sword_2', .9, 1.08, align=.06)), (0, load('cloth2', .3, 1.2))), size=.7, mix=.1, tail=.2)
    s['SFX_Vesper_Slash2'] = room(mix((0, load('sword_4', .9, 1.05, align=.06)), (0, load('cloth3', .3, 1.25))), size=.7, mix=.1, tail=.2)
    s['SFX_Vesper_SlashFinish'] = room(mix((0, load('sword_7', .85, .95, align=.06)), (.09, load('sword_1', .95, .9, align=.06)),
                                           (0, load('cloth1', .35, 1.1))), size=.9, mix=.14, tail=.3)

    # Hits: a punch with a fast attack, a fleshy squish for the dagger, and a low thump for weight.
    def body(punch, heavy, pitch, weight):
        sub = lowpass(load(heavy or punch, 1.0, pitch * .7), 300) * weight
        layers = [(0, load(punch, 1.0, pitch)), (0, sub), (.003, load('qubodupImpactMeat02', .35, pitch * 1.1))]
        if heavy:
            layers.append((0, load(heavy, 1.0, pitch)))
        return mix(*layers)
    light = ['ind_hit31', 'ind_hit23', 'ind_hit15', 'ind_hit14']
    heavy = ['ind_hit28', 'ind_hit27', 'ind_hit24', 'ind_hit29']
    takes('SFX_Vesper_Hit', [room(body(p, None, 1.0, .9), size=.7, mix=.08, tail=.2) for p in light])
    takes('SFX_Vesper_SmashHit', [room(mix((0, body(p, h, .92, 1.4)), (.004, load('sword_clash_%d' % (i + 1), .12, .8))),
                                       size=1.0, mix=.15, tail=.35) for i, (p, h) in enumerate(zip(light, heavy))])

    # Movement: cloth bursts.
    s['SFX_Vesper_Dash'] = room(mix((0, load('cloth1', .9, 1.15)), (.03, load('clothBelt', .35, 1.3))), size=.8, mix=.1, tail=.2)
    s['SFX_Vesper_Roll'] = room(mix((0, load('cloth2', .8, 1.1)), (.11, load('cloth4', .75, 1.0))), size=.7, mix=.08, tail=.15)

    # Ultimate: dagger pulled and thrown, eight fast cuts, then a heavy finishing blow.
    s['SFX_Vesper_Throw'] = room(mix((0, load('drawKnife3', .5, 1.15)), (.03, load('sword_10', .95, 1.1, align=.1))), size=.9, mix=.14, tail=.3)
    takes('SFX_Vesper_BarrageCut', [room(mix((0, load(sw, .75, 1.2, align=.03, length=.2)), (.025, body(p, None, 1.05, .6))),
                                         size=.6, mix=.08, tail=.12)
                                    for sw, p in (('sword_6', 'ind_hit11'), ('sword_8', 'ind_hit16'), ('sword_2', 'ind_hit37'))])
    impact = mix((0, load('ind_hit35', 1.0, .9)), (0, load('ind_hit22', .8, .85)), (0, lowpass(load('ind_hit35', 1.0, .6), 220) * 1.6),
                 (.003, load('qubodupImpactMeat01', .4, .9)), (.005, load('sword_clash_1', .2, .7)))
    s['SFX_Vesper_UltimateFinish'] = room(mix((0, load('sword_9', .85, .9, align=.12)), (.16, impact)), size=1.4, mix=.25, tail=.9)

    # Victory: blade drawn from the sheath.
    s['SFX_Vesper_Draw'] = room(mix((0, load('drawKnife3', .9)), (.02, load('drawKnife1', .4, 1.1))), size=.8, mix=.12, tail=.25)
    return {k: trim_tail(finish(v, peak_db=-1.5, fade=.03)) for k, v in s.items()}


if __name__ == '__main__':
    out = parse_args('Assets/Resources/Vesper/Audio')
    os.makedirs(out, exist_ok=True)
    for name, sig in sounds().items():
        save(f'{out}/{name}.wav', sig)
        rms = np.sqrt((sig ** 2).mean())
        print(f'{name}.wav  {len(sig) / SR:.2f}s  rms {rms:.3f}')
