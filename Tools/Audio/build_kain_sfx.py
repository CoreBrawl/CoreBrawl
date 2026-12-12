"""Build Kain's sound effects: a heavy flame swordsman, so lower swings and steel hits wrapped in fire.

Uses the same decoded CC0 sources as build_vesper_sfx.py (see its docstring and Tools/Audio/Credits.md),
plus low_frequency_explosion_001 and lentikula's Fire Spell Impacts (both in "150 Combat Sound Effects"),
and synthesized flame roar and ember crackle.
Run from the repository root:
    python Tools/Audio/build_kain_sfx.py <wav folder> [<wav folder> ...] [--out folder]
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
import build_vesper_sfx as sfx  # noqa: E402
from synth_vesper_sfx import SR, env, finish, highpass, lowpass, room, save, taper  # noqa: E402

load, mix = sfx.load, sfx.mix
BOOM = 'low_frequency_explosion_001_48kHz_16bit_1s_a63b8c61_s04'
FIRE = 'Fire Spell Impact %d_s06'
fire_rng = np.random.default_rng(23)
# Fire sits about 4-5 dB under the blade: loud enough to read as burning, not so loud it hides the hit.
FLAME, BURN = 2.2, 2.3


def crackle(seconds, rate=60, peak=.4, decay=.25, attack=.01):
    """Embers popping: sparse random clicks, mostly small with the odd loud snap, fading out."""
    n = int(SR * seconds)
    x = np.zeros(n)
    count = fire_rng.poisson(rate * seconds)
    np.add.at(x, fire_rng.integers(0, n, count), fire_rng.random(count) ** 3 * fire_rng.choice([-1, 1], count))
    pops = highpass(np.convolve(x, np.exp(-np.arange(int(SR * .004)) / (SR * .0008)))[:n], 1800)
    pops *= env(n, attack, decay, curve=3.0)
    return taper(pops / max(np.abs(pops).max(), 1e-9) * peak)


def flame(seconds, attack=.06, decay=.3, peak=.5, cutoff=900, embers=40):
    """Flame roar: dark noise with a fast, uneven flutter, as a burning blade tears through air."""
    n = int(SR * seconds)
    body = highpass(lowpass(lowpass(fire_rng.standard_normal(n), cutoff), cutoff), 90)
    flutter = lowpass(fire_rng.standard_normal(n), 18)
    body *= 1 + .6 * flutter / max(np.abs(flutter).max(), 1e-9)
    peak *= FLAME
    body = body / max(np.abs(body).max(), 1e-9) * env(n, attack, decay, curve=3.0) * peak
    return taper(body + crackle(seconds, embers, peak * .9, decay, attack))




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

    # Swings: built like the smash swing (two blades layered, deep), so the basic combo carries the same weight:
    # sword recordings dropped well down in pitch, a low body whoom under them, and a dark flame roar.
    def heavy_swing(blade, echo, pitch):
        whoom = front(lowpass(load(blade, 1.0, pitch * .55, align=.07), 260), .07) * .9
        return mix((0, load(blade, .9, pitch, align=.07)), (.035, load(echo, .55, pitch * 1.08, align=.07)), (0, whoom),
                   (0, load('cloth1', .3, .85)), (0, flame(.48, .07, .28, .5, 600, 50)))
    s['SFX_Kain_Slash1'] = room(heavy_swing('sword_3', 'sword_7', .7), size=1.0, mix=.14, tail=.28)
    s['SFX_Kain_Slash2'] = room(heavy_swing('sword_5', 'sword_9', .68), size=1.0, mix=.14, tail=.28)
    s['SFX_Kain_SlashFinish'] = room(mix((0, load('sword_9', .9, .74, align=.08)), (.06, load('sword_7', .7, .8, align=.08)),
                                         (0, load('cloth1', .35, .9)), (0, flame(.6, .09, .34, .55, 700, 70))), size=1.0, mix=.15, tail=.3)

    # Hits: a body punch with the blade biting in (sword clash pitched down), a low thump, and a burst of fire.
    def cleave(punch, clash, pitch, weight, steel):
        # Punch peaks are moved to the very front so the hit lands on the contact frame.
        sub = front(lowpass(load(punch, 1.0, pitch * .65), 300)) * weight
        return mix((0, load(punch, 1.0, pitch, align=.008)), (0, sub), (.002, load(clash, steel, pitch * .78)),
                   (.003, load('qubodupImpactMeat02', .25, pitch)))

    def burn(take, gain, length, embers):
        # The fire impact's flare moved onto the hit, its body trimmed, then embers left crackling.
        gain *= BURN
        return mix((0, load(FIRE % take, gain, 1.15, align=.012, length=length)), (.01, crackle(length + .15, embers, gain * 1.2, length * .6)))
    # Deep body punches (most energy under 150 Hz), kept apart from the ones the smash and finish use.
    light = [('ind_hit02', 'sword_clash_3'), ('ind_hit24', 'sword_clash_5'), ('ind_hit20', 'sword_clash_6'), ('ind_hit34', 'sword_clash_8')]
    heavy = [('ind_hit21', 'sword_clash_2'), ('ind_hit26', 'sword_clash_4'), ('ind_hit33', 'sword_clash_7'), ('ind_hit25', 'sword_clash_9')]
    # Basic hits sit just under the smash hits: the same deep cleave and fire burst, a touch shorter.
    takes('SFX_Kain_Hit', [room(mix((0, cleave(p, c, .86, 1.5, .4)), (.004, load('impactMetal_heavy_00%d' % (i + 1), .2, .8)),
                                    (0, burn(4 if i % 2 else 5, .38, .42, 110))), size=1.0, mix=.14, tail=.3)
                           for i, (p, c) in enumerate(light)])
    takes('SFX_Kain_SmashHit', [room(mix((0, cleave(p, c, .85, 1.6, .45)), (.004, load('impactMetal_heavy_00%d' % i, .3, .75)),
                                         (0, burn(4 if i % 2 else 3, .45, .55, 130))), size=1.1, mix=.17, tail=.4)
                                for i, (p, c) in enumerate(heavy)])

    # Movement: heavier coat and a rattle of gear trailing a lick of flame.
    s['SFX_Kain_Dash'] = room(mix((0, load('cloth1', .8, .95)), (.02, load('beltHandle1', .3, .85)), (.04, load('clothBelt2', .3, 1.0)),
                                  (0, flame(.45, .04, .25, .35, 1100))), size=.8, mix=.1, tail=.2)
    s['SFX_Kain_Roll'] = room(mix((0, load('cloth4', .7, .9)), (.1, load('cloth2', .6, .85)), (.04, flame(.4, .1, .2, .3, 1000, 20))),
                              size=.7, mix=.08, tail=.15)

    # Ultimate: the big blade drawn and set alight, eight burning cuts, then a crushing blast of fire.
    s['SFX_Kain_UltimateStart'] = room(mix((0, load('drawKnife2', .8, .7)), (.05, load('sword_10', .8, .7, align=.12)),
                                           (.12, load('sword_clash_1', .25, .6)), (.08, load(FIRE % 3, .55, 1.0, length=1.1)),
                                           (.1, flame(1.0, .35, .6, .45, 650, 50))), size=1.1, mix=.16, tail=.35)
    takes('SFX_Kain_UltimateCut', [room(mix((0, load(sw, .75, .95, align=.03, length=.22)), (.025, cleave(p, c, 1.0, .7, .3)),
                                            (.02, flame(.3, .03, .16, .3, 1000, 110))), size=.7, mix=.1, tail=.12)
                                   for sw, (p, c) in zip(('sword_6', 'sword_8', 'sword_2'), light)])
    impact = mix((0, load('ind_hit35', 1.0, .8, align=.01)), (0, load('ind_hit22', .8, .78, align=.01)), (0, front(lowpass(load(BOOM, 1.0, .9), 240), .02) * 1.8),
                 (.004, load('impactMetal_heavy_002', .45, .7)), (.006, load('sword_clash_10', .3, .6)),
                 (0, load(FIRE % 1, .75, 1.0, align=.015, length=1.5)), (.03, crackle(1.6, 110, .4, .9)))
    s['SFX_Kain_UltimateFinish'] = room(mix((0, load('sword_9', .9, .7, align=.14)), (0, flame(.24, .2, .05, .4, 700)), (.18, impact)),
                                        size=1.5, mix=.27, tail=1.0)

    # Victory: a long blade sliding out, ringing, and catching fire.
    s['SFX_Kain_Draw'] = room(mix((0, load('drawKnife3', .9, .8)), (.12, load('sword_clash_1', .2, .7)),
                                  (.15, load(FIRE % 5, .4, 1.0, length=.9)), (.18, crackle(.8, 60, .25, .5))), size=1.0, mix=.14, tail=.4)
    # A few hit recordings carry a -48 dB noise floor for a second after the hit; cut it a little higher.
    return {k: sfx.trim_tail(finish(v, peak_db=-1.5, fade=.03), floor_db=-44) for k, v in s.items()}


if __name__ == '__main__':
    out = sfx.parse_args('Assets/Resources/KainCombat/Audio')
    os.makedirs(out, exist_ok=True)
    for name, sig in sounds().items():
        save(f'{out}/{name}.wav', sig)
        print(f'{name}.wav  {len(sig) / SR:.2f}s  rms {np.sqrt((sig ** 2).mean()):.3f}')
