"""Cut a generated sprite sheet into drop-in 64x64 walk frames.

Why this exists: single-image generation drifts (the character changes size, head
shape and outfit between attempts), so the only reliable way to get four phases of
ONE character is to ask for all four in one sheet. `Tools/prep_walk_frame.py` only
handles a single image, so a whole sheet had to be sliced by hand last session.

Pipeline (same numbers as the front sheet that `down` was built from):

    1. flood-fill the near-white background in from the border -> alpha
       (the generator always paints white, never real transparency; the shirt is
       enclosed by its dark outline so the fill cannot leak into it)
    2. split the sheet into a grid by blank column / row projection
    3. downscale each cell to TARGET_H with box averaging, then snap every pixel
       to the project 16-colour palette and harden alpha
    4. centre horizontally on x = 31.5 and put the feet on FOOT_ROW

Optional `--flip-legs k` mirrors everything BELOW the skirt waist in the k-th frame
(1-based). Use it when the generator drew the same leading leg in two frames: a
back view hides the hip joint, so swapping the legs under the waist is the only
sane way to get the opposite contact pose without generating a second character.

Usage:
    C:/Python314/python.exe Tools/prep_walk_sheet.py <sheet.png> <name1.png> <name2.png> ... --out <dir>
    C:/Python314/python.exe Tools/prep_walk_sheet.py sheet.png a.png b.png c.png d.png --flip-legs 3
    C:/Python314/python.exe Tools/prep_walk_sheet.py sheet.png a.png b.png c.png d.png --mirror-from 1:3

Names are written into --out (default E:\\文档\\m, the source folder that
Tools/build_player_frames.py reads).
"""

import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))


from prep_walk_frame import PALETTE, ALPHA_CUT, nearest_palette  # noqa: E402

CANVAS = 64
TARGET_H = 58          # existing frames are 56-59 px tall
FOOT_ROW = 60
BG_THRESHOLD = 232     # every channel above this counts as background
MIN_RUN = 20           # ignore projection runs thinner than 20 px
SKIRT_COLOUR = (57, 53, 62)


def flood_background(rgb):
    """Return an alpha mask that is 0 for near-white pixels connected to the border."""
    h, w = rgb.shape[:2]
    near_white = rgb.min(axis=2) > BG_THRESHOLD
    outside = np.zeros((h, w), dtype=bool)
    stack = []
    for x in range(w):
        for y in (0, h - 1):
            if near_white[y, x]:
                stack.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if near_white[y, x]:
                stack.append((y, x))
    while stack:
        y, x = stack.pop()
        if outside[y, x] or not near_white[y, x]:
            continue
        outside[y, x] = True
        if y > 0:
            stack.append((y - 1, x))
        if y < h - 1:
            stack.append((y + 1, x))
        if x > 0:
            stack.append((y, x - 1))
        if x < w - 1:
            stack.append((y, x + 1))
    return ~outside


def projection_runs(mask, axis):
    """Runs of True along `axis`, dropping runs thinner than MIN_RUN."""
    flat = mask.any(axis=axis)
    runs, start = [], None
    for i, on in enumerate(flat):
        if on and start is None:
            start = i
        elif not on and start is not None:
            runs.append((start, i - 1))
            start = None
    if start is not None:
        runs.append((start, len(flat) - 1))
    return [r for r in runs if r[1] - r[0] + 1 >= MIN_RUN]


def split_grid(rgba):
    """Split a sheet into cells by blank column / row projection.

    Accepts any C x R grid, not just 2x2: a 1x5 strip or a 3x2 block both work.
    Generating every pose of one direction in a single image is the only reliable
    way to keep the character identical across them — separate generations always
    drift in hair volume, eye size and leg width. Cells come back in reading order
    (row by row, left to right).
    """
    solid = rgba[:, :, 3] > 0
    cols = projection_runs(solid, axis=0)
    rows = projection_runs(solid, axis=1)
    if not cols or not rows:
        sys.exit("split_grid: no cell found (blank sheet?)")
    cells = []
    for (y0, y1) in rows:
        for (x0, x1) in cols:
            cells.append(rgba[y0:y1 + 1, x0:x1 + 1])
    return cells


def prepare(cell_rgba):
    """Trim, downscale to TARGET_H, snap palette, seat on a 64x64 canvas."""
    op = cell_rgba[:, :, 3] > 0
    ys, xs = np.where(op)
    img = Image.fromarray(cell_rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1])

    w, h = img.size
    new_w = max(1, int(round(w * TARGET_H / float(h))))
    img = img.resize((new_w, TARGET_H), Image.BOX)

    px = img.load()
    for y in range(TARGET_H):
        for x in range(new_w):
            r, g, b, a = px[x, y]
            if a < ALPHA_CUT:
                px[x, y] = (0, 0, 0, 0)
            else:
                pr, pg, pb = nearest_palette((r, g, b))
                px[x, y] = (pr, pg, pb, 255)

    out = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    x = int(round(31.5 - (new_w - 1) / 2.0))
    x = max(0, min(CANVAS - new_w, x))
    out.paste(img, (x, FOOT_ROW - TARGET_H + 1))
    return out


def flip_below_waist(frame):
    """Mirror everything below the skirt waist about the canvas centre.

    The generator will not draw the opposite leading leg from behind, so the only
    way to get the second contact pose without generating a second character is to
    swap the legs. The cut has to land on the skirt waist, not on the hem: the hem
    edge is ragged, so a band mirrored there leaves the thighs visibly detached
    from the torso above. The skirt is a symmetric black trapezoid, which hides the
    seam completely, and the leg attachment point is inside it.
    """
    px = frame.load()
    # Waist = the highest row carrying a *run* of skirt pixels. Single pixels do
    # not count: palette snapping turns lone dark outline pixels into the same
    # colour, which would put the waist up in the hair.
    waist = -1
    for y in range(CANVAS):
        if sum(1 for x in range(CANVAS) if px[x, y] == SKIRT_COLOUR + (255,)) >= 4:
            waist = y
            break
    if waist < 0:
        sys.exit("flip_below_waist: no skirt pixels found, cannot locate the waist")

    band = np.array(frame.crop((0, waist + 1, CANVAS, CANVAS)))
    band = band[:, ::-1, :]
    frame.paste(Image.fromarray(band), (0, waist + 1))
    return waist


def main():
    args = sys.argv[1:]
    if len(args) < 3:
        sys.exit(__doc__)

    flips = set()
    if "--flip-legs" in args:
        i = args.index("--flip-legs")
        for k in args[i + 1].split(","):
            flips.add(int(k))
        del args[i:i + 2]

    mirror_from = {}
    if "--mirror-from" in args:
        i = args.index("--mirror-from")
        for pair in args[i + 1].split(","):
            src, dst = pair.split(":")
            mirror_from[int(dst)] = int(src)
        del args[i:i + 2]

    out_dir = r"E:\文档\m"
    if "--out" in args:
        i = args.index("--out")
        out_dir = args[i + 1]
        del args[i:i + 2]

    sheet_path = args[0]
    names = args[1:]
    if not all(n.lower().endswith(".png") for n in names):
        sys.exit("output names must end in .png")

    rgba = np.array(Image.open(sheet_path).convert("RGBA"))
    rgba[:, :, 3] = np.where(flood_background(rgba[:, :, :3].astype(int)), 255, 0)

    cells = split_grid(rgba)
    if len(cells) != len(names):
        sys.exit("sheet has %d cells but %d names were given" % (len(cells), len(names)))

    frames = [prepare(cell) for cell in cells]
    for k in sorted(flips):
        flip_below_waist(frames[k - 1])
    for dst, src in sorted(mirror_from.items()):
        frames[dst - 1] = frames[src - 1].copy()
        flip_below_waist(frames[dst - 1])

    os.makedirs(out_dir, exist_ok=True)
    for k, (name, frame) in enumerate(zip(names, frames), start=1):
        dst = os.path.join(out_dir, name)
        frame.save(dst, "PNG")

        arr = np.array(frame)
        op = arr[:, :, 3] > 0
        ys, xs = np.where(op)
        note = ""
        if k in flips:
            note += "  flipped"
        if k in mirror_from:
            note += "  mirrored from cell %d" % mirror_from[k]
        print(
            "%-28s <- cell %d  bbox x%2d-%2d y%2d-%2d  w%2d h%2d  colours %2d%s"
            % (name, k, xs.min(), xs.max(), ys.min(), ys.max(),
               xs.max() - xs.min() + 1, ys.max() - ys.min() + 1,
               len(set(map(tuple, arr[op][:, :3])), ), note)
        )


if __name__ == "__main__":
    main()
