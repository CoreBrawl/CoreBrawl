"""Build the shared game sounds (ring-out blast) and copy the background music into Resources.

Sources (all CC0, credit optional) are listed in Tools/Audio/Credits.md. Put the decoded/extracted
files in one or more folders, then run from the repository root:
    python Tools/Audio/build_game_audio.py <folder> [<folder> ...]

Expected names:
  150 Combat Sound Effects: explosion_crunch_00N_*.wav, low_frequency_explosion_000_*.wav, BlastImpact_0N_s01.wav
  Independent.nu hits (decoded): ind_hit35.wav
  Kenney RPG Audio (decoded): bookFlip3, bookPlace3, metalLatch, drawKnife2, bookClose
  Music: asianoriental1_0.ogg, "01. Battle Theme I (loop).ogg", Heavy_ConceptB.wav, Oriental.wav
"""
import glob
import os
import shutil
import sys

sys.path.insert(0, os.path.dirname(__file__))
import build_vesper_sfx as sfx  # noqa: E402
import numpy as np  # noqa: E402
from synth_vesper_sfx import biquad_bandpass, highpass, lowpass, room, save, finish  # noqa: E402

SFX_OUT = 'Assets/Resources/Audio/SFX'
UI_OUT = 'Assets/Resources/Audio/UI'
MUSIC_OUT = 'Assets/Resources/Audio/Music'
MUSIC = {
    'asianoriental1_0.ogg': 'BGM_Title.ogg',
    '01. Battle Theme I (loop).ogg': 'BGM_Battle.ogg',
    'Heavy_ConceptB.wav': 'BGM_Victory.wav',
    'Oriental.wav': 'BGM_Results.wav',
}


def find(pattern):
    for folder in sfx.SOURCES:
        hits = sorted(glob.glob(os.path.join(folder, pattern + '.wav')))
        if hits:
            return os.path.splitext(os.path.basename(hits[0]))[0]
    raise FileNotFoundError(pattern)


def ringouts():
    """A fighter blasted off the stage: crunchy explosion body, sub boom, and a sharp blast crack."""
    boom = sfx.load(find('low_frequency_explosion_000_*'), 1.0)
    takes = []
    for crunch, crack in (('explosion_crunch_003_*', 'BlastImpact_02_s01'), ('explosion_crunch_001_*', 'BlastImpact_03_s01')):
        body = sfx.mix((0, sfx.load(find(crunch), 1.0)), (0, lowpass(boom, 260) * 1.3),
                       (0, sfx.load(find(crack), .7)), (0, sfx.load('ind_hit35', .6, .8)))
        takes.append(sfx.trim_tail(finish(room(body, size=1.5, mix=.22, tail=1.0), peak_db=-1.0, fade=.05)))
    return takes


def paper_tear(duration, seed=3):
    """A sheet torn in sync with Assets/UI/Title/PaperTear.shader.

    The shader's tear tip moves with smoothstep(0, .72, progress), so fibre snaps are densest mid-tear and
    thin out as the tip leaves the frame; from progress .65 the halves pull apart with a paper rustle.
    """
    rng = np.random.default_rng(seed)
    n = int(sfx.SR * duration)
    progress = np.arange(n) / n
    x = np.clip(progress / .72, 0, 1)
    speed = 6 * x * (1 - x) / 1.5                                     # tip speed, 0..1
    speed *= np.clip((.62 - progress) / .12, 0, 1) ** .7               # tip has left the screen
    speed = np.maximum(speed, .08 * (progress < .55))
    # Fibre snaps: random clicks whose rate and loudness follow the tear speed.
    rate = 60 + 1400 * speed
    clicks = (rng.random(n) < rate / sfx.SR) * rng.lognormal(0, .6, n) * rng.choice((-1, 1), n) * (.3 + .7 * speed)
    snap = biquad_bandpass(clicks, 3200, .7) + .6 * biquad_bandpass(clicks, 1300, 1.0)
    # The ripping body: low-mid noise that stutters as the fibres let go.
    stutter = .55 + .45 * np.sign(np.sin(2 * np.pi * np.cumsum(28 + 30 * rng.random(n)) / sfx.SR))
    body = biquad_bandpass(rng.standard_normal(n), 650, .8) * speed ** 1.3 * stutter
    hiss = highpass(rng.standard_normal(n), 4000) * speed * .08
    tear = snap / np.abs(snap).max() + body / np.abs(body).max() * .45 + hiss
    # The two halves sliding apart.
    rustle = sfx.mix((duration * .64, sfx.load('bookFlip2', .6, .8)), (duration * .76, sfx.load('bookFlip3', .5, .7)))
    opening = np.clip((progress - .6) / .1, 0, 1) * np.clip((1 - progress) / .3, 0, 1)
    slide = biquad_bandpass(rng.standard_normal(n), 1400, .9) * opening
    out = np.zeros(max(n, len(rustle)))
    out[:n] += tear + slide / np.abs(slide).max() * .22
    out[:len(rustle)] += rustle
    out = room(out, size=.9, mix=.12, tail=.3)
    return finish(out[:int(sfx.SR * (duration + .25))], peak_db=-2, fade=.2)


def ui_sounds():
    """Menu sounds on the ink-and-paper theme: paper for moving around, a drawn blade to commit."""
    def short(sig, seconds):
        return sfx.trim_tail(finish(sig[:int(sfx.SR * seconds)], peak_db=-3, fade=.02), floor_db=-42, fade=.02)
    return {
        'UI_Hover': short(sfx.load('bookFlip3', 1.0, 1.35, length=.09, fade=.03), .09),
        'UI_Click': short(sfx.mix((0, sfx.load('bookPlace3', 1.0, 1.15)), (0, sfx.load('metalLatch', .45, 1.2))), .18),
        'UI_Confirm': short(room(sfx.mix((0, sfx.load('drawKnife2', .9, 1.05)), (0, sfx.load('bookPlace3', .6, .9))),
                                 size=.8, mix=.12, tail=.25), .6),
        'UI_Back': short(sfx.load('bookClose', 1.0, .95), .2),
        'UI_PaperTear': paper_tear(2.6),
    }


if __name__ == '__main__':
    sfx.SOURCES[:] = sys.argv[1:] or ['.']
    os.makedirs(SFX_OUT, exist_ok=True)
    save(f'{SFX_OUT}/SFX_PaperTearShort.wav', paper_tear(.88, seed=5))
    for i, sig in enumerate(ringouts()):
        name = 'SFX_Ringout' + ('' if i == 0 else f'_{i + 1}')
        save(f'{SFX_OUT}/{name}.wav', sig)
        print(f'{name}.wav  {len(sig) / sfx.SR:.2f}s')
    os.makedirs(UI_OUT, exist_ok=True)
    for name, sig in ui_sounds().items():
        save(f'{UI_OUT}/{name}.wav', sig)
        print(f'{name}.wav  {len(sig) / sfx.SR:.2f}s')
    os.makedirs(MUSIC_OUT, exist_ok=True)
    for source, target in MUSIC.items():
        for folder in sfx.SOURCES:
            path = os.path.join(folder, source)
            if os.path.exists(path):
                shutil.copyfile(path, os.path.join(MUSIC_OUT, target))
                print(target, '<-', source)
                break
        else:
            raise FileNotFoundError(source)
