#!/usr/bin/env python3
"""主角四向静止帧。幂等，可以重复跑。

    python Tools/build_player_idle.py            # 写回 idle / idle_b 共 8 张
    python Tools/build_player_idle.py --check    # 只检查，不写文件；不一致时退出码 1

管线位置：
    build_player_frames.py（需要源图）→ fix_player_side_frames.py → **本脚本** → build_player_clips.py

做两件事，都只搬运已有像素，不新画任何形体：

1. 静止帧 A（pink_player_{dir}_idle.png）= 某一张行走帧的逐像素拷贝。
       down         取 Tools/player_source/front_idle.png（2026-11-15 验收的新正面站姿，
                    由 Tools/player_front_idle.py 从角色姿态表拼出）；该文件不存在时退回第 1 帧
       up           取第 1 帧（双脚并排着地，本来就是站姿）
       left / right 取第 3 帧

   侧向为什么不再取第 1 帧（2026-11-15 检查静止素材的结论）：
   侧向第 1 帧是走路的「下沉」相——身体前倾、两脚一前一后，朝右那张后脚还离地一行；
   而且它是整个循环里身体最低的一帧，头发起始行在第 12 行（朝右第 10 行），
   正面和背面是第 8 行，原地转身时头会掉 2~4 px。左向第 1 帧上还有一条从耳后
   斜到领口的红线，只在这一帧出现。
   侧向第 3 帧是直立的单脚支撑相：头发起始行第 8 行，与正背面一致；侧面只露一条腿，
   读作并腿站立；没有那条红线。

   没有另画站姿图：AGENTS §21.2 记录过四轮「重画 / 拼接静止帧的腿」全部被否，
   所以这里只换取哪一帧，像素一个不动。

2. 静止帧 B（pink_player_{dir}_idle_b.png）= A 的上半身整体下移 1 px，用作呼吸。
   SEAM[dir] 是裙摆下缘下面的第一行腿：这一行以上整体下移一行（裙摆盖住最上面那行腿），
   这一行以下的腿和脚原样不动，所以脚底行不变、腿的轮廓不变。

3. HUD 头像 Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png
   = 正面静止帧 A 最近邻放大 4 倍。

新建的 idle_b 没有 .meta 时，从同方向 idle 的 .meta 复制一份并换一个新 GUID，
保证导入设置（PPU 32 / Point / 无压缩）一致。已有的 .meta 不会被改。
"""
import os
import re
import sys
import uuid

import numpy as np
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets", "Art", "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")

DIRECTIONS = ("down", "up", "left", "right")

# 静止帧 A 取自哪一张行走帧
IDLE_FROM = {"down": 1, "up": 1, "left": 3, "right": 3}

# 呼吸帧的切分行 = 裙摆下缘的下一行（实测裙摆最后一行：down 50 / up 48 / left 50 / right 50）
SEAM = {"down": 51, "up": 49, "left": 51, "right": 51}

# 独立的静止源图（存在时优先于 IDLE_FROM）及其切分行。
# 新正面站姿的裙摆最后一行是第 47 行，第 48 行是裙底投影，所以切在 48。
IDLE_OVERRIDE = {"down": (os.path.join(PROJECT, "Tools", "player_source", "front_idle.png"), 48)}

PORTRAIT = os.path.join(PROJECT, "Assets", "Resources", "StudentGrowth", "Art", "Portraits", "pink_player_idle_256.png")
PORTRAIT_SCALE = 4


def path(direction, suffix):
    return os.path.join(FRAME_DIR, "pink_player_%s_%s.png" % (direction, suffix))


def load(direction, suffix):
    return np.array(Image.open(path(direction, suffix)).convert("RGBA"))


def breathe(frame, seam):
    """seam 行及以上整体下移 1 px；seam 以下不动。"""
    if frame[0, :, 3].any():
        sys.exit("第 0 行有像素，没有下移的余量")
    out = frame.copy()
    out[1:seam + 1] = frame[0:seam]
    out[0] = 0
    return out


def ensure_meta(direction):
    target = path(direction, "idle_b") + ".meta"
    if os.path.exists(target):
        return False
    with open(path(direction, "idle") + ".meta", encoding="utf-8") as handle:
        text = handle.read()
    text, count = re.subn(r"^guid: \w+$", "guid: " + uuid.uuid4().hex, text, count=1, flags=re.M)
    if count != 1:
        sys.exit("idle 的 .meta 里找不到 guid 行：" + direction)
    with open(target, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(text)
    return True


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    check_only = "--check" in sys.argv

    problems = []
    for direction in DIRECTIONS:
        seam = SEAM[direction]
        override = IDLE_OVERRIDE.get(direction)
        if override and os.path.exists(override[0]):
            idle = np.array(Image.open(override[0]).convert("RGBA"))
            seam = override[1]
            if idle.shape[:2] != (64, 64):
                sys.exit("静止源图不是 64x64：" + override[0])
        else:
            idle = load(direction, str(IDLE_FROM[direction]))
        idle_b = breathe(idle, seam)

        # 腿与脚必须原样保留：切分行以下 A、B 逐像素相同
        if not np.array_equal(idle[seam + 1:], idle_b[seam + 1:]):
            sys.exit("内部错误：呼吸帧改到了腿")

        if direction == "down":
            portrait = np.repeat(np.repeat(idle, PORTRAIT_SCALE, axis=0), PORTRAIT_SCALE, axis=1)
            same = os.path.exists(PORTRAIT) and np.array_equal(
                np.array(Image.open(PORTRAIT).convert("RGBA")), portrait)
            if not same:
                problems.append("HUD 头像与正面静止帧不一致")
                if not check_only:
                    Image.fromarray(portrait).save(PORTRAIT)

        for suffix, wanted in (("idle", idle), ("idle_b", idle_b)):
            target = path(direction, suffix)
            same = os.path.exists(target) and np.array_equal(load(direction, suffix), wanted)
            if not same:
                problems.append("%s_%s 与约定不一致" % (direction, suffix))
                if not check_only:
                    Image.fromarray(wanted).save(target)
        if not check_only and ensure_meta(direction):
            print("新建 %s_idle_b 的 .meta" % direction)

    for line in problems:
        print(("PROBLEM " if check_only else "FIXED   ") + line)
    if check_only:
        print("FAIL: %d 项" % len(problems) if problems else "PASS")
        sys.exit(1 if problems else 0)
    print("已写回 %d 张静止帧" % len(problems) if problems else "无需改动")


if __name__ == "__main__":
    main()
