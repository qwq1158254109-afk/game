"""逐行 dump 像素结构（x 区间 + 色值），用于核对腿部/鞋型等逐行形变。

只读，不改像素。是 limb_check 的配套工具：limb_check 判「有没有问题」，
本脚本给出「问题在哪一行、哪一段」，用于改形时逐行对照。

用法：
  python Tools/dump_rows.py <png> [<png> ...] [--range 34-63]

输出格式（每行一段或数段）：
  y49: 26-26#1C0F1B  27-28#FAE0E1  29-30#E8C4C8  31-31#1C0F1B
     ↑   ↑            ↑
     行   x 起止+色值  连续同色段
"""

import argparse
import os
import sys

from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")


def runs(im, y):
    out = []
    x = 0
    w = im.width
    while x < w:
        px = im.getpixel((x, y))
        if px[3] == 0:
            x += 1
            continue
        x0 = x
        c = px
        while x < w and im.getpixel((x, y)) == c:
            x += 1
        out.append((x0, x - 1, "#%02X%02X%02X" % c[:3]))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("images", nargs="+")
    ap.add_argument("--range", default="34-63", help="行范围，如 47-62")
    args = ap.parse_args()

    y0, y1 = (int(v) for v in args.range.split("-"))

    for p in args.images:
        if not os.path.exists(p):
            print("MISSING:", p)
            continue
        im = Image.open(p).convert("RGBA")
        print("=" * 78)
        print("%s  size=%s  bbox=%s" % (os.path.basename(p), im.size, im.getbbox()))
        for y in range(y0, min(y1, im.height - 1) + 1):
            segs = runs(im, y)
            if not segs:
                print("  y%02d: (empty)" % y)
                continue
            print("  y%02d: %s" % (y, "  ".join("%d-%d%s" % (a, b, c) for a, b, c in segs)))
        print()

    return 0


if __name__ == "__main__":
    sys.exit(main())
