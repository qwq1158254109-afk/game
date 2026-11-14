"""量化 64px 主角 down 走路四帧的腿部缺陷（只读分析，不改图）。

指标：
  foot_x      每帧左右脚（红袜 #B33843 所在行）的 x 区间
  leg_x[y]    腿部每行的左右 run 区间与中心
  toe_lean    脚掌中心 相对 踝部上方 2 行腿中心 的 x 偏移（px，正=向画面右）
              左脚本该 ≤0（脚尖略向左外），若 >0 即「内八」
  knee        膝关节行 = 腿长 55% 处，报告该行腿中心相对「髋中心—踝中心」直线的残差
  collinear   髋→踝各中点对最小二乘直线的最大残差（px），>0.5 即「腿不直」
  gait_gap    两腿内缘间距逐帧变化；四帧该值若恒定 → 步幅为 0

用法：python Tools/player_down_measure.py <帧目录> [--tag before]
产物：Art/Baseline/player_down_v1/measure_<tag>.json
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

SOCK = (179, 56, 67)
INK = (28, 15, 27)
FRAMES = ["down_0", "down_1", "down_2", "down_3"]


def runs(row_mask):
    """返回 [(x0, x1)] 连续区间（闭区间）。"""
    out, s = [], None
    for x, v in enumerate(row_mask):
        if v and s is None:
            s = x
        elif not v and s is not None:
            out.append((s, x - 1))
            s = None
    if s is not None:
        out.append((s, len(row_mask) - 1))
    return out


def measure(path):
    a = np.array(Image.open(path).convert("RGBA"))
    h, w = a.shape[:2]
    op = a[:, :, 3] > 0
    rgb = a[:, :, :3].astype(int)
    sock = (np.abs(rgb - np.array(SOCK)).sum(2) < 40) & op
    solid_rows = np.where(op.any(1))[0]
    top, bottom = int(solid_rows.min()), int(solid_rows.max())
    # 领结也是 #B33843（实测 y30..32、x32..36）。脚部检测必须屏蔽上半身，
    # 否则左脚袜列与领结列相邻时会合并成一个 run（实测 f1 误报 28-36）。
    sock[:top + int((bottom - top) * 0.7)] = False

    # 脚：红袜所在的 x 区间，按左右两侧
    sx = np.where(sock.any(0))[0]
    foot = {}
    if len(sx):
        xs = runs(sock.any(0))
        # 可能一个区间含两只脚（中间无透明），按中线切
        if len(xs) == 1:
            x0, x1 = xs[0]
            seg = sock[:, x0:x1 + 1].any(0)
            gap = np.where(~seg)[0]
            if len(gap):
                mid = x0 + gap[0]
                xs = [(x0, mid - 1), (x0 + mid + 0, x1)]
            else:
                mid = (x0 + x1) // 2
                xs = [(x0, mid), (mid + 1, x1)]
        if len(xs) >= 2:
            foot["L"] = list(xs[0])
            foot["R"] = list(xs[-1])

    # 每行左右腿区间
    leg_rows = {}
    for y in range(top, bottom + 1):
        rs = [r for r in runs(op[y]) if r[1] - r[0] >= 2]
        if len(rs) >= 2:
            leg_rows[y] = rs

    leg_y = sorted(leg_rows)
    # 连续腿段（取最后一段：脚掌所在）
    blocks, cur = [], [leg_y[0]]
    for y in leg_y[1:]:
        if y == cur[-1] + 1:
            cur.append(y)
        else:
            blocks.append(cur)
            cur = [y]
    blocks.append(cur)
    legs = blocks[-1]

    row_center = {}
    row_gap = {}
    for y in legs:
        rs = leg_rows[y]
        left = [r for r in rs if (r[0] + r[1]) / 2 < w / 2]
        right = [r for r in rs if (r[0] + r[1]) / 2 >= w / 2]
        if left and right:
            row_center[y] = ((left[-1][0] + left[-1][1]) / 2, (right[0][0] + right[0][1]) / 2)
            row_gap[y] = right[0][0] - left[-1][1] - 1

    res = {"frame": os.path.basename(path), "size": [w, h],
           "top": top, "bottom": bottom, "height": bottom - top + 1,
           "foot": foot, "legRows": [legs[0], legs[-1]], "rowGap": row_gap}

    # 两腿间距：取膝关节到踝之间各行的最小值与最大值
    if row_gap:
        ks = sorted(row_gap)
        mid = ks[len(ks) * 5 // 10:]
        res["gapMin"] = int(min(row_gap[y] for y in mid))
        res["gapMax"] = int(max(row_gap[y] for y in mid))
    # 两脚中心距（两腿中心线之间的水平距离；鞋与腿同宽同 x，故等价于鞋中心距）
    if row_center:
        y0 = min(row_center)
        res["footCenterDist"] = round(row_center[y0][1] - row_center[y0][0], 1)

    # 鞋宽 vs 腿宽（「脚往里收」的直接证据：鞋比腿窄多少）
    widths = {}
    for side, xr in foot.items():
        ys = np.where(sock[:, xr[0]:xr[1] + 1].any(1))[0]
        if not len(ys):
            continue
        y_leg = int(ys.min()) - 1
        rl = [r for r in runs(op[y_leg]) if r[1] - r[0] >= 2]
        rl = [r for r in rl if (r[0] + r[1]) / 2 < w / 2] if side == "L" else \
             [r for r in rl if (r[0] + r[1]) / 2 >= w / 2]
        rb = [r for r in runs(op[bottom]) if r[1] - r[0] >= 2]
        rb = [r for r in rb if (r[0] + r[1]) / 2 < w / 2] if side == "L" else \
             [r for r in rb if (r[0] + r[1]) / 2 >= w / 2]
        if rl and rb:
            lw = rl[-1][1] - rl[-1][0] + 1
            sw = rb[-1][1] - rb[-1][0] + 1
            widths[side] = {"legW": lw, "shoeW": sw, "narrowing": lw - sw}
    if widths:
        res["widths"] = widths

    # 脚尖朝向：鞋中心 vs **紧贴鞋上方那一行** 的同侧腿中心
    # （早先版本取"腿顶下方第 3 行"作参照，抬脚帧会因鞋整体上移而误报）
    if foot and row_center:
        lean = {}
        for side, xr in foot.items():
            ys = np.where(sock[:, xr[0]:xr[1] + 1].any(1))[0]
            if not len(ys):
                continue
            y_top = int(ys.min())
            y_ref = y_top - 1
            while y_ref in range(top, bottom + 1) and y_ref not in row_center:
                y_ref -= 1
            if y_ref not in row_center:
                continue
            fx = (xr[0] + xr[1]) / 2
            cx = row_center[y_ref][0 if side == "L" else 1]
            lean[side] = round(fx - cx, 2)
        res["toeLean"] = lean
        res["toeLeanRefRow"] = "紧贴鞋上方一行"

    # 共线：髋(row_center 首行) → 踝(row_center 末行) 各中心对直线拟合的最大残差
    for i, side in enumerate(("L", "R")):
        ys = np.array(sorted(row_center))
        cs = np.array([row_center[y][i] for y in ys])
        if len(ys) >= 4:
            k, b = np.polyfit(ys, cs, 1)
            resid = np.abs(cs - (k * ys + b))
            res.setdefault("collinear", {})[side] = {
                "slopePxPerRow": round(float(k), 3),
                "maxResidual": round(float(resid.max()), 2),
                "meanResidual": round(float(resid.mean()), 2),
                "kneeRow": int(ys[int(len(ys) * 0.55)]),
                "kneeCenter": round(float(cs[int(len(ys) * 0.55)]), 2),
                "hipCenter": round(float(cs[0]), 2),
                "ankleCenter": round(float(cs[-1]), 2),
            }
    res["rowCenter"] = {int(y): [round(v[0], 1), round(v[1], 1)] for y, v in row_center.items()}
    return res


def main():
    d = sys.argv[1]
    tag = "before"
    if "--tag" in sys.argv:
        tag = sys.argv[sys.argv.index("--tag") + 1]
    out = {}
    for n in FRAMES:
        p = os.path.join(d, "pink_player_%s.png" % n)
        out[n] = measure(p)
    dst = os.path.join("Art", "Baseline", "player_down_v1")
    os.makedirs(dst, exist_ok=True)
    fp = os.path.join(dst, "measure_%s.json" % tag)
    with open(fp, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)

    print("%-8s %-9s %-11s %-11s %-9s %-8s %-11s %s" % (
        "frame", "高/脚底", "左脚x", "右脚x", "内缘min/max", "中心距", "脚尖偏L/R", "鞋窄于腿 L/R 共线残差L/R"))
    for n in FRAMES:
        r = out[n]
        f = r.get("foot", {})
        lf = "%d-%d" % tuple(f["L"]) if "L" in f else "-"
        rf = "%d-%d" % tuple(f["R"]) if "R" in f else "-"
        tl = r.get("toeLean", {})
        cl = r.get("collinear", {})
        wd = r.get("widths", {})
        print("%-8s %2d/%2d    %-9s %-11s %3d/%-8d %-7.1f  %+5.1f/%+5.1f  %d/%d   %.1f/%.1f" % (
            n, r["height"], r["bottom"], lf, rf,
            r.get("gapMin", -1), r.get("gapMax", -1), r.get("footCenterDist", -1),
            tl.get("L", 0), tl.get("R", 0),
            wd.get("L", {}).get("narrowing", -1), wd.get("R", {}).get("narrowing", -1),
            cl.get("L", {}).get("maxResidual", 0), cl.get("R", {}).get("maxResidual", 0)))
    print("->", fp)


if __name__ == "__main__":
    main()
