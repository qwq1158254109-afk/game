"""剪影预览：把帧填成纯黑，只留外形，用于「先看形、再上色」。

为什么需要：13 个版本的复盘显示，颜色和细节都能靠机检发现，
但「鞋太扁」「腿像棍」「外八」这类**比例与朝向问题只有剪影能一眼看出**。
彩色图会被人脸和头发吸引注意力，剪影不会。

用法：
  python Tools/shape_preview.py <png> [<png> ...] [--scale 8] [--out <输出.png>]

输出：
  1) 剪影对照图（每帧一格，纯黑填充，浅底）
  2) 终端打印每帧底部 8 行的跨度表，用来判断鞋的高宽比与左右对称

判读：
  - 鞋若「宽 > 高 × 2」，剪影里就是一横条 → 偏扁
  - 两鞋的跨度在同一行出现两段且宽度相同 → 平行；外侧宽、内侧窄 → 外八
"""

import argparse
import os
import sys

from PIL import Image, ImageDraw

sys.stdout.reconfigure(encoding="utf-8")


def rle(im, y):
    segs, x = [], 0
    while x < im.width:
        if im.getpixel((x, y))[3] == 0:
            x += 1
            continue
        s = x
        while x < im.width and im.getpixel((x, y))[3] > 0:
            x += 1
        segs.append((s, x - 1))
    return segs


def bottom_row(im):
    for y in range(im.height - 1, -1, -1):
        if any(im.getpixel((x, y))[3] > 0 for x in range(im.width)):
            return y
    return -1


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("images", nargs="+")
    ap.add_argument("--scale", type=int, default=8)
    ap.add_argument("--rows", type=int, default=8, help="从底部往上报告多少行")
    ap.add_argument("--out", default="")
    args = ap.parse_args()

    files = [p for p in args.images if os.path.exists(p)]
    if not files:
        print("no input")
        return 2

    S = args.scale
    W = 64 * S
    GAP = 6

    sheet = Image.new("RGB", (len(files) * W + (len(files) - 1) * GAP, W), (232, 232, 236))
    draw = ImageDraw.Draw(sheet)

    for i, p in enumerate(files):
        im = Image.open(p).convert("RGBA")
        sil = Image.new("RGBA", im.size, (0, 0, 0, 0))
        for y in range(im.height):
            for x in range(im.width):
                if im.getpixel((x, y))[3] > 0:
                    sil.putpixel((x, y), (0, 0, 0, 255))
        sheet.paste(sil.resize((W, W), Image.NEAREST), (i * (W + GAP), 0), sil.resize((W, W), Image.NEAREST))

        print("=" * 66)
        print(os.path.basename(p))
        br = bottom_row(im)
        for dy in range(args.rows):
            y = br - dy
            if y < 0:
                break
            segs = rle(im, y)
            if not segs:
                continue
            desc = "  ".join("%d..%d(%d)" % (a, b, b - a + 1) for a, b in segs)
            print("  y%02d  %s" % (y, desc))

    if args.out:
        sheet.save(args.out)
        print("\nsaved:", args.out, sheet.size)
    return 0


if __name__ == "__main__":
    sys.exit(main())
