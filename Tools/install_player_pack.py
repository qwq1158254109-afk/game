"""Install the pink player character from the same 32px pack as the mother NPC.

Source: Assets/Art/New2_0/Characters/Home/New/new_anime_character_walk_32x32_with_costumes.png
        12 columns x 8 rows of 32x32 cells.
        The pink character is the first 3 columns (x 0..95):
            row 0 = down, row 1 = left, row 2 = right, row 3 = up
        The mother's black-haired crop comes from the same sheet (columns 6..8).

The pack has 3 frames per direction. The existing clips have 4 keys, so frame 3
reuses the middle "pass" frame: 0 -> 1 -> 2 -> 1. Idle reuses frame 1.

Outputs, in place (existing .meta GUIDs are preserved):
    Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/*.png
    Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png

PPU 16: the new frames are 32x32, so 32 / 16 = 2.0 world units, the same as the
old 64x64 @ 32 PPU frames. The existing CapsuleCollider2D and visualScale do not
need to change.
"""

import os
import re
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHEET = os.path.join(
    PROJECT,
    "Assets/Art/New2_0/Characters/Home/New/new_anime_character_walk_32x32_with_costumes.png",
)
FRAME_DIR = os.path.join(
    PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames"
)
PORTRAIT = os.path.join(
    PROJECT, "Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png"
)

CELL = 32
TARGET_PPU = 16
ROWS = {"down": 0, "left": 1, "right": 2, "up": 3}
FRAME_COLUMNS = [0, 1, 2, 1]
IDLE_COLUMN = 1


def replace_once(text, pattern, replacement):
    updated, count = re.subn(pattern, replacement, text, count=1)
    if count != 1:
        raise RuntimeError("pattern not found exactly once: " + pattern)
    return updated


def set_frame_ppu(meta_path):
    with open(meta_path, encoding="utf-8") as handle:
        text = handle.read()
    text = replace_once(
        text, r"spritePixelsToUnits: \d+", "spritePixelsToUnits: {}".format(TARGET_PPU)
    )
    with open(meta_path, "w", encoding="utf-8") as handle:
        handle.write(text)


def build_portrait(down_idle):
    portrait = down_idle.resize((256, 256), Image.NEAREST)
    portrait.save(PORTRAIT)

    left, top, right, bottom = portrait.getbbox()
    rect = (left, 256 - bottom, right - left, bottom - top)

    meta_path = PORTRAIT + ".meta"
    with open(meta_path, encoding="utf-8") as handle:
        text = handle.read()
    pattern = (
        r"(name: pink_player_idle_256_0\n"
        r"      rect:\n"
        r"        serializedVersion: 2\n"
        r"        x: )\d+"
        r"(\n        y: )\d+"
        r"(\n        width: )\d+"
        r"(\n        height: )\d+"
    )
    text = replace_once(
        text,
        pattern,
        r"\g<1>{}\g<2>{}\g<3>{}\g<4>{}".format(*rect),
    )
    with open(meta_path, "w", encoding="utf-8") as handle:
        handle.write(text)


def main():
    if not os.path.isfile(SHEET):
        raise SystemExit("missing source sheet: " + SHEET)
    if not os.path.isdir(FRAME_DIR):
        raise SystemExit("missing frame directory: " + FRAME_DIR)

    sheet = Image.open(SHEET).convert("RGBA")
    if sheet.width < CELL * 3 or sheet.height < CELL * 4:
        raise SystemExit("unexpected sheet size: {}".format(sheet.size))

    written = 0
    for direction, row in ROWS.items():
        for frame_index, column in enumerate(FRAME_COLUMNS):
            frame = sheet.crop(
                (
                    column * CELL,
                    row * CELL,
                    (column + 1) * CELL,
                    (row + 1) * CELL,
                )
            )
            path = os.path.join(
                FRAME_DIR, "pink_player_{}_{}.png".format(direction, frame_index)
            )
            frame.save(path)
            set_frame_ppu(path + ".meta")
            written += 1

        idle = sheet.crop(
            (
                IDLE_COLUMN * CELL,
                row * CELL,
                (IDLE_COLUMN + 1) * CELL,
                (row + 1) * CELL,
            )
        )
        idle_path = os.path.join(FRAME_DIR, "pink_player_{}_idle.png".format(direction))
        idle.save(idle_path)
        set_frame_ppu(idle_path + ".meta")
        written += 1

    down_idle = sheet.crop(
        (IDLE_COLUMN * CELL, 0, (IDLE_COLUMN + 1) * CELL, CELL)
    )
    build_portrait(down_idle)
    print("installed {} player frames at {} PPU".format(written, TARGET_PPU))
    print("portrait updated: " + PORTRAIT)


if __name__ == "__main__":
    main()
