"""拼接评审图：原帧 / 拼接后 / 肩部局部 / 1:1 同屏。"""

from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Art/Baseline/player_arm_walk_v2"
OUT = SRC / "review"
OUT.mkdir(parents=True, exist_ok=True)
BG = (58, 58, 64)

ref = Image.open(ROOT / "Art/Baseline/frames/player_idle_down.png").convert("RGBA")
fit = Image.open(SRC / "arm_fit.png").convert("RGBA")


def panel(im, scale):
    cell = Image.new("RGBA", im.size, BG + (255,))
    cell.alpha_composite(im)
    return cell.convert("RGB").resize((im.width * scale, im.height * scale), Image.NEAREST)


sheet = Image.new("RGB", (1320, 800), BG)
d = ImageDraw.Draw(sheet)
sheet.paste(panel(ref, 8), (16, 40))
sheet.paste(panel(fit, 8), (552, 40))

crop = fit.crop((16, 30, 34, 48))
cell = Image.new("RGBA", crop.size, BG + (255,))
cell.alpha_composite(crop)
sheet.paste(cell.convert("RGB").resize((216, 216), Image.NEAREST), (1090, 40))

sheet.paste(panel(ref, 1), (16, 620))
sheet.paste(panel(fit, 1), (96, 620))

d.text((16, 16), "1 before (original idle)", fill=(235, 235, 240))
d.text((552, 16), "2 after arm fit (position + layer order fixed)", fill=(235, 235, 240))
d.text((1090, 16), "3 joint 12x", fill=(235, 235, 240))
d.text((16, 596), "4 1:1 same screen", fill=(235, 235, 240))
sheet.save(OUT / "arm_fit_review.png")
print("saved", OUT / "arm_fit_review.png")
