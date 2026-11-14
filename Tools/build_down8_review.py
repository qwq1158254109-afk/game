"""down 8 帧对照图 + 接合区透明缝检查 + 直立不变量检查。"""

from pathlib import Path
import hashlib
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Art/Baseline/player_arm_walk_v2/down8"
BG = (58, 58, 64)

frames = [Image.open(SRC / f"down8_seq{i}.png").convert("RGBA") for i in range(1, 9)]

sheet = Image.new("RGB", (4 * 256, 2 * 276), BG)
d = ImageDraw.Draw(sheet)
for i, im in enumerate(frames):
    cell = Image.new("RGBA", im.size, BG + (255,))
    cell.alpha_composite(im)
    x, y = (i % 4) * 256, (i // 4) * 276 + 20
    sheet.paste(cell.convert("RGB").resize((256, 256), Image.NEAREST), (x, y))
    d.text((x + 4, y - 14), f"F{i}", fill=(235, 235, 240))
sheet.save(SRC / "review_down8.png")

fails = []
for i, im in enumerate(frames):
    px = im.load()
    for lo, hi in [(20, 32), (33, 45)]:
        for y in range(34, 41):
            segs = []
            for x in range(lo, hi + 1):
                if px[x, y][3] > 0:
                    if segs and x == segs[-1][1] + 1:
                        segs[-1] = (segs[-1][0], x)
                    else:
                        segs.append((x, x))
            for a, b in zip(segs, segs[1:]):
                if b[0] - a[1] - 1 >= 2:
                    fails.append((i + 1, y, a[1] + 1, b[0] - 1))

sigs = [hashlib.md5(im.crop((0, 0, 64, 33)).tobytes() +
                    im.crop((0, 48, 64, 63)).tobytes()).hexdigest() for im in frames]
print("upright_invariant:", len(set(sigs)) == 1)
print("joint_gap_fails:", len(fails), fails[:8])
print("saved", SRC / "review_down8.png")
