"""Build Kain-style extra pose sheets for the other fighters; requires Pillow.

Like Tools/Art/build_kain_double_jump.py and build_kain_hurt.py, these sheets only
repose existing pixels from each fighter's (ink-recolored) atlas:
  Sprite_<Name>DoubleJump.png  six cells (3x2): the more compact jump/fall pose, tucked and spun 60 degrees per frame.
  Sprite_<Name>UltimateHurt.png  four cells (4x1): hurt poses with the upper body recoiling.
Cells keep the source canvas size and feet line, so they draw at the same scale as the atlas.
Run after Tools/Art/AssembleKainRoster.lua and the atlas export.
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
# name: (cell size, columns, jump/fall frames, hurt frames)
FIGHTERS = {
    'Orin': (320, 6, (4, 5), (22, 23)),
    'Ruan': (320, 6, (4, 5), (22, 23)),
    'Vesper': (320, 6, (4, 5), (22, 23)),
    'Taek': (384, 4, (4, 5), (6, 6)),
}
HURT_ANGLES = (-12, 16, -24, 28)  # same recoil sequence as Kain's ultimate hurt sheet


def frame(atlas, size, columns, index):
    x, y = index % columns * size, index // columns * size
    return atlas.crop((x, y, x + size, y + size))


def inside(image):
    box = image.getbbox()
    w, h = image.size
    return box and box[0] > 0 and box[1] > 0 and box[2] < w and box[3] < h


def double_jump(source, size):
    box = source.getbbox()
    body = source.crop(box)
    # Tuck like Kain's compact roll and spin around the body centre, placed where Kain's roll sits (y = 0.547).
    for scale in (0.66, 0.6, 0.54):
        w, h = round(body.width * scale), round(body.height * scale)
        tucked = body.resize((w, h), Image.Resampling.LANCZOS)
        cx, cy = size / 2, size * 0.547
        cells = []
        for i in range(6):
            cell = Image.new('RGBA', (size, size))
            cell.alpha_composite(tucked, (round(cx - w / 2), round(cy - h / 2)))
            cells.append(cell.rotate(-i * 60, Image.Resampling.BICUBIC, center=(cx, cy)))
        if all(inside(c) for c in cells):
            return cells
    raise AssertionError('Roll pose does not fit its cell')


def ultimate_hurt(sources, size):
    cells = []
    for index, angle in enumerate(HURT_ANGLES):
        source = sources[index % 2]
        top, bottom = source.getbbox()[1], source.getbbox()[3]
        waist = round(bottom - 0.42 * (bottom - top))
        alpha = source.getchannel('A')
        row = [x for x in range(size) if alpha.getpixel((x, waist)) > 0]
        pivot = ((min(row) + max(row)) / 2 if row else size / 2, waist)
        # Overlap at the waist keeps the seam closed while the upper body recoils.
        upper = source.copy()
        upper.paste((0, 0, 0, 0), (0, waist + 6, size, size))
        lower = source.copy()
        lower.paste((0, 0, 0, 0), (0, 0, size, waist - 6))
        lower.alpha_composite(upper.rotate(angle, Image.Resampling.BICUBIC, center=pivot))
        assert inside(lower), 'Hurt pose crosses its cell'
        cells.append(lower)
    return cells


def save(cells, size, columns, path):
    rows = (len(cells) + columns - 1) // columns
    sheet = Image.new('RGBA', (columns * size, rows * size))
    for i, cell in enumerate(cells):
        sheet.alpha_composite(cell, (i % columns * size, i // columns * size))
    sheet.save(path)


def compact(images):
    def area(image):
        box = image.getbbox()
        return (box[2] - box[0]) * (box[3] - box[1])
    return min(images, key=area)


for name, (size, columns, air, hurt) in FIGHTERS.items():
    folder = ROOT / 'Assets/Resources' / name
    atlas = Image.open(folder / f'Sprite_{name}.png').convert('RGBA')
    save(double_jump(compact([frame(atlas, size, columns, i) for i in air]), size), size, 3, folder / f'Sprite_{name}DoubleJump.png')
    save(ultimate_hurt([frame(atlas, size, columns, i) for i in hurt], size), size, 4, folder / f'Sprite_{name}UltimateHurt.png')
