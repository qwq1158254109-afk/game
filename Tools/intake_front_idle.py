#!/usr/bin/env python3
"""把一张生图工具出的「主角正面站姿」整理成候选帧。只出候选和对照图，不动游戏素材。

    python Tools/intake_front_idle.py <生图.png> [--scale N]

输出到 Tools/player_source/front_idle_request/out/：
    candidate.png        64x64 候选帧（脚底第 62 行、16 色、alpha 只有 0/255）
    compare.png          现用帧与候选帧 8 倍并排 + 1:1 同屏
    并在终端打印各项指标与 PASS / REVIEW

处理步骤（顺序固定）：
    1. 抠背景：有透明通道就用；没有就从四个角做容差填充，把纯色底变透明
    2. 裁到人物包围盒
    3. 估像素倍率：找最大的 N，使「按 N 取块中心再放大回去」与原图基本一致（--scale 可手动指定）
    4. 缩到原生分辨率（按块取中心点，不做插值）
    5. 人物高度不是 59 行时最近邻缩放到 59 行 —— 这一步会变形，结果标 REVIEW
    6. 摆位：脚底落在第 62 行，包围盒水平居中在 x=31.5（现用帧 x 14..49 的中心）
    7. alpha 二值化，颜色吸附到现用的 16 色

候选帧只是样张：人眼在 compare.png 里看过、认可之后，再接进 Tools/build_player_idle.py。
本仓库的 Tools/fix_pixel_art.py 门控需要 scipy / opencv，本机没装，这里用第 3 步的块一致性代替。
"""
import os
import sys

import numpy as np
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets", "Art", "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")
OUT_DIR = os.path.join(PROJECT, "Tools", "player_source", "front_idle_request", "out")
CURRENT = os.path.join(FRAME_DIR, "pink_player_down_idle.png")

CANVAS = 64
TOP_ROW = 4       # 呆毛顶行
FOOT_ROW = 62     # 脚底行
CENTER_X = 31.5   # 现用帧包围盒 x 14..49 的中心
TARGET_HEIGHT = FOOT_ROW - TOP_ROW + 1


def remove_background(image):
    rgba = np.array(image.convert("RGBA"))
    if (rgba[..., 3] < 255).any():
        return rgba
    # 纯色底：四个角的颜色取众数，容差内且与边缘连通的像素变透明
    h, w = rgba.shape[:2]
    corners = [tuple(rgba[y, x, :3]) for y, x in ((0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1))]
    background = np.array(max(set(corners), key=corners.count), dtype=int)
    similar = np.abs(rgba[..., :3].astype(int) - background).max(axis=2) <= 24
    reached = np.zeros((h, w), dtype=bool)
    stack = [(y, x) for y in (0, h - 1) for x in range(w)] + [(y, x) for x in (0, w - 1) for y in range(h)]
    while stack:
        y, x = stack.pop()
        if y < 0 or x < 0 or y >= h or x >= w or reached[y, x] or not similar[y, x]:
            continue
        reached[y, x] = True
        stack.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    rgba[reached, 3] = 0
    return rgba


def crop_to_content(rgba):
    opaque = rgba[..., 3] >= 128
    ys, xs = np.where(opaque)
    if len(ys) == 0:
        sys.exit("图里没有不透明像素")
    return rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def sample_blocks(rgba, scale):
    """每个 scale x scale 的块取中心像素。"""
    h, w = rgba.shape[:2]
    rows = np.arange(scale // 2, h, scale)
    cols = np.arange(scale // 2, w, scale)
    return rgba[rows][:, cols]


def block_error(rgba, scale):
    """按 scale 取样再放大回去，与原图不一致的像素占比。"""
    small = sample_blocks(rgba, scale)
    big = np.repeat(np.repeat(small, scale, axis=0), scale, axis=1)
    h = min(big.shape[0], rgba.shape[0])
    w = min(big.shape[1], rgba.shape[1])
    a, b = rgba[:h, :w].astype(int), big[:h, :w].astype(int)
    different = (np.abs(a[..., :3] - b[..., :3]).max(axis=2) > 24) | ((a[..., 3] >= 128) != (b[..., 3] >= 128))
    return float(different.mean())


def detect_scale(rgba):
    best = 1
    for scale in range(2, 33):
        if rgba.shape[0] // scale < 24:
            break
        if block_error(rgba, scale) <= 0.02:
            best = scale
    return best


def palette():
    frame = np.array(Image.open(CURRENT).convert("RGBA"))
    return np.array(sorted(set(map(tuple, frame[frame[..., 3] > 0][:, :3]))), dtype=int)


def snap(rgba, pal):
    out = rgba.copy()
    opaque = rgba[..., 3] >= 128
    out[..., 3] = np.where(opaque, 255, 0)
    index = ((rgba[..., :3].astype(int)[:, :, None, :] - pal[None, None, :, :]) ** 2).sum(3).argmin(2)
    out[..., :3] = np.where(opaque[..., None], pal[index], 0)
    return out.astype(np.uint8)


def place(sprite):
    h, w = sprite.shape[:2]
    if w > CANVAS or h > CANVAS:
        sys.exit("缩到原生分辨率后仍有 %dx%d，放不进 64x64" % (w, h))
    canvas = np.zeros((CANVAS, CANVAS, 4), dtype=np.uint8)
    x0 = int(round(CENTER_X - (w - 1) / 2.0))
    y0 = FOOT_ROW - h + 1
    if x0 < 0 or x0 + w > CANVAS or y0 < 0:
        sys.exit("摆位越界：x0=%d y0=%d 尺寸 %dx%d" % (x0, y0, w, h))
    canvas[y0:y0 + h, x0:x0 + w] = sprite
    return canvas


def metrics(frame):
    opaque = frame[..., 3] > 0
    rows = np.where(opaque.any(axis=1))[0]
    cols = np.where(opaque.any(axis=0))[0]
    hair = [y for y in range(CANVAS) if opaque[y].sum() >= 10]
    return {
        "top": int(rows.min()), "foot": int(rows.max()), "x0": int(cols.min()), "x1": int(cols.max()),
        "hair_start": hair[0] if hair else -1,
        "colors": len(set(map(tuple, frame[opaque][:, :3]))),
    }


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if len(args) != 1:
        sys.exit(__doc__)
    forced = None
    if "--scale" in sys.argv:
        forced = int(sys.argv[sys.argv.index("--scale") + 1])
        args = [a for a in args if a != str(forced)] or args

    review = []
    rgba = crop_to_content(remove_background(Image.open(args[0])))
    scale = forced or detect_scale(rgba)
    error = block_error(rgba, scale) if scale > 1 else 0.0
    native = crop_to_content(sample_blocks(rgba, scale)) if scale > 1 else rgba
    print("输入裁剪后 %dx%d，像素倍率 %d（块不一致 %.2f%%），原生 %dx%d"
          % (rgba.shape[1], rgba.shape[0], scale, error * 100, native.shape[1], native.shape[0]))
    if scale == 1 and rgba.shape[0] > CANVAS:
        review.append("没找到整数像素倍率：这张图不是规整的像素放大图，下面的缩放会糊掉细节")

    if native.shape[0] != TARGET_HEIGHT:
        factor = TARGET_HEIGHT / native.shape[0]
        width = max(1, int(round(native.shape[1] * factor)))
        native = np.array(Image.fromarray(native).resize((width, TARGET_HEIGHT), Image.NEAREST))
        review.append("人物原生高度不是 %d 行，已最近邻缩放 x%.3f（会变形）" % (TARGET_HEIGHT, factor))

    candidate = place(snap(native, palette()))
    current = np.array(Image.open(CURRENT).convert("RGBA"))

    os.makedirs(OUT_DIR, exist_ok=True)
    Image.fromarray(candidate).save(os.path.join(OUT_DIR, "candidate.png"))

    zoom = 8
    sheet = Image.new("RGBA", (2 * CANVAS * zoom + 3 * 16 + 2 * CANVAS + 16, CANVAS * zoom + 32), (70, 70, 80, 255))
    for i, frame in enumerate((current, candidate)):
        big = Image.fromarray(frame).resize((CANVAS * zoom, CANVAS * zoom), Image.NEAREST)
        sheet.paste(big, (16 + i * (CANVAS * zoom + 16), 16), big)
        small = Image.fromarray(frame)
        sheet.paste(small, (2 * CANVAS * zoom + 3 * 16 + i * CANVAS, 16), small)
    sheet.save(os.path.join(OUT_DIR, "compare.png"))

    now, new = metrics(current), metrics(candidate)
    print("%-10s %8s %8s" % ("", "现用", "候选"))
    for key, label in (("top", "顶行"), ("hair_start", "头发起始行"), ("foot", "脚底行"),
                       ("x0", "左缘"), ("x1", "右缘"), ("colors", "色数")):
        print("%-10s %8d %8d" % (label, now[key], new[key]))
    print("与现用帧不同的像素：%d" % int(np.any(current != candidate, axis=2).sum()))

    if new["foot"] != FOOT_ROW:
        review.append("脚底不在第 %d 行" % FOOT_ROW)
    if abs(new["hair_start"] - now["hair_start"]) > 1:
        review.append("头发起始行与现用帧差 %d 行，转身时身高会跳" % (new["hair_start"] - now["hair_start"]))
    for line in review:
        print("REVIEW " + line)
    print("REVIEW：先看 compare.png 再决定" if review else "PASS：机检通过，仍需人眼看 compare.png")


if __name__ == "__main__":
    main()
