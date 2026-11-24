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
# Partition original pixels so the untucked pose reconstructs the source exactly.
backleg = part([(148,174),(169,179),(172,201),(158,218),(157,238),(143,248),(137,232),(143,215)])
remaining=s.copy()
layers=[]
for layer in (arm,leg,backleg,cloth):
    from PIL import ImageChops
    alpha=ImageChops.darker(layer.getchannel('A'),remaining.getchannel('A'))
    layer.putalpha(alpha)
    remaining.putalpha(ImageChops.subtract(remaining.getchannel('A'),alpha))
    layers.append(layer)
arm,leg,backleg,cloth=layers
upper=remaining

def tuck(amount):
    out = Image.new('RGBA', s.size)
    def put(layer, angle, center, offset):
        out.alpha_composite(layer.rotate(angle*amount, Image.Resampling.BICUBIC, center=center),
                            (round(offset[0]*amount),round(offset[1]*amount)))
    put(backleg, -120, (157,183), (10,-10))
    put(leg, 55, (175,173), (-8,-22))
    put(cloth, 20, (160,166), (0,-3))
    put(upper, -55, (168,163), (-3,8))
    put(arm, 110, (143,137), (-25,20))
    return out

# Six strong tucked silhouettes: no slow anticipation or unfold frames.
frames=[]
for i in range(6):
    frame=tuck(1).rotate(-i*60,Image.Resampling.BICUBIC,center=(160,175))
    bounds=frame.getbbox()
    assert bounds and bounds[0]>0 and bounds[1]>0 and bounds[2]<320 and bounds[3]<320
    frames.append(frame)
sheet=Image.new('RGBA',(960,640))
for i,frame in enumerate(frames):
    sheet.alpha_composite(frame,((i%3)*320,(i//3)*320))
sheet.save(ROOT/'Assets/Art/KainComboFX/Sprite_KainDoubleJump.png')
