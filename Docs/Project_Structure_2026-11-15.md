# 项目结构分析报告

检查时间：2026-11-15（UTC+08:00）

检查基线：`main` @ `da04070c`（2026-11-08，从 `origin` = `game.git` 快进拉取后的状态，共 385 个提交，最早提交 2026-09-07）

检查方式：只读静态分析——目录遍历、文件计数、行数统计、`grep` 核对。**本次没有打开 Unity Editor，没有检查 Console，没有进 Play**，所有"能否运行"类结论都不在本报告范围内。

检查范围：仓库根目录、`Assets/`、`Packages/`、`ProjectSettings/`、`Tools/`、`Docs/`。

---

## 1. 执行摘要

- **项目定位**：Unity 6000.4.6f1 的 2D 像素风学生成长模拟游戏（地图探索 + 场景交互 + 卡牌战斗 + 多结局）。
- **代码规模**：`Assets/Scripts` 224 个 `.cs`、54,376 行；`Assets/Editor` 另有 37 个、14,053 行；测试 54 个文件、7,211 行（EditMode 53 / PlayMode 1）。
- **代码组织**：全部运行时代码在单一命名目录 `Assets/Scripts/StudentGrowth/` 下，按系统分 20 个子目录，由 `StudentGrowth.Runtime.asmdef` 统一编译。
- **场景**：Build Settings 13 个场景——主菜单、阶段地图、6 个地点地图、家的 4 个房间、1 个 `SampleScene`。
- **内容资产**：卡牌 31、结局 6、NPC 3、对话 10、地点活动/事件类资产 17。
- **结构上最突出的三个问题**：
  1. 根命名空间目录下还平铺着 32 个脚本（9,944 行），其中 `StudentGrowthMvpRuntimeUi.cs` 单文件 4,795 行。
  2. 编辑器脚本分散在两处（`Assets/Editor/` 与 `Assets/Scripts/StudentGrowth/Editor/`），场景构建器大多在前者、少数在后者。
  3. 仓库里有较多非运行内容：`_parked_art_20261028/`（46 MB，3,815 个文件）、`Assets/_Recovery/`、30 个场景备份、根目录的临时 PNG 与日志。
- **与 `AGENTS.md` 的出入**：`AGENTS.md` §3 和 §5 写"商店买卡未实现（全工程无相关代码）"，但当前代码里已有 `ShopPurchaseService.TryPurchaseCard` 与 `ShopCardPurchaseTests`。`AGENTS.md` 的状态快照停在 2026-10-29，需要更新（详见 §9）。

---

## 2. 仓库根目录

| 路径 | 体积 | 文件数 | 是否入库 | 说明 |
| --- | ---: | ---: | --- | --- |
| `Assets/` | — | — | 是 | Unity 资源主目录，见 §3 |
| `Packages/` | — | — | 是 | `manifest.json`、`packages-lock.json`、嵌入包 `mcp-unity` |
| `ProjectSettings/` | — | — | 是 | Unity 工程设置 |
| `Docs/` | 68 MB | 285 | 是（部分日志被忽略） | 设计文档、交接文档、进度报告、验证截图 |
| `Tools/` | 9.2 MB | 176 | 是 | Python / PowerShell 工具脚本，见 §7 |
| `ScriptCodeDocs/` | 2.7 MB | 22 | 是 | 早期项目规划、架构图、维护建议 |
| `LoacalPackage/` | 2.6 MB | 582 | 是 | 本地包 `com.seanba.super-tiled2unity`（目录名拼写为 `Loacal`） |
| `_parked_art_20261028/` | 46 MB | 3,815 | 是 | 2026-10-28 从 `Assets/Art` 移出的停放素材，Unity 不导入 |
| `.github/` | 17 KB | 5 | 是 | Issue / PR 模板 |
| `Builds/` | 420 MB | 472 | 否 | 本地打包产物（`P3`、`P4`） |
| `Library/` `Temp/` `Logs/` `UserSettings/` | — | — | 否 | Unity 本地缓存 |
| `.git/` | 210 MB | — | — | 版本库 |

根目录散落文件：

- 规格与规范：`AGENTS.md`（57 KB）、`README.md`、`CONTRIBUTING.md`、`CODE_OF_CONDUCT.md`、`LICENSE`、`CODEX_GAME_SPEC_STAGE_MVP.md`、`CODEX_GAME_SPEC_STAGE_V2_SCENE_OPTIMIZATION.md`、`boss_challenge_ui_optimization.md`。
- 美术提示词与需求：`人物图片_二创像素美术提示词库.md`、`卡牌图片_二创像素美术提示词库.md`、`非卡牌非人物_二创像素美术需求文档.md`。
- 清理记录：`_cleanup_manifest_20261022.txt`。
- 本地未入库的残留：约 15 个 `*.log`（5 月的场景重建日志）、11 个 `codex_tmp_*.png`、`ParkScene_Complete.png`（3 MB）、约 130 个 `*.csproj`。

Git 跟踪文件总数：10,162。

---

## 3. `Assets/` 顶层

| 目录 | 体积 | 文件数（不含 `.meta`） | 内容 |
| --- | ---: | ---: | --- |
| `Art/` | 121 MB | 1,575 | 美术素材，见 §6 |
| `Scenes/` | 16 MB | 44 | 场景与场景备份，见 §5 |
| `Resources/` | 14 MB | 236 | 运行时按路径加载的数据、图片、音效 |
| `Settings/` | 3.8 MB | 4 | URP 2D 渲染设置与场景模板 |
| `Scripts/` | 3.0 MB | 226 | 运行时脚本 + 一部分编辑器脚本，见 §4 |
| `Tiles/` | 2.9 MB | 108 | Tile 资产 |
| `Prefabs/` | 1.8 MB | 16 | 预制体 |
| `_Recovery/` | 902 KB | 6 | Unity 崩溃恢复出的 6 个场景，属残留 |
| `Editor/` | 819 KB | 38 | 编辑器脚本（场景构建器、验证器、AgentBridge） |
| `Tests/` | 552 KB | 56 | EditMode / PlayMode 测试 |
| `Plugins/` | 383 KB | 16 | `AssetUsageDetector` |
| `Animations/` | 199 KB | 28 | 动画 clip 与 controller |
| `Data/` | 149 KB | 23 | ScriptableObject 数据（结局、各地点活动） |
| `Docs/` | 139 KB | 14 | 早期的地图构建报告与编辑指南 |
| `TilePalettes/` | 65 KB | 2 | Tile 调色板 |
| `Deprecated/` `Audio/` `Shaders/` `UI Toolkit/` `ProjectSettings/` | 各 < 50 KB | 各 1 | 零散内容 |

程序集定义（6 个）：

| asmdef | 位置 |
| --- | --- |
| `StudentGrowth.Runtime` | `Assets/Scripts/StudentGrowth/` |
| `StudentGrowth.Editor` | `Assets/Scripts/StudentGrowth/Editor/` |
| `StudentGrowth.EditMode.Tests` | `Assets/Tests/EditMode/` |
| `StudentGrowth.PlayMode.Tests` | `Assets/Tests/PlayMode/` |
| `SettingsVerification.Editor` | `Assets/Editor/SettingsVerification/` |
| `AssetUsageDetector.Editor` | `Assets/Plugins/AssetUsageDetector/Editor/` |

`Assets/Editor/` 下除 `SettingsVerification` 外没有 asmdef，落在默认的 `Assembly-CSharp-Editor`。

---

## 4. 脚本结构（`Assets/Scripts/StudentGrowth/`）

### 4.1 各目录规模

| 目录 | 文件数 | 行数 | 职责 |
| --- | ---: | ---: | --- |
| （根目录平铺） | 32 | 9,944 | MVP 时期的核心：玩家状态、活动、奖励、卡组、阶段、结局、枚举、数据定义、运行时总 UI |
| `UI/Map/` | 23 | 12,580 | 地图 HUD、提示条、确认框、商店、扭蛋、任务手账、功能侧栏、阶段报告 |
| `Editor/` | 14 | 5,968 | 内容体检、卡表生成、UI 预制体生成、主题审计、`HomeMapSceneBuilder` |
| `Map/` | 35 | 5,369 | 玩家移动、朝向交互、交互流程、门与传送、相机、Y 排序、各地点活动数据类 |
| `Battle/` | 24 | 2,151 | 战斗引擎、编译器、快照、结算、卡池、内容校验 |
| `Dialogue/` | 4 | 2,051 | 对话数据、运行器、对话视图、送礼选择 |
| `Settings/`（含 4 个子目录） | 20 | 3,544 | 设置仓库与服务，分音频 / 显示 / 输入 / UI |
| `Inventory/` | 3 | 1,582 | 背包模型、控制器、面板 |
| `UI/Components/` | 7 | 1,388 | `PixelButton`、`PixelPanel`、`PixelText`、Toast、入场与悬停动效 |
| `Scene/` | 7 | 1,277 | 淡入淡出、地点到场景的路由、房间门路由、出生点 |
| `UI/StageHub/` | 5 | 1,263 | 阶段地图的地点节点、信息面板、选择控制器 |
| `Pause/` | 10 | 1,262 | 主菜单、暂停菜单、应用运行时、退出、恢复界面 |
| `Save/` | 13 | 1,058 | 存档编解码、槽位仓库、缩略图、读档后管线、流程服务 |
| `Story/` | 2 | 1,019 | 开场过场动画 |
| `UI/Battle/` | 6 | 933 | 战斗视图、结算视图、战后选卡 |
| `UI/Core/` | 5 | 925 | UI 主题配置、动画辅助、主题审计 |
| `Audio/` | 4 | 438 | BGM、音效播放、UI 点击音 |
| `NPC/` | 5 | 434 | NPC 数据与目录、扭蛋抽取服务 |
| `Flow/` | 1 | 420 | `LocationActionExecutor` |
| `TimeSystem/` | 2 | 371 | `TimeActionController`、`TimeActionState` |
| `Tasks/` | 1 | 360 | `TaskBoardService` |
| `Stage/` | 1 | 39 | `StageReportQueue` |
| **合计** | **224** | **54,376** | |

### 4.2 各系统的关键脚本

| 系统 | 关键脚本 |
| --- | --- |
| 学生状态 | `PlayerState`、`GameSessionState`、`RuntimeStates`、`ValueClampUtility` |
| 活动与奖励 | `ActivityController`、`RewardResolver`、`ItemEffectResolver`、`EventConditionResolver`、`Flow/LocationActionExecutor` |
| 时间 | `TimeSystem/TimeActionController`、`TimeActionState` |
| 阶段与结局 | `StageController`、`EndingController`、`EndingData`、`Stage/StageReportQueue` |
| 地图移动与交互 | `Map/RpgPlayerController`、`PlayerFacingInteractor`、`MapInteractionFlowController`、`MapInteractionTarget`、`MapInteractionPoint`、`FullscreenMapSceneController` |
| 场景切换 | `Scene/SceneTransitionManager`、`LocationSceneRouter`、`RoomDoorRouter`、`FadeController`、`SpawnPoint`，以及 `Map/RoomDoor`、`MapExitPortal`、`MapLocationPortal` |
| 卡牌战斗 | `Battle/BattleEngine`、`BattleCompiler`、`BattleSessionFlow`、`BattleSettlementPlan`、`CardChoiceService`、`CardPoolCatalog`，以及根目录的 `DeckController`、`CardEffectResolver`、`ChallengeController` |
| 商店 | `ShopPurchaseService`（含道具与卡牌购买）、`UI/Map/MapShopView` |
| NPC 与对话 | `NPC/NpcData`、`NpcCatalog`、`Dialogue/DialogueRunner`、`DialogueView`、`GiftPickerView` |
| 扭蛋 | `NPC/CapsuleDrawService`、`CapsulePackData`、`UI/Map/CapsuleView` |
| 背包 | `Inventory/InventoryModel`、`InventoryController`、`InventoryPanelView` |
| 存档 | `Save/SaveLoadService`、`SaveGameCodec`、`SaveSlotRepository`、`SaveModels`、`PostLoadPipeline` |
| 设置 | `Settings/SettingsService`、`SettingsRepository`、`SettingsSnapshot` |
| 主菜单与暂停 | `Pause/MainMenuController`、`PauseMenuCoordinator`、`PauseMenuRuntime` |
| 开场 | `Story/OpeningCutsceneController` |
| 任务 | `Tasks/TaskBoardService`、`UI/Map/MapTaskBoardView`（只读任务手账） |

### 4.3 超长脚本

`Assets/Scripts` 下超过 500 行的脚本有 24 个。最长的 10 个：

| 行数 | 文件 |
| ---: | --- |
| 4,795 | `StudentGrowthMvpRuntimeUi.cs` |
| 2,103 | `Editor/ContentHealthAudit.cs` |
| 1,780 | `Map/MapInteractionFlowController.cs` |
| 1,725 | `UI/Map/MapShopView.cs` |
| 1,636 | `UI/Map/MapFunctionMenuView.cs` |
| 1,485 | `UI/Map/CapsuleView.cs` |
| 1,261 | `Inventory/InventoryPanelView.cs` |
| 985 | `Story/OpeningCutsceneController.cs` |
| 943 | `Editor/HomeMapSceneBuilder.cs` |
| 924 | `UI/Map/FullscreenMapHudView.cs` |

`UI/Map/` 平均每个文件 547 行，是最重的目录。多个 View 超过 1,000 行，与 `AGENTS.md` §6.1"UI 只负责显示和输入"的原则有距离，但本次没有逐个读代码确认其中有多少是规则逻辑、多少是代码构建布局。

### 4.4 编辑器脚本（两处）

| 位置 | 文件数 | 行数 | 内容 |
| --- | ---: | ---: | --- |
| `Assets/Editor/` | 37 | 14,053 | 各地图场景构建器（`HomeRoomsBuilder`、`NewArtIndoorMapBuilder`、`NewArtShopMapBuilder`、`ParkMapSceneBuilder`、`SchoolMapSceneBuilder`、`ClubRoomMapSceneBuilder`、`EditableLibraryMapBuilder` 等）、战斗内容构建与验证（`BattleP1..P4*`）、主菜单构建与验证、截图与布局导出、`AgentBridge/CommandBridge` |
| `Assets/Scripts/StudentGrowth/Editor/` | 14 | 5,968 | `ContentHealthAudit`、卡表与卡池生成器、`MapUiPrefabGeneratorEditorUtility`、`UiThemeAuditEditorUtility`、`HomeMapSceneBuilder` |

场景由构建器整体重建，`AGENTS.md` §20.5 明确写了"手改场景会被覆盖"。

### 4.5 测试

- `Assets/Tests/EditMode/`：53 个测试文件。覆盖活动、战斗（引擎 / P1 / P3 / P4）、卡牌效果、卡组、挑战、结局、存档与暂停、设置、扭蛋、对话送礼、NPC 好感、商店买卡、场景路由、地图交互提示、阶段地图、UI 主题审计等。
- `Assets/Tests/PlayMode/`：1 个测试文件。
- `AGENTS.md` §20.4 与 §21.4 记录：PlayMode `run_tests` 会卡死，batchmode 全量回归起不来。本次没有运行测试。

---

## 5. 场景

### 5.1 Build Settings（13 个，全部启用）

| 序号 | 场景 | 类型 |
| ---: | --- | --- |
| 0 | `StudentGrowth/MainMenuScene` | 主菜单（Play 的入口） |
| 1 | `Maps/SchoolMapScene` | 地点：学校 |
| 2 | `Maps/StageHubMapScene` | 阶段地图（选地点） |
| 3 | `Maps/HomeMapScene` | 旧版家地图 |
| 4 | `Maps/ShopMapScene` | 地点：商店 |
| 5 | `Maps/LibraryMapScene` | 地点：图书馆 |
| 6 | `Maps/ParkMapScene` | 地点：公园 |
| 7 | `Maps/ClubRoomMapScene` | 地点：社团 |
| 8 | `Scenes/SampleScene` | Unity 模板场景 |
| 9 | `Maps/HomeLivingRoomScene` | 家：客厅 |
| 10 | `Maps/HomeBedroomScene` | 家：卧室 |
| 11 | `Maps/HomeStudyRoomScene` | 家：书房 |
| 12 | `Maps/HomeKitchenScene` | 家：厨房 |

### 5.2 不在 Build Settings 里的场景文件

- `Assets/Scenes/StudentGrowth/Maps/Backups/`：30 个场景备份。
- `Assets/_Recovery/`：6 个崩溃恢复场景（`0.unity`、`0 (1).unity` … `0 (5).unity`）。
- `Assets/Settings/Scenes/URP2DSceneTemplate.unity`：URP 模板。

### 5.3 值得注意的两项

- `HomeMapScene`（序号 3）：`AGENTS.md` §21.3 引用 `Docs/ContentHealthReport.md`，判定为"归不到任何地点"的死场景。家的实际玩法在序号 9–12 的四个房间。
- `SampleScene`（序号 8）：Unity 模板场景仍在 Build Settings 中，本次未确认是否有代码引用它。

---

## 6. 数据与美术资产

### 6.1 ScriptableObject 数据

| 位置 | 数量 | 内容 |
| --- | ---: | --- |
| `Assets/Data/StudentGrowth/Endings/` | 6 | 结局：家庭支持、成长完成、兴趣成长、压力恢复、自驱、稳定升学 |
| `Assets/Data/StudentGrowth/New2_0/` | 17 | 各地点活动 / 事件 / 行动：家 4、社团 3、公园 3、商店 3、学校 2、图书馆 2 |
| `Assets/Resources/StudentGrowth/Battle/Cards/` | 31 | 卡牌 |
| `Assets/Resources/StudentGrowth/Battle/Pools/` | 2 | 卡池：`pool_starter`、`pool_reward` |
| `Assets/Resources/StudentGrowth/Battle/P2/`、`P4/` | 8 + 7 | 战斗阶段内容 |
| `Assets/Resources/StudentGrowth/Dialogue/` | 10 | 对话：妈妈 3、店长 3、图书管理员 4 |
| `Assets/Resources/StudentGrowth/NPC/` | 4 | NPC 3（妈妈、店长、图书管理员）+ 扭蛋包 1 |

数据分在 `Assets/Data` 与 `Assets/Resources` 两处：结局和地点活动走场景 / 资产引用，卡牌、对话、NPC 走 `Resources` 路径加载。

### 6.2 预制体（16 个）

- 可交互物（`Interactables/New2_0/`）：床、书桌、餐桌、出口门、衣柜。
- NPC：`New20_FamilyNpcObject`。
- 地图 UI（`UI/Map/`）：`FullscreenMapCanvas`、`FullscreenMapHud`、活动结果、对话、功能侧栏、交互确认、交互提示、商店。
- 阶段地图 UI（`UI/StageHub/`）：地点节点、选择画布。

### 6.3 动画（28 个文件）

| 位置 | 数量 | 说明 |
| --- | ---: | --- |
| `Animations/StudentGrowth/New2_0/HomeMap/` | 15 | 主角 Idle / Walk / Run × 四向 + controller（由 `Tools/build_player_clips.py` 生成） |
| `Animations/StudentGrowth/New2_0/Library/` | 5 | 图书馆 |
| `Animations/StudentGrowth/New2_0/ShopMap/` | 5 | 商店 |
| `Animations/HomeMap/` | 3 | 旧版家地图的旁路产物，场景不引用 |

### 6.4 美术（`Assets/Art/`，121 MB）

| 目录 | PNG 数 | 体积 | 状态 |
| --- | ---: | ---: | --- |
| `New2_0/` | 349 | 49 MB | 现行素材（角色、家具、地块、各地点） |
| `Pixel/` | 146 | 40 MB | 现行 UI 与房间底图（`UI_New`、`Generated`、`Backgrounds`、`Icons`、`FX`） |
| `Tiles/` | 133 | 9.5 MB | Tile 贴图 |
| `StudentGrowth/` | 5 | 6.8 MB | — |
| `Characters/` | 261 | 5.8 MB | 含废案 `ModernInteriors`（`AGENTS.md` §10.1） |
| `Props/` | 320 | 4.0 MB | 道具 |
| `Modern_Interiors/` | 4 | 3.7 MB | 废案 |
| `_Archive/` | 4 | 1.9 MB | 废案 |
| `CardReferences/` `CharacterReferences/` | 各 1 | < 1 MB | 参考图 |
| `CardPixel/` `CroppedObjects/` `Environment/` | 0 | — | 空目录或只有非 PNG 文件 |

`New2_0` 内部：`Tilesets` 107、`Club` 60、`Characters` 58、`Library` 48、`School` 37、`Props` 26、`Park` 13。

`Assets/Resources/StudentGrowth/Art/` 另有卡面 54、立绘 22、Boss 5、状态图标 5；`Assets/Resources/Audio/SFX/` 有音效 68 个（世界 49、UI 11、扭蛋 8）。

`AGENTS.md` §10.1 的素材来源规则仍然适用：新素材只从 `New2_0` 取，UI 与房间底图取 `Pixel`，`ModernInteriors` / `Modern_Interiors` / `_Archive` 不得进入场景。

---

## 7. 工具链与依赖

### 7.1 `Tools/`（60 项）

| 类别 | 代表脚本 |
| --- | --- |
| Unity 控制与编译检查 | `unity_cmd.py`、`ensure_unity.ps1`、`extract_compile_errors.py`、`read_test_results.py` |
| 主角帧与动画 | `build_player_frames.py`、`build_player_clips.py`、`prep_walk_sheet.py`、`prep_walk_frame.py`、`build_walk_refs.py` |
| 房间壳与材质 | `make_rooms.py`、`make_shell_tex.py`、`build_shell_materials.py`、`verify_shell.py`、`calc_walls.py`、`apply_room_thickness.py` |
| 像素素材门控 | `fix_pixel_art.py`、`pixel-art-fixer/`（vendored 第三方库） |
| 图标与道具生成 | `make_icons_batch7.py`、`make_props.py`、`pixel_icon.py`、`make_capsule_machine_72x96.py`、`make_gacha_sfx.py` |
| 公园场景合成 | `compose_park_scene.py`、`extract_park_facilities.py` |
| 一次性探针 | 约 25 个 `probe_*.py`、`debug_south_wall.py` |
| 设置验证 | `SettingsP0a/`、`SettingsVerification/` |

### 7.2 Unity 包（`Packages/manifest.json`）

- 渲染与 2D：URP 17.4.0、2D Animation / Aseprite / PSD Importer / SpriteShape / Tilemap / Tilemap Extras。
- 输入与 UI：Input System 1.19.0、uGUI 2.0.0。
- 第三方（Git 源）：LitMotion v2.0.2、Tri-Inspector、UIEffect、NavMeshPlus、Yarn Spinner v3.2.8。
- 本地包：`com.seanba.super-tiled2unity`（`LoacalPackage/`）。
- 嵌入包：`Packages/mcp-unity`（带本地补丁，升级会被覆盖，见 `AGENTS.md` §20.7.1）。
- 其他：Localization 1.5.13、Newtonsoft Json、Test Framework 1.6.0、Timeline、Visual Scripting。

`com.coplaydev.unity-mcp` 已于 2026-11-05 移除（提交 `chore(mcp): 移除冲突的 com.coplaydev.unity-mcp`），当前 manifest 里只有一条 MCP 通道。

---

## 8. 文档结构（`Docs/`）

| 类型 | 位置 / 命名 | 数量 |
| --- | --- | ---: |
| 进度报告 | `Docs/Project_Status_*.md`、`Docs/Project_Structure_*.md`（本文件） | 3 |
| 交接文档 | `Docs/handoff-YYYYMMDD-HHMMSS.md`（最新：`handoff-20261103-133325.md`） | 19 |
| 完成报告 | `StageHub_Refactor_Completion_Report_*`、`UI_Modernization_Completion_Report_*` | 2 |
| 设计文档 | `DayLoop-Design-*`、`CapsuleGachaDesign-*`、`HomeShell-*`、`DesignAudit-*` 等 | 约 10 |
| 排障记录 | `InputLegacySpamFix-*`、`DoorOverlap-*`、`RoomDoorDirectReturn-*` 等 | 约 5 |
| 审计与体检 | `ContentHealthReport.md`、`UI_THEME_AUDIT_LATEST.md`、`UI_LAYOUT_DUMP.md`、`memory-audit-*` | 4 |
| 美术 | `ArtStyleGuide.md`、`PlayerWalkFrames-*`、`Prompt_*`、`Art/`、`ArtRefs/` | — |
| 验证证据 | `Battle/`（P0–P4）、`SaveLoad/`、`Settings/`、`qa/`、`Screenshots/` | — |

仓库里没有单独的"进度报告"子文件夹，进度报告一直放在 `Docs/` 根目录，本文件沿用这个约定。

另有两处文档目录：`Assets/Docs/`（早期地图构建报告，带 `.meta`，会被 Unity 导入）与 `ScriptCodeDocs/`（早期规划与架构图）。

---

## 9. 版本进度对照

以 `AGENTS.md` §5 的路线为准，结合本次静态核对：

| 版本 | `AGENTS.md` 记录（2026-10-29） | 本次核对（2026-11-15） |
| --- | --- | --- |
| V0.2 地图交互 | 已完成 | 相关脚本、场景、预制体都在；未运行验证 |
| V0.3 多场景切换 | 已完成 | 6 个地点场景 + 4 个家房间都在 Build Settings |
| V0.4 卡牌战斗 | 主体完成，缺商店买卡 | **商店买卡代码已存在**：`ShopPurchaseService.TryPurchaseCard`（普通 50 / 非普通 90 / 稀有 150）+ `ShopCardPurchaseTests`。是否已接入商店界面并可玩，未运行验证 |
| V0.5 成长路线 | 部分完成，缺成长报告界面 | 仍无 `GrowthReport` 相关代码；有 `StageReportView`（阶段报告）；11-05 的提交把状态侧栏升级为四组属性面板并接入结局进度 |
| V0.6 剧情 NPC | 部分完成，缺支线与隐藏结局 | 新增只读任务手账（`TaskBoardService` + `MapTaskBoardView`，11-05）；未发现支线任务（Quest）类 |
| V1.0 完整展示 | 未开始 | 新增卧室开场（`OpeningCutsceneController`，11-03）；主菜单已重做（11-05）；设置系统有 20 个脚本 |

2026-10-29 之后的提交集中在 UI 重构（原型 9 色壳、面板动效、HUD、暂停与存档面板）、开场过场、转场效果、任务手账和主角缩放。

`AGENTS.md` §21.1 的规模数字也已过时：

| 指标 | `AGENTS.md`（10-29） | 本次实测 |
| --- | ---: | ---: |
| `Assets/Scripts` 脚本数 | 214 | 224 |
| `Assets/Scripts` 行数 | 48,750 | 54,376 |
| 超过 500 行的脚本 | 19 | 24 |
| NPC 资产 | 4 | 3 个 NPC + 1 个扭蛋包 |

---

## 10. 结构问题与建议

按影响从大到小排列。都是建议，本次没有做任何改动。

1. **更新 `AGENTS.md` 的状态快照。** §3、§5（V0.4）、§21.1 的"商店买卡未实现"和规模数字已经不对，下一个代理会据此做重复功。这是成本最低、收益最直接的一项。
2. **`StudentGrowthMvpRuntimeUi.cs`（4,795 行）仍是最大的单点。** 它是 MVP 时期的运行时总 UI。拆分前需要先确认现行流程里还有哪些部分在用它，本次未做调用分析。
3. **根目录平铺的 32 个脚本可以逐步归位。** 例如 `Battle*`、`Deck*`、`Card*`、`Challenge*` 归入 `Battle/`，`Stage*`、`Ending*` 归入 `Stage/`。同一 asmdef 内移动文件不影响编译，但要保留 `.meta` 的 GUID；`AGENTS.md` §12 禁止大规模搬迁，应当分批做。
4. **编辑器脚本的两处位置缺少划分规则。** 建议约定：场景构建器与验证器放 `Assets/Editor/StudentGrowth/`，内容生成与审计放 `Assets/Scripts/StudentGrowth/Editor/`，并把 `HomeMapSceneBuilder` 归到前者。
5. **清理 Build Settings。** `SampleScene` 与 `HomeMapScene` 是否还需要打进包里，值得确认后再决定。
6. **仓库残留。** `Assets/_Recovery/`（6 个场景）、`Maps/Backups/`（30 个场景）、`_parked_art_20261028/`（46 MB）都在版本库里。`AGENTS.md` §11.1 明确写了 `Assets/_Recovery/` 不得进 commit，但它目前是已入库状态。删除资产需要用户明确同意。
7. **本地根目录的未入库残留**（5 月的 `*.log`、`codex_tmp_*.png`、`ParkScene_Complete.png`）不影响仓库，但会干扰目录浏览，可以手动清掉。

---

## 11. 本报告未覆盖的内容

- Unity Console 是否有 Error、工程能否编译、各场景能否 Play。
- 测试是否通过。
- 场景内部的对象层级、组件引用是否完整。
- 各脚本的实际调用关系（哪些是现行代码、哪些是遗留代码）。
- `origin/素材`、`origin/美术素材` 两个远程分支的内容。

需要在 Unity Editor 中手动确认的最小步骤：打开工程等待导入完成 → 查看 Console 有无 Error → 从 `MainMenuScene` 进 Play，走一遍"开始游戏 → 卧室开场 → 阶段地图 → 任一地点 → 执行活动"。
