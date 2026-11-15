# 主角正面站姿重画：出图说明（2026-11-15）

目标：换一张新的**正面静止站姿**，替换现在的 `pink_player_down_idle.png`（它目前是正面行走第 1 帧的拷贝）。

出图由人用生图工具完成，本目录提供三样东西：

| 文件 | 用途 |
| --- | --- |
| `reference.png` | 垫图：现用的正 / 左 / 右 / 背四向站姿（8 倍放大）+ 现用 16 色色板 |
| 本文件 | 规格卡与提示词 |
| `Tools/intake_front_idle.py` | 出图之后的处理：抠底、还原到原生分辨率、对齐、吸附色板，输出候选帧和对照图 |

## 2026-11-15 更新：已有源图，候选帧由 Aseprite 拼出

用户提供了一张 256×256、1 倍原生像素的角色姿态表，存为 `Tools/player_source/character_sheet_20261115.png`。候选帧不再等外部出图，直接从它取像素：

```bash
python Tools/player_front_idle.py
```

- 上半身（头、头发、衬衫、裙子）取表里左上角的「正面站立」。
- 两条腿取左中的「正面挥手」——左上那格的腿仍是灰白直筒，挥手那格是「肤色腿 + 粉色袜口 + 浅色短袜 + 红鞋」，与背面、侧面帧一致。
- 裁剪位置、搬运行号、色板吸附规则都写在 `Tools/aseprite/player_front_idle_build.lua` 顶部；分层源文件是 `Tools/aseprite/player_front_idle.aseprite`（body / legs 两层）。
- 输出 `out/candidate.png` 与 `out/compare.png`（`out/` 不入库，随时可重新生成）。

下面的规格卡、比例锚点仍然适用；提示词部分留作以后需要外部出图时使用，`Tools/intake_front_idle.py` 处理的是那种放大过的生图结果。

## 规格卡（SPECC）

| 项 | 值 |
| --- | --- |
| S 尺寸 | 成品 64×64 px，PPU 32。人物从呆毛顶到鞋底占 **59 行**（第 4 行到第 62 行），最宽处约 36 px |
| P 透视 | RPG 俯视里的**正面**站姿（能看到一点头顶），与现用四向一致，不要正侧视、不要 3/4 转身 |
| C 色彩 | 只用现用 16 色（见下）。1 px 深色描边，描边色用 `#1C0F1B`。左上 45° 单一光源 |
| C 构图 | 单个角色，居中，双脚并排站在地面上，双臂自然下垂。透明底或纯白底，不要地面、阴影、文字 |

现用 16 色（按明度从暗到亮）：

```text
#1C0F1B #3A1738 #39353E #5A3455 #852739 #B33843 #855378 #BA688F
#9E8CA4 #D37FA0 #E59DB6 #C0B7C9 #F9B1C3 #D7D1DE #FAE0E1 #FFFEFF
```

## 角色设定（必须保持）

- 粉色长卷发，披到腰以下，头顶一根呆毛
- 白色长袖衬衫，领口红色领结
- 黑色百褶短裙
- **腿：肤色大腿 + 白色短袜 + 红色小皮鞋**

最后一条是这次重画最该修的地方。现用正面帧从裙摆到鞋全是灰白色的直筒，而背面和侧面是「肤色腿 + 白短袜」，转身时腿的颜色对不上。

## 比例锚点

重画时尽量贴近这些数（单位：成品 64×64 里的行 / 列），否则原地转身会跳：

| 量 | 现用值 | 说明 |
| --- | --- | --- |
| 呆毛顶行 | 4 | 四向一致 |
| 头发起始行 | 8 | 四向为 8 / 9 / 8 / 8 |
| 裙摆下缘 | 第 50 行 | 腿从第 51 行开始，共 12 行 |
| 鞋 | 最下面 3–4 行 | 鞋底在第 62 行 |
| 两腿 | 各约 6 px 宽，间隔 3 px | 现用 x 25..30 与 34..39 |
| 头身 | 头（含头发）约占身高一半 | 现用头部到第 30 行左右 |

腿不要画成等宽直筒：大腿略粗、脚踝最细、鞋比脚踝宽 2 px 以上。

## 提示词

英文（多数生图工具效果更好）：

```text
pixel art game sprite, single chibi anime schoolgirl character, front view standing idle pose,
RPG top-down style where the top of the head is slightly visible,
long wavy pink hair down past the waist with one ahoge on top,
white long-sleeve shirt with a small red bow at the collar, black pleated short skirt,
bare legs in skin tone, white ankle socks, small red mary jane shoes,
both feet side by side flat on the ground, arms relaxed at the sides, symmetrical neutral stance,
head about half of the total height,
64x64 pixel sprite, crisp pixel grid, exactly one color per pixel block,
limited 16 color palette, flat cel shading with three tones per material, no gradients, no anti-aliasing,
1px dark purple-black outline, single light source from the upper left,
transparent background, centered, no ground, no cast shadow, no text
```

反向提示（工具支持时填）：

```text
blurry, soft edges, gradient shading, anti-aliasing, photo, 3d render, side view, three-quarter view,
walking pose, crossed legs, grey stockings, thigh-high socks, extra limbs, multiple characters, background, text, watermark
```

中文补充说明（给人看，或给支持中文的工具）：

```text
像素画游戏角色，正面站立的静止姿态，Q 版二头身，粉色长卷发带一根呆毛，
白色长袖衬衫红领结，黑色百褶短裙，肤色的腿，白色短袜，红色小皮鞋，
双脚并排着地，双臂自然下垂。64×64 像素，16 色以内，1 像素深色描边，
左上方打光，三段色阶平涂，不要渐变，不要抗锯齿，透明背景，不要地面和投影。
```

出图要点：

- **把 `reference.png` 作为垫图 / 参考图传进去**，并说明「只重画最左边那个正面站姿，保持角色和配色一致」。
- 让工具按整数倍放大输出（例如 64×64 放大 8 倍 = 512×512，或 16 倍 = 1024×1024）。非整数倍的图还原后会变形。
- 一次多出几张，挑腿画得最干净的那张。

## 出图之后

```bash
python Tools/intake_front_idle.py <你的图.png>
```

它不会改游戏素材，只在 `Tools/player_source/front_idle_request/out/` 下输出 `candidate.png`（64×64 候选帧）和 `compare.png`（现用帧与候选帧并排）。终端里打印 `PASS` 表示尺寸、脚底行、头发起始行都对得上；打印 `REVIEW` 时会说明哪里需要人看。

机检通过不等于可以用：最后要在 `compare.png` 里看过、你认可了，才接入游戏。

## 需要提前知道的两件事

1. **正面行走的 4 帧不会跟着变。** 新站姿只替换静止帧；如果新图的腿（肤色 + 白短袜）和行走帧（灰白直筒）差别明显，从站立起步的那一瞬间腿会变色。要彻底一致，正面行走 4 帧也得按新画法重出。
2. **256 立绘会跟着换。** `pink_player_idle_256.png` 是正面静止帧的 4 倍放大，HUD 头像用的是它。

## 接入方式（认可之后再做）

`Tools/build_player_idle.py` 现在规定正面静止 = 正面行走第 1 帧。接入时改成：存在 `Tools/player_source/front_idle.png` 就用它，否则退回行走第 1 帧；呼吸帧和 256 立绘由脚本从它派生。
