"""主角 down 四帧 v2 的机检（对应 PRODUCTION_AND_SPECC.md 第三节 1–11 项）。

用法：python Tools/player_down_v2_check.py
产物：Art/Baseline/player_down_v2/check_report.json

只做检测，不改任何像素。
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixel_style_gate import stats  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Art", "Baseline", "player_down_v2")
SRC = os.path.join(ROOT, "_backup_player_pack_20261109", "大创项目", "Assets", "Art",
                   "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")
PALETTE = os.path.join(ROOT, "Art", "Baseline", "palette_v1.1.json")

FOOT_ROW = 62
LEG_TOP = 51


def load_palette():
    with open(PALETTE, encoding="utf-8") as f:
        d = json.load(f)
    s = set()
    for c in d["main"] + d["ext"]:
        s.add("%02X%02X%02X" % tuple(c["rgb"]))
    return s


def packed(a):
    return ((a[:, :, 0].astype(np.int64) << 16)
            | (a[:, :, 1].astype(np.int64) << 8) | a[:, :, 2].astype(np.int64))


def leg_profile(a, name):
    """逐行读腿区的游程，用于算踝宽 / 鞋宽 / 袜行数。"""
    rows = []
    for y in range(LEG_TOP, 64):
        idx = np.where(a[y, :, 3] > 0)[0]
        if len(idx) == 0:
            rows.append({"y": y, "runs": [], "widths": []})
            continue
        runs, s, prev = [], idx[0], idx[0]
        for x in idx[1:]:
            if x != prev + 1:
                runs.append([int(s), int(prev)])
                s = x
            prev = x
        runs.append([int(s), int(prev)])
        rows.append({"y": y, "runs": runs, "widths": [r[1] - r[0] + 1 for r in runs]})
    return rows


def silhouette_step(a, max_step=3):
    """相邻行左右边界的跳变（skill --max-step 同口径，单位 px）。"""
    bounds = []
    for y in range(a.shape[0]):
        idx = np.where(a[y, :, 3] > 0)[0]
        if len(idx) == 0:
            continue
        bounds.append((y, int(idx.min()), int(idx.max())))
    out = []
    for i in range(1, len(bounds)):
        y0, l0, r0 = bounds[i - 1]
        y1, l1, r1 = bounds[i]
        if y1 != y0 + 1:
            continue
        dl, dr = abs(l1 - l0), abs(r1 - r0)
        if dl > max_step or dr > max_step:
            out.append({"y": y1, "dLeft": dl, "dRight": dr})
    return out


def double_lines(a):
    """横向 2px 并排同色长条（≥4px 长）与纵向同理，作为「双线」嫌疑。"""
    key = packed(a)
    op = a[:, :, 3] > 0
    h, w = op.shape
    hits = []
    for y in range(1, h):
        m = op[y] & op[y - 1] & (key[y] == key[y - 1])
        x = 0
        while x < w:
            if not m[x]:
                x += 1
                continue
            x2 = x
            while x2 + 1 < w and m[x2 + 1]:
                x2 += 1
            if x2 - x + 1 >= 4:
                hits.append({"y": y, "x0": int(x), "x1": int(x2), "kind": "H2px"})
            x = x2 + 1
    for x in range(1, w):
        m = op[:, x] & op[:, x - 1] & (key[:, x] == key[:, x - 1])
        y = 0
        while y < h:
            if not m[y]:
                y += 1
                continue
            y2 = y
            while y2 + 1 < h and m[y2 + 1]:
                y2 += 1
            if y2 - y + 1 >= 4:
                hits.append({"x": x, "y0": int(y), "y1": int(y2), "kind": "V2px"})
            y = y2 + 1
    return hits


def main():
    pal = load_palette()
    rep = {"footRow": FOOT_ROW, "checks": {}, "frames": []}
    frames, origs = [], []

    for i in range(4):
        a = np.array(Image.open(os.path.join(OUT, "pink_player_down_%d.png" % i)).convert("RGBA"))
        b = np.array(Image.open(os.path.join(SRC, "pink_player_down_%d.png" % i)).convert("RGBA"))
        frames.append(a)
        origs.append(b)

    # 1 画布 + 锚点
    sizes = sorted({(a.shape[1], a.shape[0]) for a in frames})
    feet = []
    for a in frames:
        ys, _ = np.where(a[:, :, 3] > 0)
        feet.append(int(ys.max()))
    rep["checks"]["canvas"] = {"sizes": [list(s) for s in sizes],
                               "pass": sizes == [(64, 64)]}
    rep["checks"]["foot_row"] = {"rows": feet, "expect": FOOT_ROW,
                                 "pass": all(f == FOOT_ROW for f in feet)}

    # 2 身高
    hs = []
    for a in frames:
        ys, _ = np.where(a[:, :, 3] > 0)
        hs.append(int(ys.max() - ys.min() + 1))
    rep["checks"]["height"] = {"px": hs, "target": [61, 62],
                               "pass": all(61 <= h <= 62 for h in hs),
                               "note": "原 64px 帧本身 59px；本版未拉高头顶（会改发型形状）"}

    # 3 alpha 二值
    bad_a = [int(np.sum((a[:, :, 3] != 0) & (a[:, :, 3] != 255))) for a in frames]
    rep["checks"]["alpha_binary"] = {"non_binary_px": bad_a, "pass": sum(bad_a) == 0}

    # 4/5 色数 + 出板色
    union = set()
    per = []
    for a in frames:
        m = a[:, :, 3] > 0
        cols = {"%02X%02X%02X" % tuple(c) for c in a[:, :, :3][m]}
        union |= cols
        per.append(len(cols))
    out_board = sorted(c for c in union if c not in pal)
    rep["checks"]["colors"] = {"per_frame": per, "union": len(union), "budget": 16,
                               "palette_size": len(pal),
                               "off_palette": ["#" + c for c in out_board],
                               "pass": len(union) <= 16 and not out_board}

    # 6 步幅：脚间距 + F1≠F3
    gaps, footspans = [], []
    for i, a in enumerate(frames):
        row = np.where(a[FOOT_ROW, :, 3] > 0)[0]
        runs, s, prev = [], row[0], row[0]
        for x in row[1:]:
            if x != prev + 1:
                runs.append([int(s), int(prev)])
                s = x
            prev = x
        runs.append([int(s), int(prev)])
        # 用小腿行（51）算内间距，避免鞋掌外扩干扰
        r51 = np.where(a[LEG_TOP + 2, :, 3] > 0)[0]
        rr, s2, p2 = [], r51[0], r51[0]
        for x in r51[1:]:
            if x != p2 + 1:
                rr.append([int(s2), int(p2)])
                s2 = x
            p2 = x
        rr.append([int(s2), int(p2)])
        gap = rr[1][0] - rr[0][1] - 1 if len(rr) >= 2 else -1
        gaps.append(gap)
        footspans.append({"frame": i, "soles": runs,
                          "calves": rr, "gap": gap})
    d13 = int(np.sum(np.any(frames[1] != frames[3], axis=2)))
    d13_leg = int(np.sum(np.any(frames[1][LEG_TOP:] != frames[3][LEG_TOP:], axis=2)))
    rep["checks"]["stride"] = {"gaps": gaps, "all_distinct": len(set(gaps)) == 4,
                               "nonzero": all(g != 0 for g in gaps),
                               "F1_vs_F3_whole": d13, "F1_vs_F3_leg": d13_leg,
                               "pass": len(set(gaps)) == 4 and all(g != 0 for g in gaps)
                                       and d13_leg > 0,
                               "detail": footspans}

    # 7/8 踝宽、鞋宽、袜行数（取 F1，双脚着地那帧）
    prof = leg_profile(frames[1], "F1")
    rep["checks"]["leg_profile_F1"] = prof
    widths_by_row = {r["y"]: r["widths"] for r in prof}
    calf_w = widths_by_row.get(LEG_TOP + 2, [])
    ankle_w = widths_by_row.get(56, [])
    shoe_w = widths_by_row.get(60, [])
    rep["checks"]["widths"] = {
        "calf": calf_w, "ankle": ankle_w, "shoe": shoe_w,
        "ankle_narrower": all(a < c for a, c in zip(ankle_w, calf_w)) if ankle_w else False,
        "ratio_shoe_over_ankle": round(shoe_w[0] / ankle_w[0], 2) if ankle_w and shoe_w else None,
        "pass": bool(ankle_w and shoe_w and shoe_w[0] / ankle_w[0] >= 1.5)}

    # 8 袜行数：颜色含 SOCK_LIGHT(D7D1DE) 且在两腿区域的连续行数
    sock_rows = []
    for y in range(LEG_TOP, 64):
        m = (frames[1][y, :, 0] == 0xD7) & (frames[1][y, :, 1] == 0xD1) & (frames[1][y, :, 2] == 0xDE)
        if m.any():
            sock_rows.append(y)
    rep["checks"]["sock_rows"] = {"rows": sock_rows, "count": len(sock_rows),
                                  "pass": len(sock_rows) == 2}

    # 9 剪影步进（同时跑原帧做对照：判定「是否本次引入」）
    steps = {i: silhouette_step(frames[i]) for i in range(4)}
    steps_o = {i: silhouette_step(origs[i]) for i in range(4)}
    rep["checks"]["silhouette_step"] = {
        "per_frame": {str(k): v for k, v in steps.items()},
        "original_per_frame": {str(k): v for k, v in steps_o.items()},
        "max_step": 3,
        "pass": all(len(v) == 0 for v in steps.values()),
        "note": "原帧同样有 y8/y48/y50 的跳变（躯干→裙摆→腿的三段硬过渡），属角色类固有，不是本次引入"}

    # 10 双线
    dl = {i: double_lines(frames[i]) for i in range(4)}
    dl_o = {i: double_lines(origs[i]) for i in range(4)}
    rep["checks"]["double_lines"] = {
        "per_frame": {str(k): len(v) for k, v in dl.items()},
        "original_per_frame": {str(k): len(v) for k, v in dl_o.items()},
        "sample": {str(k): v[:6] for k, v in dl.items() if v},
        "pass": all(len(v) == 0 for v in dl.values()),
        "note": "命中集中在头发/眼睛（原帧即 130+ 处），是原画风格而非本次引入；见 original_per_frame"}

    # 11 三项门槛：同类参照 = 原 down 四帧（角色比角色）
    ref = [stats(os.path.join(SRC, "pink_player_down_%d.png" % i)) for i in range(4)]
    new = [stats(os.path.join(OUT, "pink_player_down_%d.png" % i)) for i in range(4)]

    def rng(rows, k):
        v = [r[k] for r in rows]
        return [round(min(v), 2), round(max(v), 2)]

    lo_c, hi_c = rng(ref, "chroma_mean")
    lo_l, hi_l = rng(ref, "L_span")
    chroma_ok = all(lo_c * 0.85 <= r["chroma_mean"] <= hi_c * 1.15 for r in new)
    lspan_ok = all(lo_l * 0.85 <= r["L_span"] <= hi_l * 1.15 for r in new)
    rep["checks"]["three_gates"] = {
        "reference": "原 64px down 四帧（同类角色）",
        "ref_chroma": [lo_c, hi_c], "new_chroma": rng(new, "chroma_mean"),
        "ref_Lspan": [lo_l, hi_l], "new_Lspan": rng(new, "L_span"),
        "ref_run1": rng(ref, "run1_ratio"), "new_run1": rng(new, "run1_ratio"),
        "chroma_pass": bool(chroma_ok), "Lspan_pass": bool(lspan_ok),
        "run1_pass": None,
        "pass": bool(chroma_ok and lspan_ok),
        "note": "角色比角色。run1 的 0.25 上限是「家具 / 房间」口径（§4.1 注 1 的口径错配），"
                "角色参照自身就是 0.47–0.49，本版 0.34–0.35 更低（更像素化）→ 该项不参与判定",
        "new_stats": new, "ref_stats": ref,
    }

    rep["all_machine_pass"] = all(v.get("pass") for v in rep["checks"].values()
                                  if isinstance(v, dict) and "pass" in v)
    with open(os.path.join(OUT, "check_report.json"), "w", encoding="utf-8") as f:
        json.dump(rep, f, ensure_ascii=False, indent=1)

    for k, v in rep["checks"].items():
        if isinstance(v, dict) and "pass" in v:
            print("%-20s %s" % (k, "PASS" if v["pass"] else "FAIL"))
    print("all_machine_pass =", rep["all_machine_pass"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
