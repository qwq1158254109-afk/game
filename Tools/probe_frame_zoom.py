"""Render one frame at 16x with a 1 px grid and column/row rulers.

Usage:
    C:/Python314/python.exe Tools/probe_frame_zoom.py left_idle
    C:/Python314/python.exe Tools/probe_frame_zoom.py left_idle left_3
"""

import os
import sys

import numpy as np
from PIL import Image, ImageDraw

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
SCALE = 16
CANVAS = 64


def path_of(stem):
    return os.path.join(FRAME_DIR, "pink_player_%s.png" % stem)


def main():
    stems = sys.argv[1:] or ["left_idle"]
    cw = ch = CANVAS * SCALE
    pad = 34
    sheet = Image.new("RGBA", (len(stems) * (cw + pad) + pad, ch + 2 * pad), (250, 250, 250, 255))
    draw = ImageDraw.Draw(sheet)
    for i, stem in enumerate(stems):
        img = Image.open(path_of(stem)).convert("RGBA")
        x = pad + i * (cw + pad)
        y = pad
        for by in range(0, ch, SCALE * 4):
            for bx in range(0, cw, SCALE * 4):
                if (bx // (SCALE * 4) + by // (SCALE * 4)) % 2 == 0:
                    draw.rectangle([x + bx, y + by, x + bx + SCALE * 4 - 1,
                                    y + by + SCALE * 4 - 1], fill=(222, 222, 222, 255))
        sheet.alpha_composite(img.resize((cw, ch), Image.NEAREST), (x, y))
        draw.text((x, y - 14), stem, fill=(0, 0, 0, 255))
        for c in range(0, CANVAS + 1, 4):
            draw.line([x + c * SCALE, y, x + c * SCALE, y + ch], fill=(120, 120, 120, 60))
            draw.text((x + c * SCALE + 1, y + ch + 3), str(c), fill=(90, 90, 90, 255))
        for r in range(0, CANVAS + 1, 4):
            draw.line([x, y + r * SCALE, x + cw, y + r * SCALE], fill=(120, 120, 120, 60))
            draw.text((x - 18, y + r * SCALE), str(r), fill=(90, 90, 90, 255))
        a = np.array(img)
        op = a[:, :, 3] > 0
        rows = np.where(op.sum(axis=1) >= 2)[0]
        print("%s top=%d bottom=%d" % (stem, rows.min(), rows.max()))
    out = os.path.join(PROJECT, "_tmp_img", "frame_zoom_%s.png" % "_".join(stems))
    sheet.convert("RGB").save(out, "PNG")
    print(out)


if __name__ == "__main__":
    main()
