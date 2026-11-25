"""生成四向直立摆臂行走帧的预览：整组 4× 对照、1:1 同屏、单方向 8× 放大、非等时循环 GIF。

用法：python Tools/build_arm_walk_preview.py
产物：Art/Baseline/player_arm_walk_v1/review/
"""

from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Art/Baseline/player_arm_walk_v1"
OUT = SRC / "review"
OUT.mkdir(parents=True, exist_ok=True)
DIRS = ["down", "up", "left", "right"]
BG = (58, 58, 64)
DUR = [160, 110, 90, 110, 160, 110, 90, 110]

frames = {
    d: [Image.open(SRC / f"{d}_walk_{i}.png").convert("RGBA") for i in range(8)]
    for d in DIRS
}


def paste_grid(sheet, imgs, x0, y0, scale, label, draw=None):
    for i, im in enumerate(imgs):
        cell = Image.new("RGBA", im.size, BG + (255,))
        cell.alpha_composite(im)
        big = cell.convert("RGB").resize((64 * scale, 64 * scale), Image.NEAREST)
        sheet.paste(big, (x0 + i * 64 * scale, y0))
    if draw is not None:
        draw.text((x0 + 4, y0 - 14), label, fill=(235, 235, 240))


# 整组 4×：4 行（方向）× 8 列（帧）
scale = 4
sheet = Image.new("RGB", (8 * 64 * scale, 4 * (64 * scale + 20)), BG)
draw = ImageDraw.Draw(sheet)
for row, d in enumerate(DIRS):
    paste_grid(sheet, frames[d], 0, row * (64 * scale + 20) + 18, scale, d, draw)
sheet.save(OUT / "four_dir_4x.png")

# 1:1 同屏：原尺寸并排，不加任何缩放
sheet = Image.new("RGB", (8 * 64, 4 * (64 + 16)), BG)
draw = ImageDraw.Draw(sheet)
for row, d in enumerate(DIRS):
    paste_grid(sheet, frames[d], 0, row * 80 + 14, 1, d, draw)
sheet.save(OUT / "four_dir_1x.png")

# 单方向 8× 并排（down，2 行 × 4 列）
scale = 8
sheet = Image.new("RGB", (4 * 64 * scale, 2 * (64 * scale + 20)), BG)
for row in range(2):
    paste_grid(sheet, frames["down"][row * 4:(row + 1) * 4], 0, row * (64 * scale + 20) + 18, scale, "")
sheet.save(OUT / "down_8x.png")

# 四向循环 GIF：非等时，整数倍最近邻放大
for d in DIRS:
    gifs = []
    for im in frames[d]:
        cell = Image.new("RGBA", im.size, BG + (255,))
        cell.alpha_composite(im)
        gifs.append(cell.convert("RGB").resize((256, 256), Image.NEAREST))
    gifs[0].save(
        OUT / f"{d}_preview.gif", save_all=True, append_images=gifs[1:],
        duration=DUR, loop=0, optimize=False,
    )

print("preview written:", OUT)
for p in sorted(OUT.iterdir()):
    print(" ", p.name, p.stat().st_size)
