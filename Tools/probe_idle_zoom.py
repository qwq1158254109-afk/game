"""Zoom sheet: one direction's four walk frames plus its idle frame, 12x, with a
reference line at the foot row and at each frame's top row, so vertical drift between
frames is visible without guessing.

Usage:
    C:/Python314/python.exe Tools/probe_idle_zoom.py left
    C:/Python314/python.exe Tools/probe_idle_zoom.py down
"""

import os
import sys

import numpy as np
from PIL import Image, ImageDraw

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
SCALE = 12
DIRS = sys.argv[1:] or ["down", "left"]


def top_row(a):
    op = a[:, :, 3] > 0
    return int(np.where(op.sum(axis=1) >= 2)[0].min())


def main():
    cw = ch = 64 * SCALE
    pad, label = 10, 20
    sheet = Image.new("RGBA", (pad + 5 * (cw + pad), len(DIRS) * (ch + pad + label) + label),
                      (245, 245, 245, 255))
    draw = ImageDraw.Draw(sheet)
    for i, d in enumerate(DIRS):
        y = label + i * (ch + pad + label)
        draw.text((pad, y - 15), d, fill=(0, 0, 0, 255))
        imgs = [Image.open(os.path.join(FRAME_DIR, f"pink_player_{d}_{k}.png")).convert("RGBA")
                for k in range(4)]
        imgs.append(Image.open(os.path.join(FRAME_DIR, f"pink_player_{d}_idle.png")).convert("RGBA"))
        for k, img in enumerate(imgs):
            a = np.array(img).astype(int)
            x = pad + k * (cw + pad)
            for by in range(0, ch, 24):
                for bx in range(0, cw, 24):
                    if (bx // 24 + by // 24) % 2 == 0:
                        draw.rectangle([x + bx, y + by, x + bx + 23, y + by + 23],
                                       fill=(214, 214, 214, 255))
            sheet.alpha_composite(img.resize((cw, ch), Image.NEAREST), (x, y))
            t = top_row(a)
            draw.line([x, y + t * SCALE, x + cw, y + t * SCALE], fill=(0, 120, 255, 255), width=1)
            draw.line([x, y + 62 * SCALE, x + cw, y + 62 * SCALE], fill=(255, 0, 0, 255), width=1)
            draw.text((x + 3, y + 3), ("walk%d" % k) if k < 4 else "IDLE", fill=(150, 0, 0, 255))
            draw.text((x + 3, y + ch - 16), "top=%d" % t, fill=(0, 90, 220, 255))
    out = os.path.join(PROJECT, "_tmp_img", "idle_zoom_%s.png" % "_".join(DIRS))
    sheet.convert("RGB").save(out, "PNG")
    print(out)


if __name__ == "__main__":
    main()
