# -*- coding: utf-8 -*-
"""精确测门洞 / 墙带 / 墙裙 / 地板边界。"""
import sys
import numpy as np
from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")
A = np.array(Image.open("Assets/Art/Pixel/Generated/HomeRooms/room_living.png").convert("RGB")).astype(np.int16)
H, W, _ = A.shape
L = A.sum(2)

def scan_row(y, x0, x1, thr=470):
    """输出该行 x0..x1 内 L>thr(亮=墙纸) 的区间"""
    seg = L[y, x0:x1] > thr
    idx = np.where(seg)[0]
    if not len(idx):
        return []
    g = np.split(idx, np.where(np.diff(idx) > 3)[0] + 1)
    return [(int(a[0]) + x0, int(a[-1]) + x0) for a in g if len(a) > 5]

def scan_col(x, y0, y1, thr=470):
    seg = L[y0:y1, x] > thr
    idx = np.where(seg)[0]
    if not len(idx):
        return []
    g = np.split(idx, np.where(np.diff(idx) > 3)[0] + 1)
    return [(int(a[0]) + y0, int(a[-1]) + y0) for a in g if len(a) > 5]

print("=== 墙纸（亮）带：逐行/逐列 ===")
for y in (40, 60, 80, 1090, 1100):
    print("  row y=%d 亮区:" % y, scan_row(y, 0, W))
for x in (60, 80, 1900, 1920):
    print("  col x=%d 亮区:" % x, scan_col(x, 0, H))

print("\n=== 北墙带竖向结构（x=900，无门）===")
c = A[:180, 900].astype(int)
prev = None
for y in range(0, 180):
    v = tuple(c[y])
    if prev is None or max(abs(v[i] - prev[i]) for i in range(3)) > 14:
        print("  y%3d  #%02X%02X%02X" % (y, *v))
        prev = v
print("\n=== 南墙带竖向结构（x=900）===")
c = A[1000:1184, 900].astype(int)
prev = None
for y in range(0, 184):
    v = tuple(c[y])
    if prev is None or max(abs(v[i] - prev[i]) for i in range(3)) > 14:
        print("  y%3d  #%02X%02X%02X" % (1000 + y, *v))
        prev = v
print("\n=== 西墙带横向结构（y=300）===")
r = A[300, :200].astype(int)
prev = None
for x in range(0, 200):
    v = tuple(r[x])
    if prev is None or max(abs(v[i] - prev[i]) for i in range(3)) > 14:
        print("  x%3d  #%02X%02X%02X" % (x, *v))
        prev = v

print("\n=== 门体外接框（暗色且非墙裙区）===")
# 北门：在 y 0..170 内，取 x 400..800，找暗色（L<400）区间
def dark_span_row(y, x0, x1, thr=400):
    seg = L[y, x0:x1] < thr
    idx = np.where(seg)[0]
    if not len(idx):
        return []
    g = np.split(idx, np.where(np.diff(idx) > 6)[0] + 1)
    return [(int(a[0]) + x0, int(a[-1]) + x0) for a in g if len(a) > 10]

def dark_span_col(x, y0, y1, thr=400):
    seg = L[y0:y1, x] < thr
    idx = np.where(seg)[0]
    if not len(idx):
        return []
    g = np.split(idx, np.where(np.diff(idx) > 6)[0] + 1)
    return [(int(a[0]) + y0, int(a[-1]) + y0) for a in g if len(a) > 10]

for y in (10, 20, 150, 165):
    print("  row y=%d 暗区:" % y, dark_span_row(y, 400, 800))
for y in (1020, 1040, 1170):
    print("  row y=%d 暗区:" % y, dark_span_row(y, 800, 1200))
for x in (20, 160):
    print("  col x=%d 暗区:" % x, dark_span_col(x, 400, 800))
for x in (1830, 1960):
    print("  col x=%d 暗区:" % x, dark_span_col(x, 400, 800))
