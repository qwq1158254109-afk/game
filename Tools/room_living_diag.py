# -*- coding: utf-8 -*-
"""room_living.png 只读诊断 v3：像素栅格判定、精确边界、门体 bbox、局部裁图。"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

sys.stdout.reconfigure(encoding="utf-8")
OUT = "Art/Baseline/room_living_v1/"
A = np.array(Image.open("Assets/Art/Pixel/Generated/HomeRooms/room_living.png").convert("RGB")).astype(np.int16)
H, W, _ = A.shape

# 1) 像素栅格：相邻像素相同比例
eqh = (np.abs(A[:, 1:] - A[:, :-1]).sum(2) == 0).mean()
eqv = (np.abs(A[1:] - A[:-1]).sum(2) == 0).mean()
print("相邻像素完全相同比例: 水平 %.3f  垂直 %.3f" % (eqh, eqv))

# 同色游程长度分布（判断是否 N 倍放大）
def runlens(line_eq):
    out = []
    for row in line_eq:
        n = 1
        for v in row:
            if v:
                n += 1
            else:
                out.append(n); n = 1
        out.append(n)
    return np.array(out)
rh = runlens(np.abs(A[:, 1:] - A[:, :-1]).sum(2) == 0)
rv = runlens(np.abs(A[1:] - A[:-1]).sum(2) == 0)
for name, r in (("水平", rh), ("垂直", rv)):
    print("%s游程: 中位 %d 均值 %.2f 占比 top: " % (name, np.median(r), r.mean()), end="")
    u, c = np.unique(r, return_counts=True)
    print(" ".join("%dx%.0f%%" % (u[i], 100 * c[i] / r.size) for i in range(min(6, len(u)))))

# 2) 精确边界：用行/列中位色，找主导色跳变
med_row = np.array([np.median(A[y].reshape(-1, 3), 0) for y in range(H)])
med_col = np.array([np.median(A[:, x].reshape(-1, 3), 0) for x in range(W)])
dr = np.abs(np.diff(med_row, axis=0)).sum(1)
dc = np.abs(np.diff(med_col, axis=0)).sum(1)
print("\n行中位色跳变 >12 的行:", [int(i) for i in np.where(dr > 12)[0]])
print("列中位色跳变 >12 的列:", [int(i) for i in np.where(dc > 12)[0]])

# 3) 门玻璃连通域
pane = (A[:, :, 0] > 238) & (A[:, :, 1] > 218) & (A[:, :, 2] > 160) & (A[:, :, 2] < 215)
lab, n = ndi.label(pane)
print("\n玻璃连通域 %d 个：" % n)
objs = ndi.find_objects(lab)
for i, sl in enumerate(objs):
    if sl is None:
        continue
    h = sl[0].stop - sl[0].start; w = sl[1].stop - sl[1].start
    if h * w < 40:
        continue
    print("  #%d x %d..%d y %d..%d (%dx%d) n=%d" % (i + 1, sl[1].start, sl[1].stop - 1, sl[0].start, sl[0].stop - 1,
                                                   w, h, int((lab[sl] == i + 1).sum())))

# 4) 门框（深木 + 门扇）：找地板内外的大块深色矩形，用「与地板差异大且低亮度」
dark = (A.sum(2) < 330)
lab2, n2 = ndi.label(dark)
objs2 = ndi.find_objects(lab2)
print("\n深色连通域（面积>3000）：")
for i, sl in enumerate(objs2):
    if sl is None:
        continue
    h = sl[0].stop - sl[0].start; w = sl[1].stop - sl[1].start
    if h * w < 3000:
        continue
    cnt = int((lab2[sl] == i + 1).sum())
    print("  x %d..%d y %d..%d (%dx%d) px=%d" % (sl[1].start, sl[1].stop - 1, sl[0].start, sl[0].stop - 1, w, h, cnt))

# 5) 裁图（2x）用于目视
crops = {
    "corner_nw": (0, 0, 240, 240),
    "door_north": (1060, 0, 1320, 220),
    "door_east": (1790, 480, 1991, 720),
    "door_south": (900, 990, 1140, 1184),
    "corner_se": (1800, 990, 1991, 1184),
}
for k, (x0, y0, x1, y1) in crops.items():
    c = Image.fromarray(A[y0:y1, x0:x1].astype(np.uint8))
    c.resize(((x1 - x0) * 2, (y1 - y0) * 2), Image.NEAREST).save(OUT + "_crop_%s.png" % k)
print("\n裁图已出：", ", ".join(crops))
