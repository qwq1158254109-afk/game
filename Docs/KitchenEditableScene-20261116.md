# 厨房可编辑场景：Aseprite 布局 → Unity（2026-11-16）

> 同一套流程的前两间：[BedroomEditableScene-20261115.md](BedroomEditableScene-20261115.md)、
> [LivingEditableScene-20261115.md](LivingEditableScene-20261115.md)。图层与切片的约定见卧室文档第 2 节，这里不重复。
> 起因：`HomeMapScene` 模板在 2026-11-16 删除后，`HomeRoomsBuilder` 已无法重建厨房。

## 1. 结果

| 项 | 旧 | 新 |
| --- | --- | --- |
| 房间壳 | 一张烘死的 `room_kitchen.png`（1991×1184） | 地板 / 墙两层 Tilemap + 一张墙脚阴影贴图 |
| 画布 | 31.109 × 18.5 单位 | **24 × 14 格**（1536×896 px），与卧室、客厅相同 |
| 可走区 | 26.11 × 13.5 | **19 × 9**（x ±9.5，y ±4.5） |
| 相机 | ortho 9.25 | **ortho 6.75**；从客厅进厨房角色大小不再跳变 |
| 南门 | x = 0 | **x = −5**，与客厅北墙那扇厨房门上下对齐 |
| 家具 | 根物体在贴图中心，`BlockingCollider` 子物体 | 全部 1:1；根物体 = 贴图底边中心，碰撞盒在根物体上 |
| 布局数据源 | `HomeRoomsBuilder.Kitchen()` 的坐标表（场景里实际已被手工挪散） | `Tools/aseprite/kitchen_layout.aseprite` |

布局：北墙西段是一条操作台（抽屉柜｜灶台｜水槽｜冰箱，底边对齐、紧挨）；北墙东段是矮柜 + 壁挂搁板、小柜 + 壁灯、墙角绿植；
中间偏西是中岛，与操作台的碰撞体之间留 1.9 的过道；东南是餐区（地毯 + 餐桌 + 两个坐垫）；南墙是门口地垫和两个墙角的绿植。

用了 15 张现行素材（`Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_*.png`），没有新画像素，没有缩放贴图。
没有采用：`stool` / `chair_plain` / `bench` / `wall_clock`（早期平涂画法，与其余家具对不上）；
`table_shelf`（果篮台）与中岛的台面几乎一样，同屏出现像重复，只留了中岛。

## 2. 日常怎么改布局

```bash
python Tools/room_layout.py kitchen open
```

在 Aseprite 里挪图层、保存，然后：

```bash
python Tools/room_layout.py kitchen export
```

`export` 末尾打印 `PASS` 才算数。最后在 Unity 里执行菜单 `Tools/Student Growth/Maps/Kitchen/Rebuild From Aseprite Layout`。

在 Unity 里直接改：地板 / 墙用调色板 `KitchenShellPalette`；家具拖 `DecorativeObjects` 下的**根物体**；
改完跑 `Tools/Student Growth/Maps/Kitchen/Validate Editable Kitchen`。

⚠️ 重建会覆盖家具位置、壳瓦片、墙碰撞、门与出生点。`python Tools/room_layout.py kitchen build --force` 会用
`Tools/aseprite/rooms/kitchen.lua` 覆盖手工布局。

## 3. 改动

- 新增 `Tools/aseprite/rooms/kitchen.lua`（初始布局规格）、`Tools/aseprite/kitchen_layout.aseprite`。
- `Tools/room_layout.py` 的 `ROOMS` 加 `kitchen`。
- `EditableRoomSceneBuilder` 加 `KitchenRoom` 配置与两个菜单入口；构建逻辑没有改（南墙房间门原本就支持）。
- `HomeRoomsBuilder.Build()` 不再重建厨房；`Kitchen()` 规格保留作历史对照。
- 导出产物：`Assets/Art/Pixel/Generated/HomeRooms/Kitchen/`、`KitchenShellTileSet.asset`、`KitchenShellPalette.prefab`。

## 4. 验证记录

| 闸门 | 结果 |
| --- | --- |
| 导出 | `props=17 spawns=1 doors=1`，`PASS` |
| 编译 | `Tools/extract_compile_errors.py` 0 error（三次，含删探针后） |
| 构建器自带体检 | 通过 |
| Play 冒烟（落盘探针，已删） | 直接加载厨房 0 报错；玩家落在 `spawn_from_living` (−5, −1.3)；相机 ortho 6.75 |
| 碰撞点测 | 水槽、中岛、餐桌、坐垫命中各自的实体碰撞体；操作台与中岛之间、门前、门洞里没有实体碰撞体；四面墙命中 |
| 房间门往返 | 调 `RoomDoor.Enter()`：厨房→客厅落在 (−5, 2.2)，客厅→厨房落在 (−5, −1.3)，0 报错 |
| 对照图 | 改造前后的编辑态截图在 `_backup_kitchen_editable_20261116/`（不入库） |

**没有验证的**：没有用键盘实走，也没有按 E；探针时 Game 视图宽高比是 1.749，真 16:9 下的取景未实测；
没有截运行时画面。

## 5. 还没做的

- 厨房仍然没有任何活动点（交互目标只有回客厅的门）。灶台 / 冰箱 / 餐桌是现成的落点，但要先有对应的活动资产。
- 书房还是旧的整张底图方案（31.1 × 18.5、ortho 9.25），而且模板删除后已无法由菜单重建；从客厅进书房角色大小仍会跳 1.37 倍。
- 旧的 `room_kitchen.png` 与场景里停用的 `RoomSpace_Background` 留着作对照，没有删。
