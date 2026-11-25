"""色板来源实测：主角 8 帧逐色像素数、UI 纸/木/墨、房间底图、NPC 立绘高频色。只读。"""
import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

SRC = r"_backup_player_pack_20261109\大创项目\Assets\Art\New2_0\Characters\Home\New\PinkPlayer\Frames"
OUT = os.path.join("Art", "Baseline", "palette_evidence.json")
PAL = [c for c in ("#1C0F1B", "#39353E", "#3A1738", "#5A3455", "#855378", "#D37FA0", "#F9B1C3",
                   "#FAE0E1", "#FFFEFF", "#B33843", "#F0D9A5", "#342216", "#6D3E24", "#E2B24C",
                   "#C8A47E", "#4F8061", "#4A148C", "#FFE5B8", "#D7D1DE", "#A0453E", "#9A6235", "#9E8CA4")]


def hist(path):
    a = np.array(Image.open(path).convert("RGBA"), dtype=np.uint8)
    op = a[:, :, 3] >= 128
    rgb = a[:, :, :3][op].astype(np.int32)
    if not len(rgb):
        return {}
    k = (rgb[:, 0] << 16) | (rgb[:, 1] << 8) | rgb[:, 2]
    u, c = np.unique(k, return_counts=True)
    return {int(x): int(y) for x, y in zip(u, c)}


def hx(v):
    return "#%02X%02X%02X" % (v >> 16, (v >> 8) & 255, v & 255)


data = {}

# --- 1. 主角 8 帧（down4 + up4）+ idle 2 帧
per = {}
tot = {}
for d in ("down", "up"):
    for i in list(range(4)) + ["idle"]:
        p = os.path.join(SRC, f"pink_player_{d}_{i}.png")
        h = hist(p)
        per[f"{d}_{i}"] = {hx(k): v for k, v in h.items()}
        for k, v in h.items():
            tot[hx(k)] = tot.get(hx(k), 0) + v
data["player8"] = sorted(tot.items(), key=lambda x: -x[1])
data["player8_frames"] = per

# --- 2. UI 三组
UI = {
    "纸": [r"Assets\Art\Pixel\UI_New\Common\panel_paper.png",
           r"Assets\Art\Pixel\UI_New\Common\panel_paper_plain.png",
           r"Assets\Art\Pixel\UI_New\Dialogue\dialogue_window.png"],
    "木": [r"Assets\Art\Pixel\UI_New\Common\panel_dark_wood.png",
           r"Assets\Art\Pixel\UI_New\Common\button_normal.png",
           r"Assets\Art\Pixel\UI_New\Common\button_hover.png"],
    "墨": [r"Assets\Art\Pixel\UI_New\Common\panel_success.png",
           r"Assets\Art\Pixel\UI_New\Common\panel_warning.png",
           r"Assets\Art\Pixel\UI_New\HUD\hud_plate.png"],
}
data["ui"] = {}
for g, files in UI.items():
    agg = {}
    src_of = {}
    for f in files:
        if not os.path.exists(f):
            continue
        for k, v in hist(f).items():
            agg[k] = agg.get(k, 0) + v
            src_of.setdefault(k, []).append((os.path.basename(f), v))
    rows = []
    for k, v in sorted(agg.items(), key=lambda x: -x[1])[:6]:
        rows.append({"hex": hx(k), "px": v, "files": src_of[k]})
    data["ui"][g] = rows

# --- 3. 房间底图
rooms = [r"Assets\Art\Pixel\Generated\HomeRooms\%s" % f for f in
         ("room_living.png", "room_bedroom.png", "room_study.png", "room_kitchen.png")]
agg = {}
for f in rooms:
    if not os.path.exists(f):
        continue
    for k, v in hist(f).items():
        agg[k] = agg.get(k, 0) + v
data["room"] = [{"hex": hx(k), "px": v} for k, v in sorted(agg.items(), key=lambda x: -x[1])[:10]]
data["room_total_colors"] = len(agg)

# --- 4. NPC 立绘
pd = r"Assets\Resources\StudentGrowth\Art\Portraits"
agg = {}
n = 0
for f in sorted(os.listdir(pd)):
    if f.endswith(".png"):
        n += 1
        for k, v in hist(os.path.join(pd, f)).items():
            agg[k] = agg.get(k, 0) + v
data["portrait_files"] = n
data["portrait"] = [{"hex": hx(k), "px": v} for k, v in sorted(agg.items(), key=lambda x: -x[1])[:10]]

json.dump(data, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

print("=== 主角 down+up 8 帧（含 2 张 idle）===")
for k, v in data["player8"]:
    print("%s %6d" % (k, v))
print("\n=== UI 纸 ===")
for r in data["ui"]["纸"]:
    print(r["hex"], r["px"], r["files"][:2])
print("=== UI 木 ===")
for r in data["ui"]["木"]:
    print(r["hex"], r["px"], r["files"][:2])
print("=== UI 墨 ===")
for r in data["ui"]["墨"]:
    print(r["hex"], r["px"], r["files"][:2])
print("\n=== 房间底图 4 张 共 %d 色 ===" % data["room_total_colors"])
for r in data["room"]:
    print(r["hex"], r["px"])
print("\n=== 立绘 %d 张 ===" % n)
for r in data["portrait"]:
    print(r["hex"], r["px"])
