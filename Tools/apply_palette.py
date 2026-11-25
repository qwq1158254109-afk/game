"""把指定图量化到实测色板，并去掉抗锯齿过渡边。

**只写暂存目录**（默认 Docs/ArtStyleRefactor-20261030/），任何情况下都不会覆盖
Assets/ 下的源图；如果 --out 落在 Assets/ 内会直接拒绝执行。

做了三件事：
  1. alpha 二值化：α<128 → 0，α≥128 → 255（去掉半透明过渡边）；
  2. 色彩量化：每个实心像素取色板里欧氏距离最近的色（主色 16 + 扩展色 ≤6）；
  3. 输出对照图：左原图、右量化图，整数倍最近邻放大，便于逐像素比对。

用法：
    # 单张/多张，出对照图（推荐先这样试）
    python Tools/apply_palette.py --files "Assets/Art/Pixel/Generated/HomeRooms/room_living.png" --crop 620,300,520,390 --zoom 2
    python Tools/apply_palette.py --files "Assets/Resources/StudentGrowth/Art/Portraits/char_arcade_owner.png,Assets/Art/Pixel/Icons/Items/icon_item_warm_tea.png"
    # 整目录批处理（只写暂存目录）
    python Tools/apply_palette.py --dir Assets/Art/Pixel/Generated/HomeRooms
"""

import argparse
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

STAGING = os.path.join("Docs", "ArtStyleRefactor-20261030")
PALETTE_DEFAULT = os.path.join(STAGING, "palette.json")
ALPHA_CUT = 128


def load_palette(path):
    data = json.load(open(path, encoding="utf-8"))
    entries = [(tuple(c["rgb"]), c) for c in data["main"]] + [(tuple(c["rgb"]), c) for c in data["ext"]]
    rgb = np.array([e[0] for e in entries], dtype=np.int32)
    return rgb, entries


def quantize(img, pal_rgb):
    """α 二值化 + 最近邻取色板色。返回 (新图, 统计)。"""
    a = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = a[:, :, 3]
    semi_before = int(((alpha > 0) & (alpha < 255)).sum())
    new_alpha = np.where(alpha >= ALPHA_CUT, 255, 0).astype(np.uint8)
    out = np.zeros_like(a)
    out[:, :, 3] = new_alpha
    opaque = new_alpha == 255
    if opaque.any():
        rgb = a[:, :, :3][opaque].astype(np.int32)          # N×3
        # 逐像素最近色：分块避免 1.9M×22 的临时数组爆内存。
        # 注意必须用 int32 —— int16 下 255² 会溢出，最近色会算错（本轮实测踩过）。
        idx = np.empty(len(rgb), dtype=np.int16)
        step = 100000
        for s in range(0, len(rgb), step):
            chunk = rgb[s:s + step]                                  # n×3
            d = ((chunk[:, None, :] - pal_rgb[None, :, :].astype(np.int32)) ** 2).sum(-1)  # n×K
            idx[s:s + step] = np.argmin(d, axis=1)
        out[:, :, :3][opaque] = pal_rgb[idx]
    before_colors = int(len(np.unique((a[:, :, 0][opaque].astype(np.int32) << 16)
                                      | (a[:, :, 1][opaque].astype(np.int32) << 8)
                                      | a[:, :, 2][opaque]))) if opaque.any() else 0
    after_colors = int(len(np.unique((out[:, :, 0][opaque].astype(np.int32) << 16)
                                     | (out[:, :, 1][opaque].astype(np.int32) << 8)
                                     | out[:, :, 2][opaque]))) if opaque.any() else 0
    return Image.fromarray(out, "RGBA"), {
        "semi_px_before": semi_before,
        "colors_before": before_colors,
        "colors_after": after_colors,
        "opaque_px": int(opaque.sum()),
    }


def font(size):
    for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


def make_compare(original, quant, out_path, label, zoom=2):
    w, h = original.size
    label_h = 34
    gap = 12
    canvas = Image.new("RGB", (w * zoom * 2 + gap * 3, h * zoom + label_h + gap), (250, 247, 240))
    left = original.resize((w * zoom, h * zoom), Image.NEAREST)
    right = quant.resize((w * zoom, h * zoom), Image.NEAREST)
    canvas.paste(left, (gap, label_h), left)
    canvas.paste(right, (gap * 2 + w * zoom, label_h), right)
    d = ImageDraw.Draw(canvas)
    f = font(16)
    d.text((gap, 8), label + "  ·  左：原图    右：量化到 16+6 色板（α 已二值化）", fill=(52, 34, 22), font=f)
    canvas.save(out_path)
    return out_path


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    ap = argparse.ArgumentParser(description="色板量化（只写暂存目录）")
    ap.add_argument("--files", default="", help="逗号分隔的源图路径")
    ap.add_argument("--dir", default="", help="整个目录批处理")
    ap.add_argument("--palette", default=PALETTE_DEFAULT)
    ap.add_argument("--out", default=STAGING)
    ap.add_argument("--crop", default="", help="x,y,w,h —— 只截这一块做对照")
    ap.add_argument("--zoom", type=int, default=0, help="对照图放大倍数（0=自动）")
    ap.add_argument("--no-compare", action="store_true", help="不出对照图，只落量化图")
    args = ap.parse_args()

    out_abs = os.path.abspath(args.out)
    if os.sep + "Assets" + os.sep in out_abs + os.sep:
        print("拒绝执行：--out 落在 Assets/ 内（本工具只允许写暂存目录）")
        return 2

    pal_rgb, _entries = load_palette(args.palette)
    print("色板：%s（主色+扩展色共 %d 色）" % (args.palette, len(pal_rgb)))

    targets = []
    if args.files:
        targets += [f.strip() for f in args.files.split(",") if f.strip()]
    if args.dir:
        for dp, _dn, fn in os.walk(args.dir):
            for f in fn:
                if f.lower().endswith(".png"):
                    targets.append(os.path.join(dp, f))
    if not targets:
        print("没有输入：用 --files 或 --dir 指定")
        return 2

    quant_dir = os.path.join(args.out, "quantized")
    compare_dir = os.path.join(args.out, "compare")
    os.makedirs(quant_dir, exist_ok=True)
    if not args.no_compare:
        os.makedirs(compare_dir, exist_ok=True)

    crop = [int(v) for v in args.crop.split(",")] if args.crop else None
    rows = []
    for src in targets:
        img = Image.open(src).convert("RGBA")
        base = img
        if crop:
            x, y, w, h = crop
            base = img.crop((x, y, x + w, y + h))
        quant, st = quantize(base, pal_rgb)
        rel = os.path.basename(src)
        dst = os.path.join(quant_dir, os.path.splitext(rel)[0] + ".png")
        quant.save(dst)
        if not args.no_compare:
            zoom = args.zoom or max(1, min(8, 700 // max(base.size)))
            make_compare(base, quant, os.path.join(compare_dir, os.path.splitext(rel)[0] + "_compare.png"),
                         "%s（%d×%d，放大 %d×）" % (rel, base.size[0], base.size[1], zoom), zoom)
        rows.append({"file": src, "size": list(base.size), "out": dst,
                     "colors_before": st["colors_before"], "colors_after": st["colors_after"],
                     "semi_px_before": st["semi_px_before"],
                     "reduction_pct": round(100.0 * (1 - st["colors_after"] / max(1, st["colors_before"])), 1)})
        print("  %-52s %4d×%-4d 色数 %6d → %2d  半透明边 %d px" % (
            os.path.basename(src), base.size[0], base.size[1],
            st["colors_before"], st["colors_after"], st["semi_px_before"]))

    with open(os.path.join(args.out, "apply_palette_result.json"), "w", encoding="utf-8") as fh:
        json.dump({"palette": args.palette, "items": rows}, fh, ensure_ascii=False, indent=1)
    print("\n输出目录：%s" % os.path.abspath(args.out))
    if not args.no_compare:
        print("对照图：%s" % os.path.abspath(compare_dir))
    return 0


if __name__ == "__main__":
    sys.exit(main())
