"""Build the 16 player walk frames from a generated 4-direction sprite batch.

Input: 16 x 64x64 PNGs, ordered as
    01-04  front (down)   4 phases
    05-08  back  (up)     4 phases
    09-16  side  (left)   8 phases - the generator produced two left-facing
                          cycles. Use 09-12: its leg spread alternates
                          wide/narrow/wide/narrow, so it reads as contact-passing
                          -contact-passing. 13-16 is wide/narrow/wide/WIDE - the
                          fourth pose is another stride, which stutters the loop.
                          Mirror 09-12 for the right direction.

Every frame is re-seated so the lowest opaque row sits on BASE_ROW, which makes
the feet stay on one world-space line once the sprite is centred on the player
transform.  No horizontal shift is applied: all frames are already centred on
column 31.5 (canvas centre).

Output: Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{0..3}.png
        + a 4x portrait derived from the down idle frame.

Usage:
    python Tools/build_player_frames.py
"""

import glob
import os
import sys

from PIL import Image
import numpy as np

SRC_DIR = r"E:\文档\meowart-images-job_c57a878aa4c644bbb7cf4c710e44bc08"
PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
PORTRAIT = os.path.join(PROJECT, "Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png")

CANVAS = 64
BASE_ROW = 62   # lowest opaque row after re-seating
PORTRAIT_SCALE = 4

# source index (1-based, as in the file name prefix) -> output frame index
DOWN = [1, 2, 3, 4]
UP = [5, 6, 7, 8]
LEFT = [9, 10, 11, 12]

# The generated frames keep both feet on the ground in every phase, so the walk
# reads as the legs scissoring in place.  Raise one foot in the two passing
# frames (index 1 and 3); the cycle then has a real step.  Values are which half
# of the lower body to raise, per frame index.
LIFT_AMOUNT = 3
LIFT_LEGS = {
    "down": {1: "left", 3: "right"},
    "up": {1: "left", 3: "right"},
    "left": {1: "right", 3: "left"},
}
IDLE_FRAME = 1   # frame copied verbatim into pink_player_{dir}_idle.png


def source_files():
    files = [f for f in sorted(glob.glob(os.path.join(SRC_DIR, "*.png"))) if "preview" not in f]
    if len(files) != 16:
        sys.exit(f"expected 16 frames in {SRC_DIR}, found {len(files)}")
    return files


def foot_row(img):
    """Lowest row carrying at least two opaque pixels (ignores stray single pixels)."""
    op = np.array(img)[:, :, 3] > 0
    rows = np.where(op.sum(axis=1) >= 2)[0]
    return int(rows.max())


def reseat(img):
    """Return a 64x64 frame whose lowest solid row is BASE_ROW."""
    base = foot_row(img)
    shift = BASE_ROW - base
    if shift == 0:
        return img.copy(), shift
    out = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    out.paste(img, (0, shift))
    return out, shift


def save(img, path):
    img.save(path, "PNG")
    return path


def find_hem(a):
    """Row of the skirt hem: last row with a wide run of dark skirt pixels."""
    dark = (a[:, :, 0] < 90) & (a[:, :, 1] < 85) & (a[:, :, 2] < 95) & (a[:, :, 3] > 0)
    rows = np.where(dark[40:60].sum(axis=1) >= 8)[0]
    return int(rows.max()) + 40 if len(rows) else 50


def split_x(a, top, bottom=63):
    """Column that separates the two legs: first column right of the widest gap.

    Side views put one leg directly behind the other, so on the passing frames
    there is no empty column between them; fall back to the midpoint there.
    """
    cols = np.where((a[:, :, 3] > 0)[top:bottom, :].any(axis=0))[0]
    if len(cols) < 2:
        return None
    gaps = np.diff(cols)
    i = int(np.argmax(gaps))
    if gaps[i] >= 2:
        return int(cols[i]) + 1
    return (int(cols.min()) + int(cols.max())) // 2


def lift_leg(img, side, amount):
    """Raise one half of the lower body by `amount` px so that foot leaves the ground."""
    src = np.array(img).copy()
    out = src.copy()
    top = find_hem(src) + 1
    sx = split_x(src, top) or split_x(src, 56)
    if sx is None:
        return img, None
    x0, x1 = (0, sx - 1) if side == "left" else (sx, CANVAS - 1)

    region = (src[:, :, 3] > 0)[top:64, x0:x1 + 1]
    out[top:64, x0:x1 + 1][region] = 0
    for r in range(top, 64):
        for x in range(x0, x1 + 1):
            if src[r, x, 3] > 0:
                out[r - amount, x] = src[r, x]
    out[:top] = src[:top]   # the skirt always wins over the raised leg
    return Image.fromarray(out, "RGBA"), sx


def main():
    files = source_files()

    def load(n):
        return Image.open(files[n - 1]).convert("RGBA")

    groups = {"down": DOWN, "up": UP, "left": LEFT}
    written = []
    idle_frames = {}

    for direction, indices in groups.items():
        for k, n in enumerate(indices):
            frame, shift = reseat(load(n))
            if k == IDLE_FRAME:
                idle_frames[direction] = frame.copy()   # both feet planted, for Idle
            side = LIFT_LEGS.get(direction, {}).get(k)
            if side:
                frame, sx = lift_leg(frame, side, LIFT_AMOUNT)
                if sx is None:
                    print(f"  ! {direction}_{k}: legs not separated, no lift applied")
            rel = f"pink_player_{direction}_{k}.png"
            written.append((rel, n, shift, frame))

    # right = horizontal mirror of the left cycle
    for k in range(4):
        frame, shift = reseat(load(LEFT[k]))
        if k == IDLE_FRAME:
            idle_frames["right"] = frame.transpose(Image.FLIP_LEFT_RIGHT)
        side = LIFT_LEGS["left"].get(k)
        if side:
            frame, sx = lift_leg(frame, side, LIFT_AMOUNT)
            if sx is None:
                print(f"  ! left_{k}: legs not separated, no lift applied")
        mirrored = frame.transpose(Image.FLIP_LEFT_RIGHT)
        written.append((f"pink_player_right_{k}.png", LEFT[k], shift, mirrored))

    # one planted-foot frame per direction, used by the Idle clips: the passing
    # pose has a foot raised after the walk surgery, which is wrong for standing.
    for direction in ("down", "up", "left", "right"):
        written.append((f"pink_player_{direction}_idle.png", -1, 0, idle_frames[direction]))

    os.makedirs(FRAME_DIR, exist_ok=True)
    for rel, n, shift, frame in written:
        save(frame, os.path.join(FRAME_DIR, rel))
        op = np.array(frame)[:, :, 3] > 0
        ys, xs = np.where(op)
        print(f"{rel:28s} <- src {n:02d}  shiftY {shift:+d}  "
              f"bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")

    # portrait: 4x nearest of the down idle frame, same framing as the previous
    # 256x256 portrait (content ~232px tall, centred, 16px top margin)
    idle = Image.open(os.path.join(FRAME_DIR, "pink_player_down_idle.png")).convert("RGBA")
    portrait = idle.resize((CANVAS * PORTRAIT_SCALE, CANVAS * PORTRAIT_SCALE), Image.NEAREST)
    save(portrait, PORTRAIT)
    op = np.array(portrait)[:, :, 3] > 0
    ys, xs = np.where(op)
    print(f"portrait {os.path.basename(PORTRAIT)}  bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
