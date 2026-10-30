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

# idle 取「双脚都落地」的那一帧，而不是一律取下沉相：
#   down / up：只有下沉与上升两相两只脚都踩在第 62 行（第 62 行有 12 / 10 个不透明像素），取 1。
#   left / right：四张源帧全是走路中途——最接近站姿的第 3 帧（上升相）也是一条腿站、
#                 另一条腿在裙摆下向后翘起，仍不是「并腿、平脚」。所以左右 idle 不取帧，
#                 按骨骼拼装（见 assemble_side_idle），body 仍用第 3 帧。
FLAT_IDLE = ("left", "right")

IDLE_INDEX = {"down": 1, "up": 1, "left": 3, "right": 3}

# 侧向 idle 拼装参数（每个数都是对第 3 帧实测的，依据见 Docs/PlayerWalkFrames-20261030.md）：
#   SIDE_HEM_MIN_WIDTH 裙摆下缘判据：不透明宽度 ≥ 13 的最下一行（实测第 50 行 15 列、
#                      第 51 行 11 列，所以阈值落在 13 上就没有歧义）
#   SIDE_LEG_FILL_W    近腿填充列数，两侧各 1 列描边 → 整条腿 6 列
#   SIDE_LEG_FAR_SHIFT 远腿向背后偏移的列数（侧视站姿只该露出远腿一条边）
#   SIDE_SOCK_TOP      白袜起始行（实测第 55 行）
#   SIDE_SHOE_TOP      鞋起始行（实测第 59 行，鞋占 59..62 四行）
#   SIDE_SHOE_TOE      鞋尖朝前伸出的列数（第 3 帧鞋实宽 8 列，脚踝只有 4 列）
SIDE_HEM_MIN_WIDTH = 13
SIDE_LEG_FILL_W = 4
SIDE_LEG_FAR_SHIFT = 3
SIDE_SHOE_TOE = 2
SIDE_SOCK_TOP = BASE_ROW - 7
SIDE_SHOE_TOP = BASE_ROW - 3

# 拼装腿用的颜色，按方向实测（全部取自第 3 帧自己的调色板，不引入新色）。
# 不能从帧里「猜主色」：第 3 帧第 55-58 行同时含站立腿的白袜和后翘那条腿的红鞋，
# 猜出来的主色会把远腿的袜子画成红色（右侧实测就踩过这个坑）。
#   outline 描边 / skin 裙下大腿 / sock 白袜 / dim 远腿（阴影）/ shoe 鞋 / dark_shoe 暗红
SIDE_LEG_COLOURS = {
    "left": {
        "outline": (11, 4, 6),
        "skin": (249, 222, 226),
        "sock": (255, 254, 255),
        "dim": (204, 198, 216),
        "shoe": (158, 46, 62),
        "dark_shoe": (82, 29, 62),
    },
    "right": {
        "outline": (18, 5, 8),
        "skin": (251, 217, 221),
        "sock": (255, 254, 255),
        "dim": (205, 202, 219),
        "shoe": (167, 43, 61),
        "dark_shoe": (82, 30, 59),
    },
}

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


def _widest_run(mask):
    """Widest horizontal run of a 1-D boolean mask, as (x0, x1)."""
    cols = np.where(mask)[0]
    if not len(cols):
        return None
    runs, start = [], int(cols[0])
    for i in range(1, len(cols)):
        if cols[i] - cols[i - 1] > 1:
            runs.append((start, int(cols[i - 1])))
            start = int(cols[i])
    runs.append((start, int(cols[-1])))
    return max(runs, key=lambda r: r[1] - r[0])


def assemble_side_idle(direction, frame):
    """按骨骼拼装侧向站姿：两条腿并拢、两只脚都平踩在第 62 行。

    left / right 的四张源帧全是走路中途：第 3 帧（上升相）虽然两只脚都落地，
    但裙摆下面其实是「一条腿站着、另一条腿向后翘起」的一团，直接拿来当 idle
    就是个歪腿站姿。这四帧里没有任何一张是站姿，所以旧做法（把最完整的那条腿
    复制一条贴在旁边）也不行——那条腿只有 4 列白袜宽，错开 1 列就粘成一团。
    只能按骨骼拼装：

    1. 裙摆下缘那一行当髋线（该行最宽的一段 ≥ 13 列；实测第 50 行 15 列、
       第 51 行 11 列，阈值落在 13 上没有歧义。不能用「该行总宽度」判——
       第 3 帧第 54 行两条腿加起来正好 13 列，会把髋线判到第 54 行）；
    2. 髋线以下整段清空，源帧里翘起的那条腿一点不留；
    3. 在身体中线下面画近腿（肤色 → 白袜 → 带鞋尖的鞋），再画一条向背后
       平移 SIDE_LEG_FAR_SHIFT 列、整体压暗的远腿垫在后面。

    两条腿的鞋底都收在第 62 行，所以脚是平的、与 down / up 的 idle 同一落地线。
    """
    if direction not in FLAT_IDLE:
        return frame
    forward = -1 if direction == "left" else 1
    arr = np.array(frame)
    opaque = arr[:, :, 3] > 0

    hem = None
    for y in range(40, SIDE_SOCK_TOP):
        run = _widest_run(opaque[y])
        if run and run[1] - run[0] + 1 >= SIDE_HEM_MIN_WIDTH:
            hem = y
    if hem is None:
        sys.exit(f"assemble_side_idle: {direction} 找不到裙摆下缘")

    # 腿挂在身体中线下面（帧本来就以画布中心为枢轴、包围盒中心实测 31.5~32），
    # 而不是挂在裙摆下缘的中心：裙摆是往前鼓的（下缘中心比裙腰靠前 2 列），
    # 按下缘中心放腿会让整个人看起来往后仰。
    ankle = CANVAS // 2 - SIDE_LEG_FILL_W // 2

    colours = SIDE_LEG_COLOURS[direction]
    outline = colours["outline"]

    out = frame.copy()
    out.paste(Image.new("RGBA", (CANVAS, CANVAS - hem - 1), (0, 0, 0, 0)), (0, hem + 1))

    def paint_leg(x0, fill_upper, fill_sock, fill_shoe, sole):
        """一条腿：髋线以下到第 62 行，两侧各一列描边，鞋底那一行用暗红。"""
        x_lo, x_hi = x0 - 1, x0 + SIDE_LEG_FILL_W
        for y in range(hem + 1, BASE_ROW + 1):
            if y < SIDE_SOCK_TOP:
                fill, lo, hi = fill_upper, x_lo, x_hi
            elif y < SIDE_SHOE_TOP:
                fill, lo, hi = fill_sock, x_lo, x_hi
            else:
                toe = 0 if y == SIDE_SHOE_TOP else SIDE_SHOE_TOE
                fill = sole if y == BASE_ROW else fill_shoe
                lo = x_lo - toe if forward < 0 else x_lo
                hi = x_hi + toe if forward > 0 else x_hi
            for x in range(lo, hi + 1):
                edge = x in (lo, hi)
                out.putpixel((x, y), (outline if edge else fill) + (255,))

    paint_leg(ankle - forward * SIDE_LEG_FAR_SHIFT,
              colours["dim"], colours["dim"], colours["dark_shoe"], outline)
    paint_leg(ankle, colours["skin"], colours["sock"], colours["shoe"], colours["dark_shoe"])
    return out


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

        # 正/背面：存手臂 → 抬身 → 重建腿（顺手把腿延长）→ 锁上半身 → 贴回手臂 → 统一身高
        ref_index = IDLE_INDEX[direction]
        rise = BODY_RAISE.get(direction, 0)
        arms = capture_arms(direction, built, ref_index)
        raise_body(direction, built)
        rebuild_legs(direction, built)
        lock_upper_body(direction, built)
        paste_arms(built, arms, rise)
        normalize_height(direction, built)
        idle_frames[direction] = assemble_side_idle(direction, built[IDLE_INDEX[direction]]).copy()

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
