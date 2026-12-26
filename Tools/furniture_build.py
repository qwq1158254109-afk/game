"""家具层样板 8 件（64 PPU）+ 同屏预览。

只写 Art/Baseline/furniture_v1/，绝不触碰 Assets/。

规格来源：Docs/FurnitureSpec_v1.md
  画布 8 的倍数 / 只用 22 色板 / 每件 ≤8 色 / 1px 深色外轮廓 / 左上光源三档

用法：python Tools/furniture_build.py
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image

OUT = os.path.join("Art", "Baseline", "furniture_v1")
ROOM = os.path.join("Assets", "Art", "Pixel", "Generated", "HomeRooms", "room_living.png")

# ---------------------------------------------------------------- 色板（v1.1，22 色）
PALETTE = {
    "#1C0F1B", "#39353E", "#3A1738", "#5A3455", "#855378", "#D37FA0", "#F9B1C3",
    "#FAE0E1", "#FFFEFF", "#B33843",
    "#F0D9A5", "#342216", "#6D3E24", "#9A6235", "#E2B24C", "#C8A47E", "#4F8061",
    "#4A148C", "#FFE5B8", "#D7D1DE", "#A0453E", "#9E8CA4",
}

# ---------------------------------------------------------------- 材质六族三档（亮/中/暗）
MAT = {
    "纸":   ("#FFE5B8", "#C8A47E", "#9A6235"),
    "木":   ("#9A6235", "#6D3E24", "#342216"),
    "墨":   ("#6D3E24", "#342216", "#342216"),
    "金属": ("#FFE5B8", "#E2B24C", "#9A6235"),
    "织物": ("#C8A47E", "#4F8061", "#342216"),   # 修订：原表亮档 #6D3E24 比中档还暗
    "玻璃": ("#FFE5B8", "#F0D9A5", "#C8A47E"),
}
OUTLINE_DEEP = "#1C0F1B"
OUTLINE_STD = "#342216"


def rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.uint8)


class Sprite:
    """RGBA 画布。rect/hline/vline 均为闭区间。"""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.a = np.zeros((h, w, 4), dtype=np.uint8)

    def _clip(self, x0, y0, x1, y1):
        return max(0, x0), max(0, y0), min(self.w - 1, x1), min(self.h - 1, y1)

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.a[y, x, :3] = rgb(c)
            self.a[y, x, 3] = 255

    def rect(self, x0, y0, x1, y1, c):
        x0, y0, x1, y1 = self._clip(x0, y0, x1, y1)
        if x1 < x0 or y1 < y0:
            return
        self.a[y0:y1 + 1, x0:x1 + 1, :3] = rgb(c)
        self.a[y0:y1 + 1, x0:x1 + 1, 3] = 255

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def raised(self, x0, y0, x1, y1, lit, base, dark):
        """凸面：上/左亮，下/右暗。"""
        self.rect(x0, y0, x1, y1, base)
        self.hline(x0, x1, y0, lit)
        self.vline(x0, y0, y1, lit)
        self.hline(x0, x1, y1, dark)
        self.vline(x1, y0, y1, dark)

    def recessed(self, x0, y0, x1, y1, lit, base, dark):
        """凹面：上/左暗，下/右亮（受光被上沿挡住）。"""
        self.rect(x0, y0, x1, y1, base)
        self.hline(x0, x1, y0, dark)
        self.vline(x0, y0, y1, dark)
        self.hline(x0, x1, y1, lit)
        self.vline(x1, y0, y1, lit)

    def outline(self):
        """把不透明区向外膨胀 1px，新像素填描边色。保证外轮廓闭合且在体色之外。"""
        m = self.a[:, :, 3] > 0
        d = m.copy()
        d[1:, :] |= m[:-1, :]
        d[:-1, :] |= m[1:, :]
        d[:, 1:] |= m[:, :-1]
        d[:, :-1] |= m[:, 1:]
        new = d & ~m
        body = {tuple(v) for v in self.a[:, :, :3][m]}
        dark = tuple(rgb("#342216"))
        c = OUTLINE_DEEP if dark in body else OUTLINE_STD
        self.a[new, :3] = rgb(c)
        self.a[new, 3] = 255
        return c

    def colors(self):
        m = self.a[:, :, 3] > 0
        return sorted({"#%02X%02X%02X" % tuple(v) for v in self.a[:, :, :3][m]})

    def save(self, path):
        Image.fromarray(self.a, "RGBA").save(path)


def zoom(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


# ---------------------------------------------------------------- 沙发（大件软体）
def draw_sofa(w, seats, body, lit, dark, leg, leg_lit):
    h = 56
    s = Sprite(w, h)
    m = 5
    x0, x1 = m, w - 1 - m

    by0, by1 = 8, 31                     # 靠背
    s.raised(x0, by0, x1, by1, lit, body, dark)
    for k in range(1, seats):            # 靠背分格
        cx = x0 + (x1 - x0) * k // seats
        s.vline(cx, by0 + 1, by1 - 1, dark)

    sy0, sy1 = by1, 45                   # 坐垫
    s.rect(x0, sy0, x1, sy1, body)
    s.hline(x0, x1, sy0 + 1, lit)        # 坐垫顶面受光（在接缝下一行）
    s.hline(x0, x1, sy1, dark)
    for k in range(1, seats):
        cx = x0 + (x1 - x0) * k // seats
        s.vline(cx, sy0 + 2, sy1 - 1, dark)

    aw = 10                              # 扶手
    for ax0 in (x0, x1 - aw + 1):
        s.raised(ax0, by1 - 9, ax0 + aw - 1, sy1, lit, body, dark)

    for lx in (x0 + 5, x0 + aw + 10, x1 - aw - 13, x1 - 5):   # 腿
        s.rect(lx, sy1 + 1, lx + 3, sy1 + 6, leg)
        s.vline(lx, sy1 + 1, sy1 + 6, leg_lit)
        s.vline(lx + 3, sy1 + 1, sy1 + 6, dark)
        s.hline(lx, lx + 3, sy1 + 6, dark)

    s.outline()
    return s


# ---------------------------------------------------------------- 茶几（小件硬质）
def draw_table_rect(w, h):
    s = Sprite(w, h)
    wl, wm, wd = MAT["木"]
    ml, mm, _ = MAT["金属"]
    tx0, tx1 = 5, w - 6
    ty0, ty1 = 8, 22
    s.rect(tx0, ty0, tx1, ty1, wm)
    s.rect(tx0, ty0, tx1, ty0 + 4, wl)          # 桌面顶面（受光）
    s.hline(tx0, tx1, ty0, wl)
    s.hline(tx0, tx1, ty1, wd)
    s.vline(tx0, ty0, ty1, wl)
    s.vline(tx1, ty0, ty1, wd)
    s.hline(tx0 + 2, tx1 - 2, ty0 + 6, mm)      # 铜嵌条
    s.hline(tx0 + 2, tx1 - 2, ty0 + 7, wd)
    # 前裙板把手（金属）
    hx = (tx0 + tx1) // 2 - 4
    s.rect(hx, ty1 + 3, hx + 8, ty1 + 5, mm)
    s.hline(hx, hx + 8, ty1 + 3, ml)
    s.vline(hx + 8, ty1 + 3, ty1 + 5, wd)
    s.hline(hx, hx + 8, ty1 + 5, wd)
    # 裙板
    s.rect(tx0 + 2, ty1 + 1, tx1 - 2, ty1 + 5, wm)
    s.hline(tx0 + 2, tx1 - 2, ty1 + 1, wd)
    s.hline(tx0 + 2, tx1 - 2, ty1 + 5, wd)
    # 四条腿
    for lx in (tx0 + 3, tx1 - 6):
        s.rect(lx, ty1 + 6, lx + 3, h - 5, wm)
        s.vline(lx, ty1 + 6, h - 5, wl)
        s.vline(lx + 3, ty1 + 6, h - 5, wd)
    s.outline()
    return s


def draw_table_side(w, h):
    s = Sprite(w, h)
    wl, wm, wd = MAT["木"]
    ml, mm, _ = MAT["金属"]
    tx0, tx1 = 4, w - 5
    ty0, ty1 = 10, 22
    # 圆角桌面：四角各切 2px
    s.rect(tx0, ty0, tx1, ty1, wm)
    s.rect(tx0, ty0, tx1, ty0 + 3, wl)
    s.hline(tx0 + 2, tx1 - 2, ty0, wl)
    s.hline(tx0, tx1, ty1, wd)
    s.hline(tx0 + 2, tx1 - 2, ty1 - 0, wd)
    s.vline(tx0, ty0 + 2, ty1, wl)
    s.vline(tx1, ty0 + 2, ty1, wd)
    s.px(tx0, ty0, wl)                           # 切角：顶行两端各缩 1px
    s.px(tx1, ty0, wl)
    # 三腿（细）
    for lx in (tx0 + 4, (tx0 + tx1) // 2 - 1, tx1 - 5):
        s.rect(lx, ty1 + 1, lx + 2, h - 5, wm)
        s.vline(lx, ty1 + 1, h - 5, wl)
        s.vline(lx + 2, ty1 + 1, h - 5, wd)
    s.hline(tx0 + 4, tx1 - 4, ty1 + 1, wd)
    # 铜环
    s.rect(tx0 + 5, ty0 + 5, tx1 - 5, ty0 + 5, mm)
    s.outline()
    return s


# ---------------------------------------------------------------- 书架（竖向多格）
BOOK_HEIGHTS = {
    0: [14, 11, 16, 12, 15, 10, 13, 16, 12, 14, 11, 15],
    1: [12, 15, 10, 14, 11, 16, 13, 12, 15, 10, 14, 11],
    2: [15, 12, 14, 10, 16, 11, 13, 15, 12, 14, 10, 16],
    3: [11, 14, 12, 15, 10, 13, 16, 11, 14, 12, 15, 10],
}


def draw_bookshelf(w, h, shelves):
    s = Sprite(w, h)
    wl, wm, wd = MAT["木"]
    pl, pm, pd = MAT["纸"]
    ix0, ix1 = 6, w - 7
    s.rect(3, 3, w - 4, h - 4, wm)
    s.hline(3, w - 4, 3, wl)
    s.vline(3, 3, h - 4, wl)
    s.vline(w - 4, 3, h - 4, wd)
    s.hline(3, w - 4, h - 4, wd)
    s.hline(3, w - 4, h - 5, wd)                  # 底座线
    top, bot = 8, h - 9
    span = (bot - top) // shelves
    for k in range(shelves):
        cy0 = top + k * span
        cy1 = cy0 + span - 3
        # 格背（暗）
        s.rect(ix0, cy0, ix1, cy1, wd)
        # 书
        hs = BOOK_HEIGHTS[k % 4]
        x = ix0 + 1
        i = 0
        while x <= ix1 - 1:
            bw = 2 if (i % 3) else 3
            if x + bw - 1 > ix1:
                break
            bh = hs[i % len(hs)]
            bh = min(bh, cy1 - cy0)
            cy = cy1 - bh
            tone = (pm, pl, pd)[i % 3]
            s.rect(x, cy, x + bw - 1, cy1, tone)
            s.vline(x + bw - 1, cy, cy1, wd)
            x += bw + 1
            i += 1
        # 隔板
        s.hline(ix0, ix1, cy1 + 1, wd)
        s.hline(ix0, ix1, cy1 + 2, wl)
    s.outline()
    return s


# ---------------------------------------------------------------- 地毯（大面积平面）
def draw_rug(w, h, field, lit, dark, accent):
    s = Sprite(w, h)
    s.rect(4, 4, w - 5, h - 5, field)
    # 上/左受光边，下/右压暗边（2px 宽，平面物的"上缘=亮"）
    s.rect(4, 4, w - 5, 5, lit)
    s.rect(4, 4, 5, h - 5, lit)
    s.rect(4, h - 6, w - 5, h - 5, dark)
    s.rect(w - 6, 4, w - 5, h - 5, dark)
    # 内框
    s.rect(11, 11, w - 12, h - 12, accent)
    s.rect(12, 12, w - 13, h - 13, field)
    # 中心菱形
    cx, cy = w // 2, h // 2
    rx = min(w // 5, 26)
    ry = min(h // 5, 18)
    for dx in range(-rx, rx + 1):
        t = 1.0 - abs(dx) / max(1, rx)
        dy = int(ry * t)
        s.px(cx + dx, cy - dy, accent)
        s.px(cx + dx, cy + dy, accent)
    for dx in range(-rx, rx + 1):
        t = 1.0 - abs(dx) / max(1, rx)
        dy = int((ry - 3) * t)
        s.px(cx + dx, cy - dy, accent)
        s.px(cx + dx, cy + dy, accent)
    s.outline()
    return s


# ---------------------------------------------------------------- 组装
def build():
    os.makedirs(OUT, exist_ok=True)
    pieces = []

    def add(name, sp, note):
        pieces.append({"name": name, "sprite": sp, "note": note})

    gL, gM, gD = MAT["织物"]
    pL, pM, pD = MAT["纸"]
    wL, wM, wD = MAT["木"]

    add("sofa_2seat", draw_sofa(128, 2, gM, gL, gD, wM, wL),
        "双人沙发 2.0×0.875 单位（织物绿，亮边 #C8A47E）")
    add("sofa_3seat", draw_sofa(192, 3, pM, pL, pD, wM, wL),
        "三人沙发 3.0×0.875 单位（纸米，作明度对照样本）")
    add("coffee_table_rect", draw_table_rect(88, 40),
        "长方茶几 1.375×0.625 单位（木 + 铜嵌条/把手）")
    add("coffee_table_side", draw_table_side(72, 40),
        "边几 1.125×0.625 单位（同族变体：只改轮廓与腿）")
    add("bookshelf_tall", draw_bookshelf(64, 144, 4),
        "高书架 1.0×2.25 单位，4 格（木框 + 纸色书脊）")
    add("bookshelf_narrow", draw_bookshelf(40, 120, 3),
        "窄书架 0.625×1.875 单位，3 格（同族变体）")
    add("rug_large", draw_rug(192, 128, gM, gL, gD, gD),
        "大地毯 3.0×2.0 单位（织物绿 + 菱形纹）")
    add("rug_small", draw_rug(160, 112, pM, pL, pD, pD),
        "小地毯 2.5×1.75 单位（纸米，同族变体）")

    records = []
    for p in pieces:
        sp = p["sprite"]
        base = os.path.join(OUT, p["name"] + ".png")
        sp.save(base)
        im = Image.open(base).convert("RGBA")
        zoom(im, 4).save(os.path.join(OUT, p["name"] + "_x4.png"))
        records.append({
            "name": p["name"], "note": p["note"],
            "size": [sp.w, sp.h],
            "worldPPU64": [round(sp.w / 64.0, 4), round(sp.h / 64.0, 4)],
            "colors": sp.colors(), "colorCount": len(sp.colors()),
        })

    # ---------------- 同屏预览（原图 room_living.png，1:1 粘贴）
    room = Image.open(ROOM).convert("RGB")
    canvas = np.array(room)
    # z 序：地毯 → 茶几 → 沙发/书架（y 小的先贴，保持遮挡关系）
    layout = [
        ("rug_large", 700, 640),
        ("rug_small", 1180, 618),
        ("coffee_table_rect", 752, 700),
        ("coffee_table_side", 1224, 668),
        ("sofa_3seat", 780, 190),
        ("sofa_2seat", 190, 720),
        ("bookshelf_tall", 1650, 250),
        ("bookshelf_narrow", 1700, 470),
    ]
    by = {p["name"]: p["sprite"] for p in pieces}
    owner = np.full(canvas.shape[:2], -1, dtype=np.int16)
    paste_check = []
    for idx, (name, px, py) in enumerate(layout):
        sp = by[name]
        a = sp.a
        m = a[:, :, 3] == 255
        sub = canvas[py:py + sp.h, px:px + sp.w, :]
        sub[m] = a[:, :, :3][m]
        owner[py:py + sp.h, px:px + sp.w][m] = idx
        paste_check.append({"name": name, "pos": [px, py],
                            "size": [sp.w, sp.h]})

    out = Image.fromarray(canvas, "RGB")
    out.save(os.path.join(OUT, "preview_in_room_living.png"))
    zoom(out, 2).save(os.path.join(OUT, "preview_in_room_living_2x.png"))

    # 1:1 校验：只比对「最终可见」的家具像素（被后贴物件遮住的不算）
    ok, total, hidden = 0, 0, 0
    for idx, (name, px, py) in enumerate(layout):
        sp = by[name]
        a = sp.a
        m = a[:, :, 3] == 255
        vis = m & (owner[py:py + sp.h, px:px + sp.w] == idx)
        hidden += int(m.sum() - vis.sum())
        total += int(vis.sum())
        ok += int((canvas[py:py + sp.h, px:px + sp.w, :][vis] ==
                   a[:, :, :3][vis]).all(axis=1).sum())
    meta = {
        "ppu": 64, "palette": sorted(PALETTE), "materials": MAT,
        "pieces": records,
        "preview": {"source": ROOM.replace("\\", "/"), "size": list(out.size),
                    "layout": paste_check,
                    "pasteMatch": round(ok / total, 6) if total else 0,
                    "pastedPixels": total},
    }
    with open(os.path.join(OUT, "furniture_meta.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=1)

    for r in records:
        print("%-20s %3d×%-3d  %2d 色  %s" % (r["name"], r["size"][0], r["size"][1],
                                              r["colorCount"], " ".join(r["colors"])))
    print("preview", out.size, "pasteMatch", meta["preview"]["pasteMatch"])


if __name__ == "__main__":
    build()
