"""Compare each direction's idle frame against its four walk frames.

Prints per-frame bbox / foot row / horizontal centroid, the pixel diff against the
idle frame, and writes a 6x contact sheet so the poses can be eyeballed side by side.

Usage:
    C:/Python314/python.exe Tools/probe_idle_vs_walk.py
"""

import os

import numpy as np
from PIL import Image, ImageDraw

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
SHEET = os.path.join(PROJECT, "_tmp_img", "idle_vs_walk.png")
SCALE = 6
DIRS = ("down", "up", "left", "right")


def load(name):
    return np.array(Image.open(os.path.join(FRAME_DIR, name)).convert("RGBA")).astype(int)


def stats(a):
    op = a[:, :, 3] > 0
    ys, xs = np.where(op)
    foot = np.where(op.sum(axis=1) >= 2)[0].max()
    return dict(top=int(ys.min()), bottom=int(ys.max()), foot=int(foot),
                x0=int(xs.min()), x1=int(xs.max()),
                cx=float(xs.mean()), cy=float(ys.mean()), n=int(op.sum()))


def diff_rows(a, b):
    d = np.abs(a - b).sum(axis=2) > 0
    if not d.any():
        return 0, 0, 0
    rr = np.where(d.any(axis=1))[0]
    return int(d.sum()), int(rr.min()), int(rr.max())


def main():
    tiles = []
    print(f"{'frame':26s} {'top':>4s} {'bot':>4s} {'foot':>5s} {'x0':>3s} {'x1':>3s} "
          f"{'cx':>6s} {'px':>5s}")
    for d in DIRS:
        walk = [load(f"pink_player_{d}_{k}.png") for k in range(4)]
        idle = load(f"pink_player_{d}_idle.png")
        for k, a in enumerate(walk):
            s = stats(a)
            print(f"{d+'_'+str(k):26s} {s['top']:4d} {s['bottom']:4d} {s['foot']:5d} "
                  f"{s['x0']:3d} {s['x1']:3d} {s['cx']:6.2f} {s['n']:5d}")
        s = stats(idle)
        print(f"{d+'_idle':26s} {s['top']:4d} {s['bottom']:4d} {s['foot']:5d} "
              f"{s['x0']:3d} {s['x1']:3d} {s['cx']:6.2f} {s['n']:5d}")
        for k, a in enumerate(walk):
            n, r0, r1 = diff_rows(idle, a)
            print(f"    idle vs {d}_{k}: {n:5d} px  rows {r0}-{r1}")
        tiles.append((d, walk, idle))
        print()

    os.makedirs(os.path.dirname(SHEET), exist_ok=True)
    cw, ch = 64 * SCALE, 64 * SCALE
    pad, label = 8, 18
    sheet = Image.new("RGBA", (pad + 5 * (cw + pad), label + 4 * (ch + pad + label)),
                      (238, 238, 238, 255))
    draw = ImageDraw.Draw(sheet)
    for i, (d, walk, idle) in enumerate(tiles):
        y = label + i * (ch + pad + label)
        draw.text((pad, y - 14), d, fill=(0, 0, 0, 255))
        for k, a in enumerate(walk + [idle]):
            img = Image.fromarray(a.astype(np.uint8)).resize((cw, ch), Image.NEAREST)
            x = pad + k * (cw + pad)
            # checkerboard so transparent areas are visible
            for by in range(0, ch, 16):
                for bx in range(0, cw, 16):
                    if (bx // 16 + by // 16) % 2 == 0:
                        draw.rectangle([x + bx, y + by, x + bx + 15, y + by + 15],
                                       fill=(205, 205, 205, 255))
            sheet.alpha_composite(img, (x, y))
            draw.rectangle([x, y, x + cw - 1, y + ch - 1], outline=(150, 150, 150, 255))
            draw.text((x + 2, y + 2), "walk%d" % k if k < 4 else "IDLE", fill=(180, 0, 0, 255))
    sheet.convert("RGB").save(SHEET, "PNG")
    print(f"sheet -> {SHEET}")


if __name__ == "__main__":
    main()
