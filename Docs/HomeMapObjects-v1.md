# 家庭场景物件清单与统一配置规范 v1

> 日期：2026-11-13 ｜ 承接 `Docs/MapDesign-Discussion-v1.md`（纸面方案）
> 状态：**待用户确认的清单与规范；未改 `Assets/`、未改任何 `.meta`、未切分支、未提交**
> 工作区当前有大量未提交的角色序列帧改动（用户要求「序列帧全部完成前不提交」），本轮同样不提交。

---

## 0. 一页结论

1. **不是简单「加 30 件」**。`Docs/DecorAudit_v1.md` 实测：家庭四房现有 **27 个装饰实例 / 13 个唯一 sprite，全部是伪像素**（2×2 块均匀率 0/13、色数 1,031–21,051、量化平均 ΔE 9.9–19.7），**没有一件能直接用**。所以真实工作量 = 13 族旧件重画 + 净增件 + 8 件样板的人眼验收与入库。
2. **`FurnitureSpec_v1.md` 内部数量对不上**：§6.2 给的目标件数是 16/15/14/12 = **57 件**，但 §6.3 逐件表实算只有 14/11/11/7 = **43 件实例**（客厅 §6.3 自己写「新增 8 件」，逐项相加却是 9 件）。本文档按 57 件目标容量，补齐缺的 **14 件**，给出一份自洽清单。
3. **四套物件来源各写各的**：`HomeRoomsBuilder.RoomSpec` 里 `keepProps`（场景继承对象）、`props`（移动已有对象）、`interactables`（交互实体）、`decor`（从 Props 目录生成 sprite）是 4 个独立数组，且 `props` 混用「中心锚点」与「底边锚点」。这是「与其他场景不一致」的根因，不是美术问题。
4. **一致性靠逻辑单位，不靠统一 PPU**。项目同时存在 64 PPU（家/学校/公园/社团家具）、16 PPU（瓦片）、32 PPU（角色帧与 `Art/Baseline/palette_v1.1.json`）三档像素密度。摆放一律只用世界单位 u，`assetPpu` 只是每件素材的导入属性 —— 这样未来换密度不用重算坐标。
5. **可扩展结构落在 `RoomSpec` 的下一层**：外置一张 `MapLayoutSpec`（地图 → Zone → 统一 `MapObjectSpec[]`），现有 Builder 只加适配层读取，新增地图只加一份配置、不改 Builder 分支。

---

## 1. 基线（现场核对，非推测）

| 项 | 实测值 | 出处 |
| --- | --- | --- |
| 四房几何 | `RoomW=31.11`、`RoomH=18.5`、`WalkW=26.11`、`WalkH=13.5`、`InnerHalfW=13.055`、`InnerTop/Bottom=±6.75`、`WallThick=2.5`、ortho `9.25` | `Assets/Editor/StudentGrowth/HomeRoomsBuilder.cs:316-326` |
| 分区规则 | 3 个功能组 + 角落绿植、家具不落中场、**所有装饰不参与碰撞以保证主通道 ≥2.5 u** | 同上 `:310-315` |
| 现有配置结构 | `RoomSpec` 含 `keepProps / keepInteractables / props / interactables / decor / spawns / walls / doors` 共 8 个数组，全部 C# 硬编码静态表 | 同上 `:278-295` |
| 现有装饰 | 客厅 8 / 卧室 6 / 书房 6 / 厨房 7 = **27 件**，`DecorSpec(name,x,y,collide,scale)`，`(x,y)` = **底边中心** | 同上 `:368-385,446-459,509-520,565-578`；`Docs/DecorAudit_v1.md` §2 |
| 现有精灵 | `Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_*.png` 共 **51 张**，其中 **13 张**被这 27 件使用，全部 PPU 64 / Point / 无压缩 | 文件清点 + `DecorAudit_v1.md` §2 |
| 现有交互实体 | 客厅 `FamilyNpcObject` / `ExitDoorObject`；卧室 `BedObject` / `WardrobeObject`；书房 `DeskObject` / `ComputerStudyPoint`；厨房 **0** | `HomeRoomsBuilder.cs:345-349,431-438,494-501,554-555` |
| 现有门 | 客厅 3 扇（卧室/书房/厨房）、其余各 1 扇；`DoorSpec` 触发区 `0.9×1.9` 或 `1.9×0.9`，触发区与门面分离 | 同上 `:410-415,477-480,538-541,595-598,115-140` |
| 出生点避门 | `ValidateSpawnClearance` 逐对做 AABB 重叠检测并 `LogError`，玩家碰撞 `0.425×1.0656`、脚底 `−0.9375` | 同上 `:157-193` |
| 其他场景口径 | School/Park/Club 用 64 PPU 的**左上像素坐标**静态表（33 / 22 / 23 项）；Club 有 `GridStep=0.25 u`、`edgeOffset=0.45` 四边锚点；Shop 半径 `max(triggerSize)×0.55`；Library 瓦片 PPU 16 | 各 `*Builder.cs`；`ClubRoomSceneFinalizer.cs:19,314-322,364-366,587-592` |
| 交互参数现状 | 默认 `0.75` / 门 `1.6` / 出口 `1.43–2.2` / School-Park `1.45–1.5` / Library 管理员 `2.5` / Club `0.75–0.85` / 扭蛋机 `2.0` | 上一稿 §1.2；`MapInteractionTarget.cs` 等 |
| 样板资产 | `Art/Baseline/furniture_v1/` 8 件机检 PASS（`bookshelf_tall/narrow`、`coffee_table_rect/side`、`rug_large/small`、`sofa_2seat/3seat`），**均未入 `Assets/`**；`sofa_3seat` 与 `small_cabinet` 人眼未通过 | `Docs/FurnitureSpec_v1.md` §5、`Docs/Handoff_v1.md` §1.3/§4.1 |
| 色板 / PPU | `Art/Baseline/palette_v1.1.json` `ppu: 32`；`Docs/RoomLiving_RepaintPlan_v1.md` 目标 32 PPU；`FurnitureSpec_v1.md` 家具按 64 PPU | 三份文档 |
| 生成器纪律 | `HomeRoomsBuilder` 重建会覆盖手改场景；内容资产是唯一真源，生成器只允许「缺失时创建」 | `AGENTS.md` §20.5 / §22 |

---

## 2. 目标态物件清单（家庭四房，57 件家具/装饰）

### 2.1 口径定义

- **三层清单**：① 功能物件（交互实体 / NPC / 门 / 出生点，见 §2.6）；② 家具装饰（本节 57 件）；③ 结构（墙 / 门洞 / `CameraBounds`，沿用 `WallSpec`，不重复登记）。
- **尺寸与锚点**：`sizeU` 为世界单位；所有 `anchor` 为**底边中心**、落 **0.25 u 网格**、尺寸落 **0.125 u（8 px @64PPU）网格**。表中坐标是**建议值**，落地前须与 `HomeRoomsBuilder` 现有 `PropSpec/DecorSpec` 逐项对齐；标 `*` 的是现状非网格值吸附后的结果。
- **字段简写**：`F` = footprint（Ground / Flat / Wall / Overhead）、`S` = sortBand（Flat 12 / Decoration 10 / Props 22 / AbovePlayer 2000）、`C` = collide、`G` = decorGroup。
- **status**：`SAMPLE` = `Art/Baseline/furniture_v1/` 已有样板（机检 PASS，人眼待判）；`REPLACE` = 现有 `home_ref_*` 伪像素，必须重画后按目标 ID 命名；`NEW` = 无现成样板/素材，需新画。
- **目标件数**：客厅 **16** / 卧室 **15** / 书房 **14** / 厨房 **12** = **57**；覆盖率目标 **8%±2%**（每间可走区 352.69 u² → 28.2 u²）。

### 2.2 客厅 16 件（现状 8，补齐 8）

| # | objectId | 名称 | sizeU | anchor | F / S | C | status | G |
| ---: | --- | --- | --- | --- | --- | :---: | --- | --- |
| 1 | `living.sofa_3seat` | 三人沙发 | 3.000×0.875 | (0.00, 5.75) | Ground / Props | Y | SAMPLE（人眼未通过） | sofa_set |
| 2 | `living.sofa_2seat` | 双人沙发 | 2.000×0.875 | (−9.00, 5.75) | Ground / Props | Y | SAMPLE | sofa_set |
| 3 | `living.rug_large` | 大地毯 | 3.000×2.000 | (0.00, 1.00) | **Flat / Flat** | **N** | SAMPLE | sofa_set |
| 4 | `living.coffee_table_rect` | 主茶几 | 1.375×0.625 | (0.00, 1.75) | Ground / Props | Y | SAMPLE | sofa_set |
| 5 | `living.coffee_table_side` | 边几 | 1.125×0.625 | (2.50, 1.75) | Ground / Props | Y | SAMPLE | sofa_set |
| 6 | `living.media_console` | 电视柜 | 1.500×0.500 | (4.00, −6.25) | Ground / Props | Y | REPLACE | media_wall |
| 7 | `living.armchair_1` | 单人沙发 | 1.125×0.875 | (−4.00, 3.50) | Ground / Props | Y | NEW | sofa_set |
| 8 | `living.armchair_2` | 单人沙发 | 1.125×0.875 | (5.00, 3.50) | Ground / Props | Y | NEW | sofa_set |
| 9 | `living.bookshelf_tall` | 高书架 | 1.000×2.250 | (12.25, 2.00)* | Ground / Props | Y | SAMPLE | east_wall |
| 10 | `living.painting_wide` | 挂画 | 1.000×0.625 | (−8.00, 6.00) | Wall / Decoration | N | REPLACE | media_wall |
| 11 | `living.cushion_pile_1` | 抱枕堆 | 0.500×0.375 | (−1.00, 5.75) | Overhead / Props | N | NEW | sofa_set |
| 12 | `living.cushion_pile_2` | 抱枕堆 | 0.500×0.375 | (1.00, 5.75) | Overhead / Props | N | NEW | sofa_set |
| 13 | `living.curtain_pair` | 窗帘 | 1.500×1.500 | (8.00, 6.00) | Wall / Decoration | N | NEW | north_wall |
| 14 | `living.magazine_rack` | 杂志架 | 0.500×0.625 | (−2.50, 1.75) | Ground / Props | Y | NEW | sofa_set |
| 15 | `living.small_plant` | 小盆栽 | 0.875×1.000 | (−12.50, −6.00)* | Ground / Props | N | REPLACE | corner |
| 16 | `living.wall_clock` | 挂钟 | 0.500×0.500 | (8.00, 5.50) | Wall / Decoration | N | REPLACE | north_wall |

### 2.3 卧室 15 件（现状 6，补齐 9）

| # | objectId | 名称 | sizeU | anchor | F / S | C | status | G |
| ---: | --- | --- | --- | --- | --- | :---: | --- | --- |
| 1 | `bedroom.bed_double` | 双人床 | 2.500×2.000 | (−3.75, 4.50) | Ground / Props | Y | REPLACE | sleep_set |
| 2 | `bedroom.nightstand_1` | 床头柜 | 0.500×0.625 | (−6.25, 4.50) | Ground / Props | Y | REPLACE | sleep_set |
| 3 | `bedroom.nightstand_2` | 床头柜 | 0.500×0.625 | (−1.50, 4.50) | Ground / Props | Y | REPLACE | sleep_set |
| 4 | `bedroom.wardrobe` | 衣柜 | 1.250×1.750 | (5.00, 2.50) | Ground / Props | Y | REPLACE | dress_set |
| 5 | `bedroom.rug_bedside` | 床边毯 | 1.500×1.000 | (−3.75, 1.00) | **Flat / Flat** | **N** | NEW | sleep_set |
| 6 | `bedroom.vanity` | 梳妆台 | 1.125×0.875 | (10.00, −2.00) | Ground / Props | Y | REPLACE | dress_set |
| 7 | `bedroom.table_lamp_1` | 台灯 | 0.250×0.375 | (−6.25, 5.00) | Overhead / Props | N | REPLACE | sleep_set |
| 8 | `bedroom.table_lamp_2` | 台灯 | 0.250×0.375 | (−1.50, 5.00) | Overhead / Props | N | REPLACE | sleep_set |
| 9 | `bedroom.storage_box_1` | 收纳箱 | 0.625×0.500 | (−8.00, −6.00) | Ground / Props | N | NEW | south_wall |
| 10 | `bedroom.storage_box_2` | 收纳箱 | 0.625×0.500 | (−7.00, −6.00) | Ground / Props | N | NEW | south_wall |
| 11 | `bedroom.plush_pile` | 玩偶堆 | 0.500×0.500 | (−3.75, 2.25) | Overhead / Props | N | NEW | sleep_set |
| 12 | `bedroom.small_plant` | 小盆栽 | 0.875×1.000 | (−12.50, −6.00)* | Ground / Props | N | REPLACE | corner |
| 13 | `bedroom.tall_plant` | 高盆栽 | 0.750×2.000 | (12.50, −6.00)* | Ground / Props | Y | REPLACE | corner |
| 14 | `bedroom.books_stack` | 书堆 | 0.375×0.250 | (−6.25, 4.75) | Overhead / Props | N | REPLACE | sleep_set |
| 15 | `bedroom.wall_picture` | 挂画 | 1.000×0.625 | (0.00, 6.00) | Wall / Decoration | N | REPLACE | north_wall |

### 2.4 书房 14 件（现状 6，补齐 8）

| # | objectId | 名称 | sizeU | anchor | F / S | C | status | G |
| ---: | --- | --- | --- | --- | --- | :---: | --- | --- |
| 1 | `study.desk_main` | 书桌 | 2.000×1.000 | (−2.00, 4.50) | Ground / Props | Y | REPLACE | work_set |
| 2 | `study.chair_desk` | 书桌椅 | 0.750×0.875 | (−2.00, 3.25) | Ground / Props | Y | REPLACE | work_set |
| 3 | `study.bookshelf_tall_1` | 高书架 | 1.000×2.250 | (3.50, 4.50) | Ground / Props | Y | SAMPLE | book_wall |
| 4 | `study.bookshelf_tall_2` | 高书架 | 1.000×2.250 | (4.75, 4.50) | Ground / Props | Y | SAMPLE | book_wall |
| 5 | `study.bookshelf_narrow` | 窄书架 | 0.625×1.875 | (6.00, 4.50) | Ground / Props | Y | SAMPLE | book_wall |
| 6 | `study.file_cabinet` | 文件柜 | 0.625×1.250 | (−12.25, −2.00)* | Ground / Props | Y | REPLACE | west_wall |
| 7 | `study.desk_lamp` | 台灯 | 0.250×0.500 | (−2.75, 5.00) | Overhead / Props | N | REPLACE | work_set |
| 8 | `study.whiteboard` | 白板 | 1.500×0.750 | (12.25, 0.00)* | Wall / Decoration | N | NEW | east_wall |
| 9 | `study.book_stack_1` | 书堆 | 0.375×0.250 | (−9.75, −4.00) | Ground / Props | N | REPLACE | reading_corner |
| 10 | `study.book_stack_2` | 书堆 | 0.375×0.250 | (−9.00, −4.00) | Ground / Props | N | REPLACE | reading_corner |
| 11 | `study.waste_bin` | 纸篓 | 0.375×0.375 | (−0.75, 3.25) | Ground / Props | N | NEW | work_set |
| 12 | `study.small_plant` | 小盆栽 | 0.875×1.000 | (12.25, −6.00)* | Ground / Props | N | REPLACE | corner |
| 13 | `study.green_cushion` | 坐垫 | 0.500×0.375 | (−9.75, −4.50) | Overhead / Props | N | REPLACE | reading_corner |
| 14 | `study.round_rug` | 圆地毯 | 2.000×2.000 | (−9.75, −5.00) | **Flat / Flat** | **N** | REPLACE | reading_corner |

### 2.5 厨房 12 件（现状 7，补齐 5）

| # | objectId | 名称 | sizeU | anchor | F / S | C | status | G |
| ---: | --- | --- | --- | --- | --- | :---: | --- | --- |
| 1 | `kitchen.counter_run` | 橱柜连台面 | 3.000×0.750 | (−8.00, 5.75) | Ground / Props | Y | REPLACE | counter_set |
| 2 | `kitchen.fridge` | 冰箱 | 1.000×1.500 | (−11.50, 5.00) | Ground / Props | Y | REPLACE | counter_set |
| 3 | `kitchen.stove` | 灶台 | 0.750×0.625 | (−8.00, 4.75) | Overhead / Props | N | REPLACE | counter_set |
| 4 | `kitchen.dining_table` | 餐桌 | 1.500×0.875 | (7.50, −3.50) | Ground / Props | Y | REPLACE | dining_set |
| 5 | `kitchen.chair_dining_1` | 餐椅 | 0.500×0.625 | (6.25, −3.50) | Ground / Props | Y | NEW | dining_set |
| 6 | `kitchen.chair_dining_2` | 餐椅 | 0.500×0.625 | (8.75, −3.50) | Ground / Props | Y | NEW | dining_set |
| 7 | `kitchen.pot_rack` | 挂架 | 1.000×0.375 | (−5.00, 6.00) | Wall / Decoration | N | NEW | north_wall |
| 8 | `kitchen.kitchen_island` | 中岛 | 3.875×2.625 | (−0.50, 1.50)* | Ground / Props | Y | REPLACE（去掉 `scale 1.15`） | island_set |
| 9 | `kitchen.green_rug` | 餐区地毯 | 4.750×2.250 | (7.50, −4.50)* | **Flat / Flat** | **N** | REPLACE（去掉 `scale 1.20`） | dining_set |
| 10 | `kitchen.small_plant` | 小盆栽 | 0.875×1.000 | (−12.50, −6.00)* | Ground / Props | N | REPLACE | corner |
| 11 | `kitchen.tall_plant` | 高盆栽 | 0.750×2.000 | (12.50, 4.50)* | Ground / Props | Y | REPLACE | corner |
| 12 | `kitchen.tea_set` | 茶具 | 0.375×0.250 | (7.50, −3.25) | Overhead / Props | N | REPLACE | dining_set |

### 2.6 功能物件补足（每房统一 3 个活动/对话交互点，门与出口另计）

上一稿定的密度是 **3–5 个交互点 / Zone**；按 `MapInteractionTarget` 实测计数，家庭现状是客厅 5 / 卧室 2 / 书房 3 / 厨房 1，**厨房和卧室偏低，且四房「活动类」交互点数量不一致**。补足表：

| 房间 | 现有 | 建议新增交互物（挂到上表对应家具上） | 建议 `contentRef` | 半径 / priority |
| --- | --- | --- | --- | --- |
| 客厅 | `FamilyNpcObject`（对话）、`ExitDoorObject`（出口）、3 门 | `living.sofa_3seat` → 休息活动点 | `activity_home_sofa_rest`（**新内容资产**） | 1.25 / 8 |
| 卧室 | `BedObject`、`WardrobeObject`、1 门 | `bedroom.wardrobe` → 换装/整理活动点 | `activity_home_wardrobe`（新内容资产） | 1.10 / 8 |
| 书房 | `DeskObject`、`ComputerStudyPoint`、1 门 | `study.bookshelf_tall_1` → 阅读活动点 | `activity_home_reading`（新内容资产） | 1.25 / 8 |
| 厨房 | **0 活动交互** + 1 门 | `kitchen.stove` → 做饭、`kitchen.dining_table` → 家庭晚餐、`kitchen.fridge` → 夜宵 | 后者可复用现有 `activity_home_family_dinner` | 1.10 / 8 |

统一参数：活动点 `requireFacing=true`、`timeCost=1`、`maxUsesPerStage=1`、`consumeTimeOnInteraction=true`；NPC `1.1 / 7 / 不耗时`；房间门 `1.6 / 10 / requireFacing=false / unlimitedUses=true / 不耗时`；出口 `1.45 / 20 / 不耗时`。任意两交互物中心距 `D ≥ max(2.0 u, r_i+r_j+0.5 u)`；出生点与门触发区 AABB 不相交且 `distance > r_exit+0.1`。

> 前置：`MapInteractionType` 8 种里 `Dialogue / Shop / MiniGame / CardBattle / Boss` 的分派尚未接入 `MapInteractionController.TryInteract`；本节新增的都是 `LocationAction`（已接），可直接落地，但**新增内容资产后必须跑 `Rebuild Save Content Catalog` + `运行内容体检`**（`AGENTS.md` §22）。

### 2.7 现有 27 件的处置（不是「保留 + 新增」）

`DecorAudit_v1.md` 的 13 个唯一 sprite 全部 `REPLACE`：重画时按本节目标 ID 命名并归并到目标族，不再保留旧名。归并方向：

| 旧 sprite（实例数） | 归并到 | 备注 |
| --- | --- | --- |
| `small_cabinet`(7) | `*.media_console` / `*.file_cabinet` / `*.counter_run` | 复用率最高，重画一次修 7 处；`DecorAudit` 列 P0 |
| `green_rug`(1) / `kitchen_island`(1) | `kitchen.green_rug` / `kitchen.kitchen_island` | 取消 `scale 1.2 / 1.15`，尺寸直接落 8px 网格 |
| `tall_bookshelf`(1) | `study.bookshelf_tall_1` | 色数 21,051，全场最高 |
| `low_cabinet`(1) | `bedroom.vanity` | — |
| `coffee_table`(1) | `kitchen.dining_table` | 旧 `coffee_table` 与 `green_rug` 同坐标重叠，去重后厨房实际 7.4% |
| `chair`(1) / `table_shelf`(1) | `study.chair_desk` / `living.curtain_pair`（墙面族） | — |
| `shoe_rack`(1) / `coat_rack`(1) | `living.media_console` 玄关变体 | 玄关组保留，但按目标族重画 |
| `floor_lamp`(4) / `small_plant`(4) / `tall_plant`(3) | 各房 `*.table_lamp` / `*.small_plant` / `*.tall_plant` | 小件最后做；`floor_lamp` 是唯一允许自发光例外 |

**工作量账**：13 族旧件重画 + 约 20 族新件 + 8 件样板人眼验收与入库五步（`Handoff_v1.md` §2.10 至今从未执行）。`FurnitureSpec_v1.md` §8 给的混合口径是 40 件 ≈ 12.8 h / 60 件 ≈ 18.5 h，**属估算非实测**，且未计入人眼返工（历史返工率 +30%）。

---

## 3. 跨场景一致性要求

**总原则**：摆放规则统一到「世界单位 u + 底边中心 + 0.25 u 网格」；三套渲染实现（Tilemap / 整图 / 家四房）与三档 PPU 保持现状，由适配层换算，**不改现有 `.unity`、不改 `.meta`、不改 GUID**。

| # | 一致性项 | 家庭现状 | 其他场景现状 | **统一目标值** | 迁移动作 |
| ---: | --- | --- | --- | --- | --- |
| 1 | 逻辑单位 | 世界单位 u | 世界单位 u / 瓦片 1 tile = 1 u | **1 u = 1 Unity world unit**，摆放只准用 u | 配置里禁止出现裸像素坐标；像素坐标必须带 `sourceSpace + ppu + canvas` |
| 2 | 锚点 | `DecorSpec` 底边中心；`PropSpec` **混用**（地毯中心、鞋柜底边） | School/Park/Club 左上像素；Club 四边锚点 `edgeOffset=0.45` | **`anchorMode=BottomCenter`**；中心锚点用 `anchorOffset` 表达；像素坐标由适配层换算 | 给存量物件加 `anchorMode` 过渡字段，生成时统一换算，不手改场景 |
| 3 | 落位网格 | 存在 `±12.405 / ±12.505 / 4.35` 等非网格值 | Club 已有 `GridStep=0.25` 断言 | **0.25 u**（16 px @64PPU）；所有 `anchor.x / anchor.y` 吸附 | 新增校验器断言；老场景只出差异清单，不批量挪动 |
| 4 | 尺寸网格 | 现有 sprite 奇数 bbox、`scale 1.15/1.2` 引入小数 | 家具规范 8 px 倍数 | **0.125 u**（8 px @64PPU）倍数；`pixelSize = sizeU × assetPpu` 必须为整数 | 重画时取消非整数 scale，直接按目标 px 画 |
| 5 | PPU 记录 | 家具 64、底图 64、角色 32 | 瓦片 16、整图 64 | **摆放不读 PPU**；`assetPpu` 是每件素材的导入属性，三档可共存 | `MapObjectSpec` 带 `assetPpu` + `pixelSize` 校验，避免 32/64 换算错 |
| 6 | 分区 | 3 功能组 + 角落绿植，主通道 ≥2.5 u | Club 会议桌 4 边锚点；Park 22 项设施带 | **3 功能组 / Zone + 边墙带 1.5 u + 中央通道 ≥2.5 u + 3×3 u 空场** | 每 Zone 在 spec 里声明 `corridor` 与 `emptyPad` 矩形 |
| 7 | 装饰密度 | 4.68% / 3.86% / 4.94% / 7.40%（去重后） | 未统计 | **8% ±2%** 可走区（28.2 u²/间），`Flat` 计入视觉密度不计碰撞占用 | 校验器按「去重叠地面投影」统计；其他场景补统计 |
| 8 | 交互点密度 | 5 / 2 / 3 / 1 | School 3 / Shop 3 / Park 5 / Library 2 / Club 7 | **3–5 个 / Zone（0.8–1.3 个/100 u²），上限 7** | 按 §2.6 补家庭；Club 7 作为上限例外保留 |
| 9 | 交互半径 | 门 1.6 / 出口 1.43–2.2 | 0.75–2.5 各场景自定 | **`clamp(max(sizeU)×0.55, 0.75, 2.5)`**；门 1.5 / 出口 1.45 / NPC 1.1 为例外 | 例外写进 `defaults.overrides`，不散落在 Builder |
| 10 | priority / 朝向 | 门 10、出口 20 | Club 出口 0.75、Library 管理员 2.5 | 活动 8–9 / NPC 7 / 门 10 / 出口 20；`requireFacing` 普通 true、门与出口 false | 同上 |
| 11 | 排序带 | 0/5/6/8/10/15/22/40/2000/2490/2500 混用 | 整图 −1000 + Y-Sort 700–1700；Tile 0–40；图书馆 2000/2100 | 背景 0–8 / Decoration 10 / **Flat 12** / FurnitureBase 15 / Props 22 / 角色 `1000−round(y×100)` / **AbovePlayer 2000** / UI 2500 | 不改 `TagManager`（只有 `Default`）；AbovePlayer 40→2000 随场景重建渐进迁移 |
| 12 | 碰撞 | 纯 `BoxCollider2D`；注释称「装饰不参与碰撞」但多数 `DecorSpec(collide=true)` | Tilemap Composite / 纯 Box | **不互转**；统一三条：`Flat` 无碰撞、交互物 `BlockingCollider + InteractionTrigger`（≤5.2×3.2 u）、装饰默认无碰撞且不得侵入主通道 | 修正注释与实现不一致；`collide` 逐件登记 |
| 13 | 出生点 / 门 | `ValidateSpawnClearance` 已实现 | Club `distance > r+0.1` | 两者同时满足；`spawnPointId` 是跨区唯一契约 | 保留现有校验，扩到所有 Zone |
| 14 | 命名 / ID | `locationId / actionId / spawnPointId` 字符串 | 同 | **`objectId = <zoneId>.<name>[.<n>]`**；现有三类 ID 不变 | 新增 ID 一律两段式，禁止用 GameObject 名当主键 |
| 15 | 交互组件红线 | 客厅家具纯装饰无交互 | 部分场景装饰物挂了 target | 装饰物**不挂** `MapInteractionTarget`；`Portal` 不消耗时间、不计次数 | 校验器断言 |

---

## 4. 可扩展物件配置结构

### 4.1 为什么必须外置

`HomeRoomsBuilder.RoomSpec` 现在把 8 个数组硬编码在 C# 里，且每个房间重复一份。后果：① 新增地图 = 新增一个 Builder 分支 + 5 处硬编码登记（上一稿 §7.1）；② 四套物件来源无法用同一套参数描述；③ 手改场景会被重建覆盖（`AGENTS.md` §20.5）。目标结构要做到：**未来地图怎么加还没定，但任何加法都只写数据、不改 Builder 代码**。

### 4.2 三层结构

```text
MapLayoutSpec（一份地图 = 一个配置资产，唯一真源）
├── meta        specVersion / mapId / unit / grid / defaults（半径公式、排序带、密度阈值）
├── zones[]     MapZoneSpec：zoneId / walkSize / corridor / emptyPad / sceneName / spawnPoints[]
│   └── objects[]  MapObjectSpec：所有物件统一一条记录（功能/家具/结构/锚点都在此）
└── bindings[]  MapBindingSpec：locationId ↔ sceneName ↔ defaultSpawnPointId ↔ returnSpawnPointId
```

`MapBindingSpec` 直接复用已有的 `LocationSceneBinding` 字段（`locationId / sceneName / defaultSpawnPointId / returnSpawnPointId`），不新造概念。

> **对上一稿的 ID 口径修订**：`MapDesign-Discussion-v1.md` 写的是 `<mapId>.<zoneId>.<name>` 三段式；本稿简化为 `<zoneId>.<name>[.<n>]` 两段式 —— `mapId` 已在 `MapLayoutSpec` 顶层，全局唯一 ID = `<mapId>/<objectId>`。§2 清单表、`MapObjectLayout-Home-v1.json` 与 schema 三处均按两段式，已通过 `jsonschema.validate`。

### 4.3 `MapObjectSpec` 字段契约

| 字段 | 类型 | 默认 / 约束 | 映射到现有 |
| --- | --- | --- | --- |
| `objectId` | string | 两段式、全表唯一、稳定 | 新增；现有 `interactionId / actionId` 保留 |
| `objectClass` | enum | `Functional / Stateful / Decorative / Structural / Portal / Spawn` | 由 `contentRef` 或 `collide` 推导 |
| `footprint` | enum | `Ground / Flat / Wall / Overhead / None` | 决定碰撞与排序带 |
| `sortBand` | enum | `Background / Decoration / Flat / FurnitureBase / Props / Character / AbovePlayer / UI` | `sortingOrder` |
| `sizeU` | Vector2 | 0.125 u 倍数 | `SceneProportionValidator` 尺寸上限 |
| `anchor` | Vector2 | 0.25 u 网格 | `DecorSpec.pos` / `PropSpec.position` |
| `anchorMode` | enum | `BottomCenter`（默认）/ `Center` / `TopLeftPx` | 兼容存量三种口径 |
| `sourceSpace` | enum | `WorldUnit / Tile / PixelTopLeft` | 兼容 Tilemap 派与整图派 |
| `pixelOrigin` | Vector2 + int | `canvasPx / ppu`，仅 `PixelTopLeft` 必填 | School/Park/Club 的静态表 |
| `assetId` | string | 素材逻辑名（不含扩展名/路径） | `DecorSpec.spriteName` |
| `assetPpu` | int | 16 / 32 / 64；**per-asset**，不是全局常量 | `.png.meta` 的 `spritePixelsToUnits` |
| `pixelSize` | Vector2Int | `= sizeU × assetPpu`，必须整数且 8 的倍数 | 校验器 |
| `scale` | float | **默认 1，禁止非 1**；存量 1.15/1.2 重画时消掉 | `DecorSpec.scale` |
| `source` | enum | `SceneExisting / SpriteFromPropsDir / Prefab / NewAsset / Sample` | 4 套现有来源统一登记 |
| `status` | enum | `Keep / Replace / New / Sample` | 清单 §2 |
| `collide` | bool | `Flat` 强制 false；交互物另给 `blockingSize/triggerSize` | `DecorSpec.collide` |
| `contentRef` | string | `activity:<id>` / `dialogue:<id>` / `npc:<id>` / `shop:<id>` / `challenge:<id>` / `scene:<name>` | `fallbackActivity / dialogue / npc`（用 ID 不用 GUID，跨地图可复用） |
| `interactionType` | enum | 对齐现有 `MapInteractionType` 8 值，**只追加末尾** | `MapInteractionPoint.interactionType` |
| `range / priority / requireFacing / timeCost / maxUsesPerStage` | 数值 | 见 §3 第 9/10 项 | `MapInteractionTarget` 同名字段 |
| `unlockKey / appearConditions` | string / 条件表 | 预留，当前可空 | `unlockConditionKey` / `EventConditionData` |
| `decorGroup / densityWeight` | string / float | 组内 ≤0.5 u、组间 ≥1.5 u | 新增，仅 Editor 与校验器读 |
| `targetScene / targetSpawnPointId` | string | 仅 Portal | `DoorSpec` / `RoomDoor` |
| `tags / overrides` | string[] / 字典 | 允许单地图覆盖 `defaults` | 新增 |

**三条扩展不变量**：
1. `specVersion` 只增不改；字段**只增不删**；枚举**只追加末尾**（`RewardType` 已因按序号序列化吃过亏）。
2. `objectId` 一旦写入不再改；改名必须新增一条并标 `deprecatedFrom`。
3. 生成器**只读 spec**：缺字段用场景现值兜底，**不得删除未登记的场景物件**（遵守 `AGENTS.md` §22「只允许缺失时创建」）。

### 4.4 待落地 C# 契约草稿（**仅文档，未写入 `Assets/`、未编译**）

```csharp
// 目标路径（确认后）：Assets/Scripts/StudentGrowth/Map/Config/MapLayoutSpec.cs
[CreateAssetMenu(menuName = "StudentGrowth/Map Layout Spec")]
public sealed class MapLayoutSpec : ScriptableObject
{
    public int specVersion = 1;
    public string mapId;
    public MapLayoutDefaults defaults;      // 半径公式 / 排序带 / 密度阈值
    public List<MapZoneSpec> zones = new();
    public List<MapBindingSpec> bindings = new();
}

[System.Serializable]
public sealed class MapZoneSpec
{
    public string zoneId;
    public Vector2 walkSize;                 // Home 26.11x13.5；标准 Zone 24x16
    public Rect corridor;                    // 主通道，宽度 >= 2.5u
    public Rect emptyPad;                    // >= 3x3u 空场
    public string sceneName;                 // 可选；多 Zone 同 Scene 时共用
    public List<MapObjectSpec> objects = new();
    public List<string> spawnPointIds = new();
}

[System.Serializable]
public sealed class MapObjectSpec
{
    public string objectId;                  // <zoneId>.<name>[.<n>]
    public MapObjectClass objectClass;
    public MapFootprint footprint;
    public MapSortBand sortBand;
    public Vector2 sizeU;
    public Vector2 anchor;
    public MapAnchorMode anchorMode = MapAnchorMode.BottomCenter;
    public MapSourceSpace sourceSpace = MapSourceSpace.WorldUnit;
    public Vector2 pixelOrigin;              // 仅 PixelTopLeft 用
    public string assetId;
    public int assetPpu = 64;
    public Vector2Int pixelSize;
    public float scale = 1f;
    public MapObjectSource source;
    public MapObjectStatus status;
    public bool collide;
    public string contentRef;                // "activity:activity_home_desk_plan"
    public MapInteractionType interactionType;
    public float range, timeCost;
    public int priority, maxUsesPerStage;
    public bool requireFacing = true;
    public string unlockKey;
    public string decorGroup;
    public float densityWeight = 1f;
    public string targetScene, targetSpawnPointId;
    public string[] tags;
}
```

### 4.5 未来地图三种加法，共用同一份 spec

| 未来加法 | 坐标来源 | 适配层换算（Builder 侧一次性实现） |
| --- | --- | --- |
| 同 Scene 加 Zone | `WorldUnit` | 直接使用 `anchor`，`zoneId` 分区 |
| 新建 Scene（整图派） | `PixelTopLeft`（如 School/Park 的 `px_x,px_y,w,h`） | `x_u = (px_x + w/2)/ppu − canvasW/(2·ppu)`；`y_u = canvasH/(2·ppu) − (px_y + h)/ppu`（底边中心）；再吸附 0.25 u |
| 新建 Scene（Tilemap 派） | `Tile`（整数格） | `x_u = tileX + 0.5`、`y_u = tileY`，`assetPpu=16`，`sizeU = tileW × tileH` |

三种方式都不需要改 `MapObjectSpec` 字段、不需要改 `MapInteractionTarget`、不需要新增 Builder 分支：Builder 只需 `foreach (var spec in layout.zones) foreach (var o in spec.objects)` 走同一条生成路径。**「具体增加方式未定」不影响本结构落地**，这正是预留点。

### 4.6 校验器（扩展 `SceneProportionValidator`，不另起框架）

上一稿 8 项全部保留，另加 4 项与本次配置结构对应：

| 新增项 | 判据 |
| --- | --- |
| PPU 一致性 | `pixelSize == sizeU × assetPpu`，且 `pixelSize` 为 8 的倍数；`scale == 1` |
| 锚点一致性 | `anchor` 落在 0.25 u 网格；`anchorMode` 与 `sourceSpace` 组合合法 |
| 来源合法性 | `source` 与 `assetId` 可解析；`Flat.collide == false`；`Portal.timeCost == 0` |
| ID 稳定性 | `objectId` 全表唯一、两段式；`bindings` 里 `sceneName` 存在于 Build Settings |

输出 PASS/FAIL + `_layout_dump.csv`（复用 `RoomLayoutDump`）。视觉改动另出 `Capture Room Screenshot` 对照图。

### 4.7 落地顺序（每步可独立验收）

1. **阶段 0**：用户确认本清单与 §3 一致性表（纸面，本轮）。
2. **阶段 1**：把 `RoomSpec` 的 8 个数组**导成** `MapLayoutSpec` 四份配置（客厅/卧室/书房/厨房），Builder 改成读配置，**场景产物逐像素不变**（用 `Dump Room Layout` 前后 CSV 对比 + 截图比对）。
3. **阶段 2**：加校验器，跑现有 11 场景出差异清单（0 error 才进 Play）。
4. **阶段 3**：8 件样板走人眼验收与入库五步；13 族旧件按目标 ID 重画（先 `small_cabinet` / `green_rug` / `kitchen_island` 三件 P0）。
5. **阶段 4**：按 §2 补齐 57 件 + §2.6 补功能交互点，每房出对照图。
6. **阶段 5**：拿一张未来地图（或 Club 的一个新 Zone）验证「只加配置不改 Builder」。

---

## 5. 待确认决策点

| # | 决策 | 选项 | 推荐 |
| --- | --- | --- | --- |
| A | 新增素材按哪档 PPU 量产 | ① 32（`palette_v1.1.json` + `RoomLiving_RepaintPlan_v1`，与角色同密度）② 64（`FurnitureSpec_v1` 8 件样板口径） | ①；但**摆放口径不受影响**，spec 用 per-asset `assetPpu` 容纳两档 |
| B | 57 件与 8% 覆盖率 | ① 升为校验器 FAIL 硬指标 ② 仅作参考值 | ②先参考、等阶段 4 出对照图后再升硬指标（避免为凑数堆小件） |
| C | 配置落地形态 | ① ScriptableObject `.asset`（Unity 原生、可被 Builder 直接读）② JSON（便于 diff 与外部工具） | ①；JSON 仅作评审样例（本轮已给） |
| D | 功能交互点 | ① 按 §2.6 新增 4–6 个活动资产 ② 只把现有家具接上已有活动、不新增内容 | ②先做（厨房 0 交互是硬伤），①等 V0.5/V0.6 内容排期 |
| E | 是否现在把 `RoomSpec` 外置 | ① 是，走阶段 1 ② 否，先只交清单 | 由你定；外置会改 `HomeRoomsBuilder.cs` 并触发 recompile 三闸门 |

---

## 6. 交付物与证据索引

| 文件 | 内容 |
| --- | --- |
| `Docs/HomeMapObjects-v1.md` | 本文档：57 件清单、一致性要求、配置结构契约 |
| `Docs/MapObjectSpec-v1.schema.json` | JSON Schema（draft-07）：字段、枚举、约束，可直接校验 |
| `Docs/MapObjectLayout-Home-v1.json` | 家庭四房完整实例数据（57 件 + 功能物件 + 门/出生点） |
| `Docs/MapDesign-Discussion-v1.md` | 上一稿：地图设计整体方案（本稿承接其密度/排序带/拓展原则） |

证据来源：`Assets/Editor/StudentGrowth/HomeRoomsBuilder.cs`、`ClubRoomSceneFinalizer.cs`、`SchoolMapSceneBuilder.cs`、`ParkMapSceneBuilder.cs`、`NewArtShopMapBuilder.cs`、`NewArtIndoorMapBuilder.cs`、`Assets/Scripts/StudentGrowth/Map/MapInteractionTarget.cs`、`MapInteractionController.cs`、`Docs/DecorAudit_v1.md`、`Docs/FurnitureSpec_v1.md`、`Docs/Handoff_v1.md`、`Docs/RoomLiving_RepaintPlan_v1.md`、`Art/Baseline/palette_v1.1.json`、`AGENTS.md` §20/§21/§22。

> 本轮**没有**执行：任何 `Assets/` 文件修改、Unity recompile、Play、`git commit`。文档与 JSON 均为新增文件，留在工作区未提交。
