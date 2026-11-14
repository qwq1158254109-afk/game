"""主角 down 走路四帧 v2（64×64 @ PPU32）。

生产方式（与 Art/Baseline/player_down_v2/PRODUCTION_AND_SPECC.md 一致）：
  1. y 0..50 逐像素复制原 64px 帧，只做 4 个出板色的映射回板；
  2. y 51..62 由下面的**显式坐标表**逐行写入（每行的起止 x 与颜色都是字面量常数，
     没有角度 / 比例 / 三角函数的推导）；
  3. 每帧的左右腿 x 起点按 FRAMES 表整体平移（整数位移）。

为什么不复用 player_down_v1：v1 用 drawLeg(x0, bottom) 解约束方程，腿形由常数决定，
被用户判为「腿被改崩」。本版只做三件定向修补：
  - 踝 4px < 小腿 6px，皮鞋掌 8px（原帧踝=小腿=鞋=6px，没有脚）；
  - 袜固定 2 行（原帧把小腿整段吃成白袜）；
  - 四帧左右腿位置互不相同（原帧 F1 与 F3 腿部逐像素相同、两脚 x 范围四帧不变）。

用法：python Tools/player_down_v2_build.py
产物：Art/Baseline/player_down_v2/pink_player_down_{0..3}.png / _x8.png
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "_backup_player_pack_20261109", "大创项目", "Assets", "Art",
                   "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")
OUT = os.path.join(ROOT, "Art", "Baseline", "player_down_v2")

# ---- 22 色板内的固定色（hex 全部出自 Art/Baseline/palette_v1.1.json） ----
INK = 0x1C0F1B        # 外描边
SH_BLACK = 0x39353E   # 鞋底 / 次级描边
HAIR_DEEP = 0x3A1738  # 踝暗
HAIR_SHADOW = 0x5A3455
HAIR_MID = 0x855378
SKIN = 0xFAE0E1       # 皮肤 / 小腿受光
RED = 0xB33843        # 鞋面
SOCK_LIGHT = 0xD7D1DE
SOCK_SHADOW = 0x9E8CA4

# 原帧里 4 个不在 22 色板内的颜色 → 板内同族色
REMAP = {
    0xE59DB6: 0xD37FA0,   # 手臂/腿中间粉 → 裙子主色
    0xBA688F: 0xD37FA0,   # 鞋面高光 → 同上
    0xC0B7C9: 0xD7D1DE,   # 袜中间灰 → 袜基色
    0x852739: 0xB33843,   # 鞋底暗红 → 鞋基色
}

LEG_TOP, FOOT_ROW = 51, 62   # 腿区起始行 / 最低实心行

# 小腿 6px：左描边 + 4 肤色 + 1 灰紫阴影（原帧腿部是浅色，这里保持浅）
CALF = [INK, SKIN, SKIN, SKIN, SKIN, SOCK_SHADOW]
# 踝 4px（左右各收 1px）：这是「踝 < 小腿」的唯一最窄行
ANKLE = [HAIR_DEEP, SKIN, SKIN, SOCK_SHADOW]
# 袜 5px，两行
SOCK_A = [SOCK_LIGHT, SOCK_LIGHT, SOCK_LIGHT, SOCK_LIGHT, SOCK_SHADOW]
SOCK_B = [SOCK_SHADOW, SOCK_LIGHT, SOCK_LIGHT, SOCK_LIGHT, SOCK_SHADOW]
# 鞋 8px = 小腿 + 左右各 1px
SHOE = [INK, RED, RED, RED, RED, RED, RED, INK]
SOLE = [INK, SH_BLACK, SH_BLACK, SH_BLACK, SH_BLACK, SH_BLACK, SH_BLACK, INK]

# 四帧：左腿/右腿的小腿左边第一列（字面量），以及哪只脚抬起
# 内间距 = 右腿起点 - 左腿末列 - 1
FRAMES = [
    {"left": 24, "right": 37, "lift": "left"},    # F0 接触：左脚抬起，间距 7
    {"left": 26, "right": 35, "lift": None},      # F1 通过：双脚着地，间距 3
    {"left": 25, "right": 36, "lift": "right"},   # F2 接触：右脚抬起，间距 5
    {"left": 27, "right": 35, "lift": None},      # F3 通过：双脚着地，间距 2
]


def _hex(rgb):
    return (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF


def _put(row, x0, colors):
    for i, c in enumerate(colors):
        x = x0 + i
        if 0 <= x < row.shape[0]:
            row[x, :3] = _hex(c)
            row[x, 3] = 255


def draw_leg(canvas, x, lifted):
    """按上面的显式表画一条腿；x = 小腿最左列。lifted=True 时整脚上移 2 行。"""
    if not lifted:
        for y in range(51, 56):
            _put(canvas[y], x, CALF)
        _put(canvas[56], x + 1, ANKLE)
        _put(canvas[57], x + 1, SOCK_A)
        _put(canvas[58], x + 1, SOCK_B)
        for y in (59, 60, 61):
            _put(canvas[y], x - 1, SHOE)
        _put(canvas[62], x - 1, SOLE)
    else:
        for y in range(51, 54):          # 小腿只画到 53，下段被裙摆与抬脚吃掉
            _put(canvas[y], x, CALF)
        _put(canvas[54], x + 1, ANKLE)
        _put(canvas[55], x + 1, SOCK_A)
        _put(canvas[56], x + 1, SOCK_B)
        for y in (57, 58, 59):
            _put(canvas[y], x - 1, SHOE)
        _put(canvas[60], x - 1, SOLE)
        # 61..62 留空 → 抬脚


def build_frame(i):
    src = Image.open(os.path.join(SRC, "pink_player_down_%d.png" % i)).convert("RGBA")
    a = np.array(src)

    # 1) 上半身逐像素复制 + 出板色映射
    canvas = a.copy()
    for y in range(0, LEG_TOP):
        row = canvas[y]
        idx = np.where(row[:, 3] > 0)[0]
        for x in idx:
            rgb = (int(row[x, 0]) << 16) | (int(row[x, 1]) << 8) | int(row[x, 2])
            if rgb in REMAP:
                row[x, :3] = _hex(REMAP[rgb])

    # 2) 腿区整体清空后按表重画
    canvas[LEG_TOP:, :, :] = 0
    f = FRAMES[i]
    draw_leg(canvas, f["left"], f["lift"] == "left")
    draw_leg(canvas, f["right"], f["lift"] == "right")
    return canvas


def main():
    os.makedirs(OUT, exist_ok=True)
    report = {"canvas": [64, 64], "footRow": FOOT_ROW, "frames": [],
              "remap": {"#%06X" % k: "#%06X" % v for k, v in REMAP.items()}}
    union = set()
    for i in range(4):
        canvas = build_frame(i)
        img = Image.fromarray(canvas)
        p1 = os.path.join(OUT, "pink_player_down_%d.png" % i)
        img.save(p1)
        img.resize((64 * 8, 64 * 8), Image.NEAREST).save(
            os.path.join(OUT, "pink_player_down_%d_x8.png" % i))
        ys, xs = np.where(canvas[:, :, 3] > 0)
        cols = set()
        for y in range(64):
            for x in range(64):
                if canvas[y, x, 3] > 0:
                    cols.add("%02X%02X%02X" % tuple(canvas[y, x, :3]))
                    union.add("%02X%02X%02X" % tuple(canvas[y, x, :3]))
        # 腿区左右两条腿的 x 范围
        row62 = np.where(canvas[FOOT_ROW, :, 3] > 0)[0]
        report["frames"].append({
            "frame": i, "bbox": [int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max())],
            "height": int(ys.max() - ys.min() + 1), "colors": len(cols),
            "colorsList": sorted(cols),
            "footRowPixels": [int(row62.min()), int(row62.max())] if len(row62) else None,
            "leftCalfX": [FRAMES[i]["left"], FRAMES[i]["left"] + 5],
            "rightCalfX": [FRAMES[i]["right"], FRAMES[i]["right"] + 5],
            "gap": FRAMES[i]["right"] - (FRAMES[i]["left"] + 5) - 1,
            "lift": FRAMES[i]["lift"],
        })
    report["unionColors"] = len(union)
    report["unionList"] = sorted(union)
    with open(os.path.join(OUT, "build_report.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)
    for fr in report["frames"]:
        print("F%d bbox=%s h=%d colors=%d gap=%d lift=%s" % (
            fr["frame"], fr["bbox"], fr["height"], fr["colors"], fr["gap"], fr["lift"]))
    print("union colors =", report["unionColors"])
    print("->", os.path.join(OUT, "pink_player_down_0.png"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
