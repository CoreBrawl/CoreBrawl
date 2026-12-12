"""Re-ink the HUD bust of Orin/Ruan/Taek/Vesper in Kain's style.

Kain's art is printed with three inks only: black ink, cream paper and one flat accent.  Every
other colour (skin, cloth, metal) is turned into ink lines, stipple and paper by its brightness,
so faces read as carved ink like Kain's.  The script always starts from the painted originals in
git commit 7c8a99d, so it can be run again.

Run from the repository root:  python Tools/Art/inkify_select_art.py
"""
import io
import subprocess

import numpy as np
from PIL import Image, ImageFilter

ORIGINAL = '7c8a99d'
INK = np.array([21, 18, 12], float)
PAPER = np.array([238, 212, 179], float)
FIGHTERS = {
    #          accent hue windows       min sat  flat accent ink
    'Orin':   ([(250, 320)],            .28, (138, 66, 196)),
    'Ruan':   ([(340, 360), (0, 14)],   .40, (206, 34, 28)),
    'Taek':   ([(200, 238)],            .30, (58, 106, 214)),
    'Vesper': ([(140, 190)],            .25, (28, 158, 126)),
}


def hsv(rgb):
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = np.maximum(mx - mn, 1e-6)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, (mx - mn) / np.maximum(mx, 1e-6), mx


def blur(a, radius):
    img = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(radius))).astype(float) / 255


def inkify(path, hues, smin, accent, seed, hud=False):
    src = Image.open(io.BytesIO(subprocess.run(['git', 'show', f'{ORIGINAL}:{path}'], capture_output=True, check=True).stdout))
    alpha = np.asarray(src.convert('RGBA'))[..., 3] if src.mode == 'RGBA' else None
    rgb = np.asarray(src.convert('RGB')).astype(float) / 255
    h, w = rgb.shape[:2]
    scale = w / 1774
    lum = rgb @ np.array([.3, .59, .11])
    hue, sat, val = hsv(rgb)
    accent_px = np.zeros((h, w), bool)
    for lo, hi in hues:
        accent_px |= (hue >= lo) & (hue <= hi)
    accent_px &= (sat > smin) & (val > .22)

    rng = np.random.default_rng(seed)
    grain = blur(rng.random((h, w)), max(.6, 1.1 * scale))
    grain = (grain - grain.mean()) / max(grain.std(), 1e-6)
    local = blur(lum, max(2, 7 * scale))
    # Carved ink: solid darks, plus lines wherever a pixel is darker than its surroundings.
    bright = np.clip((lum - .62) / .2, 0, 1)                                   # clean paper, like Kain's
    ink = (lum < .2 + .025 * grain) | (lum < local - .055 - .12 * bright + .02 * grain)
    # Screen-print stipple in the mid tones, denser as they darken.
    stipple = (lum < .5) & (rng.random((h, w)) < np.clip((.5 - lum) * 1.2, 0, .5))
    ink |= stipple & (blur(stipple.astype(float), max(.6, .8 * scale)) > .35)

    paper = PAPER * (.9 + .1 * np.clip((lum - .5) * 2, 0, 1))[..., None] * (1 + .018 * grain[..., None])
    out = np.where(ink[..., None], INK * (1 + .08 * grain[..., None]), paper)
    flat = np.array(accent, float) * (1 + .05 * grain[..., None])
    acc = accent_px & ~(lum < .13)
    out[acc] = flat[acc]
    if hud:   # keep the HUD's black bar and parchment strip as painted; ink only the bust over them
        bar = (np.arange(w) >= .28 * w)[None, :] & ((lum < .2) | (lum > .7) | accent_px)
        out = np.where(bar[..., None], rgb * 255, out)
    out = np.clip(out, 0, 255).astype(np.uint8)
    if alpha is not None:
        Image.fromarray(np.dstack([out, alpha])).save(path)
    else:
        Image.fromarray(out).save(path)


if __name__ == '__main__':
    for i, (name, (hues, smin, accent)) in enumerate(FIGHTERS.items()):
        path = f'Assets/Resources/BattleHud/Image_{name}Hud.png'
        inkify(path, hues, smin, accent, i, hud=True)
        print('inked', path)
