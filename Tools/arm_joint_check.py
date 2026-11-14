"""直立摆臂行走帧的「骨骼绑定 / 关节约束 / 动画参数」只读检查。

事实前提：本项目是逐帧 sprite 动画，没有骨骼绑定、没有 IK、没有关节组件。
因此检查对象是等效约束：
  A 肩部接合区的局部透明缝（手臂是否长在肩上）
  B 生成脚本里的手写位移常量表（肩恒 0、相邻段 <=1px、极限 <=4px）
  C 动画参数（非等时帧时长、8 帧摆动周期、直立不变量、手臂范围）
  D 动画通道事实核对（m_Sprite PPtr 曲线 / 无 IK / 无 bones）

用法：python Tools/arm_joint_check.py
"""

from pathlib import Path
import hashlib
import re
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Art/Baseline/player_arm_walk_v1"
DIRS = ["down", "up", "left", "right"]
DUR = [160, 110, 90, 110, 160, 110, 90, 110]
SLEEVE = {
    (0xFF, 0xFE, 0xFF), (0xD7, 0xD1, 0xDE), (0xC0, 0xB7, 0xC9),
    (0xFA, 0xE0, 0xE1), (0xD3, 0x7F, 0xA0),
}
JOINTS = [(20, 32), (33, 45)]

fails = []
print("=" * 72)
print("arm_joint_check: 肩部衔接 / 关节约束 / 动画参数 / 动画通道")
print("=" * 72)

for d in DIRS:
    frames = [Image.open(SRC / f"{d}_walk_{i}.png").convert("RGBA") for i in range(8)]
    outer, hand, upright = [], [], []
    for i, im in enumerate(frames):
        px = im.load()

        # A 只检查肩线到上臂 y33..38：局部接合区内若出现 >=2px 透明缝即判定脱节
        for lo, hi in JOINTS:
            for y in range(33, 39):
                segs = []
                for x in range(lo, hi + 1):
                    if px[x, y][3] > 0:
                        if segs and x == segs[-1][1] + 1:
                            segs[-1] = (segs[-1][0], x)
                        else:
                            segs.append((x, x))
                for a, b in zip(segs, segs[1:]):
                    if b[0] - a[1] - 1 >= 2:
                        fails.append(f"{d} F{i} 肩部 y{y} 断开 {a[1]+1}..{b[0]-1}")

        # C 手臂范围：填充色最外 x 不得越过 14（防止再次被拉远）
        arm_xs = [x for y in range(33, 47) for x in range(0, 33)
                  if px[x, y][3] > 0 and px[x, y][:3] in SLEEVE]
        if arm_xs:
            outer.append(min(arm_xs))
            if min(arm_xs) < 14:
                fails.append(f"{d} F{i} 手臂伸到 x{min(arm_xs)}（<14）")

        # C 手部（y42..46）质心，作为每帧摆幅读数
        hxs = [x for y in range(42, 47) for x in range(10, 33)
               if px[x, y][3] > 0 and px[x, y][:3] in SLEEVE]
        hand.append(round(sum(hxs) / len(hxs), 2) if hxs else 0.0)

        # C 直立不变量：头与腿全帧逐像素一致
        upright.append(hashlib.md5(
            im.crop((0, 0, 64, 33)).tobytes() + im.crop((0, 48, 64, 63)).tobytes()
        ).hexdigest())

    span = max(hand) - min(hand)
    if len(set(upright)) != 1:
        fails.append(f"{d} 直立不变量被破坏")
    if span < 1.0:
        fails.append(f"{d} 手部几乎不摆动（极差 {span:.2f}px）")
    if abs(hand[0] - hand[4]) < 1.0:
        fails.append(f"{d} 两个关键帧姿态过近")
    if any(abs(b - a) > 3.0 for a, b in zip(hand, hand[1:])):
        fails.append(f"{d} 相邻帧手部跳变>3px")
    if DUR[0] != 160 or DUR[4] != 160 or DUR[2] != 90 or DUR[6] != 90:
        fails.append(f"{d} 帧时长参数异常")
    if not (hand[0] > hand[2] > hand[4] and hand[4] < hand[6] < hand[0]):
        fails.append(f"{d} 摆动未形成 8 帧周期 {hand}")

    print(f"{d:6s} 直立={len(set(upright)) == 1}  最外x={min(outer)}  "
          f"手部极差={span:.2f}px  极值/中性帧=160/90ms  读数={hand}")

# B 关节约束：直接核对生成脚本里的手写位移常量表
lua = (SRC / "build_frames.lua").read_text(encoding="utf-8", errors="replace")
m = re.search(r"local SHIFT = \{(.*?)\n\}", lua, re.S)
if not m:
    fails.append("未找到 SHIFT 常量表")
else:
    rows = [[int(v) for v in r.replace(" ", "").split(",") if v]
            for r in re.findall(r"\{([^}]*)\}", m.group(1))]
    if len(rows) != 8:
        fails.append(f"SHIFT 帧数 {len(rows)} != 8")
    for i, r in enumerate(rows):
        if len(r) != 5:
            fails.append(f"SHIFT F{i} 段数 {len(r)} != 5")
            continue
        if r[0] != 0:
            fails.append(f"SHIFT F{i} 肩档 {r[0]} != 0")
        if any(abs(b - a) > 1 for a, b in zip(r, r[1:])):
            fails.append(f"SHIFT F{i} 相邻段跳变>1px {r}")
        if max(abs(v) for v in r) > 4:
            fails.append(f"SHIFT F{i} 位移超 ±4 {r}")
    print(f"关节约束: SHIFT {len(rows)} 帧 × 5 段，肩恒 0、相邻段 <=1px、极限 <=4px")

dur_txt = re.search(r"local DUR = \{([^}]*)\}", lua)
if not dur_txt or [int(v) for v in dur_txt.group(1).replace(" ", "").split(",") if v] != DUR:
    fails.append("帧时长表与检查基准不一致")
else:
    print(f"动画参数: DUR={DUR}，总周期 {sum(DUR)}ms")

# D 动画通道事实核对
ctrl = ROOT / "Assets/Animations/StudentGrowth/New2_0/HomeMap/New20_HomePlayer.controller"
clip = ROOT / "Assets/Animations/StudentGrowth/New2_0/HomeMap/Player_Walk_Left64.anim"
if ctrl.exists() and clip.exists():
    c = ctrl.read_text(encoding="utf-8", errors="replace")
    a = clip.read_text(encoding="utf-8", errors="replace")
    ik = "m_IKPass: 1" in c
    sprite_curve = "attribute: m_Sprite" in a
    bones = "SpriteSkin" in a or "m_Bones: [" in c
    print(f"动画通道: IK={ik} / SpriteSkin或Bones={bones} / m_Sprite曲线={sprite_curve}")
    if ik or bones or not sprite_curve:
        fails.append("动画通道与预期不符：应为纯逐帧 m_Sprite 曲线")

print("-" * 72)
if fails:
    for f in fails:
        print("FAIL", f)
    print("RESULT FAIL", len(fails))
    raise SystemExit(1)
print("RESULT PASS")
