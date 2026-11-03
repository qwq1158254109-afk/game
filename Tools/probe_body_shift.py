"""Measure how far each frame's body sits from the direction's reference frame.

Reuses the same anchor band as build_player_frames.body_shift (rows 8-38, no arm
reaches that high) so the numbers can be compared with the down/up table in
Docs/PlayerWalkFrames-20261030.md section 4.3.

Usage:
    C:/Python314/python.exe Tools/probe_body_shift.py
"""

import os

import numpy as np
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
CANVAS = 64
Y0, Y1, LIMIT = 8, 38, 6
REF = 1


def load(name):
    return Image.open(os.path.join(FRAME_DIR, name)).convert("RGBA")


def shift_cost(frame, ref, shift):
    a = np.array(frame.crop((0, Y0, CANVAS, Y1)).convert("RGBA")).astype(int)
    b = np.array(ref.crop((0, Y0, CANVAS, Y1)).convert("RGBA")).astype(int)
    if shift > 0:
        moved = np.zeros_like(a)
        moved[shift:] = a[:-shift]
    elif shift < 0:
        moved = np.zeros_like(a)
        moved[:shift] = a[-shift:]
    else:
        moved = a
    return int((np.abs(moved - b).sum(axis=2) > 0).sum())


def best(frame, ref):
    return min(range(-LIMIT, LIMIT + 1), key=lambda s: shift_cost(frame, ref, s))


def top(a):
    op = np.array(a)[:, :, 3] > 0
    return int(np.where(op.sum(axis=1) >= 2)[0].min())


def main():
    print(f"{'dir':6s} {'frame':7s} {'top':>4s} {'best shift':>11s} {'cost':>6s} "
          f"{'cost@0':>7s}")
    for d in ("down", "up", "left", "right"):
        frames = [load(f"pink_player_{d}_{k}.png") for k in range(4)]
        ref = frames[REF]
        for k, f in enumerate(frames):
            s = best(f, ref)
            print(f"{d:6s} {k:<7d} {top(np.array(f)):4d} {s:11d} "
                  f"{shift_cost(f, ref, s):6d} {shift_cost(f, ref, 0):7d}")
        print()


if __name__ == "__main__":
    main()
