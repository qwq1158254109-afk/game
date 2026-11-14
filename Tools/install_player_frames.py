"""把 Art/Baseline 的 64×64 行走帧接入 Unity 的 PinkPlayer64 管线。

用法：
    python Tools/install_player_frames.py --dir left --frames 8 [--dry-run]

    # 吃 Art/Baseline/player_seq_v1/frames/ 的重制帧（独立 idle + <dir>_walk_<N>.png）
    python Tools/install_player_frames.py --dir right --frames 4 \
        --src Art/Baseline/player_seq_v1/frames --pattern "{d}_walk_{i}" \
        --idle Art/Baseline/player_seq_v1/frames/right_idle.png

一次接入会产出：
  - 9 张 PNG + .meta（PPU32 / Point / pivot 0.4844 / 无压缩，沿用 down 帧模板）
  - 3 个 clip + .meta：Player_{Idle,Walk,Run}_<Dir>64
  - 改 New20_HomePlayer.controller 里 <Dir> 三个 state 的 m_Motion
  - 同步 Art/Baseline/frames/player_idle_<dir>.png 为该方向第 0 帧
  - 生成 256×256 循环预览 GIF（与 walk_down_preview.gif 同规格）
  - 备份被覆盖的已有文件到 _backup_<dir>8_unity_<日期>/（保留目录结构）

脚本幂等：已存在的 .meta / clip 复用原 GUID，重跑不会让 controller 引用失效。
"""

from __future__ import annotations

import argparse
import random
import re
import shutil
import sys
import uuid
from datetime import datetime
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
FRAMES_DIR = ROOT / "Assets/Art/New2_0/Characters/Home/New/PinkPlayer64/Frames"
ANIM_DIR = ROOT / "Assets/Animations/StudentGrowth/New2_0/HomeMap"
CONTROLLER = ANIM_DIR / "New20_HomePlayer.controller"
BASELINE = ROOT / "Art/Baseline/player_walk_v1"
IDLE_DIR = ROOT / "Art/Baseline/frames"
PNG_META_TEMPLATE = FRAMES_DIR / "pink_player_down_0.png.meta"

CLIP_TEMPLATE = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: __NAME__
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves: []
  m_CompressedRotationCurves: []
  m_EulerCurves: []
  m_PositionCurves: []
  m_ScaleCurves: []
  m_FloatCurves: []
  m_PPtrCurves:
  - serializedVersion: 2
    curve:
__CURVE__
    attribute: m_Sprite
    path: 
    classID: 212
    script: {fileID: 0}
    flags: 2
  m_SampleRate: __RATE__
  m_WrapMode: 0
  m_Bounds:
    m_Center: {x: 0, y: 0, z: 0}
    m_Extent: {x: 0, y: 0, z: 0}
  m_ClipBindingConstant:
    genericBindings:
    - serializedVersion: 2
      path: 0
      attribute: 0
      script: {fileID: 0}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
    pptrCurveMapping:
__MAPPING__
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {fileID: 0}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: __STOP__
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: __LOOP__
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves: []
  m_EulerEditorCurves: []
  m_HasGenericRootTransform: 0
  m_HasMotionFloatCurves: 0
  m_Events: []
"""

ANIM_META_TEMPLATE = """fileFormatVersion: 2
guid: __GUID__
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 7400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def read(p: Path) -> str:
    return p.read_bytes().decode("utf-8")


def write(p: Path, text: str) -> None:
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_bytes(text.encode("utf-8"))


def read_guid(p: Path) -> str:
    m = re.search(r"^guid:\s*([0-9a-f]{32})\s*$", read(p), re.M)
    if not m:
        raise RuntimeError(f"未找到 GUID: {p}")
    return m.group(1)


def replace_once(text: str, old: str, new: str, where: str) -> str:
    if text.count(old) != 1:
        raise RuntimeError(f"{where}: 期望 1 处 {old!r}，实际 {text.count(old)} 处")
    return text.replace(old, new, 1)


def ensure_png(src: Path, dst: Path, backup_root: Path, dry: bool) -> str:
    meta = Path(str(dst) + ".meta")
    if not dry:
        if dst.exists():
            backup(backup_root, dst)
        shutil.copy2(src, dst)

    if meta.exists():
        return read_guid(meta)
    guid = uuid.uuid4().hex
    name = dst.stem
    internal_id = random.randint(100000000, 2000000000)
    t = read(PNG_META_TEMPLATE)
    t = replace_once(t, "guid: cea5bc4154e8491a803af8ec55fe201b", f"guid: {guid}", "png meta guid")
    if t.count("pink_player_up_0") != 3:
        raise RuntimeError("png meta 模板里的 sprite 名出现次数不是 3")
    if t.count("1562078080") != 3:
        raise RuntimeError("png meta 模板里的 internalID 出现次数不是 3")
    t = t.replace("1562078080", str(internal_id))
    t = t.replace("pink_player_up_0", name)
    t = replace_once(t, "      spriteID: 8fd2f2c521924723aac0b9555b662821",
                     f"      spriteID: {uuid.uuid4().hex}", "spriteID")
    t = replace_once(t, "    spriteID: e4cb55d342454df8a0c8071871ce6a31",
                     f"    spriteID: {uuid.uuid4().hex}", "sheet spriteID")
    if not dry:
        write(meta, t)
    return guid


def clip_text(name: str, sprite_guids: list[str], rate: int, stop: float, loop: int) -> str:
    curve = "\n".join(
        f"    - time: {round(i / rate, 6):g}\n"
        f"      value: {{fileID: 21300000, guid: {g}, type: 3}}"
        for i, g in enumerate(sprite_guids)
    )
    mapping = "\n".join(
        f"    - {{fileID: 21300000, guid: {g}, type: 3}}" for g in sprite_guids
    )
    return (CLIP_TEMPLATE
            .replace("__NAME__", name)
            .replace("__CURVE__", curve)
            .replace("__RATE__", str(rate))
            .replace("__STOP__", f"{stop:g}")
            .replace("__MAPPING__", mapping)
            .replace("__LOOP__", str(loop)))


def ensure_clip(name: str, sprite_guids: list[str], rate: int, stop: float,
                loop: int, dry: bool) -> str:
    clip = ANIM_DIR / f"{name}.anim"
    meta = Path(str(clip) + ".meta")
    if meta.exists():
        guid = read_guid(meta)
    else:
        guid = uuid.uuid4().hex
        if not dry:
            write(meta, ANIM_META_TEMPLATE.replace("__GUID__", guid))
    if not dry:
        write(clip, clip_text(name, sprite_guids, rate, stop, loop))
    print(f"  clip {clip.name}: {len(sprite_guids)} 帧 / {rate}fps / {stop:g}s / guid {guid}")
    return guid


def backup(root: Path, src: Path) -> None:
    dst = root / src.relative_to(ROOT)
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)


def patch_controller(text: str, state: str, new_guid: str) -> str:
    pat = re.compile(
        r"(  m_Name: " + re.escape(state) +
        r"\r?\n(?:[^\r\n]*\r?\n)*?  m_Motion: \{fileID: 7400000, guid: )"
        r"([0-9a-f]{32})(, type: 2\})"
    )
    found = pat.search(text)
    if not found:
        raise RuntimeError(f"controller 里找不到 state {state} 的 m_Motion")
    return text[:found.start(2)] + new_guid + text[found.end(2):]


def make_gif(srcs: list[Path], out: Path, dry: bool) -> None:
    bg = Image.open(BASELINE / "walk_down_preview.gif").convert("RGB").getpixel((0, 0))
    frames = []
    for p in srcs:
        im = Image.open(p).convert("RGBA")
        canvas = Image.new("RGBA", im.size, bg + (255,))
        canvas.alpha_composite(im)
        frames.append(canvas.convert("RGB").resize((256, 256), Image.NEAREST))
    if not dry:
        frames[0].save(out, save_all=True, append_images=frames[1:],
                       duration=100, loop=0, optimize=False)
    print(f"  gif {out.name}: {len(frames)} 帧 / 100ms / 256x256 / bg {bg}")


def verify(controller_text: str, clip_guids: dict[str, str], sprite_guids: list[str]) -> None:
    guids: dict[str, list[Path]] = {}
    for p in (ROOT / "Assets").rglob("*.meta"):
        m = re.search(r"^guid:\s*([0-9a-f]{32})\s*$", read(p), re.M)
        if m:
            guids.setdefault(m.group(1), []).append(p)
    dup = {g: ps for g, ps in guids.items() if len(ps) > 1}
    print(f"  扫描 Assets/*.meta: {len(guids)} 个 GUID，重复 {len(dup)} 个")
    if dup:
        for g, ps in list(dup.items())[:5]:
            print("   DUP", g, [str(x) for x in ps])
        raise RuntimeError("存在重复 GUID")

    for g in sprite_guids:
        if g not in guids:
            raise RuntimeError(f"sprite GUID 无对应 .meta: {g}")
    for name, g in clip_guids.items():
        if g not in guids:
            raise RuntimeError(f"clip {name} 的 GUID 无对应 .meta: {g}")
    motions = re.findall(r"m_Motion: \{fileID: 7400000, guid: ([0-9a-f]{32}), type: 2\}",
                         controller_text)
    missing = [g for g in motions if g not in guids]
    print(f"  controller 的 {len(motions)} 个 m_Motion 引用，缺失 {len(missing)} 个")
    if missing:
        raise RuntimeError(f"controller 有悬空引用: {missing}")


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dir", required=True, choices=["left", "right", "up", "down"])
    ap.add_argument("--frames", type=int, required=True)
    ap.add_argument("--src", default="", help="源帧目录，默认 Art/Baseline/player_walk_v1")
    ap.add_argument("--pattern", default="{d}_{i}",
                    help="源帧文件名模板（不含 .png），默认 {d}_{i}；重制帧用 {d}_walk_{i}")
    ap.add_argument("--idle", default="",
                    help="独立 idle 帧路径；不传则沿用第 0 帧（旧行为）")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    d = a.dir
    cap = d.capitalize()
    src_dir = ROOT / a.src if a.src else BASELINE
    srcs = [src_dir / (a.pattern.format(d=d, i=i) + ".png") for i in range(a.frames)]
    for p in srcs:
        if not p.exists():
            raise RuntimeError(f"缺少源帧: {p}")
    idle_src = ROOT / a.idle if a.idle else srcs[0]
    if not idle_src.exists():
        raise RuntimeError(f"缺少 idle 帧: {idle_src}")

    backup_root = ROOT / f"_backup_{d}8_unity_{datetime.now():%Y%m%d}"
    print(f"接入方向 {d} / {a.frames} 帧 / 备份 {backup_root.name}")

    if not a.dry_run:
        backup(backup_root, CONTROLLER)
        idle_ref = IDLE_DIR / f"player_idle_{d}.png"
        if idle_ref.exists():
            backup(backup_root, idle_ref)

    walk_guids = []
    for i, src in enumerate(srcs):
        g = ensure_png(src, FRAMES_DIR / f"pink_player_{d}_{i}.png", backup_root, a.dry_run)
        walk_guids.append(g)
    idle_guid = ensure_png(idle_src, FRAMES_DIR / f"pink_player_{d}_idle.png",
                           backup_root, a.dry_run)
    print(f"  PNG {a.frames + 1} 张 + meta，sprite GUID 共 {len(walk_guids) + 1} 个"
          f"（idle 源 {idle_src.name}）")

    if not a.dry_run:
        shutil.copy2(idle_src, IDLE_DIR / f"player_idle_{d}.png")

    # 走路 100ms/帧（10fps）；跑步沿用同一批帧加速到 83ms/帧（12fps），符合 6-12fps 工作帧率
    clips = {
        f"Player_Idle_{cap}64": ([idle_guid], 4, 0.25, 0),
        f"Player_Walk_{cap}64": (walk_guids, 10, round(a.frames / 10, 6), 1),
        f"Player_Run_{cap}64": (walk_guids, 12, round(a.frames / 12, 6), 1),
    }
    clip_guids = {
        name: ensure_clip(name, guids, rate, stop, loop, a.dry_run)
        for name, (guids, rate, stop, loop) in clips.items()
    }

    text = read(CONTROLLER)
    for state, name in ((f"Player_Idle_{cap}", f"Player_Idle_{cap}64"),
                        (f"Player_Walk_{cap}", f"Player_Walk_{cap}64"),
                        (f"Player_Run_{cap}", f"Player_Run_{cap}64")):
        text = patch_controller(text, state, clip_guids[name])
        print(f"  controller state {state} -> {name}")
    if not a.dry_run:
        write(CONTROLLER, text)

    make_gif(srcs, BASELINE / f"walk_{d}_preview.gif", a.dry_run)

    if a.dry_run:
        print("DRY-RUN 完成，未写入任何文件")
        return
    verify(text, clip_guids, walk_guids + [idle_guid])
    print("RESULT PASS")


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print("RESULT FAIL:", exc)
        sys.exit(1)
