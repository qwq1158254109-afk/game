# 主角静止帧：meowa 重生成用的参考图与提示词（2026-11-02）

## 1. 目标

生成 **同一角色的四向站姿**（正面 / 背面 / 左侧 / 右侧），用来替换现在的「静止帧 = 行走第 1 帧」。
要求：**人物与现有行走帧一模一样**，只有姿势从「迈半步」变成「并脚站立」。

## 2. 硬约束（不满足就得重出）

| 项 | 值 | 原因 |
| --- | --- | --- |
| 画布 | 每个姿势 64×64，四向拼成 **2×2 表**（128×128 或等比例放大） | `Tools/prep_walk_sheet.py` 按 2×2 切格 |
| 背景 | **纯白 #FFFFFF**，不要透明、不要渐变、不要地面阴影 | 脚本用 flood fill 把白底转 alpha |
| 构图 | 每个角色**居中**在各自格子里，**脚踩格子底部**，四周留 2–3 px 空隙 | 切格后按脚底行对齐 |
| 身高 | 角色占格子高度约 **90%**（64 px 里 58–59 px） | 与行走帧同高，否则转向会忽高忽低 |
| 头身比 | 约 **2.2 头身**：头顶到下巴约占全高 45%，身体占 55% | 现有帧实测：头顶第 4 行、领结第 30 行、脚底第 62 行 |
| 风格 | 像素风、**平涂**、**1 px 深色描边**、无抗锯齿、无渐变、无抖动 | 全工程统一 16 色调色板 |
| 配色 | 只用下面 16 色，不要新增颜色 | `Tools/prep_walk_frame.py` 的 `PALETTE` |

### 固定 16 色调色板

| 色值 | 用途 | 色值 | 用途 |
| --- | --- | --- | --- |
| `#FFFEFF` | 衬衫白 / 高光 | `#9E8CA4` | 灰紫 |
| `#FAE0E1` | 皮肤 | `#855378` | 紫灰 |
| `#F9B1C3` | 头发亮 | `#5A3455` | 紫灰暗 |
| `#E59DB6` | 头发中 | `#3A1738` | 头发阴影 |
| `#D37FA0` | 头发暗 | `#39353E` | 裙子 |
| `#BA688F` | 头发最深 | `#1C0F1B` | 描边 |
| `#D7D1DE` | 袜子 | `#B33843` | 领结（红） |
| `#C0B7C9` | 灰紫亮 | `#852739` | 鞋暗部 |

## 3. 参考图

放在 `_tmp_img/meowa/`：

| 文件 | 尺寸 | 用途 |
| --- | --- | --- |
| `ref_sheet_2x2.png` | 1024×1024 | **首选**：四向 2×2，与目标输出同布局 |
| `ref_down.png` | 512×512 | 正面单张（工具只吃一张图时用这个） |
| `ref_up.png` | 512×512 | 背面单张 |
| `ref_left.png` | 512×512 | 左侧单张 |
| `ref_right.png` | 512×512 | 右侧单张 |

原始 64×64 源图在 `E:\文档\m\`（`正面行走下沉姿态.png` 等），需要「绝对原味」时用它们当参考。

## 4. 提示词

### 4.1 主提示词（2×2 四向表，推荐）

```text
Pixel art character sprite sheet, 2x2 grid, four full-body views of the SAME girl:
top-left = front view, top-right = back view, bottom-left = left side view, bottom-right = right side view.

Pose (identical in all four): neutral standing idle, both feet together and flat on the ground,
arms hanging relaxed at the sides, body upright, no walking stride, no raised heel.

Character (must match the reference image exactly, do not redesign):
chibi schoolgirl about 2.2 heads tall, head is roughly 45 percent of the total height;
long light-pink hair reaching the hips with wavy curled ends, blunt bangs, one small stray strand (ahoge) on top;
pale skin, simple dark eyes, tiny neutral mouth;
white short-sleeved collared blouse; small red bow tie at the collar;
dark charcoal pleated skirt ending mid-thigh;
white knee-high socks; red shoes with dark red soles.

Style: 16-color limited palette, flat colors only, 1-pixel dark outline around every shape,
hard pixel edges, no anti-aliasing, no gradients, no dithering, no soft shading,
pure white background (#FFFFFF), no ground shadow, each character centered in its cell with feet at the bottom edge,
generous 2-3 pixel margin inside each cell, no text, no labels, no grid lines.
```

### 4.2 负面提示词

```text
different hair color, blonde hair, blue hair, brown hair, short hair, long sleeves, jacket, cardigan,
pants, shorts, different skirt, different shoes, black shoes, white shoes, bare feet, no socks,
extra characters, duplicate poses, cropped head, cropped feet, cut off limbs,
background scenery, floor, shadow, gradient, glow, blur, anti-aliasing, dithering, 3d render,
smooth shading, text, watermark, signature, labels, grid lines, border, frame
```

### 4.3 单张提示词（工具一次只出一张时，把 `<方向>` 换掉）

```text
Pixel art game sprite, single character, full body, 64x64, pure white background, centered, feet at the bottom edge.

Pose: neutral standing idle, both feet together and flat on the ground, arms hanging relaxed at the sides, upright, no stride.

Character (match the attached reference exactly, do not redesign):
chibi schoolgirl about 2.2 heads tall; long light-pink hair to the hips with wavy curled ends, blunt bangs,
one small ahoge on top; pale skin, simple dark eyes; white short-sleeved collared blouse;
small red bow tie; dark charcoal pleated skirt ending mid-thigh; white knee-high socks; red shoes with dark red soles.

View: <front view facing the viewer / back view facing away / left side view facing left / right side view facing right>.

Style: 16-color limited palette, flat colors, 1-pixel dark outline, hard pixel edges, no anti-aliasing,
no gradient, no dithering, no ground shadow, no text.
```

## 5. 参数建议

| 项 | 建议 |
| --- | --- |
| 输出尺寸 | 尽量大（1024×1024 或 128×128 的整数倍），后处理会降到 58 px 高 |
| 参考图强度 | 中高（0.6–0.8）；太低会换人，太高会把「迈半步」的腿也照抄过来 |
| 批量 | 一次出 4 张候选，挑腿型和发型最接近的一张 |
| 种子 | 固定种子，方便复现 |

**参考图强度是最关键的一项**：参考图里的腿是迈步姿势，强度过高会连迈步一起复制，强度过低会换脸。

## 6. 拿到图之后

把 2×2 表丢到任意路径，告诉我路径即可。接入命令（我会执行）：

```bash
C:/Python314/python.exe Tools/prep_walk_sheet.py <sheet.png> \
    正面静止姿态.png 背面静止姿态.png 左向静止姿态.png 右向静止姿态.png \
    --out "E:\文档\m"
```

脚本会自动：白底转 alpha → 按空白行列切格 → 降到 58 px 高 → 吸附到 16 色 → 水平居中 → 脚底对齐。
之后我会把静止帧接回 `build_player_frames.py` 与 `build_player_clips.py`。

## 7. 验收清单

| 项 | 合格值 |
| --- | --- |
| 四向是否同一角色 | 发型、发色、领结、裙长、袜高、鞋型完全一致 |
| 头顶行 | 第 4 行（与行走帧一致） |
| 脚底行 | 第 62 行，两只鞋底齐平 |
| 身高 | 58–59 px |
| 颜色数 | ≤ 17（含透明） |
| 无抗锯齿 | 放大 8 倍看边缘是硬像素，没有半透明过渡 |
| 双脚 | 并拢，间距 ≤ 2 px |

## 8. 已知风险

1. **AI 生成守不住四格一致**。项目历史上正面 v6–v9 四版生图表都被否过（鞋子变黑、头发体积翻倍、裙子变棕、眼睛变红）。2×2 表是目前唯一能锁住角色的方式，但仍需人工挑图。
2. **参考图里是迈步姿势**，模型容易照抄。如果四张候选的腿都是迈步，把参考图强度降到 0.5 再试，或者改用单张提示词逐向生成。
3. **侧向最容易崩**。现有侧向四帧本身是四张独立画，脸和发量都有差异；新生成的侧向站姿要和它们逐帧对得上，需要额外比对。
