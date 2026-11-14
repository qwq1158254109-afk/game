"""把 Aseprite 逐笔样张拼成评审图：8× 剪影 / 8× 上色 / 贴回原角色 4× / 1:1 同屏。

用法：python Tools/build_arm_sample_review.py
"""

from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Art/Baseline/player_arm_walk_v2"
OUT = SRC / "review"
OUT.mkdir(parents=True, exist_ok=True)
BG = (58, 58, 64)

col = Image.open(SRC / "colored_v3.png").convert("RGBA")
sil = Image.new("RGBA", col.size, (0, 0, 0, 0))
sil.putdata([(0, 0, 0, a) for _, _, _, a in col.getdata()])
ref = Image.open(ROOT / "Art/Baseline/frames/player_idle_down.png").convert("RGBA")


def on_bg(im, scale=1):
    cell = Image.new("RGBA", im.size, BG + (255,))
    cell.alpha_composite(im)
    return cell.convert("RGB").resize((64 * scale, 64 * scale), Image.NEAREST)


composite = Image.new("RGBA", ref.size, (0, 0, 0, 0))
composite.alpha_composite(ref)
composite.alpha_composite(col)

W, H = 1400, 900
sheet = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(sheet)

# 原帧左臂局部 8×（形体参照）
crop = Image.new("RGBA", (32, 22), (0, 0, 0, 0))
crop.alpha_composite(ref.crop((14, 28, 46, 50)), (0, 0))
cell = Image.new("RGBA", crop.size, BG + (255,))
cell.alpha_composite(crop)
sheet.paste(cell.convert("RGB").resize((256, 176), Image.NEAREST), (16, 40))

sheet.paste(on_bg(sil, 8), (300, 40))
sheet.paste(on_bg(col, 8), (836, 40))
sheet.paste(on_bg(ref, 4), (16, 590))
sheet.paste(on_bg(composite, 4), (288, 590))
# 1:1 同屏（原尺寸，不加任何缩放）
for k, im in enumerate((crop, sil, col, composite)):
    sheet.paste(on_bg(im, 1) if im.size == (64, 64) else
                Image.new("RGB", (64, 64), BG), (580 + k * 72, 590))
sheet.paste(Image.new("RGB", (32, 22), BG), (580, 590))
cell1 = Image.new("RGBA", crop.size, BG + (255,))
cell1.alpha_composite(crop)
sheet.paste(cell1.convert("RGB"), (580, 590))

d.text((16, 16), "0 original idle arm 8x (reference)", fill=(235, 235, 240))
d.text((300, 16), "1 silhouette 8x", fill=(235, 235, 240))
d.text((836, 16), "2 six-step color 8x", fill=(235, 235, 240))
d.text((16, 566), "3 original 4x / with new arm 4x (overlay preview)", fill=(235, 235, 240))
d.text((580, 566), "4 1:1 same screen", fill=(235, 235, 240))
sheet.save(OUT / "arm_sample_v3.png")
print("saved", OUT / "arm_sample_v3.png")
