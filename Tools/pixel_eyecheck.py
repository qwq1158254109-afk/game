"""像素资产「人眼验收」对照图生成器（Docs/PixelAssetPipeline_v1.md 第二/四节的机械化实现）。

只做拼图与合成：不生成、不修改任何素材像素，最近邻整数放大，不做重采样。
素材本体必须由 Aseprite 手画导出。

两类产出（对应文档规定的固定规格）：

1. side_by_side   8× 并排对照 + 基线三线
   - 左面板 = 基线/旧版，右面板 = 新版；两者按「底边对齐」摆放（不是按包围盒顶部）
   - 三条参考线横向贯穿两面板：
       TOP   不透明包围盒最顶行
       MID   TOP 与 BASE 的中点
       BASE  不透明包围盒最底行（贴地点，必须与场景地面同高）
   - 可选 8px 网格，用来验证「尺寸是 8 的倍数」且形体落在模块格上

2. composite      1:1 同屏合成
   - 按世界坐标 (x, y) 粘贴到房间底图，DecorSpec 语义 = 底边中心
   - 逐像素 alpha 合成，粘贴后回读校验「每个不透明像素与源逐字节相同」

用法：
  python Tools/pixel_eyecheck.py side --old <a.png> --new <b.png> --out <out.png> [--scale 8] [--grid]
  python Tools/pixel_eyecheck.py composite --room <room.png> --out <out.png> \
      --put <name.png>@<x>,<y> [--put ...]

  # small_cabinet 的实际用法（客厅东墙两个实例）
  python Tools/pixel_eyecheck.py composite \
      --room Assets/Art/Pixel/Generated/HomeRooms/room_living.png \
      --out Art/Baseline/furniture_v1/small_cabinet_in_scene_1x.png \
      --put Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_small_cabinet.png@-12.405,3.2 \
      --put Art/Baseline/furniture_v1/small_cabinet.png@12.405,3.2
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# 画布中心 → 世界原点；PPU 64（房间底图 1991×1184 = 31.109×18.5 单位）
PPU = 64
CANVAS_W, CANVAS_H = 1991, 1184
CX, CY_BOTTOM = CANVAS_W / 2.0, CANVAS_H / 2.0

BG = (32, 32, 36)
LINE_TOP = (90, 200, 255)      # 顶线：青
LINE_MID = (255, 210, 90)      # 中线：黄
LINE_BASE = (255, 90, 120)     # 基线：粉红
GRID = (58, 58, 64)


def _load_rgba(path):
    return np.array(Image.open(path).convert("RGBA"))


def _bbox(a):
    ys, xs = np.where(a[:, :, 3] > 0)
    if len(ys) == 0:
        raise ValueError("全透明图，无法定基线")
    return int(ys.min()), int(ys.max()), int(xs.min()), int(xs.max())


def _panel(a, scale, bg=BG):
    """把 RGBA 素材合成到不透明背景上并整数放大。"""
    h, w = a.shape[:2]
    rgb = a[:, :, :3].astype(np.float32)
    al = a[:, :, 3:4].astype(np.float32) / 255.0
    out = (rgb * al + np.array(bg, np.float32) * (1 - al)).astype(np.uint8)
    im = Image.fromarray(out, "RGB")
    return im.resize((w * scale, h * scale), Image.NEAREST)


def _hlabel(draw, xy, text, fill, font=None):
    draw.text(xy, text, fill=fill)


def side_by_side(old_path, new_path, out_path, scale=8, grid=False, labels=None):
    """8× 并排对照 + 基线三线。两图按底边对齐。"""
    old = _load_rgba(old_path)
    new = _load_rgba(new_path)
    o_top, o_bot, o_l, o_r = _bbox(old)
    n_top, n_bot, n_l, n_r = _bbox(new)

    gap = 16 * scale // 4
    pad = 8 * scale
    label_h = 10 * scale
    pw = max(old.shape[1], new.shape[1]) * scale
    ph = max(old.shape[0], new.shape[0]) * scale
    W = pad * 2 + pw * 2 + gap
    H = pad * 2 + label_h + ph
    canvas = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(canvas)

    # 底边对齐：两图底边统一落在同一 y
    y_base = pad + label_h + ph

    def paste_panel(a, x0):
        im = _panel(a, scale)
        # 图自身底边行 = 图像最后一行（素材按画布导出，底边即画布底）
        y0 = y_base - im.height
        canvas.paste(im, (x0, y0))
        return x0, y0, im.width, im.height

    pa = paste_panel(old, pad)
    pb = paste_panel(new, pad + pw + gap)

    # 三条参考线：以「新版」的包围盒定义，旧版只画自己的顶/底做对照
    base_y = pa[1] + old.shape[0] * scale - 1
    top_new = pb[1] + n_top * scale
    base_new = base_y
    mid_new = (top_new + base_new) // 2
    top_old = pa[1] + o_top * scale
    base_old = pa[1] + o_bot * scale

    t = max(2, scale // 4)
    d.rectangle([0, top_new, W, top_new + t - 1], fill=LINE_TOP)
    d.rectangle([0, mid_new, W, mid_new + t - 1], fill=LINE_MID)
    d.rectangle([0, base_new, W, base_new + t - 1], fill=LINE_BASE)
    # 旧版的顶/底用虚线短标记（只在左面板范围内，且不与新版线重合时画）
    for yy, col in ((top_old, LINE_TOP), (base_old, LINE_BASE)):
        if abs(yy - top_new) <= t or abs(yy - base_new) <= t:
            continue
        x = pad
        while x < pad + pw:
            d.rectangle([x, yy, x + 4 * scale - 1, yy + t - 1], fill=col)
            x += 8 * scale

    if grid:
        for gx in range(pad, pad + pw * 2 + gap, 8 * scale):
            d.rectangle([gx, pad + label_h, gx, pad + label_h + ph], fill=GRID)
        for gy in range(pad + label_h, pad + label_h + ph, 8 * scale):
            d.rectangle([pad, gy, pad + pw * 2 + gap, gy], fill=GRID)

    lb = labels or (os.path.basename(old_path), os.path.basename(new_path))
    _hlabel(d, (pad, pad), lb[0], LINE_TOP)
    _hlabel(d, (pad + pw + gap, pad), lb[1], LINE_BASE)

    canvas.save(out_path)
    report = {
        "output": os.path.relpath(out_path, ROOT).replace("\\", "/"),
        "scale": scale,
        "old": {"file": os.path.basename(old_path), "size": list(old.shape[1::-1]),
                "top": o_top, "bottom": o_bot, "height": o_bot - o_top + 1},
        "new": {"file": os.path.basename(new_path), "size": list(new.shape[1::-1]),
                "top": n_top, "bottom": n_bot, "height": n_bot - n_top + 1},
        "lines_px_on_canvas": {"top": top_new, "mid": mid_new, "base": base_new},
        "align": "bottom",
        "note": "左=old 右=new；两图底边对齐，故画布高度差会体现在顶部留白，不是形体差异",
    }
    return report


def world_to_px(x, y, w, h):
    """DecorSpec(x, y) = 底边中心，PPU 64 → 素材左上角像素坐标。"""
    left = CX + x * PPU - w / 2.0
    top = CY_BOTTOM - y * PPU - h
    return int(round(left)), int(round(top))


def composite(room_path, puts, out_path, scale=1):
    room = Image.open(room_path).convert("RGBA")
    W, H = room.size
    canvas = np.array(room)
    items = []
    for spec in puts:
        path, xy = spec.rsplit("@", 1)
        x, y = [float(v) for v in xy.split(",")]
        src_img = Image.open(path).convert("RGBA")
        sw, sh = src_img.size
        px, py = world_to_px(x, y, sw, sh)
        assert 0 <= px and px + sw <= W and 0 <= py and py + sh <= H, (path, px, py)
        s = np.array(src_img)
        dst = canvas[py:py + sh, px:px + sw]
        al = s[:, :, 3:4].astype(np.float32) / 255.0
        dst[:, :, :3] = (s[:, :, :3].astype(np.float32) * al
                         + dst[:, :, :3].astype(np.float32) * (1 - al)).astype(np.uint8)
        dst[:, :, 3] = 255
        canvas[py:py + sh, px:px + sw] = dst
        items.append({"sprite": os.path.basename(path), "world": [x, y],
                      "px_xy": [px, py], "size": [sw, sh],
                      "worldUnits": [round(sw / PPU, 3), round(sh / PPU, 3)]})

    out = Image.fromarray(canvas)
    if scale != 1:
        out = out.resize((W * scale, H * scale), Image.NEAREST)
    out.save(out_path)

    # 1:1 回读校验：每个不透明像素必须与源逐字节相同
    back = np.array(Image.open(out_path))
    if scale != 1:
        back = back[::scale, ::scale]
    bad = 0
    for it in items:
        src = np.array(Image.open(
            [p for p in puts if os.path.basename(p.rsplit("@", 1)[0]) == it["sprite"]][0]
            .rsplit("@", 1)[0]).convert("RGBA"))
        px, py = it["px_xy"]
        sw, sh = it["size"]
        got = back[py:py + sh, px:px + sw]
        m = src[:, :, 3] == 255
        bad += int((got[:, :, :3][m] != src[:, :, :3][m]).any(axis=1).sum())
    return {"output": os.path.relpath(out_path, ROOT).replace("\\", "/"),
            "room": os.path.relpath(room_path, ROOT).replace("\\", "/"),
            "scale": scale, "items": items,
            "pasteMatch": "1.0 (0 mismatched px)" if bad == 0 else "%d mismatched px" % bad}


def main():
    argv = sys.argv[1:]
    if not argv:
        print(__doc__)
        return 2
    cmd = argv[0]

    def opt(name, default=None):
        if name in argv:
            return argv[argv.index(name) + 1]
        return default

    if cmd == "side":
        rep = side_by_side(opt("--old"), opt("--new"), opt("--out"),
                           scale=int(opt("--scale", 8)), grid="--grid" in argv)
        print(json.dumps(rep, ensure_ascii=False, indent=1))
        return 0

    if cmd == "composite":
        puts = [argv[i + 1] for i, a in enumerate(argv) if a == "--put"]
        rep = composite(opt("--room"), puts, opt("--out"), scale=int(opt("--scale", 1)))
        print("1:1 paste ->", rep["pasteMatch"])
        for it in rep["items"]:
            print("  %-34s world=%s px=%s %dx%d (%.2f×%.2f u)" % (
                it["sprite"], it["world"], it["px_xy"], it["size"][0], it["size"][1],
                it["worldUnits"][0], it["worldUnits"][1]))
        print("->", rep["output"])
        return 0 if rep["pasteMatch"].startswith("1.0") else 1

    print("unknown cmd:", cmd)
    return 2


if __name__ == "__main__":
    sys.exit(main())
