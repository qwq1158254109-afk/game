# -*- coding: utf-8 -*-
"""room_living.png 只读：材质分区图（k-means 8 类）+ 关键裁剪。"""
import sys
import numpy as np
from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")
OUT = "Art/Baseline/room_living_v1/"
im = Image.open("Assets/Art/Pixel/Generated/HomeRooms/room_living.png").convert("RGB")
A = np.array(im).astype(np.float32)
H, W, _ = A.shape

# 8 类 k-means（固定种子）
rng = np.random.default_rng(7)
S = A.reshape(-1, 3)
k = 8
cent = S[rng.choice(len(S), k, replace=False)].copy()
for _ in range(14):
    d = ((S[:, None, :] - cent[None]) ** 2).sum(-1)
    lab = d.argmin(1)
    for i in range(k):
        m = lab == i
        if m.any():
            cent[i] = S[m].mean(0)
order = np.argsort(cent.sum(1))
cent = cent[order]
remap = np.zeros(k, int)
for newi, old in enumerate(order):
    remap[old] = newi
lab = remap[lab].reshape(H, W)
print("8 类中心（按亮度升序）与像素数：")
for i in range(k):
    print("  class %d  #%02X%02X%02X  px=%d  (%.1f%%)" % (i, *cent[i].astype(int), (lab == i).sum(),
                                                         100 * (lab == i).sum() / lab.size))

# 伪彩色分区图（1/3 缩放）
PAL = [(20, 12, 26), (58, 38, 30), (109, 62, 36), (154, 98, 53), (200, 164, 126), (226, 178, 76),
       (240, 217, 165), (250, 240, 220)]
vis = np.zeros((H, W, 3), np.uint8)
for i in range(k):
    vis[lab == i] = PAL[i]
Image.fromarray(vis).resize((W // 3, H // 3), Image.NEAREST).save(OUT + "_segmap.png")
print("分区图:", OUT + "_segmap.png", (W // 3, H // 3))

# 关键裁剪
crops = {
    "door_north": (520, 0, 740, 200),
    "west_band": (0, 200, 200, 460),
    "east_band": (1791, 200, 1991, 460),
    "door_west": (0, 520, 200, 660),
    "door_south": (900, 1010, 1120, 1184),
    "floor_mid": (700, 500, 1100, 800),
}
for kk, (x0, y0, x1, y1) in crops.items():
    c = Image.fromarray(np.array(im)[y0:y1, x0:x1])
    c.resize(((x1 - x0) * 2, (y1 - y0) * 2), Image.NEAREST).save(OUT + "_crop_%s.png" % kk)
print("裁图:", ", ".join(crops))
