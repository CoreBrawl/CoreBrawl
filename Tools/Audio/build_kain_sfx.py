"""Build Kain's sound effects: a heavy swordsman, so lower swings and hits with more steel than Vesper's.

Uses the same decoded CC0 sources as build_vesper_sfx.py (see its docstring and Tools/Audio/Credits.md),
plus low_frequency_explosion_001 from "150 Combat Sound Effects" for the ultimate's finishing boom.
Run from the repository root:
    python Tools/Audio/build_kain_sfx.py <wav folder> [<wav folder> ...] [--out folder]
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
import build_vesper_sfx as sfx  # noqa: E402
from synth_vesper_sfx import SR, finish, lowpass, room, save  # noqa: E402

load, mix = sfx.load, sfx.mix
BOOM = 'low_frequency_explosion_001_48kHz_16bit_1s_a63b8c61_s04'


def front(sig, at=.012):
    """Shift a layer so its loudest 10 ms lands `at` seconds in (low layers swell later than their source)."""
    energy = np.convolve(sig ** 2, np.ones(int(SR * .01)), 'same')
    cut = int(np.argmax(energy)) - int(SR * at)
    if cut <= 0:
        return sig
    sig = sig[cut:].copy()
    n = int(SR * .004)
    sig[:n] *= np.linspace(0, 1, n)
    return sig


def sounds():
    s = {}

    def takes(name, builds):
        for i, sig in enumerate(builds):
            s[name + ('' if i == 0 else f'_{i + 1}')] = sig

    # Swings: the same sword recordings dropped in pitch for a longer, heavier blade, with a coat swish.
    s['SFX_Kain_Slash1'] = room(mix((0, load('sword_3', .9, .82, align=.07)), (0, load('cloth2', .35, .95))), size=.8, mix=.1, tail=.2)
    s['SFX_Kain_Slash2'] = room(mix((0, load('sword_5', .9, .8, align=.07)), (0, load('cloth3', .35, .95))), size=.8, mix=.1, tail=.2)
    s['SFX_Kain_SlashFinish'] = room(mix((0, load('sword_9', .9, .74, align=.08)), (.06, load('sword_7', .7, .8, align=.08)),
                                         (0, load('cloth1', .4, .9))), size=1.0, mix=.15, tail=.3)

    # Hits: a body punch with the blade biting in (sword clash pitched down) and a low thump.
    def cleave(punch, clash, pitch, weight, steel):
        # Punch peaks are moved to the very front so the hit lands on the contact frame.
        sub = front(lowpass(load(punch, 1.0, pitch * .65), 300)) * weight
        return mix((0, load(punch, 1.0, pitch, align=.008)), (0, sub), (.002, load(clash, steel, pitch * .78)),
                   (.003, load('qubodupImpactMeat02', .25, pitch)))
    light = [('ind_hit13', 'sword_clash_3'), ('ind_hit16', 'sword_clash_5'), ('ind_hit19', 'sword_clash_6'), ('ind_hit32', 'sword_clash_8')]
    heavy = [('ind_hit21', 'sword_clash_2'), ('ind_hit26', 'sword_clash_4'), ('ind_hit33', 'sword_clash_7'), ('ind_hit25', 'sword_clash_9')]
    takes('SFX_Kain_Hit', [room(cleave(p, c, .95, .9, .35), size=.8, mix=.1, tail=.2) for p, c in light])
    takes('SFX_Kain_SmashHit', [room(mix((0, cleave(p, c, .85, 1.6, .45)), (.004, load('impactMetal_heavy_00%d' % i, .3, .75))),
                                     size=1.1, mix=.17, tail=.4) for i, (p, c) in enumerate(heavy)])

    # Movement: heavier coat and a rattle of gear.
    s['SFX_Kain_Dash'] = room(mix((0, load('cloth1', .9, .95)), (.02, load('beltHandle1', .3, .85)), (.04, load('clothBelt2', .35, 1.0))),
                              size=.8, mix=.1, tail=.2)
    s['SFX_Kain_Roll'] = room(mix((0, load('cloth4', .8, .9)), (.1, load('cloth2', .7, .85))), size=.7, mix=.08, tail=.15)

    # Ultimate: the big blade drawn and raised, eight lifting cuts, then a crushing finish.
    s['SFX_Kain_UltimateStart'] = room(mix((0, load('drawKnife2', .8, .7)), (.05, load('sword_10', .8, .7, align=.12)),
                                           (.12, load('sword_clash_1', .25, .6))), size=1.1, mix=.16, tail=.35)
    takes('SFX_Kain_UltimateCut', [room(mix((0, load(sw, .75, .95, align=.03, length=.22)), (.025, cleave(p, c, 1.0, .7, .3))),
                                        size=.7, mix=.1, tail=.12)
                                   for sw, (p, c) in zip(('sword_6', 'sword_8', 'sword_2'), light)])
    impact = mix((0, load('ind_hit35', 1.0, .8, align=.01)), (0, load('ind_hit22', .8, .78, align=.01)), (0, front(lowpass(load(BOOM, 1.0, .9), 240), .02) * 1.8),
                 (.004, load('impactMetal_heavy_002', .45, .7)), (.006, load('sword_clash_10', .3, .6)))
    s['SFX_Kain_UltimateFinish'] = room(mix((0, load('sword_9', .9, .7, align=.14)), (.18, impact)), size=1.5, mix=.27, tail=1.0)

    # Victory: a long blade sliding out and ringing.
    s['SFX_Kain_Draw'] = room(mix((0, load('drawKnife3', .9, .8)), (.12, load('sword_clash_1', .2, .7))), size=1.0, mix=.14, tail=.4)
    # A few hit recordings carry a -48 dB noise floor for a second after the hit; cut it a little higher.
    return {k: sfx.trim_tail(finish(v, peak_db=-1.5, fade=.03), floor_db=-44) for k, v in s.items()}


if __name__ == '__main__':
    out = sfx.parse_args('Assets/Resources/KainCombat/Audio')
    os.makedirs(out, exist_ok=True)
    for name, sig in sounds().items():
        save(f'{out}/{name}.wav', sig)
        print(f'{name}.wav  {len(sig) / SR:.2f}s  rms {np.sqrt((sig ** 2).mean()):.3f}')
