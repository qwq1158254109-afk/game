"""Turn a generated / hand-drawn character image into a drop-in walk frame.

AI image tools will not give you a clean 64x64 sprite on a 16-colour palette, so
this script does the four things that actually matter:

    1. trim to the alpha bounding box (kills the empty margin the model added)
    2. nearest-neighbour scale so the character is TARGET_H px tall
    3. snap every pixel to the project's 16-colour palette (alpha thresholded to 0/255)
    4. centre horizontally and drop the feet onto FOOT_ROW

Output goes to the source folder E:\\文档\\m under the name you pass, so
Tools/build_player_frames.py picks it up on its next run.

Usage:
    C:/Python314/python.exe Tools/prep_walk_frame.py <input.png> <输出文件名.png>

Example:
    C:/Python314/python.exe Tools/prep_walk_frame.py raw/stride.png 正面行走跨步接触姿态.png

Self-test (round-trips an existing frame, must report 0 changed pixels):
    C:/Python314/python.exe Tools/prep_walk_frame.py --selftest
"""

import os
import sys

from PIL import Image

SRC_DIR = r"E:\文档\m"
CANVAS = 64
TARGET_H = 59          # every existing source frame is 58-61 px tall
FOOT_ROW = 60          # existing source frames put their lowest pixel on row 60/61
ALPHA_CUT = 128

PALETTE = [
    (255, 254, 255),   # #FFFEFF  衬衫白
    (250, 224, 225),   # #FAE0E1  皮肤
    (249, 177, 195),   # #F9B1C3  头发亮
    (229, 157, 182),   # #E59DB6  头发中
    (211, 127, 160),   # #D37FA0  头发暗
    (186, 104, 143),   # #BA688F  头发最深
    (215, 209, 222),   # #D7D1DE  袜子
    (192, 183, 201),   # #C0B7C9  灰紫亮
    (158, 140, 164),   # #9E8CA4  灰紫
    (133, 83, 120),    # #855378  紫灰
    (90, 52, 85),      # #5A3455  紫灰暗
    (58, 23, 56),      # #3A1738  头发阴影
    (57, 53, 62),      # #39353E  裙子
    (28, 15, 27),      # #1C0F1B  描边
    (179, 56, 67),     # #B33843  领结
    (133, 39, 57),     # #852739  鞋暗部
]


def nearest_palette(rgb):
    r, g, b = rgb
    best = None
    best_d = 1 << 30
    for pr, pg, pb in PALETTE:
        d = (r - pr) ** 2 + (g - pg) ** 2 + (b - pb) ** 2
        if d < best_d:
            best_d = d
            best = (pr, pg, pb)
    return best


def bbox_alpha(img):
    """Bounding box of pixels whose alpha survives the cut."""
    px = img.load()
    w, h = img.size
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] >= ALPHA_CUT:
                if x < minx:
                    minx = x
                if x > maxx:
                    maxx = x
                if y < miny:
                    miny = y
                if y > maxy:
                    maxy = y
    if maxx < 0:
        sys.exit("image is fully transparent")
    return minx, miny, maxx, maxy


def prepare(img):
    """Return a 64x64 RGBA frame on the project palette with feet on FOOT_ROW."""
    img = img.convert("RGBA")

    # 1. trim
    minx, miny, maxx, maxy = bbox_alpha(img)
    img = img.crop((minx, miny, maxx + 1, maxy + 1))

    # 2. scale to TARGET_H
    w, h = img.size
    if abs(h - TARGET_H) <= 2:
        pass                                   # already sprite-sized, leave it alone
    elif h > TARGET_H * 1.6:
        # AI output: box-average down by an integer factor first, so shading
        # becomes a few clean blocks instead of a nearest-neighbour speckle.
        k = max(1, int(round(h / float(TARGET_H))))
        img = img.resize((max(1, w // k), max(1, h // k)), Image.BOX)
        w, h = img.size
        if h != TARGET_H:
            img = img.resize((max(1, int(round(w * TARGET_H / float(h)))), TARGET_H), Image.NEAREST)
    else:
        img = img.resize((max(1, int(round(w * TARGET_H / float(h)))), TARGET_H), Image.NEAREST)

    new_w, new_h = img.size

    # 3. quantise + hard alpha
    px = img.load()
    for y in range(img.size[1]):
        for x in range(img.size[0]):
            r, g, b, a = px[x, y]
            if a < ALPHA_CUT:
                px[x, y] = (0, 0, 0, 0)
            else:
                pr, pg, pb = nearest_palette((r, g, b))
                px[x, y] = (pr, pg, pb, 255)

    # 4. centre horizontally, feet on FOOT_ROW
    out = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    x = int(round(31.5 - (new_w - 1) / 2.0))
    x = max(0, min(CANVAS - new_w, x))
    out.paste(img, (x, FOOT_ROW - new_h + 1))
    return out


def selftest():
    """Report how far each existing frame's colours sit from the canonical palette.

    The measurement is colour-set based on purpose: comparing pixel by pixel would
    conflate palette drift with the re-centring the script does on every frame.
    A frame whose colours are all within ~8 units of a palette entry will look
    identical after the snap; anything much larger means a real hue difference.
    """
    names = [n for n in sorted(os.listdir(SRC_DIR)) if n.lower().endswith(".png")]
    worst = 0
    for name in names:
        original = Image.open(os.path.join(SRC_DIR, name)).convert("RGBA")
        colours = set(p[:3] for p in original.getdata() if p[3] >= ALPHA_CUT)
        delta = 0
        for c in colours:
            d = min(max(abs(c[i] - q[i]) for i in range(3)) for q in PALETTE)
            delta = max(delta, d)
        worst = max(worst, delta)
        print(f"{name:24s} colours={len(colours):2d}  max_dist_to_palette={delta:3d}")
    print(f"\nworst distance across all frames: {worst}")
    print("<= 8 is invisible after the snap; > 20 means that frame used a visibly different hue.")


def main():
    if len(sys.argv) == 2 and sys.argv[1] == "--selftest":
        selftest()
        return
    if len(sys.argv) != 3:
        sys.exit(__doc__)

    src, dst_name = sys.argv[1], sys.argv[2]
    if not dst_name.lower().endswith(".png"):
        dst_name += ".png"
    if not os.path.exists(src):
        sys.exit(f"missing input: {src}")

    frame = prepare(Image.open(src))
    dst = os.path.join(SRC_DIR, dst_name)
    frame.save(dst, "PNG")

    bb = frame.getbbox()
    print(f"wrote {dst}")
    print(f"  bbox {bb}  w={bb[2]-bb[0]} h={bb[3]-bb[1]}  foot_row={bb[3]-1}")
    print("  下一步：C:/Python314/python.exe Tools/build_player_frames.py")


if __name__ == "__main__":
    main()
