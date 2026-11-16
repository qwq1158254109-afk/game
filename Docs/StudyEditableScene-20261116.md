# 书房可编辑场景：Aseprite 布局 → Unity（2026-11-16）

> 同一套流程的前三间：[BedroomEditableScene-20261115.md](BedroomEditableScene-20261115.md)、
> [LivingEditableScene-20261115.md](LivingEditableScene-20261115.md)、
> [KitchenEditableScene-20261116.md](KitchenEditableScene-20261116.md)。图层与切片的约定见卧室文档第 2 节。
> 这是家里最后一间；至此四间房尺寸、相机、构建方式全部一致，`HomeRoomsBuilder` 的 `Build Home Room Scenes` 停用。

## 1. 结果

| 项 | 旧 | 新 |
| --- | --- | --- |
| 房间壳 | 一张烘死的 `room_study.png`（1991×1184） | 地板 / 墙两层 Tilemap + 一张墙脚阴影贴图 |
| 画布 | 31.109 × 18.5 单位 | **24 × 14 格**（1536×896 px），与另外三间相同 |
| 可走区 | 26.11 × 13.5 | **19 × 9**（x ±9.5，y ±4.5） |
| 相机 | ortho 9.25 | **ortho 6.75**；从客厅进书房角色大小不再跳变 |
| 东门 | 正面门旋转 90° | 侧墙门四帧水平翻转（与客厅东门同一做法） |
| 书桌 | 贴图缩到 0.86 | 1:1（3.44 × 4.44），上半截的窗和窗帘贴在北墙墙面上 |
| 电脑学习点 | 一张缩到 0.38 的椅子贴图，浮在桌面右上角 | 桌前那把 1:1 的转椅 |
| 家具 | 根物体在贴图中心附近，`BlockingCollider` 子物体 | 根物体 = 贴图底边中心，碰撞盒在根物体上 |
| 布局数据源 | `HomeRoomsBuilder.Study()` 的坐标表 | `Tools/aseprite/study_layout.aseprite` |

布局：北墙西段是小柜 + 壁灯、书桌 + 转椅（椅下一块地毯）；北墙东段是书墙（矮书柜 + 两个高书柜）和墙角绿植；
西南是阅读角（圆毯 + 坐垫 + 带台灯的边几）；南墙是矮柜、小柜和两个墙角的绿植；东侧门前留空。

用了 13 张现行素材（`Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_*.png`），没有新画像素，没有缩放贴图。
原来只作摆设的 `DeskChair` 删掉了（它的位置现在是电脑学习点）。

## 2. 两个活动点

活动配置（活动资产、提示文案、交互范围、优先级）一个字没动，只换了位置和贴图：

| 对象 | 活动 | 范围 / 优先级 | 站在哪里会选中它 |
| --- | --- | --- | --- |
| `ComputerStudyPoint`（转椅） | 电脑学习 | 1.265 / 13 | 转椅正南，贴着或退一步都行 |
| `DeskObject`（书桌） | 整理计划 | 1.925 / 11 | 转椅的东西两侧、书桌两侧靠下的位置 |

两者都在范围内时优先级高的转椅胜出，所以从正面走向书桌拿到的是「电脑学习」，绕到侧面才是「整理计划」。
书桌两侧靠上（玩家中心 y ≥ 2.6 左右）离书桌根物体超过 1.925，选不中 —— 交互距离从玩家身体中心量到书桌底边中心，
书桌有 3.44 宽。要让侧面整段都能选中，得把书桌的 `interactionRange` 提到 2.3 左右；这属于交互配置，这次没有改。

## 3. 日常怎么改布局

```bash
python Tools/room_layout.py study open
```

在 Aseprite 里挪图层、保存，然后：

```bash
python Tools/room_layout.py study export
```

`export` 末尾打印 `PASS` 才算数。最后在 Unity 里执行菜单 `Tools/Student Growth/Maps/Study/Rebuild From Aseprite Layout`。

在 Unity 里直接改：地板 / 墙用调色板 `StudyShellPalette`；家具拖 `DecorativeObjects` / `InteractableObjects` 下的**根物体**；
改完跑 `Tools/Student Growth/Maps/Study/Validate Editable Study`。

⚠️ 重建会覆盖家具位置、壳瓦片、墙碰撞、门与出生点。挪书桌或转椅之后，按第 2 节的口径重新确认两个活动点各自还选得中。

## 4. 改动

- 新增 `Tools/aseprite/rooms/study.lua`、`Tools/aseprite/study_layout.aseprite`。
- `Tools/room_layout.py` 的 `ROOMS` 加 `study`。
- `EditableRoomSceneBuilder` 加 `StudyRoom` 配置与两个菜单入口；构建逻辑没有改。
- `HomeRoomsBuilder.Build()` 停用（只报一条错误提示），四间房的 `RoomSpec` 与 `BuildRoom` 保留作历史对照。
- 导出产物：`Assets/Art/Pixel/Generated/HomeRooms/Study/`、`StudyShellTileSet.asset`、`StudyShellPalette.prefab`。

## 5. 验证记录

| 闸门 | 结果 |
| --- | --- |
| 导出 | `props=17 spawns=1 doors=1`，`PASS` |
| 编译 | `Tools/extract_compile_errors.py` 0 error（三次，含删探针后） |
| 构建器自带体检 | 通过 |
| Play 冒烟（落盘探针，已删） | 直接加载书房 0 报错；玩家落在 `spawn_from_living` (7.7, 0)；相机 ortho 6.75；交互目标 3 个 |
| 碰撞点测 | 书桌、转椅、两种书柜、坐垫命中各自的实体碰撞体；书桌两侧过道、门前、门洞里没有实体碰撞体；四面墙命中 |
| 交互点测 | 房间中央 = 无；转椅正南（贴着 / 退一步）= 电脑学习点；转椅东西两侧 = 书桌；门前与出生点 = 门 |
| 房间门往返 | 调 `RoomDoor.Enter()`：书房→客厅落在 (−7.7, 0)，客厅→书房落在 (7.7, 0)，0 报错 |
| 对照图 | 改造前后的编辑态截图在 `_backup_study_editable_20261116/`（不入库） |

**没有验证的**：没有用键盘实走，也没有按 E —— 两个活动本身（扣时间、加属性）没有实际触发；
真 16:9 下的取景未实测；东墙门翻转后的开门动画没有单独看帧。

## 6. 还没做的

- 进门落点 (7.7, 0) 在门的交互范围（1.6）内，一进书房就会提示「前往客厅」。卧室、客厅的侧墙门也是同一口径，要改得四间一起改。
- 书桌侧面靠上的位置选不中书桌（见第 2 节）。
- 旧的 `room_study.png` 与场景里停用的 `RoomSpace_Background` 留着作对照，没有删；
  `HomeRoomsBuilder` 里已经用不上的构建代码也还在。
