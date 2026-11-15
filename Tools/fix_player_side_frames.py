#!/usr/bin/env python3
"""主角侧向（left / right）行走帧的后处理。幂等，可以重复跑。

    python Tools/fix_player_side_frames.py            # 就地修改 PinkPlayer/Frames 下的侧向帧
    python Tools/fix_player_side_frames.py --check    # 只检查，不写文件；有问题时退出码 1

为什么需要它（2026-11-15 检查主角序列帧的结论）：

1. 色板漂移。正面 / 背面 8 帧共用同一套 16 色，侧向 8 帧每帧各有一套 16 色
   （left 四帧并集 60 色、right 61 色，四帧共有的颜色只有 1 个），
   侧向走路时颜色逐帧闪，正面转侧面时整体色调跳一下。
   → 侧向帧逐像素吸附到正面那套 16 色（最近色）。只改颜色，不改形状。

2. 两条腿不交替。侧向的两个跨步帧（第 0、2 帧）都是近腿（白袜、亮肤色）在前、
   远腿（灰袜、暗肤色）在后，一个循环里始终是同一条腿迈在前面。
   → 第 2 帧把两条腿的明暗对调：前腿压成远腿的色阶，后腿提成近腿的色阶。
   这是区域重着色，腿的轮廓一个像素都不动。

3. 右向第 3 帧姿态不对。左向四帧是「跨步 → 并腿 → 跨步 → 单脚支撑」，
   右向第 3 帧却又是一个跨步，于是第 2、3、0 帧连着三个跨步。
   → 右向第 3 帧改用左向第 3 帧的水平镜像。
   侧向 8 帧本来就是各自独立画的（任意两帧相差 1100~1300 px），
   镜像帧与其它右向帧的差异（约 1150 px）在同一量级，不会比现状更跳。

idle 帧是第 1 帧的副本，脚本结束时会重新拷一遍。

注意：本脚本是 Tools/build_player_frames.py 之后的一步。那个脚本需要 E:\\文档\\m 下的源图，
重跑它会把侧向帧还原成未处理的状态，之后必须再跑一次本脚本。
"""
import os
import sys

import numpy as np
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets", "Art", "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")

# 腿部（裙摆下缘以下、鞋以上）参与明暗对调的行。实测 left_2 / right_2 裙摆下缘都在第 51 行，
# 鞋口从第 57~59 行开始；鞋的红色与描边不在下面的色表里，所以行范围可以盖到第 58 行。
LEG_ROWS = range(52, 59)

# 第 2 帧里「前腿 / 后腿」的分界列（两腿之间的空隙里任取一列）。
#   left_2 : 前腿 x 21..26，后腿 x 34..40
#   right_2: 后腿 x 22..29，前腿 x 36..43
LEG_SPLIT = {"left": 30, "right": 32}

# 色阶对调表（十六进制均为正面 16 色里的颜色）。
#   近腿 → 远腿：白袜 → 灰袜，亮肤 → 暗肤
#   远腿 → 近腿：反过来
TO_FAR = {
    "#FFFEFF": "#C0B7C9",  # 袜 亮 → 中
    "#D7D1DE": "#C0B7C9",
    "#C0B7C9": "#9E8CA4",  # 袜 中 → 暗
    "#FAE0E1": "#F9B1C3",  # 肤 亮 → 中
    "#F9B1C3": "#D37FA0",  # 肤 中 → 暗
}
TO_NEAR = {
    "#9E8CA4": "#C0B7C9",
    "#C0B7C9": "#FFFEFF",
    "#D7D1DE": "#FFFEFF",
    "#BA688F": "#D37FA0",
    "#D37FA0": "#F9B1C3",
    "#F9B1C3": "#FAE0E1",
}
SOCK_WHITE = "#FFFEFF"


def rgb(hex_color):
    return tuple(int(hex_color[i:i + 2], 16) for i in (1, 3, 5))


def path(direction, slot):
    return os.path.join(FRAME_DIR, "pink_player_%s_%s.png" % (direction, slot))


def load(direction, slot):
    return np.array(Image.open(path(direction, slot)).convert("RGBA"))


def palette_of(frame):
    return sorted(set(map(tuple, frame[frame[..., 3] > 0][:, :3])))


def snap_to_palette(frame, palette):
    """不透明像素吸附到 palette 里最近的颜色；透明像素不动。"""
    pal = np.array(palette, dtype=int)
    rgb_part = frame[..., :3].astype(int)
    index = ((rgb_part[:, :, None, :] - pal[None, None, :, :]) ** 2).sum(3).argmin(2)
    out = frame.copy()
    opaque = frame[..., 3] > 0
    out[..., :3][opaque] = pal[index][opaque].astype(np.uint8)
    return out


def count_color(frame, hex_color, x0, x1):
    target = np.array(rgb(hex_color))
    region = frame[LEG_ROWS.start:LEG_ROWS.stop, x0:x1]
    return int((np.all(region[..., :3] == target, axis=2) & (region[..., 3] > 0)).sum())


def recolor(frame, table, x0, x1):
    region = frame[LEG_ROWS.start:LEG_ROWS.stop, x0:x1]
    source = region.copy()
    for src, dst in table.items():
        mask = np.all(source[..., :3] == np.array(rgb(src)), axis=2) & (source[..., 3] > 0)
        region[..., :3][mask] = rgb(dst)


def front_leg_is_near(frame, direction):
    """第 2 帧里前腿是否还是白袜那条（= 还没对调）。"""
    split = LEG_SPLIT[direction]
    width = frame.shape[1]
    front = (0, split) if direction == "left" else (split, width)
    back = (split, width) if direction == "left" else (0, split)
    return count_color(frame, SOCK_WHITE, *front) > count_color(frame, SOCK_WHITE, *back)


def swap_leg_tones(frame, direction):
    split = LEG_SPLIT[direction]
    width = frame.shape[1]
    front = (0, split) if direction == "left" else (split, width)
    back = (split, width) if direction == "left" else (0, split)
    recolor(frame, TO_FAR, *front)
    recolor(frame, TO_NEAR, *back)


def main():
    # Windows 控制台默认按 GBK 输出，中文会在 UTF-8 终端里变乱码
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    check_only = "--check" in sys.argv
    palette = palette_of(load("down", "1"))
    if len(palette) != 16:
        sys.exit("正面参考帧不是 16 色（实际 %d），先确认 down_1 没被改坏" % len(palette))

    frames = {}
    problems = []
    for direction in ("left", "right"):
        for slot in "0123":
            original = load(direction, slot)
            snapped = snap_to_palette(original, palette)
            if not np.array_equal(original, snapped):
                problems.append("%s_%s 有 %d 个像素不在正面 16 色内" % (
                    direction, slot, int(np.any(original != snapped, axis=2).sum())))
            frames[(direction, slot)] = snapped

    for direction in ("left", "right"):
        if not front_leg_is_near(frames[(direction, "0")], direction):
            problems.append("%s_0 的前腿不是白袜那条，与约定相反 —— 对调逻辑的前提不成立，先人工看图" % direction)
        if front_leg_is_near(frames[(direction, "2")], direction):
            problems.append("%s_2 与 %s_0 是同一条腿在前（两腿不交替）" % (direction, direction))
            swap_leg_tones(frames[(direction, "2")], direction)

    mirrored = frames[("left", "3")][:, ::-1].copy()
    if not np.array_equal(frames[("right", "3")], mirrored):
        problems.append("right_3 不是 left_3 的镜像（右向缺单脚支撑帧）")
        frames[("right", "3")] = mirrored

    for line in problems:
        print(("PROBLEM " if check_only else "FIXED   ") + line)

    if check_only:
        for direction in ("left", "right"):
            if not np.array_equal(load(direction, "idle"), load(direction, "1")):
                problems.append("%s_idle 与 %s_1 不一致" % (direction, direction))
                print("PROBLEM " + problems[-1])
        print("FAIL: %d 项" % len(problems) if problems else "PASS")
        sys.exit(1 if problems else 0)

    for (direction, slot), frame in frames.items():
        Image.fromarray(frame).save(path(direction, slot))
    for direction in ("left", "right"):
        Image.fromarray(frames[(direction, "1")]).save(path(direction, "idle"))
    print("已写回 8 帧侧向行走帧 + 2 帧 idle" if problems else "无需改动")


if __name__ == "__main__":
    main()
