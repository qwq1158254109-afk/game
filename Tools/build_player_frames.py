"""Build the player walk frames from the hand-named source set in E:\\文档\\m.

Order is taken from the file names, not from guesswork:

    正面  接触 -> 下沉 -> 上升                        (3 phases)
    背面  接触 -> 下沉 -> 上升                        (3 phases)
    左行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases)
    右行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases)

Two defects in that folder are worked around here, see the constants below:

* 右行*.png is drawn facing LEFT (same art as 左行), so it is mirrored.
* 背面行走接触姿态.png is actually a FRONT view (it shows eyes and a face),
  so the back "contact" slot uses a back-facing contact kept in
  Tools/player_source/back_contact.png.

Every frame is re-seated so its lowest opaque row sits on BASE_ROW, which pins the
feet to one world-space line once the sprite is centred on the player transform.
No horizontal shift: all frames are already centred on the canvas.

Output: Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{k}.png
        pink_player_{dir}_idle.png  (neutral standing frame per direction)
        Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png

Usage:
    python Tools/build_player_frames.py
"""

import os
import sys

import numpy as np
from PIL import Image

SRC_DIR = r"E:\文档\m"
PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
PORTRAIT = os.path.join(PROJECT, "Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png")
BACK_CONTACT = os.path.join(PROJECT, "Tools/player_source/back_contact.png")

CANVAS = 64
BASE_ROW = 62
PORTRAIT_SCALE = 4

FRAME_NAMES = {
    "down": ["正面行走接触姿态.png", "正面行走下沉姿态.png", "正面行走上升姿态.png"],
    "up": ["背面行走下沉姿态.png", "背面行走上升姿态.png"],
    "left": ["左行接触步态.png", "左行下沉步态.png", "左行跨步接触步态.png", "左行上升步态.png"],
    "right": ["右行接触步态.png", "右行下沉步态.png", "右行跨步接触步态.png", "右行上升步态.png"],
}
# "up" gets an extra first entry prepended in main(): the back contact pose.
MIRROR = {"right"}
IDLE_INDEX = {"down": 1, "up": 1, "left": 3, "right": 1}


def foot_row(img):
    """Lowest row carrying at least two opaque pixels (ignores stray single pixels)."""
    op = np.array(img)[:, :, 3] > 0
    rows = np.where(op.sum(axis=1) >= 2)[0]
    return int(rows.max())


def reseat(img):
    """Return a 64x64 frame whose lowest solid row is BASE_ROW."""
    base = foot_row(img)
    shift = BASE_ROW - base
    out = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    out.paste(img, (0, shift))
    return out, shift


def load_source(name):
    """Load one named source; the back contact slot resolves to the fallback file."""
    if name == "__back_contact__":
        return Image.open(BACK_CONTACT).convert("RGBA")
    path = os.path.join(SRC_DIR, name)
    if not os.path.exists(path):
        sys.exit(f"missing source: {path}")
    return Image.open(path).convert("RGBA")


def main():
    os.makedirs(FRAME_DIR, exist_ok=True)
    written = []
    idle_frames = {}

    for direction in ("down", "up", "left", "right"):
        names = FRAME_NAMES[direction]
        if direction == "up":
            names = ["__back_contact__"] + names
        for k, name in enumerate(names):
            frame, shift = reseat(load_source(name))
            if MIRROR and direction in MIRROR:
                frame = frame.transpose(Image.FLIP_LEFT_RIGHT)
            if k == IDLE_INDEX[direction]:
                idle_frames[direction] = frame.copy()
            written.append((f"pink_player_{direction}_{k}.png", name, shift, frame))

    for direction in ("down", "up", "left", "right"):
        written.append((f"pink_player_{direction}_idle.png", "(idle)", 0, idle_frames[direction]))

    for rel, name, shift, frame in written:
        frame.save(os.path.join(FRAME_DIR, rel), "PNG")
        op = np.array(frame)[:, :, 3] > 0
        ys, xs = np.where(op)
        print(f"{rel:28s} <- {name[:20]:20s} shiftY {shift:+d}  "
              f"bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")

    idle = Image.open(os.path.join(FRAME_DIR, "pink_player_down_idle.png")).convert("RGBA")
    portrait = idle.resize((CANVAS * PORTRAIT_SCALE, CANVAS * PORTRAIT_SCALE), Image.NEAREST)
    portrait.save(PORTRAIT, "PNG")
    op = np.array(portrait)[:, :, 3] > 0
    ys, xs = np.where(op)
    print(f"portrait {os.path.basename(PORTRAIT)}  bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
