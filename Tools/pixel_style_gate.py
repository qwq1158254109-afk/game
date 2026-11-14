"""像素资产「三道硬门槛」与剪影测试（Docs/PixelAssetPipeline_v1.md 第二阶段的机械化实现）。

本脚本只做测量与派生图，不生成素材像素。

三道门槛（全部与参照图对齐，超出即不许进人眼对照）：

  1. 色温     chroma_mean  = 不透明像素 CIE Lab 彩度 C* 的均值
  2. 明度跨度 L_span       = L* 的 p95 - p5（抗离群，描边与高光各占 5%）
                —— 参照必须是**同类真像素资产**，不是地板平面。见 gate() 里的说明。
  3. 像素密度 run1_ratio   = 横向同色游程长度为 1 的像素占不透明像素的比例
      —— 这一项不是「像不像参照」，而是判「这张图是不是在像素网格上出生的」：
         参照房间实测 89-93%（连续调），真像素资产实测 2-7%。故门槛是上限，不是 ±15%。

另有：

  - `silhouette()`  纯黑剪影（1x + 8x 对照），形立不住的资产在剪影里立刻现形
  - `speck_report()` 1px 孤立点分组：只有「棋盘式 / 横排式」两种规律图案算合法抖动，
                     散点一律判噪点（对应「随机抖动 = 噪点」规则）

用法：
  # 推荐：参照取同类真像素资产的整体区间（脚本自动筛 run1≤0.25 的成员）
  python Tools/pixel_style_gate.py --class-dir Assets/Art/Pixel/Generated/HomeReference/Props \
      --asset Art/Baseline/furniture_v1/small_cabinet.png --silhouette --json out.json

  # 退路：单文件参照（不取同类区间，仅用于快速试跑）
  python Tools/pixel_style_gate.py --ref <某件同类 png> --asset <待检 png>

不要拿 room_living.png（地面平面）当家具参照，见 class_baseline() 的说明。
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import glob
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_style_check import lab  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

TOL = 0.15          # 色温 / 明度跨度的允许带宽
RUN1_MAX = 0.25     # 像素密度上限（真像素实测 2-7%，连续调 89-93%）
SPECK_MIN = 24      # 孤立点少于此数量不判（钉子、草尖、手指收边这类设计元素）
OUTLINE = (0x1C, 0x0F, 0x1B)   # 1px 描边色，不是材质，统计 L* / C* 时排除
EXCLUDE_IN_CLASS = ("family_npc",)   # 角色 sprite 不属于家具类，混进参照会污染区间


def _rgba(path):
    return np.array(Image.open(path).convert("RGBA"))


def _px_runs(key_row):
    """key_row 为每像素的颜色打包键（透明 = -1）。返回同色横向游程长度。"""
    w = len(key_row)
    out = np.zeros(w, dtype=np.int32)
    x = 0
    while x < w:
        if key_row[x] == -1:
            x += 1
            continue
        x2 = x
        while x2 + 1 < w and key_row[x2 + 1] == key_row[x]:
            x2 += 1
        out[x:x2 + 1] = x2 - x + 1
        x = x2 + 1
    return out


def stats(path, box=None, drop_outline=True):
    """三项指标的原始值。box=(x0,y0,x1,y1) 可只统计局部（参照图用地面区域）。
    drop_outline=True 时排除 1px 描边色——描边是轮廓不是材质，会把跨度撑到全量程。"""
    a = _rgba(path)
    if box:
        a = a[box[1]:box[3], box[0]:box[2]]
    alpha = a[:, :, 3]
    opaque = alpha > 0
    if not opaque.any():
        raise ValueError("全透明：" + path)
    if drop_outline:
        outline = ((a[:, :, 0] == OUTLINE[0]) & (a[:, :, 1] == OUTLINE[1])
                   & (a[:, :, 2] == OUTLINE[2]) & opaque)
        mat = opaque & ~outline
        if mat.sum() > 32:
            opaque = mat
    rgb = a[:, :, :3][opaque]
    L = np.empty(len(rgb))
    C = np.empty(len(rgb))
    cache = {}
    for i, c in enumerate(rgb):
        k = int(c[0]) << 16 | int(c[1]) << 8 | int(c[2])
        v = cache.get(k)
        if v is None:
            l, aa, bb = lab("#%06X" % k)
            v = (l, float(np.hypot(aa, bb)))
            cache[k] = v
        L[i], C[i] = v

    h, w = opaque.shape
    op_all = alpha > 0                      # 游程统计用全不透明区（含描边）
    key = np.full((h, w), -1, dtype=np.int64)
    packed = (a[:, :, 0].astype(np.int64) << 16) | (a[:, :, 1].astype(np.int64) << 8) | a[:, :, 2].astype(np.int64)
    key[op_all] = packed[op_all]
    runs = np.zeros((h, w), dtype=np.int32)
    for y in range(h):
        if op_all[y].any():
            runs[y] = _px_runs(key[y])
    r1 = (runs == 1) & op_all
    return {
        "file": os.path.basename(path),
        "size": [int(w), int(h)],
        "opaque_px": int(opaque.sum()),
        "unique_colors": int(len(np.unique(rgb.reshape(-1, 3), axis=0))),
        "chroma_mean": round(float(C.mean()), 2),
        "L_span": round(float(np.percentile(L, 95) - np.percentile(L, 5)), 2),
        "L_std": round(float(L.std()), 2),
        "run1_ratio": round(float(r1.sum() / max(op_all.sum(), 1)), 4),
    }


def class_baseline(files, run1_max=RUN1_MAX):
    """从一组同类资产里取「真像素子集」的实测区间，作为门槛的参照。

    判据：run1_ratio ≤ run1_max 即视为「在像素网格上出生的」资产。
    参照必须是同类（家具比家具），不能拿地面平面当家具参照：
    平面铺装的 L_span 天然低（本房间 20.81），3D 物体天然高（同类真像素家具 19.4–59.0），
    两者比出来的差值不是缺陷，是口径错配。
    """
    ok, allrows = [], []
    for f in files:
        if any(pat in os.path.basename(f) for pat in EXCLUDE_IN_CLASS):
            continue
        s = stats(f)
        s["file"] = os.path.basename(f)
        allrows.append(s)
        if s["run1_ratio"] <= run1_max:
            ok.append(s)
    if not ok:
        raise SystemExit("class_baseline: 参照集里没有 run1≤%.2f 的真像素资产" % run1_max)
    return {
        "n_true_pixel": len(ok), "n_total": len(allrows),
        "chroma_range": [round(min(s["chroma_mean"] for s in ok), 2),
                         round(max(s["chroma_mean"] for s in ok), 2)],
        "Lspan_range": [round(min(s["L_span"] for s in ok), 2),
                        round(max(s["L_span"] for s in ok), 2)],
        "run1_range": [round(min(s["run1_ratio"] for s in ok), 4),
                       round(max(s["run1_ratio"] for s in ok), 4)],
        "members": sorted(s["file"] for s in ok),
    }


def gate(base, asset, tol=TOL):
    """三项硬门槛判定：资产值必须落在同类真像素资产实测区间的 ±tol 外扩带内。

    这样定门槛而不是「±15% of 某个数」，是因为同类资产本身有分布：
    11 件真像素家具的色温 16.87–32.29、明度跨度 19.44–59.01，
    取中位数当单点参照会把落在区间内的合法值判死。

    硬门槛：
      chroma_mean  色温，落在 [lo*(1-tol), hi*(1+tol)]
      L_span       明度跨度（p95-p5），同上
      run1_ratio   像素密度，只设上限（这一项判的是「是不是在像素网格上出生的」）
    诊断（不参与判定）：
      max_adjacent_deltaL   相邻色阶对最大 |ΔL*|
    """
    s = stats(asset)
    am = max_adjacent_deltaL(_rgba(asset))
    out = {"baseline": base, "asset_stats": s, "tol": tol, "rows": []}

    def inrange(metric, lo, hi, av):
        l, h = lo * (1 - tol), hi * (1 + tol)
        ok = l <= av <= h
        out["rows"].append({"metric": metric, "class_range": [lo, hi], "asset": av,
                            "bar": [round(l, 2), round(h, 2)],
                            "dev_lo": round((av - lo) / lo * 100, 1),
                            "dev_hi": round((av - hi) / hi * 100, 1),
                            "pass": bool(ok)})

    cl, ch = base["chroma_range"]
    ll, lh = base["Lspan_range"]
    inrange("chroma_mean", cl, ch, s["chroma_mean"])
    inrange("L_span", ll, lh, s["L_span"])
    ok = s["run1_ratio"] <= RUN1_MAX
    out["rows"].append({"metric": "run1_ratio", "class_range": base["run1_range"],
                        "asset": s["run1_ratio"], "bar": [0, RUN1_MAX],
                        "dev_lo": None, "dev_hi": None, "pass": bool(ok)})
    out["max_adjacent_deltaL_diag"] = {
        "asset": am,
        "note": "诊断值：相邻色阶对最大 |ΔL*|，不作门槛（跨材质相邻天然大）。"
                "与 skill check_sprite.py 的 --max-step 不是同一项，不要混用。"}
    out["pass"] = all(x["pass"] for x in out["rows"])
    return out





def _lone_mask(a):
    """4 邻域同色数为 0 的不透明像素（真正的孤立点，棋盘抖动的每一颗都落在这里）。"""
    c = a[:, :, :3].astype(np.int32)
    op = a[:, :, 3] > 0
    h, w = op.shape
    same = np.zeros((h, w), dtype=bool)
    eq = np.zeros((h, w), dtype=bool)
    eq[:, :] = (c[:, :, 0] == c[:, :, 0])
    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        sh = np.zeros_like(op)
        shc = np.zeros_like(c)
        if dy == -1:
            sh[1:], shc[1:] = op[:-1], c[:-1]
        elif dy == 1:
            sh[:-1], shc[:-1] = op[1:], c[1:]
        elif dx == -1:
            sh[:, 1:], shc[:, 1:] = op[:, :-1], c[:, :-1]
        else:
            sh[:, :-1], shc[:, :-1] = op[:, 1:], c[:, 1:]
        same |= sh & (shc == c).all(axis=2)
    return op & ~same


def speck_report(a):
    """孤立点分组：按颜色判断是否构成规律图案。"""
    lone = _lone_mask(a)
    ys, xs = np.where(lone)
    res = {"lone_total": int(lone.sum()), "groups": [], "verdict": "none"}
    if len(ys) == 0:
        return res
    colors = a[:, :, :3]
    keys = colors[ys, xs]
    uniq, inv = np.unique(keys.reshape(-1, 3), axis=0, return_inverse=True)
    bad = 0
    for gi, col in enumerate(uniq):
        sel = inv == gi
        py, px = ys[sel], xs[sel]
        if len(py) < SPECK_MIN:
            res["groups"].append({"hex": "#%02X%02X%02X" % tuple(col), "n": int(len(py)),
                                  "kind": "sprinkle(<=%d)" % SPECK_MIN})
            continue
        par = (px + py) % 2
        checker = max(par.mean(), 1 - par.mean())
        row_hits = 0
        for yv in np.unique(py):
            sel2 = px[py == yv]
            sel2.sort()
            row_hits += int((np.diff(sel2) == 1).sum())
        rows_ratio = row_hits / max(len(py) - len(np.unique(py)), 1)
        kind = "checker" if checker >= 0.85 else ("rows" if rows_ratio >= 0.85 else "random")
        if kind == "random":
            bad += 1
        res["groups"].append({"hex": "#%02X%02X%02X" % tuple(col), "n": int(len(py)),
                              "checker_parity": round(float(checker), 3),
                              "rows_ratio": round(float(rows_ratio), 3), "kind": kind})
    res["verdict"] = "random-noise" if bad else "regular"
    res["pass"] = bad == 0
    return res


def max_adjacent_deltaL(a, min_px=8):
    """最大相邻色阶步长：统计 4 邻接、且两侧面积都 ≥ min_px 的色对，取 |ΔL*| 最大者。

    命名说明：本函数量的是「相邻色对的 |ΔL*| 最大值」，**不是**剪影边界的相邻行跳变。
    后者是 skill `check_sprite.py` 的 `--max-step`（px 单位）。两者同名会让报告混淆，
    2026-11-09 已改名，两者不要混用。

    这是「像贴纸」的直接量化。注意不要用全局 L* 跨度（p95-p5）来判：
    任何带 1px 深描边 + 奶油高光的 sprite，其全局跨度都会顶到量程两端，
    参照自身量化后也一样（实测 small_cabinet 31.67 vs 地面 20.81/+52%）。
    真正的观感问题是「某一对相邻色一步跨了 40 的明度」，所以只看相邻对。
    """
    op = a[:, :, 3] > 0
    key = np.full(op.shape, -1, dtype=np.int64)
    packed = (a[:, :, 0].astype(np.int64) << 16) | (a[:, :, 1].astype(np.int64) << 8) | a[:, :, 2].astype(np.int64)
    key[op] = packed[op]

    codes = []
    for dy, dx in ((0, 1), (1, 0)):
        k1 = key[:key.shape[0] - dy, :key.shape[1] - dx]
        k2 = key[dy:, dx:]
        m = (k1 >= 0) & (k2 >= 0) & (k1 != k2)
        lo = np.minimum(k1[m], k2[m])
        hi = np.maximum(k1[m], k2[m])
        codes.append(lo * (1 << 24) + hi)
    uniq, cnt = np.unique(np.concatenate(codes), return_counts=True)
    pk, pn = np.unique(key[key >= 0], return_counts=True)
    area = {int(k): int(n) for k, n in zip(pk, pn)}

    best = {"pair": None, "count": 0, "dL": 0.0}
    for code, n in zip(uniq, cnt):
        if n < min_px:
            continue
        lo = int(code >> 24)
        hi = int(code & 0xFFFFFF)
        if area.get(lo, 0) < min_px or area.get(hi, 0) < min_px:
            continue
        dl = abs(lab("#%06X" % lo)[0] - lab("#%06X" % hi)[0])
        if dl > best["dL"]:
            best = {"pair": ["#%06X" % lo, "#%06X" % hi],
                    "count": int(n), "dL": round(float(dl), 1)}
    return best


def silhouette(path, out_path, scale=8):
    """纯黑剪影：1x 原图 + 1x 剪影 + 8x 剪影，三栏并排，底边对齐。"""
    a = _rgba(path)
    h, w = a.shape[:2]
    sil = np.zeros((h, w, 3), dtype=np.uint8)
    sil[a[:, :, 3] > 0] = 20
    pad = 6
    gap = 6
    W = w * 2 + w * scale + pad * 2 + gap * 2
    H = max(h, h * scale) + pad * 2

    def panel(rgb, alpha, k):
        im = Image.fromarray(rgb, "RGB").convert("RGBA")
        im.putalpha(Image.fromarray(alpha, "L"))
        bg = Image.new("RGBA", im.size, (250, 250, 250, 255))
        return Image.alpha_composite(bg, im).convert("RGB").resize(
            (im.width * k, im.height * k), Image.NEAREST)

    canvas = Image.new("RGB", (W, H), (250, 250, 250))
    base = H - pad
    x = pad
    for rgb, al, k in ((a[:, :, :3], a[:, :, 3], 1),
                       (sil, a[:, :, 3], 1),
                       (sil, a[:, :, 3], scale)):
        im = panel(rgb, al, k)
        canvas.paste(im, (x, base - im.height))
        x += im.width + gap
    canvas.save(out_path)
    ink = int((a[:, :, 3] > 0).sum())
    return {"output": os.path.relpath(out_path, ROOT).replace("\\", "/"),
            "silhouette_px": ink, "bbox": [int(v) for v in
                                           (np.where(a[:, :, 3] > 0)[1].min(),
                                            np.where(a[:, :, 3] > 0)[0].min(),
                                            np.where(a[:, :, 3] > 0)[1].max(),
                                            np.where(a[:, :, 3] > 0)[0].max())]}


def main():
    argv = sys.argv[1:]

    def opt(n, d=None):
        return argv[argv.index(n) + 1] if n in argv else d

    ref, asset = opt("--ref"), opt("--asset")
    cls = opt("--class-dir")
    if not asset or not (cls or ref):
        print(__doc__)
        return 2
    if cls:
        files = sorted(glob.glob(os.path.join(cls, "*.png")))
        base = class_baseline([f for f in files
                               if not os.path.basename(f).endswith("_silhouette.png")])
    else:
        base = class_baseline([ref])
        base["note"] = "单文件参照（--ref），未取同类区间"
    g = gate(base, asset)
    g["speck"] = speck_report(_rgba(asset))
    if "--silhouette" in argv:
        g["silhouette"] = silhouette(
            asset, opt("--sil-out", asset.replace(".png", "_silhouette.png")))
    print("参照类：%d/%d 件为真像素（run1≤%.2f），成员 %s" % (
        base["n_true_pixel"], base["n_total"], RUN1_MAX, ", ".join(base["members"])))
    print()
    print("| 指标 | 同类区间 | 本资产 | 外扩后允许带 | 判定 |")
    print("| --- | ---: | ---: | --- | --- |")
    for r in g["rows"]:
        print("| %s | %s | %s | %s | %s |" % (
            r["metric"], r["class_range"], r["asset"], r["bar"],
            "PASS" if r["pass"] else "FAIL"))
    d = g["max_adjacent_deltaL_diag"]["asset"]
    print("| max_adjacent_deltaL（诊断） | — | %s | — | 不判定 |" % d["dL"])
    print()
    print("最大相邻色阶对 %s（%d px）" % (d["pair"], d["count"]))
    sp = g["speck"]
    print("孤立点 %d（判 %s）" % (sp["lone_total"], sp["verdict"]))
    for grp in sp["groups"]:
        print("  %s n=%d %s" % (grp["hex"], grp["n"], grp.get("kind")))
    if "silhouette" in g:
        print("剪影图 -> %s" % g["silhouette"]["output"])
    ok = g["pass"] and sp.get("pass", True)
    print("总判定：%s" % ("PASS（可以进人眼对照）" if ok else "FAIL（退回重做，不许进人眼对照）"))
    if opt("--json"):
        with open(opt("--json"), "w", encoding="utf-8") as f:
            json.dump(g, f, ensure_ascii=False, indent=1)
        print("->", opt("--json"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
