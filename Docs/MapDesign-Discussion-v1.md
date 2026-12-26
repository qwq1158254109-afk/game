# 地图设计整体方案 v1（讨论稿）

> 日期：2026-11-13 ｜ 状态：**纸面方案，待用户确认**
> 本轮未修改 `Assets/` 下任何文件、未切分支、未提交。当前工作区有未提交的角色序列帧改动（按用户要求「序列帧全部完成前不提交」），故本文档只放审阅区，不入库。
> 基线来源：现场核对 `ProjectSettings/EditorBuildSettings.asset`、`TagManager.asset`、`Assets/Scripts/StudentGrowth/Map/*`、`Assets/Editor/StudentGrowth/*Builder*.cs`、`Docs/FurnitureSpec_v1.md`、`AGENTS.md` §20/§21/§22，以及 `Docs/handoff-20261113-155759.md`。

---

## 0. 一句话结论

不做「重画所有地图」，而是加一层**统一的布局规则 + 一张登记表**：把已经散落在 12 个 Builder 里的坐标、半径、层级、密度，收敛成可校验的参数；新地图只登记一次、老地图渐进对齐；运行时**只动态生成事件点，不动态生成地形**。

---

## 1. 现状基线（设计的硬约束）

### 1.1 三套几何／渲染口径并存

| 口径 | 代表场景 | 网格 | PPU | 碰撞 | 排序 | 相机 ortho |
| --- | --- | --- | --- | --- | --- | --- |
| A. Tilemap 派 | `ShopMapScene`、`LibraryMapScene`、`HomeMapScene`（模板） | Grid `1×1`，30×20 tile | 瓦片 16 | `TilemapCollider2D + CompositeCollider2D` | 静态 order 0–40；图书馆变体 −100…2100 | 8 |
| B. 整图派 | `SchoolMapScene`、`ParkMapScene`、`ClubRoomMapScene` | 无 Tilemap，1536×1024 → **24×16 u** | 64 | 纯 `BoxCollider2D` | 背景 −1000，动态 Y-Sort 700–1700 | 8 |
| C. 家四房间 | `HomeLivingRoom/Bedroom/StudyRoom/KitchenScene` | A 的层名 + B 的 PPU | 64 | 第三套：纯 `BoxCollider2D` | 0/5/6/8/10/15/22/40/2000/2490/2500 混用 | 9.25 |

- `ProjectSettings/TagManager.asset` **只有 `Default` 一个 Sorting Layer**，全部靠 `sortingOrder` + `MapObjectYSorter`（`baseOrder=1000`、`orderScale=100`、`order = 1000 − round(y×100)`）表达前后。
- Build Settings 11 个场景，`HomeMapScene` 已移出但仍是家系场景的构建模板；另有 25+ 个 `Maps/Backups` 备份。
- 关键澄清：**1 u = 1 Unity 世界单位**在两套里是一致的，差别在像素密度：B/C 是 64 px/u（8 px = 0.125 u），A 的瓦片是 16 px/u（1 tile = 1 u）。所以「统一口径」不是统一 PPU，而是**统一逻辑单位、落位网格与排序带**，旧素材导入设置一律不动。

### 1.2 交互体系现状

- 没有 `IInteractable` 接口；实际链路是 `MapInteractionPoint`（`locationId / actionId / interactionType / displayName / requiresUnlockedLocation`）+ `MapInteractionTarget`（`interactionRange / priority / requireFacing / isExitPortal / fallbackActivity / dialogue / npc / unlimitedUses / consumeTimeOnInteraction`）+ `PlayerFacingInteractor`。
- 默认 `interactionRange = 0.75`、`requireFacing = true`、朝向阈值 `DefaultFacingMinDot = 0.55`、按键 `E / Space / Return`；选中规则「先 priority 大、再距离近」。
- `MapInteractionType` 8 种里，`MapInteractionController.TryInteract` **只接了 3 种**（`ReturnToMainUi / EnterLocationScene / LocationAction`）；`Dialogue / Shop / MiniGame / CardBattle / Boss` 返回「尚未接入执行流程」。`LocationActionData` 全项目未接线（`ContentHealthAudit` 有记录）。
- 现有半径分布：门 `1.6`（RoomDoor，priority 10，不耗时、不限次、不要求朝向）、出口 `1.45–2.2`（priority 20）、大型设施 `2.0–2.5`、NPC `1.1`、普通 `0.75–1.25`；Shop Builder 用 `max(triggerSize)×0.55`。
- `MapObjectYSorter` / `MapSpriteOcclusionFader`（`fadedAlpha 0.45`、`fadeSpeed 8`、`padding (0.15,0.1)`）已实现动态遮挡，`sortYOffset = −bounds.extents.y + 0.05`，隔断墙 `−0.15`。

### 1.3 摆放既有硬约束（必须保留，不另发明）

| 约束 | 数值 | 出处 |
| --- | --- | --- |
| 主通道 | ≥ **2.5 u**，家具不落中场 | `HomeRoomsBuilder` 分区规则；`SceneProportionValidator` 主通道 `x −1..1, y −4..5` ≥2 tile |
| 分区模板 | **3 个功能组 + 角落绿植** | `HomeRoomsBuilder` |
| 装饰锚点 | `DecorSpec(x, y)` = **底边中心** | AGENTS.md §20.4（曾因 pivot 误算左移半宽） |
| 落位网格 | `GridStep = 0.25 u`（16 px @64PPU） | `ClubRoomSceneFinalizer` 及其测试 |
| 家具尺寸网格 | 宽高均为 **8 px 倍数 = 0.125 u** | `Docs/FurnitureSpec_v1.md` §4.1 / `art_style_check.py` |
| 出生点避门 | `Distance(spawn, exit) > r_exit + 0.1`，且 AABB 不相交 | `HomeRoomsBuilder.ValidateSpawnClearance`、`ClubRoomSceneFinalizer` |
| 触发器上限 | bounds ≤ **5.2×3.2 u** | `SceneProportionValidator` |
| 交互点下限 | School ≥3 / Club ≥4（最终 7）/ HomeMapScene ≥5 | 各 Builder 与 `ClubRoomSceneFinalizationTests` |
| 装饰覆盖率 | 目标 **8%** 可走区；Home 可走区 **26.11×13.5 = 352.69 u²** → 每间 **28.2 u²** | `FurnitureSpec_v1.md` §6 |
| 家具清单 | 四房现状 27 件 / 73.64 u²（4.68% / 3.86% / 4.94% / 7.40%），目标 **57 件**（客厅 16、卧室 15、书房 14、厨房 12），缺口 39.2 u² | 同上 §6.2 |
| 每场景交互点数（实测） | 厨房 1、卧室 2、图书馆 2、学校 3、商店 3、书房 3、公园 5、客厅 5、HomeMapScene 5、社团 7 | 各 `.unity` 的 `interactionRange:` 计数 |

### 1.4 拓展机制现状

- **无运行时程序化生成**：所有几何来自预制 `.unity` + 编辑器期 Builder；全库 Builder 里 `Random|seed` 0 命中（唯一种子在扭蛋测试）。
- **新增一张地图要改 5 处**：`StageMapData.locations[].sceneName`、`MvpSampleDataFactory` 三份硬编码 switch、`LocationSceneRouter.IsLatestMapLocation` 6 个 locationId 白名单、`SceneTransitionManager.ResolveDisplayName`（注释明写「新增地图时在这里补一行」）、Build Settings。
- **解锁**：`StageMapLocationAvailabilityService` 只认 `stage_02_or_later / stage_03_or_later` 两个 key + 3 个 stageId 排名；`LocationState.locationFlags` 存档里有字段但**全仓无写入点**；**没有 `UnlockLocation` 奖励类型**；`StageMapLocationStatus` 的 Hidden / ComingSoon / Disabled / Completed 直接照搬静态配置。
- `RewardType` 14 值按序号序列化，其中 `UpgradeCard / RemoveCard / UnlockActivity / UnlockStage / AddStageTime / RemoveItem` 内容侧零使用（`RewardResolver` 与提示文案已实现分支，只缺内容）。
- `LocationData / StageMapData / MapSceneConfigData` 没有 `.asset` 实例，由 `MvpSampleDataFactory` 运行时兜底生成；AGENTS.md §22 规定「内容资产是唯一真源，生成器只允许缺失时创建」。

---

## 2. 五条设计原则

1. **逻辑统一、物理渐进**：只统一「单位 / 网格 / 半径 / 排序带 / 密度」这些规则值；不重写三套已有场景，不新增 Sorting Layer（全局配置改动风险高，且会连带所有 `sortingOrder` 逻辑）。
2. **一个物件只挂一套交互组件**：装饰物绝不挂 `MapInteractionTarget`；客厅现有家具即为纯装饰的正面样例。
3. **规则落表、坐标落场景**：`MapObjectSpec` 表只定义「类型与参数」，具体坐标仍由各 Builder 的静态表给出；避免运行时 `FindObjectsByType` 之外再引入第二套查找。
4. **拓展只增内容层，不动碰撞层**：动态生成只改 `Interaction / TriggerGuide / Decoration` 与 `MapInteractionTarget.SetActive`，绝不改 `Collision`。
5. **ID 稳定**：`objectId / locationId / spawnPointId / anchorId` 全用稳定字符串；跨场景只传 `spawnPointId`，不传世界坐标（存档的 `playerX/playerY` 是唯一例外）。

---

## 3. 统一坐标系与排序带（参数表）

| 项 | 统一值 | 说明 |
| --- | --- | --- |
| 逻辑单位 | 1 u = 1 Unity world unit ≈ 0.89 m | 沿用 `FurnitureSpec_v1` |
| 尺寸网格 | **0.125 u**（8 px @64PPU） | 家具宽高必须 8 的倍数 |
| 落位网格 | **0.25 u**（16 px @64PPU） | 所有 `bounds.center.x / bounds.min.y` 对齐；与 Club 现有断言一致 |
| 标准 Zone | **24×16 u = 384 u²**（整图派）；Home 大厅型 **26.11×13.5 u = 352.69 u²** | 一场景 1–4 Zone |
| 主角基准 | 视觉 2.0 u；碰撞 0.425×1.0656（Home）/ 0.4688×1.0938（其余）；脚底 −0.9375 | 改尺寸必须 PPU + 碰撞同步改 |
| 相机 | ortho 8（标准）/ 9.25（Home）；16:9 可见宽 28.44 u / 32.89 u | `MapCameraController.smoothTime = 0.08` |

**排序带（不新增 Sorting Layer，只把 order 值收敛为带）**

| 带 | 语义 | Tilemap 派 order | 整图派 order |
| --- | --- | --- | --- |
| Background | 地板 / 墙 / 踢脚 / 墙顶 | 0 / 5 / 6 / 8 | −1000（整图底图） |
| Decoration | 墙面件、挂画、窗帘 | 10 | Y-Sort 之下 |
| **Flat** | 地毯、地垫（可踩，**禁止碰撞**） | **12** | 700 段 |
| FurnitureBase | 家具底座 | 15 | Y-Sort |
| Props | 家具主体、可交互物 | 22 | Y-Sort |
| Character / Dynamic | 玩家、NPC、可交互物 | `1000 − round(y×100)` | 同左，`sortYOffset = −extents.y + 0.05` |
| AbovePlayer | 静态前景遮挡 | 现为 40 → **统一 2000** | 2000（图书馆已是 2000） |
| Interaction / UI | 交互标记、提示、TriggerGuide | 2500 | 2500 |

> 迁移说明：把 Tilemap 派的 `AbovePlayer` 从 40 提到 2000 是**渐进项**，只在重建某场景时随批处理；在此之前不得与 Y-Sort 的 1000 段混用于同一场景。遮挡淡出参数保持 0.45 / 8 / (0.15, 0.1)。

---

## 4. 物件类型划分

### 4.1 三维分类标准

| 维度 | 取值 | 判定标准 |
| --- | --- | --- |
| **功能类（Class）** | `Functional`（活动 / 对话 / 商店 / 战斗 / 传送）、`Stateful`（有次数、时段、解锁条件）、`Decorative`（纯视觉）、`Structural`（墙 / 门洞 / 隔断 / 碰撞壳） | 有 `contentRef` 或 `interactionType` → Functional；有 `Collider2D` 无内容 → Structural；无交互无碰撞 → Decorative；`isExitPortal` → 传送（Functional 子类） |
| **占位（Footprint）** | `Ground` / `Wall`（不占地面）/ `Flat`（可踩）/ `Overhead`（前景遮挡）/ `Portal` / `None` | 决定碰撞与排序带 |
| **层级（SortBand）** | 见 §3 排序带 | 决定 `sortingOrder` 与 Y-Sort 参与方式 |

功能类与现有枚举的映射（**不新增枚举值**，只补分派）：

| 功能类 | `MapInteractionType` | 内容引用 | 执行现状 |
| --- | --- | --- | --- |
| 活动物 | `LocationAction` | `fallbackActivity : ActivityData` | ✅ 已接 |
| 对话 / NPC | `Dialogue` | `dialogue + npc` | ⚠ 分派未接 |
| 商店 / 扭蛋 | `Shop` / `MiniGame` | `locationAction.linkedShopId` / `linkedMiniGame` | ⚠ 分派未接；买卡系统本身未实现 |
| 考试 / Boss | `CardBattle` / `Boss` | `linkedChallenge` | ⚠ 分派未接 |
| 门 / 出口 / 地点入口 | `EnterLocationScene` / `ReturnToMainUi` | `targetSceneName + targetSpawnPointId` / `destinationId` | ✅ 已接 |

### 4.2 `MapObjectSpec` 属性定义（新增一张 SO 表，不新增运行时框架）

| 字段 | 类型 | 默认 / 取值 | 对应现有字段 |
| --- | --- | --- | --- |
| `objectId` | string | 稳定 ID，如 `study_desk_main` | `MapInteractionTarget.interactionId` |
| `class` / `footprint` / `sortBand` | enum | 见上 | — |
| `anchor` | Vector2 | **底边中心**，0.25 u 网格 | `DecorSpec(x,y)` |
| `sizeU` | Vector2 | 0.125 u 倍数 | `SceneProportionValidator` 尺寸上限 |
| `collider` | enum + size/offset | `None / Box / Composite`；Flat 强制 None | `BlockingCollider` |
| `interactionRange` | float | `clamp(max(sizeU)×0.55, 0.75, 2.5)` | 同名字段 |
| `priority` | int | 活动 8–9 / NPC 7 / 门 10 / 出口 20 / 装饰 0 | 同名字段 |
| `requireFacing` | bool | 普通 true；门与出口 false | 同名字段 |
| `contentRef` | SO 引用 | `fallbackActivity / dialogue / npc / linkedChallenge` | 现有组件字段 |
| `timeCost / maxUsesPerStage` | int | 1 / 1；门与出口 0 / 不限 | `consumeTimeOnInteraction` / `unlimitedUses` |
| `appearConditions / unlockKey` | 条件 | 见 §7.2 | `EventConditionData` / `unlockConditionKey` |
| `stateVisual` | bool | Functional = true | `MapInteractionStateVisual` |
| `decorGroup / densityWeight` | string / float | 组内 ≤0.5 u，组间 ≥1.5 u | 新增，仅 Editor 用 |

> 分类判定规则写死一条：**装饰物不得挂 `MapInteractionTarget`；`Flat` 不得有碰撞；`Portal` 不消耗时间、不计次数**。这三条可直接进布局校验器。

### 4.3 交互参数统一表

| 物件 | 半径 | priority | requireFacing | 耗时 | 次数 |
| --- | ---: | ---: | --- | --- | --- |
| 普通活动物 | `clamp(max(sizeU)×0.55, 0.75, 1.25)` | 8 | true | 1 | `maxUsesPerStage=1` |
| 大型设施（≥2 u） | 1.45–2.0 | 9 | true | 1 | 1 |
| NPC / 对话 | 1.1 | 7 | true | **0** | 不限 |
| 房间门 `RoomDoor` | 1.6 | 10 | false | 0 | 不限 |
| 地图出口 / 地点入口 | 1.45 | 20 | false | 0 | 不限 |
| 装饰物 | — | 0 | — | — | — |

其他保持不变：朝向阈值 0.55、按键 E/Space/Return、确认态 `requireConfirmForActivities = true`、结果提示 2.2 s、门 `armDelay = 0.35 s`。

---

## 5. 摆放规则

### 5.1 分布逻辑：三带 + 三区 + 一通道

```text
┌──────────────── 边墙带 wallBand = 1.5 u ────────────────┐
│  [功能区 A]        [主通道 ≥2.5 u]        [功能区 B]      │
│  主交互 + 装饰组    全程禁止占位           主交互 + 装饰组  │
│                                                          │
│  [角落绿植]        [3×3 u 空场]           [功能区 C]      │
└──────────────────── 门 / 出口 ──────────────────────────┘
```

1. **结构先行**：先定墙、门洞、碰撞壳与 `CameraBounds`，再定通道，最后放物件。顺序不可反（`HomeRoomsBuilder` 加厚墙时连锁改 5 处的教训）。
2. **功能区**：每 Zone 3 个功能组，每组 **1 个主交互物 + 0–1 个次交互物 + 1 个装饰组**；功能组沿边墙带布置，不落中场。
3. **交互物间距**：中心距 `D_min = max(2.0 u, r_i + r_j + 0.5 u)`，防止两个触发圈重叠导致提示在 `priority` 相近时来回跳。
4. **出生点**：与所有门触发区 AABB 不相交，且 `distance(spawn, exit) > r_exit + 0.1`；落地后 `facingDirection` 指向房内。
5. **装饰以「组」为单位**：沙发组 = 沙发 + 茶几 + 地毯 + 边几；大:中:小 = **3:2:1**；组内间距 ≤0.5 u，组间 ≥1.5 u；墙面件不占地面面积；角落绿植只做组间填充。

### 5.2 密度控制（三条硬指标）

| 指标 | 目标 | 上下限 | 依据 |
| --- | --- | --- | --- |
| 交互点密度 | **3–5 个 / Zone** | ≥3，≤7 | 现有 Builder 下限 ≥3、Club 最终 7；实测厨房 1、卧室 2 属偏低 |
| 单位面积密度 | **0.8–1.3 个 / 100 u²** | — | 3–5 ÷ 384 u²；Home 352.69 u² 时 3–5 个 ≈0.85–1.42，取上限 5 |
| 同屏可触发数 | **≤3 个** | — | 半径 ≤2.0 u + `D_min ≥2.0 u` 推导；避免提示抖动 |
| 装饰覆盖率 | **8% ±2%** 可走区 | 6%–10% | `FurnitureSpec_v1.md`：28.2 u²/间、四房合计 112.8 u² |
| 装饰件数 | Home 四房 **57 件**（16/15/14/12） | — | 同上 §6.2，现状 27 件 / 73.64 u² |
| 留白 | 主通道 ≥2.5 u + 至少 1 块 **3×3 u** 空场 | — | 出生、转向、战斗演出需要 |

> 覆盖率口径：**去重叠后的地面投影面积**，墙面件与 Flat 地毯（可踩）计入「视觉密度」但不计入「碰撞占用」；这两本账分开记。

### 5.3 层级与碰撞

- 排序带见 §3；所有可交互物与家具参与 Y-Sort，锚点取**底边**（`sortYOffset = −extents.y + 0.05`），隔断墙 `−0.15`。
- 遮挡者盖住玩家时淡出到 0.45（8/s），`AbovePlayer` 统一 2000 之后才生效于 Tilemap 派。
- 碰撞三条：① 结构物 → `BoxCollider2D` 或 Tilemap Composite（各场景沿用现状，不互转）；② 交互物 → `BlockingCollider` + `InteractionTrigger`，触发器 ≤5.2×3.2 u；③ 装饰物 → 默认无碰撞，仅 ≥1 u² 的大件给碰撞且不得侵入主通道；`Flat` 强制无碰撞。

### 5.4 布局校验器（扩展现有 `SceneProportionValidator`，不另起新框架）

新增菜单 `Tools/Student Growth/Maps/Validate Map Layout`，输出 PASS/FAIL + CSV（复用 `RoomLayoutDump` 的导出口径）。8 项：

1. 落位 0.25 u 网格、尺寸 0.125 u 网格；
2. 主通道 ≥2.5 u 无占位；
3. 交互点 3–7/Zone、单位面积 0.8–1.3/100 u²；
4. 任意两交互物 `D ≥ D_min`；
5. 出生点避门（AABB + 距离）；
6. 装饰覆盖率 8%±2%、件数达标；
7. 触发器 ≤5.2×3.2 u；
8. 无装饰物挂 `MapInteractionTarget`、无 Flat 带碰撞、无 Portal 消耗时间。

---

## 6. 具体设计场景（参数落地示例）

> 下列坐标为**方案建议值**（底边中心，单位 u），不是现状实测值；落地前须与 `HomeRoomsBuilder` 现有 `PropSpec / DecorSpec` 逐项对齐，且执行重建菜单会覆盖手改场景，需先备份。

### 场景 A：家·书房 `HomeStudyRoomScene`（Home 口径，验证「摆放 + 密度」）

现状：交互点 3、家具 6 件、覆盖率 4.94%（缺口 +10.8 u²），目标 14 件 / 8%。

| 区 | 物件 | `sizeU` | 建议 anchor (x, y) | 类型 | 半径 / priority | 排序带 |
| --- | --- | --- | --- | --- | --- | --- |
| 通道 | 主通道 `x ∈ [−1.25, 1.25]` | 宽 2.5 | 全程空 | — | — | — |
| A 学习区（北） | `desk_main` | 2.00×1.00 | (−4.00, +4.50) | Functional / Ground | 1.10 / 8 | Props + Y-Sort |
| A | `chair_desk`（装饰） | 0.75×0.88 | (−4.00, +3.20) | Decorative / Ground | — / 0 | Props |
| A | `desk_lamp`（桌面叠层） | 0.25×0.50 | 书桌左上角 | Decorative / None | — / 0 | Props |
| B 阅读区（东） | `bookshelf_tall` ×2 | 1.00×2.25 | (+9.50, +3.00) / (+10.75, +3.00) | Functional / Ground | 1.25 / 8 | Props + Y-Sort |
| B | `bookshelf_narrow` | 0.62×1.88 | (+12.00, +3.00) | Decorative | — / 0 | Props |
| B | `whiteboard`（墙面） | 1.50×0.75 | E 墙，不占地面 | Decorative / Wall | — / 0 | Decoration 10 |
| C 休息区（西南） | `rug_small`（Flat） | 2.50×1.75 | (−8.50, −3.00) | Decorative / Flat | 无碰撞 | Flat 12 |
| C | NPC 对话点 | 0.5×0.5 | (−9.00, −2.00) | Functional / None | 1.10 / 7 | Character Y-Sort |
| 门 | `RoomDoor` | 2.0×1.5 | 南墙既有门洞 | Portal | 1.60 / 10 | AbovePlayer |
| 出生 | `spawn_from_living` | — | 距门 >1.70 | — | — | — |

- 交互点合计 4（书桌、书架、NPC、门）→ 4 ÷ 352.69 = **1.13 个/100 u²** ✅；`D_min` 全部 ≥2.0 u ✅。
- 装饰补齐按 `FurnitureSpec_v1` §6.3 书房 +8 件（书桌、椅、书架×2、窄书架、文件柜、台灯、白板、书堆×2、纸篓），地面投影约 +10.8 u² → 8% ✅。
- 视觉冲突预警：`FurnitureSpec_v1` §7 已实测家具 C\* 22.7 vs 地面 38.0，色温不一致；该房间补齐前建议先按方案 A（压明度到 L\*44–58 + 每件加 1 圈 AO 投影）处理，否则密度达标但会「发灰」。

### 场景 B：商店 `ShopMapScene`（Tilemap 口径，验证「类型划分 + 拓展前置」）

现状：交互点 3、8 层 Tilemap、出口半径 2.2；**买卡系统未实现**（V0.4 缺口）。

| 物件 | 类型 | 参数 |
| --- | --- | --- |
| 货架 ×3 排（北/西/东墙） | Structural + Decorative | 每排 3.00×0.75 u，贴 `wallBand=1.5 u`，中央留 2.5 u 通道 |
| 柜台 | `Shop` | 半径 1.25 / priority 9 / 不耗时、不计次 |
| **卡柜（新增）** | `Shop` + `linkedShopId` | 半径 1.25 / priority 9；**前置条件：补 `MapInteractionController.TryInteract` 的 Shop 分派** |
| 扭蛋机 | `MiniGame` | 半径 2.0 / priority 9；同样需补分派 |
| 出口 | Portal | 半径统一 1.45（现 2.2）/ priority 20 |

- 层级：Ground 0 / Wall 5 / FloorTrim 6 / WallTop 8 / FurnitureBase 15 / Props 22 / AbovePlayer 40（迁移前保持，迁移后 2000）/ Interaction 2500。
- 结论：**类型划分不能只停在表上**——8 种 `MapInteractionType` 有 5 种未接分派，任何「新增物件类型」的验收都必须包含分派补线，否则物件能显示、按 E 只回「尚未接入」。

### 场景 C：公园 `ParkMapScene`（整图口径，验证「动态生成」）

现状：22 项 `FacilityPlacements` 固定坐标表、5 个交互点、半径 1.45/1.5、纯 `BoxCollider2D`、背景 −1000。

- 预置 **6 个事件锚点**（从现有 22 项设施位置里选，如长椅 ×2、踏石、树荫、WC 旁、公告栏），每个带 `anchorId / unlockKey / appearConditions / weight / sizeU`。
- 每日（或每阶段）按条件筛选后**最多激活 2 个**事件点，写 `locationFlags`；生成只改 `Interaction / TriggerGuide` 层标记与 `MapInteractionTarget.SetActive(true)`，**不动 `Collision` 与设施坐标**。
- 种子 `seed = FNV1a($"{stageId}:{day}:{locationId}:{anchorId}")`，用 `System.Random(seed)`；禁止 `UnityEngine.Random`，保证读档后可复现（当前 `locationFlags` 无写入点，需先补）。
- 动态点遵守同一套规则：半径 1.45、priority 9、与既有交互物 `D ≥ 2.0 u`、每 Zone 动态 ≤2 个、每 100 u² ≤0.5 个。
- 用途：补 V0.6 的支线任务 / 隐藏结局（两者当前均未实现），不改动主循环地形。

---

## 7. 地图拓展机制

### 7.1 范围扩展：Scene → Zone 两级

- **Zone** = 一个逻辑矩形（标准 24×16 u，Home 大厅型 26.11×13.5 u），带独立 `CameraBounds`、`defaultSpawnPointId`、交互点集合与 `decorGroup` 集合。
- 单 Scene 最多 **4 个 Zone**、总可走面积 ≤ **1536 u²**；Zone 间用 `RoomDoor / SceneDoor` 衔接，唯一契约是 `spawnPointId`（`RoomDoorRouter` 0.18 s 变黑 / 0.25 s 恢复）。同 Scene 内换 Zone 可只做相机平移（`MapCameraController` 已有 clamp + smoothTime 0.08）。
- **三种扩展形态与选择判据**：

| 形态 | 做法 | 何时用 | 成本 |
| --- | --- | --- | --- |
| ③ 视觉换肤 | 只换底图 / 装饰组 / 时段光照，碰撞与交互不变 | 新增内容 <3 个交互点（如期末考期间的教室） | 1 份 decorGroup 表 |
| ① 同 Scene 加 Zone | 复用场景壳，加一个 Zone + 1 扇门 + 1 个 spawn | 3–8 个交互点 | 1 个 Zone 配置，不新增 Build Settings 条目 |
| ② 新建 Scene | 完整场景 | ≥8 个交互点，或需独立 BGM / 时段 / 相机口径 | 1 Scene + 1 行登记 + 1 份 `MapLayoutSpec` |

- **登记表收敛（关键）**：把 `StageMapData.locations[].sceneName` 定为唯一真源，条目结构直接复用已有的 `LocationSceneBinding`（`locationId / sceneName / defaultSpawnPointId / returnSpawnPointId`）；把 `MvpSampleDataFactory` 三份 switch、`LocationSceneRouter.IsLatestMapLocation` 白名单、`SceneTransitionManager.ResolveDisplayName` 的显示名改为从登记表读取。目标：**新增地图从改 5 处降到 1 行登记 + 1 个 Scene + 1 份布局表**。`ContentHealthAudit` 已有「归不到任何地点的场景视为悬空」的检查，正好当验收。
- 新地图准入闸门：≥3 个交互点、≥1 条 `availableActivities`、通过 §5.4 布局校验、`spawnPointId` 唯一、已进 Build Settings。

### 7.2 区域解锁：条件注册表 + 事件标记

- 保留 `unlockConditionKey` 字符串，但把取值扩成**注册表**（解析集中在 `StageMapLocationAvailabilityService.ResolveStatus`）：

| key 形式 | 含义 | 现有支持 |
| --- | --- | --- |
| `stage_02_or_later` / `stage_03_or_later` | 阶段排名 | ✅ 已有 |
| `flag:<flagId>` | `locationFlags` 事件标记 | ❌ 待补（字段在存档里，无写入点） |
| `stat:<statKey>:>=<value>` | 学生属性 | 部分（`EventConditionData` 已有，未接入 key） |
| `npc:<npcId>:>=<value>` | 好感度 | 部分（同上） |
| `activity:<activityId>:completed` | 活动完成 | ❌ |
| `day:>=<n>` | 日期 | ❌ |

- 新增 `RewardType.UnlockLocation`（**追加在枚举末尾，索引 14**；枚举按序号序列化，插中间会毁掉存量资产），走 `RewardResolver.AddUnique` → `unlockedLocationIds` → `MapLocationPortal.ApplyStatus`；同时补 `locationFlags` 写入服务与 `EventFlag` 条件求值。按 AGENTS.md §22，改完要跑 `Rebuild Save Content Catalog` + `运行内容体检`。
- 状态机沿用 `StageMapLocationStatus`：`Hidden`（隐藏）→ `Locked`（可见、灰、显示具体 `lockedReason`）→ `ComingSoon`（预告）→ `Unlocked` → `Completed` / `Disabled`。把现有占位的「功能开发中。」换成条件文本，例如「需要第 3 学段」。
- 解锁节奏参数：stage1 开放 3 个地点（Home / School / Shop），stage2 开放 Library / Park，stage3 开放 Club；`sortOrder` 步长 **10**（现有 0/10/…/50，新地点追加 60、70）；每个新地点解锁时必须带 ≥3 个交互点，否则不给 Unlocked。
- 注意现状偏差：`MvpSampleDataFactory` 里 6 个地点 `unlockedByDefault` 全为 true，只有社团靠 `stage_03_or_later` 在阶段地图上锁；方案不推翻现状，只把「阶段地图显示状态」与「真实进入权限」两本账对齐。

### 7.3 动态生成：三层分离

```text
Static     壳 / 墙 / 门洞 / Collision / CameraBounds   编辑器期固定，运行时只读
SemiStatic 家具 / 装饰组 / 交互物静态锚点            按 MapObjectSpec 表由 Builder 生成
Dynamic    事件点 / 临时 NPC / 掉落标记              运行时按 seed + 条件从锚点池激活
```

- 规则：Dynamic 只改 `Interaction / TriggerGuide / Decoration` 层与组件 `SetActive`；不改 `Collision`、不新建 Scene、不新建交互框架（复用 `MapInteractionTarget` + `MapInteractionFlowController`）。
- 密度上限：每 Zone 同时 ≤2 个动态点、≤0.5 个/100 u²；与静态点仍满足 `D_min`。
- 种子可复现且写进存档（`locationFlags` 或新增 `dynamicAnchorState`），读档后重新激活同一组点。
- 衔接：动态点必须有稳定 `anchorId` 与 `objectId`，提示文本走 `MapInteractionPromptFormatter`，完成状态走 `actionUseCount`，解锁走 §7.2 的 `flag:` 条件——**不新增第四条状态链路**。

### 7.4 落地顺序（每阶段都可独立验收）

| 阶段 | 内容 | 验收 |
| --- | --- | --- |
| 0 | 本方案确认（纸面） | 用户确认 A/B/C 三个决策点 |
| 1 | `MapObjectSpec` 表 + §5.4 校验器（**不改现有场景**） | 现有 11 场景跑校验，输出差异清单，0 error |
| 2 | 书房 / 客厅试点：装饰补到 8%、交互点补到 3–5 | `Dump Room Layout` CSV + `Capture Room Screenshot` 对照图 |
| 3 | 登记表收敛 + 解锁条件注册表 + 1 个 Zone 试点 | 新增 1 个地图只改 1 行登记；解锁状态与存档一致 |
| 4 | 动态事件点（需先补 `locationFlags` 写入与 UnlockLocation 奖励） | 同 seed 读档复现；支线 / 隐藏结局闭环 |

**明确不做**：不新增 Sorting Layer；不统一 / 不改现有素材 PPU、Filter Mode、`.meta` GUID；不整体重建旧场景；不复活 `LocationActionData`（继续用 `fallbackActivity`）；不引入第三方程序化地图框架；不改 8 种 `MapInteractionType` 的枚举序号。

---

## 8. 待用户确认的决策点

- **A. 统一口径**：① 以 Home 四房间口径（64 PPU / 8 px 尺寸网格 / 0.25 u 落位 / BoxCollider / Y-Sort）作为**未来新地图唯一标准**，Tilemap 派只保留兼容（推荐，与 `FurnitureSpec_v1` 一致）；② 以 Tilemap 派（16 PPU / 1×1 Grid / Composite）为标准；③ 三套并存，只加校验器不统一。
- **B. 密度目标**：交互点 3–5/Zone（推荐，匹配现有 ≥3 断言）还是 5–7（更热闹但提示竞争）；`FurnitureSpec_v1` 的 8% 覆盖率是否升为硬指标（进校验器 FAIL 条件）。
- **C. 拓展优先级**：先「登记表收敛 + 区域解锁」（降低新增地图成本）／先「书房 + 商店试点」（先验证摆放规则）／先「公园动态事件点」（补 V0.6 支线与隐藏结局）。
- **D. 文档归属**：确认后是否把本稿整理进 `Docs/` 并走任务分支（当前工作区有未提交角色序列帧，按你的要求**暂不提交**）。

---

## 9. 证据索引（本稿数值出处）

| 结论 | 文件 |
| --- | --- |
| 11 场景 / 只有 Default Sorting Layer | `ProjectSettings/EditorBuildSettings.asset`、`ProjectSettings/TagManager.asset` |
| 三套 PPU / 层 order / 相机 ortho / 碰撞实现 | `Assets/Editor/StudentGrowth/NewArtIndoorMapBuilder.cs`、`HomeRoomsBuilder.cs`、`SchoolMapSceneBuilder.cs`、`ParkMapSceneBuilder.cs`、`ClubRoomSceneFinalizer.cs`、`Assets/Editor/SceneProportionValidator.cs` |
| 交互半径 / priority / 朝向 / 8 种类型只接 3 种 | `Assets/Scripts/StudentGrowth/Map/MapInteractionPoint.cs`、`MapInteractionTarget.cs`、`PlayerFacingInteractor.cs`、`RpgPlayerController.cs`、`MapInteractionController.cs`、`MapFacingInteractionUtility.cs` |
| Y-Sort / 遮挡淡出 | `Assets/Scripts/StudentGrowth/Map/MapObjectYSorter.cs`、`MapSpriteOcclusionFader.cs` |
| 时间 / 每日结算 / 提示 | `Assets/Scripts/StudentGrowth/Flow/LocationActionExecutor.cs`、`TimeSystem/TimeActionController.cs`、`Map/MapInteractionFlowController.cs`、`UI/Map/MapInteractionPromptFormatter.cs` |
| 解锁 / 存档 / 空系统 | `Assets/Scripts/StudentGrowth/Map/StageMapLocationAvailabilityService.cs`、`Save/SaveModels.cs`、`LocationDefinitions.cs`、`Scene/SceneTransitionController.cs`、`Enums.cs`、`RewardResolver.cs` |
| 8% 覆盖率 / 57 件 / 64PPU 家具规范 | `Docs/FurnitureSpec_v1.md` |
| 摆放约束与环境事实 | `AGENTS.md` §20.4 / §20.5 / §21.2 / §22 |
| 当前工作区状态（未提交） | `Docs/handoff-20261113-155759.md` |
