"""Build the player walk frames from the hand-named source set in E:\\文档\\m.

Order is taken from the file names, not from guesswork:

    正面  接触 -> 下沉 -> 上升                        (3 phases)
    背面  下沉 -> 上升                                (2 phases)
    左行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases)
    右行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases, mirrored)

Defects in that folder and how they are handled:

* 左行 / 右行 sets are drawn inconsistently: only the 接触 frame faces LEFT, the
  other three face RIGHT. Mirroring is therefore decided per frame (MIRROR_SLOTS),
  not per direction.
* 背面行走接触姿态.png is actually a FRONT view (it shows eyes and a bow), so it
  is NOT used. The back direction therefore has only two real back frames.
  Earlier builds patched the missing slot with a back-facing contact taken from
  the previous art batch (Tools/player_source/back_contact.png). That frame has a
  different hair hem and a wider skirt, so the cycle visibly "swapped character"
  once per loop. The patch is gone: the back cycle now uses the two real frames
  only, and the clip repeats them (see Tools/build_player_clips.py).
* 正面/背面 have no second contact pose, so the legs never alternate on the
  vertical axes. Fixing that needs new art, not new numbers.

Idle frame rule: every direction uses its 下沉 (weight-bearing) pose, which is the
only pose with both feet planted. Picking per-direction by eye previously gave
left the 上升 pose (one leg lifted) while right got 下沉, so standing still looked
different depending on which way you had last walked.

Every frame is re-seated so its lowest opaque row sits on BASE_ROW, which pins the
feet to one world-space line once the sprite is centred on the player transform.
No horizontal shift: all frames are already centred on the canvas.

Output: Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{k}.png
        pink_player_{dir}_idle.png  (weight-bearing frame per direction)
        Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png

Stale frames left over from a previous, longer mapping are deleted (png + meta).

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

CANVAS = 64
BASE_ROW = 62
PORTRAIT_SCALE = 4

FRAME_NAMES = {
    "down": ["正面行走接触姿态.png", "正面行走下沉姿态.png", "正面行走上升姿态.png"],
    "up": ["背面行走接触姿态.png", "背面行走下沉姿态.png", "背面行走上升姿态.png"],
    "left": ["左行接触步态.png", "左行下沉步态.png", "左行跨步接触步态.png", "左行上升步态.png"],
    "right": ["右行接触步态.png", "右行下沉步态.png", "右行跨步接触步态.png", "右行上升步态.png"],
}

# Per-frame horizontal mirror. The source folder is NOT consistently drawn: in both
# the 左行 and the 右行 sets only the 接触 frame faces LEFT, while 下沉 / 跨步接触 /
# 上升 face RIGHT. Mirroring a whole direction (the previous approach) therefore left
# three of four frames facing the wrong way, which is what made the character appear
# to "suddenly turn its head" while walking sideways.
#   left  -> every slot must face LEFT  : mirror the three right-facing sources
#   right -> every slot must face RIGHT : mirror the 接触 frame only
MIRROR_SLOTS = {
    "down": [False, False, False],
    "up": [False, False, False],
    "left": [False, True, True, True],
    "right": [True, False, False, False],
}

IDLE_INDEX = {"down": 1, "up": 1, "left": 1, "right": 1}

# 方向 -> (上半身参考帧, 切分行)。切分行取该方向所有帧里裙摆下缘最低的那一行 +1：
#   down 裙摆最低到 y=49  -> 切 50
#   up   裙摆最低到 y=51  -> 切 52
# 切分行以上（头、肩、白衬衫、百褶裙）全部锁死，只有腿跟着各帧动。
# 试过把切分线上移到裙腰（39 / 42）让裙摆摆动，用户看后要求「裙摆还是不动吧」，
# 所以最终冻结到裙摆下缘。left / right 不在表里，不处理。
LOCK_UPPER = {"down": (0, 50), "up": (0, 52)}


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
    path = os.path.join(SRC_DIR, name)
    if not os.path.exists(path):
        sys.exit(f"missing source: {path}")
    return Image.open(path).convert("RGBA")


def lock_upper_body(direction, frames):
    """Keep the head + torso + skirt frozen on one reference frame; only legs move.

    The down / up source frames were drawn independently, so the head sits at a
    different row and a different width in each of them (head top rows 4 / 5 / 3,
    skirt hem rows 46 / 49 / 45). Playing them as a cycle makes the whole body
    wobble, which reads as the character bobbing instead of walking. Copying
    everything above the seam from one frame removes that wobble entirely: the
    only thing that changes between frames is the legs below the seam.
    """
    if direction not in LOCK_UPPER:
        return
    ref_index, seam = LOCK_UPPER[direction]
    ref = frames[ref_index]
    ref_px = ref.load()
    for k, frame in enumerate(frames):
        if k == ref_index:
            continue
        px = frame.load()
        for y in range(seam):
            for x in range(CANVAS):
                px[x, y] = ref_px[x, y]


def drop_stale_frames():
    """Remove pink_player_{dir}_{k}.png (and .meta) beyond the current mapping."""
    removed = []
    for direction, names in FRAME_NAMES.items():
        k = len(names)
        while True:
            png = os.path.join(FRAME_DIR, f"pink_player_{direction}_{k}.png")
            if not os.path.exists(png):
                break
            os.remove(png)
            meta = png + ".meta"
            if os.path.exists(meta):
                os.remove(meta)
            removed.append(os.path.basename(png))
            k += 1
    return removed


def main():
    os.makedirs(FRAME_DIR, exist_ok=True)
    written = []
    idle_frames = {}

    for direction in ("down", "up", "left", "right"):
        names = FRAME_NAMES[direction]
        mirrors = MIRROR_SLOTS[direction]
        built = []
        for k, name in enumerate(names):
            frame, shift = reseat(load_source(name))
            if mirrors[k]:
                frame = frame.transpose(Image.FLIP_LEFT_RIGHT)
            built.append(frame)
            written.append((f"pink_player_{direction}_{k}.png", name, shift, frame))

        # 正/背面：上半身锁定到同一帧，只让腿动（必须在 idle 取样之前做）
        lock_upper_body(direction, built)
        idle_frames[direction] = built[IDLE_INDEX[direction]].copy()

    for direction in ("down", "up", "left", "right"):
        written.append((f"pink_player_{direction}_idle.png", "(idle)", 0, idle_frames[direction]))

    for rel, name, shift, frame in written:
        frame.save(os.path.join(FRAME_DIR, rel), "PNG")
        op = np.array(frame)[:, :, 3] > 0
        ys, xs = np.where(op)
        print(f"{rel:28s} <- {name[:20]:20s} shiftY {shift:+d}  "
              f"bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")

    for name in drop_stale_frames():
        print(f"removed stale frame {name}")

    idle = Image.open(os.path.join(FRAME_DIR, "pink_player_down_idle.png")).convert("RGBA")
    portrait = idle.resize((CANVAS * PORTRAIT_SCALE, CANVAS * PORTRAIT_SCALE), Image.NEAREST)
    portrait.save(PORTRAIT, "PNG")
    op = np.array(portrait)[:, :, 3] > 0
    ys, xs = np.where(op)
    print(f"portrait {os.path.basename(PORTRAIT)}  bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
