#!/usr/bin/env python3
"""卧室 Aseprite 布局的入口脚本。

    python Tools/bedroom_layout.py export   # 把 bedroom_layout.aseprite 导出成 Unity 用的 PNG + JSON
    python Tools/bedroom_layout.py build    # 从零重建 bedroom_layout.aseprite（会覆盖手工布局！）
    python Tools/bedroom_layout.py open     # 用 Aseprite 界面打开布局文件

日常流程：open → 在 Aseprite 里挪图层 → 保存 → export →
Unity 菜单 Tools/Student Growth/Maps/Bedroom/Rebuild From Aseprite Layout。

Aseprite 的位置按这个顺序找：环境变量 ASEPRITE → PATH 里的 aseprite → 几个常见安装目录。
不写死工程路径：工程根目录取本文件的上一级。
"""
import os
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LAYOUT = os.path.join(ROOT, "Tools", "aseprite", "bedroom_layout.aseprite")
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Pixel", "Generated", "HomeRooms", "Bedroom")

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


def run_script(name):
    exe = find_aseprite()
    script = os.path.join(ROOT, "Tools", "aseprite", name)
    cmd = [exe, "-b", "--script-param", "root=" + ROOT.replace("\\", "/"), "--script", script]
    result = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    output = (result.stdout or "") + (result.stderr or "")
    sys.stdout.buffer.write(output.encode("utf-8", errors="replace"))
    if result.returncode != 0:
        sys.exit("Aseprite 退出码 %d" % result.returncode)
    return output


def main():
    command = sys.argv[1] if len(sys.argv) > 1 else ""
    if command == "build":
        if os.path.exists(LAYOUT) and "--force" not in sys.argv:
            sys.exit("bedroom_layout.aseprite 已存在。build 会覆盖手工布局，确认要重建请加 --force。")
        run_script("bedroom_layout_build.lua")
    elif command == "export":
        if not os.path.exists(LAYOUT):
            sys.exit("还没有布局文件，先跑：python Tools/bedroom_layout.py build")
        os.makedirs(OUT_DIR, exist_ok=True)
        output = run_script("bedroom_layout_export.lua")
        if "PASS" not in output:
            sys.exit("导出有问题（见上面的 PROBLEM 行），不要拿这份结果去重建场景。")
    elif command == "open":
        subprocess.Popen([find_aseprite(), LAYOUT])
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
