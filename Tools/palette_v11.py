"""生成色板 v1.1 产物（只写 Art/Baseline/，绝不触碰 Assets/）。

v1.1 相对 v1 的唯一改动：
  `#9A6235` 从「扩展色 · 高光（1 px 上限）」提升为「主色 · 环境」，
  允许用作**大面积地板基色**与**木制家具受光面**。

依据：room_living.png 地板实测中位色 #A5693D，在 v1 的 6 个环境色里最近色是
#6D3E24（ΔE 21.10，掉两档明度）；含 #9A6235 时 ΔE 3.52。

用法：python Tools/palette_v11.py
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join("Art", "Baseline")
TARGET_PPU = 32
TARGET_H = 61

# 主色 17（v1 的 16 色 + 提升进来的 #9A6235，插在木料中色之后）
MAIN = [
    ("#1C0F1B", "外描边 / 鞋底最深", "角色"),
    ("#39353E", "次级描边 / 白衬衫阴影", "角色"),
    ("#3A1738", "头发最深阴影", "角色"),
    ("#5A3455", "头发暗部 / 裙暗部", "角色"),
    ("#855378", "头发中间调 / 布料阴影", "角色"),
    ("#D37FA0", "裙子主色 / 头发亮部", "角色"),
    ("#F9B1C3", "头发亮面 / 亮粉", "角色"),
    ("#FAE0E1", "肤色", "角色"),
    ("#FFFEFF", "衬衫白 / 眼白", "角色"),
    ("#B33843", "袜子 / 鞋 / 发饰红", "角色"),
    ("#F0D9A5", "纸——UI 面板底 / 纸张主色", "环境"),
    ("#342216", "墨——文字 / 深木描边 / 地板缝", "环境"),
    ("#6D3E24", "木中——木料中色 / 墙裙 / 地板暗条", "环境"),
    ("#9A6235", "木亮——地板基色 / 木制家具受光面（v1.1 提升，可大面积）", "环境"),
    ("#E2B24C", "铜金——描边 / 把手 / 强调", "环境"),
    ("#C8A47E", "暖棕——墙纸面 / 地板亮条的替代", "环境"),
    ("#4F8061", "成功绿 / 植物", "环境"),
]

# 扩展色 5（v1 的 6 个里移出 #9A6235）
EXT = [
    ("#4A148C", "外描边深紫：仅 1px 外轮廓，不得用于内部", "描边"),
    ("#FFE5B8", "纸面受光边 / 发顶高光，单帧 ≤8 px", "高光"),
    ("#D7D1DE", "眼白与衬衫受光，单帧 ≤8 px", "高光"),
    ("#A0453E", "警示红：仅警告图标与负面数值", "警示"),
    ("#9E8CA4", "灰紫：仅“疲惫/低落”表情的眼部阴影，≤10 px", "表情"),
]

CHANGES = [
    {"hex": "#9A6235", "from": "扩展色 21 / 高光 / 1 px 上限", "to": "主色 14 / 环境 / 可大面积",
     "reason": "地板实测中位色 #A5693D 最近 6 色为 #6D3E24，ΔE 21.10（掉两档）；含本色时 ΔE 3.52",
     "liftedLimit": "取消「1 px 宽」上限；允许作为地板基色与木制家具受光面的大面积填充",
     "keptLimit": "仍不得用于角色皮肤/布料/头发；仍不得作为 UI 文字色；仍不替代 #C8A47E 的墙面暖棕定位"},
]


def to_rgb(h):
    h = h.lstrip("#")
    return [int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)]


def font(size):
    for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf"):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


SHORT = ["描边 / 最深", "冷灰 / 衬衫阴影", "头发最深", "头发暗部", "头发中调 / 布料",
         "裙子主色 / 发亮部", "头发亮面", "肤色", "衬衫白 / 眼白", "袜 / 鞋 / 发饰红",
         "纸 · UI 面板", "墨 · 文字 / 深木", "木中 · 墙裙", "木亮 · 地板基色 ★", "铜金 · 强调",
         "暖棕 · 墙纸面", "成功绿 · 植物"]
SHORT_EXT = ["外描边（仅 1px 轮廓）", "纸面 / 发顶高光（≤8px）", "眼白 / 衬衫受光（≤8px）",
             "警示红（仅警告）", "疲惫表情眼部阴影"]


def build_swatch(path):
    cell, col_w, gap = 64, 178, 18
    cols = 4
    rows_main = (len(MAIN) + cols - 1) // cols
    rows_ext = (len(EXT) + cols - 1) // cols
    row_h = cell + 42
    title_h = 34
    W = cols * col_w + (cols + 1) * gap
    H = title_h + rows_main * row_h + title_h + rows_ext * row_h + 150
    canvas = Image.new("RGB", (W, H), (250, 247, 240))
    d = ImageDraw.Draw(canvas)
    f_t, f_hex, f_use, f_s = font(18), font(14), font(12), font(12)

    def wrap(x, y, w, text, fill, fnt):
        line, lines = "", []
        for ch in text:
            if d.textlength(line + ch, font=fnt) > w:
                lines.append(line)
                line = ch
            else:
                line += ch
        lines.append(line)
        for i, ln in enumerate(lines[:2]):
            d.text((x, y + i * 14), ln, fill=fill, font=fnt)

    d.text((gap, 8), "主色板 17 色（PALETTE v1.1 · 2026-11-09）", fill=(52, 34, 22), font=f_t)
    y = title_h
    for i, (hx, _u, _g) in enumerate(MAIN):
        r, c = divmod(i, cols)
        x = gap + c * (col_w + gap)
        yy = y + r * row_h
        d.rectangle([x, yy, x + cell - 1, yy + cell - 1], fill=tuple(to_rgb(hx)))
        d.rectangle([x - 1, yy - 1, x + cell, yy + cell], outline=(196, 186, 172))
        d.text((x, yy + cell + 3), hx, fill=(30, 22, 18), font=f_hex)
        wrap(x, yy + cell + 20, col_w - 4, SHORT[i], (90, 74, 60), f_use)
        if hx == "#9A6235":
            d.rectangle([x - 3, yy - 3, x + cell + 2, yy + cell + 2], outline=(200, 60, 40), width=3)

    y2 = y + rows_main * row_h + title_h
    d.text((gap, y2 - title_h + 6), "扩展色 5 个（v1.1 移出 #9A6235；其余用途不变）",
           fill=(122, 40, 36), font=f_t)
    for i, (hx, _u, kind) in enumerate(EXT):
        r, c = divmod(i, cols)
        x = gap + c * (col_w + gap)
        yy = y2 + r * row_h
        d.rectangle([x, yy, x + cell - 1, yy + cell - 1], fill=tuple(to_rgb(hx)))
        d.rectangle([x - 1, yy - 1, x + cell, yy + cell], outline=(196, 186, 172))
        d.text((x, yy + cell + 3), hx + " [" + kind + "]", fill=(100, 30, 26), font=f_hex)
        wrap(x, yy + cell + 20, col_w - 4, SHORT_EXT[i], (110, 70, 60), f_use)

    # 底部：木料三档 + 墙纸三档 明度阶梯（v1.1 的直接收益）
    yb = y2 + rows_ext * row_h + 8
    d.text((gap, yb), "v1.1 收益：木料已有三档（亮 / 中 / 暗）与纸面三档，可表达面与面的明度差",
           fill=(52, 34, 22), font=f_t)
    ramps = [("木料", ["#9A6235", "#6D3E24", "#342216"]),
             ("纸面", ["#FFE5B8", "#C8A47E", "#9A6235"]),
             ("金属", ["#FFE5B8", "#E2B24C", "#9A6235"])]
    rx = gap
    for name, cols_ in ramps:
        d.text((rx, yb + 30), name, fill=(52, 34, 22), font=f_s)
        for i, hx in enumerate(cols_):
            x = rx + i * 56
            d.rectangle([x, yb + 48, x + 50, yb + 98], fill=tuple(to_rgb(hx)))
            d.rectangle([x, yb + 48, x + 50, yb + 98], outline=(180, 170, 158))
            d.text((x, yb + 100), hx, fill=(70, 58, 48), font=f_s)
        rx += 3 * 56 + 40
    canvas.save(path)
    return canvas.size


def build_gpl(path):
    lines = ["GIMP Palette", "Name: StudentGrowth ArtBaseline v1.1", "Columns: 4", "#",
             "# 主色 17（v1.1：+ #9A6235 木亮，可大面积）"]
    for hx, use, _g in MAIN:
        r, g, b = to_rgb(hx)
        lines.append("%3d %3d %3d\t%s" % (r, g, b, "%02X%02X%02X %s" % (r, g, b, use)))
    lines.append("# 扩展色 5")
    for hx, use, kind in EXT:
        r, g, b = to_rgb(hx)
        lines.append("%3d %3d %3d\t%s" % (r, g, b, "%02X%02X%02X [%s] %s" % (r, g, b, kind, use)))
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")


def build_json(path):
    data = {
        "name": "StudentGrowth ArtBaseline v1.1",
        "date": "2026-11-09",
        "supersedes": "palette_v1.json",
        "colorSpace": "sRGB 直通，无 ICC/伽马转换",
        "main": [{"hex": hx, "rgb": to_rgb(hx), "use": use, "group": grp} for hx, use, grp in MAIN],
        "ext": [{"hex": hx, "rgb": to_rgb(hx), "use": use, "kind": kind} for hx, use, kind in EXT],
        "changes": CHANGES,
        "ppu": TARGET_PPU,
        "baseline": {"canvas": [64, 64], "height": TARGET_H, "footRow": 62,
                     "worldHeight": round(TARGET_H / TARGET_PPU, 4)},
    }
    json.dump(data, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


def build_cs(path):
    out = ["// StudentGrowth 美术基准色板 v1.1（2026-11-09）",
           "// 由 Tools/palette_v11.py 生成；色值为 sRGB 直通，未做任何色彩空间转换。",
           "// v1.1 变更：#9A6235 由「扩展色/1px 高光」提升为「主色/环境」，可作地板基色。",
           "// 规则：新资产只准取本表颜色；扩展色仅限注释里写明的唯一用途。",
           "public static class ArtPaletteV11",
           "{"]
    names = ["InkDeep", "LineGrey", "HairDeep", "HairDark", "HairMid", "PinkMid", "PinkLight",
             "Skin", "White", "Red", "Paper", "Ink", "WoodMid", "WoodLight", "Gold", "Floor", "Green"]
    out.append("    // ---- 主色 17（环境 7：纸/墨/木中/木亮/金/暖棕/绿）----")
    for (hx, use, _g), nm in zip(MAIN, names):
        out.append("    public const string %-13s = \"%s\"; // %s" % (nm, hx, use))
    out.append("    // ---- 扩展色 5（用途唯一，不得复用）----")
    enames = ["OutlinePurple", "PaperHighlight", "CoolHighlight", "WarningRed", "TiredGrey"]
    for (hx, use, kind), nm in zip(EXT, enames):
        out.append("    public const string %-14s = \"%s\"; // [%s] %s" % (nm, hx, kind, use))
    out.append("}")
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")


def main():
    os.makedirs(OUT, exist_ok=True)
    print("swatch", build_swatch(os.path.join(OUT, "palette_v1.1_swatch.png")))
    build_gpl(os.path.join(OUT, "palette_v1.1.gpl"))
    build_json(os.path.join(OUT, "palette_v1.1.json"))
    build_cs(os.path.join(OUT, "StudentGrowthPalette.v1.1.cs.txt"))
    print("主色 %d / 扩展色 %d / 合计 %d" % (len(MAIN), len(EXT), len(MAIN) + len(EXT)))
    print("PPU %d，身高 %d px = %.4f 世界单位" % (TARGET_PPU, TARGET_H, TARGET_H / TARGET_PPU))


if __name__ == "__main__":
    main()
