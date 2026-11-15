#!/usr/bin/env python3
"""用 Aseprite 生成主角正面静止站姿的候选帧，并出对照图。不改游戏素材。

    python Tools/player_front_idle.py

取材与规格写在 Tools/aseprite/player_front_idle_build.lua 顶部
（源图是 Tools/player_source/character_sheet_20261115.png）。
输出在 Tools/player_source/front_idle_request/out/：
    candidate.png   64x64 候选帧
    compare.png     现用帧 / 候选帧 8 倍并排、黑色剪影、四向 1:1 同屏
"""
import os
import subprocess
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bedroom_layout import ROOT, find_aseprite  # noqa: E402

FRAME_DIR = os.path.join(ROOT, "Assets", "Art", "New2_0", "Characters", "Home", "New", "PinkPlayer", "Frames")
OUT_DIR = os.path.join(ROOT, "Tools", "player_source", "front_idle_request", "out")


def frame(name):
    return np.array(Image.open(os.path.join(FRAME_DIR, "pink_player_%s.png" % name)).convert("RGBA"))


def silhouette(rgba):
    out = np.zeros_like(rgba)
    out[rgba[..., 3] > 0] = (0, 0, 0, 255)
    return out


def spans(rgba, y):
    xs = np.where(rgba[y, :, 3] > 0)[0]
    runs, start, prev = [], None, None
    for x in xs:
        if start is None:
            start = prev = x
        elif x == prev + 1:
            prev = x
        else:
            runs.append((int(start), int(prev)))
            start = prev = x
    if start is not None:
        runs.append((int(start), int(prev)))
    return runs


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    os.makedirs(OUT_DIR, exist_ok=True)
    script = os.path.join(ROOT, "Tools", "aseprite", "player_front_idle_build.lua")
    cmd = [find_aseprite(), "-b", "--script-param", "root=" + ROOT.replace("\\", "/"), "--script", script]
    result = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    output = (result.stdout or "") + (result.stderr or "")
    print(output.strip())
    if result.returncode != 0 or "PASS" not in output:
        sys.exit("Aseprite 生成失败")

    current = frame("down_idle")
    candidate = np.array(Image.open(os.path.join(OUT_DIR, "candidate.png")).convert("RGBA"))

    # 机检：尺寸、alpha、色板、脚底行、上半身是否原样
    palette = set(map(tuple, current[current[..., 3] > 0][:, :3]))
    used = set(map(tuple, candidate[candidate[..., 3] > 0][:, :3]))
    problems = []
    if candidate.shape[:2] != (64, 64):
        problems.append("尺寸不是 64x64")
    if ((candidate[..., 3] > 0) & (candidate[..., 3] < 255)).any():
        problems.append("有半透明像素")
    if not used <= palette:
        problems.append("用了色板外的颜色 %d 个" % len(used - palette))
    if np.where((candidate[..., 3] > 0).any(axis=1))[0].max() != 62:
        problems.append("脚底不在第 62 行")
    opaque = candidate[..., 3] > 0
    top = int(np.where(opaque.any(axis=1))[0].min())
    hair = [y for y in range(64) if opaque[y].sum() >= 10][0]
    if top != 4:
        problems.append("呆毛顶行是 %d，其余三向是 4" % top)
    if abs(hair - 8) > 1:
        problems.append("头发起始行是 %d，其余三向是 8 / 9 / 8" % hair)
    print("呆毛顶行 %d，头发起始行 %d，包围盒 x %d..%d" % (
        top, hair, int(np.where(opaque.any(axis=0))[0].min()), int(np.where(opaque.any(axis=0))[0].max())))

    print("色数 %d（现用 %d）；与现用帧不同的像素 %d" % (
        len(used), len(palette), int(np.any(current != candidate, axis=2).sum())))
    print("腿部跨度（行: 现用 → 候选）")
    for y in range(49, 63):
        print("  %d: %s → %s" % (y, spans(current, y), spans(candidate, y)))

    zoom = 8
    others = [frame("left_idle"), candidate, frame("right_idle"), frame("up_idle")]
    width = 4 * (64 * zoom + 16) + 16
    sheet = Image.new("RGBA", (width, 64 * zoom + 32 + 64 * 2 + 16), (70, 70, 80, 255))
    for i, image in enumerate((current, candidate, silhouette(current), silhouette(candidate))):
        big = Image.fromarray(image).resize((64 * zoom, 64 * zoom), Image.NEAREST)
        sheet.paste(big, (16 + i * (64 * zoom + 16), 16), big)
    for i, image in enumerate(others):
        twice = Image.fromarray(image).resize((128, 128), Image.NEAREST)
        sheet.paste(twice, (16 + i * 144, 64 * zoom + 32), twice)
    sheet.save(os.path.join(OUT_DIR, "compare.png"))

    for line in problems:
        print("PROBLEM " + line)
    print("FAIL" if problems else "PASS：机检通过，仍需人眼看 compare.png")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
