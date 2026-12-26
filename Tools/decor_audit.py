"""家具/装饰审计（只读 Assets/，只写 Art/Baseline/room_living_v1/ 与 Docs/）。

从 Assets/Editor/StudentGrowth/HomeRoomsBuilder.cs 抽取 DecorSpec 列表，
解析每个 sprite 的源尺寸 / PPU / 色数 / alpha / 色板命中率，
并按「32 PPU 下是否成立」四分类。

用法：python Tools/decor_audit.py
"""

import json
import os
import re
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

BUILDER = r"Assets\Editor\StudentGrowth\HomeRoomsBuilder.cs"
PROP_DIR = r"Assets\Art\Pixel\Generated\HomeReference\Props"
OUT = os.path.join("Art", "Baseline", "room_living_v1")
TARGET_PPU = 32

PALETTE = ["#1C0F1B", "#39353E", "#3A1738", "#5A3455", "#855378", "#D37FA0", "#F9B1C3",
           "#FAE0E1", "#FFFEFF", "#B33843", "#F0D9A5", "#342216", "#6D3E24", "#E2B24C",
           "#C8A47E", "#4F8061", "#4A148C", "#FFE5B8", "#D7D1DE", "#A0453E", "#9A6235", "#9E8CA4"]
PAL_RGB = set(tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in PALETTE)


def parse_rooms():
    """解析 4 个房间的 label 与紧随其后的 DecorSpec 列表。"""
    src = open(BUILDER, encoding="utf-8").read().splitlines()
    rooms, cur = [], None
    for i, ln in enumerate(src):
        m = re.search(r'label\s*=\s*"([^"]+)"', ln)
        if m:
            cur = {"room": m.group(1), "line": i + 1, "items": []}
            rooms.append(cur)
            continue
        m = re.search(r'new DecorSpec\("([^"]+)",\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,\s*(true|false)(?:,\s*([\d.]+)f)?\)', ln)
        if m and cur is not None:
            cur["items"].append({
                "name": m.group(1), "x": float(m.group(2)), "y": float(m.group(3)),
                "collide": m.group(4) == "true", "scale": float(m.group(5)) if m.group(5) else 1.0,
                "line": i + 1,
            })
    return [r for r in rooms if r["items"]]


def meta_ppu(path):
    p = path + ".meta"
    if not os.path.exists(p):
        return None, {}
    txt = open(p, encoding="utf-8", errors="ignore").read()
    m = re.search(r"spritePixelsToUnits:\s*([\d.]+)", txt)
    info = {"ppu": float(m.group(1)) if m else None}
    for key in ("textureType", "spriteMode", "filterMode", "textureCompression", "alphaIsTransparency"):
        mm = re.search(key + r":\s*(-?\d+)", txt)
        info[key] = int(mm.group(1)) if mm else None
    return info["ppu"], info


def probe(name):
    path = os.path.join(PROP_DIR, "home_ref_" + name + ".png")
    rec = {"name": name, "path": path.replace("\\", "/"), "exists": os.path.exists(path)}
    if not rec["exists"]:
        return rec
    im = Image.open(path)
    rec["size"] = list(im.size)
    rec["mode"] = im.mode
    a = np.array(im.convert("RGBA"))
    rgb = a[:, :, :3][a[:, :, 3] > 0]
    op = a[:, :, 3] >= 128
    ys, xs = np.where(op)
    if len(ys):
        rec["opaqueSize"] = [int(xs.max() - xs.min() + 1), int(ys.max() - ys.min() + 1)]
        rec["opaqueFill"] = round(float(op[ys.min():ys.max() + 1, xs.min():xs.max() + 1].mean()), 3)
    else:
        rec["opaqueSize"] = [0, 0]
        rec["opaqueFill"] = 0.0
    alphas = np.unique(a[:, :, 3])
    rec["alphaValues"] = int(len(alphas))
    rec["alphaMin"] = int(alphas.min())
    rec["semiTransparent"] = bool(((a[:, :, 3] > 0) & (a[:, :, 3] < 255)).any())
    key = (rgb[:, 0].astype(np.int32) << 16) | (rgb[:, 1].astype(np.int32) << 8) | rgb[:, 2].astype(np.int32)
    cols = np.unique(key)
    rec["colors"] = int(len(cols))
    hit = 0
    for k in cols:
        if ((int(k) >> 16, (int(k) >> 8) & 255, int(k) & 255) in PAL_RGB):
            hit += 1
    rec["inPalette"] = hit
    ppu, meta = meta_ppu(path)
    rec["ppu"] = ppu
    rec["meta"] = meta
    if ppu:
        rec["worldW"] = round(rec["size"][0] / ppu, 4)
        rec["worldH"] = round(rec["size"][1] / ppu, 4)
        rec["pxAt32"] = [rec["size"][0] * TARGET_PPU / ppu, rec["size"][1] * TARGET_PPU / ppu]
        rec["pxAt32Int"] = [abs(rec["pxAt32"][0] - round(rec["pxAt32"][0])) < 1e-6,
                            abs(rec["pxAt32"][1] - round(rec["pxAt32"][1])) < 1e-6]
    return rec


def classify(r):
    if not r.get("exists"):
        return "缺资源"
    if not r.get("pxAt32Int") or not all(r["pxAt32Int"]):
        return "尺寸档位不对"
    if r.get("semiTransparent"):
        return "需重画"
    if r["colors"] > 24:
        return "需减色"
    if r["inPalette"] < r["colors"]:
        return "需减色"
    return "可直接用"


def main():
    os.makedirs(OUT, exist_ok=True)
    rooms = parse_rooms()
    cache, rows = {}, []
    for room in rooms:
        for it in room["items"]:
            if it["name"] not in cache:
                cache[it["name"]] = probe(it["name"])
            r = dict(cache[it["name"]])
            r.update({"room": room["room"], "x": it["x"], "y": it["y"], "collide": it["collide"],
                      "scale": it["scale"], "line": it["line"]})
            r["class"] = classify(r)
            if r.get("worldW"):
                r["worldW_scaled"] = round(r["worldW"] * it["scale"], 4)
                r["worldH_scaled"] = round(r["worldH"] * it["scale"], 4)
                r["area"] = round(r["worldW_scaled"] * r["worldH_scaled"], 4)
                ow, oh = r["opaqueSize"]
                r["opaqueWorldW"] = round(ow / r["ppu"] * it["scale"], 4)
                r["opaqueWorldH"] = round(oh / r["ppu"] * it["scale"], 4)
                r["opaqueArea"] = round(r["opaqueWorldW"] * r["opaqueWorldH"], 4)
            rows.append(r)

    print("=== 唯一 sprite 清单 ===")
    print("%-16s %-9s %-4s %-9s %-7s %-6s %-6s %s" %
          ("sprite", "源尺寸", "PPU", "世界 w×h", "@32px", "色数", "板内", "半透明"))
    for nm, r in cache.items():
        if not r.get("exists"):
            print("%-16s 缺失" % nm)
            continue
        print("%-16s %-9s %-4s %-9s %-7s %-6d %-6d %s" % (
            nm, "%dx%d" % tuple(r["size"]), r["ppu"],
            "%.2f×%.2f" % (r["worldW"], r["worldH"]),
            "%sx%s" % tuple(("%.2f" % v).rstrip("0").rstrip(".") for v in r["pxAt32"]),
            r["colors"], r["inPalette"], r["semiTransparent"]))

    print("\n=== 按房间 ===")
    for room in rooms:
        print("[%s] %d 件：%s" % (room["room"], len(room["items"]),
                                 ", ".join(i["name"] for i in room["items"])))

    print("\n=== 四分类 ===")
    cnt = {}
    for r in rows:
        cnt[r["class"]] = cnt.get(r["class"], 0) + 1
    for k in ("可直接用", "需减色", "需重画", "尺寸档位不对", "缺资源"):
        if k in cnt:
            sel = [r for r in rows if r["class"] == k]
            a = sum(r.get("opaqueArea", 0) for r in sel)
            print("  %-8s %2d 件  %.1f%% 件数 / %.3f 单位²  %.1f%% 面积" %
                  (k, cnt[k], 100.0 * cnt[k] / len(rows), a,
                   100.0 * a / sum(r.get("opaqueArea", 0) for r in rows)))

    # 面积占比：装饰不透光包围盒面积 / 房间可走区面积
    ROOM_AREA = 26.11 * 13.5
    print("\n=== 面积占比（不透光包围盒 / 可走区 %.2f 单位²）===" % ROOM_AREA)
    tot = 0.0
    for room in rooms:
        s = sum(r["opaqueArea"] for r in rows if r["room"] == room["room"])
        tot += s
        print("  %-4s %2d 件  合计 %.3f 单位²  = %.2f%% 可走区" %
              (room["room"], len(room["items"]), s, 100.0 * s / ROOM_AREA))
    print("  全部 %d 件（含四房重复）合计 %.3f 单位²" % (len(rows), tot))
    print("  单一房间最大占比见上；注意同一件在 4 个房间各算一次。")

    json.dump({"rooms": rooms, "unique": cache, "rows": rows,
               "summary": cnt, "total": len(rows)},
              open(os.path.join(OUT, "decor_audit.json"), "w", encoding="utf-8"),
              ensure_ascii=False, indent=1)
    print("\n写出", os.path.join(OUT, "decor_audit.json"))


if __name__ == "__main__":
    main()
