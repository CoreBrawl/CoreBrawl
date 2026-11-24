"""Build a double-jump sheet by reposing existing Kain pixels; requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parents[2]
s = Image.open(ROOT/'Assets/Resources/TrainingInk/Sprite_InkWarrior.png').convert('RGBA').crop((1280, 0, 1600, 320))
def part(poly):
    mask = Image.new('L', s.size)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    result = Image.new('RGBA', s.size)
    result.paste(s, (0, 0), mask)
    return result
upper = part([(75,82),(198,82),(197,140),(183,158),(177,167),(148,167),(145,143),(137,137),(136,121),(75,135)])
arm = part([(142,132),(151,141),(135,164),(127,189),(138,213),(146,280),(128,277),(111,225),(108,186),(117,154)])
leg = part([(176,162),(198,164),(219,176),(221,190),(202,205),(187,218),(178,226),(168,219),(171,204),(183,190),(167,183)])
cloth = part([(151,163),(176,163),(165,183),(145,199),(130,206),(135,191)])
def tuck(amount):
    out = Image.new('RGBA', s.size)
    def put(layer, angle, center, offset):
        out.alpha_composite(layer.rotate(angle, Image.Resampling.NEAREST, center=center), offset)
    put(leg, -10, (175,173), (-15,-3))
    put(leg, 12+12*amount, (175,173), (0,-int(8+10*amount)))
    put(cloth, 20, (160,166), (0,-3))
    # Original torso underlap hides seams between the relocated limbs.
    bridge = s.crop((150,145,175,166))
    out.alpha_composite(bridge,(151,149))
    put(upper, -12-12*amount, (168,163), (0,-3))
    put(arm, 88+12*amount, (143,137), (3,0))
    return out
frames=[]
for i, angle in enumerate([0,25,65,110,160,210,260,305,340,360]):
    if i in (0,9):
        frame=s.copy()
    else:
        frame=tuck(min(1,(i if i<5 else 9-i)/3)).rotate(-angle,Image.Resampling.NEAREST,center=(160,175))
    assert frame.getbbox() and frame.getbbox()[0]>0 and frame.getbbox()[2]<320
    frames.append(frame)
sheet=Image.new('RGBA',(1600,640))
for i,frame in enumerate(frames):
    sheet.alpha_composite(frame,((i%5)*320,(i//5)*320))
sheet.save(ROOT/'Assets/Art/KainComboFX/Sprite_KainDoubleJump.png')
