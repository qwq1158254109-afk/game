"""实测色板聚类（只读源图，只写报告目录）。

做法：
  1. 扫描现行资产（默认排除废案 ModernInteriors / _Archive、排除参考合成图），
     逐文件统计精确颜色直方图；
  2. **按文件等权**（每张图的权重合计 = 1）累加，避免 1991×1184 的房间底图
     用像素数量压倒全部图标；
  3. 在 CIE Lab 里做加权 k-means（k=16）得到主色板；
  4. 取「离主色板足够远、但权重靠前」的颜色簇作为扩展色（≤6，仅高光/描边用）。

输出：
  Docs/ArtStyleRefactor-20261030/palette.json   色板（含分组、用途占位，人工补充用途）
  Docs/ArtStyleRefactor-20261030/palette_raw.md 聚类原始结果（含每簇的来源类别占比）
  Docs/ArtStyleRefactor-20261030/palette_swatch.png  色块对照图（render 子命令）

用法：
    python Tools/palette_scan.py analyze
    python Tools/palette_scan.py render
"""

import argparse
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_style_check import classify, walk_pngs  # noqa: E402  复用同一套归类规则

OUT_DEFAULT = os.path.join("Docs", "ArtStyleRefactor-20261030")
PALETTE_JSON = os.path.join(OUT_DEFAULT, "palette.json")
GROUP_ORDER = ["地图/场景", "角色与立绘", "UI", "强调色", "扩展色"]
EXCLUDE_CATEGORIES = {"废案", "其它", "参考图"}   # 参考图/合成图不参与色板统计
MAIN_K = 16
EXT_MAX = 6
EXT_MIN_DE = 22.0      # 离最近主色的最小 Lab 距离（太小说明已被主色覆盖）
COLOR_KEEP = 30000     # 参与聚类的颜色条目上限（按权重降序）


# ── 颜色空间 ────────────────────────────────────────────────────────────────
def rgb_to_lab(rgb):
    c = np.asarray(rgb, dtype=np.float64) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    m = np.array([[0.4124, 0.3576, 0.1806],
                  [0.2126, 0.7152, 0.0722],
                  [0.0193, 0.1192, 0.9505]])
    xyz = c @ m.T
    white = np.array([0.95047, 1.0, 1.08883])
    xyz = xyz / white
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16.0 / 116)
    L = 116 * f[..., 1] - 16
    a = 500 * (f[..., 0] - f[..., 1])
    b = 200 * (f[..., 1] - f[..., 2])
    return np.stack([L, a, b], axis=-1)


def hex_of(rgb):
    return "#%02X%02X%02X" % tuple(int(v) for v in rgb)


def saturation(rgb):
    r, g, b = [v / 255.0 for v in rgb]
    mx, mn = max(r, g, b), min(r, g, b)
    return 0.0 if mx == 0 else (mx - mn) / mx


# ── 收集 ───────────────────────────────────────────────────────────────────
def collect(roots, include_archive):
    """返回 {(r,g,b): 权重}, 以及每个颜色在各文件中的出现次数（用于扩展色用途）。"""
    files = walk_pngs(roots, include_archive)
    weight = {}
    seen_in = {}          # rgb -> {category: 次数}
    per_cat_files = {}
    used = 0
    for full, rel in files:
        cat = classify(rel)
        if cat in EXCLUDE_CATEGORIES:
            continue
        try:
            a = np.array(Image.open(full).convert("RGBA"), dtype=np.uint8)
        except Exception:
            continue
        opaque = a[:, :, 3] >= 128
        rgb = a[:, :, :3][opaque]
        if not len(rgb):
            continue
        key = (rgb[:, 0].astype(np.int32) << 16) | (rgb[:, 1].astype(np.int32) << 8) | rgb[:, 2].astype(np.int32)
        k, n = np.unique(key, return_counts=True)
        w = 1.0 / float(len(opaque))       # 按文件等权
        used += 1
        per_cat_files[cat] = per_cat_files.get(cat, 0) + 1
        for kk, nn in zip(k, n):
            r, g, b = int(kk >> 16), int((kk >> 8) & 255), int(kk & 255)
            weight[(r, g, b)] = weight.get((r, g, b), 0.0) + float(nn) * w
            d = seen_in.setdefault((r, g, b), {})
            d[cat] = d.get(cat, 0) + int(nn)
    return weight, seen_in, used, per_cat_files


def kmeans_lab(points, wts, k, seed=0, iters=40):
    rng = np.random.default_rng(seed)
    # k-means++ 初始化（按权重）
    idx = [int(rng.choice(len(points), p=wts / wts.sum()))]
    for _ in range(1, k):
        d2 = np.min(((points[:, None, :] - points[idx][None, :, :]) ** 2).sum(-1), axis=1)
        prob = d2 * wts
        if prob.sum() <= 0:
            idx.append(int(np.argmax(wts)))
            continue
        idx.append(int(rng.choice(len(points), p=prob / prob.sum())))
    centers = points[idx].copy()
    for _ in range(iters):
        d = ((points[:, None, :] - centers[None, :, :]) ** 2).sum(-1)
        lab = np.argmin(d, axis=1)
        for j in range(k):
            m = lab == j
            if m.any():
                centers[j] = (points[m] * wts[m, None]).sum(0) / wts[m].sum()
    d = ((points[:, None, :] - centers[None, :, :]) ** 2).sum(-1)
    lab = np.argmin(d, axis=1)
    return centers, lab


def analyze(args):
    roots = [r.strip() for r in args.roots.split(",") if r.strip()]
    weight, seen_in, used, per_cat_files = collect(roots, args.include_archive)
    print("参与统计的图片：%d 张（%s）" % (
        used, ", ".join("%s:%d" % kv for kv in sorted(per_cat_files.items())))
    )
    print("不同颜色条目：%d" % len(weight))

    # 取权重最高的若干颜色参与聚类
    items = sorted(weight.items(), key=lambda kv: -kv[1])[:COLOR_KEEP]
    rgb = np.array([k for k, _ in items], dtype=np.float64)
    wts = np.array([v for _, v in items], dtype=np.float64)
    wts /= wts.sum()
    lab = rgb_to_lab(rgb)

    centers, assign = kmeans_lab(lab, wts, MAIN_K)
    # 簇中心回 RGB：取簇内权重最大的实际颜色作为代表色（比中心点更「真」）
    rep = []
    for j in range(MAIN_K):
        m = np.where(assign == j)[0]
        if not len(m):
            rep.append((0, 0, 0))
            continue
        rep.append(tuple(int(v) for v in rgb[m[np.argmax(wts[m])]]))
    rep = np.array(rep)
    mass = np.array([wts[assign == j].sum() if (assign == j).any() else 0.0 for j in range(MAIN_K)])
    order = np.argsort(-mass)

    main = []
    for rank, j in enumerate(order):
        rgbv = rep[j]
        cat = "其它"
        m = np.where(assign == j)[0]
        agg = {}
        for i in m:
            cats = seen_in.get(tuple(int(v) for v in rgb[i]))
            if not cats:
                continue
            for c, n in cats.items():
                agg[c] = agg.get(c, 0.0) + n
        if agg:
            cat = max(agg.items(), key=lambda kv: kv[1])[0]
        group = "地图/场景" if cat in ("地图壳", "家具道具") else \
                "角色与立绘" if cat in ("角色帧", "立绘") else "UI"
        if group == "UI" and saturation(rgbv) >= 0.55:
            group = "强调色"
        main.append({
            "rank": rank + 1,
            "hex": hex_of(rgbv),
            "rgb": [int(v) for v in rgbv],
            "mass_pct": round(float(mass[j]) * 100, 2),
            "dominant_category": cat,
            "group": group,
            "role": "",
            "usage": "",
        })

    # 扩展色：只允许「高光」与「描边」两种角色，各挑权重最高的若干个。
    # 判据用 Lab 亮度 L 与饱和度：高光 L≥78 且 S≤0.55（排除霓虹色），描边 L≤26。
    main_lab = rgb_to_lab(np.array([m["rgb"] for m in main], dtype=np.float64))
    cand = {"highlight": [], "outline": []}
    for i in range(len(items)):
        rgbv = tuple(int(v) for v in rgb[i])
        L = float(lab[i][0])
        S = saturation(rgbv)
        if L >= 78 and S <= 0.55:
            role = "highlight"
        elif L <= 26:
            role = "outline"
        else:
            continue
        dmin = float(np.sqrt(((main_lab - lab[i]) ** 2).sum(-1)).min())
        if dmin < 12:     # 已被主色覆盖，不需要扩展
            continue
        cand[role].append((float(wts[i]), rgbv, dmin, S))

    ext = []
    seen_rgb = [np.array(m["rgb"]) for m in main]
    for role in ("highlight", "outline"):
        cand[role].sort(key=lambda t: -t[0])
        taken = 0
        for wt, rgbv, dmin, S in cand[role]:
            v = np.array(rgbv)
            if all(np.abs(v - s).max() >= 20 for s in seen_rgb):
                cats = seen_in.get(rgbv, {})
                cat = max(cats.items(), key=lambda kv: kv[1])[0] if cats else "其它"
                ext.append({
                    "rank": len(ext) + 1,
                    "hex": hex_of(rgbv),
                    "rgb": [int(x) for x in rgbv],
                    "weight": round(wt, 6),
                    "dominant_category": cat,
                    "group": "扩展色",
                    "ext_role": role,
                    "role": "",
                    "usage": "",
                })
                seen_rgb.append(v)
                taken += 1
            if taken >= 3:
                break

    data = {
        "version": "0.1-draft",
        "generated_by": "Tools/palette_scan.py analyze",
        "note": "主色 16 + 扩展色 ≤6；role/usage 需人工补齐后才能用于 apply_palette.py 验收",
        "source_files": used,
        "main": main,
        "ext": ext,
    }
    os.makedirs(OUT_DEFAULT, exist_ok=True)
    if os.path.exists(PALETTE_JSON) and not args.force:
        print("已存在 %s（加 --force 覆盖）" % PALETTE_JSON)
    else:
        with open(PALETTE_JSON, "w", encoding="utf-8") as fh:
            json.dump(data, fh, ensure_ascii=False, indent=1)

    md = ["# 实测色板聚类原始结果\n",
          "参与图片 %d 张；颜色条目 %d；主色 k=%d，扩展色上限 %d（离主色 ΔE≥%.0f）\n"
          % (used, len(weight), MAIN_K, EXT_MAX, EXT_MIN_DE),
          "## 主色 16\n",
          "| # | 色值 | 权重占比 | 主导类别 | 自动分组 |",
          "| ---: | --- | ---: | --- | --- |"]
    for m in main:
        md.append("| %d | `%s` | %.2f%% | %s | %s |" % (m["rank"], m["hex"], m["mass_pct"],
                                                          m["dominant_category"], m["group"]))
    md.append("\n## 扩展色候选（≤6）\n")
    md.append("| # | 色值 | 权重 | 主导类别 |")
    md.append("| ---: | --- | ---: | --- |")
    for e in ext:
        md.append("| %d | `%s` | %.5f | %s |" % (e["rank"], e["hex"], e["weight"], e["dominant_category"]))
    open(os.path.join(OUT_DEFAULT, "palette_raw.md"), "w", encoding="utf-8").write("\n".join(md))

    print("\n主色 16（按权重降序）")
    for m in main:
        print("  %2d  %s  %5.1f%%  %s" % (m["rank"], m["hex"], m["mass_pct"], m["group"]))
    print("\n扩展色（%d）" % len(ext))
    for e in ext:
        print("   %s  %.5f  %s" % (e["hex"], e["weight"], e["dominant_category"]))
    print("\n写出：%s" % PALETTE_JSON)
    return 0


# ── 色块对照图 ─────────────────────────────────────────────────────────────
def load_font(size):
    for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


def render(args):
    data = json.load(open(args.palette, encoding="utf-8"))
    main = data["main"]
    ext = data["ext"]
    groups = {}
    for c in main:
        groups.setdefault(c["group"], []).append(c)
    for c in ext:
        groups.setdefault("扩展色", []).append(c)
    used_groups = [g for g in GROUP_ORDER if g in groups]

    cell_w, cell_h = 132, 132
    pad = 28
    title_h = 64
    f_title = load_font(26)
    f_label = load_font(15)
    f_small = load_font(12)

    rows = []
    for g in used_groups:
        rows.append(("group", g, len(groups[g])))
        rows.append(("cells", groups[g], 0))
    width = pad * 2 + cell_w * 6
    height = title_h + pad
    for kind, _payload, _n in rows:
        height += 38 if kind == "group" else (cell_h + 22)
    height += 46

    img = Image.new("RGB", (width, height), (250, 247, 240))
    d = ImageDraw.Draw(img)
    d.text((pad, 16), "项目实测色板 · 主色 16 + 扩展色 ≤6（2026-11-09）", fill=(52, 34, 22), font=f_title)
    d.text((pad, 46), "来源：Assets/Art + Assets/Resources/StudentGrowth/Art 现行资产；"
                      "每色下方为十六进制与用途名（16 主色 + ≤6 扩展色 = 22 封顶）",
           fill=(120, 96, 74), font=f_small)

    y = title_h + pad
    for kind, payload, n in rows:
        if kind == "group":
            tag = "（仅高光/描边，总数封顶 22）" if payload == "扩展色" else ""
            d.text((pad, y), "%s  %d 色%s" % (payload, n, tag), fill=(90, 60, 36), font=f_label)
            y += 38
            col = 0
            continue
        x0 = pad
        for i, c in enumerate(payload):
            cx = x0 + (i % 6) * cell_w
            cy = y + (i // 6) * (cell_h + 22)
            d.rectangle([cx, cy, cx + cell_w - 14, cy + 96], fill=tuple(c["rgb"]),
                        outline=(160, 150, 140))
            lab = c["hex"]
            d.text((cx + 4, cy + 100), lab, fill=(40, 30, 26), font=f_label)
            info = c.get("role") or ""
            if not info:
                info = ("%.1f%%" % c["mass_pct"]) if "mass_pct" in c else "扩展"
            d.text((cx + 4, cy + 118), info, fill=(120, 100, 84), font=f_small)
        y += cell_h + 22

    d.text((pad, height - 34), "注：扩展色单独成组、不与主色合并统计；每色的唯一用途与像素上限见"
                              "《ArtStyleGuide-13-风格锁定与色板》§13.3 色板表。",
           fill=(140, 120, 100), font=f_small)
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    img.save(args.out)
    print("色块对照图：%s（%d×%d）" % (args.out, width, height))
    return 0


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    ap = argparse.ArgumentParser(description="实测色板聚类 / 色块对照图")
    ap.add_argument("action", choices=["analyze", "render"])
    ap.add_argument("--roots", default="Assets/Art,Assets/Resources/StudentGrowth/Art")
    ap.add_argument("--include-archive", action="store_true")
    ap.add_argument("--force", action="store_true", help="覆盖已有 palette.json")
    ap.add_argument("--palette", default=PALETTE_JSON)
    ap.add_argument("--out", default=os.path.join(OUT_DEFAULT, "palette_swatch.png"))
    args = ap.parse_args()
    return analyze(args) if args.action == "analyze" else render(args)


if __name__ == "__main__":
    sys.exit(main())
