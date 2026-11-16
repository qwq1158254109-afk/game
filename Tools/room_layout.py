#!/usr/bin/env python3
"""房间 Aseprite 布局的入口脚本（家里四间房和教室共用）。

    python Tools/room_layout.py <房间> export   # 把 <房间>_layout.aseprite 导出成 Unity 用的 PNG + JSON
    python Tools/room_layout.py <房间> build    # 从零重建 <房间>_layout.aseprite（会覆盖手工布局！）
    python Tools/room_layout.py <房间> open     # 用 Aseprite 界面打开布局文件

<房间> 目前可以是 bedroom、living、kitchen、study，以及教室 school（整图底图模式）。

日常流程：open → 在 Aseprite 里挪图层 → 保存 → export →
Unity 菜单 Tools/Student Growth/Maps/<Bedroom|Living Room|Kitchen|Study>/Rebuild From Aseprite Layout。

初始布局写在 Tools/aseprite/rooms/<房间>.lua；图层与切片的约定见 Tools/aseprite/room_layout_build.lua 顶部。

Aseprite 的位置按这个顺序找：环境变量 ASEPRITE → PATH 里的 aseprite → 几个常见安装目录。
不写死工程路径：工程根目录取本文件的上一级。
"""
import os
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# 房间名 → Assets/Art/Pixel/Generated/HomeRooms/ 下的产物目录名
ROOMS = {
    "bedroom": "Bedroom",
    "living": "Living",
    "kitchen": "Kitchen",
    "study": "Study",
}

# 「整图底图」房间：产物目录和家具贴图目录都不在 HomeRooms 下，单独给（工程相对路径）
SPECIAL = {
    "school": {
        "out": "Assets/Art/New2_0/School/Editable/Layout",
        "props": "Assets/Art/New2_0/School/Editable/Props",
    },
}

CANDIDATES = [
    r"E:\Aseprite\aseprite\build\bin\aseprite.exe",
    r"C:\Program Files\Aseprite\Aseprite.exe",
    r"C:\Program Files (x86)\Aseprite\Aseprite.exe",
    r"C:\Program Files (x86)\Steam\steamapps\common\Aseprite\Aseprite.exe",
]


def find_aseprite():
    env = os.environ.get("ASEPRITE")
    if env and os.path.isfile(env):
        return env
    on_path = shutil.which("aseprite")
    if on_path:
        return on_path
    for path in CANDIDATES:
        if os.path.isfile(path):
            return path
    sys.exit("找不到 Aseprite。请设置环境变量 ASEPRITE 指向 aseprite.exe。")


def layout_path(room):
    return os.path.join(ROOT, "Tools", "aseprite", room + "_layout.aseprite")


def out_dir(room):
    if room in SPECIAL:
        return os.path.join(ROOT, *SPECIAL[room]["out"].split("/"))
    return os.path.join(ROOT, "Assets", "Art", "Pixel", "Generated", "HomeRooms", ROOMS[room])


def run_script(name, room, extra=None):
    """跑一个 Aseprite 脚本。extra 是额外的 --script-param（字典），回归比对时用来改输出位置。"""
    exe = find_aseprite()
    script = os.path.join(ROOT, "Tools", "aseprite", name)
    params = {"root": ROOT.replace("\\", "/"), "room": room}
    if room in SPECIAL:
        params["props"] = (ROOT + "/" + SPECIAL[room]["props"]).replace("\\", "/")
        params["outdir"] = out_dir(room).replace("\\", "/")
    params.update(extra or {})
    cmd = [exe, "-b"]
    for key, value in params.items():
        cmd += ["--script-param", "%s=%s" % (key, value)]
    cmd += ["--script", script]
    result = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    output = (result.stdout or "") + (result.stderr or "")
    sys.stdout.buffer.write(output.encode("utf-8", errors="replace"))
    sys.stdout.flush()
    if result.returncode != 0:
        sys.exit("Aseprite 退出码 %d" % result.returncode)
    return output


def main(argv=None):
    argv = sys.argv[1:] if argv is None else argv
    if len(argv) < 2 or (argv[0] not in ROOMS and argv[0] not in SPECIAL):
        sys.exit(__doc__)

    room, command = argv[0], argv[1]
    layout = layout_path(room)
    name = os.path.basename(layout)
    if command == "build":
        if os.path.exists(layout) and "--force" not in argv:
            sys.exit("%s 已存在。build 会覆盖手工布局，确认要重建请加 --force。" % name)
        run_script("room_layout_build.lua", room)
    elif command == "export":
        if not os.path.exists(layout):
            sys.exit("还没有布局文件，先跑：python Tools/room_layout.py %s build" % room)
        os.makedirs(out_dir(room), exist_ok=True)
        output = run_script("room_layout_export.lua", room)
        if "PASS" not in output:
            sys.exit("导出有问题（见上面的 PROBLEM 行），不要拿这份结果去重建场景。")
    elif command == "open":
        subprocess.Popen([find_aseprite(), layout])
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
