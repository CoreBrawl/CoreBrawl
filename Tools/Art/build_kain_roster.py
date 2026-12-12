"""Build Orin/Ruan/Taek/Vesper combat frames from Kain's body.

Kain's 24 frames are reused as-is: his sword is erased (blade crossings over the body are
re-inked), his orange cloth is re-dyed with the character colour, and the character weapon is
drawn through his sword hand.  Output: Tools/Roster/Frames/<Name>/<index>.png, which
Tools/Art/AssembleKainRoster.lua turns into the .aseprite file and exported sheet.

Run from the repository root:  python Tools/Art/build_kain_roster.py
"""
import colorsys
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

KAIN = 'Assets/Resources/TrainingInk/Sprite_InkWarrior.png'
OUT = 'Tools/Roster/Frames'
S = 320

# Sword per Kain frame: (blade base next to the guard, blade tip), frame pixels.
SWORD = {
    0: ((130, 224), (219, 278)), 1: ((138, 227), (220, 279)), 2: ((141, 226), (216, 278)),
    3: ((131, 224), (220, 278)), 4: ((124, 212), (140, 274)), 5: ((126, 223), (179, 274)),
    6: ((99, 210), (45, 252)), 7: ((89, 218), (48, 253)), 8: ((84, 219), (38, 253)),
    9: ((88, 213), (42, 243)), 10: ((91, 215), (33, 248)), 11: ((92, 219), (34, 254)),
    12: ((153, 224), (227, 267)), 13: ((89, 212), (32, 239)), 14: ((152, 97), (219, 58)),
    15: ((234, 170), (292, 168)), 16: ((221, 236), (287, 267)), 17: ((150, 219), (230, 267)),
    18: ((104, 219), (48, 246)), 19: ((91, 213), (21, 249)), 20: ((225, 192), (285, 188)),
    21: ((151, 234), (230, 263)), 22: ((123, 237), (177, 285)), 23: ((165, 247), (210, 283)),
}
# Legs hidden behind Kain's blade, redrawn by hand as ink shapes (frame pixels).
LEGS = {   # (knee, ankle, knee radius, ankle radius)
    0: [((183, 236), (181, 264), 9, 7)], 1: [((186, 236), (179, 265), 9, 7)],
    2: [((189, 236), (181, 266), 9, 7)], 3: [((186, 236), (179, 265), 9, 7)],
    5: [((140, 214), (131, 246), 8, 6.5)],
    12: [((205, 236), (194, 262), 9, 7)], 17: [((199, 234), (195, 262), 9, 7)],
    21: [((207, 246), (196, 264), 9, 7)], 22: [((146, 244), (122, 266), 8, 7)],
}
HILT = 50      # guard-to-pommel length behind the blade base
GRIP = 15      # hand centre behind the blade base
RUN = (6, 7, 8, 9, 10, 11, 13, 18, 19)
# Staff/bo length behind and in front of the hand, per Kain frame; the staff head goes on the
# front end when the flag is set, otherwise on whichever end is higher.
STAFF = {k: (18, 98, True) for k in RUN} | {15: (40, 72, True), 20: (40, 72, True), 16: (20, 100, True)}
BO = {k: (48, 104) for k in RUN}
HILT_SHORT = {k: 20 for k in RUN} | {15: 24, 20: 24, 16: 28, 14: 66}   # pommel hidden by the forearm

# Kain's head per frame: hair centre x, y, hair radius, visible eye x, y (frame pixels).
HEAD = {
    0: (162, 114, 16, 170, 121), 1: (163, 113, 16, 171, 120), 2: (164, 110, 16, 172, 117),
    3: (162, 114, 16, 170, 121), 4: (173, 104, 16, 181, 111), 5: (162, 114, 16, 170, 122),
    6: (196, 141, 17, 201, 151), 7: (192, 137, 17, 200, 148), 8: (186, 150, 17, 195, 162),
    9: (186, 135, 17, 194, 147), 10: (191, 137, 17, 200, 148), 11: (190, 141, 17, 199, 153),
    12: (170, 113, 16, 179, 120), 13: (182, 129, 16, 191, 141), 14: (183, 122, 15, 189, 134),
    15: (168, 124, 16, 177, 135), 16: (185, 131, 16, 194, 143), 17: (170, 110, 16, 178, 118),
    18: (195, 162, 17, 197, 175), 19: (188, 143, 17, 196, 155), 20: (188, 158, 16, 193, 170),
    21: (175, 142, 16, 178, 149), 22: (104, 124, 15, 122, 121), 23: (98, 140, 18, 118, 130),
}
INK = np.array([14, 12, 9])
IVORY = np.array([226, 201, 162])
CHARS = {
    #         accent colour      weapon
    'Orin':   ((132, 64, 186), 'staff'),
    'Ruan':   ((196, 38, 30), None),
    'Taek':   ((66, 110, 202), 'bo'),
    'Vesper': ((36, 156, 128), 'dagger'),
}
# Taek keeps his 16-frame 4x4 order; each slot borrows the closest Kain pose.
TAEK_FROM_KAIN = [0, 2, 6, 9, 4, 5, 22, 21, 13, 15, 16, 12, 18, 19, 14, 16]
TAEK_SIZE, TAEK_SCALE = 384, (144 / 320) / (158 / 384)


def disk(r):
    return [(dy, dx) for dy in range(-r, r + 1) for dx in range(-r, r + 1) if dx * dx + dy * dy <= r * r]


def morph(m, r, grow):
    out = np.zeros_like(m) if grow else np.ones_like(m)
    p = np.pad(m, r, constant_values=not grow)
    h, w = m.shape
    for dy, dx in disk(r):
        s = p[r + dy:r + dy + h, r + dx:r + dx + w]
        out = (out | s) if grow else (out & s)
    return out


def capsule(a, b, r, shape):
    ys, xs = np.mgrid[0:shape[0], 0:shape[1]] + .5
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    t = np.clip(((xs - a[0]) * d[0] + (ys - a[1]) * d[1]) / max(d @ d, 1e-6), 0, 1)
    return (xs - a[0] - t * d[0]) ** 2 + (ys - a[1] - t * d[1]) ** 2 <= r * r


def taper(a, b, r0, r1, shape):
    ys, xs = np.mgrid[0:shape[0], 0:shape[1]] + .5
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    t = np.clip(((xs - a[0]) * d[0] + (ys - a[1]) * d[1]) / max(d @ d, 1e-6), 0, 1)
    r = r0 + (r1 - r0) * t
    return (xs - a[0] - t * d[0]) ** 2 + (ys - a[1] - t * d[1]) ** 2 <= r * r


def remove_sword(f, k):
    base, tip = (np.array(p, float) for p in SWORD[k])
    d = (tip - base) / np.linalg.norm(tip - base)
    grip = base - d * (GRIP + 5 * (k in RUN))
    shape = f.shape[:2]
    alpha = f[..., 3] > 0
    rgb = f[..., :3]
    mx, mn = rgb.max(-1), rgb.min(-1)
    cream = alpha & (mx > 140) & ((mx - mn) / np.maximum(mx, 1) < .45)
    near = taper(base - d * 3, tip + d * 6, 18, 12, shape)
    sword = taper(base - d * 2, tip + d * 5, 12, 6, shape) | capsule(base - d * HILT_SHORT.get(k, HILT), base, 8, shape)
    sword |= capsule(base - d * 5, base + d * 2, 13, shape)                        # cross guard
    sword |= near & morph(cream & near, 3, True)                                    # blade edge outline
    sword &= ~capsule(grip, grip, 7, shape)                                         # keep the fist
    legs = np.zeros(shape, bool)
    for knee, ankle, r0, r1 in LEGS.get(k, []):
        legs |= taper(knee, ankle, r0, r1, shape)
    alpha |= legs
    body = alpha & ~sword | legs
    closed = morph(morph(body, 8, True), 8, False)
    refill = (sword & alpha & closed) | (legs & (sword | (f[..., 3] == 0)))
    f[sword, 3] = 0
    # Thin outline scraps left around the old blade.
    zone = taper(base - d * (HILT_SHORT.get(k, HILT) + 14), tip + d * 8, 22, 16, shape) & ~capsule(grip, grip, 7, shape)
    solid = morph(morph(f[..., 3] > 0, 2, False), 2, True)
    sat = (mx - mn) / np.maximum(mx, 1)
    scraps = zone & (f[..., 3] > 0) & ~solid & ~(sat > .45)
    f[scraps, 3] = 0
    rng = np.random.default_rng(k)
    tone = INK + (rng.random(refill.sum()) < .04)[:, None] * np.array([22, 18, 14])
    f[refill, :3] = tone
    f[refill, 3] = 255
    return grip, d


def dye(f, accent):
    a = f[..., 3] > 0
    rgb = f[..., :3] / 255.
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-6)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(mx == r, ((g - b) / np.maximum(mx - mn, 1e-6)) % 6, 0) * 60
    orange = a & (mx == r) & (hue < 48) & (sat > .45) & (mx > .25)
    k = np.clip(mx / .84, 0, 1.25)[..., None]
    acc = np.array(accent, float)
    col = np.where(k > 1, acc + (IVORY - acc) * (k - 1) * 2.2, acc * k)
    w = np.clip((sat - .45) / .2, 0, 1)[..., None]
    mix = col * w + f[..., :3] * (1 - w)
    f[orange, :3] = np.clip(mix[orange], 0, 255)


def ellipse(cx, cy, rx, ry, shape):
    ys, xs = np.mgrid[0:shape[0], 0:shape[1]] + .5
    return ((xs - cx) / rx) ** 2 + ((ys - cy) / ry) ** 2 <= 1


def identity(f, k, name, accent):
    """Paint each fighter's own look (from the character-select art) over Kain's body."""
    shape = f.shape[:2]
    cx, cy, r, ex, ey = HEAD[k]
    a = f[..., 3] > 0
    rgb = f[..., :3]
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1)
    face = ellipse(ex - 1, ey + 5, 8, 9, shape)
    hair = a & (mx < 95) & ellipse(cx, cy, r + 3, r + 3, shape) & ~face & ~((sat > .45) & (mx > 70))
    rng = np.random.default_rng(100 + k)
    noise = rng.random(shape)
    clumps = np.asarray(Image.fromarray((rng.random(shape) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.3))) / 255.
    clumps = (clumps - clumps.mean()) / max(clumps.std(), 1e-6)                 # curl-sized blobs
    edge = hair & ~morph(a, 1, False)                                          # keep the ink outline
    inner = hair & ~edge
    trim = a & (mx > 120) & (sat < .45) & ~face
    if name == 'Orin':                                   # salt-and-pepper curls, monocle, bronze trims
        grey = np.where(clumps[..., None] > .35, [176, 170, 158], np.where(clumps[..., None] > -.45, [104, 100, 92], [30, 28, 25]))
        f[inner, :3] = grey[inner]
        f[trim, :3] = np.array([206, 152, 74]) * (mx[trim, None] / 226)
        paint(f, lambda dr, z: (dr.ellipse([((ex - 3.4) * z, (ey - 3.4) * z), ((ex + 3.4) * z, (ey + 3.4) * z)], fill=(14, 12, 9, 255)),
                                dr.ellipse([((ex - 2.4) * z, (ey - 2.4) * z), ((ex + 2.4) * z, (ey + 2.4) * z)], fill=(214, 160, 70, 255)),
                                dr.ellipse([((ex - 1.4) * z, (ey - 1.4) * z), ((ex + 1.4) * z, (ey + 1.4) * z)], fill=(246, 168, 48, 255)),
                                dr.line([(ex * z, (ey + 2.5) * z), ((ex - 2) * z, (ey + 9) * z)], fill=(214, 160, 70, 255), width=z)),
              np.zeros(shape, bool))
    elif name == 'Ruan':                                 # warm brown hair, high knot with a crimson tie
        brown = np.where(clumps[..., None] > .5, [96, 60, 36], [44, 28, 18])
        f[inner, :3] = brown[inner]
        ys, xs = np.nonzero(hair)
        by = ys.min() + 1
        bx = xs[ys < by + 4].mean() - 5
        paint(f, lambda dr, z: (dr.ellipse([((bx - 6.5) * z, (by - 7) * z), ((bx + 6.5) * z, (by + 5) * z)], fill=(14, 12, 9, 255)),
                                dr.ellipse([((bx - 5) * z, (by - 5.5) * z), ((bx + 5) * z, (by + 3.5) * z)], fill=(58, 36, 24, 255)),
                                dr.rectangle([((bx - 5) * z, (by + 3) * z), ((bx + 5) * z, (by + 6.5) * z)], fill=tuple(accent) + (255,), outline=(14, 12, 9, 255), width=z)),
              np.zeros(shape, bool))
    elif name == 'Taek':                                 # hair swept back in long strands
        def strands(dr, z):
            for i, (dy, ln) in enumerate(((-r + 3, 9), (-r + 8, 12), (-r + 13, 8))):
                root = (cx - 2, cy + dy)
                tip = (cx - r - ln, cy + dy - 2 + i * 2)
                dr.polygon([(root[0] * z, (root[1] - 4) * z), (tip[0] * z, tip[1] * z), (root[0] * z, (root[1] + 5) * z)], fill=(14, 12, 9, 255))
        paint(f, strands, np.zeros(shape, bool))
    elif name == 'Vesper':                               # pale undercut, half-face respirator, steel trims
        ys = np.mgrid[0:shape[0], 0:shape[1]][0]
        top = inner & (ys < min(cy, ey - 3))                                    # fringe on top, shaved sides stay dark
        pale = np.where(clumps[..., None] > -.6, [234, 224, 202], [150, 146, 136])
        f[top, :3] = pale[top]
        f[trim, :3] = np.array([172, 182, 186]) * (mx[trim, None] / 226)
        def mask(dr, z):
            box = [((ex - 8) * z, (ey + 3) * z), ((ex + 3.5) * z, (ey + 11.5) * z)]
            dr.rounded_rectangle(box, radius=3 * z, fill=(14, 12, 9, 255))
            dr.rounded_rectangle([((ex - 6.8) * z, (ey + 4.2) * z), ((ex + 2.3) * z, (ey + 10.3) * z)], radius=2 * z, fill=(128, 136, 140, 255))
            dr.rectangle([((ex - 5.5) * z, (ey + 6.4) * z), ((ex + 2.3) * z, (ey + 8) * z)], fill=tuple(accent) + (255,))
        paint(f, mask, np.zeros(shape, bool))


def paint(f, draw_fn, keep):
    """Draw a weapon at 4x on a layer, then composite it with the fist pixels kept on top."""
    h, w = f.shape[:2]
    layer = Image.new('RGBA', (w * 4, h * 4), (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(layer), 4)
    lay = np.asarray(layer.resize((w, h), Image.BOX)).astype(float)
    on = (lay[..., 3] > 110) & ~keep
    f[on, :3] = lay[on, :3] / (lay[on, 3:4] / 255)
    f[on, 3] = 255


def line(dr, z, a, b, width, color):
    dr.line([tuple(np.array(a) * z), tuple(np.array(b) * z)], fill=color, width=int(width * z))


def clamp_end(p, d, length, size):
    for _ in range(200):
        q = p + d * length
        if 6 <= q[0] <= size - 6 and 6 <= q[1] <= size - 6:
            return length
        length -= 1
    return length


def weapon(f, kind, grip, d, accent, k):
    size = f.shape[0]
    n = np.array([d[1], -d[0]])
    if n[1] > 0:
        n = -n                                           # highlight on the upper side
    fist = capsule(grip, grip, 6, f.shape[:2]) & (f[..., 3] > 0)
    tup = lambda v: tuple(int(c) for c in v)
    if kind in ('staff', 'bo'):
        if kind == 'staff':
            back, fore, head_front = STAFF.get(k, (70, 96, False))
        else:
            (back, fore), head_front = BO.get(k, (86, 86)), False
        back = clamp_end(grip, -d, back, size)
        fore = clamp_end(grip, d, fore, size)
        a, b = grip - d * back, grip + d * fore

        def draw(dr, z):
            line(dr, z, a, b, 6, (14, 12, 9, 255))
            line(dr, z, a + n * 1.2, b + n * 1.2, 1.3, tup(IVORY) + (255,))
            line(dr, z, a, b, 3.4, (14, 12, 9, 255))
            if kind == 'bo':
                for e, s in ((a, d), (b, -d)):
                    line(dr, z, e, e + s * 10, 8, (14, 12, 9, 255))
                    line(dr, z, e + s * 1.5, e + s * 8.5, 4.6, (176, 128, 70, 255))
                    line(dr, z, e + s * 1.5 + n, e + s * 8.5 + n, 1.4, (226, 190, 130, 255))
            else:
                top, down = (b, -d) if head_front or b[1] < a[1] else (a, d)
                c = top - down * 5
                r = 8.5
                dr.ellipse([tuple((c - r) * z), tuple((c + r) * z)], outline=(14, 12, 9, 255), width=int(4.2 * z))
                dr.ellipse([tuple((c - r + 1.4) * z), tuple((c + r - 1.4) * z)], outline=(198, 156, 82, 255), width=int(1.6 * z))
                dr.ellipse([tuple((c - 4) * z), tuple((c + 4) * z)], fill=(14, 12, 9, 255))
                dr.ellipse([tuple((c - 2.8) * z), tuple((c + 2.8) * z)], fill=(236, 152, 44, 255))
                dr.ellipse([tuple((c - 1.6 + n * .6) * z), tuple((c - .4 + n * .6) * z)], fill=(255, 226, 160, 255))
                t0 = top + down * 9
                line(dr, z, t0, t0 + down * 7, 7.5, (14, 12, 9, 255))
                line(dr, z, t0 + down, t0 + down * 6, 5, tup(accent) + (255,))
                tail = t0 + down * 4 - n * 3
                dr.polygon([tuple(tail * z), tuple((tail - n * 13 + down * 6) * z), tuple((tail - n * 9 + down * 10) * z)],
                           fill=tup(accent) + (255,), outline=(14, 12, 9, 255))
        paint(f, draw, fist)
    elif kind == 'dagger':
        a, b = grip + d * 4, grip + d * 40

        def draw(dr, z):
            p = lambda v: tuple(v * z)
            mid = a + d * 24
            body = [a + n * 2.6, mid + n * 2.2, b, mid - n * 2.2, a - n * 2.6]
            dr.polygon([p(v) for v in [a + n * 4, mid + n * 3.6, b + d * 2, mid - n * 3.6, a - n * 4]], fill=(14, 12, 9, 255))
            dr.polygon([p(v) for v in body], fill=tup(IVORY) + (255,))
            line(dr, z, a + d * 2, b - d * 6, 1.6, (14, 12, 9, 255))
            line(dr, z, grip - n * 6.5 + d * 3, grip + n * 6.5 + d * 3, 3.6, (14, 12, 9, 255))
            g = grip + d * 3
            dr.ellipse([p(g - 2.2), p(g + 2.2)], fill=tup(accent) + (255,))
            line(dr, z, grip - d * 9, grip - d * 13, 5, (14, 12, 9, 255))
        paint(f, draw, fist)


def drop_specks(f, keep=40):
    """Remove small loose bits (old pommel, hilt slivers) that no longer touch the body."""
    m = f[..., 3] > 0
    seen = np.zeros_like(m)
    h, w = m.shape
    for y, x in zip(*np.nonzero(m)):
        if seen[y, x]:
            continue
        stack, part = [(y, x)], []
        seen[y, x] = True
        while stack:
            cy, cx = stack.pop()
            part.append((cy, cx))
            for yy in (cy - 1, cy, cy + 1):
                for xx in (cx - 1, cx, cx + 1):
                    if 0 <= yy < h and 0 <= xx < w and m[yy, xx] and not seen[yy, xx]:
                        seen[yy, xx] = True
                        stack.append((yy, xx))
        if len(part) < keep:
            ys, xs = zip(*part)
            f[list(ys), list(xs), 3] = 0


def kain_frame(sheet, k):
    return sheet[k // 6 * S:k // 6 * S + S, k % 6 * S:k % 6 * S + S].copy()


def to_taek(f):
    """Place a 320 Kain frame on Taek's 384 canvas so it draws at Kain's on-screen size."""
    img = Image.fromarray(f.astype(np.uint8))
    n = round(S * TAEK_SCALE)
    img = img.resize((n, n), Image.NEAREST)
    canvas = Image.new('RGBA', (TAEK_SIZE, TAEK_SIZE), (0, 0, 0, 0))
    canvas.alpha_composite(img, (round(192 - 160 * TAEK_SCALE), round(TAEK_SIZE * .9 - 288 * TAEK_SCALE)))
    return np.asarray(canvas).astype(float)


def build(name):
    accent, kind = CHARS[name]
    sheet = np.asarray(Image.open(KAIN).convert('RGBA')).astype(float)
    order = TAEK_FROM_KAIN if name == 'Taek' else list(range(24))
    os.makedirs(f'{OUT}/{name}', exist_ok=True)
    for i, k in enumerate(order):
        f = kain_frame(sheet, k)
        grip, d = remove_sword(f, k)
        dye(f, accent)
        identity(f, k, name, accent)
        if kind:
            weapon(f, kind, grip, d, accent, k)
        drop_specks(f)
        if name == 'Taek':
            f = to_taek(f)
        Image.fromarray(np.clip(f, 0, 255).astype(np.uint8)).save(f'{OUT}/{name}/{i:02d}.png')


if __name__ == '__main__':
    for character in CHARS:
        build(character)
        print('built', character)
