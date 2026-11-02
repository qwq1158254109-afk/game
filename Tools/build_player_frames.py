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
  images always drift. Both sheets drew the two contact poses with the SAME leading
  leg, so the second contact is produced by mirroring (see the --mirror-from step
  in prep_walk_sheet.py), and the front sheet also splayed both legs outward, which
  is why the front legs are rebuilt from the passing pose instead (LEG_PAIR_SOURCE).
* The old 背面行走接触姿态.png was a FRONT view (eyes and bow visible) and has
  been replaced by the generated sheet.

No idle frame is produced any more (2026-11-02). Standing still reuses the walk
cycle's 下沉 (weight-bearing) frame — index 1 — directly, so there is exactly one
set of sprites and the idle pose cannot drift away from the walk pose. The Idle
clips in Tools/build_player_clips.py point at that same PNG.

Every frame is re-seated so its lowest opaque row sits on BASE_ROW, which pins the
feet to one world-space line once the sprite is centred on the player transform.
No horizontal shift: all frames are already centred on the canvas.

Output: Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{k}.png
        Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png
          (4x blow-up of down frame 1, used by the UI portrait catalog)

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

# idle 取样帧。这个索引同时是 capture_arms() 的参考帧，所以不能随手改。
IDLE_INDEX = {"down": 1, "up": 1, "left": 1, "right": 1}

# 静止帧源图（AI 生成）。**2026-11-02 起全部停用**：AI 每次出的腿都不一样，
# 四个方向之间对不上，同一方向不同批次也对不上，用户判定「细节控制不住」。
# 留空 = 静止帧直接取行走第 1 帧，与行动帧是同一张图，差异恒为 0。
# 要重新启用就把文件名填回来，`graft_idle_body()` 会把上半身换成行走帧的。
IDLE_SRC = {}

# 方向 -> (上半身参考帧, 切分行)。切分行取参考帧裙摆下缘那一行 +1：
#   down 四帧裙摆下缘实测 56/54/52/51，参考帧 1 下缘 54 -> 切 55
#   up   四帧裙摆下缘实测 47/46/47/46，参考帧 1 下缘 46 -> 切 47
# 切分行以上（头、肩、白衬衫、百褶裙）全部锁死，只有腿跟着各帧动。
# 试过把切分线上移到裙腰（39 / 42）让裙摆摆动，用户看后要求「裙摆还是不动吧」，
# 所以最终冻结到裙摆下缘。left / right 不在表里，不处理。
LOCK_UPPER = {"down": (1, 55), "up": (1, 47)}

# 方向 -> {帧序号: ("left" | "right", 抬起行数)}。该方向的腿对统一取自
# LEG_PAIR_SOURCE 那一帧，然后按相位抬起其中一条腿。
#
# 为什么正面要重建腿：生图那张表里两个「接触」格的腿是斜着向外甩的（左腿从裙摆
# 往左下 45° 伸出去，红鞋跟着倾斜），在 64px 上就是明显的外八。而「并拢」帧的
# 两条腿是竖直平行的，所以用它的腿对做底板，靠抬脚表达步态，外八就没了。
LEG_PAIR_SOURCE = {"down": 1}
LEG_LIFT = {"down": {0: ("left", 3), 2: ("right", 3)}}

# 方向 -> 身体上移行数。down 那套生图的裙摆比其余三向低 4 行（下缘第 54 行，只留 9 行腿；
# up 留 15 行、left 留 13 行），看起来永远是「缩着腿」。把切分线以上的身体整体上移 4 行，
# 裙摆下缘落到第 50 行（与 left 一致），腿相应向上延长 4 行变成 13 行。
BODY_RAISE = {"down": 4}

# 四向统一到的「包围盒顶行到脚底行」高度。BODY_RAISE 之后实测 down 60 / up 58 / left 59 / right 61，
# 脚底全部钉在第 62 行，所以身高差直接表现在头顶，转向时会忽高忽低。取 59 作目标，
# 四向的缩放幅度都不超过 2 行。
TARGET_BODY_HEIGHT = 59

# 方向 -> [(x0, x1, y0, y1)]：袖子 + 手的包围盒，坐标是 64x64 帧坐标（脚底已在第 62 行）。
# 锁定上半身会把手臂一起冻住（手臂正好在切分线上方），所以先按这些矩形把各帧自己的
# 手臂存下来，锁完再按身体偏移贴回去。矩形取实测值：正面左臂 x21-25、右臂 x39-42，
# 行 39-50；背面左臂 x21-23、右臂 x40-41，行 39-45（背面手臂大部分被头发挡住）。
ARM_BANDS = {
    "down": [(20, 26, 39, 50), (37, 43, 39, 50)],
    "up": [(19, 25, 39, 46), (38, 44, 39, 46)],
}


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


def locked_seam(direction):
    """Row the body lock actually ends on, after the direction's body raise."""
    return LOCK_UPPER[direction][1] - BODY_RAISE.get(direction, 0)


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
    ref_index = LOCK_UPPER[direction][0]
    seam = locked_seam(direction)
    ref = frames[ref_index]
    ref_px = ref.load()
    for k, frame in enumerate(frames):
        if k == ref_index:
            continue
        px = frame.load()
        for y in range(seam):
            for x in range(CANVAS):
                px[x, y] = ref_px[x, y]


def body_shift(frame, ref, y0=8, y1=38, limit=4):
    """How far this frame's body sits from the reference body, in rows.

    The four source frames were drawn at different heights (the collar bow alone
    lands on rows 30 / 33 / 32 / 31), so the body lock has to move each frame by a
    different amount. The arms have to move with it, otherwise they get pasted back
    at their original row and float above the shoulders. Rows 8-38 are the cleanest
    anchor because no arm ever reaches that high.
    """
    a = np.array(frame.crop((0, y0, CANVAS, y1)).convert("RGBA")).astype(int)
    b = np.array(ref.crop((0, y0, CANVAS, y1)).convert("RGBA")).astype(int)
    best_cost, best_shift = None, 0
    for shift in range(-limit, limit + 1):
        if shift > 0:
            moved = np.zeros_like(a)
            moved[shift:] = a[:-shift]
        elif shift < 0:
            moved = np.zeros_like(a)
            moved[:shift] = a[-shift:]
        else:
            moved = a
        cost = int((np.abs(moved - b).sum(axis=2) > 0).sum())
        if best_cost is None or cost < best_cost:
            best_cost, best_shift = cost, shift
    return best_shift


def capture_arms(direction, frames, ref_index):
    """Snapshot each frame's own sleeve + hand bands, plus how far its body sits."""
    boxes = [(x0, y0, x1 + 1, y1 + 1) for x0, x1, y0, y1 in ARM_BANDS.get(direction, [])]
    if not boxes:
        return []
    ref = frames[ref_index]
    shifts = [body_shift(frame, ref) for frame in frames]
    return [(box, [frame.crop(box) for frame in frames], shifts) for box in boxes]


def paste_arms(frames, captured, raise_rows=0):
    """Put the sleeves back at the shoulder the body lock actually left them at."""
    for box, crops, shifts in captured:
        for frame, crop, dy in zip(frames, crops, shifts):
            frame.paste(crop, (box[0], max(0, box[1] + dy - raise_rows)), crop)


def extend_top(block, rows):
    """Grow a sprite block upward by repeating its own first row."""
    width, height = block.size
    out = Image.new("RGBA", (width, height + rows), (0, 0, 0, 0))
    out.paste(block, (0, rows))
    top = block.crop((0, 0, width, 1))
    for y in range(rows):
        out.paste(top, (0, y), top)
    return out


SHOE_RED = (179, 56, 67)
SHOE_SOLE = (133, 39, 57)
OUTLINE = (28, 15, 27)

# 方向 -> 裙摆下缘行 +1（实测）。静止帧只从这里往下取 AI 生成的腿，往上整块换成行走帧的身体，
# 这样「停下」和「走动」共用同一个头、同一头发，不会换发型。
IDLE_GRAFT_SEAM = {"down": 51, "up": 50, "left": 52, "right": 52}
HEM_MIN_WIDTH = 13


def find_hem(frame):
    """裙摆下缘：40–57 行里最宽一段 ≥13 列的最后一行。"""
    opaque = np.array(frame)[:, :, 3] > 0
    last = None
    for y in range(40, 58):
        cols = np.where(opaque[y])[0]
        if not len(cols):
            continue
        runs, start = [], int(cols[0])
        for i in range(1, len(cols)):
            if cols[i] - cols[i - 1] > 1:
                runs.append((start, int(cols[i - 1])))
                start = int(cols[i])
        runs.append((start, int(cols[-1])))
        if max(b - a + 1 for a, b in runs) >= HEM_MIN_WIDTH:
            last = y
    return last


def graft_idle_body(direction, idle, walk_ref):
    """Keep the AI-drawn legs, take everything above the skirt hem from the walk frames.

    The generated idle is a separate drawing: its hair volume and face differ from the
    walk cycle by 300–900 px above the hem, so starting / stopping a walk visibly swaps
    the hairstyle. The legs are the only part the walk frames cannot supply (they are
    all mid-stride), so the idle keeps its own legs and borrows the body.

    `walk_ref` must be the frame the direction's body was locked to, otherwise the
    result would not match the cycle either. Legs are re-fitted to the graft seam by
    repeating / dropping their top rows, which keeps the feet on BASE_ROW.
    """
    seam = IDLE_GRAFT_SEAM.get(direction)
    if seam is None:
        return
    hem = find_hem(idle)
    if hem is None:
        print(f"graft_idle_body: {direction} 找不到裙摆下缘，跳过")
        return
    body = walk_ref.crop((0, 0, CANVAS, seam))
    legs = idle.crop((0, hem + 1, CANVAS, CANVAS))
    # 腿带要从 seam 铺到第 63 行，高度差 = (hem+1) - seam：正数补、负数裁。
    need = (hem + 1) - seam
    if need > 0:
        legs = extend_top(legs, need)
    elif need < 0:
        legs = legs.crop((0, -need, CANVAS, legs.size[1]))
    idle.paste(Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0)), (0, 0))
    idle.paste(body, (0, 0), body)
    idle.paste(legs, (0, seam), legs)


def rebuild_shoe(block):
    """Redraw a leg block's shoe as a clean symmetric block exactly as wide as the sock.

    Every attempt to align the source shoe landed within one pixel of the sock and
    could not stop reading as "curled inward": the shoe is 6 px wide against a 7 px
    sock, so whichever way it was nudged there was a 1 px overhang on one side.
    Drawing the shoe at the sock's exact column span removes the choice entirely —
    a 3-row block, outline at both edges, red fill, dark red sole.
    """
    opaque = np.array(block)[:, :, 3] > 0
    rows = np.where(opaque.any(axis=1))[0]
    if not len(rows):
        return block
    shoe_top = max(0, rows.max() - 2)
    # 以脚踝对齐：取鞋上方那两行。取小腿上段会得到裙摆正下方那几行的跨度，而源素材的
    # 小腿上段比踝部靠右一列，按上段对齐会让鞋反过来偏右。
    ankle = opaque[max(0, shoe_top - 2):shoe_top]
    sock_cols = np.where(ankle.any(axis=0))[0]
    if not len(sock_cols):
        return block

    x0, x1 = int(sock_cols.min()), int(sock_cols.max())
    out = block.copy()
    out.paste(Image.new("RGBA", (block.size[0], block.size[1] - shoe_top), (0, 0, 0, 0)), (0, shoe_top))
    for dy in range(3):
        y = shoe_top + dy
        if y >= block.size[1]:
            break
        fill = SHOE_SOLE if dy == 2 else SHOE_RED
        for x in range(x0, x1 + 1):
            colour = OUTLINE if (x == x0 or x == x1) else fill
            out.putpixel((x, y), colour + (255,))
    return out


def rebuild_legs(direction, frames):
    """Replace every frame's legs with one shared vertical leg pair, lifted per phase.

    The front sheet draws both contact poses with the legs flung out sideways (the
    left leg leaves the hem at ~45 degrees and the shoe tilts with it), which reads
    as duck feet at 64 px. The passing pose has a clean vertical pair, so that pair
    becomes the single base for all four phases and the gait is expressed by lifting
    one foot instead of splaying the legs. Every frame gets the same pair, so the
    legs cannot jitter against the locked body either.

    The pair is also grown upward by the direction's body raise, because the raised
    body leaves that many rows of extra leg to fill. Doing the growth here (once, on
    the shared pair) is why the raise cannot knock a lifted leg out of alignment.
    """
    source_index = LEG_PAIR_SOURCE.get(direction)
    if source_index is None:
        return
    rise = BODY_RAISE.get(direction, 0)
    seam = LOCK_UPPER[direction][1]
    base = seam - rise
    band = np.array(frames[source_index].crop((0, seam, CANVAS, CANVAS)).convert("RGBA"))
    opaque = band[:, :, 3] > 0
    cols = np.where(opaque.any(axis=0))[0]
    if not len(cols):
        return
    gaps = [(cols[i], cols[i + 1]) for i in range(len(cols) - 1) if cols[i + 1] - cols[i] > 1]
    if not gaps:
        sys.exit(f"rebuild_legs: {direction} legs never separate, no gap to split on")
    gap_left, gap_right = max(gaps, key=lambda g: g[1] - g[0])
    split = (gap_left + gap_right) // 2

    left_leg = rebuild_shoe(extend_top(Image.fromarray(band[:, :split + 1]), rise))
    right_leg = rebuild_shoe(extend_top(Image.fromarray(band[:, split + 1:]), rise))
    blank = Image.new("RGBA", (CANVAS, CANVAS - base), (0, 0, 0, 0))

    for k, frame in enumerate(frames):
        frame.paste(blank, (0, base))
        lift = LEG_LIFT.get(direction, {}).get(k)
        dy_left = -lift[1] if lift and lift[0] == "left" else 0
        dy_right = -lift[1] if lift and lift[0] == "right" else 0
        frame.paste(left_leg, (0, base + dy_left), left_leg)
        frame.paste(right_leg, (split + 1, base + dy_right), right_leg)


def raise_body(direction, frames):
    """Move the body up so the skirt hem sits where the other directions' hem sits.

    down was generated with a skirt hem four rows lower than the other directions,
    which left only nine rows of leg and made the character look permanently crouched.
    This only moves rows 0..seam-1; the gap it opens below the hem is filled by
    rebuild_legs, which grows the shared leg pair by the same number of rows. Growing
    the legs here instead would double up on a lifted leg, because a lifted leg already
    starts several rows above the seam.
    """
    shift = BODY_RAISE.get(direction)
    if not shift:
        return
    seam = LOCK_UPPER[direction][1]
    for frame in frames:
        body = frame.crop((0, 0, CANVAS, seam))
        frame.paste(Image.new("RGBA", (CANVAS, seam), (0, 0, 0, 0)), (0, 0))
        frame.paste(body, (0, -shift), body)


def normalize_height(direction, frames, target=TARGET_BODY_HEIGHT):
    """Stretch or squash each direction vertically so every one is the same body height.

    All four feet lines already sit on row 62, so a direction drawn shorter shows up as
    a lower head and the character visibly changes height when the player turns. The
    crop row is taken from the whole direction (not per frame) and the same scale factor
    is applied to all its frames, so the frames cannot drift apart from each other.
    """
    tops = []
    for frame in frames:
        opaque = np.array(frame)[:, :, 3] > 0
        rows = np.where(opaque.sum(axis=1) >= 2)[0]
        tops.append(int(rows.min()))
    top = min(tops)
    height = BASE_ROW - top + 1
    if height == target:
        return
    for frame in frames:
        band = frame.crop((0, top, CANVAS, BASE_ROW + 1))
        fitted = band.resize((CANVAS, target), Image.NEAREST)
        frame.paste(Image.new("RGBA", (CANVAS, height), (0, 0, 0, 0)), (0, top))
        frame.paste(fitted, (0, BASE_ROW - target + 1), fitted)


def repair_up_legs(frame):
    """Fill the hollow leg pixels left by the 背面行走下沉姿态 source drawing.

    That source has rows 56-58 of both legs missing: only the side outlines survive
    (rows 56-57 are 1 px of outline at x26/x31 and nothing at all on the right leg),
    so the white sock is cut off two rows below the skirt and the shoes float.

    This fills the transparent interior with the sock colour that already sits two
    rows above, and closes the right leg's missing side outlines with the same
    outline colour the left leg uses. Nothing outside rows 56-58 is touched, and the
    patch refuses to run if the pixels are not where they were measured, so a future
    art change cannot be silently overwritten.
    """
    SOCK = (250, 224, 225, 255)
    OUTLINE = (90, 52, 85, 255)
    px = frame.load()

    # (row, left-leg interior, right-leg outline columns, right-leg interior)
    # 左腿第 58 行的左描边在 x26-27，所以内芯从 x28 起；右腿第 58 行两侧描边已存在。
    spec = [
        (56, range(27, 31), (34, 38), range(35, 38)),
        (57, range(27, 31), (34, 38), range(35, 38)),
        (58, range(28, 31), (None, None), range(35, 38)),
    ]

    # 第 55 行：左腿缺右描边 x31，右腿缺右描边 x38 和内芯 x36-37（左腿这一行是实心暗带，
    # 右腿只有 x34-35）。补齐后两腿在这一行的宽度一致。
    edges = [(55, 31), (55, 38), (55, 36), (55, 37)]

    # 自检：要填的格子必须都还是透明，否则说明源图换了，直接跳过而不是乱涂。
    for y, left_fill, _, right_fill in spec:
        for x in list(left_fill) + list(right_fill):
            if px[x, y][3] != 0:
                print(f"repair_up_legs: 第 {y} 行 x{x} 不是镂空的，跳过")
                return False

    for y, x in edges:
        if px[x, y][3] == 0:
            px[x, y] = OUTLINE

    for y, left_fill, right_outline, right_fill in spec:
        for x in left_fill:
            px[x, y] = SOCK
        for x in right_outline:
            if x is not None and px[x, y][3] == 0:
                px[x, y] = OUTLINE
        for x in right_fill:
            px[x, y] = SOCK
    return True


def ensure_meta(png_path, template_meta):
    """Write a .meta for a newly added frame by cloning another frame's importer.

    Tools/build_player_clips.py reads sprite GUIDs out of the .meta files, so a new
    frame without one aborts the clip build. Unity would create it on import, but
    then the pipeline only works with the editor open and after a manual refresh.
    The importer settings (Point filter, no compression, PPU 36, centred pivot) must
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
    final = {}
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

        # 正/背面：存手臂 → 抬身 → 重建腿（顺手把腿延长）→ 锁上半身 → 贴回手臂 → 统一身高
        ref_index = IDLE_INDEX[direction]
        rise = BODY_RAISE.get(direction, 0)
        arms = capture_arms(direction, built, ref_index)
        raise_body(direction, built)
        rebuild_legs(direction, built)
        lock_upper_body(direction, built)
        paste_arms(built, arms, rise)
        normalize_height(direction, built)
        final[direction] = built
        if direction == "up":
            repair_up_legs(built[1])

        idle_src = IDLE_SRC.get(direction)
        if idle_src and os.path.exists(os.path.join(SRC_DIR, idle_src)):
            idle_frames[direction] = reseat(load_source(idle_src))[0]
            graft_idle_body(direction, idle_frames[direction], built[IDLE_INDEX[direction]])
        else:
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
        idle_path = os.path.join(FRAME_DIR, f"pink_player_{direction}_idle.png")
        if ensure_meta(idle_path, template):
            print(f"wrote meta for {os.path.basename(idle_path)}")

    for name in drop_stale_frames():
        print(f"removed stale frame {name}")

    idle = idle_frames["down"].copy()
    portrait = idle.resize((CANVAS * PORTRAIT_SCALE, CANVAS * PORTRAIT_SCALE), Image.NEAREST)
    portrait.save(PORTRAIT, "PNG")
    op = np.array(portrait)[:, :, 3] > 0
    ys, xs = np.where(op)
    print(f"portrait {os.path.basename(PORTRAIT)}  bbox x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
