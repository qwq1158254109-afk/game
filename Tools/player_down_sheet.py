"""拼 down 走路四帧「改前 / 改后」4× 对照图（只做拼图与放大，不做任何像素改动）。

上排 = 改前（Art/Baseline/player_down_v1/before）
下排 = 改后（Art/Baseline/player_down_v1/after）
两排同一基线对齐：两边都是 64×64 画布、脚底都在第 62 行，所以直接并排即可对齐。
放大一律用最近邻整数倍（Image.NEAREST），不插值。

用法：python Tools/player_down_sheet.py
产物：Art/Baseline/player_down_v1/down_frames_before_after_x4.png
"""

import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
from PIL import Image, ImageDraw

SCALE = 4
GAP = 8
BASE = os.path.join("Art", "Baseline", "player_down_v1")
BEFORE, AFTER = os.path.join(BASE, "before"), os.path.join(BASE, "after")
OUT = os.path.join(BASE, "down_frames_before_after_x4.png")

BG = (38, 38, 46, 255)
LABEL = (240, 240, 240, 255)


def load(d, i):
    p = os.path.join(d, "pink_player_down_%d.png" % i)
    im = Image.open(p).convert("RGBA")
    assert im.size == (64, 64), (p, im.size)
    return im.resize((64 * SCALE, 64 * SCALE), Image.NEAREST)


def main():
    frames = 4
    cell = 64 * SCALE
    left = 44                                    # 左侧留给 "before/after" 标签
    w = left + frames * cell + (frames + 1) * GAP
    h = 2 * cell + 3 * GAP
    canvas = Image.new("RGBA", (w, h), BG)

    for row, (d, name) in enumerate(((BEFORE, "before"), (AFTER, "after"))):
        y = GAP + row * (cell + GAP)
        for i in range(frames):
            x = left + GAP + i * (cell + GAP)
            canvas.alpha_composite(load(d, i), (x, y))

    draw = ImageDraw.Draw(canvas)
    for row, name in enumerate(("before", "after")):
        y = GAP + row * (cell + GAP)
        draw.text((6, y + cell // 2 - 4), name, fill=LABEL)
    for i in range(frames):
        x = left + GAP + i * (cell + GAP)
        draw.text((x + 2, 1), "f%d" % i, fill=LABEL)

    canvas.save(OUT)
    print("->", OUT, canvas.size)


if __name__ == "__main__":
    main()
