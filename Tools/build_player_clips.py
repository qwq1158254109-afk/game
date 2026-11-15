"""Rebuild the eight player Walk/Run clips (plus the four Idle clips) from a table.

The Idle clips are a two-frame breath: pink_player_{dir}_idle.png (0.75 s) then
pink_player_{dir}_idle_b.png (0.5 s, upper body 1 px lower), looping. Both PNGs come
from Tools/build_player_idle.py, which also decides which walk frame the idle pose is.

Why this exists: the clips were previously hand-edited, so the four directions
ended up with different key counts and therefore different cycle lengths. The
animator switches states with zero blend time, so turning a corner changed the
cadence mid-stride. Keeping the timing in one table makes that impossible.

Key pattern per direction (sprite index into pink_player_{dir}_{k}.png):

    down   接触 下沉 跨步 上升     0 1 2 3     second contact mirrored from the first
    up     接触 下沉 跨步 上升     0 1 2 3     same, from the generated back sheet
    left   接触 下沉 跨步 上升     0 1 2 3     full alternating cycle
    right  接触 下沉 跨步 上升     0 1 2 3     mirrored copy of left

Walk = 4 keys @ 0.125 s (8 fps), cycle 0.5 s. Run = 4 keys @ 0.0625 s (16 fps),
cycle 0.25 s. Both are identical for all four directions.

Sprite GUIDs are read from the .png.meta files so a reimport that changes a GUID
cannot silently desync the clips.

Usage:
    python Tools/build_player_clips.py
"""

import os
import re
import sys

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAME_DIR = os.path.join(PROJECT, "Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames")
CLIP_DIR = os.path.join(PROJECT, "Assets/Animations/StudentGrowth/New2_0/HomeMap")

# 每方向的键表（时间, 帧序号）。四个方向现在都是 4 个真相位（正/背面的「跨步接触」
# 由 Tools/prep_walk_sheet.py --mirror-from 或 Tools/build_player_frames.py 的
# MIRROR_BELOW 把腿镜像得到），所以四向统一 4 键、周期 0.5 s。
WALK_KEYS = {
    "down": [(0.0, 0), (0.125, 1), (0.25, 2), (0.375, 3)],
    "up": [(0.0, 0), (0.125, 1), (0.25, 2), (0.375, 3)],
    "left": [(0.0, 0), (0.125, 1), (0.25, 2), (0.375, 3)],
    "right": [(0.0, 0), (0.125, 1), (0.25, 2), (0.375, 3)],
}
RUN_KEYS = {
    "down": [(0.0, 0), (0.0625, 1), (0.125, 2), (0.1875, 3)],
    "up": [(0.0, 0), (0.0625, 1), (0.125, 2), (0.1875, 3)],
    "left": [(0.0, 0), (0.0625, 1), (0.125, 2), (0.1875, 3)],
    "right": [(0.0, 0), (0.0625, 1), (0.125, 2), (0.1875, 3)],
}
STOP_WALK = {"down": 0.5, "up": 0.5, "left": 0.5, "right": 0.5}
STOP_RUN = {"down": 0.25, "up": 0.25, "left": 0.25, "right": 0.25}

# 静止是两帧呼吸（2026-11-15）：A = 站姿，B = 上半身下移 1 px。两张都由
# Tools/build_player_idle.py 生成（A 取哪张行走帧也由它决定：正背面第 1 帧、侧向第 3 帧）。
# 两帧不等时（0.75 s + 0.5 s）：等时会读成节拍器。采样率 4 → 时间必须是 0.25 的整数倍。
IDLE_KEYS = [(0.0, "pink_player_{dir}_idle.png"), (0.75, "pink_player_{dir}_idle_b.png")]
IDLE_STOP = 1.25

HEADER = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: @@NAME@@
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
"""

TAIL = """    attribute: m_Sprite
    path: 
    classID: 212
    script: {fileID: 0}
    flags: 2
  m_SampleRate: @@SAMPLE_RATE@@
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
@@MAPPING@@
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {fileID: 0}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: @@STOP_TIME@@
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: @@LOOP@@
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


def sprite_guid(png_name):
    meta = os.path.join(FRAME_DIR, png_name + ".meta")
    if not os.path.exists(meta):
        sys.exit(f"missing meta: {meta}")
    with open(meta, "r", encoding="utf-8") as fh:
        m = re.search(r"^guid: ([0-9a-f]{32})$", fh.read(), re.MULTILINE)
    if not m:
        sys.exit(f"no guid in {meta}")
    return m.group(1)


def build_clip(name, keys, sample_rate, stop_time, loop):
    """keys: list of (time, png file name)."""
    guids = [sprite_guid(png) for _, png in keys]

    curve = "".join(
        "    - time: {t}\n      value: {{fileID: 21300000, guid: {g}, type: 3}}\n".format(
            t=("{:g}".format(time)), g=guid)
        for (time, _), guid in zip(keys, guids)
    )

    unique = []
    for guid in guids:
        if guid not in unique:
            unique.append(guid)
    mapping = "".join("    - {fileID: 21300000, guid: %s, type: 3}\n" % g for g in unique)

    body = HEADER.replace("@@NAME@@", name) + curve
    body += (TAIL
             .replace("@@SAMPLE_RATE@@", str(sample_rate))
             .replace("@@MAPPING@@", mapping.rstrip("\n"))
             .replace("@@STOP_TIME@@", "{:g}".format(stop_time))
             .replace("@@LOOP@@", str(loop)))
    return body


def main():
    written = []

    for direction in ("down", "up", "left", "right"):
        def resolve(table):
            return [(t, f"pink_player_{direction}_{i}.png") for t, i in table[direction]]

        for prefix, keys, rate, stop in (
            ("Walk", resolve(WALK_KEYS), 8, STOP_WALK[direction]),
            ("Run", resolve(RUN_KEYS), 16, STOP_RUN[direction]),
        ):
            clip_name = f"Player_{prefix}_{direction.capitalize()}"
            text = build_clip(clip_name, keys, rate, stop, 1)
            path = os.path.join(CLIP_DIR, clip_name + ".anim")
            with open(path, "w", encoding="utf-8", newline="\n") as fh:
                fh.write(text)
            written.append((clip_name, [os.path.basename(p) for _, p in keys], stop))

        idle_name = f"Player_Idle_{direction.capitalize()}"
        idle_keys = [(t, name.format(dir=direction)) for t, name in IDLE_KEYS]
        text = build_clip(idle_name, idle_keys, 4, IDLE_STOP, 1)
        path = os.path.join(CLIP_DIR, idle_name + ".anim")
        with open(path, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(text)
        written.append((idle_name, [name for _, name in idle_keys], IDLE_STOP))

    for clip_name, frames, stop in written:
        print(f"{clip_name:22s} stopTime {stop:<6g} -> {', '.join(frames)}")


if __name__ == "__main__":
    main()
