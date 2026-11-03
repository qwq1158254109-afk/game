"""Build the reference sheets for the three missing player walk frames.

Output: Docs/ArtRefs/walk-frames-20261029/
    ref-A_style-sheet.png    all 14 existing source frames + the 16-colour palette
    ref-B_front-stride.png   正面跨步接触 的目标姿态示意
    ref-C_back-contact.png   背面接触（重画）+ 背面跨步接触 的目标姿态示意

Everything is drawn at an integer zoom with NEAREST resampling so the pixels stay
readable; the green line is row 62 of the 64x64 canvas, which is where the feet
must end up after Tools/build_player_frames.py re-seats each frame.

Usage:
    C:/Python314/python.exe Tools/build_walk_refs.py
"""

import os
from PIL import Image, ImageDraw, ImageFont

SRC_DIR = r"E:\文档\m"
PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(PROJECT, "Docs/ArtRefs/walk-frames-20261029")

Z = 8                     # zoom factor
CANVAS = 64
FOOT_ROW = 62             # target foot line inside the 64x64 canvas
BG = (28, 28, 32, 255)
PANEL = (44, 44, 50, 255)
INK = (238, 238, 242, 255)
DIM = (150, 150, 160, 255)
GREEN = (96, 200, 120, 255)
AMBER = (255, 190, 110, 255)

FONT = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 20)
FONT_S = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 16)
FONT_T = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 26)

PALETTE = [
    ("#FFFEFF", (255, 254, 255), "衬衫白"),
    ("#FAE0E1", (250, 224, 225), "皮肤"),
    ("#F9B1C3", (249, 177, 195), "头发亮"),
    ("#E59DB6", (229, 157, 182), "头发中"),
    ("#D37FA0", (211, 127, 160), "头发暗"),
    ("#BA688F", (186, 104, 143), "头发最深"),
    ("#D7D1DE", (215, 209, 222), "袜子"),
    ("#C0B7C9", (192, 183, 201), "灰紫亮"),
    ("#9E8CA4", (158, 140, 164), "灰紫"),
    ("#855378", (133, 83, 120), "紫灰"),
    ("#5A3455", (90, 52, 85), "紫灰暗"),
    ("#3A1738", (58, 23, 56), "头发阴影"),
    ("#39353E", (57, 53, 62), "裙子"),
    ("#1C0F1B", (28, 15, 27), "描边"),
    ("#B33843", (179, 56, 67), "领结"),
    ("#852739", (133, 39, 57), "鞋暗部"),
]


def wrap(draw, text, font, max_width):
    """Greedy wrap that works for CJK (no spaces): break by character."""
    lines = []
    cur = ""
    for ch in text:
        trial = cur + ch
        if draw.textlength(trial, font=font) > max_width and cur:
            lines.append(cur)
            cur = ch
        else:
            cur = trial
    if cur:
        lines.append(cur)
    return lines


def draw_block(draw, x, y, lines, font, fill, max_width, leading=26):
    """Wrap and draw; returns the y after the last line."""
    for raw in lines:
        for line in wrap(draw, raw, font, max_width):
            draw.text((x, y), line, font=font, fill=fill)
            y += leading
    return y


def load(name):
    return Image.open(os.path.join(SRC_DIR, name)).convert("RGBA")


def zoom(im):
    return im.resize((CANVAS * Z, CANVAS * Z), Image.NEAREST)


def panel(size, label, sub=None, foot_line=True, border=PANEL):
    w, h = size
    pad_top = 46
    img = Image.new("RGBA", (w, h + pad_top), border)
    dr = ImageDraw.Draw(img)
    dr.rectangle([0, 0, w - 1, h + pad_top - 1], outline=(70, 70, 78, 255))
    dr.text((10, 6), label, font=FONT, fill=INK)
    if sub:
        dr.text((10, 28), sub, font=FONT_S, fill=DIM)
    if foot_line:
        y = pad_top + FOOT_ROW * Z
        dr.line([(0, y), (w, y)], fill=GREEN, width=2)
    return img, pad_top


def place(sheet, tile, x, y, pad_top, frame):
    sheet.alpha_composite(zoom(frame), (x, y + pad_top))
    return tile


def mirror(im):
    return im.transpose(Image.FLIP_LEFT_RIGHT)


def build_style_sheet():
    groups = [
        ("正面（down）", ["正面行走接触姿态.png", "正面行走下沉姿态.png", "正面行走上升姿态.png"]),
        ("背面（up）", ["背面行走接触姿态.png", "背面行走下沉姿态.png", "背面行走上升姿态.png"]),
        ("左行（left）", ["左行接触步态.png", "左行下沉步态.png", "左行跨步接触步态.png", "左行上升步态.png"]),
        ("右行（right）", ["右行接触步态.png", "右行下沉步态.png", "右行跨步接触步态.png", "右行上升步态.png"]),
    ]
    phase = ["接触", "下沉", "上升", "跨步接触"]
    cw = CANVAS * Z
    cols = 4
    header = 86
    row_h = cw + 82
    W = cols * cw + 40
    H = header + len(groups) * row_h + 210
    sheet = Image.new("RGBA", (W, H), BG)
    dr = ImageDraw.Draw(sheet)

    dr.text((20, 14), "ref-A  现有 14 张源素材总表（同一个人物，只做动作变化）", font=FONT_T, fill=INK)
    dr.text((20, 52), f"每格 64×64 画布 · {Z}× 放大 · 绿线 = 第 {FOOT_ROW} 行，脚底必须落在这条线上",
            font=FONT_S, fill=DIM)

    for gi, (gname, files) in enumerate(groups):
        y = header + gi * row_h
        dr.text((20, y + 4), gname, font=FONT, fill=AMBER)
        for ci, fn in enumerate(files):
            x = 20 + ci * cw
            frame = load(fn)
            sheet.alpha_composite(zoom(frame), (x, y + 30))
            dr.rectangle([x, y + 30, x + cw - 1, y + 30 + cw - 1], outline=(70, 70, 78, 255))
            gy = y + 30 + FOOT_ROW * Z
            dr.line([(x, gy), (x + cw, gy)], fill=GREEN, width=2)
            bad = fn.startswith("背面行走接触")
            dr.text((x + 4, y + 34 + cw), fn[:-4], font=FONT_S,
                    fill=(255, 120, 120, 255) if bad else DIM)
            if bad:
                dr.text((x + 4, y + 56 + cw), "实为正面，需重画 → 见 ref-C", font=FONT_S,
                        fill=(255, 120, 120, 255))

    # palette
    py = header + len(groups) * row_h + 20
    dr.text((20, py), "调色板（每帧都只用这 16 色，新图不要引入新颜色）", font=FONT, fill=AMBER)
    sw = 46
    for i, (hexv, rgb, name) in enumerate(PALETTE):
        x = 20 + (i % 8) * 150
        yy = py + 34 + (i // 8) * 74
        dr.rectangle([x, yy, x + sw - 1, yy + sw - 1], fill=rgb + (255,), outline=(90, 90, 98, 255))
        dr.text((x + sw + 8, yy + 2), hexv, font=FONT_S, fill=INK)
        dr.text((x + sw + 8, yy + 24), name, font=FONT_S, fill=DIM)

    path = os.path.join(OUT_DIR, "ref-A_style-sheet.png")
    sheet.convert("RGB").save(path)
    print("wrote", path, sheet.size)


def build_front_stride():
    cw = CANVAS * Z
    tiles = [
        ("现有：正面 接触", "双腿分开、双脚着地；这是要改的那一帧", load("正面行走接触姿态.png")),
        ("目标腿型（示意）", "把前后腿对调；只借腿型，头发/领结/裙褶方向照原图", mirror(load("正面行走接触姿态.png"))),
        ("现有：正面 下沉", "脚间距最小的一帧，用来对比幅度", load("正面行走下沉姿态.png")),
        ("现有：正面 上升", "单脚离地的一帧", load("正面行走上升姿态.png")),
    ]
    header = 96
    W = len(tiles) * cw + 40
    H = header + cw + 46 + 190
    sheet = Image.new("RGBA", (W, H), BG)
    dr = ImageDraw.Draw(sheet)
    dr.text((20, 14), "ref-B  待补：正面行走跨步接触姿态.png", font=FONT_T, fill=INK)
    dr.text((20, 54), "用途：让正面走路出现左右换脚。绿线 = 第 62 行脚底线。", font=FONT_S, fill=DIM)

    for i, (label, sub, frame) in enumerate(tiles):
        x = 20 + i * cw
        sheet.alpha_composite(zoom(frame), (x, header))
        dr.rectangle([x, header, x + cw - 1, header + cw - 1], outline=(70, 70, 78, 255))
        gy = header + FOOT_ROW * Z
        dr.line([(x, gy), (x + cw, gy)], fill=GREEN, width=2)
        dr.text((x + 6, header + cw + 6), label, font=FONT, fill=AMBER if i == 1 else INK)
        dr.text((x + 6, header + cw + 32), sub[:22], font=FONT_S, fill=DIM)

    note_y = header + cw + 80
    notes = [
        "第 2 格是镜像示意：只说明「哪条腿在前」，不是要照着镜像抄。头发分缝、领结、裙褶阴影一律照第 1 格的方向画。",
        "必须保持：同一个角色、同一套 16 色、同一发型（含呆毛）、同一白衬衫 + 红领结 + 藏青百褶裙 + 白袜 + 红玛丽珍鞋。",
        "允许变化：只有双腿的站位与手臂摆动。脸、头发轮廓、上半身轮廓尽量与第 1 格逐像素一致。",
    ]
    draw_block(dr, 20, note_y, notes, FONT_S, DIM, W - 40)

    path = os.path.join(OUT_DIR, "ref-B_front-stride.png")
    sheet.convert("RGB").save(path)
    print("wrote", path, sheet.size)


def build_back():
    cw = CANVAS * Z
    tiles = [
        ("现有：背面 下沉", "唯一可靠的背面站姿之一", load("背面行走下沉姿态.png"), INK),
        ("现有：背面 上升", "另一张可靠背面帧", load("背面行走上升姿态.png"), INK),
        ("现有：背面 接触（错）", "文件名写背面，实为正面，要整张替换", load("背面行走接触姿态.png"), (255, 120, 120, 255)),
        ("跨步接触 腿型（示意）", "由背面下沉镜像，只借腿型", mirror(load("背面行走下沉姿态.png")), AMBER),
    ]
    header = 96
    W = len(tiles) * cw + 40
    H = header + cw + 46 + 220
    sheet = Image.new("RGBA", (W, H), BG)
    dr = ImageDraw.Draw(sheet)
    dr.text((20, 14), "ref-C  待补：背面行走接触姿态.png（重画） + 背面行走跨步接触姿态.png", font=FONT_T, fill=INK)
    dr.text((20, 54), "用途：背面走路补回「双脚着地的接触相」，并让左右换脚。绿线 = 第 62 行脚底线。", font=FONT_S, fill=DIM)

    for i, (label, sub, frame, color) in enumerate(tiles):
        x = 20 + i * cw
        sheet.alpha_composite(zoom(frame), (x, header))
        dr.rectangle([x, header, x + cw - 1, header + cw - 1], outline=(70, 70, 78, 255))
        gy = header + FOOT_ROW * Z
        dr.line([(x, gy), (x + cw, gy)], fill=GREEN, width=2)
        dr.text((x + 6, header + cw + 6), label, font=FONT, fill=color)
        dr.text((x + 6, header + cw + 32), sub[:22], font=FONT_S, fill=DIM)

    note_y = header + cw + 80
    notes = [
        "背面 = 只有后脑勺，完全看不到眼睛、鼻子、领结正面。现有第 3 格露出了眼睛和领结，就是错的。",
        "背面接触：双腿分开到最大、双脚都着地、身体处于最高点。发型下摆要像第 1 格那样呈自然波浪，不要画成平切。",
        "背面跨步接触：在第 1 格的基础上把前后腿对调（第 4 格是腿型示意）。裙摆、头发、白袖口轮廓保持第 1 格。",
        "顺序建议：先画好新的「背面接触」，再以它为基准对调腿得到「背面跨步接触」，这样两张的头发和裙子一定同源。",
    ]
    draw_block(dr, 20, note_y, notes, FONT_S, DIM, W - 40)

    path = os.path.join(OUT_DIR, "ref-C_back-contact.png")
    sheet.convert("RGB").save(path)
    print("wrote", path, sheet.size)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    build_style_sheet()
    build_front_stride()
    build_back()


if __name__ == "__main__":
    main()
