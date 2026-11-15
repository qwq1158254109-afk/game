# 卧室可编辑场景：Aseprite 布局 → Unity（2026-11-15）

> 前置：[HomeBedroomSceneAudit-20261115.md](HomeBedroomSceneAudit-20261115.md)（缺陷体检）。
> 本次把体检里的阶段 0 / 1 / 2 / 3 在卧室这一间上一次做完；阶段 4（补交互点）没做。
>
> **同日更新**：客厅接入同一套流程时，工具链改成了按房间配置。下文的文件名有三处已改：
> `bedroom_layout_build.lua` / `bedroom_layout_export.lua` → `room_layout_build.lua` / `room_layout_export.lua`
> （卧室的初始布局挪到 `Tools/aseprite/rooms/bedroom.lua`），`BedroomEditableSceneBuilder.cs` → `EditableRoomSceneBuilder.cs`。
> `python Tools/bedroom_layout.py …` 与卧室的两个菜单照常可用。详见 [LivingEditableScene-20261115.md](LivingEditableScene-20261115.md) 第 4 节。

## 1. 结果

| 项 | 旧 | 新 |
| --- | --- | --- |
| 房间壳 | 一张烘死的 `room_bedroom.png`（1991×1184） | 地板 / 墙两层 Tilemap + 一张墙脚阴影贴图 |
| 画布 | 31.109 × 18.5 单位 | **24 × 14 格**（1536×896 px，64 px/格） |
| 墙厚 | 2.5 | 2.5（沿用 `wall_band_h/v` 材质，不缩放） |
| 可走区 | 26.11 × 13.5 | **19 × 9**（x ±9.5，y ±4.5） |
| 相机 | ortho 9.25，16:9 下左右各 0.89 黑边 | **ortho 6.75**，16:9 下可见宽 = 画布宽，无黑边（上下各裁 0.25 外墙） |
| 家具 | 3 件贴图与碰撞体错位 4.2–6.9 单位 | 根物体 = 贴图底边中心，碰撞体与排序都挂在根物体上 |
| 布局数据源 | 场景与 `HomeRoomsBuilder` 互相漂移 | `Tools/aseprite/bedroom_layout.aseprite` 一处 |

用到的美术全部是现行素材：`Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_*.png`（PPU 64）与 `Assets/Art/Pixel/Generated/HomeRooms/Materials/` 下的三张材质砖。没有新画任何像素，没有缩放任何贴图（旧场景里床 0.96、衣柜 0.94、床头柜 0.9 的非整数缩放一并去掉了）。

## 2. 日常怎么改布局

```bash
python Tools/bedroom_layout.py open
```

在 Aseprite 里挪图层、保存，然后：

```bash
python Tools/bedroom_layout.py export
```

最后在 Unity 里执行菜单 `Tools/Student Growth/Maps/Bedroom/Rebuild From Aseprite Layout`。

`export` 末尾打印 `PASS` 才算数；打印 `PROBLEM:` 时脚本以非零退出，不要拿那份结果去重建。

### 图层与切片的约定

图层的 **User Data** 决定它进 Unity 后是什么：

| User Data | 含义 |
| --- | --- |
| `kind=shell;id=floor` / `shade` / `walls` | 房间壳，各导出一张整画布 PNG |
| `kind=prop;sprite=<名>;collider=foot\|full\|none` | 立着的家具，**图层名 = Unity 对象名** |
| `kind=flat;sprite=<名>` | 地毯类：贴地，固定排在家具之下，无碰撞 |
| `kind=preview` | 只在 Aseprite 里看，不导出（西墙那扇门由 Unity 的动画门负责） |

切片：`spawn:<id>` 取中心作出生点；`door:<对象名>` 是门洞，User Data 写 `side` / `scene` / `spawn` / `label`。

能做的：移动图层、隐藏图层（Unity 里对应物体停用）、复制图层并改名来加一件同款家具、改 `collider=`。
不能做的：在家具图层上改画——导出时会比对图层与原贴图的不透明范围，尺寸不一致就报 `PROBLEM`。要换图请改 `sprite=`。

碰撞口径：`foot` = 宽 82% × 高 42% 贴底（上半身交给 Y 排序做遮挡）；`full` = 94% 整件（床）。

## 3. 在 Unity 里直接改

- **地板 / 墙**：`Grid/Ground_Tilemap` 与 `Grid/Wall_Tilemap`，调色板是 `BedroomShellPalette`（Tile Palette 窗口里选）。
- **家具**：拖 `DecorativeObjects` / `InteractableObjects` 下的**根物体**。不要单独拖 `Visual` 子物体——那正是 10-24 那次错位的成因。
- **墙脚阴影**：`Figure3RoomArt/FloorShade`，不想要可以直接停用。
- 改完跑 `Tools/Student Growth/Maps/Bedroom/Validate Editable Bedroom`（只读，报错进 Console）。

⚠️ **重建会覆盖**家具位置、壳瓦片、墙碰撞、门与出生点。在 Unity 里手摆过又想保留，要么不再重建，要么先把位置同步回 `.aseprite`。目前没有「场景 → Aseprite」的回写工具。

## 4. 文件清单

| 文件 | 作用 |
| --- | --- |
| `Tools/aseprite/bedroom_layout.aseprite` | 布局源文件（分层） |
| `Tools/aseprite/bedroom_layout_build.lua` | 从零生成上面那份文件。**会覆盖手工布局**，入口脚本要求加 `--force` |
| `Tools/aseprite/bedroom_layout_export.lua` | 导出房间壳 PNG + 布局表，只读源文件 |
| `Tools/bedroom_layout.py` | 入口：`open` / `export` / `build --force`；Aseprite 位置按 `ASEPRITE` 环境变量 → PATH → 常见目录查找 |
| `Assets/Art/Pixel/Generated/HomeRooms/Bedroom/` | 导出产物：`bedroom_floor.png` / `bedroom_walls.png` / `bedroom_shade.png` / `bedroom_layout.json` |
| `Assets/Editor/StudentGrowth/BedroomEditableSceneBuilder.cs` | 重建与体检两个菜单 |
| `Assets/Scripts/StudentGrowth/Map/RoomShellTileSet.cs` | 瓦片集容器（纯数据） |
| `Assets/Tiles/StudentGrowth/HomeRooms/BedroomShellTileSet.asset` | 切好的地板 208 块 / 墙 192 块 |
| `Assets/TilePalettes/StudentGrowth/HomeRooms/BedroomShellPalette.prefab` | 调色板 |

另外两处配套改动：

- `HomeRoomsBuilder.Build()` 不再重建卧室（两套构建器写同一个场景会互相冲掉）；`Bedroom()` 规格保留作历史对照。
- `OpeningCutsceneController`：妈妈进门的起点原先写死 `(-12.4, 0.55)`，现在跟着 `DoorToLiving` 的位置算，偏移量与旧布局一致。

## 4.1 侧墙门素材（同日追加）

西墙那扇门原先是把正面门 `home_ref_door_inwall` 旋转 90° 贴上去的（把手、板缝都横躺）。现在换成按西墙朝向原生绘制的侧墙门：

| 项 | 值 |
| --- | --- |
| 文件 | `Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_door_sidewall.png` 及 `_open_01` ~ `_open_03` |
| 规格 | 160×160，PPU 64，8 色（全部取自旧门贴图），左上光 |
| 朝向 | 左 = 墙外侧门楣，右 = 房间侧门槛；合页在北端，开门时门扇向北收拢 |
| 源文件 | `Tools/aseprite/door_sidewall.aseprite`（4 帧 × 通道 / 门扇 / 门框 三层） |
| 生成 | `python Tools/door_sidewall.py`（规格与每个矩形的坐标写在 `door_sidewall_build.lua` 顶部） |

接入方式：`BedroomEditableSceneBuilder.PlaceDoors` 对西墙的门换上这四帧并把旋转清零；缺帧时回退到旋转正面门的旧做法。东墙目前没有原生素材，仍走旋转。

已知取舍：新门是 8 色的干净像素画，周围的墙、地板、家具仍是上千色的旧素材，放在一起新门偏平。这是「新素材重画成 ≤8 色」的方向，但单独一扇门先换会有画法不统一的观感，等同批家具重画后才会一致。

验证：技能自带 `check_sprite.py` / `check_sprite_set.py` 四帧 PASS；Play 探针里调用 `MapDoorAnimator` 实播，开门 0.08 / 0.17 / 0.25 s 依次切到 open_01 / 02 / 03，关门倒放回关门帧，0 报错。没有做：走到门前按 E 的完整切场景流程。

## 4.2 出口观感修复（同日追加）

| 问题 | 原因 | 修法 |
| --- | --- | --- |
| 西墙的护墙板在墙外侧，奶油墙面反而贴着地板 | `wall_band_v` 只有东墙一个朝向，西墙直接照用 | `bedroom_layout_build.lua` 里西墙用左右镜像后的墙带。旧的整张底图就有这个问题，其余三间仍未修 |
| 玩家走不到西门跟前，人和门之间总隔一段空地 | 玩家中心离墙的内缩量横向也用了 0.9（那是给纵向头顶高度的） | 横向内缩量改为 0.45，门触发区跟着贴近墙（x −9.05..−8.15），出生点挪到 (−7.7, 0) |

0.45 的来历：`RpgPlayerController` 运行时把角色放大到 1.25 倍，并把夹取范围再内缩 0.1125；此时角色绘制区半宽 0.5625，两者相减是 0.45，所以取这个值时角色边缘正好贴到墙内沿。

Play 探针实测（已删）：夹取范围 x ±8.9375；玩家顶到最西时碰撞体 x −9.203..−8.672，不与任何实体碰撞体重叠；门触发区 x −9.05..−8.15；0 报错。

顺带修了体检的一个误报：编辑器里刚挪过的物体，碰撞体 `bounds` 还停在旧位置，体检开头要先 `Physics2D.SyncTransforms()`。

没有改的：旧文档上面第 1 节写的出生点 (−7.2, 0) 与第 5 节探针记录是修复前的数值。

## 4.3 墙角斜接（同日追加）

用户报「西墙和其他墙壁拼接时有间隙」。墙图本身没有透明缺口（墙与地板合起来未覆盖像素为 0），问题在四个角是**对接**的：

- 北墙带横穿西北角，西墙的护墙板顶到北墙底边就断了；东北角则反过来是东墙带竖穿。
- 南墙带没有镜像，护墙板在墙外侧、贴着画布底边，和西墙的护墙板根本不在同一圈上。

修法（`bedroom_layout_build.lua` 的墙体段整段重写）：

1. 四面墙统一成「护墙板贴地板、外沿朝画布边」：北墙用 `wall_band_h` 原图，南墙用它的上下镜像；东墙用 `wall_band_v` 原图，西墙用它的左右镜像。
2. 四个角改成 45° 斜接：角上的像素离哪面墙的外沿更近就归哪面墙。同一深度的线条在对角线上对齐，护墙板、压边、外沿各自连成一圈。

注意南墙的观感因此变了：原先是「奶油墙面在上、护墙板在最下」，现在是「护墙板紧贴地板、奶油墙面在下」。其余三间房仍是旧的对接画法。

验证：四个角 3 倍放大逐个看过，线条连续；未覆盖像素 0；重建后体检通过；编译 0 error。

## 4.4 开场动画适配（同日追加）

卧室缩小、床挪位之后，把开场动画（`OpeningCutsceneController`）在 Play 里实跑了一遍，发现三处问题并修掉：

| 问题 | 原因 | 修法 |
| --- | --- | --- |
| 镜头拉远后房间四周大片黑底 | 拉远目标写死 `RoomOrthoSize = 9.25`（旧房间的值），新房间是 6.75 | 删掉常量，拉远到进场时记下的 `originalOrthoSize` |
| 近景时左侧和顶部拍到画布外 | 开场直接写相机位置，绕过了 `MapCameraController` 的夹取；床贴北墙靠西 | 每帧用 `ClampToRoom` 把镜头中心夹在 `CameraBounds` 里。旧布局同样有约 1 单位的黑边，一并消掉 |
| 妈妈从床前走过时整个人被被子盖住，只露出脚 | 她的排序值固定 1500，低于被子覆盖层 2620；旧布局里路线不经过床所以没暴露 | 脚线在床尾下沿以南时排到被子之上，否则回到 1500 |

另外把妈妈横着走的那一段下移到床尾以南（脚线 = `min(门 y + 0.55, 床尾下沿 − 1.9)`），避免上半身压在床尾上、看起来像踩着床走。旧布局下这个下限不生效，路线不变。

验证：Play 探针设置 `OpeningCutsceneState.Request()` 后加载卧室，在 0.6 / 1.6 / 2.4 / 3.2 / 4.0 / 5.2 s 截图并记录相机与妈妈的位置，修复前后各跑一遍；0 报错。

**没有验证的**：对话需要按键推进，探针没有模拟输入，所以对话之后的三段（主角下床、妈妈原路返回、镜头回到玩家）只做了代码推算，没有实际看到画面。

## 5. 验证记录

| 闸门 | 结果 |
| --- | --- |
| 编译 | `Tools/extract_compile_errors.py` 0 error（三次：首次、修瓦片后、删探针后） |
| 构建器自带体检 | 通过：贴图底边中心在根物体上、碰撞体与贴图相交、无 X/Y 旋转与 Z 位移、出生点不在门触发区内、两层 Tilemap 非空 |
| Play 冒烟（落盘探针，已删） | 直接加载 `HomeBedroomScene`，0 条 error；玩家落在出生点 (−7.2, 0)；相机 ortho 6.75 |
| 碰撞点测（`Physics2D.OverlapPointAll`） | 床心、衣柜脚命中各自的实体碰撞体；旧隐形墙位置 (−3.8, 0)、(5, −1) 为空；四面墙命中，西墙门洞处为空；门触发区命中 `DoorToLiving` |
| 对照图 | 文件桥 `capture_view` 1600×900：无黑边，壳与家具齐全 |

**没有验证的**：

- 没有用键盘实走；门的切场景、床的「早点休息」流程、开场动画（妈妈进门路线）都只做了静态推算，没有实际跑一遍。
- 探针时 Game 视图宽高比是 1.7486 而不是 16:9，所以相机有 ±0.2 的横向余量；真 16:9 下应为固定取景，未实测。

踩到的一个坑（已写进代码注释和体检）：`EditorSceneManager.OpenScene` 会卸载没人引用的资产，切场景前加载的瓦片集里的 `Tile` 全部变成「已销毁」，`SetTile` 静默落空，第一次重建出来 11 层 Tilemap 全空。切场景后必须重新 `LoadAssetAtPath`。

## 6. 还没做的

- 卧室仍只有 1 个活动 + 1 扇门（体检 P2-2），第 3 个交互点待定。
- 东侧与南侧偏空，现行素材里风格相符的卧室家具已经用完；`armchair` / `dresser` / `bench` 是早期的平涂画风，试过后没有采用。
- 其余三间房（客厅 / 书房 / 厨房）仍是旧的整张底图方案，尺寸也没动——卧室现在比它们小。
- `RoomLayoutDump` / `RoomScreenshotCapture` 的 `E:/大创项目` 硬编码没有改（体检 P1-4）。
- 地板的「整体亮度纵深」（`make_rooms.py` 的 `floor_light_profile`）没有移植，只保留了墙脚阴影。
