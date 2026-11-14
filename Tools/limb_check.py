"""角色行走帧的肢体一致性检查（AGENTS §20.8 八项验收标准的机械化部分）。

只读，不改任何像素。检查六项：
  1. 腿部 / 身体的色阶数量级（腿 4 色 vs 身体 15 色 = 贴片）
  2. 腿部与身体的色板交集（<80% 说明腿引入了身体没有的色系）
  3. 裙摆下缘是否存在投影暗阶
  4. 是否出现「双脚平齐着地」帧（导致滑步）
  5. 支撑脚在承重帧里是否位移
  6. 四帧身体是否有 1-2 px 起伏

用法：
  python Tools/limb_check.py <帧目录> [--prefix pink_player_down_] [--leg 49-62] [--body 4-47] [--anchor 62]

对当前素材的实测（2026-11-10）可作基线：
  down 四帧：腿 4 色 / 身体 10 色 = 0.40，交集 75%，frame0/2 双脚平齐，起伏 0 px
  up   四帧：腿 4 色 / 身体 15 色 = 0.27，交集 75%，frame0/2 双脚平齐，起伏 0 px
"""

import argparse
import os
import sys

from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")

INK = (0x1C, 0x0F, 0x1B)

# 角色 16 色主色板（Docs/ArtBaseline_v1.md §2.1，实测来源 down+up 各 5 帧）
# 判定「腿引入了身体没有的色系」时应对照本板，而不是「身体区域实际用到的色」——
# 后者只是色板的子集，用它做分母会把合法的鞋/袜暗阶误判成越界。
PLAYER_PALETTE = {
    (0xF9, 0xB1, 0xC3), (0xE5, 0x9D, 0xB6), (0xD3, 0x7F, 0xA0), (0x39, 0x35, 0x3E),
    (0x85, 0x53, 0x78), (0x3A, 0x17, 0x38), (0x5A, 0x34, 0x55), (0xFA, 0xE0, 0xE1),
    (0xBA, 0x68, 0x8F), (0x1C, 0x0F, 0x1B), (0xD7, 0xD1, 0xDE), (0xFF, 0xFE, 0xFF),
    (0xC0, 0xB7, 0xC9), (0xB3, 0x38, 0x43), (0x9E, 0x8C, 0xA4), (0x85, 0x27, 0x39),
    # 2026-11-10 腿部深化新增（纵向渐变 + 高光）：皮肤暗阶 / 皮肤高光 / 鞋高光
    # v6 起皮肤暗阶改为偏蓝紫的 #DCC0CF（原 #E8C4C8 色相仅差 2°，等于只降明度）
    (0xDC, 0xC0, 0xCF), (0xFF, 0xF0, 0xF2), (0xC8, 0x4A, 0x55),
    # v9 起腿部专用肤色；v11 提亮降饱和（v9 的 #F7C9BC 饱和 62% 偏黄）
    (0xF9, 0xDE, 0xD4), (0xE2, 0xB8, 0xAB),
}
MAX_NEW_COLORS = 1  # 允许 1 个板外新增色；板内色不算，新增色应尽快回写 ArtBaseline 色板表


def parse_range(s):
    a, b = s.split("-")
    return int(a), int(b)


def opaque(im, x, y):
    return im.getpixel((x, y))[3] > 0


def colors_in(im, y0, y1):
    s = set()
    for y in range(y0, y1 + 1):
        for x in range(im.width):
            px = im.getpixel((x, y))
            if px[3] > 0:
                s.add(px)
    return s


def bottom_row(im):
    for y in range(im.height - 1, -1, -1):
        if any(opaque(im, x, y) for x in range(im.width)):
            return y
    return -1


def segments(im, y):
    segs = []
    x = 0
    while x < im.width:
        if not opaque(im, x, y):
            x += 1
            continue
        x0 = x
        while x < im.width and opaque(im, x, y):
            x += 1
        segs.append((x0, x - 1))
    return segs


def leg_spans(im, y0, y1, x0, x1):
    """收集某个 x 区间内出现过的所有连续不透明跨度。"""
    s = set()
    for y in range(y0, y1 + 1):
        for sp in segments(im, y):
            if sp[0] >= x0 and sp[1] <= x1:
                s.add(sp)
    return s


def check_mirror(im, y0, y1):
    """左右腿镜像核对：set(左跨度) 应等于 {(65-b, 65-a) | (a,b) in 右跨度}。

    按「跨度集合」而非「同一 y 行」比对，避免抬脚帧的行错位误报。
    返回 (是否对称, 左腿独有跨度, 右腿镜像独有跨度)。
    2026-11-10 回测：能抓出 v4-v7 的 5px 段错位与 v9 的鞋底错位。
    """
    L = leg_spans(im, y0, y1, 18, 32)
    R = leg_spans(im, y0, y1, 33, 48)
    Rm = {(65 - b, 65 - a) for (a, b) in R}
    return (L == Rm), sorted(L - Rm), sorted(Rm - L)


def find_skirt_shadow(im, y0, y1):
    """裙摆下缘区间内是否存在非肤色、非描边的暗阶（投影）。"""
    skin = {(0xFA, 0xE0, 0xE1), (0xD7, 0xD1, 0xDE)}
    for y in range(y0, y1 + 1):
        for x in range(im.width):
            px = im.getpixel((x, y))
            if px[3] == 0:
                continue
            rgb = px[:3]
            if rgb in skin or rgb == INK:
                continue
            if sum(rgb) < 300:
                return "#%02X%02X%02X" % rgb, y
    return None, None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("folder")
    ap.add_argument("--prefix", default="")
    ap.add_argument("--frames", type=int, default=4)
    ap.add_argument("--leg", default="49-62")
    ap.add_argument("--body", default="4-47")
    ap.add_argument("--shadow-range", default="45-56")
    ap.add_argument("--anchor", type=int, default=62)
    ap.add_argument("--no-mirror", action="store_true",
                    help="跳过左右镜像核对。侧面（left/right）两腿本就是前后错开、不对称，必须加此开关")
    args = ap.parse_args()

    leg0, leg1 = parse_range(args.leg)
    body0, body1 = parse_range(args.body)
    sh0, sh1 = parse_range(args.shadow_range)

    files = []
    for i in range(args.frames):
        p = os.path.join(args.folder, "%s%d.png" % (args.prefix, i))
        if not os.path.exists(p):
            print("MISSING:", p)
            sys.exit(2)
        files.append(p)

    print("=" * 78)
    print("limb_check:", args.folder, "prefix=%r frames=%d" % (args.prefix, args.frames))
    print("=" * 78)

    fails = []
    tops = []
    bottoms = []
    prev_bottom_segs = None
    prev_bottom = None

    for i, p in enumerate(files):
        im = Image.open(p).convert("RGBA")
        lc = colors_in(im, leg0, leg1)
        bc = colors_in(im, body0, body1)
        ratio = len(lc) / len(bc) if bc else 0.0
        inter = len(lc & bc)
        pct = inter / len(lc) * 100 if lc else 0.0
        bb = im.getbbox()
        tops.append(bb[1])
        br = bottom_row(im)
        bottoms.append(br)
        segs = segments(im, br)
        shadow, sy = find_skirt_shadow(im, sh0, sh1)

        two_feet = len(segs) >= 2
        # 支撑脚锁定：与上一帧相比，底部段是否有交集（至少一段保持不位移）
        lock = "n/a"
        if prev_bottom_segs and br == prev_bottom:
            keep = any(s in prev_bottom_segs for s in segs)
            lock = "locked" if keep else "MOVED"

        # 板外色：腿用到的颜色里，有多少不在角色 16 色主色板中
        off_board = [c for c in lc if c[:3] not in PLAYER_PALETTE]
        off_desc = ", ".join("#%02X%02X%02X" % c[:3] for c in off_board) or "—"

        print("frame%d: leg=%d色 body=%d色 比值=%.2f 板外色=%d(%s)"
              % (i, len(lc), len(bc), ratio, len(off_board), off_desc))
        print("        参考：腿∩身体=%d(%.0f%%)  不等于判定项"
              % (inter, pct))
        print("        top=%d bottom=%d bottomSegs=%s 双脚平齐=%s 裙摆投影=%s 支撑脚=%s"
              % (bb[1], br, segs, "YES" if two_feet else "no",
                 ("%s@y%d" % (shadow, sy)) if shadow else "NONE", lock))

        # 镜像核对（跳过裙摆底边那一行）；侧面方向跳过
        if args.no_mirror:
            print("        镜像核对：已跳过（--no-mirror）")
            symmetric, onlyL, onlyR = True, [], []
        else:
            symmetric, onlyL, onlyR = check_mirror(im, leg0 + 1, leg1)
        if not symmetric:
            desc = []
            for a, b in onlyL:
                desc.append("左腿有 %d..%d" % (a, b))
            for a, b in onlyR:
                desc.append("右腿应有 %d..%d" % (a, b))
            print("        镜像核对：不对称 —— " + "；".join(desc))
            fails.append("frame%d 左右腿不对称：%s" % (i, "；".join(desc)))
        elif not args.no_mirror:
            print("        镜像核对：对称")

        if ratio < 0.5:
            fails.append("frame%d 腿部色阶量级不足（%.2f < 0.50，腿像贴片）" % (i, ratio))
        if len(off_board) > MAX_NEW_COLORS:
            fails.append("frame%d 板外色 %d 个（上限 %d）：%s" % (i, len(off_board), MAX_NEW_COLORS, off_desc))
        if two_feet and br == args.anchor:
            fails.append("frame%d 双脚平齐着地（滑步源）" % i)
        if not shadow:
            fails.append("frame%d 裙摆下方无投影暗阶" % i)

        prev_bottom_segs = segs
        prev_bottom = br

    span = max(tops) - min(tops) if tops else 0
    print("-" * 78)
    print("身体起伏: tops=%s span=%dpx（要求 1-2）" % (tops, span))
    if span < 1:
        fails.append("身体起伏 %dpx < 1px（会读成传送带拖行）" % span)
    elif span > 2:
        fails.append("身体起伏 %dpx > 2px（帧间头顶高度不一致，源帧未对齐）" % span)

    print("-" * 78)
    if fails:
        print("RESULT FAIL  (%d 项)" % len(fails))
        for f in fails:
            print("  -", f)
        return 1
    print("RESULT PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
