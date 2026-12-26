# -*- coding: utf-8 -*-
"""room_living.png 施工方案产物构建（只读源图，只写 Art/Baseline/room_living_v1/）。

产出：
  room_living_996_preview.png   996x592 最近邻降采样全图
  room_living_996_issues.png    同图 + B/C 分区编号框
  door_sample_before_1x/4x.png  北门 80x80 降采样
  door_sample_after_1x/4x.png   北门 80x80 重画（最终质量样张）
  region_table.json             分区面积/色数/色板映射
"""
import sys, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.stdout.reconfigure(encoding="utf-8")
SRC = "Assets/Art/Pixel/Generated/HomeRooms/room_living.png"
OUT = "Art/Baseline/room_living_v1/"
im = Image.open(SRC).convert("RGB")
A = np.array(im)
H, W, _ = A.shape
print("源 %dx%d  colors=%d" % (W, H, len(np.unique(A.reshape(-1, 3), axis=0))))

# ---------- 1. 区域定义（源图像素坐标，0 起算，闭区间） ----------
DOORS = {
    "north": (531, 0, 690, 159),
    "south": (915, 1024, 1074, 1183),
    "west":  (0, 512, 159, 671),
    "east":  (1831, 512, 1990, 671),
}
BANDS = {
    "north": {"trim": (0, 0, 1990, 18), "paper": (0, 19, 1990, 94), "dado": (0, 95, 1990, 159)},
    "south": {"trim": (0, 1163, 1990, 1183), "paper": (0, 1043, 1990, 1118), "dado": (0, 1119, 1990, 1162)},
    "west":  {"trim": (0, 19, 18, 1162), "paper": (19, 95, 64, 1042), "dado": (65, 95, 140, 1042)},
    "east":  {"trim": (1972, 19, 1990, 1162), "paper": (1896, 95, 1971, 1042), "dado": (1842, 95, 1895, 1042)},
}
FLOOR = (160, 160, 1830, 1023)

# 修正：西侧实测为「外=墙裙木板、内=墙纸」，与北/东相反（镜像拓扑），见文档 §1.3
BANDS["west"] = {"trim": (0, 19, 18, 1162), "dado": (19, 95, 64, 1042), "paper": (65, 95, 140, 1042),
                 "edge": (141, 95, 159, 1042)}
BANDS["east"]["edge"] = (1831, 95, 1841, 1042)
BANDS["south"]["edge"] = (0, 1024, 1990, 1042)

def in_rect(x, y, r):
    return r[0] <= x <= r[2] and r[1] <= y <= r[3]

# ---------- 2. 逐像素归属（优先级：门 > 地板 > 墙裙 > 墙纸 > 外饰条） ----------
region = np.full((H, W), "", dtype=object)
for k, r in DOORS.items():
    x0, y0, x1, y1 = r
    region[y0:y1 + 1, x0:x1 + 1] = "door_" + k
x0, y0, x1, y1 = FLOOR
region[y0:y1 + 1, x0:x1 + 1] = "floor"
for side in ("north", "south", "east", "west"):
    for part in ("dado", "paper", "trim", "edge"):
        if part not in BANDS[side]:
            continue
        x0, y0, x1, y1 = BANDS[side][part]
        sub = region[y0:y1 + 1, x0:x1 + 1]
        sub[sub == ""] = "%s_%s" % (part, side)
empty = (region == "").sum()
print("未归属像素 %d (%.2f%%)" % (empty, 100 * empty / (W * H)))

# 四门是否逐像素相同
hs = {k: hash(A[r[1]:r[3] + 1, r[0]:r[2] + 1].tobytes()) for k, r in DOORS.items()}
print("四门像素哈希:", {k: str(v)[:8] for k, v in hs.items()}, "全同" if len(set(hs.values())) == 1 else "不同")

# ---------- 3. 房间色板（环境 6 + 受光 2） ----------
ROOM = [("#F0D9A5", "纸"), ("#FFE5B8", "纸受光"), ("#C8A47E", "地板/墙暖棕"),
        ("#9A6235", "木受光"), ("#6D3E24", "木中"), ("#342216", "墨"),
        ("#E2B24C", "金"), ("#4F8061", "绿"), ("#D7D1DE", "冷高光")]
ENV6_ONLY = ["#F0D9A5", "#C8A47E", "#6D3E24", "#342216", "#E2B24C", "#4F8061"]

def lab(c):
    c = np.asarray(c, float) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = c @ m.T * 100 / np.array([95.047, 100.0, 108.883])
    f = lambda t: np.where(t > 0.008856, np.cbrt(t), 7.787 * t + 16 / 116)
    fx, fy, fz = f(xyz[..., 0]), f(xyz[..., 1]), f(xyz[..., 2])
    return np.stack([116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)], -1)

def hex2rgb(h):
    return [int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16)]

room_rgb = np.array([hex2rgb(c) for c, _ in ROOM], np.uint8)
room_lab = lab(room_rgb)
flat = A.reshape(-1, 3).astype(np.float32)
plab = lab(flat)
d = ((plab[:, None, :] - room_lab[None]) ** 2).sum(-1)
lab_idx = d.argmin(1).astype(np.uint8)
mind = np.sqrt(d.min(1))

# 全覆盖（仅 6 色）
ENV6 = [0, 2, 4, 5, 6, 7]  # 纸/暖棕/木中/墨/绿/... 见下
share = np.bincount(lab_idx, minlength=len(ROOM)) / lab_idx.size
print("\n=== 房间色板覆盖（源图全部 %d px）===" % lab_idx.size)
for i, (c, name) in enumerate(ROOM):
    print("  %s %-8s %6.2f%%  (ΔE 加权均值 %.1f)"
          % (c, name, 100 * share[i], float(mind[lab_idx == i].mean()) if share[i] > 0 else 0))
print("  平均 ΔE = %.2f   >ΔE6 占比 %.1f%%" % (float(mind.mean()), 100 * float((mind > 6).mean())))

# 严格只用环境 6 色（去掉两个受光扩展色）的对照
e6 = lab(np.array([hex2rgb(c) for c in ENV6_ONLY], np.uint8))
d6 = ((plab[:, None, :] - e6[None]) ** 2).sum(-1)
m6 = np.sqrt(d6.min(1))
i6 = d6.argmin(1)
s6 = np.bincount(i6, minlength=6) / i6.size
print("  [仅 6 色] 平均 ΔE = %.2f  >ΔE6 %.1f%%" % (float(m6.mean()), 100 * float((m6 > 6).mean())))
for i, c in enumerate(ENV6_ONLY):
    print("     %s %5.1f%%" % (c, 100 * s6[i]))
floor_m = (region == "floor")
print("  [仅 6 色] 地板平均 ΔE = %.2f（含受光色时 %.2f）"
      % (float(m6[floor_m.ravel()].mean()), float(mind[floor_m.ravel()].mean())))

# ---------- 4. 分区统计 ----------
lab2d = lab_idx.reshape(H, W)
rows = []
for name in sorted(set(region.ravel())):
    if name == "":
        continue
    m = region == name
    px = int(m.sum())
    cols = len(np.unique(A[m], axis=0))
    h = lab2d[m]
    top = np.argsort(-np.bincount(h, minlength=len(ROOM)))[:3]
    tp = np.bincount(h, minlength=len(ROOM))[top] / px
    dE = float(mind.reshape(H, W)[m].mean())
    rows.append({"region": name, "px": px, "area_pct": round(100 * px / (W * H), 2), "colors_src": int(cols),
                 "dE": round(dE, 1),
                 "map_top": [("%s %s" % (ROOM[i][0], ROOM[i][1]), round(float(p) * 100, 1)) for i, p in zip(top, tp) if p > 0.01]})
print("\n=== 分区表 ===")
for r in sorted(rows, key=lambda z: -z["px"]):
    print("  %-14s %7d px %5.2f%%  色数%5d  ΔE%.1f  主映射 %s"
          % (r["region"], r["px"], r["area_pct"], r["colors_src"], r["dE"], r["map_top"]))

# ---------- 5. 996x592 降采样（右补 1 列后严格 2:1 抽取） ----------
pad = np.concatenate([A, A[:, -1:, :]], axis=1)          # 1991 -> 1992
print("\n补列后 %dx%d  右补列颜色 #%02X%02X%02X" % (pad.shape[1], pad.shape[0], *A[600, -1]))
small = pad[::2, ::2, :]                                  # -> 996x592
print("降采样后 %dx%d  colors=%d" % (small.shape[1], small.shape[0],
                                     len(np.unique(small.reshape(-1, 3), axis=0))))
Image.fromarray(small).save(OUT + "room_living_996_preview.png")

# 4x 放大看细节（左上角 300x180 区域）
z = np.repeat(np.repeat(small[0:180, 0:300], 4, 0), 4, 1)
Image.fromarray(z).save(OUT + "_zoom4_nw.png")

# ---------- 6. 问题分区图 ----------
ISSUES = [
    ("1", "B", "北墙纸带", (0, 19, 1990, 94)),
    ("2", "B", "南墙纸带", (0, 1043, 1990, 1118)),
    ("3", "B", "西墙纸带", (65, 95, 140, 1042)),
    ("4", "B", "东墙纸带", (1896, 95, 1971, 1042)),
    ("5", "B", "北墙裙", (0, 95, 1990, 159)),
    ("6", "B", "南墙裙", (0, 1119, 1990, 1162)),
    ("7", "B", "西墙裙", (19, 95, 64, 1042)),
    ("8", "B", "东墙裙", (1842, 95, 1895, 1042)),
    ("9", "B", "北门", (531, 0, 690, 159)),
    ("10", "B", "南门", (915, 1024, 1074, 1183)),
    ("11", "B", "西门", (0, 512, 159, 671)),
    ("12", "B", "东门", (1831, 512, 1990, 671)),
    ("13", "C", "地板", (160, 160, 1830, 1023)),
]
COL = {"A": (60, 170, 90), "B": (240, 170, 40), "C": (220, 60, 60)}
vis = Image.fromarray(small).convert("RGB")
dv = ImageDraw.Draw(vis)
try:
    f = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
    f2 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 12)
except Exception:
    f = f2 = ImageFont.load_default()
band_lane = 0
placed = []
for num, tier, nm, (x0, y0, x1, y1) in ISSUES:
    bx = [x0 // 2, y0 // 2, x1 // 2, y1 // 2]
    dv.rectangle(bx, outline=COL[tier], width=2)
    tag = "%s %s" % (num, tier)
    tw = dv.textlength(tag, font=f)
    if bx[2] - bx[0] > 800:                     # 通长横带：沿 x 错开摆放
        tx = 6 + band_lane * 56
        band_lane += 1
        ty = min(max(bx[1] + 3, 2), 592 - 20)
    else:
        tx = min(max(bx[0] + 3, 2), 996 - tw - 3)
        ty = min(max(bx[1] + 3, 2), 592 - 20)
    while any(not (tx + tw + 2 < p[0] or tx - 2 > p[2] or ty + 17 < p[1] or ty - 1 > p[3]) for p in placed):
        ty += 19                               # 与已有标签重叠则下移一格
        if ty > 592 - 20:
            ty = 2
            tx = min(tx + 60, 996 - tw - 3)
    placed.append([tx - 2, ty - 1, tx + tw + 2, ty + 17])
    dv.rectangle([tx - 2, ty - 1, tx + tw + 2, ty + 17], fill=(20, 14, 12))
    dv.text((tx, ty), tag, fill=COL[tier], font=f)
dv.text((8, 566), "B=清理(橙)  C=重画(红)  编号对应 Docs/RoomLiving_RepaintPlan_v1.md §2", fill=(255, 255, 255), font=f2)
vis.save(OUT + "room_living_996_issues.png")

# ---------- 7. 北门样张：before(80x80 NN) vs after(重画) ----------
x0, y0, x1, y1 = DOORS["north"]
door_src = A[y0:y1 + 1, x0:x1 + 1]
door_s = door_src[::2, ::2]                               # 80x80
print("\n北门源 %dx%d -> %dx%d  colors %d -> %d" % (door_src.shape[1], door_src.shape[0],
                                                   door_s.shape[1], door_s.shape[0],
                                                   len(np.unique(door_src.reshape(-1, 3), axis=0)),
                                                   len(np.unique(door_s.reshape(-1, 3), axis=0))))
Image.fromarray(door_s).save(OUT + "door_sample_before_1x.png")
Image.fromarray(np.repeat(np.repeat(door_s, 4, 0), 4, 1)).save(OUT + "door_sample_before_4x.png")

# 重画：全部几何形状显式给出，颜色只取房间色板
D = np.zeros((80, 80, 3), np.uint8)
C = {k: np.array(hex2rgb(k), np.uint8) for k, _ in ROOM}
D[:, :] = C["#6D3E24"]
def rect(x0, y0, x1, y1, col):
    D[y0:y1 + 1, x0:x1 + 1] = C[col]
def hline(x0, x1, y, col):
    D[y, x0:x1 + 1] = C[col]
def vline(x, y0, y1, col):
    D[y0:y1 + 1, x] = C[col]
def frame(x0, y0, x1, y1, col):
    hline(x0, x1, y0, col); hline(x0, x1, y1, col)
    vline(x0, y0, y1, col); vline(x1, y0, y1, col)

# 门套（外框）：墨 1px + 木受光 1px 上/左斜面
frame(0, 0, 79, 79, "#342216")
hline(1, 78, 1, "#9A6235")
vline(1, 1, 78, "#9A6235")
hline(1, 78, 78, "#342216")
# 门扇内凹边线
frame(4, 4, 75, 75, "#342216")
hline(5, 74, 5, "#9A6235")
# 玻璃窗：整块 1px 墨框 + 4 格
GX0, GY0, GX1, GY1 = 26, 22, 53, 47
rect(GX0, GY0, GX1, GY1, "#342216")
rect(GX0 + 1, GY0 + 1, GX1 - 1, GY1 - 1, "#F0D9A5")
mx, my = (GX0 + GX1) // 2, (GY0 + GY1) // 2
vline(mx, GY0 + 1, GY1 - 1, "#342216")
hline(GX0 + 1, GX1 - 1, my, "#342216")
for (px0, py0, px1, py1) in [(GX0 + 1, GY0 + 1, mx - 1, my - 1), (mx + 1, GY0 + 1, GX1 - 1, my - 1),
                             (GX0 + 1, my + 1, mx - 1, GY1 - 1), (mx + 1, my + 1, GX1 - 1, GY1 - 1)]:
    hline(px0, px1, py0, "#FFE5B8")
    vline(px0, py0, py1, "#FFE5B8")
# 下部凹板
frame(14, 56, 65, 74, "#342216")
hline(15, 64, 57, "#9A6235")
# 把手
rect(9, 38, 11, 42, "#E2B24C")
vline(9, 38, 42, "#342216")
# 底部门槛
hline(1, 78, 77, "#342216")
print("北门重画 colors=%d  色集=%s" % (len(np.unique(D.reshape(-1, 3), axis=0)),
                                      sorted({("#%02X%02X%02X" % tuple(p)) for p in np.unique(D.reshape(-1, 3), axis=0)})))
Image.fromarray(D).save(OUT + "door_sample_after_1x.png")
Image.fromarray(np.repeat(np.repeat(D, 4, 0), 4, 1)).save(OUT + "door_sample_after_4x.png")

json.dump({"regions": rows, "palette_share": {ROOM[i][0]: round(float(share[i]) * 100, 2) for i in range(len(ROOM))},
           "mean_dE": round(float(mind.mean()), 2), "gt6_pct": round(100 * float((mind > 6).mean()), 1)},
          open(OUT + "region_table.json", "w"), ensure_ascii=False, indent=1)
print("\n产物已写：", OUT)
