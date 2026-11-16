#!/usr/bin/env python3
"""修教室家具贴图（Assets/Art/New2_0/School/Editable/Props/School_*.png）的两类切图缺陷。

    python Tools/fix_school_props.py            # 修复（幂等，修过的再跑不会变）
    python Tools/fix_school_props.py --check    # 只检查不写，有问题退出码 1

这批贴图是 SchoolMapSceneBuilder 从洋红底的大图（School/Source/SchoolPropsSheet.png）上切下来的，
切的时候留下了两个毛病（2026-11-16 体检，家具改成 1:1 显示之后才看得出来）：

1. 相邻素材的残片。PlantLarge / PlantTall / Cactus 三个裁切框互相重叠，
   PlantTall 右边带着半个仙人掌花盆（503 px），PlantLarge 两侧带着邻居的叶尖。
   → 只保留最大的那块连通区域，其余清成透明。画布大小不变，.meta 不用动。

2. 轮廓上的暗紫色描边。抠背景时只去掉了红色分量 > 0.45 的亮洋红，
   洋红与深色描边混出来的暗紫色（如 81,7,64）全留在了轮廓上，33 张每张 37~1709 个像素。
   → 轮廓上的「洋红残留」像素改成紧邻的最深的正常颜色（也就是描边色）。只换颜色不删像素，轮廓不会缩一圈。

「洋红残留」的判据：红、蓝都比绿高 35 以上，绿 ≤ 75，并且挨着透明像素或图边。
源图背景的绿只有 2~3：与深色描边混出来的残留绿 ≤ 45（占绝大多数），与绿叶混出来的在 46~75（植物叶尖上，每张十几个）。
画里真正的粉色（粉笔、便签）蓝比绿高不到 35，不会被误改；只改轮廓上的，图案内部的紫色不动。

不依赖 PIL：自带 8 位 RGBA / RGB 非隔行 PNG 的读写。
"""
import glob
import os
import struct
import sys
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROPS = os.path.join(ROOT, "Assets", "Art", "New2_0", "School", "Editable", "Props")


def read_png(path):
    data = open(path, "rb").read()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("不是 PNG: " + path)
    pos, idat, w, h, bpp = 8, b"", 0, 0, 4
    while pos < len(data):
        n, kind = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + n]
        if kind == b"IHDR":
            w, h, depth, ctype, _, _, interlace = struct.unpack(">IIBBBBB", body)
            if depth != 8 or interlace != 0 or ctype not in (2, 6):
                raise ValueError("只支持 8 位 RGB / RGBA 非隔行 PNG: " + path)
            bpp = 4 if ctype == 6 else 3
        elif kind == b"IDAT":
            idat += body
        pos += 12 + n
    raw = zlib.decompress(idat)
    stride = w * bpp
    rows, prev, p = [], bytearray(stride), 0
    for _ in range(h):
        f = raw[p]
        line = bytearray(raw[p + 1:p + 1 + stride])
        p += 1 + stride
        for i in range(stride):
            a = line[i - bpp] if i >= bpp else 0
            b = prev[i]
            c = prev[i - bpp] if i >= bpp else 0
            if f == 1:
                line[i] = (line[i] + a) & 255
            elif f == 2:
                line[i] = (line[i] + b) & 255
            elif f == 3:
                line[i] = (line[i] + ((a + b) >> 1)) & 255
            elif f == 4:
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else (b if pb <= pc else c))) & 255
        rows.append(line)
        prev = line
    px = [[list(r[x * bpp:x * bpp + bpp]) + ([255] if bpp == 3 else []) for x in range(w)] for r in rows]
    return w, h, px


def write_png(path, w, h, px):
    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body) & 0xFFFFFFFF)

    raw = bytearray()
    for row in px:
        raw.append(0)
        for r, g, b, a in row:
            raw += bytes((r, g, b, a))
    out = (b"\x89PNG\r\n\x1a\n"
           + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
           + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
           + chunk(b"IEND", b""))
    with open(path, "wb") as f:
        f.write(out)


def components(w, h, px):
    """不透明像素的八连通区域，按大小从大到小。每个是像素坐标列表。"""
    seen = [[False] * w for _ in range(h)]
    out = []
    for y in range(h):
        for x in range(w):
            if px[y][x][3] == 0 or seen[y][x]:
                continue
            stack, cells = [(x, y)], []
            seen[y][x] = True
            while stack:
                cx, cy = stack.pop()
                cells.append((cx, cy))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and px[ny][nx][3] > 0 and not seen[ny][nx]:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            out.append(cells)
    out.sort(key=len, reverse=True)
    return out


def is_spill(p):
    r, g, b, a = p
    return a > 0 and r - g >= 35 and b - g >= 35 and g <= 75


def on_outline(w, h, px, x, y):
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx, ny = x + dx, y + dy
            if not (0 <= nx < w and 0 <= ny < h) or px[ny][nx][3] == 0:
                return True
    return False


def fix(w, h, px):
    """返回 (清掉的残片像素数, 残片块数, 改色的像素数, 因为周围没有正常颜色而清掉的像素数)。就地修改 px。"""
    comps = components(w, h, px)
    removed = 0
    for cells in comps[1:]:
        removed += len(cells)
        for x, y in cells:
            px[y][x] = [0, 0, 0, 0]

    # 一圈一圈往里收：外圈改完之后，原来被它挡住的第二圈才露出来
    recolored = cleared = 0
    while True:
        spill = [(x, y) for y in range(h) for x in range(w) if is_spill(px[y][x]) and on_outline(w, h, px, x, y)]
        if not spill:
            break
        changes = []
        for x, y in spill:
            best = None
            for radius in (1, 2):
                for dy in range(-radius, radius + 1):
                    for dx in range(-radius, radius + 1):
                        nx, ny = x + dx, y + dy
                        if not (0 <= nx < w and 0 <= ny < h):
                            continue
                        q = px[ny][nx]
                        if q[3] == 0 or is_spill(q):
                            continue
                        lum = q[0] * 299 + q[1] * 587 + q[2] * 114
                        if best is None or lum < best[0]:
                            best = (lum, q)
                if best is not None:
                    break
            changes.append((x, y, best[1] if best is not None else None))
        for x, y, colour in changes:
            if colour is None:
                px[y][x] = [0, 0, 0, 0]
                cleared += 1
            else:
                px[y][x] = [colour[0], colour[1], colour[2], 255]
                recolored += 1
    return removed, max(0, len(comps) - 1), recolored, cleared


def main():
    check = "--check" in sys.argv
    paths = sorted(glob.glob(os.path.join(PROPS, "School_*.png")))
    if not paths:
        sys.exit("找不到贴图: " + PROPS)
    bad = 0
    for path in paths:
        w, h, px = read_png(path)
        removed, pieces, recolored, cleared = fix(w, h, px)
        name = os.path.basename(path)
        if removed or recolored or cleared:
            bad += 1
            print("%-28s 残片 %d 块 / %d px；紫边改色 %d px，清除 %d px%s" % (
                name, pieces, removed, recolored, cleared, "" if check else "  → 已修"))
            if not check:
                write_png(path, w, h, px)
    if bad == 0:
        print("PASS：%d 张贴图没有残片，轮廓上没有洋红残留。" % len(paths))
    elif check:
        print("FAIL：%d / %d 张贴图有问题。" % (bad, len(paths)))
        sys.exit(1)
    else:
        print("已修 %d / %d 张。再跑一次 --check 应当是 PASS。" % (bad, len(paths)))


if __name__ == "__main__":
    main()
