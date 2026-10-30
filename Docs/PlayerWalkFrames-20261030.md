# 主角行走帧：流水线、参数与实测（2026-10-30）

这份文档只讲**帧**（`pink_player_*.png`）。用它来解释「某一帧为什么长这样」、以及下次要改动作时该动哪一行。
`.anim` 侧见 `AGENTS.md` §21.2 的键表，不在本文重复。

---

## 1. 唯一入口

```text
E:\文档\m\*.png（源图，15 张）
    │
    ├─ Tools/prep_walk_sheet.py      ← 只有「生图精灵表」才需要：把 2×2 切成 4 张 64×64
    │
    ├─ Tools/build_player_frames.py  ← 唯一生成帧的脚本
    │
    ▼
Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{k}.png
Assets/.../pink_player_{dir}_idle.png
Assets/Resources/StudentGrowth/Art/Portraits/pink_player_idle_256.png

    │  （帧就位后才跑，它读 .meta 里的 GUID）
    ▼
Tools/build_player_clips.py → Assets/Animations/StudentGrowth/New2_0/HomeMap/Player_{Idle,Walk,Run}_{dir}.anim
```

```bash
C:/Python314/python.exe Tools/build_player_frames.py
C:/Python314/python.exe Tools/build_player_clips.py
```

**必须先 frames 再 clips**：clip 读的是帧 `.meta` 里的 GUID。新增帧如果没有 `.meta`，
`build_player_frames.py` 会自动克隆同目录 `xxx_0.png.meta` 的导入设置并换 GUID 写一份，
所以不必等 Unity 先导入。

**不要手改帧 PNG 或 `.anim`**：两边的手改都会让「帧序号 ↔ clip 键」错位。

---

## 2. 帧规格

| 项 | 值 |
| --- | --- |
| 画布 | 64×64 RGBA |
| 脚底行（成品） | 第 **62** 行（`BASE_ROW`） |
| 脚底行（源图） | 第 **60** 行（`prep_walk_sheet.py` / `prep_walk_frame.py` 的 `FOOT_ROW`） |
| 水平中心 | x ≈ 31.5 |
| 调色板 | 固定 16 色，`Tools/prep_walk_frame.py` 的 `PALETTE` |
| 导入设置 | Point 采样、无压缩、PPU 20、pivot 居中（克隆自同目录已有帧） |
| 世界高度 | 64px / PPU20 = 3.2 单位；碰撞体高度见 `AGENTS.md` §21.2 |

---

## 3. `build_player_frames.py` 的处理顺序

顺序不能换，每一步都依赖前一步的结果：

| # | 步骤 | 作用 |
| --- | --- | --- |
| 1 | `reseat()` | 把每帧最低不透明行压到第 62 行，四帧脚底对齐 |
| 2 | `MIRROR_SLOTS` | 逐帧水平镜像（只用于 left / right，见 §6） |
| 3 | `capture_arms()` | **锁身前**把每帧自己的袖子+手存下来，同时用 `body_shift()` 算出该帧身体比参考帧高/低几行 |
| 4 | `rebuild_legs()` | 正面：四帧统一换成「并拢」帧那对竖直平行的腿，再按 `LEG_LIFT` 抬脚 |
| 5 | `lock_upper_body()` | 把切分行以上整块换成参考帧，消除身体扭动 |
| 6 | `paste_arms()` | 把第 3 步存下的手臂按第 3 步算出的偏移贴回，落在肩膀原位 |

第 3、6 步的顺序是**这一轮最关键的一条**：先存再锁再贴。若先锁再取，取到的是已经冻结的身体，
手臂不动；若贴回时不用 `body_shift`，手臂会整体浮在肩膀上方 1–3 行（这就是「手不在肩膀上」）。

---

## 4. 参数表（每个常量都对应一行实测）

### 4.1 `LOCK_UPPER`：上半身锁定

| 方向 | 参考帧 | 切分行 | 依据 |
| --- | --- | --- | --- |
| down | 1 | **55** | 四帧裙摆下缘 56 / 54 / 52 / 51，参考帧下缘 54 → +1 |
| up | 1 | **47** | 四帧裙摆下缘 47 / 46 / 47 / 46，参考帧下缘 46 → +1 |

`left` / `right` 不在表里，不做锁定（侧面四帧本来就是同一套画的）。

### 4.2 `ARM_BANDS`：手臂矩形（64×64 帧坐标）

| 方向 | 左臂 | 右臂 |
| --- | --- | --- |
| down | x20–26, y39–50 | x37–43, y39–50 |
| up | x19–25, y39–46 | x38–44, y39–46 |

手臂正好落在切分线上方，所以「锁上半身」必然把它一起冻住——这就是必须有第 3/6 步的原因。

### 4.3 `body_shift()` 实测偏移（相对参考帧，正值 = 该帧身体更靠上）

| 方向 | 帧 0 | 帧 1 | 帧 2 | 帧 3 |
| --- | --- | --- | --- | --- |
| down | **+3** | 0 | **+2** | **+2** |
| up | +1 | 0 | +1 | 0 |

锚点取第 8–38 行（头/发区域）。选这里是因为**手臂够不到这个高度**，
否则算出来的偏移会被手臂本身的摆动污染。

### 4.4 `LEG_PAIR_SOURCE` / `LEG_LIFT`：正面腿部重建

| 常量 | 值 | 说明 |
| --- | --- | --- |
| `LEG_PAIR_SOURCE` | `{"down": 1}` | 腿对取自第 1 帧（「并拢」相），它是四帧里唯一竖直平行的一对 |
| `LEG_LIFT` | `{"down": {0: ("left", 3), 2: ("right", 3)}}` | 帧 0 抬左脚 3 行、帧 2 抬右脚 3 行，帧 1/3 双脚落地 |

**为什么要重建**：生图那张正面表里两个「接触」格的腿是斜着向外甩的（左腿从裙摆往左下约 45° 出去，
红鞋跟着倾斜），在 64px 上就是明显的外八。四帧共用一对竖腿以后，红鞋 x 范围四帧完全相同
（左 26–29、右 35–39），外八在结构上不可能再出现。

**为什么不重建 up**：背面那套（`back_sheet_v5`）站姿宽度只有 3–4 px，本来就是平行脚，不需要动。

---

## 5. 验收数字（改完对着这几个数看，超出就是改坏了）

| 指标 | 当前值 | 含义 |
| --- | --- | --- |
| down 四帧差异行 | 第 **41–62** 行（160–174 px） | 只动了手臂和腿 |
| up 四帧差异行 | 第 **39–62** 行（180–231 px） | 同上 |
| down 红鞋 x 范围 | 四帧一致：左 26–29、右 35–39 | 没有外八、没有左右漂 |
| down 抬脚 | 帧 0 左鞋顶到第 58 行，帧 2 右鞋顶到第 57 行，帧 1/3 都在 59–61 | 左右交替 |
| up 站位宽度 | 左右鞋间距 3–4 px | 窄站姿 |
| 每帧颜色数 | 15–16 | 超出说明吸附没生效 |

自查命令（不需要 Unity）：

```bash
python -c "
from PIL import Image; import numpy as np
base='Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/'
fr=[np.array(Image.open(base+'pink_player_down_%d.png'%i).convert('RGBA')).astype(int) for i in range(4)]
for i in [1,2,3]:
    d=(np.abs(fr[i]-fr[0]).sum(axis=2)>0); rr=np.where(d.any(axis=1))[0]
    print('down_0 vs down_%d  rows %d..%d'%(i,rr.min(),rr.max()))
"
```

---

## 6. 已排除的方案（不要再走一遍）

| 方案 | 结果 | 失败原因 |
| --- | --- | --- |
| 单张生图补帧 | 角色漂移 | 单张生成守不住头身比/配色/发型 |
| 整帧镜像补「另一条腿」 | 头发每帧左右跳 | 正面帧与其镜像 87% 像素不同（头发不对称） |
| 只翻裙摆以下的腿 | 大腿断开 | 裙摆下缘是锯齿边，镜像带与上面接不上 |
| 正面 v6 生图表 | 弃用 | 鞋子画成黑色、头发变大一圈 |
| 正面 v7 生图表 | 弃用 | 头发体积翻倍、多画了嘴 |
| 正面 v8 生图表 | 弃用 | 裙子变棕色、眼睛变红、右下格呆毛脱体 |
| 正面 v9 生图表 | 弃用 | 四格身体相差 630–940 px，且头发被画成齐肩短发 |
| 手臂按原坐标贴回 | 手浮在肩上 | 四帧身体高度不同（领结在第 30/33/32/31 行），锁身会挪动身体，手臂没跟着挪 |

结论：**2×2 精灵表能锁住角色，但锁不住「四格身体完全相同」**，
所以身体一律靠 `LOCK_UPPER` 硬锁，四肢靠 `rebuild_legs` + `paste_arms` 补。

---

## 7. 要改动作时动哪里

| 想改什么 | 改哪里 |
| --- | --- |
| 抬脚幅度（步态明显度） | `LEG_LIFT` 的第二个数（当前 3，腿区总高约 8 行，建议 2–5） |
| 手臂摆动幅度 | 换源帧（手臂本身画得越开，`ARM_BANDS` 里能取到的差异越大）；不调参数 |
| 身体抖动 | 调 `LOCK_UPPER` 的切分行；切得越低，动的部位越少 |
| 手臂接不上肩膀 | 先查 `body_shift()` 的两个参数（锚点必须完全避开手臂） |
| 加一个新方向 | 在 `FRAME_NAMES` / `MIRROR_SLOTS` / `IDLE_INDEX` 各加一条，并在 `build_player_clips.py` 的 4 张表里加 |
| 换整套新素材 | `LOCK_UPPER` / `LEG_PAIR_SOURCE` / `ARM_BANDS` 三张表都要按新图重新实测 |

换素材时最省事的做法：先跑 `build_player_frames.py`，再跑 §5 的自查命令，
看差异行是否只落在「腿 + 手臂」范围内；不在这个范围内说明有新部位在动，需要重新量切分行。

---

## 8. 备份与残留

| 目录 | 内容 |
| --- | --- |
| `_backup_walkfix_20261029/` | 上一轮修左右走时的原始帧与脚本 |
| `_backup_walkimport_20261030/` | 导入生图正面表前的帧 |
| `_backup_gen_front_20261030/` | 被生图表覆盖掉的 3 张原始正面源图 |
| `_backup_backwalk_20261030/` | 被覆盖掉的背面源图 + 当时的两个脚本 |
| `_tmp_img/gen_back/` | 本轮四版弃用生图表（v6–v9、v1、v4、v5 原图与切格），未入库 |
