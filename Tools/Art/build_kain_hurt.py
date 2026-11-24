"""Repose original warrior pixels into four directional hurt silhouettes."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[2]
atlas = Image.open(root / 'Assets/Resources/TrainingInk/Sprite_InkWarrior.png').convert('RGBA')
sheet = Image.new('RGBA', (1280, 320))
for index, (source, angle) in enumerate(((22, -12), (23, 16), (22, -24), (23, 28))):
    x, y = source % 6 * 320, source // 6 * 320
    frame = atlas.crop((x, y, x + 320, y + 320))
    # Overlap at the belt keeps the torso/hip seam closed while the upper body recoils.
    upper = frame.copy()
    upper.paste((0, 0, 0, 0), (0, 202, 320, 320))
    lower = frame.copy()
    lower.paste((0, 0, 0, 0), (0, 0, 320, 190))
    lower.alpha_composite(upper.rotate(angle, Image.Resampling.BICUBIC, center=(167, 196)))
    bounds = lower.getbbox()
    assert bounds and bounds[0] > 0 and bounds[2] < 320 and bounds[1] > 0 and bounds[3] < 320
    sheet.alpha_composite(lower, (index * 320, 0))
sheet.save(root / 'Assets/Art/KainComboFX/Sprite_KainUltimateHurt.png')
