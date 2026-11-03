# 主角全套重画：统一骨架与提示词（2026-11-02 第三轮）

## 0. 这一轮和前两轮的区别

前两轮失败的原因是**没有给骨架**：只说了「和参考图一样」，AI 就自由发挥了腿。
这一轮先把骨架参数写死（下表），提示词里逐条复述，出图后我按同一张表量，不合格就退。

## 1. 统一骨架（唯一真值，四个方向共用）

画布 64×64，脚底压在第 62 行（从 0 数）。

| 项 | 正面（down） | 背面（up） | 侧面（left / right） |
| --- | --- | --- | --- |
| 角色总高 | 59 px（第 4–62 行） | 59 px | 59 px |
| 总宽 | 36 px（第 14–49 列） | 33 px | 29 px |
| 头身比 | 头占 45%（第 4–30 行） | 同 | 同 |
| 裙摆下缘 | 第 50 行 | 第 49 行 | 第 51 行 |
| 腿数（可见） | 2 | 2 | **1**（远腿被近腿挡住） |
| 单腿宽 | **6 px**（含 1 px 描边） | **6 px** | **6 px** |
| 两腿内缘间距 | **3 px** | **3 px** | — |
| 鞋 | 第 59–62 行，与腿同宽 | 同 | 同 |
| 袜 | 第 51–58 行，纯白 | 同 | 同 |

正面两腿的绝对列位置：**左腿 25–30、右腿 34–39**（这是现有 down 帧的实测值，也是全工程最规整的一对）。

## 2. 生成方式

- **一个方向一个任务**，一个任务里要求 5 个姿势（4 个行走相位 + 1 个站姿）。
- 工具一次给 8 张，挑最接近的 5 张。
- 共 4 个任务：down / up / left / right。
- 参考图：**按方向给，四张分开**，见 §2.1。

> 上一轮试过「5×2 一张表」，工具没有照做，仍然是 8 张独立 64×64。所以这轮按「一个方向一个任务」来。

### 2.1 参考图（四向各一张，不能混用）

参考图的作用只有一个：**锁住人物身份**（发色、发型、呆毛、脸、领结、裙长、袜鞋）。腿不锁——现有帧的腿就是有缺陷的那版，锁了等于把缺陷抄进去。

| 方向 | 全身参考（1024×512） | 上身参考（1024×408，无腿） |
| --- | --- | --- |
| 正面 down | `_tmp_img/ref4/ref_down.png` | `_tmp_img/ref4/ref_down_upper.png` |
| 背面 up | `_tmp_img/ref4/ref_up.png` | `_tmp_img/ref4/ref_up_upper.png` |
| 左向 left | `_tmp_img/ref4/ref_left.png` | `_tmp_img/ref4/ref_left_upper.png` |
| 右向 right | `_tmp_img/ref4/ref_right.png` | `_tmp_img/ref4/ref_right_upper.png` |

每张是现有两帧的 8 倍放大（NEAREST，无插值），像素边界清晰。

**用法**

- **首选上身参考**（`*_upper.png`）：裁到第 50 行，裙摆以下全部切掉。模型拿不到腿的任何信息，只能按骨架段的数字画。这是避免「腿被抄成粗腿」最直接的办法。
- 需要模型同时理解整体比例时才用全身参考，此时**必须在提示词里补一句**：

  ```text
  The reference image is for the character identity only — hair, face, blouse, bow tie, skirt, socks, shoes.
  Do NOT copy the legs from the reference. Draw the legs from scratch following the skeleton numbers below.
  ```

- **参考强度 0.5**。高于 0.6 会连旧腿的粗细一起抄；低于 0.4 人物身份就散了（发色和刘海会漂）。

**四张参考图的差异**（照实说明，避免你误以为是同一人四角度）

| 方向 | 参考帧来源 | 已知缺陷（不要抄） |
| --- | --- | --- |
| down | down_1 / down_3 | 腿从上到下左偏 1–2 px |
| up | up_1 / up_0 | 脚底位置与 down 差 1 行 |
| left | left_1 / left_3 | 远腿露出的宽度前后不一致 |
| right | right_1 / right_3 | 两腿在第 58 行合并成一段，后脚高 1 行 |

## 3. 通用骨架段（四个方向的提示词都要带这一段）

```text
CHARACTER SKELETON — follow these numbers exactly, they are the reason this sheet exists:
- canvas: each character fits a 64x64 pixel square, pure white background, feet at the bottom, 2-3 px margin;
- total height 59 pixels; head takes the top 45 percent, body the rest;
- ONE leg is 6 pixels wide including the 1-pixel dark outline — in every cell, including the standing cell;
- the two legs are 3 pixels apart at the inner edges (front and back views); the visible leg sits 6 px wide (side view);
- the skirt hem is a horizontal edge; below it the legs are perfectly vertical and parallel;
- both shoe soles rest on the SAME bottom line, no lifted heel, no splayed feet, no bent knee;
- identical in every cell: same hair silhouette, same bangs, same single ahoge, same face and eye size,
  same white short-sleeved collared blouse, same small red bow tie, same dark charcoal pleated skirt
  of the same length, same white knee socks, same red shoes. Only the legs change between cells.

STYLE: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, no text, no grid lines.
```

## 4. 四个方向的提示词

### 4.1 正面 down

```text
Pixel art character sprite pack, five separate full-body frames of the SAME girl, FRONT view facing the viewer,
each frame on its own pure white 64x64 square, all frames use the same character and the same scale.

Frame 1: walk contact — legs apart, front foot forward, back foot behind
Frame 2: walk down — weight on the front leg, back leg passing under the body
Frame 3: walk passing contact — opposite leg forward
Frame 4: walk up — body at its highest, back leg lifting
Frame 5: idle — both feet together, standing still, arms relaxed at the sides

CHARACTER SKELETON — follow these numbers exactly, they are the reason this sheet exists:
- canvas: each character fits a 64x64 pixel square, pure white background, feet at the bottom, 2-3 px margin;
- total height 59 pixels; head takes the top 45 percent, body the rest;
- ONE leg is 6 pixels wide including the 1-pixel dark outline — in every cell, including the standing cell;
- the two legs are 3 pixels apart at the inner edges;
- the skirt hem is a horizontal edge; below it the legs are perfectly vertical and parallel;
- both shoe soles rest on the SAME bottom line, no lifted heel, no splayed feet, no bent knee;
- identical in every cell: same hair silhouette, same bangs, same single ahoge, same face and eye size,
  same white short-sleeved collared blouse, same small red bow tie, same dark charcoal pleated skirt
  of the same length, same white knee socks, same red shoes. Only the legs change between cells.

STYLE: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, no text, no grid lines.
```

### 4.2 背面 up

与 4.1 完全相同，只把第一段换成：

```text
Pixel art character sprite pack, five separate full-body frames of the SAME girl, BACK view facing away from
the viewer (no face visible, hair covers the back), each frame on its own pure white 64x64 square, all frames
use the same character and the same scale.
```

帧顺序同样：接触 / 下沉 / 跨步接触 / 上升 / 站姿。

### 4.3 左向 left

第一段换成：

```text
Pixel art character sprite pack, five separate full-body frames of the SAME girl, LEFT PROFILE facing left,
each frame on its own pure white 64x64 square, all frames use the same character and the same scale.
```

骨架段把「两腿 3 px 间距」那一条换成：

```text
- in profile only ONE leg is fully visible, 6 pixels wide including the 1-pixel dark outline, identical width
  in all five frames; at most a 1-pixel dark outline of the far leg may peek out behind it;
```

帧顺序：接触 / 下沉 / 跨步接触 / 上升 / 站姿（并脚，鞋底连成一条横线）。

### 4.4 右向 right

与 4.3 相同，第一段改成 `RIGHT PROFILE facing right`。

## 5. 负面提示词（四个方向共用）

```text
different hairstyle, different hair volume, different bangs, two ahoge, missing ahoge, different eye size,
different face, different outfit, long sleeves, different skirt length, different shoes, black shoes,
7 pixel legs, 8 pixel legs, thick legs, thin legs, different leg width between frames, merged legs,
missing sock, legs slanted, legs bent, knees bent, splayed feet, crossed legs, one foot lifted, uneven feet,
extra characters, duplicate poses, cropped head, cropped feet, cut off limbs,
background scenery, floor, shadow, gradient, glow, blur, anti-aliasing, dithering, 3d render,
smooth shading, text, watermark, signature, labels, grid lines, border, frame
```

## 6. 参数

| 项 | 值 |
| --- | --- |
| 任务数 | 4（每个方向一个） |
| 每次出图 | 工具给 8 张，挑 5 张 |
| 参考图强度 | 0.5 |
| 种子 | 固定 |
| 出图尺寸 | 尽量大，后处理降到 58 px 高 |

## 7. 我拿到图之后做什么

1. `Tools/prep_walk_frame.py` 逐张规格化（白底转 alpha、缩到 59 px、吸附 16 色、脚底第 60 行）。
2. `Tools/build_player_frames.py` 出帧（脚底压到第 62 行）。
3. **腿宽归一化（新写）**：量每个方向、每一帧的单腿宽度，不等于 6 px 的直接判不合格退回，不做拉伸。
4. 出验收表：逐方向逐帧的头顶行 / 脚底行 / 腿宽 / 腿间距 / 颜色数。

## 8. 验收标准

| 项 | 合格值 |
| --- | --- |
| 角色总高 | 59 px（第 4–62 行） |
| 脚底 | 第 62 行，两只鞋底齐平 |
| 单腿宽 | 6 px，五个姿势完全一致 |
| 两腿内缘间距 | 3 px（正 / 背） |
| 四向之间腿宽 | 全部 6 px |
| 头顶行 | 第 4 行（四向一致） |
| 颜色数 | ≤ 17 |

只要有一条不满足，就退回重出，不做脚本补救。
