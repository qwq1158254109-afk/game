"""接缝检查（Docs/PixelAssetPipeline_v1.md §1.4 的机械化实现，S1–S5）。

触发：任何**分部位绘制**的资产 —— 躯干 / 四肢、柜体 / 柜门、靠背 / 坐垫、
椅面 / 椅腿、房间壳的地板 / 墙带 / 踢脚线。「上半身复制 + 腿区重画」也属此类。

判据（阈值取自 §1.4，不在此处改）：

  S1 共享骨线声明    每个接缝必须写出依附的骨线（bone）与两侧部件名（parts ≥2）；
                     缺任一条 → FAIL。用 --seams 简写时无法声明，只报 WARN。
  S2 接缝无透明断裂  接缝两侧同一位置不能同时 alpha=0，断裂长度必须 = 0
  S3 两侧都有过渡色  接缝上行 / 下行不透明像素的投影重叠率 ≥ 0.80
  S4 同一接缝一条描边 接缝 ±1 行内出现深色描边（连续段长度 ≥2）的行 / 列数 ≤ 1，
                     2 条 = 双线 FAIL（「条」按行/列计，同一行被把手断开仍算一条）
  S5 骨线上不跳变    两侧宽度差 ≤ 2 px，且中心偏移 ≤ 1 px（不许一侧整体平移）
  S6 人眼：8× 下看不出「两截拼起来」 → 脚本**永不代填**，恒输出「待用户判定」

本脚本只测量、不生成像素（§1.1 红线）。

用法：

  # 快速检查（S1 记 WARN，正式验收前需补声明）
  python Tools/seam_check.py Art/Baseline/player_down_v2/pink_player_down_0.png \\
      --seams "h:50:0:63" --json Art/Baseline/_seam_down0.json

  # 一次查多条接缝（分号分隔）
  python Tools/seam_check.py <png> --seams "h:50:0:63;v:31:0:63"

  # 正式验收（S1 参与判定）
  python Tools/seam_check.py --spec Art/Baseline/seams_down.json --json out.json

seams 简写：`轴:接缝坐标:起:止[;...]`
  h = 水平接缝，k 为行号，起止为 x 范围
  v = 竖直接缝，k 为列号，起止为 y 范围
  坐标一律 **1× 像素**；8× 导出图会先按整数倍还原（输出里给出 scale）。
  **起止必须是该部件对接缝的实际跨度**：角色髋线要按左腿 / 右腿各声明一条，
  不要把两腿之间的天然空档一起框进去，否则 S3 会把正常的两腿读成断裂。

spec JSON：

  {"asset": "Art/Baseline/player_down_v2/pink_player_down_0.png",
   "seams": [{"axis": "h", "k": 50, "x0": 0, "x1": 63,
              "bone": "hip", "parts": ["torso", "legs"]}]}

退出码：有 FAIL 为 1，只有 WARN 为 0（与 skill check_sprite.py 一致）。
"""

import argparse
import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

INK_COLORS = ("#1C0F1B", "#342216")   # 22 色板里仅有的两个深色描边色
S3_MIN = 0.80          # S3 重叠率下限
S4_MAX_LINES = 1       # S4 允许的描边条数，2 = 双线
S5_WIDTH_MAX = 2       # S5 宽度差上限（px）
S5_SHIFT_MAX = 1.0     # S5 中心偏移上限（px）


def hex_rgb(hx):
    hx = hx.lstrip("#")
    return tuple(int(hx[i:i + 2], 16) for i in (0, 2, 4))


def detect_scale(arr, max_scale=16):
    """整数倍放大图先还原到 1×——接缝坐标按 1× 像素给。"""
    h, w = arr.shape[:2]
    for s in range(min(max_scale, h, w), 1, -1):
        if h % s or w % s:
            continue
        blocks = arr.reshape(h // s, s, w // s, s, 4)
        if np.all(blocks == blocks[:, :1, :, :1, :]):
            return s, blocks[:, 0, :, 0, :]
    return 1, arr


def ink_mask(a):
    """深色描边像素（#1C0F1B / #342216），透明像素不算。"""
    op = a[:, :, 3] > 0
    m = np.zeros(op.shape, dtype=bool)
    for hx in INK_COLORS:
        r, g, b = hex_rgb(hx)
        m |= (a[:, :, 0] == r) & (a[:, :, 1] == g) & (a[:, :, 2] == b)
    return m & op


def runs(mask_row, min_len=2):
    """一维布尔数组里的连续 True 段 [(start, length), ...]，只留长度 ≥ min_len。"""
    out = []
    n = len(mask_row)
    i = 0
    while i < n:
        if not mask_row[i]:
            i += 1
            continue
        j = i
        while j + 1 < n and mask_row[j + 1]:
            j += 1
        if j - i + 1 >= min_len:
            out.append((i, j - i + 1))
        i = j + 1
    return out


def extent(row):
    """不透明像素的 (起, 止, 宽度)；中间断开时取最外两像素之间，不连续处归 S2 管。"""
    idx = np.where(row)[0]
    if len(idx) == 0:
        return None
    return int(idx[0]), int(idx[-1]), int(idx[-1] - idx[0] + 1)


def v_extent(ink, y, x):
    """(y, x) 处沿纵向的连续描边厚度——用来区分「横线」与「竖直边框」。"""
    h = ink.shape[0]
    y0 = y
    while y0 - 1 >= 0 and ink[y0 - 1, x]:
        y0 -= 1
    y1 = y
    while y1 + 1 < h and ink[y1 + 1, x]:
        y1 += 1
    return y1 - y0 + 1


def ink_h_lines(ink, y, x0, x1):
    """接缝行内的横向描边段 [(start, len), ...]。

    只留真正横着走的段：横向长度必须大于该段中点的纵向厚度。
    否则 2px 宽的竖直边框在每一行都会形成长度 2 的横向游程，被误判成一条横线。
    """
    out = []
    for s, l in runs(ink[y, x0:x1 + 1], min_len=2):
        if l > v_extent(ink, y, x0 + s + l // 2):
            out.append((s, l))
    return out


def check_seam(op, ink, seam):
    """op / ink 已按接缝方向转置（横接缝直接用原图，竖接缝先转置）。"""
    k, x0, x1 = int(seam["k"]), int(seam["x0"]), int(seam["x1"])
    a = op[k - 1, x0:x1 + 1]
    b = op[k + 1, x0:x1 + 1]
    n = x1 - x0 + 1

    gap_positions = [int(i) for i in np.where(~a & ~b)[0]]
    inter = int((a & b).sum())
    union = int((a | b).sum())
    ea, eb = extent(a), extent(b)
    width_a = ea[2] if ea else 0
    width_b = eb[2] if eb else 0
    center_a = (ea[0] + ea[1]) / 2 if ea else None
    center_b = (eb[0] + eb[1]) / 2 if eb else None
    min_w = min(width_a, width_b)

    ink_lines, ink_runs, ink_detail = 0, 0, []
    for row_i in (k - 1, k, k + 1):
        rr = ink_h_lines(ink, row_i, x0, x1)
        if rr:
            ink_lines += 1
            ink_runs += len(rr)
            ink_detail.append({"row": int(row_i),
                               "runs": [{"start": int(s), "len": int(l)} for s, l in rr]})

    s1_missing = []
    if seam.get("_declared"):
        if not str(seam.get("bone") or "").strip():
            s1_missing.append("bone")
        parts = [p for p in (seam.get("parts") or []) if str(p).strip()]
        if len(parts) < 2:
            s1_missing.append("parts(需≥2)")

    s1_state = ("not_declared" if not seam.get("_declared")
                else ("pass" if not s1_missing else "fail"))

    width_ok = ea is not None and eb is not None and abs(width_a - width_b) <= S5_WIDTH_MAX
    shift = (abs(center_a - center_b)
             if center_a is not None and center_b is not None else None)
    s5_ok = width_ok and shift is not None and shift <= S5_SHIFT_MAX

    return {
        "seam": {"axis": seam["axis"], "k": k, "from": x0, "to": x1,
                 "bone": seam.get("bone"), "parts": seam.get("parts")},
        "s1": {"state": s1_state, "missing": s1_missing,
               "pass": s1_state != "fail"},
        "s2": {"gap": len(gap_positions), "bar": 0,
               "positions": gap_positions[:20], "pass": len(gap_positions) == 0},
        "s3": {"overlap": round(inter / n, 4), "bar": S3_MIN,
               "iou_diag": round(inter / union, 4) if union else 0.0,
               "overlap_min_diag": round(inter / min_w, 4) if min_w else 0.0,
               "pass": (inter / n) >= S3_MIN},
        "s4": {"ink_lines": ink_lines, "ink_runs": ink_runs, "bar": S4_MAX_LINES,
               "detail": ink_detail, "pass": ink_lines <= S4_MAX_LINES},
        "s5": {"width_a": width_a, "width_b": width_b, "width_diff": abs(width_a - width_b),
               "center_a": center_a, "center_b": center_b, "center_shift": shift,
               "bar_width": S5_WIDTH_MAX, "bar_shift": S5_SHIFT_MAX, "pass": s5_ok},
    }


def parse_seams(text):
    seams = []
    for i, tok in enumerate([t.strip() for t in text.split(";") if t.strip()]):
        parts = tok.split(":")
        if len(parts) != 4:
            raise SystemExit("--seams 第 %d 段格式应为 轴:k:起:止，实际 %r" % (i + 1, tok))
        axis = parts[0].strip().lower()
        if axis not in ("h", "v"):
            raise SystemExit("--seams 第 %d 段轴只能是 h 或 v，实际 %r" % (i + 1, parts[0]))
        try:
            k, a, b = (int(v) for v in parts[1:])
        except ValueError:
            raise SystemExit("--seams 第 %d 段坐标必须是整数，实际 %r" % (i + 1, tok))
        seams.append({"axis": axis, "k": k, "x0": a, "x1": b})
    if not seams:
        raise SystemExit("--seams 为空")
    return seams


def validate(png, seams, shape):
    h, w = shape
    for s in seams:
        axis, k, a, b = s["axis"], int(s["k"]), int(s["x0"]), int(s["x1"])
        dim = h if axis == "h" else w
        cross = w if axis == "h" else h
        if not 1 <= k <= dim - 2:
            raise SystemExit("接缝 %s k=%d 越界：%s 方向需 1..%d（要能取到 k-1 与 k+1）"
                             % (axis, k, axis, dim - 2))
        if not 0 <= a <= b <= cross - 1:
            raise SystemExit("接缝 %s k=%d 区间 %d..%d 越界：%s 方向长度 %d"
                             % (axis, k, a, b, axis, cross))


def fmt_seam_head(seam_json):
    j = seam_json["seam"]
    rng = "x=%d..%d" % (j["from"], j["to"]) if j["axis"] == "h" \
        else "y=%d..%d" % (j["from"], j["to"])
    return "SEAM %s k=%d %s bone=%s parts=%s" % (
        j["axis"], j["k"], rng, j["bone"] or "-",
        "/".join(j["parts"]) if j["parts"] else "-")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("png", nargs="?", default="", help="待检 1× PNG（--spec 里带 asset 时可省略）")
    ap.add_argument("--seams", default="", help="简写：轴:k:起:止[;...]，轴取 h/v")
    ap.add_argument("--spec", default="", help="规格 JSON（含 bone / parts，S1 参与判定）")
    ap.add_argument("--json", default="", help="报告输出路径")
    args = ap.parse_args()

    if args.spec:
        with open(args.spec, "r", encoding="utf-8") as f:
            spec = json.load(f)
        png = args.png or spec.get("asset", "")
        seams = spec.get("seams") or []
        if not seams:
            raise SystemExit("--spec 里没有 seams")
        for s in seams:
            s["_declared"] = True
    else:
        png = args.png
        seams = parse_seams(args.seams)

    if not png:
        ap.print_help()
        return 2
    if not os.path.exists(png):
        raise SystemExit("找不到文件：%s" % png)

    arr = np.array(Image.open(png).convert("RGBA"))
    scale, base = detect_scale(arr)
    shape = base.shape[:2]
    validate(png, seams, shape)

    op = base[:, :, 3] > 0
    ink = ink_mask(base)

    rows, any_fail, any_warn = [], False, False
    for s in seams:
        if s["axis"] == "v":
            # 竖直接缝：转置后按横接缝同一套逻辑算（k 变列号，区间变 y 范围）
            r = check_seam(op.T, ink.T, s)
            r["seam"]["axis"] = "v"
        else:
            r = check_seam(op, ink, s)
        checks = [r["s2"], r["s3"], r["s4"], r["s5"]]
        r["pass"] = r["s1"]["pass"] and all(c["pass"] for c in checks)
        if not r["pass"] or r["s1"]["state"] == "fail":
            any_fail = True
        if r["s1"]["state"] == "not_declared":
            any_warn = True
        rows.append(r)

    print("FILE %s" % png)
    print("SIZE %dx%d (scale %d)" % (shape[1], shape[0], scale))
    print()
    for r in rows:
        print(fmt_seam_head(r))
        s1 = r["s1"]
        s1_txt = ("%s / %s" % (r["seam"]["bone"], ",".join(r["seam"]["parts"]))
                  if s1["state"] == "pass" else
                  ("未声明（--seams 简写）" if s1["state"] == "not_declared"
                   else "缺 " + ",".join(s1["missing"])))
        print("  S1 骨线声明        %-34s %s" % (
            s1_txt, "PASS" if s1["state"] == "pass" else
            ("WARN" if s1["state"] == "not_declared" else "FAIL")))
        print("  S2 无透明断裂      gap=%d（bar=0）%s %s" % (
            r["s2"]["gap"], "" if r["s2"]["gap"] == 0 else " @" + str(r["s2"]["positions"]),
            "PASS" if r["s2"]["pass"] else "FAIL"))
        print("  S3 重叠率          %.4f（bar≥%.2f，比例基=区间长度；诊断 iou=%.3f min=%.3f） %s" % (
            r["s3"]["overlap"], r["s3"]["bar"], r["s3"]["iou_diag"],
            r["s3"]["overlap_min_diag"], "PASS" if r["s3"]["pass"] else "FAIL"))
        if not r["s3"]["pass"] and r["s3"]["overlap_min_diag"] >= S3_MIN:
            print("       ↳ 提示：按较窄一侧算已达 %.3f，区间内可能有天然空档（如两腿之间）；"
                  "角色髋线请按左 / 右腿各声明一条接缝" % r["s3"]["overlap_min_diag"])
        print("  S4 描边条数        lines=%d runs=%d（bar≤%d） %s" % (
            r["s4"]["ink_lines"], r["s4"]["ink_runs"], r["s4"]["bar"],
            "PASS" if r["s4"]["pass"] else "FAIL"))
        sh = r["s5"]["center_shift"]
        print("  S5 宽度/中心       w=%d/%d Δw=%d（≤%d） shift=%s（≤%.1f） %s" % (
            r["s5"]["width_a"], r["s5"]["width_b"], r["s5"]["width_diff"],
            r["s5"]["bar_width"], "None" if sh is None else "%.1f" % sh,
            r["s5"]["bar_shift"], "PASS" if r["s5"]["pass"] else "FAIL"))
        print("  S6 人眼            8× 下看不出「两截拼起来」             待用户判定")
        print()

    result = "FAIL" if any_fail else ("WARN" if any_warn else "PASS")
    print("RESULT %s（%d 条接缝，%d 条 FAIL）" % (
        result, len(rows), sum(1 for r in rows if not r["pass"])))
    if any_warn:
        print("WARN S1 未声明：正式验收必须用 --spec 写出骨线与部件名，否则不许开工（§1.4）")
    print("S6 人眼项脚本不代填：8× 并排 + 1:1 同屏看过才算验收（§5.1）")

    if args.json:
        report = {"asset": png, "scale": scale, "size": [shape[1], shape[0]],
                  "seams": rows, "result": result,
                  "s6": "待用户判定",
                  "bars": {"s3_overlap": S3_MIN, "s4_ink_lines": S4_MAX_LINES,
                           "s5_width": S5_WIDTH_MAX, "s5_shift": S5_SHIFT_MAX},
                  "ink_colors": list(INK_COLORS)}
        d = os.path.dirname(os.path.abspath(args.json))
        if d and not os.path.isdir(d):
            os.makedirs(d, exist_ok=True)
        with open(args.json, "w", encoding="utf-8") as f:
            json.dump(report, f, ensure_ascii=False, indent=1)
        print("-> %s" % args.json)

    return 1 if any_fail else 0


if __name__ == "__main__":
    sys.exit(main())
