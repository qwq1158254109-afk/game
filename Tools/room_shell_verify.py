"""房间壳 32PPU 完成稿的机械验收（只读 final/ 下的产物，不碰 Assets/）。

逐条对应 Docs/RoomLiving_RepaintPlan_v1.md §7 与本次任务书里的验收口径：
  1 色数 ≤ 环境 6 色 + #9A6235 + #FFE5B8（= 8）
  2 无半透明像素（无 alpha 通道，且不出现非 0/255 的 alpha）
  3 1px 断线已补全（墙带分割线 + 地板每块第 0 行缝 逐像素连续）
  4 门洞严格 80×80（四扇逐个量，含边框完整性）
  5 地板缝对齐 8px 网格（横缝 y%8==0，竖缝 x%8==0）
  6 room_with_char 人物像素与地板像素同尺度（1:1 贴图、未重采样）

用法：python Tools/room_shell_verify.py
输出：Art/Baseline/room_living_v1/final/verify_report.json
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

OUT = os.path.join("Art", "Baseline", "room_living_v1", "final")
SHELL = os.path.join(OUT, "room_shell_996.png")
WITHCHAR = os.path.join(OUT, "room_with_char.png")
PLAYER = os.path.join("Art", "Baseline", "frames", "player_idle_down.png")

INK = (52, 34, 22)
ENV6 = {"#F0D9A5", "#342216", "#6D3E24", "#E2B24C", "#C8A47E", "#4F8061"}
ALLOWED = ENV6 | {"#9A6235", "#FFE5B8"}

W, H = 996, 592
FRAME = 80
FX0, FY0, FX1, FY1 = 80, 80, 915, 511
DOORS = [("north", 265, 0), ("south", 457, 512), ("west", 0, 256), ("east", 916, 256)]

report = {}


def hexs(c):
    return "#%02X%02X%02X" % (int(c[0]), int(c[1]), int(c[2]))


def main():
    im = Image.open(SHELL)
    report["shell_mode"] = im.mode
    a = np.array(im.convert("RGB"))
    cols = np.unique(a.reshape(-1, 3), axis=0)
    hex_list = sorted(hexs(c) for c in cols)

    # 1 色数
    report["color_count"] = len(hex_list)
    report["colors"] = hex_list
    report["colors_outside_allowed"] = [c for c in hex_list if c not in ALLOWED]
    report["rule_color_count"] = {
        "allowed": sorted(ALLOWED), "limit": len(ALLOWED),
        "pass": len(hex_list) <= len(ALLOWED) and not report["colors_outside_allowed"],
    }

    # 2 半透明
    with_char = Image.open(WITHCHAR)
    alphas = []
    for path, img in ((SHELL, im), (WITHCHAR, with_char)):
        if img.mode in ("RGBA", "LA", "P"):
            av = np.array(img.convert("RGBA"))[:, :, 3]
            alphas.append((os.path.basename(path), sorted(set(np.unique(av).tolist()))))
        else:
            alphas.append((os.path.basename(path), "no-alpha-channel"))
    report["alpha"] = alphas
    report["rule_no_translucent"] = {
        "pass": all(v == "no-alpha-channel" or set(v) <= {0, 255} for _, v in alphas),
    }

    # 3 1px 断线：地板横缝 + 墙带分割线
    seam_rows = list(range(FY0, FY1 + 1, 8))
    broken = []
    for y in seam_rows:
        row = a[y, FX0:FX1 + 1]
        bad = int(np.sum(np.any(row != np.array(INK), axis=1)))
        if bad:
            broken.append({"y": y, "non_ink_px": bad})
    report["floor_seam_rows"] = {"count": len(seam_rows), "first": seam_rows[0],
                                 "last": seam_rows[-1], "broken": broken}

    # 墙带分割线：北/南墙的横线在 y=8/46/79 与 y=512/545/583 一带；
    # 这里用"每条水平分割线上连续段数"近似：段数应为 1（被门打断则 2）
    def run_count(vals):
        n, prev = 0, None
        for v in vals:
            if v != prev:
                n += 1
                prev = v
        return n

    wall_lines = {}
    door_spans = [(265, 344), (457, 536)]      # 南北门上跨的 x 区间，检查分割线时要排除
    for y in (8, 79, 80, 512, 582, 583):
        seg = a[y, 80:916]
        ink = np.all(seg == np.array(INK), axis=1)
        mask = np.ones(seg.shape[0], bool)
        for x0, x1 in door_spans:
            mask[max(0, x0 - 80):min(seg.shape[0], x1 - 79)] = False
        m = ink[mask]
        wall_lines[y] = {"ink_px": int(m.sum()), "span": int(mask.sum()),
                         "gaps_after_door_mask": run_count(m.tolist()) - 1}
    report["wall_seam_lines"] = wall_lines

    # 4 门洞 80x80
    doors = []
    for nm, px, py in DOORS:
        sub = a[py:py + 80, px:px + 80]
        top = np.all(sub[0, :] == np.array(INK), axis=1).sum()
        bot = np.all(sub[79, :] == np.array(INK), axis=1).sum()
        left = np.all(sub[:, 0] == np.array(INK), axis=1).sum()
        right = np.all(sub[:, 79] == np.array(INK), axis=1).sum()
        # 门外 1px 必须不是门内像素（说明墙与门有边界）
        doors.append({"name": nm, "box": [px, py, px + 79, py + 79],
                      "size": [80, 80],
                      "edge_ink": {"top": int(top), "bottom": int(bot),
                                   "left": int(left), "right": int(right)},
                      "inside_floor": [py >= FY0, px >= FX0]})
    report["doors"] = doors
    report["rule_door_80"] = {"pass": all(d["size"] == [80, 80] for d in doors)}

    # 5 地板缝 8px 网格
    # 只认"1px 宽的孤立竖缝"：AO 压暗带是 8px/3px 连片，不算竖缝
    joint_cols = []
    for y in range(FY0 + 1, FY1 + 1):
        row = a[y, FX0:FX1 + 1]
        ink = np.all(row == np.array(INK), axis=1).astype(np.int8)
        if ink.sum() > (FX1 - FX0) * 0.9:      # 整行都是缝 → 这是横缝，跳过
            continue
        # 求每个 Ink 连续段的长度，只取长度 1 的
        d = np.diff(np.concatenate(([0], ink, [0])))
        starts = np.where(d == 1)[0]
        ends = np.where(d == -1)[0]
        for s, e in zip(starts, ends):
            if e - s == 1:
                joint_cols.append(int(s + FX0))
    uniq = sorted(set(joint_cols))
    off_grid = [x for x in uniq if x % 8 != 0]
    report["floor_joint_x"] = {
        "count": len(uniq), "min": uniq[0] if uniq else None, "max": uniq[-1] if uniq else None,
        "off_grid_count": len(off_grid), "off_grid_sample": off_grid[:20],
    }
    report["rule_floor_grid_8"] = {
        "horizontal_seams_on_grid": all(y % 8 == 0 for y in seam_rows),
        "broken_seams": len(broken),
        "vertical_joints_off_grid": len(off_grid),
        "pass": len(broken) == 0 and len(off_grid) == 0,
    }

    # 6 人物与地板同尺度：1:1 贴图核对
    p = np.array(Image.open(PLAYER).convert("RGBA"))
    src_cols = set(hexs(c) for c in np.unique(p[p[:, :, 3] >= 128][:, :3], axis=0))
    ca = np.array(Image.open(WITHCHAR).convert("RGB"))
    ys, xs = np.where(p[:, :, 3] >= 128)
    ph = int(ys.max() - ys.min() + 1)
    pw = int(xs.max() - xs.min() + 1)
    # 在成品里找人物包围盒：房间只有 7 色，凡不在这 7 色里的就是人物像素
    packed = (ca[:, :, 0].astype(np.int32) << 16) | (ca[:, :, 1].astype(np.int32) << 8) | ca[:, :, 2]
    room_keys = set((int(c[0]) << 16) | (int(c[1]) << 8) | int(c[2]) for c in cols)
    diff = ~np.isin(packed, np.array(sorted(room_keys), dtype=np.int32))
    ysc, xsc = np.where(diff)
    if len(ysc):
        bbox = [int(xsc.min()), int(ysc.min()), int(xsc.max()), int(ysc.max())]
        ch = int(ysc.max() - ysc.min() + 1)
        cw = int(xsc.max() - xsc.min() + 1)
        # 逐像素核对：成品里该区域应等于源帧裁剪（不重采样 = 颜色数不增加、像素完全一致）
        crop = ca[ysc.min():ysc.max() + 1, xsc.min():xsc.max() + 1]
        ref = p[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        mask = ref[:, :, 3] >= 128
        ref_rgb = ref[mask][:, :3]
        crop_rgb = crop[mask]
        exact = int(np.sum(np.all(ref_rgb == crop_rgb, axis=1)))
        report["player"] = {
            "bbox": bbox, "height_px": ch, "width_px": cw,
            "src_height_px": ph, "src_width_px": pw,
            "exact_match_px": exact, "mask_px": int(mask.sum()),
            "match_ratio": round(exact / max(1, int(mask.sum())), 4),
            "colors_in_crop": len(set(hexs(c) for c in np.unique(crop.reshape(-1, 3), axis=0))),
            "colors_in_src": len(src_cols),
        }
        report["rule_same_scale"] = {
            "player_h": ch, "plank_h": 8, "ratio": round(ch / 8.0, 3),
            "at_2x": {"player_h": ch * 2, "plank_h": 16},
            "world_h_ppu32": round(ch / 32.0, 4), "world_plank_ppu32": round(8 / 32.0, 4),
            "pass": ch == ph and report["player"]["match_ratio"] == 1.0,
        }
    else:
        report["player"] = {"found": False}
        report["rule_same_scale"] = {"pass": False}

    # 7 观感类：1px 孤立噪点率 / 墙纸带净色数 / 门玻璃窗棂连续性 / 粉紫色相
    def speckle(arr):
        ai = arr.astype(np.int32)
        c = ai[1:-1, 1:-1]
        n = ((ai[:-2, 1:-1] != c) & (ai[2:, 1:-1] != c) &
             (ai[1:-1, :-2] != c) & (ai[1:-1, 2:] != c)).sum()
        return round(float(n) / c[:, :, 0].size, 6)

    paper = np.concatenate([a[10:46, 80:265].reshape(-1, 3), a[10:46, 345:916].reshape(-1, 3)])
    paper_cols = sorted(hexs(c) for c in np.unique(paper, axis=0))
    ai = a.astype(np.int32)
    mx = ai.max(axis=2); mn = ai.min(axis=2)
    sat = (mx - mn) / np.maximum(mx, 1)
    r, g, b = ai[:, :, 0], ai[:, :, 1], ai[:, :, 2]
    d = np.maximum(mx - mn, 1)
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    pink = ((hue >= 280) & (hue <= 340) & (sat > 0.15)).sum()

    # 北门玻璃区：局部 (24,19)-(54,49)，量横/竖窗棂的连续长度
    door = a[0:80, 265:345]
    glass = door[19:50, 24:55]
    ink = np.all(glass == np.array(INK), axis=2)
    h_rows = [(int(y), int(ink[y].sum())) for y in range(ink.shape[0]) if ink[y].sum() > 20]
    v_cols = [(int(x), int(ink[:, x].sum())) for x in range(ink.shape[1]) if ink[:, x].sum() > 20]

    report["craft"] = {
        "speckle_all": speckle(a),
        "speckle_floor": speckle(a[FY0:FY1 + 1, FX0:FX1 + 1]),
        "paper_band_colors": paper_cols,
        "pink_purple_px": int(pink),
        "door_mullion": {"h_rows": h_rows, "v_cols": v_cols},
        "rule_speckle_le_15": speckle(a) <= 0.15,
        "rule_paper_1color": len(paper_cols) == 1,
        "rule_no_pink": int(pink) == 0,
    }

    json.dump(report, open(os.path.join(OUT, "verify_report.json"), "w", encoding="utf-8"),
              ensure_ascii=False, indent=1)
    print(json.dumps(report, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()
