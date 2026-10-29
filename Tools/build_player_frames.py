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


def main():
    files = source_files()

    def load(n):
        return Image.open(files[n - 1]).convert("RGBA")

    groups = {"down": DOWN, "up": UP, "left": LEFT}
    written = []

    for direction, indices in groups.items():
        for k, n in enumerate(indices):
            frame, shift = reseat(load(n))
            rel = f"pink_player_{direction}_{k}.png"
            written.append((rel, n, shift, frame))

    # right = horizontal mirror of the left cycle
    for k in range(4):
        frame, shift = reseat(load(LEFT[k]))
        mirrored = frame.transpose(Image.FLIP_LEFT_RIGHT)
        written.append((f"pink_player_right_{k}.png", LEFT[k], shift, mirrored))

    os.makedirs(FRAME_DIR, exist_ok=True)
    for rel, n, shift, frame in written:
        save(frame, os.path.join(FRAME_DIR, rel))
        op = np.array(frame)[:, :, 3] > 0
        ys, xs = np.where(op)
        print(f"{rel:28s} <- src {n:02d}  shiftY {shift:+d}  "
              f"bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")

    # portrait: 4x nearest of the down idle frame (frame index 1), same framing as
    # the previous 256x256 portrait (content ~232px tall, centred, 16px top margin)
    idle = Image.open(os.path.join(FRAME_DIR, "pink_player_down_1.png")).convert("RGBA")
    portrait = idle.resize((CANVAS * PORTRAIT_SCALE, CANVAS * PORTRAIT_SCALE), Image.NEAREST)
    save(portrait, PORTRAIT)
    op = np.array(portrait)[:, :, 3] > 0
    ys, xs = np.where(op)
    print(f"portrait {os.path.basename(PORTRAIT)}  bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
