#!/usr/bin/env python3
"""生成侧墙门素材（关门 + 3 帧开门）。

    python Tools/door_sidewall.py

规格与色板写在 Tools/aseprite/door_sidewall_build.lua 顶部的 SPECC 注释里。
Aseprite 的查找方式与 Tools/bedroom_layout.py 相同（环境变量 ASEPRITE → PATH → 常见目录）。
"""
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bedroom_layout import ROOT, find_aseprite  # noqa: E402


def main():
    script = os.path.join(ROOT, "Tools", "aseprite", "door_sidewall_build.lua")
    cmd = [find_aseprite(), "-b", "--script-param", "root=" + ROOT.replace("\\", "/"), "--script", script]
    result = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    output = (result.stdout or "") + (result.stderr or "")
    sys.stdout.buffer.write(output.encode("utf-8", errors="replace"))
    if result.returncode != 0 or "PASS" not in output:
        sys.exit("生成失败，见上面的输出。")


if __name__ == "__main__":
    main()
