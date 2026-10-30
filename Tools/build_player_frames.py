"""Build the player walk frames from the hand-named source set in E:\\文档\\m.

Order is taken from the file names, not from guesswork:

    正面  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases, generated sheet)
    背面  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases, generated sheet)
    左行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases)
    右行  接触 -> 下沉 -> 跨步接触 -> 上升             (4 phases, mirrored)

Defects in that folder and how they are handled:

* 左行 / 右行 sets are drawn inconsistently: only the 接触 frame faces LEFT, the
  other three face RIGHT. Mirroring is therefore decided per frame (MIRROR_SLOTS),
  not per direction.
* The 正面 and 背面 folders were generated as 2x2 sprite sheets (one character,
  four poses) and cut with Tools/prep_walk_sheet.py. Generating them as a sheet is
  the only way to keep the character identical across the four phases; single
  images always drift. Both sheets drew the two contact poses with the SAME
  leading leg, so the second contact is produced by mirroring (see MIRROR_BELOW
  and the --mirror-from step in prep_walk_sheet.py).
* The old 背面行走接触姿态.png was a FRONT view (eyes and bow visible) and has
  been replaced by the generated sheet.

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
A .meta is written for every new frame by cloning a sibling frame's importer, so
Tools/build_player_clips.py can read the sprite GUID without a Unity import first.

Usage:
    python Tools/build_player_frames.py
"""

import os
import re
import sys
from uuid import uuid4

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
    "down": ["正面行走接触姿态.png", "正面行走下沉姿态.png", "正面行走跨步接触姿态.png", "正面行走上升姿态.png"],
    "up": ["背面行走接触姿态.png", "背面行走下沉姿态.png", "背面行走跨步接触姿态.png", "背面行走上升姿态.png"],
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
    "down": [False, False, False, False],
    "up": [False, False, False, False],
    "left": [False, True, True, True],
    "right": [True, False, False, False],
}

IDLE_INDEX = {"down": 1, "up": 1, "left": 1, "right": 1}

# 方向 -> (上半身参考帧, 切分行)。切分行取参考帧裙摆下缘那一行 +1：
#   down 四帧裙摆下缘实测 56/54/52/51，参考帧 1 下缘 54 -> 切 55
#   up   四帧裙摆下缘实测 47/46/47/46，参考帧 1 下缘 46 -> 切 47
# 切分行以上（头、肩、白衬衫、百褶裙）全部锁死，只有腿跟着各帧动。
# 试过把切分线上移到裙腰（39 / 42）让裙摆摆动，用户看后要求「裙摆还是不动吧」，
# 所以最终冻结到裙摆下缘。left / right 不在表里，不处理。
LOCK_UPPER = {"down": (1, 55), "up": (1, 47)}

# 方向 -> [(帧序号, 切分行)]。把该帧切分线以下整块水平镜像。
# 正面四帧的腿实测只有两个姿势：0 与 2 都是「左脚在前」（红鞋 x 范围完全相同），
# 1 与 3 都是「并拢」。照原样回放等于两条腿从不交替，所以把第 2 帧的腿镜像成
# 「右脚在前」。切分线落在裙摆下缘，镜像只翻腿，不动裙子和身体。
MIRROR_BELOW = {"down": [(2, 55)]}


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


def mirror_below(direction, frames):
    """Mirror the band below the seam so the other leg leads.

    The generator drew the same leading leg in both contact cells, so without this
    the cycle plays "step, close, the-same-step, close". The skirt hides the hips,
    so swapping the legs under its hem reads as a real step change.

    The flip is applied inside the band's own opaque bounding box, not the canvas:
    the stance sits a couple of pixels off centre, so a canvas-wide flip would slide
    the legs sideways and read as the body drifting left and right.
    """
    for index, seam in MIRROR_BELOW.get(direction, []):
        frame = frames[index]
        band = frame.crop((0, seam, CANVAS, CANVAS))
        bbox = band.getbbox()
        if not bbox:
            continue
        x0, _, x1, _ = bbox
        flipped = band.crop(bbox).transpose(Image.FLIP_LEFT_RIGHT)
        frame.paste(Image.new("RGBA", (x1 - x0, CANVAS - seam), (0, 0, 0, 0)), (x0, seam))
        frame.paste(flipped, (x0, seam))


def ensure_meta(png_path, template_meta):
    """Write a .meta for a newly added frame by cloning another frame's importer.

    Tools/build_player_clips.py reads sprite GUIDs out of the .meta files, so a new
    frame without one aborts the clip build. Unity would create it on import, but
    then the pipeline only works with the editor open and after a manual refresh.
    The importer settings (Point filter, no compression, PPU 20, centred pivot) must
    match the other frames exactly, so they are copied from the template rather
    than written out by hand.
    """
    meta = png_path + ".meta"
    if os.path.exists(meta):
        return False

    stem = os.path.splitext(os.path.basename(png_path))[0]
    template_stem = os.path.splitext(os.path.basename(template_meta))[0]
    if template_stem.endswith("_0"):
        template_stem = template_stem[:-2]

    text = open(template_meta, encoding="utf-8").read()
    text = text.replace(template_stem, stem)

    guid = uuid4().hex
    sprite_id = uuid4().hex
    text = re.sub(r"^guid: [0-9a-f]{32}$", "guid: " + guid, text, count=1, flags=re.MULTILINE)
    text = re.sub(r"spriteID: [0-9a-f]{32}", "spriteID: " + sprite_id, text, count=1)

    with open(meta, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)
    return True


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
        mirror_below(direction, built)
        idle_frames[direction] = built[IDLE_INDEX[direction]].copy()

    for direction in ("down", "up", "left", "right"):
        written.append((f"pink_player_{direction}_idle.png", "(idle)", 0, idle_frames[direction]))

    for rel, name, shift, frame in written:
        path = os.path.join(FRAME_DIR, rel)
        frame.save(path, "PNG")
        op = np.array(frame)[:, :, 3] > 0
        ys, xs = np.where(op)
        print(f"{rel:28s} <- {name[:20]:20s} shiftY {shift:+d}  "
              f"bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")

    for direction in ("down", "up", "left", "right"):
        template = os.path.join(FRAME_DIR, f"pink_player_{direction}_0.png.meta")
        if not os.path.exists(template):
            continue
        for k in range(len(FRAME_NAMES[direction])):
            path = os.path.join(FRAME_DIR, f"pink_player_{direction}_{k}.png")
            if ensure_meta(path, template):
                print(f"wrote meta for {os.path.basename(path)}")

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
