"""Prototype: turn a side walk frame into a standing pose by sliding the BACK leg only.

The side idle cannot come from AI (every generation drifts) and cannot be drawn by
hand (rejected twice), so the last option is to move pixels that already exist: take
walk frame 1, cut out the far leg, slide it toward the near leg, and put the near leg
back on top. Nothing is duplicated and no colour is invented.

Usage:
    C:/Python314/python.exe Tools/probe_leg_slide.py            # left, shifts 2/3/4
    C:/Python314/python.exe Tools/probe_leg_slide.py right
"""

import os
import sys

import numpy as np
from PIL import Image, ImageDraw

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
CANVAS = 64

# 方向 -> (切分行, 近腿列范围, 远腿列范围)。全部实测自 walk 第 1 帧：
#   left  近腿 x20-30（含描边），远腿 x31-40，两腿从第 56 行起分开
#   right 近腿 x33-48，远腿 x26-32，两腿从第 52 行起分开
SPEC = {
    "left": {"split": 56, "near": (20, 31), "far": (31, 48), "slide": -1},
    "right": {"split": 52, "near": (33, 48), "far": (20, 32), "slide": +1},
}


def slide(direction, shift):
    spec = SPEC[direction]
    src = Image.open(os.path.join(FRAME_DIR, "pink_player_%s_1.png" % direction)).convert("RGBA")
    split = spec["split"]
    nx0, nx1 = spec["near"]
    fx0, fx1 = spec["far"]

    near = src.crop((nx0, split, nx1, CANVAS))
    far = src.crop((fx0, split, fx1, CANVAS))

    out = src.copy()
    out.paste(Image.new("RGBA", (fx1 - fx0, CANVAS - split), (0, 0, 0, 0)), (fx0, split))
    out.paste(Image.new("RGBA", (nx1 - nx0, CANVAS - split), (0, 0, 0, 0)), (nx0, split))

    out.paste(far, (fx0 + shift, split), far)
    out.paste(near, (nx0, split), near)
    return out


def main():
    dirs = sys.argv[1:] or ["left"]
    shifts = (-1, -2, -3, -4) if dirs[0] == "left" else (1, 2, 3, 4)
    S = 12
    cw = ch = CANVAS * S
    pad = 8
    tiles = [("原 walk1", Image.open(os.path.join(FRAME_DIR, "pink_player_%s_1.png" % dirs[0])).convert("RGBA"))]
    for s in shifts:
        tiles.append(("shift %+d" % s, slide(dirs[0], s)))
    sheet = Image.new("RGBA", (pad + len(tiles) * (cw + pad), ch + 2 * pad), (255, 255, 255, 255))
    d = ImageDraw.Draw(sheet)
    for k, (label, img) in enumerate(tiles):
        bg = Image.new("RGBA", img.size, (255, 255, 255, 255))
        bg.alpha_composite(img)
        x = pad + k * (cw + pad)
        y = pad
        sheet.alpha_composite(bg.resize((cw, ch), Image.NEAREST), (x, y))
        d.rectangle([x, y, x + cw - 1, y + ch - 1], outline=(190, 190, 190, 255))
        d.text((x + 2, y - 11), label, fill=(0, 0, 0, 255))
    out = os.path.join(PROJECT, "_tmp_img", "leg_slide_%s.png" % dirs[0])
    sheet.convert("RGB").save(out, "PNG")
    print(out)


if __name__ == "__main__":
    main()
