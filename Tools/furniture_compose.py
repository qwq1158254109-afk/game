"""把 furniture_v1 的 8 件家具按布局合成到现有 room_living.png 上，出同屏预览。

只做「拼图 / 比对」：不重采样、不缩放假具，逐像素 alpha 合成，1:1 落位。
家具本体由 Aseprite 绘制并导出，本脚本不参与任何像素创作。

用法：python Tools/furniture_compose.py
产物：Art/Baseline/furniture_v1/preview_in_room_living.png      （1x，原尺寸 1991×1184）
      Art/Baseline/furniture_v1/preview_in_room_living_2x.png   （整图 2x 最近邻，仅用于看）
      Art/Baseline/furniture_v1/compose_report.json
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FURN = os.path.join(ROOT, "Art", "Baseline", "furniture_v1")
ROOM = os.path.join(ROOT, "Assets", "Art", "Pixel", "Generated", "HomeRooms",
                    "room_living.png")
PALETTE = os.path.join(ROOT, "Art", "Baseline", "palette_v1.1.json")

# 接触阴影参数（Docs/PixelAssetPipeline_v1.md §12.5）
# 轨道 A：给定「脚位列 + 收窄比例 + 暗色档」，任何实现逐像素相同 → 允许脚本生成。
CS_BAR_H = 2          # 贴地暗带高度（px @ PPU64），地毯类取 1
CS_INSET = 0.12       # 左右各收窄 12%
# 两行两档，均取自 22 色板的地板族：#342216(墨) → #6D3E24(木中)
# 不做「向蓝紫偏 10–20°」：色板里没有冷暗色，硬造就出板（M3 判死）。
CS_RAMP = [(0x34, 0x22, 0x16), (0x6D, 0x3E, 0x24)]


# (name, 左上角 x, 左上角 y) —— 与房间可走区对齐，避开墙带(160px)与门洞(160px)
LAYOUT = [
    ("sofa_3seat",       780, 190),
    ("sofa_2seat",       190, 720),
    ("coffee_table_rect", 752, 700),
    ("coffee_table_side", 1224, 668),
    ("rug_large",        700, 640),
    ("rug_small",        1180, 618),
    ("bookshelf_tall",   1650, 250),
    ("bookshelf_narrow", 1700, 470),
]

# 地毯先贴（在下），其余物体后贴（在上）
Z_ORDER = {"rug_large": 0, "rug_small": 0, "coffee_table_rect": 1,
           "coffee_table_side": 1, "sofa_3seat": 2, "sofa_2seat": 2,
           "bookshelf_tall": 2, "bookshelf_narrow": 2}


def load_palette():
    with open(PALETTE, encoding="utf-8") as f:
        d = json.load(f)
    return [tuple(int(v) for v in c["rgb"]) for c in d["main"] + d["ext"]]


def shadow_color(floor_rgb, k):
    """按行取暗色档：第 1 行 #342216，第 2 行 #6D3E24；地板已很暗时只用最暗档。"""
    lum = 0.299 * floor_rgb[0] + 0.587 * floor_rgb[1] + 0.114 * floor_rgb[2]
    ramp = CS_RAMP if lum > 40 else CS_RAMP[:1]
    return ramp[min(k, len(ramp) - 1)]


def draw_contact_shadow(canvas, src, px, py, bar_h):
    """按逐列脚位在物体下方铺接触阴影；返回写入的像素数。

    轨道 A：脚位由 alpha 决定，收窄比例与暗色档是常量 → 逐像素可复现。
    """
    h, w = src.shape[:2]
    alpha = src[:, :, 3]
    inset = max(1, int(round(w * CS_INSET)))
    H, W = canvas.shape[:2]
    n = 0
    for x in range(inset, w - inset):
        col = np.where(alpha[:, x] > 0)[0]
        if len(col) == 0:
            continue
        yb = py + int(col.max())
        for k in range(bar_h):
            y = yb + 1 + k
            if not (0 <= y < H):
                continue
            canvas[y, px + x, :3] = shadow_color(canvas[y, px + x, :3], k)
            canvas[y, px + x, 3] = 255
            n += 1
    return n


def build_montage(before, after, items, out_path, margin=8, zoom=4):
    """每件家具一组「左=无阴影 / 右=有阴影」，4× 紧裁，逐行按自身高度排。"""
    font = ImageFont.load_default()
    gap = 12
    label_w = 150
    panels = []
    for it in items:
        name, (px, py), (sw, sh) = it["name"], it["xy"], it["size"]
        x0 = max(0, px - margin)
        x1 = min(before.shape[1], px + sw + margin)
        y0 = max(0, py - margin)
        y1 = min(before.shape[0], py + sh + margin + 4)   # 多留 4 行给阴影带
        b = Image.fromarray(before[y0:y1, x0:x1]).resize(
            ((x1 - x0) * zoom, (y1 - y0) * zoom), Image.NEAREST)
        a = Image.fromarray(after[y0:y1, x0:x1]).resize(
            ((x1 - x0) * zoom, (y1 - y0) * zoom), Image.NEAREST)
        panels.append((name, b, a))

    col_w = max(max(b.width, a.width) for _, b, a in panels)
    W = label_w + col_w * 2 + gap + 20
    H = 30 + sum(max(b.height, a.height) + 22 for _, b, a in panels)
    sheet = Image.new("RGB", (W, H), (32, 32, 36))
    d = ImageDraw.Draw(sheet)
    d.text((8, 8), "LEFT = no contact shadow   RIGHT = with contact shadow (4x)",
           fill=(220, 220, 230), font=font)
    y = 30
    for name, b, a in panels:
        d.text((8, y + max(b.height, a.height) // 2 - 4), name,
               fill=(255, 210, 90), font=font)
        sheet.paste(b, (label_w, y))
        sheet.paste(a, (label_w + col_w + gap, y))
        y += max(b.height, a.height) + 22
    sheet.save(out_path)


def main():
    room = Image.open(ROOM).convert("RGBA")
    W, H = room.size
    canvas = np.array(room)
    report = {"room": os.path.relpath(ROOM, ROOT).replace("\\", "/"),
              "roomSize": [W, H], "items": [], "pasteMatch": None}

    items = sorted(LAYOUT, key=lambda t: (Z_ORDER[t[0]], t[0]))
    for name, px, py in items:
        src = Image.open(os.path.join(FURN, name + ".png")).convert("RGBA")
        sw, sh = src.size
        assert px >= 0 and py >= 0 and px + sw <= W and py + sh <= H, (name, px, py)
        s = np.array(src)
        dst = canvas[py:py + sh, px:px + sw]
        a = (s[:, :, 3:4].astype(np.float32)) / 255.0
        dst[:, :, :3] = (s[:, :, :3].astype(np.float32) * a
                         + dst[:, :, :3].astype(np.float32) * (1 - a)).astype(np.uint8)
        dst[:, :, 3] = 255
        canvas[py:py + sh, px:px + sw] = dst
        report["items"].append({"name": name, "xy": [px, py], "size": [sw, sh],
                                "worldUnits": [round(sw / 64, 2), round(sh / 64, 2)]})

    out1 = os.path.join(FURN, "preview_in_room_living.png")
    Image.fromarray(canvas).save(out1)

    # 2x 整图最近邻（只为肉眼观察，不是交付资产）
    big = Image.fromarray(canvas).resize((W * 2, H * 2), Image.NEAREST)
    out2 = os.path.join(FURN, "preview_in_room_living_2x.png")
    big.save(out2)

    # 1:1 校验：把家具区域从成图里裁回来，每个不透明像素必须与源逐字节相同
    back = np.array(Image.open(out1))
    # 重叠区域后贴的会盖掉先贴的（茶几压在地毯上），只能比对「最终可见」的像素。
    owner = np.full((H, W), -1, np.int16)
    for idx, it in enumerate(report["items"]):
        name, (px, py), (sw, sh) = it["name"], it["xy"], it["size"]
        src = np.array(Image.open(os.path.join(FURN, name + ".png")).convert("RGBA"))
        owner[py:py + sh, px:px + sw][src[:, :, 3] == 255] = idx
    bad = 0
    for idx, it in enumerate(report["items"]):
        name, (px, py), (sw, sh) = it["name"], it["xy"], it["size"]
        src = np.array(Image.open(os.path.join(FURN, name + ".png")).convert("RGBA"))
        got = back[py:py + sh, px:px + sw]
        m = (src[:, :, 3] == 255) & (owner[py:py + sh, px:px + sw] == idx)
        bad += int((got[:, :, :3][m] != src[:, :, :3][m]).any(axis=1).sum())
    report["pasteMatch"] = "1.0 (0 mismatched px)" if bad == 0 else "%d mismatched px" % bad
    report["outputs"] = [os.path.relpath(p, ROOT).replace("\\", "/") for p in (out1, out2)]

    # ---- 接触阴影模式（§12.5）：在「无阴影」画布之上重跑一遍，先落影再贴物 ----
    if "--contact" in sys.argv:
        cols = set(load_palette())
        missing = [c for c in CS_RAMP if c not in cols]
        if missing:
            print("阴影色不在 22 色板内，中止：", missing)
            return 2
        before_snapshot = canvas.copy()
        after = np.array(room)          # 重新从底图起一遍，避免与已验证画布耦合
        used = set()
        for name, px, py in items:
            src = np.array(Image.open(os.path.join(FURN, name + ".png")).convert("RGBA"))
            bar = 1 if name.startswith("rug") else CS_BAR_H
            draw_contact_shadow(after, src, px, py, bar)
            sh, sw = src.shape[:2]
            dst = after[py:py + sh, px:px + sw]
            a = (src[:, :, 3:4].astype(np.float32)) / 255.0
            dst[:, :, :3] = (src[:, :, :3].astype(np.float32) * a
                             + dst[:, :, :3].astype(np.float32) * (1 - a)).astype(np.uint8)
            dst[:, :, 3] = 255
        # 统计阴影带实际用到的颜色（应全部来自 22 色板）
        for name, px, py in items:
            src = np.array(Image.open(os.path.join(FURN, name + ".png")).convert("RGBA"))
            bar = 1 if name.startswith("rug") else CS_BAR_H
            probe = np.array(room)
            draw_contact_shadow(probe, src, px, py, bar)
            diff = np.any(probe != np.array(room), axis=2)
            for rgb in probe[diff][:, :3]:
                used.add(tuple(int(v) for v in rgb))
        out3 = os.path.join(FURN, "preview_in_room_living_contact.png")
        Image.fromarray(after).save(out3)
        out4 = os.path.join(FURN, "contact_shadow_before_after.png")
        build_montage(before_snapshot, after, report["items"], out4)
        report["contactShadow"] = {
            "bar_h": CS_BAR_H, "inset_ratio": CS_INSET,
            "ramp": ["#%02X%02X%02X" % c for c in CS_RAMP],
            "shadowColors": ["#%02X%02X%02X" % c for c in sorted(used)],
            "outputs": [os.path.relpath(p, ROOT).replace("\\", "/") for p in (out3, out4)],
        }
        report["outputs"] += report["contactShadow"]["outputs"]


    with open(os.path.join(FURN, "compose_report.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)

    print("room %dx%d  1:1 paste check -> %s" % (W, H, report["pasteMatch"]))
    for it in report["items"]:
        print("  %-20s xy=%s  %dx%d  %.2fx%.2f 单位" % (
            it["name"], it["xy"], it["size"][0], it["size"][1],
            it["worldUnits"][0], it["worldUnits"][1]))
    for p in report["outputs"]:
        print("->", p)
    return 0 if bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
