"""房间壳重画（32 PPU，996×592）——只写 Art/Baseline/room_living_v1/final/，绝不触碰 Assets/。

设计常量（全部可复现，写死在下面）：
  画布 996×592 = 31.125×18.5 世界单位 @PPU32
  四边框带各 80 px = 2.5 单位；每框带外→内 = 外饰条 9 / 墙纸 38 / 墙裙 33
  可走地板 836×432（x80..915, y80..511）
  门 80×80，四向摆放，光向固定左上

地板：
  板高 8（第 0 行是 1px 缝，后 7 行是面），54 块 → 432 行
  明暗序列（周期 8 块）：L D L L D L D L   （L=#9A6235  D=#6D3E24）
  错缝：每块一组竖缝，间距 64 px，起点偏移 = [0, 32, 16, 48][k % 4]
  AO（左上光源 → 影朝右下）：北 8 行 / 西 8 列 压一档，南 3 行 / 东 3 列 压一档
  压一档 = L→D, D→墨

用法：python Tools/room_shell_build.py
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join("Art", "Baseline", "room_living_v1", "final")
W, H = 996, 592
FRAME = 80
T_SIDE, T_PAPER, T_DADO = 9, 38, 33          # 9+38+33 = 80
FX0, FY0, FX1, FY1 = FRAME, FRAME, W - FRAME - 1, H - FRAME - 1   # 80..915 / 80..511

INK = "#342216"
WOOD_D = "#6D3E24"
WOOD_L = "#9A6235"
PAPER = "#C8A47E"
PAPER_HI = "#FFE5B8"
CREAM = "#F0D9A5"
GOLD = "#E2B24C"

PALETTE = {"#342216": (52, 34, 22), "#6D3E24": (109, 62, 36), "#9A6235": (154, 98, 53),
           "#C8A47E": (200, 164, 126), "#FFE5B8": (255, 229, 184), "#F0D9A5": (240, 217, 165),
           "#E2B24C": (226, 178, 76), "#4F8061": (79, 128, 97)}

PLANK_H = 8
TONE_SEQ = ["L", "D", "L", "L", "D", "L", "D", "L"]      # 周期 8，5 亮 3 暗
JOINT_OFFSETS = [0, 32, 16, 48]                          # k % 4
JOINT_SPACING = 64


def C(hexs):
    return PALETTE[hexs]


def font(size):
    for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf"):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


# ------------------------------------------------------------------ 地板
def draw_floor(a):
    """逐像素写地板。返回统计信息。"""
    tones = {"L": WOOD_L, "D": WOOD_D}
    n_planks = (FY1 - FY0 + 1) // PLANK_H
    for k in range(n_planks):
        y0 = FY0 + k * PLANK_H
        tone = TONE_SEQ[k % len(TONE_SEQ)]
        face = tones[tone]
        # 缝：每块顶行 1px
        a[y0, FX0:FX1 + 1] = C(INK)
        a[y0 + 1:y0 + PLANK_H, FX0:FX1 + 1] = C(face)
        # 错缝：竖 1px
        off = JOINT_OFFSETS[k % len(JOINT_OFFSETS)]
        for x in range(FX0 + off, FX1 + 1, JOINT_SPACING):
            a[y0 + 1:y0 + PLANK_H, x] = C(INK)

    # AO：左上光源 → 影朝右下
    def down(c):
        if np.array_equal(c, C(WOOD_L)):
            return C(WOOD_D)
        if np.array_equal(c, C(WOOD_D)):
            return C(INK)
        return c

    for yy in range(FY0, FY0 + 8):                       # 北墙脚 8 行
        row = a[yy, FX0:FX1 + 1].copy()
        a[yy, FX0:FX1 + 1] = np.array([down(p) for p in row])
    for yy in range(FY1 - 2, FY1 + 1):                   # 南墙脚 3 行
        row = a[yy, FX0:FX1 + 1].copy()
        a[yy, FX0:FX1 + 1] = np.array([down(p) for p in row])
    for xx in range(FX0, FX0 + 8):                       # 西墙脚 8 列
        col = a[FY0:FY1 + 1, xx].copy()
        a[FY0:FY1 + 1, xx] = np.array([down(p) for p in col])
    for xx in range(FX1 - 2, FX1 + 1):                   # 东墙脚 3 列
        col = a[FY0:FY1 + 1, xx].copy()
        a[FY0:FY1 + 1, xx] = np.array([down(p) for p in col])
    return {"planks": n_planks, "tone": TONE_SEQ, "jointOffsets": JOINT_OFFSETS,
            "jointSpacing": JOINT_SPACING}


# ------------------------------------------------------------------ 墙带
def fill(a, x0, y0, x1, y1, hexs):
    a[y0:y1 + 1, x0:x1 + 1] = C(hexs)


def hline(a, x0, x1, y, hexs):
    a[y, x0:x1 + 1] = C(hexs)


def vline(a, x, y0, y1, hexs):
    a[y0:y1 + 1, x] = C(hexs)


def draw_bands(a):
    """四面框带：外→内 = 外饰条 9 / 墙纸 38 / 墙裙 33。
    统一规则：朝上边受光 WOOD_L、朝左边受光 WOOD_L、朝下/右边墨；墙纸竖面用 PAPER/PAPER_HI。"""
    # ---- 北（y0..79）
    fill(a, 0, 0, W - 1, T_SIDE - 1, WOOD_D)
    hline(a, 0, W - 1, 0, WOOD_L)
    hline(a, 0, W - 1, T_SIDE - 1, INK)
    fill(a, 0, T_SIDE, W - 1, T_SIDE + T_PAPER - 1, PAPER)
    hline(a, 0, W - 1, T_SIDE, PAPER_HI)
    hline(a, 0, W - 1, T_SIDE + T_PAPER - 1, WOOD_D)
    dy0 = T_SIDE + T_PAPER
    fill(a, 0, dy0, W - 1, FRAME - 1, WOOD_D)
    hline(a, 0, W - 1, dy0, WOOD_L)
    hline(a, 0, W - 1, FRAME - 1, INK)
    for x in range(0, W, 8):
        vline(a, x, dy0 + 1, FRAME - 2, INK)

    # ---- 南（y512..591）：墙裙贴地，外→内反向
    sy0 = H - FRAME
    fill(a, 0, sy0, W - 1, sy0 + T_DADO - 1, WOOD_D)
    hline(a, 0, W - 1, sy0, INK)
    hline(a, 0, W - 1, sy0 + 1, WOOD_L)
    for x in range(0, W, 8):
        vline(a, x, sy0 + 2, sy0 + T_DADO - 2, INK)
    py0 = sy0 + T_DADO
    fill(a, 0, py0, W - 1, py0 + T_PAPER - 1, PAPER)
    hline(a, 0, W - 1, py0, PAPER_HI)
    hline(a, 0, W - 1, py0 + T_PAPER - 1, WOOD_D)
    ty0 = py0 + T_PAPER
    fill(a, 0, ty0, W - 1, H - 1, WOOD_D)
    hline(a, 0, W - 1, ty0, WOOD_L)
    hline(a, 0, W - 1, H - 1, INK)

    # ---- 西（x0..79）
    fill(a, 0, 0, T_SIDE - 1, H - 1, WOOD_D)
    vline(a, 0, 0, H - 1, WOOD_L)
    vline(a, T_SIDE - 1, 0, H - 1, INK)
    fill(a, T_SIDE, 0, T_SIDE + T_PAPER - 1, H - 1, PAPER)
    vline(a, T_SIDE, 0, H - 1, PAPER_HI)
    vline(a, T_SIDE + T_PAPER - 1, 0, H - 1, WOOD_D)
    dx0 = T_SIDE + T_PAPER
    fill(a, dx0, 0, FRAME - 1, H - 1, WOOD_D)
    vline(a, dx0, 0, H - 1, WOOD_L)
    vline(a, FRAME - 1, 0, H - 1, INK)
    for y in range(0, H, 8):
        hline(a, dx0 + 1, FRAME - 2, y, INK)

    # ---- 东（x916..995）：墙裙贴地，外→内反向
    sx0 = W - FRAME
    fill(a, sx0, 0, sx0 + T_DADO - 1, H - 1, WOOD_D)
    vline(a, sx0, 0, H - 1, INK)
    vline(a, sx0 + 1, 0, H - 1, WOOD_L)
    for y in range(0, H, 8):
        hline(a, sx0 + 2, sx0 + T_DADO - 2, y, INK)
    px0 = sx0 + T_DADO
    fill(a, px0, 0, px0 + T_PAPER - 1, H - 1, PAPER)
    vline(a, px0, 0, H - 1, PAPER_HI)
    vline(a, px0 + T_PAPER - 1, 0, H - 1, WOOD_D)
    tx0 = px0 + T_PAPER
    fill(a, tx0, 0, W - 1, H - 1, WOOD_D)
    vline(a, tx0, 0, H - 1, WOOD_L)
    vline(a, W - 1, 0, H - 1, INK)


# ------------------------------------------------------------------ 门
def rot_rect(x0, y0, x1, y1, rot):
    if rot == 0:
        return x0, y0, x1, y1
    pts = [(x0, y0), (x1, y0), (x0, y1), (x1, y1)]
    if rot == 90:      # (x,y) -> (79-y, x)
        q = [(79 - y, x) for x, y in pts]
    elif rot == 180:
        q = [(79 - x, 79 - y) for x, y in pts]
    else:              # 270: (x,y) -> (y, 79-x)
        q = [(y, 79 - x) for x, y in pts]
    xs = [p[0] for p in q]
    ys = [p[1] for p in q]
    return min(xs), min(ys), max(xs), max(ys)


def paint_ring(a, r, color):
    x0, y0, x1, y1 = r
    hline(a, x0, x1, y0, color)
    hline(a, x0, x1, y1, color)
    vline(a, x0, y0, y1, color)
    vline(a, x1, y0, y1, color)


def paint_raised(a, r, base, lit, dark):
    """凸面：上/左受光，下/右压暗（全部按屏幕坐标判，旋转后依然正确）。"""
    x0, y0, x1, y1 = r
    fill(a, x0, y0, x1, y1, base)
    hline(a, x0, x1, y0, lit)
    vline(a, x0, y0, y1, lit)
    hline(a, x0, x1, y1, dark)
    vline(a, x1, y0, y1, dark)


def paint_recessed(a, r, base, lit, dark):
    """凹面：上/左压暗，下/右受光。"""
    x0, y0, x1, y1 = r
    fill(a, x0, y0, x1, y1, base)
    hline(a, x0, x1, y0, dark)
    vline(a, x0, y0, y1, dark)
    hline(a, x0, x1, y1, lit)
    vline(a, x1, y0, y1, lit)


def make_door(rot):
    """80×80 门。形状先按 rot 旋转局部坐标，明暗再按屏幕左上光源重画。"""
    a = np.zeros((80, 80, 3), dtype=np.uint8)
    R = lambda *r: rot_rect(*r, rot)

    # 1) 门套：外圈墨 + 内圈凸边
    paint_ring(a, (0, 0, 79, 79), INK)
    paint_raised(a, (1, 1, 78, 78), WOOD_D, WOOD_L, WOOD_D)
    # 2) 门芯：凹进去的一块
    paint_ring(a, R(4, 4, 75, 75), INK)
    # 3) 玻璃窗 2×2（31×31：1 + 14 + 1 + 14 + 1，四格等大、横竖窗棂等长 29 px）
    g = R(24, 19, 54, 49)
    paint_ring(a, g, INK)
    gx0, gy0, gx1, gy1 = g
    fill(a, gx0 + 1, gy0 + 1, gx1 - 1, gy1 - 1, CREAM)
    mx = gx0 + (gx1 - gx0) // 2
    my = gy0 + (gy1 - gy0) // 2
    vline(a, mx, gy0 + 1, gy1 - 1, INK)
    hline(a, gx0 + 1, gx1 - 1, my, INK)
    # 每格左上受光
    for px0, py0, px1, py1 in ((gx0 + 1, gy0 + 1, mx - 1, my - 1),
                               (mx + 1, gy0 + 1, gx1 - 1, my - 1),
                               (gx0 + 1, my + 1, mx - 1, gy1 - 1),
                               (mx + 1, my + 1, gx1 - 1, gy1 - 1)):
        hline(a, px0, px1, py0, PAPER_HI)
        vline(a, px0, py0, py1, PAPER_HI)
    # 4) 下部凹板
    pnl = R(14, 56, 65, 74)
    paint_ring(a, pnl, INK)
    px0, py0, px1, py1 = pnl
    paint_recessed(a, (px0 + 1, py0 + 1, px1 - 1, py1 - 1), WOOD_D, WOOD_L, INK)
    # 5) 把手（3×5 金 + 顶行受光 + 右/底墨）
    h = R(67, 38, 69, 42)
    hx0, hy0, hx1, hy1 = h
    fill(a, hx0, hy0, hx1, hy1, GOLD)
    hline(a, hx0, hx1, hy0, PAPER_HI)
    vline(a, hx1, hy0, hy1, INK)
    hline(a, hx0, hx1, hy1, INK)
    return a


DOORS = [("north", 0, (265, 0)), ("south", 180, (457, 512)),
         ("west", 270, (0, 256)), ("east", 90, (916, 256))]


# ------------------------------------------------------------------ 人物 & 拼图
def load_player():
    p = os.path.join("Art", "Baseline", "frames", "player_idle_down.png")
    im = Image.open(p).convert("RGBA")
    a = np.array(im)
    ys, xs = np.where(a[:, :, 3] >= 128)
    return a, int(ys.min()), int(ys.max()), int(xs.min()), int(xs.max())


def zoom(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


def build_door_sheet(doors, path):
    cell, pad, lab = 80, 18, 26
    widest = max(4 * cell * k + 3 * 8 for k in (1, 4))
    Wd = widest + 2 * pad + 34
    Hd = sum(cell * k + lab + 10 for k in (1, 4)) + 44
    canvas = Image.new("RGB", (Wd, Hd), (250, 247, 240))
    d = ImageDraw.Draw(canvas)
    f, fs = font(15), font(12)
    d.text((pad, 8), "四向门 80×80 ｜ 形状按方向旋转，明暗统一按「左上光源」重画", fill=(52, 34, 22), font=f)
    y = 34
    for k in (1, 4):
        d.text((pad, y + cell * k // 2 - 8), "%d×" % k, fill=(90, 74, 60), font=fs)
        for i, (nm, rot, (px, py), arr) in enumerate(doors):
            sub = zoom(Image.fromarray(arr, "RGB"), k)
            x = pad + 30 + i * (cell * k + 8)
            canvas.paste(sub, (x, y))
            d.rectangle([x - 1, y - 1, x + sub.width, y + sub.height], outline=(190, 180, 168))
            d.text((x, y + sub.height + 2), "%s r%d" % (nm, rot), fill=(90, 74, 60), font=fs)
        y += cell * k + lab + 10
    canvas.save(path)
    return canvas.size


def build_light_diagram(path):
    Wl, Hl = 900, 480
    canvas = Image.new("RGB", (Wl, Hl), (250, 247, 240))
    d = ImageDraw.Draw(canvas)
    f, fs, f10 = font(16), font(12), font(10)
    d.text((16, 10), "全局光照约定：固定左上光源（1px = 1 美术像素）", fill=(52, 34, 22), font=f)
    # 左上斜箭头
    for i in range(4):
        x0, y0 = 30 + i * 38, 74
        d.line([(x0, y0), (x0 + 52, y0 + 52)], fill=(150, 120, 60), width=3)
        d.polygon([(x0 + 54, y0 + 54), (x0 + 40, y0 + 49), (x0 + 49, y0 + 40)], fill=(150, 120, 60))
    d.text((30, 140), "光 从 左 上 打 下 来", fill=(120, 88, 40), font=fs)

    cx, cy, s = 210, 210, 72
    poly_top = [(cx, cy), (cx + s, cy - 34), (cx + 2 * s, cy), (cx + s, cy + 34)]
    poly_left = [(cx, cy), (cx + s, cy + 34), (cx + s, cy + 34 + s), (cx, cy + s)]
    poly_right = [(cx + s, cy + 34), (cx + 2 * s, cy), (cx + 2 * s, cy + s), (cx + s, cy + 34 + s)]
    d.polygon([(cx + s, cy + 34 + s), (cx + 2 * s + 54, cy + s + 18),
               (cx + 2 * s + 54, cy + s + 40), (cx + s, cy + 34 + s + 22)], fill=(214, 204, 190))
    d.polygon(poly_top, fill=C(PAPER_HI), outline=C(INK))
    d.polygon(poly_left, fill=C(WOOD_D), outline=C(INK))
    d.polygon(poly_right, fill=C(INK), outline=C(INK))
    d.text((cx + s - 18, cy - 62), "顶面（朝上）：亮", fill=(52, 34, 22), font=fs)
    d.text((cx - 66, cy + 46), "左面：中", fill=(52, 34, 22), font=fs)
    d.text((cx + 2 * s + 4, cy + 34), "右面：暗", fill=(52, 34, 22), font=fs)
    d.text((cx + 2 * s + 58, cy + s + 26), "投影 → 右下", fill=(140, 128, 112), font=fs)
    d.text((cx - 66, cy + s + 42), "同一块竖直面：上缘=亮 / 中段=中 / 下缘=暗", fill=(120, 88, 40), font=fs)

    # 右侧：材质三档表
    x = 500
    d.text((x, 52), "材质三档（每种材质只能取这三档）", fill=(52, 34, 22), font=f)
    d.text((x, 76), "材质", fill=(90, 74, 60), font=fs)
    for i, t in enumerate(("亮", "中", "暗")):
        d.text((x + 116 + i * 50, 76), t, fill=(90, 74, 60), font=fs)
    rows = [("纸 / 墙纸", PAPER_HI, PAPER, WOOD_L),
            ("木 / 地板", WOOD_L, WOOD_D, INK),
            ("墨 / 文字（仅两档）", WOOD_D, INK, INK),
            ("金属 / 铜金", PAPER_HI, GOLD, WOOD_L),
            ("织物 / 植物", WOOD_D, "#4F8061", INK)]
    yy = 96
    for name, hi, mid, lo in rows:
        d.text((x, yy + 12), name, fill=(52, 34, 22), font=fs)
        for i, hx in enumerate((hi, mid, lo)):
            bx = x + 116 + i * 50
            d.rectangle([bx, yy, bx + 42, yy + 30], fill=C(hx), outline=(190, 180, 168))
            d.text((bx, yy + 32), hx, fill=(80, 68, 58), font=f10)
        yy += 64
    d.text((16, Hl - 62), "墨已是最深主色，暗档不再加深（中=暗），避免为单色新增板外黑。",
           fill=(110, 70, 60), font=fs)
    d.text((16, Hl - 44), "例外一：自发光灯具不受本表约束，可整块用 #FFE5B8（灯罩内壁），但外框仍走「木/金属」三档。",
           fill=(110, 70, 60), font=fs)
    d.text((16, Hl - 26), "例外二：投影方向固定右下（光源左上），不得左右互换；地面 AO 只加在北/西墙脚，南/东墙脚仅 3px 接触影。",
           fill=(110, 70, 60), font=fs)
    canvas.save(path)
    return canvas.size


def main():
    os.makedirs(OUT, exist_ok=True)
    a = np.zeros((H, W, 3), dtype=np.uint8)
    info = draw_floor(a)
    draw_bands(a)

    doors = []
    for nm, rot, (px, py) in DOORS:
        d = make_door(rot)
        a[py:py + 80, px:px + 80] = d
        doors.append((nm, rot, (px, py), d))

    shell = Image.fromarray(a, "RGB")
    shell.save(os.path.join(OUT, "room_shell_996.png"))
    print("room_shell_996.png", shell.size, "色数", len(np.unique(a.reshape(-1, 3), axis=0)))

    print("door_4dir.png", build_door_sheet(doors, os.path.join(OUT, "door_4dir.png")))
    print("lighting_rule.png", build_light_diagram(os.path.join(OUT, "lighting_rule.png")))

    # 同屏图：人物 1:1 贴到地板
    pnum, ptop, pbot, px0, px1 = load_player()
    pa = np.array(shell.convert("RGBA"))
    foot_y = 380
    cx = 470
    dy = foot_y - pbot
    dx = int(round(cx - (px0 + px1) / 2.0))
    sub = pnum
    op = sub[:, :, 3] >= 128
    region = pa[dy:dy + sub.shape[0], dx:dx + sub.shape[1]]
    region[op] = sub[op]
    pa[dy:dy + sub.shape[0], dx:dx + sub.shape[1]] = region
    # 必须显式取前三通道：pa 是 RGBA(4 通道)，直接 Image.fromarray(pa, "RGB") 会按 3 字节步长读 4 字节缓冲 → 整图错行
    rgb = np.ascontiguousarray(pa[:, :, :3])
    Image.fromarray(rgb, "RGB").save(os.path.join(OUT, "room_with_char.png"))
    # 2× 版（数值核对用）
    zoom(Image.fromarray(rgb, "RGB"), 2).save(os.path.join(OUT, "room_with_char_2x.png"))
    print("room_with_char.png", (W, H), "人物贴图 (%d,%d) 高 %d px" % (dx, dy, pbot - ptop + 1))

    meta = {"size": [W, H], "ppu": 32, "worldUnits": [round(W / 32, 4), round(H / 32, 4)],
            "frameThickness": FRAME, "bands": {"trim": T_SIDE, "paper": T_PAPER, "dado": T_DADO},
            "floor": [FX0, FY0, FX1, FY1], "floorSize": [FX1 - FX0 + 1, FY1 - FY0 + 1],
            "doors": [{"name": n, "rot": r, "box": [p[0], p[1], p[0] + 79, p[1] + 79]} for n, r, p, _ in doors],
            "plank": info, "player": {"footY": foot_y, "x": dx, "height": int(pbot - ptop + 1)}}
    json.dump(meta, open(os.path.join(OUT, "room_shell_meta.json"), "w", encoding="utf-8"),
              ensure_ascii=False, indent=1)
    print("写出", os.path.join(OUT, "room_shell_meta.json"))


if __name__ == "__main__":
    main()
