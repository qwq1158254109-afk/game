#!/usr/bin/env python3
"""卧室布局的旧入口，保留是为了不让已有的文档和习惯失效。

    python Tools/bedroom_layout.py export|build|open

等价于 python Tools/room_layout.py bedroom <命令>。新房间请直接用 room_layout.py。
ROOT 与 find_aseprite 仍从这里导出（door_sidewall.py、player_front_idle.py 在用）。
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from room_layout import ROOT, find_aseprite, main  # noqa: E402,F401

if __name__ == "__main__":
    main(["bedroom"] + sys.argv[1:])
