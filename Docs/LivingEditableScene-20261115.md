# 客厅可编辑场景：Aseprite 布局 → Unity（2026-11-15）

> 前置：[HomeLivingRoomSceneAudit-20261115.md](HomeLivingRoomSceneAudit-20261115.md)（缺陷体检）、
> [BedroomEditableScene-20261115.md](BedroomEditableScene-20261115.md)（卧室先走通的同一套流程）。
> 本次做了体检里的阶段 1（流程参数化 + 客厅接入）和阶段 2（尺寸与相机）。
> **没做**：阶段 0（主角排序点过期，十张地图）、阶段 3（补活动点）。

## 1. 现用素材清点

客厅用到的贴图逐个按 GUID 查了来源，全部在两个目录里，和卧室是同一套：

| 用途 | 目录 | 说明 |
| --- | --- | --- |
| 家具 / 门 / 地毯 / NPC | `Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_*.png` | 55 张，PPU 64（两张 NPC 是 32×32 @ PPU 16） |
| 地板 / 墙材质 | `Assets/Art/Pixel/Generated/HomeRooms/Materials/` | `floor_tile` / `wall_band_h` / `wall_band_v` |

`Assets/Art/New2_0/` 里没有家里的家具（只有 `Characters/Home` 下的主角与旧 NPC），所以家具只能从上面那 55 张里取。
这次用了其中 17 张，没有新画任何像素，没有缩放任何贴图。

试过没采用的两张：`rug_small`（灰格子门垫）和 `picture`（挂画）是早期的平涂画法，放进去和周围上千色的家具对不上，
换成了 `round_rug`、去掉了挂画。卧室那次弃用的 `armchair` / `dresser` / `bench` 同理没有用。

## 2. 结果

| 项 | 旧 | 新 |
| --- | --- | --- |
| 房间壳 | 一张烘死的 `room_living.png`（1991×1184） | 地板 / 墙两层 Tilemap + 一张墙脚阴影贴图 |
| 画布 | 31.109 × 18.5 单位 | **24 × 14 格**（1536×896 px），与卧室相同 |
| 可走区 | 26.11 × 13.5 | **19 × 9**（x ±9.5，y ±4.5） |
| 相机 | ortho 9.25，16:9 下左右各 0.89 黑边 | **ortho 6.75**，无黑边；穿门去卧室角色大小不再跳变 |
| 墙 | 西墙 / 南墙护墙板在外侧，四角对接 | 护墙板一圈贴地板，四角 45° 斜接（与卧室一致） |
| 东西门 | 正面门旋转 90° | 侧墙门四帧；东墙是同一套帧水平翻转 |
| 家具 | `Visual` 带 0.78~0.95 的非整数缩放 | 全部 1:1；根物体 = 贴图底边中心 |
| 妈妈 | 根物体在腰上（排序点比脚底高 1.09） | 根物体在脚底，碰撞体只挡脚边 0.5 |
| 大门 | 根物体缩放 0.68 + 门面反向缩放 1.47；靠近标记被关掉 | 缩放归 1；靠近标记与变色恢复 |
| 布局数据源 | `HomeRoomsBuilder.Living()` 里的坐标表 | `Tools/aseprite/living_layout.aseprite` |

布局：北墙一排是玄关柜 + 挂衣钩｜厨房门｜矮柜 + 壁挂搁板｜沙发 + 边几 + 壁灯｜边柜｜东墙窄柜；
沙发前是地毯 + 茶几 + 两个坐垫；南墙一排是大门两侧的鞋架 / 鞋柜 / 小柜，两个墙角各一盆绿植；
中间留一条东西向的通道。

体检 P2-4 里逐件列的问题在新布局里的处理：

| 问题 | 处理 |
| --- | --- |
| 盆栽被窄柜挡住 | 挪到窄柜西侧，两者不重叠 |
| 壁挂搁板 / 挂衣钩在南墙前悬空 | 都挪到北墙墙面上（搁板在矮柜上方，挂衣钩在玄关柜上方） |
| 「落地灯」比边几还矮 | 改作壁灯挂在边几上方的墙面上（卧室同一做法） |
| 鞋架压住门框 | 大门两侧各让开 0.25 以上 |
| 走不到沙发正前方 | 茶几下移，过道 1.59（主角运行时碰撞体高 1.33）；两个坐垫加了碰撞 |

## 3. 日常怎么改布局

```bash
python Tools/room_layout.py living open
```

在 Aseprite 里挪图层、保存，然后：

```bash
python Tools/room_layout.py living export
```

最后在 Unity 里执行菜单 `Tools/Student Growth/Maps/Living Room/Rebuild From Aseprite Layout`。
`export` 末尾打印 `PASS` 才算数。

图层与切片的约定和卧室相同（见卧室文档第 2 节），客厅多出来两种：

| 写法 | 含义 |
| --- | --- |
| 图层 `kind=npc;src=<工程相对路径>;scale=<倍数>` | 场景里已有的 NPC，**图层名 = Unity 对象名**，只定位置。脚底取贴图不透明部分的底边 |
| 切片 `door:<对象名>` 的 User Data 里加 `kind=exit` | 这扇不是房间门，是带 `MapExitPortal` 的出口大门 |

出生点切片的**第一个**是场景默认出生点（客厅是 `spawn_entry`），在 Aseprite 里不要调换切片顺序。

在 Unity 里直接改：地板 / 墙用调色板 `LivingShellPalette`；家具拖 `DecorativeObjects` 下的**根物体**；
妈妈拖 `FamilyNpcObject` 根物体。改完跑 `Tools/Student Growth/Maps/Living Room/Validate Editable Living Room`。

⚠️ 重建会覆盖家具位置、壳瓦片、墙碰撞、门、妈妈的位置与出生点。目前没有「场景 → Aseprite」的回写工具。

## 4. 工具链的改动

卧室那套原先是写死卧室的，这次改成按房间配置，两间房共用：

| 旧 | 新 |
| --- | --- |
| `Tools/bedroom_layout.py` | `Tools/room_layout.py <bedroom\|living> open\|export\|build`；旧脚本保留为转发，原命令照常可用 |
| `Tools/aseprite/bedroom_layout_build.lua` | `room_layout_build.lua` + 每间房一份规格 `Tools/aseprite/rooms/<房间>.lua` |
| `Tools/aseprite/bedroom_layout_export.lua` | `room_layout_export.lua` |
| `BedroomEditableSceneBuilder.cs` | `EditableRoomSceneBuilder.cs`（`.meta` 的 GUID 没变）；卧室的两个菜单路径不变 |

构建器新增的能力：四面墙都能开门、出口大门（`PlaceExitDoor`）、NPC（`PlaceNpcs`）、东墙侧墙门、
重建时当场写入排序值（见第 6 节的坑）。体检里的玩家尺寸改成运行时放大 1.25 倍后的值。

`HomeRoomsBuilder`：`Build Home Room Scenes` 现在只重建书房和厨房；`Rebuild Living Room Only` 菜单下线
（再跑会把新客厅冲掉）。`Living()` 规格保留作历史对照。

再加一间房要动的地方：`EditableRoomSceneBuilder` 里加一条 `RoomConfig` 和两个菜单入口、
`Tools/room_layout.py` 的 `ROOMS`、`Tools/aseprite/rooms/` 下加一份规格。

## 5. 验证记录

| 闸门 | 结果 |
| --- | --- |
| 卧室导出回归 | 用新脚本导出现有的 `bedroom_layout.aseprite`，以及从规格重新生成后再导出：三张壳 PNG 与入库版本逐字节相同，布局表只多了门的 `kind` 字段 |
| 卧室重建回归 | 用新构建器重建卧室，与入库场景比对象名 / 位置 / 缩放 / 碰撞体 / 贴图 / 排序值 / 瓦片数：零差异（只有 fileID 抖动，已还原不入库） |
| 编译 | `Tools/extract_compile_errors.py` 0 error（四次，含删探针后） |
| 构建器自带体检 | 通过 |
| Play 冒烟（落盘探针，已删） | 加载客厅 0 报错；玩家落在 `spawn_entry` (0, −1.6)；相机 ortho 6.75；夹取范围 x ±8.94、y ±3.37 |
| 碰撞点测 | 沙发、茶几、坐垫、妈妈脚边命中各自的实体碰撞体；沙发与茶几之间、四个门洞里没有实体碰撞体；四面墙命中 |
| 交互点测 | 把玩家传送到各处后问交互系统当前目标：出生点 = 无；大门前 = 大门；妈妈的南 / 北 / 东 / 西四侧 = 妈妈；三扇房间门前 = 对应的门 |
| 房间门往返 | 调 `RoomDoor.Enter()`：客厅→卧室→客厅、客厅→书房→客厅、客厅→厨房→客厅，六次切换落点都对，0 报错 |
| 对照图 | 改造前后的编辑态截图 + 一张运行时截图，在 `_backup_living_editable_20261115/` 下（不入库） |

**没有验证的**：

- 没有用键盘实走，也没有按 E。交互点测只确认了「站在那里时系统选中的目标是谁」，对话菜单、家庭晚饭活动、
  大门回阶段地图这三条流程本身没有实际触发。
- 从阶段地图进家（落在 `spawn_entry`）没有实跑，只跑了直接加载场景。
- 探针时 Game 视图宽高比是 1.7486，不是 16:9；真 16:9 下的固定取景未实测。
- 东墙门翻转后的开门动画没有单独看帧。

## 6. 踩到的坑

- **新建的家具存盘时排序值是 0**。`MapObjectYSorter` 只在 `LateUpdate` 里算排序值，重建是改完立刻保存，等不到那一帧。
  客厅的两个坐垫（新建的 `Visual`）因此被固定排序 4 的地毯盖住，编辑器里只露出地毯外的半边。
  现在重建末尾按同一个公式当场写入（`ApplySortingOrders`）。卧室当时没暴露，是因为它的新家具没有压在地毯上的。
- **妈妈的位置会和厨房门抢提示**。门的交互范围 1.6、优先级比 NPC 高，妈妈最初摆在门的东南方 1.5 处，
  站在她西侧时提示是「去厨房」。挪到 (−2.6, 0.3) 后四侧都选中她。以后挪 NPC 要离门的交互点 1.6 + 站位余量以上。
- **交互距离量的是玩家身体中心**，不是脚底（中心比脚底高 1.17）。NPC 根物体挪到脚底之后，
  从北侧贴近时两点相距 1.67，原来的 1.4 够不着，所以 NPC 的交互范围提到了 1.9。

## 7. 还没做的

- 主角排序偏移 −1.5 过期（体检 P1-1），十张地图，建议单独一条分支。
- 客厅仍然只有妈妈 1 个活动点（体检 P2-7）；提示文案不一致（P2-6）没动。
- 东南一块（x 3..8，y −4.3..−1）偏空，现行素材里没有风格相符又适合放在那里的家具。
- 东墙门是翻转来的，高光方向与全场光源相反；要彻底解决得照 `door_sidewall_build.lua` 另画一套。
- 书房 / 厨房仍是旧的整张底图方案，尺寸 31.1 × 18.5、ortho 9.25——从客厅进这两间，角色大小会跳 1.37 倍。
- 旧的 `room_living.png` 与场景里停用的 `RoomSpace_Background` 留着作对照，没有删。
- `RoomLayoutDump` / `RoomScreenshotCapture` 的 `E:/大创项目` 硬编码没有改。
