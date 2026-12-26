# -*- coding: utf-8 -*-
"""判定证据：噪点率、门朝向、人物同屏比例。"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.stdout.reconfigure(encoding="utf-8")
OUT = "Art/Baseline/room_living_v1/"
src = np.array(Image.open("Assets/Art/Pixel/Generated/HomeRooms/room_living.png").convert("RGB"))
pad = np.concatenate([src, src[:, -1:, :]], 1)
sm = pad[::2, ::2]

def speckle(img):
    """与 4 邻域都不同的像素占比（1px 孤立噪点率）"""
    a = img.astype(np.int16)
    eq = np.zeros(a.shape[:2], bool)
    m = np.ones(a.shape[:2], bool)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        b = np.roll(np.roll(a, dy, 0), dx, 1)
        e = (np.abs(a - b).sum(2) == 0)
        if dy:
            e[0 if dy == 1 else -1, :] = False
        if dx:
            e[:, 0 if dx == 1 else -1] = False
        eq |= e
        # 边界不参与
    inner = np.zeros(a.shape[:2], bool)
    inner[1:-1, 1:-1] = True
    return float((~eq & inner).sum() / inner.sum())

ch = np.array(Image.open("Art/Baseline/frames/player_idle_down.png").convert("RGBA"))
alpha = ch[:, :, 3] > 0
ch_rgb = ch[:, :, :3]
# 只统计实心区
def speckle_masked(img, mask):
    a = img.astype(np.int16)
    eq = np.zeros(a.shape[:2], bool)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        b = np.roll(np.roll(a, dy, 0), dx, 1)
        eq |= (np.abs(a - b).sum(2) == 0)
    inner = np.zeros(a.shape[:2], bool)
    inner[1:-1, 1:-1] = True
    m = mask & inner
    return float((~eq & m).sum() / max(m.sum(), 1))

print("1px 孤立噪点率（与 4 邻域全不同）：")
print("  源图 1991x1184      : %.1f%%" % (100 * speckle(src)))
print("  降采样 996x592      : %.1f%%" % (100 * speckle(sm)))
print("  人物帧 64x64（实心区）: %.1f%%" % (100 * speckle_masked(ch_rgb, alpha)))
fl = sm[80:512, 80:915]
print("  降采样地板区        : %.1f%%" % (100 * speckle(fl)))
pa = sm[10:47, 0:490]
print("  降采样墙面区        : %.1f%%" % (100 * speckle(pa)))

# 四门朝向：与 north 门做 4 个方向比对
DOORS = {"north": (531, 0), "south": (915, 1024), "west": (0, 512), "east": (1831, 512)}
n0 = src[0:160, 531:691].astype(np.int16)
print("\n四门与 north 门的最小平均差（0=同向，越小越像）：")
for k, (x, y) in DOORS.items():
    d = src[y:y + 160, x:x + 160].astype(np.int16)
    best = []
    for name, rot in (("0°", lambda a: a), ("90°", lambda a: np.rot90(a, 1)),
                      ("180°", lambda a: np.rot90(a, 2)), ("270°", lambda a: np.rot90(a, 3))):
        r = rot(d)
        best.append((np.abs(r - n0).mean(), name))
    best.sort()
    print("  %-6s 最小差 %.1f (%s)  次小 %.1f (%s)" % (k, best[0][0], best[0][1], best[1][0], best[1][1]))

# 人物同屏：把 61px 人物按 1 纹理 px = 1 房间 px 贴到地板
vis = Image.fromarray(sm).convert("RGB")
cx, cy = 470, 300           # 人物脚底落点（地板内）
vis.paste(Image.fromarray(ch[:, :, :3]), (cx - 32, cy - 62), Image.fromarray(ch[:, :, 3]))
d = ImageDraw.Draw(vis)
try:
    f = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 14)
except Exception:
    f = ImageFont.load_default()
d.text((10, 578), "PPU32: 1 房间px = 1 人物px（人物 61px = 1.91 单位）", fill=(255, 240, 200), font=f)
vis.save(OUT + "room_living_996_char_check.png")
# 2x 局部
crop = vis.crop((cx - 160, cy - 150, cx + 160, cy + 90)).resize((640, 480), Image.NEAREST)
crop.save(OUT + "room_living_996_char_check_2x.png")
print("\n同屏图已出：room_living_996_char_check.png / _2x.png")
