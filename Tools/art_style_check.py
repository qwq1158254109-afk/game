"""家具 sprite 风格检查器（Docs/FurnitureSpec_v1.md 的机械化实现）。

对单张 PNG 判定 7 项：
  1. size_mod8       宽高都是 8 的倍数
  2. alpha_binary    无半透明（alpha ∈ {0,255}）
  3. palette_only    所有不透明色 ∈ 22 色板
  4. colors_le_8     不透明色数 ≤ 8
  5. outline_closed  与透明相邻的最外一圈全为深色描边（#1C0F1B 或 #342216）
  6. material_tones  全部体色可由 ≤2 个材质族的三档表解释（即不出现第四档）
  7. light_dir       四象限亮度里「右下」不得为最亮（左上光源）

用法：
  python Tools/art_style_check.py                        # 检查 furniture_v1 下全部 1× png
  python Tools/art_style_check.py <png> [<png> ...]
  python Tools/art_style_check.py <dir> --json out.json
"""

import glob
import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

DEFAULT_DIR = os.path.join("Art", "Baseline", "furniture_v1")

PALETTE = {
    "#1C0F1B", "#39353E", "#3A1738", "#5A3455", "#855378", "#D37FA0", "#F9B1C3",
    "#FAE0E1", "#FFFEFF", "#B33843",
    "#F0D9A5", "#342216", "#6D3E24", "#9A6235", "#E2B24C", "#C8A47E", "#4F8061",
    "#4A148C", "#FFE5B8", "#D7D1DE", "#A0453E", "#9E8CA4",
}
MAT = {
    "纸":   ("#FFE5B8", "#C8A47E", "#9A6235"),
    "木":   ("#9A6235", "#6D3E24", "#342216"),
    "墨":   ("#6D3E24", "#342216", "#342216"),
    "金属": ("#FFE5B8", "#E2B24C", "#9A6235"),
    "织物": ("#C8A47E", "#4F8061", "#342216"),
    "玻璃": ("#FFE5B8", "#F0D9A5", "#C8A47E"),
}
OUTLINES = {"#1C0F1B", "#342216"}
MAX_COLORS = 8


def lab(hexs):
    h = hexs.lstrip("#")
    r, g, b = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = f(r), f(g), f(b)
    X = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    Y = (0.2126 * r + 0.7152 * g + 0.0722 * b)
    Z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883
    g2 = lambda t: t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    fx, fy, fz = g2(X), g2(Y), g2(Z)
    return 116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)


def hexes(rgbmat):
    return {"#%02X%02X%02X" % tuple(v) for v in rgbmat}


def family_cover(body):
    """找能解释全部体色的 ≤2 个材质族组合。返回 (ok, 组合列表)。"""
    names = list(MAT)
    sols = []
    for i in range(len(names)):
        for j in range(i, len(names)):
            union = set(MAT[names[i]]) | set(MAT[names[j]])
            if body <= union:
                sols.append([names[i]] if i == j else [names[i], names[j]])
    return (len(sols) > 0), sols


def check_one(path):
    im = Image.open(path)
    a = np.array(im.convert("RGBA"))
    h, w = a.shape[:2]
    alpha = a[:, :, 3]
    opaque = alpha > 0
    body_mask = alpha == 255
    all_colors = hexes(a[:, :, :3][opaque])
    body_colors = hexes(a[:, :, :3][body_mask])

    r = {"file": os.path.basename(path), "size": [w, h],
         "colors": sorted(all_colors), "colorCount": len(all_colors)}

    r["size_mod8"] = (w % 8 == 0 and h % 8 == 0)
    r["alpha_binary"] = bool(set(np.unique(alpha).tolist()) <= {0, 255})
    r["palette_only"] = all_colors <= PALETTE
    r["colors_le_8"] = len(all_colors) <= MAX_COLORS
    r["off_palette"] = sorted(all_colors - PALETTE)

    # 外轮廓闭包：不透明像素中「与透明 4 邻接」的那一圈
    edge = opaque.copy()
    nbr_t = np.zeros_like(opaque)
    nbr_t[1:, :] |= ~opaque[:-1, :]
    nbr_t[:-1, :] |= ~opaque[1:, :]
    nbr_t[:, 1:] |= ~opaque[:, :-1]
    nbr_t[:, :-1] |= ~opaque[:, 1:]
    edge = opaque & nbr_t
    edge_colors = hexes(a[:, :, :3][edge])
    r["outline_closed"] = bool(edge.sum() > 0 and edge_colors <= OUTLINES)
    r["edge_colors"] = sorted(edge_colors)

    # 材质三档：体色剔除描边后要能被 ≤2 族解释
    body_no_outline = body_colors - OUTLINES
    ok, sols = family_cover(body_no_outline)
    r["material_tones"] = ok
    r["material_families"] = sols[:4]
    r["material_tone_count"] = {k: sorted((body_colors | {""}) & set(v))
                                for k, v in MAT.items() if set(v) & body_colors}

    # 光向：按外框四带的明度判（上/左应亮于下/右）。
    # 不用四象限均值——书架的书天然坐在每格底部，会把下半整体拉亮，属结构性误报。
    ys, xs = np.where(body_mask)
    by0, by1, bx0, bx1 = ys.min(), ys.max(), xs.min(), xs.max()

    # 1px 孤立噪点：不透明像素的 8 邻域里没有第二个不透明像素。
    # 用 8 邻域而不是 4 邻域——描边的斜角台阶只靠对角相连，4 邻域会把每个斜角误判成噪点。
    nb = np.zeros_like(opaque)
    nb[1:, :] |= opaque[:-1, :]
    nb[:-1, :] |= opaque[1:, :]
    nb[:, 1:] |= opaque[:, :-1]
    nb[:, :-1] |= opaque[:, 1:]
    nb[1:, 1:] |= opaque[:-1, :-1]
    nb[1:, :-1] |= opaque[:-1, 1:]
    nb[:-1, 1:] |= opaque[1:, :-1]
    nb[:-1, :-1] |= opaque[1:, 1:]
    r["isolated_px"] = int((opaque & ~nb).sum())
    r["no_isolated_px"] = r["isolated_px"] == 0
    r["top_row"], r["bottom_row"] = int(ys.min()), int(ys.max())
    r["height_px"] = int(ys.max() - ys.min() + 1)

    BW = 3

    def band_L(mask):
        v = [lab("#%02X%02X%02X" % tuple(a[y, x, :3]))[0]
             for y, x in zip(*np.where(mask)) if y >= by0 and y <= by1]
        return round(float(np.mean(v)), 1) if v else None

    def strip(y0, y1, x0, x1):
        m = np.zeros_like(body_mask)
        m[max(0, y0):y1 + 1, max(0, x0):x1 + 1] = True
        m &= body_mask
        c = {("#%02X%02X%02X" % tuple(a[y, x, :3])) for y, x in zip(*np.where(m))}
        if c <= OUTLINES:                      # 整条都是描边 → 向内再让 1px
            m = np.zeros_like(body_mask)
            m[max(0, y0 - 1):y1 + 1, max(0, x0 - 1):x1 + 1] = True
            m &= body_mask
        return band_L(m)

    top, bot = strip(by0, by0 + BW - 1, bx0, bx1), strip(by1 - BW + 1, by1, bx0, bx1)
    left, right = strip(by0, by1, bx0, bx0 + BW - 1), strip(by0, by1, bx1 - BW + 1, bx1)
    r["edge_L"] = {"top": top, "bottom": bot, "left": left, "right": right}
    r["light_dir"] = bool(top is not None and bot is not None and left is not None
                          and right is not None and top > bot and left > right)

    # 四象限亮度：仅作诊断输出
    quad = {"TL": [], "TR": [], "BL": [], "BR": []}
    for y, x in zip(ys, xs):
        c = "#%02X%02X%02X" % tuple(a[y, x, :3])
        if c in OUTLINES:
            continue
        k = ("T" if y < h / 2 else "B") + ("L" if x < w / 2 else "R")
        quad[k].append(lab(c)[0])
    means = {k: (round(float(np.mean(v)), 1) if v else None) for k, v in quad.items()}
    r["quad_L"] = means
    valid = {k: v for k, v in means.items() if v is not None}
    r["brightest_quad"] = max(valid, key=valid.get) if valid else None

    r["pass"] = all([r["size_mod8"], r["alpha_binary"], r["palette_only"],
                     r["colors_le_8"], r["outline_closed"], r["material_tones"],
                     r["light_dir"], r["no_isolated_px"]])
    return r


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    out_json = None
    if "--json" in sys.argv:
        out_json = sys.argv[sys.argv.index("--json") + 1]
        args = [a for a in args if a != out_json]
    global MAX_COLORS
    if "--max-colors" in sys.argv:
        mc = int(sys.argv[sys.argv.index("--max-colors") + 1])
        args = [a for a in args if a != str(mc)]
        MAX_COLORS = mc

    targets = []
    for t in args or [DEFAULT_DIR]:
        if os.path.isdir(t):
            targets += sorted(p for p in glob.glob(os.path.join(t, "*.png"))
                              if not p.endswith("_x4.png")
                              and not os.path.basename(p).startswith("preview"))
        else:
            targets.append(t)

    rows = [check_one(p) for p in targets]
    hdr = "%-22s %-9s %4s %5s %6s %6s %6s %6s %5s" % (
        "file", "size", "色数", "8倍", "无半透", "色板内", "描边闭", "材质档", "光向")
    print(hdr)
    print("-" * len(hdr))
    for r in rows:
        print("%-22s %-9s %4d %5s %7s %7s %7s %7s %5s" % (
            r["file"], "%d×%d" % tuple(r["size"]), r["colorCount"],
            "OK" if r["size_mod8"] else "FAIL",
            "OK" if r["alpha_binary"] else "FAIL",
            "OK" if r["palette_only"] else "FAIL",
            "OK" if r["outline_closed"] else "FAIL",
            "OK" if r["material_tones"] else "FAIL",
            "OK" if r["light_dir"] else "FAIL"))
    bad = [r["file"] for r in rows if not r["pass"]]
    print("\n合计 %d 件，通过 %d，失败 %d" % (len(rows), len(rows) - len(bad), len(bad)))
    if bad:
        print("失败清单：", ", ".join(bad))
    for r in rows:
        if r["brightest_quad"]:
            print("  %-20s 最亮象限 %s  四象限 L* %s" % (
                r["file"], r["brightest_quad"], r["quad_L"]))

    if out_json:
        with open(out_json, "w", encoding="utf-8") as f:
            json.dump({"palette": sorted(PALETTE), "materials": MAT,
                       "maxColors": MAX_COLORS, "results": rows},
                      f, ensure_ascii=False, indent=1)
        print("->", out_json)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
