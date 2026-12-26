#!/usr/bin/env bash
# PreToolUse 入口：只负责定位 Python 与 fail-closed 兜底，业务规则在 command_guard.py。
# 放在 Tools/CommandGuard/ 而非 .codebuddy/，避免写入受保护路径。
set -u
HERE="$(dirname "$0")"
SCRIPT="$HERE/command_guard.py"

# 相对路径找不到时，依次回退到 CodeBuddy / Claude / 当前工作目录。
if [ ! -f "$SCRIPT" ]; then
  ROOT="${CODEBUDDY_PROJECT_DIR:-${CLAUDE_PROJECT_DIR:-$PWD}}"
  if [ -f "$ROOT/Tools/CommandGuard/command_guard.py" ]; then
    SCRIPT="$ROOT/Tools/CommandGuard/command_guard.py"
  fi
fi

if command -v python3 >/dev/null 2>&1; then
  PY="python3"
else
  PY="python"
fi

if "$PY" "$SCRIPT"; then
  exit 0
fi

printf '%s\n' '{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"ask","permissionDecisionReason":"[命令守卫] 钩子脚本执行失败，已按最小权限原则暂停并请求确认。请检查 Tools/CommandGuard/ 下的 command_guard.py、command-policy.json 与 Python 环境。"},"systemMessage":"[命令守卫] 钩子异常，已转为人工确认。"}'
exit 0
