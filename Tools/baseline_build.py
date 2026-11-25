"""生成「基准图 + 色板」v1（只写 Art/Baseline/，绝不触碰 Assets/ 下任何资产）。

做四件事：
  1. 从仓库实测的 down/up 16 色出发，收敛出 16 主色 + 6 扩展色；
  2. 生成色板对照图 PNG、.gpl、palette_v1.json、C# 常量；
  3. 生成四向 idle 基准帧（64×64、脚底第 62 行、身高 61px、alpha 二值、只用主色板），
     并导出 .aseprite（自写 ASE v1.3 编码器）；
  4. 生成 8× 放大对照图（带头顶线/脚底线/中心线）与 640×480 比例示意。

色彩口径：全程 sRGB 直通，不做 ICC / 伽马变换；最近色用 CIE Lab 距离。

用法：
    python Tools/baseline_build.py
"""

import json
import os
import struct
import sys
import zlib

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"_backup_player_pack_20261109\大创项目\Assets\Art\New2_0\Characters\Home\New\PinkPlayer\Frames"
OUT = os.path.join("Art", "Baseline")
ROOM = r"Assets\Art\Pixel\Generated\HomeRooms\room_living.png"

TARGET_H = 61          # 60–64 区间取中，PPU 34 → 1.794 世界单位
FOOT_ROW = 62          # 脚底最低实心行（0 起算）
CANVAS = 64
CENTER = 31.5          # 64 宽画布的水平中心（x0+x1 应等于 63）

# ---------------------------------------------------------------- 色板定义
# 主色 16：角色 10 + 环境/UI 6，全部来自仓库实测色值（见 Docs/ArtBaseline_v1.md 表 1/表 2）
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
    ("#F0D9A5", "UI 纸张主色", "环境"),
    ("#342216", "墨色文字 / 深木描边", "环境"),
    ("#6D3E24", "木料中色（UI 框）", "环境"),
    ("#E2B24C", "铜金（描边 / 强调）", "环境"),
    ("#C8A47E", "地板 / 墙面暖棕", "环境"),
    ("#4F8061", "成功绿 / 植物", "环境"),
]
EXT = [
    ("#4A148C", "外描边深紫：仅 1px 外轮廓，不得用于内部", "描边"),
    ("#FFE5B8", "纸面受光边 / 发顶高光，单帧 ≤8 px", "高光"),
    ("#D7D1DE", "眼白与衬衫受光，单帧 ≤8 px", "高光"),
    ("#A0453E", "警示红：仅警告图标与负面数值", "警示"),
    ("#9A6235", "UI 木框受光边 / 家具受光面，1px", "高光"),
    ("#9E8CA4", "灰紫：仅“疲惫/低落”表情的眼部阴影，≤10 px", "表情"),
]


def to_rgb(h):
    h = h.lstrip("#")
    return [int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)]


def hexs(rgb):
    return "#%02X%02X%02X" % tuple(int(v) for v in rgb)


def rgb2lab(rgb):
    c = np.array(rgb, dtype=np.float64) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = c.dot(m.T) * 100.0 / np.array([95.047, 100.0, 108.883])
    f = lambda t: np.where(t > 0.008856, np.cbrt(t), 7.787 * t + 16.0 / 116)
    fx, fy, fz = f(xyz[..., 0]), f(xyz[..., 1]), f(xyz[..., 2])
    return np.stack([116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)], axis=-1)


PAL_HEX = [c for c, _, _ in MAIN]
PAL_RGB = np.array([to_rgb(c) for c in PAL_HEX], dtype=np.int32)
PAL_LAB = rgb2lab(PAL_RGB)


def font(size):
    for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf"):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


# ---------------------------------------------------------------- 色板产物
def build_swatch(path):
    """色板对照图：每色 64×64 色块 + hex + 用途（两行内折行）。"""
    cell, col_w, gap = 64, 168, 18
    cols = 4
    n_main, n_ext = len(MAIN), len(EXT)
    rows_main = (n_main + cols - 1) // cols
    rows_ext = (n_ext + cols - 1) // cols
    row_h = cell + 42
    title_h = 34
    W = cols * col_w + (cols + 1) * gap
    H = title_h + rows_main * row_h + title_h + rows_ext * row_h + gap
    canvas = Image.new("RGB", (W, H), (250, 247, 240))
    d = ImageDraw.Draw(canvas)
    f_title = font(18)
    f_hex = font(14)
    f_use = font(12)

    SHORT = ["描边 / 最深", "冷灰 / 衬衫阴影", "头发最深", "头发暗部", "头发中调 / 布料阴影",
             "裙子主色 / 发亮部", "头发亮面", "肤色", "衬衫白 / 眼白", "袜 / 鞋 / 发饰红",
             "UI 纸张", "墨色文字 / 深木", "木料中色（UI 框）", "铜金 / 强调", "地板 / 墙面", "成功绿 / 植物"]
    SHORT_EXT = ["外描边（仅 1px 轮廓）", "纸面 / 发顶高光", "眼白 / 衬衫受光",
                 "警示红（仅警告）", "木框受光边", "疲惫表情眼部阴影"]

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

    y = title_h
    d.text((gap, 8), "主色板 16 色（PALETTE v1 · 2026-11-09）", fill=(52, 34, 22), font=f_title)
    for i, (hx, _use, _grp) in enumerate(MAIN):
        r, c = divmod(i, cols)
        x = gap + c * (col_w + gap)
        yy = y + r * row_h
        d.rectangle([x, yy, x + cell - 1, yy + cell - 1], fill=tuple(to_rgb(hx)))
        d.rectangle([x - 1, yy - 1, x + cell, yy + cell], outline=(196, 186, 172))
        d.text((x, yy + cell + 3), hx, fill=(30, 22, 18), font=f_hex)
        wrap(x, yy + cell + 20, col_w - 4, SHORT[i], (90, 74, 60), f_use)
    y2 = y + rows_main * row_h + title_h
    d.text((gap, y2 - title_h + 6), "扩展色 6 个（仅限各自标注的唯一用途）", fill=(122, 40, 36), font=f_title)
    for i, (hx, _use, kind) in enumerate(EXT):
        r, c = divmod(i, cols)
        x = gap + c * (col_w + gap)
        yy = y2 + r * row_h
        d.rectangle([x, yy, x + cell - 1, yy + cell - 1], fill=tuple(to_rgb(hx)))
        d.rectangle([x - 1, yy - 1, x + cell, yy + cell], outline=(196, 186, 172))
        d.text((x, yy + cell + 3), hx + " [" + kind + "]", fill=(100, 30, 26), font=f_hex)
        wrap(x, yy + cell + 20, col_w - 4, SHORT_EXT[i], (110, 70, 60), f_use)
    canvas.save(path)
    return canvas.size


def build_gpl(path):
    lines = ["GIMP Palette", "Name: StudentGrowth ArtBaseline v1", "Columns: 4", "#",
             "# 主色 16"]
    for hx, use, grp in MAIN:
        r, g, b = to_rgb(hx)
        lines.append("%3d %3d %3d\t%s" % (r, g, b, "%02X%02X%02X %s" % (r, g, b, use)))
    lines.append("# 扩展色 6")
    for hx, use, kind in EXT:
        r, g, b = to_rgb(hx)
        lines.append("%3d %3d %3d\t%s" % (r, g, b, "%02X%02X%02X [%s] %s" % (r, g, b, kind, use)))
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")


def build_json(path):
    data = {
        "name": "StudentGrowth ArtBaseline v1",
        "date": "2026-11-09",
        "colorSpace": "sRGB 直通，无 ICC/伽马转换",
        "main": [{"hex": hx, "rgb": to_rgb(hx), "use": use, "group": grp} for hx, use, grp in MAIN],
        "ext": [{"hex": hx, "rgb": to_rgb(hx), "use": use, "kind": kind} for hx, use, kind in EXT],
        "ppu": 34,
        "baseline": {"canvas": [64, 64], "height": TARGET_H, "footRow": FOOT_ROW},
    }
    json.dump(data, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


def build_cs(path):
    out = ["// StudentGrowth 美术基准色板 v1（2026-11-09）",
           "// 由 Tools/baseline_build.py 生成；色值为 sRGB 直通，未做任何色彩空间转换。",
           "// 规则：新资产只准取本表颜色；扩展色仅限注释里写明的唯一用途。",
           "public static class ArtPaletteV1",
           "{"]
    names = ["InkDeep", "LineGrey", "HairDeep", "HairDark", "HairMid", "PinkMid", "PinkLight",
             "Skin", "White", "Red", "Paper", "Ink", "WoodMid", "Gold", "Floor", "Green"]
    out.append("    // ---- 主色 16 ----")
    for (hx, use, _grp), nm in zip(MAIN, names):
        out.append("    public const string %-11s = \"%s\"; // %s" % (nm, hx, use))
    out.append("    // ---- 扩展色 6（仅限各自唯一用途）----")
    enames = ["OutlinePurple", "PaperHighlight", "CoolHighlight", "WarningRed", "WoodLight", "TiredGrey"]
    for (hx, use, kind), nm in zip(EXT, enames):
        out.append("    public const string %-13s = \"%s\"; // [%s] %s" % (nm, hx, kind, use))
    out.append("}")
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")


# ---------------------------------------------------------------- 几何处理
def crop_bbox(a):
    op = a[:, :, 3] >= 128
    ys, xs = np.where(op)
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def insert_seams(a, target, axis):
    """在梯度最小的接缝处复制一行/一列（内容感知拉伸），直到目标尺寸。

    只在「被复制的那一行/列本身含实心像素」的接缝上操作，否则等于加空白。
    """
    while a.shape[axis] < target:
        n = a.shape[axis]
        best = None
        for i in range(1, n):
            if axis == 0:
                cur, prev = a[i], a[i - 1]
                nxt = a[i + 1] if i + 1 < n else None
                pp = a[i - 2] if i >= 2 else None
            else:
                cur, prev = a[:, i], a[:, i - 1]
                nxt = a[:, i + 1] if i + 1 < n else None
                pp = a[:, i - 2] if i >= 2 else None
            if (cur[:, 3] > 0).sum() < 2:      # 只有透明像素的接缝 → 拉伸无意义
                continue
            if pp is not None and np.array_equal(cur, pp):
                continue
            if nxt is not None and np.array_equal(cur, nxt):
                continue
            cost = float(np.abs(cur.astype(np.int32) - prev.astype(np.int32)).sum())
            if best is None or cost < best[0]:
                best = (cost, i)
        if best is None:
            raise RuntimeError("找不到可插入的接缝")
        i = best[1]
        if axis == 0:
            a = np.concatenate([a[:i], a[i - 1:i], a[i:]], axis=0)
        else:
            a = np.concatenate([a[:, :i], a[:, i - 1:i], a[:, i:]], axis=1)
    return a


def quantize(a):
    """每个实心像素取 Lab 最近的主色；alpha 二值化。"""
    out = a.copy()
    op = out[:, :, 3] >= 128
    out[:, :, 3] = np.where(op, 255, 0).astype(np.uint8)
    rgb = out[:, :, :3][op].astype(np.int32)
    lab = rgb2lab(rgb)
    idx = np.empty(len(rgb), dtype=np.int16)
    step = 20000
    for s in range(0, len(rgb), step):
        d = ((lab[s:s + step, None, :] - PAL_LAB[None, :, :]) ** 2).sum(-1)
        idx[s:s + step] = d.argmin(1)
    out[:, :, :3][op] = PAL_RGB[idx]
    return out


def normalize_frame(path, report):
    src = np.array(Image.open(path).convert("RGBA"), dtype=np.uint8)
    op = src[:, :, 3] >= 128
    ys, xs = np.where(op)
    h0 = int(ys.max() - ys.min() + 1)
    w0 = int(xs.max() - xs.min() + 1)
    a = crop_bbox(src)

    # 等比拉伸：高→61，宽按同系数取最近偶数（保证 x0+x1=63 可行整数居中）
    s = TARGET_H / float(h0)
    w_t = int(round(w0 * s))
    if w_t % 2 == 1:
        w_t += 1
    a = insert_seams(a, TARGET_H, 0)
    a = insert_seams(a, w_t, 1)

    a = quantize(a)
    a, changed = normalize_outline(a, to_rgb("#1C0F1B"))
    h, w = a.shape[0], a.shape[1]
    out = np.zeros((CANVAS, CANVAS, 4), dtype=np.uint8)
    x0 = 32 - w // 2
    y0 = FOOT_ROW - h + 1
    out[y0:y0 + h, x0:x0 + w] = a

    report.append(dict(src=os.path.basename(path), src_size=[w0, h0],
                       height=h, width=w, top=y0, bottom=FOOT_ROW,
                       x0=x0, x1=x0 + w - 1, center=(x0 + x0 + w - 1) / 2.0,
                       outline_normalized=changed))
    return out


def outline_stats(a):
    """返回 (边界像素数, {颜色: 像素数})。边界 = 实心且 4 邻中至少一个透明。"""
    op = a[:, :, 3] >= 128
    pad = np.zeros((op.shape[0] + 2, op.shape[1] + 2), dtype=bool)
    pad[1:-1, 1:-1] = op
    inner = pad[1:-1, 1:-1]
    nb_transparent = (~pad[:-2, 1:-1]) | (~pad[2:, 1:-1]) | (~pad[1:-1, :-2]) | (~pad[1:-1, 2:])
    boundary = inner & nb_transparent
    cols = {}
    rgb = a[:, :, :3]
    for r, g, b in rgb[boundary]:
        k = (int(r) << 16) | (int(g) << 8) | int(b)
        cols[k] = cols.get(k, 0) + 1
    return int(boundary.sum()), {hexs([k >> 16, (k >> 8) & 255, k & 255]): v for k, v in
                                 sorted(cols.items(), key=lambda x: -x[1])}


def normalize_outline(a, color):
    """外轮廓第 1 px 强制为 color（描边归一）。返回 (新图, 被改像素数)。"""
    op = a[:, :, 3] >= 128
    pad = np.zeros((op.shape[0] + 2, op.shape[1] + 2), dtype=bool)
    pad[1:-1, 1:-1] = op
    nb_transparent = (~pad[:-2, 1:-1]) | (~pad[2:, 1:-1]) | (~pad[1:-1, :-2]) | (~pad[1:-1, 2:])
    boundary = pad[1:-1, 1:-1] & nb_transparent
    out = a.copy()
    cur = out[:, :, :3][boundary]
    changed = int((np.abs(cur.astype(np.int32) - np.array(color)).sum(1) > 0).sum())
    out[:, :, :3][boundary] = color
    return out, changed


# ---------------------------------------------------------------- ASE 写出
def write_aseprite(path, frames, layer_names, w=64, h=64):
    """自写 ASE v1.3（32bit RGBA）。frames = [ndarray(h,w,4) ...]，每层同帧同尺寸。"""
    n_frames = len(frames)
    # 头部 128 字节
    header = bytearray(128)
    struct.pack_into("<IHHHH", header, 0, 0, 0xA5E0, n_frames, w, h)   # size 稍后回填
    struct.pack_into("<H", header, 12, 32)          # color depth RGBA
    struct.pack_into("<I", header, 14, 1)           # flags: layer opacity valid
    struct.pack_into("<H", header, 18, 100)         # speed (deprecated)
    struct.pack_into("<B", header, 28, 0)           # transparent index
    struct.pack_into("<HBBhhHH", header, 32, 0, 1, 1, 0, 0, 0, 0)
    body = bytearray()
    for fi, frame in enumerate(frames):
        # 帧头 16 字节
        frame_start = len(body)
        body += b"\x00" * 16
        chunks = 0
        # layer chunk 0x2004
        for li, lname in enumerate(layer_names):
            ld = bytearray(16)
            struct.pack_into("<HHHHHHB", ld, 0, 1, 0, 0, w, h, 0, 255)
            ld += lname.encode("utf-8") + b"\x00"
            body += struct.pack("<IH", 6 + len(ld), 0x2004) + bytes(ld)
            chunks += 1
        # 每层一个 cel（第 0 层放实际图，其余层留空）
        for li in range(len(layer_names)):
            if li == 0:
                comp = zlib.compress(frame.tobytes(), 9)
                cel = struct.pack("<hhhBH", li, 0, 0, 255, 2) + struct.pack("<HH", w, h) + comp
            else:
                cel = struct.pack("<hhhBH", li, 0, 0, 255, 0) + struct.pack("<HH", 0, 0)
            body += struct.pack("<IH", 6 + len(cel), 0x2005) + cel
            chunks += 1
        # 回填帧头：size / magic / 旧块数 / 时长 / 保留2字节 / 新块数
        struct.pack_into("<IHHHH", body, frame_start, len(body) - frame_start, 0xF1FA, 0, 150, 0)
        struct.pack_into("<I", body, frame_start + 12, chunks)
    header[0:4] = struct.pack("<I", 128 + len(body))
    open(path, "wb").write(bytes(header) + bytes(body))


# ---------------------------------------------------------------- 出图
def build_compare_x8(frames, path):
    zoom = 8
    pad = 24
    label_h = 58
    panel_w = CANVAS * zoom
    W = len(frames) * panel_w + (len(frames) + 1) * pad
    H = panel_w + label_h + pad * 2 + 26
    canvas = Image.new("RGB", (W, H), (250, 247, 240))
    d = ImageDraw.Draw(canvas)
    f_small = font(14)
    f_label = font(15)
    d.text((pad, 8), "基准图 8× ｜ 灰线=头顶线(y=%d)  绿线=脚底线(y=%d)  洋红线=水平中心(x=%.1f)" %
           (FOOT_ROW - TARGET_H + 1, FOOT_ROW, CENTER), fill=(52, 34, 22), font=f_small)
    for i, (name, frg, meta) in enumerate(frames):
        x = pad + i * (panel_w + pad)
        y = 34
        big = Image.fromarray(frg, "RGBA").resize((panel_w, panel_w), Image.NEAREST)
        bg = Image.new("RGB", (panel_w, panel_w), (255, 255, 255))
        bg.paste(big, (0, 0), big)
        d2 = ImageDraw.Draw(bg)
        top_y = (FOOT_ROW - meta["height"] + 1) * zoom
        d2.line([(0, top_y), (panel_w - 1, top_y)], fill=(120, 120, 120), width=2)
        d2.line([(0, FOOT_ROW * zoom), (panel_w - 1, FOOT_ROW * zoom)], fill=(60, 150, 90), width=2)
        cx = int(round(CENTER * zoom)) + zoom // 2
        d2.line([(cx, 0), (cx, panel_w - 1)], fill=(230, 70, 140), width=2)
        canvas.paste(bg, (x, y))
        d.text((x, y + panel_w + 8), "%s  身高 %d px  宽 %d px" % (name, meta["height"], meta["width"]),
               fill=(30, 22, 18), font=f_label)
        d.text((x, y + panel_w + 28), "脚底 y=%d  x0=%d  x1=%d" % (meta["bottom"], meta["x0"], meta["x1"]),
               fill=(90, 74, 60), font=f_small)
    canvas.save(path)
    return canvas.size


def build_room_preview(frames, path, ppu=34):
    """640×480 比例示意：只用主色板画的示意房间，1 屏幕 px = 1/ppu 世界单位。"""
    W, H = 640, 480
    C = {k: tuple(to_rgb(k)) for k in ("#C8A47E", "#6D3E24", "#342216", "#1C0F1B", "#E2B24C",
                                       "#F0D9A5", "#4F8061", "#B33843")}
    canvas = Image.new("RGB", (W, H), C["#342216"])
    d = ImageDraw.Draw(canvas)
    floor_y, wall_y = 330, 132          # 地面线 / 墙顶
    # 地板：横向砖缝
    d.rectangle([0, floor_y, W, H], fill=C["#C8A47E"])
    for yy in range(floor_y, H, 24):
        d.line([(0, yy), (W, yy)], fill=C["#6D3E24"])
    for xx in range(0, W, 48):
        d.line([(xx, floor_y), (xx, H)], fill=C["#6D3E24"])
    # 墙面
    d.rectangle([0, wall_y, W, floor_y], fill=C["#6D3E24"])
    d.rectangle([0, wall_y, W, wall_y + 6], fill=C["#342216"])
    # 门（2.5 世界单位 = 85 px，与场景 door 160px@64PPU 同高）
    door_w = int(round(2.5 * ppu))
    door_h = int(round(2.5 * ppu))
    dx0 = 430
    dy1 = floor_y + 6
    d.rectangle([dx0, dy1 - door_h, dx0 + door_w, dy1], fill=C["#F0D9A5"],
                outline=C["#1C0F1B"], width=2)
    d.rectangle([dx0 + 12, dy1 - door_h + 12, dx0 + door_w - 12, dy1 - 12], outline=C["#342216"])
    d.ellipse([dx0 + door_w - 24, dy1 - door_h // 2 - 5, dx0 + door_w - 16, dy1 - door_h // 2 + 3],
              fill=C["#E2B24C"])
    # 玩家：down 帧 1:1 贴图（PPU 34 下 61 px = 1.794 单位）
    down = Image.fromarray(frames[0][1], "RGBA")
    px = 200
    py = floor_y - FOOT_ROW
    d.rectangle([px + 13, py + FOOT_ROW - 2, px + 51, py + FOOT_ROW], fill=C["#1C0F1B"])
    canvas.paste(down, (px, py), down)

    f = font(15)
    f2 = font(13)
    # 标线
    d.line([(px - 16, py + (FOOT_ROW - TARGET_H + 1)), (px - 16, py + FOOT_ROW - 2)],
           fill=C["#B33843"], width=2)
    d.text((px - 96, py + 16), "人物 %.2f 单位" % (TARGET_H / float(ppu)), fill=C["#F0D9A5"], font=f2)
    d.text((px - 96, py + 32), "身高 %d px" % TARGET_H, fill=C["#F0D9A5"], font=f2)
    d.line([(dx0 - 10, dy1 - door_h), (dx0 - 10, dy1)], fill=C["#4F8061"], width=2)
    d.text((dx0 + door_w + 10, dy1 - door_h - 4), "门 2.5 单位", fill=C["#F0D9A5"], font=f2)
    d.text((dx0 + door_w + 10, dy1 - door_h + 12), "= %d px" % door_h, fill=C["#F0D9A5"], font=f2)
    d.text((14, 12), "640×480 比例示意 ｜ PPU %d ｜ 1 屏幕 px = 1/34 世界单位" % ppu, fill=C["#F0D9A5"], font=f)
    d.text((14, 34), "人物 %d px ÷ %d = %.3f 单位；门 %d px ÷ 64(旧PPU) = 2.5 单位" %
           (TARGET_H, ppu, TARGET_H / float(ppu), int(round(2.5 * 64))), fill=C["#F0D9A5"], font=f2)
    d.rectangle([0, H - 26, W, H], fill=C["#342216"])
    d.text((14, H - 22), "示意房间由主色板色值绘制，仅表比例关系，非最终美术稿", fill=C["#F0D9A5"], font=f2)
    canvas.save(path)
    return canvas.size


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(os.path.join(OUT, "frames"), exist_ok=True)

    print("色板对照图 …")
    print("  ", build_swatch(os.path.join(OUT, "palette_v1_swatch.png")))
    build_gpl(os.path.join(OUT, "palette_v1.gpl"))
    build_json(os.path.join(OUT, "palette_v1.json"))
    build_cs(os.path.join(OUT, "StudentGrowthPalette.cs.txt"))

    report = []
    frames = []
    for name, f in (("DOWN", "pink_player_down_idle.png"), ("UP", "pink_player_up_idle.png"), ("LEFT", "pink_player_left_idle.png")):
        norm = normalize_frame(os.path.join(SRC, f), report)
        frames.append((name, norm, report[-1]))
        Image.fromarray(norm, "RGBA").save(os.path.join(OUT, "frames", "player_idle_%s.png" % name.lower()))

    # RIGHT = LEFT 整向镜像（禁止单独画）
    left = frames[2][1]
    right = np.ascontiguousarray(left[:, ::-1])
    meta_r = dict(report[2])
    meta_r["src"] = "mirror(left)"
    report.append(meta_r)
    frames.append(("RIGHT (mirror of LEFT)", right, meta_r))
    Image.fromarray(right, "RGBA").save(os.path.join(OUT, "frames", "player_idle_right.png"))

    # 帧条 + aseprite
    strip = np.zeros((CANVAS, CANVAS * 4, 4), dtype=np.uint8)
    for i, (_, fr, _m) in enumerate(frames):
        strip[:, i * CANVAS:(i + 1) * CANVAS] = fr
    Image.fromarray(strip, "RGBA").save(os.path.join(OUT, "player_idle_baseline.png"))
    write_aseprite(os.path.join(OUT, "player_idle_baseline.aseprite"),
                   [fr for _, fr, _m in frames], ["player"])

    print("  8x 对照图 …", build_compare_x8(frames, os.path.join(OUT, "player_idle_baseline_x8.png")))
    print("  比例示意图 …", build_room_preview(frames, os.path.join(OUT, "room_scale_preview_640x480.png")))

    # 验收指标
    print("\n=== 基准帧实测 ===")
    for name, fr, meta in frames:
        b, oc = outline_stats(fr)
        alpha_vals = sorted(int(v) for v in np.unique(fr[:, :, 3]))
        rgb = fr[:, :, :3][fr[:, :, 3] == 255]
        key = (rgb[:, 0].astype(np.int32) << 16) | (rgb[:, 1].astype(np.int32) << 8) | rgb[:, 2].astype(np.int32)
        cols = sorted(int(k) for k in np.unique(key))
        notin = [hexs([c >> 16, (c >> 8) & 255, c & 255]) for c in cols
                 if [c >> 16, (c >> 8) & 255, c & 255] not in PAL_RGB.tolist()]
        print("%-22s 身高=%d 宽=%d top=%d bottom=%d x=[%d..%d] center=%.1f alpha=%s 色数=%d 板外=%s"
              % (name, meta["height"], meta["width"], meta["top"], meta["bottom"], meta["x0"], meta["x1"],
                 meta["center"], alpha_vals, len(cols), notin))
        print("     描边像素 %d 种：%s" % (len(oc), json.dumps(oc, ensure_ascii=False)))
        print("     用色：%s" % " ".join(hexs([c >> 16, (c >> 8) & 255, c & 255]) for c in cols))

    json.dump({"frames": report, "palette": {"main": MAIN, "ext": EXT}},
              open(os.path.join(OUT, "baseline_report.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
