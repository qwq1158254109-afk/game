# aseprite-mcp 配置说明

> 配置日期：2026-11-10
> 目标仓库：<https://github.com/diivi/aseprite-mcp>
> 结论：**已接入并在 CodeBuddy 中可用**，握手 / 工具列表 / 建画布 → 画像素 → 导出 PNG 全链路实测通过。

---

## 1. 生效的配置

配置文件：`C:\Users\cyl\.codebuddy\mcp.json`（用户级，与 `mcp-unity`、`windows-mcp` 同文件）。

```json
"aseprite": {
  "command": "E:\\Aseprite\\aseprite-mcp\\.venv\\Scripts\\python.exe",
  "args": [
    "-m",
    "aseprite_mcp"
  ],
  "env": {
    "PYTHONPATH": "E:\\Aseprite\\aseprite-mcp",
    "ASEPRITE_PATH": "E:\\Aseprite\\build\\bin\\aseprite.exe",
    "ASEPRITE_TIMEOUT_SECONDS": "120",
    "PYTHONUTF8": "1",
    "PYTHONIOENCODING": "utf-8"
  }
}
```

### 各字段作用

| 字段 | 作用 |
| --- | --- |
| `command` | 直接用仓库自带 `.venv` 的解释器（Python 3.13.18），绕开 `uv` 的依赖同步 |
| `args` | `-m aseprite_mcp`，入口即 `aseprite_mcp/__main__.py` → `mcp.run(transport='stdio')` |
| `PYTHONPATH` | 让 `-m aseprite_mcp` 在任意工作目录都能找到包（客户端 cwd 不是仓库目录） |
| `ASEPRITE_PATH` | **必填**。`core/commands.py` 走 `os.getenv('ASEPRITE_PATH', 'aseprite')`，而 `aseprite` 不在 PATH |
| `ASEPRITE_TIMEOUT_SECONDS` | 默认 60s，放宽到 120s 避免自编译版本首次启动被误杀 |
| `PYTHONUTF8` / `PYTHONIOENCODING` | Windows 控制台默认 GBK，不锁 UTF-8 会在输出非 ASCII 时污染 stdio 协议流 |

### 为什么不用官方 README 的 `uv run`

README 推荐 `uv --directory <repo> run -m aseprite_mcp`，本机未采用，原因：

1. `uv` 不在 PATH（实际在 `C:\Users\cyl\.local\bin\uv.exe`，版本 0.13.7），必须写绝对路径；
2. `uv run` 每次启动都会校验 `.venv` 与 `uv.lock` 是否一致，理论上可能触发重新解析（联网）；直连解释器行为完全确定；
3. `.venv` 依赖已齐备（`mcp 1.6.0` / `pillow 12.3.0` / `python-dotenv` / `httpx`），无同步需求。

若需要改回官方形态：

```json
"command": "C:\\Users\\cyl\\.local\\bin\\uv.exe",
"args": ["--frozen", "--directory", "E:\\Aseprite\\aseprite-mcp", "run", "-m", "aseprite_mcp"]
```

---

## 2. 本机环境清单（均为实测）

| 项 | 值 |
| --- | --- |
| MCP 仓库副本 | `E:\Aseprite\aseprite-mcp\`（解压副本，**无 `.git`**；代码为最新版，123 个工具齐全） |
| Python 解释器 | `E:\Aseprite\aseprite-mcp\.venv\Scripts\python.exe` → 3.13.18 |
| Aseprite 本体 | `E:\Aseprite\build\bin\aseprite.exe`（21,546,496 字节，自编译） |
| Aseprite 源码 | `E:\Aseprite\aseprite\`（含 `.git`，仅供重编译） |
| 仓库 `.env` | `E:\Aseprite\aseprite-mcp\.env`，内容为同样的 `ASEPRITE_PATH` / `ASEPRITE_TIMEOUT_SECONDS`（CLI 手工运行时的双保险） |

> `aseprite.exe --version` 无 stdout 输出，**不代表不可用**。判据请用 `-b --script` 批处理（见 §4）。

---

## 3. 在对话中怎么用

配置已生效后，直接在对话里描述需求即可，工具名形如 `aseprite/create_canvas`、`aseprite/draw_pixels`、`aseprite/export_animation`。

推荐工作流（与仓库 README 一致）：

```text
规划调色板 → 分层（背景/身体/装备/特效）→ 由粗到细绘制
→ 每轮 view_sprite 自检并修正 → adjust_hsl / apply_dither_gradient / outline_cel 上明暗与描边
→ 用 cel 系工具做补间 → compare_frames / get_bounds 验证 → export_animation 出图
```

### 与项目美术规范的衔接

按 `AGENTS.md` §10.1，**成品素材只能落在 `Assets/Art/New2_0/`（角色/道具/地块/家具）或 `Assets/Art/Pixel/`（UI 与房间底图）**。
用本 MCP 产出的中间文件建议先写到 ASCII 路径（例如 `E:\Aseprite\out\`），验收后再入库；入库前需跑 `python Tools/fix_pixel_art.py <路径>` 过门控，并注意该工具会把「真像素但大面积色块」误判为伪像素（详见 §10.1 第 5 条）。

---

## 4. 验证方法

### 4.1 单点验伪：Aseprite 宿主是否可用

```powershell
$lua = "local spr = Sprite(8, 8)`nspr:saveAs('E:/Aseprite/_mcp_verify/cli_probe/cli_probe.png')"
Set-Content "$env:TEMP\probe.lua" $lua -Encoding ascii
& "E:\Aseprite\build\bin\aseprite.exe" -b --script "$env:TEMP\probe.lua"
```

预期：`exit=0`，约 0.2s，输出 PNG。若这步失败，MCP 必然不可用，先修宿主再谈配置。

### 4.2 全链路：MCP 服务握手 + 真实出图

以子进程方式拉起服务，走 stdio 发 `initialize` → `tools/list` → `tools/call`，参数与 §1 的 `env` 保持一致。

**本次实测结果（2026-11-10）**：

| 步骤 | 结果 |
| --- | --- |
| `initialize` | OK，0.86s，`server=aseprite 1.6.0`，`protocol=2024-11-05`，下发 2611 字符 instructions |
| `tools/list` | OK，**123 个工具**，`create_canvas` / `draw_pixels` / `export_sprite` / `list_palette_presets` / `view_sprite` 全部存在 |
| `list_palette_presets` | 返回 gameboy / monochrome / grayscale_4 等预设（纯内存，不发子进程） |
| `create_canvas` 32×32 | 0.22s，生成 `.aseprite` |
| `draw_pixels` ×256 | 0.23s |
| `export_sprite` → png | 0.22s，128 字节 |
| 产物校验 | PIL 读回：`size (32,32) mode RGBA`，`(16,16)=(255,51,102)` 即 `#FF3366`，`(0,0)` 透明 |

两层都过才算配置完成：**纯内存工具**证明 stdio 握手正常，**真实出图**证明 `ASEPRITE_PATH` 与超时生效。

### 4.3 客户端内验证

新增 MCP 条目后**当前会话不会自动感知**，需重载 MCP 配置或重启客户端。重启后在 MCP 列表中应能看到 `aseprite`，工具数量 123。

---

## 5. 常见故障排查

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| 服务启动即退出，stderr 有 `ModuleNotFoundError: aseprite_mcp` | `PYTHONPATH` 缺失或路径写错 | 确认 `PYTHONPATH=E:\Aseprite\aseprite-mcp`（仓库根，不含 `aseprite_mcp` 子目录） |
| 工具能列出，但任何绘图工具报 `FileNotFoundError` / `aseprite 不是内部或外部命令` | `ASEPRITE_PATH` 没生效，回退到裸 `aseprite` | 检查 `env` 里的 `ASEPRITE_PATH`；`dotenv.load_dotenv` 默认**不覆盖**已有环境变量，所以 MCP `env` 优先级最高 |
| 导出/批量操作报超时 | 默认 60s 不够（大图或首次冷启动） | 调大 `ASEPRITE_TIMEOUT_SECONDS`，本次已设 120 |
| 输出乱码 / `UnicodeEncodeError`，或客户端解析 JSON-RPC 失败 | Windows 控制台 GBK 编码 | 必须有 `PYTHONUTF8=1` + `PYTHONIOENCODING=utf-8` |
| `initialize` 超时 | 解释器路径错（例如指到了 `py.exe`） | 用 `.venv\Scripts\python.exe` 绝对路径，且确认该文件存在 |
| 某些工具名不存在 | 仓库副本过旧 | 本副本已是最新（123 工具）；如需更新，直接覆盖源码后确认 `.venv` 依赖仍满足 `pyproject.toml` |

---

## 6. 回滚

配置前备份：`E:\大创项目\_backup_aseprite-mcp_20261110\mcp.json`（该目录已被 `.gitignore` 的 `/_backup_*/` 覆盖，不会进版本库）。

```powershell
Copy-Item "E:\大创项目\_backup_aseprite-mcp_20261110\mcp.json" "C:\Users\cyl\.codebuddy\mcp.json" -Force
```

回滚后重启客户端即可。仓库侧的 `.env` 可直接删除，不影响其他系统。

---

## 7. 安全提醒

- `run_lua_script` 会在宿主机**无沙箱执行任意 Lua 代码**，只接受可信脚本；不要执行来源不明的 Lua。
- `ASEPRITE_PATH` 指向自编译二进制，若重新编译导致路径变化（例如改成 `build\bin\aseprite-release.exe`），必须同步更新 `mcp.json` 与 `.env`。
- 本 MCP 不需要 Steam 凭证 / Docker，`sample.env` 里的 `STEAM_*` 分支不要启用。
