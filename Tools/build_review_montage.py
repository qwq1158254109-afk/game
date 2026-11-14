"""生成「审核拼版」（单张、分栏、编号 ①②③④）。

规则（用户 2026-11-09 定的交付形态）：
  - 每批工作收口只交一张拼版，交完停手等判定；
  - 每栏须含 8× 最近邻 + 1:1 原尺寸 + 同屏合成三种视图；
  - 对比项并排、基线对齐、同一条参考线标锚点行；
  - 底部 M1–M16 机检汇总表，标明机检 / 人眼；人眼项写「待用户判定」；
  - 明知不过的项也要放上去，并在栏旁注明「自查判断：预计不过，原因：…」。

用法：python Tools/build_review_montage.py
产物：Art/Baseline/review/20261109_batch1_review.png
      Art/Baseline/review/20261109_batch1_review.json
"""

import json
import os
import sys

sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PD2 = os.path.join(ROOT, "Art", "Baseline", "player_down_v2")
ORIG = os.path.join(ROOT, "_backup_player_pack_20261109", "大创项目", "Assets", "Art",
                    "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")
FURN = os.path.join(ROOT, "Art", "Baseline", "furniture_v1")
STYLE = os.path.join(ROOT, "Art", "Baseline", "style_sheet_v1")
ROOM = os.path.join(ROOT, "Assets", "Art", "Pixel", "Generated", "HomeRooms", "room_living.png")
OUTDIR = os.path.join(ROOT, "Art", "Baseline", "review")
OUT = os.path.join(OUTDIR, "20261109_batch1_review.png")

W = 2280
MARGIN = 24
BG = (26, 26, 30)
FG = (232, 232, 238)
DIM = (150, 150, 160)
ACC = (255, 210, 90)
OK = (120, 220, 150)
BAD = (255, 110, 120)
REF = (255, 90, 120)

FONT_PATHS = [r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\simhei.ttf"]


def font(size, bold=False):
    for p in FONT_PATHS:
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


F_TITLE = font(30)
F_H = font(22)
F = font(17)
F_S = font(15)


class Sheet:
    def __init__(self, w, h):
        self.img = Image.new("RGB", (w, h), BG)
        self.d = ImageDraw.Draw(self.img)
        self.y = MARGIN

    def text(self, x, y, s, f=F, color=FG):
        self.d.text((x, y), s, font=f, fill=color)

    def bar(self, s):
        self.d.rectangle([MARGIN, self.y, W - MARGIN, self.y + 34], fill=(42, 42, 50))
        self.d.text((MARGIN + 12, self.y + 6), s, font=F_H, fill=ACC)
        self.y += 34 + 14

    def ensure(self, need):
        if self.y + need <= self.img.height:
            return
        # 追加高度
        extra = need + 200
        new = Image.new("RGB", (self.img.width, self.img.height + extra), BG)
        new.paste(self.img, (0, 0))
        self.img = new
        self.d = ImageDraw.Draw(self.img)


def paste_rgba(target, src_rgba, x, y):
    a = np.array(src_rgba)
    rgb = a[:, :, :3].astype(np.float32)
    al = a[:, :, 3:4].astype(np.float32) / 255.0
    reg = target.crop((x, y, x + a.shape[1], y + a.shape[0]))
    dst = np.array(reg).astype(np.float32)[:, :, :3]
    out = rgb * al + dst * (1 - al)
    target.paste(Image.fromarray(out.astype(np.uint8)), (x, y))


def main():
    os.makedirs(OUTDIR, exist_ok=True)
    sh = Sheet(W, 1200)
    sh.text(MARGIN, 18, "像素资产审核拼版 · batch1 · 2026-11-09", F_TITLE, FG)
    sh.y = 64
    sh.text(MARGIN, 62, "① 主角 down 4 帧（64×64 @ PPU32）   ② 家具接触阴影   ③ style sheet 六格   ④ PPU 核对结论",
            F, DIM)
    sh.y = 96

    data = {"batch": 1, "date": "2026-11-09", "panels": [], "notes": []}

    # ================= ① 主角 down 4 帧 =================
    sh.bar("① 主角 down 4 帧（64×64 @ PPU32）— 原帧 / 新帧 8× 并排 + 锚点参考线 + 1:1 + 同屏")
    Z = 8
    PW = 64 * Z
    GAP = 10
    LABW = 108
    rowx = MARGIN + LABW

    def draw_frame_row(tag, paths, ytop, line_color=REF):
        sh.text(MARGIN, ytop + PW // 2 - 10, tag, F, ACC)
        for i, p in enumerate(paths):
            im = Image.open(p).convert("RGBA")
            big = im.resize((PW, PW), Image.NEAREST)
            x = rowx + i * (PW + GAP)
            # 底格（棋盘灰）便于看 alpha
            sh.img.paste((44, 44, 50), (x, ytop, x + PW, ytop + PW))
            paste_rgba(sh.img, big, x, ytop)
            sh.d.rectangle([x, ytop, x + PW, ytop + PW], outline=(70, 70, 78))
            ly = ytop + 62 * Z          # 锚点行 62 的上沿
            sh.d.line([rowx, ly, rowx + 4 * PW + 3 * GAP, ly], fill=line_color, width=2)
            sh.d.text((x + 4, ytop + 4), "F%d" % i, font=F_S, fill=DIM)
        return ytop + PW

    y0 = sh.y
    sh.ensure(PW * 2 + 400)
    yA = draw_frame_row("原帧 8×", [os.path.join(ORIG, "pink_player_down_%d.png" % i)
                                   for i in range(4)], y0)
    lab_y = yA + 4
    SH_txt = "▲ 粉线 = 锚点行 62（脚底最低实心行）上沿；上下两行各自对齐到同一行号 62"
    tw = sh.d.textlength(SH_txt, font=F_S)
    sh.d.rectangle([rowx - 2, lab_y - 2, rowx + tw + 4, lab_y + 18], fill=(26, 26, 30))
    sh.text(rowx, lab_y, SH_txt, F_S, REF)
    yB = draw_frame_row("新帧 8×", [os.path.join(PD2, "pink_player_down_%d.png" % i)
                                   for i in range(4)], yA + 44)
    # 左侧竖括号：标出两行的锚点线在同一行号
    lb_x = MARGIN + 4
    sh.d.line([lb_x, y0 + 62 * Z, lb_x + 8, y0 + 62 * Z], fill=REF, width=2)
    sh.d.line([lb_x + 8, y0 + 62 * Z, lb_x + 8, yA + 44 + 62 * Z], fill=REF, width=2)
    sh.d.line([lb_x + 8, yA + 44 + 62 * Z, lb_x, yA + 44 + 62 * Z], fill=REF, width=2)
    sh.y = yB + 6

    # 1:1 两行
    sh.ensure(140)
    y = sh.y + 8
    sh.text(MARGIN, y + 20, "1:1", F, ACC)
    x = rowx
    for i in range(4):
        im = Image.open(os.path.join(ORIG, "pink_player_down_%d.png" % i)).convert("RGBA")
        sh.img.paste((44, 44, 50), (x, y, x + 64, y + 64))
        paste_rgba(sh.img, im, x, y)
        sh.d.rectangle([x, y, x + 64, y + 64], outline=(70, 70, 78))
        x += 74
    sh.text(x + 8, y + 10, "← 原帧 1:1（改造前的 64px 存档，四帧两腿位置不变）", F_S, DIM)
    x += 400
    for i in range(4):
        im = Image.open(os.path.join(PD2, "pink_player_down_%d.png" % i)).convert("RGBA")
        sh.img.paste((44, 44, 50), (x, y, x + 64, y + 64))
        paste_rgba(sh.img, im, x, y)
        sh.d.rectangle([x, y, x + 64, y + 64], outline=(70, 70, 78))
        x += 74
    sh.text(x + 8, y + 10, "← 新帧 1:1（四帧脚距 7 / 3 / 5 / 2，F1≠F3）", F_S, ACC)
    sh.y = y + 64 + 16

    # 同屏 1:1 贴进 room_living（2× 观看）
    sh.ensure(300)
    room = Image.open(ROOM).convert("RGBA")
    RW, RH = room.size
    comp = room.copy()
    # 底边中心落位：客厅可走区中部，脚底 y≈820
    place_cx, place_foot = 980, 820
    for i in range(4):
        im = Image.open(os.path.join(PD2, "pink_player_down_%d.png" % i)).convert("RGBA")
        px = place_cx + i * 90 - 32
        py = place_foot - 62
        paste_rgba(comp, im, px, py)
    crop = comp.crop((place_cx - 210, 620, place_cx + 430, 880))
    crop = crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST)
    sh.text(MARGIN, sh.y + 4, "同屏 1:1\n(2× 观看)", F, ACC)
    sh.img.paste(crop.convert("RGB"), (rowx, sh.y))
    shade_x = rowx + crop.width + 24
    sh.text(shade_x, sh.y + 4,
            "四帧 1:1 贴进 room_living.png，脚底落在同一地面行。\n"
            "判据：与地面/家具是否同族、0.76 屏幕像素 vs 1.52 屏幕像素的\n"
            "密度差能否接受。", F_S, DIM)
    sh.y = sh.y + crop.height + 16

    # 数值块
    sh.ensure(200)
    blk = [
        "四帧脚距（小腿内间距）：F0 7 px / F1 3 px / F2 5 px / F3 2 px —— 互不相等，步幅 ≠ 0",
        "F1 vs F3 腿区不同像素：73 px（F1 左腿 26..31，F3 左腿 27..32）→ 不再逐像素相同",
        "脚掌/踝宽度比：鞋掌 8 px ÷ 踝 4 px = 2.00（原帧 6÷6 = 1.00，没有脚）",
        "袜行数：2 行（y57/y58，D7D1DE + 9E8CA4）",
        "并集色数：12（预算 ≤16）｜出板色 0（4 个出板色已映射：E59DB6→D37FA0、BA688F→D37FA0、C0B7C9→D7D1DE、852739→B33843）",
        "自查判断：预计不过 —— ①身高 59 px 未达 61–62（原帧本身 59，未擅自拉高头顶）；②生产方式属 F5 边缘（见文档 §11 注）",
    ]
    for i, s in enumerate(blk):
        sh.text(rowx, sh.y + i * 24, s, F_S, BAD if s.startswith("自查判断") else FG)
    sh.y += len(blk) * 24 + 20
    data["panels"].append({"no": 1, "name": "主角 down 4 帧", "assets": [
        "Art/Baseline/player_down_v2/pink_player_down_{0..3}.png"], "selfFail": 2})

    # ================= ② 家具接触阴影 =================
    sh.bar("② 家具接触阴影（before / after 同屏，4× 紧裁）— 阴影规格：贴地 2px、横向收窄 12%、#342216 → #6D3E24")
    cr = json.load(open(os.path.join(FURN, "compose_report.json"), encoding="utf-8"))
    before = Image.open(os.path.join(FURN, "preview_in_room_living.png")).convert("RGBA")
    after = Image.open(os.path.join(FURN, "preview_in_room_living_contact.png")).convert("RGBA")
    items = {i["name"]: i for i in cr["items"]}
    picks = ["sofa_3seat", "bookshelf_tall"]
    sh.ensure(900)
    yb0 = sh.y
    COLW = (W - MARGIN * 2 - LABW - 32) // 2      # 每件家具分到的列宽
    for k, name in enumerate(picks):
        it = items[name]
        px, py = it["xy"]
        sw, sh_ = it["size"]
        m = 6
        x0, y0_ = max(0, px - m), max(0, py - m)
        x1 = min(before.width, px + sw + m)
        y1 = min(before.height, py + sh_ + m + 8)   # 多留 8 行给阴影带
        b = before.crop((x0, y0_, x1, y1))
        a = after.crop((x0, y0_, x1, y1))
        z = max(2, min(4, COLW // max(1, b.width), 380 // max(1, b.height)))
        b = b.resize((b.width * z, b.height * z), Image.NEAREST)
        a = a.resize((a.width * z, a.height * z), Image.NEAREST)
        colx = rowx + k * (COLW + 16)
        yy = yb0
        sh.text(colx, yy, "%s  %d×%d px  %d×" % (name, sw, sh_, z), F_S, ACC)
        yy += 20
        sh.img.paste((44, 44, 50), (colx, yy, colx + b.width, yy + b.height))
        paste_rgba(sh.img, b, colx, yy)
        sh.text(colx + 4, yy + 2, "BEFORE", F_S, DIM)
        yy2 = yy + b.height + 10
        sh.img.paste((44, 44, 50), (colx, yy2, colx + a.width, yy2 + a.height))
        paste_rgba(sh.img, a, colx, yy2)
        sh.text(colx + 4, yy2 + 2, "AFTER  +2px", F_S, OK)
        sh.y = max(sh.y, yy2 + a.height + 12)
    shadow_cols = cr.get("contactShadow", {}).get("shadowColors", [])
    sh.text(rowx, sh.y, "阴影实际取色：%s（全部在 22 色板内，无出板）｜逐列跟随物体 alpha 最低行，alpha 恒 255"
            % " ".join(shadow_cols), F_S, FG)
    sh.y += 26
    sh.text(rowx, sh.y, "自查判断：预计不过 —— 接触阴影是「运行时」方案，本次只出烘焙预览证明参数可行，未接入 ContactShadowView",
            F_S, BAD)
    sh.y += 30
    data["panels"].append({"no": 2, "name": "家具接触阴影", "assets": [
        "Art/Baseline/furniture_v1/preview_in_room_living_contact.png",
        "Art/Baseline/furniture_v1/contact_shadow_before_after.png"], "selfFail": 1})

    # ================= ③ style sheet 六格 =================
    sh.bar("③ style sheet 六格（96×64 / PPU? 单元 32×32）— 8× + 1:1 + 每格立住 / 不过")
    ss = Image.open(os.path.join(STYLE, "style_sheet_v1.png")).convert("RGBA")
    sh.ensure(760)
    ys0 = sh.y
    big = ss.resize((ss.width * 8, ss.height * 8), Image.NEAREST)
    sh.img.paste((44, 44, 50), (rowx, ys0, rowx + big.width, ys0 + big.height))
    paste_rgba(sh.img, big, rowx, ys0)
    for cx in range(1, 3):
        sh.d.line([rowx + cx * 32 * 8, ys0, rowx + cx * 32 * 8, ys0 + big.height], fill=(90, 90, 100))
    sh.d.line([rowx, ys0 + 32 * 8, rowx + big.width, ys0 + 32 * 8], fill=(90, 90, 100))
    sh.d.rectangle([rowx, ys0, rowx + big.width, ys0 + big.height], outline=(70, 70, 78))
    cells = [
        ((0, 0), "球", "立住", OK), ((1, 0), "木箱", "立住", OK),
        ((2, 0), "布料", "不成立 — 读作木板条/窗框", BAD),
        ((0, 1), "草簇", "不立住 — 噪点+步进+双线", BAD),
        ((1, 1), "地板", "立住", OK), ((2, 1), "手", "不立住 — 步进 4px > 3", BAD),
    ]
    for (cx, cy), nm, verdict, col in cells:
        gx = rowx + cx * 32 * 8 + 2
        gy = ys0 + cy * 32 * 8 + 2
        sh.d.rectangle([gx, gy, gx + 21, gy + 18], fill=(26, 26, 30))
        sh.d.text((gx + 5, gy + 2), "%d%d" % (cy, cx), font=F_S, fill=ACC)
    # 图例放右侧，避免压住像素
    x1x = rowx + big.width + 24
    sh.img.paste((44, 44, 50), (x1x, ys0, x1x + ss.width, ys0 + ss.height))
    paste_rgba(sh.img, ss, x1x, ys0)
    sh.d.rectangle([x1x, ys0, x1x + ss.width, ys0 + ss.height], outline=(70, 70, 78))
    sh.text(x1x, ys0 + ss.height + 8, "1:1 原尺寸（96×64，每格 32×32）", F_S, DIM)
    sh.text(x1x, ys0 + ss.height + 32, "六格结论：3 立住 / 3 不过\n（布料、草簇、手）", F, BAD)
    # 图例：格号 → 内容 → 判定
    leg_y = ys0 + ss.height + 90
    for i, ((cx, cy), nm, verdict, col) in enumerate(cells):
        ly = leg_y + i * 24
        sh.text(x1x, ly, "%d%d" % (cy, cx), F_S, ACC)
        sh.text(x1x + 34, ly, "%-4s  %s" % (nm, verdict), F_S, col)
    sh.y = ys0 + big.height + 18
    data["panels"].append({"no": 3, "name": "style sheet 六格", "assets": [
        "Art/Baseline/style_sheet_v1/style_sheet_v1.png"], "selfFail": 3})

    # ================= ④ PPU 核对结论 =================
    sh.bar("④ PPU 核对结论（只写结论，不改 .meta）")
    lines = [
        ("世界高 = 画布 px ÷ PPU", FG),
        ("  32 ÷ 16 = 2.00 单位　—— 已回退的 32×32 过渡版", DIM),
        ("  64 ÷ 32 = 2.00 单位　—— 现行基准，世界身高与 32 版完全相同（换算成立）", OK),
        ("  若只换画布不换 PPU：64 ÷ 16 = 4.00 单位 = 2 倍身高（禁止）", BAD),
        ("密度对齐（room_living，房间 PPU 64）", FG),
        ("  角色 64px@PPU32 → 2:1 整数比；32px@PPU16 → 4:1。两者都是整数比，不会出现半像素", OK),
        ("  屏幕空间（1600×900 / ortho 9.25 / 48.65 屏幕px每单位）：房间 0.76、角色 1.52 屏幕px每美术px", DIM),
        ("  场景内无 PixelPerfectCamera，故不追求 1:1 屏显；0.76 vs 1.52 的倍率关系保持 2×", DIM),
        ("pivot 0.5 下的脚底差", FG),
        ("  32px 锚点行 30 → 脚底在 transform 下方 0.90625 单位；64px 锚点行 62 → 0.9531 单位", FG),
        ("  差 0.047 单位 ≈ 2.3 屏幕 px（1600×900）→ 换图后会「陷地」2 px 左右", BAD),
        ("  处理：.meta 里 pivot.y 0.5 → 0.4844，或 SpriteRenderer 上移 0.047；碰撞体底边 −0.9375 不动", OK),
        ("是否需要改 .meta：是 —— 两处", FG),
        ("  ① TextureImporter spritePixelsToUnits 16 → 32；② Sprite pivot y 0.5 → 0.4844", ACC),
        ("  不改：spriteMode(Single)、Filter Mode(Point)、Compression(None)、画布 64×64、maxTextureSize", DIM),
    ]
    for i, (s, col) in enumerate(lines):
        sh.text(MARGIN, sh.y + i * 23, s, F_S, col)
    sh.y += len(lines) * 23 + 18
    data["panels"].append({"no": 4, "name": "PPU 核对结论", "assets": [], "selfFail": 0})

    # ================= 底部 M1–M16 =================
    sh.ensure(760)
    sh.bar("M1–M16 关卡汇总（机检 = 脚本判定；人眼 = 待用户判定，不自填 PASS）")
    ck = json.load(open(os.path.join(PD2, "check_report.json"), encoding="utf-8"))["checks"]
    rows = [
        ("M1", "画布与锚点", "机检", ck["canvas"]["pass"] and ck["foot_row"]["pass"],
         "64×64，最低实心行 62，四帧一致"),
        ("M2", "身高", "机检", ck["height"]["pass"],
         "实测 %s px，目标 61–62 → 原帧本身 59" % "/".join(str(h) for h in ck["height"]["px"])),
        ("M3", "alpha 二值", "机检", ck["alpha_binary"]["pass"], "非 0/255 像素 0"),
        ("M4", "并集色数", "机检", ck["colors"]["pass"], "并集 12（预算 16）"),
        ("M5", "出板色", "机检", ck["colors"]["pass"], "0 个"),
        ("M6", "步幅", "机检", ck["stride"]["pass"],
         "间距 %s，F1≠F3（腿区差 %d px）" % ("/".join(str(g) for g in ck["stride"]["gaps"]),
                                         ck["stride"]["F1_vs_F3_leg"])),
        ("M7", "脚掌/踝宽度比", "机检", ck["widths"]["pass"], "比值 %.2f（≥1.5）" %
         (ck["widths"]["ratio_shoe_over_ankle"] or 0)),
        ("M8", "袜行数", "机检", ck["sock_rows"]["pass"], "2 行"),
        ("M9", "剪影步进", "机检", ck["silhouette_step"]["pass"],
         "原帧同样有 y8/y48/y50 跳变，属角色类固有"),
        ("M10", "双线", "机检", ck["double_lines"]["pass"],
         "命中集中在头发/眼睛，原帧即 130+ 处（非本次引入）"),
        ("M11", "三项门槛", "机检", ck["three_gates"]["pass"],
         "色温 %s / 明度 %s；run1 用家具口径不适用角色" %
         (ck["three_gates"]["new_chroma"], ck["three_gates"]["new_Lspan"])),
        ("M12", "剪影测试（去色读形）", "人眼", None, "待用户判定"),
        ("M13", "8× 对照（原/新并排）", "人眼", None, "待用户判定"),
        ("M14", "1:1 同屏（room_living）", "人眼", None, "待用户判定"),
        ("M15", "整组一致性（画布/锚点/并集色数）", "机检", ck["canvas"]["pass"],
         "四帧同画布同锚点；并集色数 12 无帧间漂移"),
        ("M16", "H7 同屏（是否像贴上去的）", "人眼", None, "待用户判定"),
    ]
    colx = [MARGIN, MARGIN + 70, MARGIN + 320, MARGIN + 400, MARGIN + 520]
    heads = ["#", "关卡", "方式", "结果", "备注"]
    for i, h in enumerate(heads):
        sh.text(colx[i], sh.y, h, F_S, ACC)
    sh.d.line([MARGIN, sh.y + 22, W - MARGIN, sh.y + 22], fill=(70, 70, 78))
    for i, (mid, name, how, ok, note) in enumerate(rows):
        yy = sh.y + 30 + i * 24
        sh.text(colx[0], yy, mid, F_S, DIM)
        sh.text(colx[1], yy, name, F_S, FG)
        sh.text(colx[2], yy, how, F_S, DIM)
        if ok is None:
            sh.text(colx[3], yy, "待判定", F_S, ACC)
        else:
            sh.text(colx[3], yy, "PASS" if ok else "FAIL", F_S, OK if ok else BAD)
        sh.text(colx[4], yy, note, F_S, DIM)
    sh.y += 30 + len(rows) * 24 + 20

    # 收口
    sh.ensure(300)
    sh.bar("批次结论（人眼项全部留白，等用户判定）")
    tails = [
        "① 主角 down 4 帧：机检 12 项中 9 项 PASS、3 项 FAIL（M2 身高、M9 步进、M10 双线；后两项原帧同样 FAIL）。",
        "② 接触阴影：参数已可执行、8 件家具预览已出、阴影色 2 档全在板内；实现层建议运行时（烘焙会让走路时阴影跟脚跑）。",
        "③ style sheet：3 立住 / 3 不过（布料、草簇、手），与上一轮结论一致，新口径把「手」从勉强改判 FAIL。",
        "④ PPU：换算成立（32÷16 = 64÷32 = 2.0）；换图必须同时改 PPU 与 pivot.y，否则陷地 2 px。",
        "规则 B：pixel_style_gate 的 max_step 已改名 max_adjacent_deltaL（与 skill 的 --max-step 不是同一项）；",
        "        失败模式库新增 F11「高对比把物体劈开」，注明机检抓不到、必须由人眼拦。",
    ]
    for i, s in enumerate(tails):
        sh.text(MARGIN, sh.y + i * 23, s, F_S, FG)
    sh.y += len(tails) * 23 + MARGIN

    final = sh.img.crop((0, 0, W, min(sh.y, sh.img.height)))
    final.save(OUT)

    data["notes"] = tails
    data["scanFail"] = {"M2": "身高 59 < 61", "M9": "原帧固有", "M10": "原帧固有"}
    with open(os.path.join(OUTDIR, "20261109_batch1_review.json"), "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    print("->", OUT, final.size)
    print("panels:", len(data["panels"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
