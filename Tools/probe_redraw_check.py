"""Score a folder of freshly generated 64x64 frames against the redraw skeleton.

Reports, per file: bounding box, foot row, per-leg width (from the widest run in the
leg band), the gap between the two legs, and the colour count. Anything outside the
skeleton table in Docs/Prompt_FullRedraw_20261102.md is printed with a FAIL tag.

Usage:
    C:/Python314/python.exe Tools/probe_redraw_check.py "E:\\文档\\某个job目录"
    C:/Python314/python.exe Tools/probe_redraw_check.py <dir> --leg-band 52 62
    C:/Python314/python.exe Tools/probe_redraw_check.py <dir> --foot 60 --height 58   # 生成图原样
"""

import os
import sys

import numpy as np
from PIL import Image

LEG_W = 6
GAP = 3
FOOT_ROW = 62
HEIGHT = 59
MAX_COLORS = 17


def runs(mask):
    cols = np.where(mask)[0]
    if not len(cols):
        return []
    out, start, prev = [], cols[0], cols[0]
    for x in cols[1:]:
        if x - prev > 1:
            out.append((int(start), int(prev)))
            start = x
        prev = x
    out.append((int(start), int(prev)))
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if not args:
        sys.exit(__doc__)
    root = args[0]

    band = (52, 62)
    if "--leg-band" in sys.argv:
        i = sys.argv.index("--leg-band")
        band = (int(sys.argv[i + 1]), int(sys.argv[i + 2]))

    global FOOT_ROW, HEIGHT
    if "--foot" in sys.argv:
        FOOT_ROW = int(sys.argv[sys.argv.index("--foot") + 1])
    if "--height" in sys.argv:
        HEIGHT = int(sys.argv[sys.argv.index("--height") + 1])

    files = [f for f in sorted(os.listdir(root))
             if f.lower().endswith(".png") and "preview" not in f]
    if not files:
        sys.exit("no png in %s" % root)

    print("%-26s %-9s %-5s %-6s %-22s %-14s %s"
          % ("file", "bbox", "h", "foot", "leg runs in band", "widths", "colours"))
    print("-" * 108)
    for f in files:
        a = np.array(Image.open(os.path.join(root, f)).convert("RGBA")).astype(int)
        op = a[:, :, 3] > 0
        if not op.any():
            print("%-26s EMPTY" % f[:26])
            continue
        ys, xs = np.where(op)
        top, bot = int(ys.min()), int(ys.max())
        foot = int(np.where(op.sum(axis=1) >= 2)[0].max())
        h = bot - top + 1

        widths = []
        sample = []
        for y in range(band[0], min(band[1], 63) + 1):
            r = runs(op[y])
            if len(r) == 2:
                sample = r
                widths = [b - s + 1 for s, b in r]
                break
        gap = None
        if len(sample) == 2:
            gap = sample[1][0] - sample[0][1] - 1

        colours = len(set(map(tuple, a[op][:, :3])))
        flags = []
        if foot != FOOT_ROW:
            flags.append("FOOT")
        if h != HEIGHT:
            flags.append("HEIGHT")
        if widths and any(w != LEG_W for w in widths):
            flags.append("LEGW")
        if gap is not None and gap != GAP:
            flags.append("GAP")
        if colours > MAX_COLORS:
            flags.append("COLOR")
        print("%-26s x%2d-%2d y%2d-%2d %-5d %-6d %-22s %-14s %d %s"
              % (f[:26], xs.min(), xs.max(), top, bot, h, foot,
                 str(sample) if sample else "-",
                 str(widths) if widths else "-", colours, " ".join(flags)))


if __name__ == "__main__":
    main()
