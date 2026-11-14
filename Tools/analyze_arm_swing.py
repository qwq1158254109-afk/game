"""摆臂动画诊断：只读测量手部轨迹 / 速度 / 遮挡 / 帧重复，并出诊断图。

用法：python Tools/analyze_arm_swing.py
"""

from pathlib import Path
import hashlib
import json
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
V1 = ROOT / "Art/Baseline/player_arm_walk_v1"
V2 = ROOT / "Art/Baseline/player_arm_walk_v2/down8"
OUT = V1 / "review"

SKIN = {(0xFA, 0xE0, 0xE1), (0xFF, 0xF0, 0xF2), (0xDC, 0xC0, 0xCF)}
SLEEVE = {(0xD7, 0xD1, 0xDE), (0xC0, 0xB7, 0xC9), (0xFF, 0xFE, 0xFF)}
DUR = [160, 110, 90, 110, 160, 110, 90, 110]
BG = (58, 58, 64)


def load(p):
    return Image.open(p).convert("RGBA")


def side_stats(im, lo, hi, y_lo=38, y_hi=49):
    """只统计 y38..48 的手臂区，避开脸 / 脖颈 / 高光皮肤，防止污染手部读数。"""
    px = im.load()
    sk, sl = [], []
    for y in range(y_lo, y_hi):
        for x in range(lo, hi):
            c = px[x, y][:3]
            if px[x, y][3] == 0:
                continue
            if c in SKIN:
                sk.append((x, y))
            elif c in SLEEVE:
                sl.append((x, y))
    def cen(pts):
        if not pts:
            return None
        return (round(sum(p[0] for p in pts) / len(pts), 2),
                round(sum(p[1] for p in pts) / len(pts), 2))
    return {
        "skin_n": len(sk), "skin_c": cen(sk),
        "slice_n": len(sl), "slice_c": cen(sl),
        "sleeve_bottom": max((p[1] for p in sl), default=None),
        "skin_bottom": max((p[1] for p in sk), default=None),
    }


def overlap_over_body(im, plate, lo=26, hi=39, y0=33, y1=48):
    """帧里新画上袖色、而底板该处是非袖色（躯干）的像素数 —— 远臂压躯干的证据。"""
    a, b = im.load(), plate.load()
    n = 0
    for y in range(y0, y1):
        for x in range(lo, hi):
            if a[x, y][3] > 0 and a[x, y][:3] in SLEEVE and b[x, y][:3] not in SLEEVE:
                n += 1
    return n


report = {}

# ---------- v1 四向 ----------
for d in ["down", "up", "left", "right"]:
    frames = [load(V1 / f"{d}_walk_{i}.png") for i in range(8)]
    plate = load(V1 / f"{d}_base.png")
    rows = []
    for i, im in enumerate(frames):
        rows.append({
            "frame": i,
            "L": side_stats(im, 6, 32),
            "R": side_stats(im, 32, 58),
            "body_overlap": overlap_over_body(im, plate),
            "hash": hashlib.md5(im.tobytes()).hexdigest()[:12],
        })
    # 手部 x 序列（取有手的一侧：近臂 = 与另一侧不同的那侧）
    hand_x = [r["L"]["skin_c"][0] if r["L"]["skin_c"] else None for r in rows]
    # 速度：|Δx| / 展示时长
    vel = []
    for i in range(8):
        a, b = hand_x[i], hand_x[(i + 1) % 8]
        if a is not None and b is not None:
            vel.append(round(abs(b - a) / DUR[i] * 1000, 2))
    report[d] = {
        "hand_x": hand_x,
        "hand_y": [r["L"]["skin_c"][1] if r["L"]["skin_c"] else None for r in rows],
        "vel_px_per_s": vel,
        "vel_ratio": round(max(vel) / min(vel), 2) if vel and min(vel) > 0 else None,
        "body_overlap": [r["body_overlap"] for r in rows],
        "skin_n": [(r["L"]["skin_n"], r["R"]["skin_n"]) for r in rows],
        "same_F2_F6": rows[2]["hash"] == rows[6]["hash"],
        "uniq_hashes": len({r["hash"] for r in rows}),
        "sleeve_bottom": [(r["L"]["sleeve_bottom"], r["R"]["sleeve_bottom"]) for r in rows],
    }

# ---------- v2 down8 ----------
v2 = [load(V2 / f"down8_seq{i}.png") for i in range(1, 9)]
v2rows = []
for i, im in enumerate(v2):
    v2rows.append({
        "L": side_stats(im, 6, 32),
        "R": side_stats(im, 32, 58),
        "hash": hashlib.md5(im.tobytes()).hexdigest()[:12],
    })
v2_hand_x = [r["L"]["skin_c"][0] if r["L"]["skin_c"] else None for r in v2rows]
v2_vel = []
for i in range(8):
    a, b = v2_hand_x[i], v2_hand_x[(i + 1) % 8]
    if a is not None and b is not None:
        v2_vel.append(round(abs(b - a) / DUR[i] * 1000, 2))
report["v2_down8"] = {
    "hand_x": v2_hand_x,
    "hand_y": [r["L"]["skin_c"][1] if r["L"]["skin_c"] else None for r in v2rows],
    "vel_px_per_s": v2_vel,
    "vel_ratio": round(max(v2_vel) / min(v2_vel), 2) if min(v2_vel) > 0 else None,
    "skin_n": [(r["L"]["skin_n"], r["R"]["skin_n"]) for r in v2rows],
    "uniq_hashes": len({r["hash"] for r in v2rows}),
}

print(json.dumps(report, ensure_ascii=False, indent=1))

# ---------- 诊断图 ----------
import math

W, H = 1200, 860
sheet = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(sheet)

SC, OX, OY, WX0, WY0 = 16, 30, 72, 15, 30


def pt(x, y):
    return (OX + (x - WX0) * SC, OY + (y - WY0) * SC)


# 面板 1：手部轨迹（左向 8 帧全有点；对比理想圆弧）
d.text((30, 34), "1  hand path: orange = v1 left 8f, cyan = v2 down8, grey = ideal 30deg arc",
       fill=(235, 235, 240))
sx, sy, L = 30, 33, 12
prev = None
for k in range(-32, 33, 2):
    x = sx - L * math.sin(math.radians(k))
    y = sy + L * math.cos(math.radians(k))
    if prev:
        d.line([pt(*prev), pt(x, y)], fill=(120, 120, 132), width=2)
    prev = (x, y)
for i, x in enumerate(report["left"]["hand_x"]):
    y = report["left"]["hand_y"][i]
    cx, cy = pt(x, y)
    d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], outline=(255, 170, 70), width=2)
    d.text((cx - 10, cy + 10), f"F{i}", fill=(255, 205, 130))
for i, x in enumerate(v2_hand_x):
    y = report["v2_down8"]["hand_y"][i]
    cx, cy = pt(x, y)
    d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], outline=(120, 220, 255), width=2)
hline = pt(18, 44.91)[1]
d.line([(30, hline), (450, hline)], fill=(255, 110, 110), width=1)
d.text((30, 470), "measured hand y is constant (0 px vertical) -> reads as sliding, not swinging",
       fill=(255, 150, 150))
d.text((30, 488), "ideal arc would lift the hand about 1.5 px at both extremes", fill=(160, 160, 172))

# 面板 2：速度柱状
base_y = 500
x0 = 520
for i, v in enumerate(report["left"]["vel_px_per_s"]):
    h = max(1, int(v * 3.4))
    d.rectangle([x0 + i * 32, base_y - h, x0 + i * 32 + 20, base_y], fill=(255, 170, 70))
    d.text((x0 + i * 32, base_y - h - 14), str(int(v)), fill=(255, 210, 150))
for i, v in enumerate(v2_vel):
    h = max(1, int(v * 3.4))
    d.rectangle([x0 + 280 + i * 32, base_y - h, x0 + 280 + i * 32 + 20, base_y],
                fill=(120, 220, 255))
d.line([(x0, base_y), (x0 + 540, base_y)], fill=(200, 200, 200), width=1)
d.text((x0 - 24, base_y + 10), "2  interval speed px/s  (left v1, right v2)  peak/valley 4.69x / 4.23x",
       fill=(235, 235, 240))

# 面板 3：关键帧，红框标出「袖口无手」与「远臂压躯干」
marks = {("down", 0): (36, 40, 50, 47), ("left", 0): (26, 33, 39, 48), ("left", 4): (26, 33, 39, 48)}
for k, (dirn, fi) in enumerate([("down", 0), ("left", 0), ("left", 4)]):
    im = load(V1 / f"{dirn}_walk_{fi}.png")
    cell = Image.new("RGBA", im.size, BG + (255,))
    cell.alpha_composite(im)
    cell = cell.convert("RGB").resize((192, 192), Image.NEAREST)
    ox, oy = 520 + k * 202, 72
    sheet.paste(cell, (ox, oy))
    d.text((ox, oy - 14), f"3  {dirn} F{fi}", fill=(235, 235, 240))
    bx = marks[(dirn, fi)]
    d.rectangle([ox + bx[0] * 3, oy + bx[1] * 3, ox + bx[2] * 3, oy + bx[3] * 3],
                outline=(255, 80, 80), width=2)
d.text((520, 288), "3  red: no hand at cuff (down F0) / far arm over torso (left F0,F4)",
       fill=(235, 235, 240))

sheet.save(OUT / "arm_swing_diagnosis.png")
print("saved", OUT / "arm_swing_diagnosis.png")
