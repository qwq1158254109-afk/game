# 重画 down 与侧面的提示词（2026-11-02 第二轮）

## 1. 这一轮要解决的具体缺陷

### down：腿不直、脚不平

实测当前 down 四帧 + 静止帧（列范围，第 52–62 行）：

| 帧 | 第 52 行 | 第 58 行 | 第 60 / 62 行 |
| --- | --- | --- | --- |
| down_0 | 26–32 / 35–40 | 25–30 / 34–39 | **只有 34–39**（左脚停在第 58 行） |
| down_1 | 26–32 / 35–40 | 25–30 / 34–39 | 25–30 / 34–39 |
| down_2 | 26–32 / 35–40 | 25–30 / 34–39 | **只有 25–30**（右脚停在第 58 行） |
| down_3 | 26–32 / 35–40 | 25–30 / 34–39 | 25–30 / 34–39 |

两个毛病：

1. **腿是斜的**：从上到下整体向左偏 1–2 列（26–32 → 25–30），所以看起来不直。
2. **脚不平**：帧 0 的左脚、帧 2 的右脚只到第 58 行，比另一只高 4 行。

### 侧面：静止帧腿太粗

| 帧 | 第 54 / 56 / 58 / 60 行的段宽 |
| --- | --- |
| left 行走帧 | 每段 6–7 px（两条腿分开，各 6–7） |
| left 静止帧 | **单段 6–7 px**（两条腿并成一条，读起来就是一条粗腿） |

目标：侧面站姿的腿宽要跟行走帧单条腿一致（**6 px 含描边**），并且能看出是两条腿叠在一起。

## 2. 核心手法：一张图里出全部姿势

单独生成必然漂移——项目历史上正面 v6–v9 四版生图表全被否过，这轮 meowa 单张出的静止帧也和行走帧差 311–932 px。

**所以这轮必须一个方向一张图，图里排成一整条**：4 个行走相位 + 1 个站姿，共 5 格。

`Tools/prep_walk_sheet.py` 已改成支持任意网格（1×5 也可以），切格后按顺序输出 5 个文件。

## 3. down 的提示词（1 行 5 格）

```text
Pixel art character sprite sheet, ONE single horizontal row of 5 equal square cells, all 5 cells show the SAME girl
from the FRONT, standing on the same baseline. Pure white background, no grid lines, no text, no border.

Cell order, left to right:
1) walk contact pose — legs apart, front foot forward
2) walk down pose — weight on the front leg, back leg passing
3) walk passing contact — opposite leg forward
4) walk up pose — body highest, back leg lifting
5) idle — both feet together, standing still, arms relaxed at the sides

IDENTICAL IN ALL 5 CELLS (do not redraw between cells): same hair silhouette, same bangs, same single ahoge,
same face and eye size, same white short-sleeved collared blouse, same small red bow tie, same dark charcoal
pleated skirt of the same length, same white knee socks, same red shoes. Only the legs change between cells.

LEGS (this is the point of the sheet):
- both legs perfectly VERTICAL and parallel: each leg keeps exactly the same column range from the skirt hem
  all the way down to the shoe, no inward or outward slant;
- each leg 5 pixels wide including the 1 px dark outline, at a 64x64 cell;
- both shoe soles end on the SAME horizontal line, both feet flat, no lifted heel;
- knees straight, feet not splayed, not crossed, not overlapping;
- the gap between the two legs stays constant from hem to shoe.

Style: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, each character centred in its cell
with feet at the bottom edge and a 2-3 pixel margin.
```

## 4. 侧面的提示词（1 行 5 格，左向；右向把 facing 改掉）

```text
Pixel art character sprite sheet, ONE single horizontal row of 5 equal square cells, all 5 cells show the SAME girl
in LEFT PROFILE (facing left), standing on the same baseline. Pure white background, no grid lines, no text, no border.

Cell order, left to right:
1) walk contact pose — front leg forward, back leg behind
2) walk down pose — weight on the front leg
3) walk passing contact — opposite leg forward
4) walk up pose — body highest
5) idle — feet together, standing still, arms relaxed at the side

IDENTICAL IN ALL 5 CELLS (do not redraw between cells): same hair silhouette, same bangs, same single ahoge,
same face and eye size, same white short-sleeved collared blouse, same small red bow tie, same dark charcoal
pleated skirt of the same length, same white knee socks, same red shoes. Only the legs change between cells.

LEGS (this is the point of the sheet):
- in profile only ONE leg is fully visible; the far leg is hidden behind it, at most a 1 px dark outline
  may peek out behind the near leg;
- the visible leg is 6 pixels wide including the 1 px dark outline, at a 64x64 cell — the SAME width in all
  5 cells; do not make the standing pose's leg thicker than the walking ones;
- the leg is perfectly VERTICAL from skirt hem to shoe, no slant, no bent knee;
- the shoe is flat on the baseline, no lifted heel;
- in the idle cell both feet are together and the sole is one continuous horizontal edge.

Style: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, each character centred in its cell
with feet at the bottom edge and a 2-3 pixel margin.
```

## 4.5 合并版提示词（推荐：一次生成出齐正面 + 侧面）

一次任务出 8 张图 = 同一个提示词的 8 个候选，所以**只需要跑一个任务**，用下面这条合并提示词。
一张图排 5 列 × 2 行 = 10 格：上排正面 5 格、下排左向 5 格。右侧由左向镜像得到，不再单独生成。

```text
Pixel art character sprite sheet, exactly 5 columns x 2 rows = 10 equal square cells, all 10 cells show the
SAME girl standing on the same baseline. Pure white background, no grid lines, no text, no border, no frame.

ROW 1 (top), FRONT view facing the viewer, left to right:
1) walk contact pose — legs apart, front foot forward
2) walk down pose — weight on the front leg, back leg passing
3) walk passing contact — opposite leg forward
4) walk up pose — body highest, back leg lifting
5) idle — both feet together, standing still, arms relaxed at the sides

ROW 2 (bottom), LEFT PROFILE facing left, left to right:
6) walk contact pose — front leg forward, back leg behind
7) walk down pose — weight on the front leg
8) walk passing contact — opposite leg forward
9) walk up pose — body highest
10) idle — feet together, standing still, arm relaxed at the side

IDENTICAL IN ALL 10 CELLS (do not redraw between cells): same hair silhouette, same bangs, same single ahoge,
same face and eye size, same white short-sleeved collared blouse, same small red bow tie, same dark charcoal
pleated skirt of the same length, same white knee socks, same red shoes. Only the legs change between cells,
and the character is the same size in every cell.

FRONT-VIEW LEGS (cells 1-5):
- both legs perfectly VERTICAL and parallel: each leg keeps exactly the same column range from the skirt hem
  all the way down to the shoe, no inward or outward slant;
- each leg 5 pixels wide including the 1 px dark outline, at a 64x64 cell;
- both shoe soles end on the SAME horizontal line, both feet flat, no lifted heel;
- knees straight, feet not splayed, not crossed, not overlapping;
- the gap between the two legs stays constant from hem to shoe.

PROFILE LEGS (cells 6-10):
- only ONE leg is fully visible; the far leg is hidden behind it, at most a 1 px dark outline may peek out;
- the visible leg is 6 pixels wide including the 1 px dark outline, the SAME width in all five profile cells;
  the standing pose's leg must not be thicker than the walking ones;
- the leg is perfectly VERTICAL from skirt hem to shoe, no slant, no bent knee;
- the shoe is flat on the baseline, no lifted heel;
- in cell 10 both feet are together and the sole is one continuous horizontal edge.

Style: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, each character centred in its cell
with feet at the bottom edge and a 2-3 pixel margin.
```

## 5. 负面提示词（两个方向共用）

```text
different hairstyle, different hair volume, different bangs, two ahoge, missing ahoge, different eye size,
different face, different outfit, long sleeves, different skirt length, different shoes, black shoes,
legs slanted, legs bent, knees bent, splayed feet, crossed legs, one foot lifted, uneven feet,
thick legs, thin legs, different leg width between cells, merged legs, missing sock,
extra characters, duplicate poses, cropped head, cropped feet, cut off limbs,
background scenery, floor, shadow, gradient, glow, blur, anti-aliasing, dithering, 3d render,
smooth shading, text, watermark, signature, labels, grid lines, border, frame
```

## 6. 参考图

`_tmp_img/redraw2/`：

| 文件 | 内容 | 用法 |
| --- | --- | --- |
| `ref_down_5cell.png` | 现有 down 五格（walk0–3 + idle），2560×512 | 当身份参考：服装、配色、比例照它，**腿按提示词改正** |
| `ref_left_5cell.png` | 现有 left 五格 | 同上 |
| `ref_right_5cell.png` | 现有 right 五格 | 同上 |

参考图里现在的腿就是有缺陷的那一版，**不要照抄腿**，只抄人物。

## 7. 参数

| 项 | 建议 |
| --- | --- |
| 画幅 | 宽条（5:1），或用 1024×1024 但要求「一条 5 格」 |
| 参考图强度 | 0.5–0.6（这轮要改腿，强度太高会把旧腿抄过来） |
| 出图数量 | 一次任务就是 8 张候选，逐张量腿宽和脚底行 |
| 生成次数 | **1 次**（用合并提示词）；分开跑才需要 2 次 |
| 固定种子 | 是 |

## 8. 出图后的验收

我会跑这两条命令，逐格量：

```bash
C:/Python314/python.exe Tools/prep_walk_sheet.py <sheet.png> \
    正面行走接触姿态.png 正面行走下沉姿态.png 正面行走跨步接触姿态.png 正面行走上升姿态.png 正面静止姿态.png \
    --out "E:\文档\m"
```

| 检查项 | 合格值 |
| --- | --- |
| 五格是否同一角色 | 发型、刘海、呆毛、脸、领结、裙长逐格一致 |
| 腿是否竖直 | 每格同一列范围从裙摆到鞋，左右偏移 ≤ 1 px |
| 脚是否齐平 | 两只鞋底都在同一行（第 62 行） |
| 腿宽 | 正面单腿 5 px、侧面单腿 6 px（含 1 px 描边），五格相同 |
| 站姿腿宽 | 与行走帧单腿等宽，不许变粗 |
| 颜色数 | ≤ 17 |

## 9. 风险

1. **5 格一条的宽图**，模型可能把每格画小、或漏掉某一格。出图后先数格子数，不是 5 格直接重出。
2. **"腿不许变粗"这类否定约束**模型经常忽略，必要时改成正面表述：「the standing leg is the same 6 px wide as the walking legs」。
3. 如果工具只吃方形图，退回 2×2（4 个行走相位）+ 单独一张站姿；站姿的身体仍会由 `graft_idle_body()` 嫁接到行走帧上，但**腿只能靠提示词控制**。
