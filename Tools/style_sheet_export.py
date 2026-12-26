"""style sheet 的交付图导出：1x 拼版、8x 带标签拼版、与 room_living 同屏对照。

本脚本只做拼图 / 放大 / 合成，不产生任何素材像素。像素全部来自
Art/Baseline/style_sheet_v1/style_sheet_v1.png（Aseprite 手画导出）。

产物：
  Art/Baseline/style_sheet_v1/style_sheet_v1_montage_1x.png   1x 拼版（画格线 + 图例）
  Art/Baseline/style_sheet_v1/style_sheet_v1_montage_8x.png   8x 拼版（每格带标签与色值）
  Art/Baseline/style_sheet_v1/style_sheet_v1_in_room.png      1:1 贴进 room_living 的局部对照
  Art/Baseline/style_sheet_v1/style_sheet_v1_spec.json        六格的定档参数（供文档引用）

用法：python Tools/style_sheet_export.py
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Art", "Baseline", "style_sheet_v1")
SHEET = os.path.join(OUT, "style_sheet_v1.png")
ROOM = os.path.join(ROOT, "Assets", "Art", "Pixel", "Generated", "HomeRooms",
                    "room_living.png")

CELL = 32
# (col, row, key, 中文名, 色值表, 描边, 抖动, 光源)
CELLS = [
    (0, 0, "sphere", "球（球体三档）",
     ["#FFE5B8", "#C8A47E", "#9A6235", "#1C0F1B"], "1px #1C0F1B",
     "不用（用三档色阶过渡）", "左上"),
    (1, 0, "crate", "木箱（硬质方体+透视）",
     ["#FFE5B8", "#6D3E24", "#342216", "#E2B24C", "#1C0F1B"], "1px #1C0F1B",
     "不用", "左上（顶面最亮、右侧面最暗）"),
    (2, 0, "cloth", "布料褶皱（软体转折）",
     ["#FFE5B8", "#C8A47E", "#9A6235"], "1px #1C0F1B",
     "不用（用竖向 1px 明暗交替表现褶皱）", "左上"),
    (0, 1, "grass", "草簇（细密有机形）",
     ["#4F8061", "#342216"], "无（草叶仅 2px 宽，加描边会吞掉形体）",
     "不用", "上"),
    (1, 1, "floor", "地板（大面积平面+接缝）",
     ["#9A6235", "#6D3E24"], "接缝 #6D3E24 · 1px", "不用（横平竖直，不允许随机木纹点）", "整体均匀"),
    (2, 1, "hand", "手（最难的小型有机形）",
     ["#FAE0E1", "#F9B1C3", "#D37FA0", "#1C0F1B"], "1px #1C0F1B",
     "不用", "左上"),
]

FONT_CANDIDATES = ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf")


def font(size):
    for p in FONT_CANDIDATES:
        if os.path.exists(p):
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def montage(scale):
    a = np.array(Image.open(SHEET).convert("RGBA"))
    w, h = a.shape[1], a.shape[0]
    f = font(12 if scale == 1 else 15)
    fs = font(10 if scale == 1 else 13)
    row_h = 26 if scale == 1 else 34
    W = max(w * scale + 8, 660)
    H = h * scale + 10 + row_h * len(CELLS) + 6
    canvas = Image.new("RGB", (W, H), (250, 250, 250))
    big = Image.fromarray(a, "RGBA").resize((w * scale, h * scale), Image.NEAREST)
    bg = Image.new("RGBA", big.size, (250, 250, 250, 255))
    canvas.paste(Image.alpha_composite(bg, big).convert("RGB"), (4, 4))
    d = ImageDraw.Draw(canvas)

    # 画格线（沿 32px 分界）
    for cx in range(1, 3):
        d.line([(4 + cx * CELL * scale, 4), (4 + cx * CELL * scale, 4 + h * scale)],
               fill=(205, 205, 205))
    d.line([(4, 4 + h * scale // 2), (4 + w * scale, 4 + h * scale // 2)], fill=(205, 205, 205))

    # 图例集中放在图下方，一行一格，避免 3 列并排时文本互相压叠
    y = 4 + h * scale + 8
    for _col, _row, _k, name, cols, outline, dither, light in CELLS:
        sx = 6
        for c in cols:
            rgb = tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))
            d.rectangle([sx, y + 2, sx + 11, y + 13], fill=rgb)
            d.rectangle([sx, y + 2, sx + 11, y + 13], outline=(120, 120, 120))
            sx += 13
        d.text((6, y + 16 if scale == 1 else y + 17), name, fill=(20, 20, 20), font=f)
        d.text((sx + 6, y + 3), "描边 %s ｜ 抖动 %s ｜ 光 %s" % (outline, dither, light),
               fill=(90, 90, 90), font=fs)
        y += row_h
    return canvas



def in_room():
    room = Image.open(ROOM).convert("RGBA")
    sheet = Image.open(SHEET).convert("RGBA")
    canvas = np.array(room).copy()
    H, W = canvas.shape[:2]
    # 放到客厅地板中段（可走区 y 96..960），1:1 落位
    px, py = 620, 760
    s = np.array(sheet)
    sh, sw = s.shape[:2]
    assert px + sw <= W and py + sh <= H
    dst = canvas[py:py + sh, px:px + sw]
    al = s[:, :, 3:4].astype(np.float32) / 255.0
    dst[:, :, :3] = (s[:, :, :3].astype(np.float32) * al
                     + dst[:, :, :3].astype(np.float32) * (1 - al)).astype(np.uint8)
    dst[:, :, 3] = 255
    canvas[py:py + sh, px:px + sw] = dst

    # 局部对照：sheet 周围 1:1 裁一块，再 2x 放大便于观看
    m = 90
    box = (max(0, px - m), max(0, py - m), min(W, px + sw + m), min(H, py + sh + m))
    crop = Image.fromarray(canvas[box[1]:box[3], box[0]:box[2]])
    return crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST), box


def main():
    spec = {"sheet": os.path.relpath(SHEET, ROOT).replace("\\", "/"),
            "canvas": [96, 64], "cell": [CELL, CELL], "cells": []}
    for col, row, key, name, cols, outline, dither, light in CELLS:
        spec["cells"].append({"key": key, "name": name, "origin": [col * CELL, row * CELL],
                              "size": [CELL, CELL], "colors": cols, "outline": outline,
                              "dither": dither, "light": light})

    p1 = os.path.join(OUT, "style_sheet_v1_montage_1x.png")
    montage(1).save(p1)
    p8 = os.path.join(OUT, "style_sheet_v1_montage_8x.png")
    montage(8).save(p8)
    crop, box = in_room()
    p3 = os.path.join(OUT, "style_sheet_v1_in_room.png")
    crop.save(p3)
    spec["outputs"] = [os.path.relpath(p, ROOT).replace("\\", "/") for p in (p1, p8, p3)]
    spec["in_room"] = {"paste_xy": [620, 760], "crop_box": list(box), "zoom": 2}
    with open(os.path.join(OUT, "style_sheet_v1_spec.json"), "w", encoding="utf-8") as f:
        json.dump(spec, f, ensure_ascii=False, indent=1)
    for p in spec["outputs"]:
        print("->", p)
    print("-> Art/Baseline/style_sheet_v1/style_sheet_v1_spec.json")


if __name__ == "__main__":
    main()
