# 《青春卡牌》阶段一基线

2026-12-04 · 项目基线与入口稳定。[五阶段路线图](../Refactor-Roadmap.md) · [项目交接](../handoff-20261202-224726.md)。

## 工程与启动入口

- 实际工程为 `E:\大创项目`，Unity `6000.4.6f1`，Git 分支 `feat/primary-story-presentation`，基线提交 `eaf28d3244847dcdeef167657ff5e46242ed360f`。最近三次提交为 `eaf28d32` 小学章交接、`72ffbff2` 试玩按钮及头像、`14932ca5` 小学新档和小升初收尾。
- [构建场景](../../ProjectSettings/EditorBuildSettings.asset) 启用 11 个，首项为 `MainMenuScene`。后续包含学校、阶段地图、商店、图书馆、公园、社团室和家中四个房间。11 组 GUID 与场景元文件一致。主菜单绑定 `MainMenuView` 和 `MainMenuController`。
- `PlayModeStartSceneBootstrap` 在编辑器未选定 Play 起始场景时尝试设置主菜单。原本开启的实际工程处于 Edit Mode，Console 的 Error 查询为空，层级同时载入主菜单和一个有未保存改动的无标题场景。实测使用 `E:\Codex-Unity-Phase1-20261204` 的隔离工程，测试会话写入该副本的 `Temp\PausePlayTests`。启动时实测场景见下文。
- 初查暂存 0 项，8 个运行时/测试源文件存在既有改动，位于战斗入口、背包、剧情交互、输入门禁和选牌 UI 等。原始工程当前为 13 个剧情事件及 13 个有效对白引用。独立剧情副本的 17 个事件属于另一工作状态。
- 已比对 29 个关键文件的字节哈希，包括全部启用场景、剧情开关、包清单，以及菜单、导航、剧情、任务、战斗和存档的入口代码。隔离副本的验证代码及工具配置留在隔离目录。

## 代码入口

路径相对于 `Assets/Scripts/StudentGrowth`。

| 部分 | 入口 | 基线职责 |
| --- | --- | --- |
| 主菜单与会话 | `Pause/MainMenuView.cs` · `Pause/MainMenuController.cs` · `Pause/PauseMenuCoordinator.cs` · `Pause/GameApplicationRuntime.cs` | 菜单命令进入协调器，由应用根绑定会话并调度加载。 |
| 新档与导航 | `Save/UnityGameFlowBackend.cs` · `Scene/SceneTransitionManager.cs` · `Scene/RoomDoorRouter.cs` · `Scene/LocationSceneRouter.cs` · `Map/FullscreenMapSceneController.cs` | 新档进卧室。室内门、室外地点和加载存档分别走现有导航入口。 |
| 剧情与活动 | `GameBootstrapper.cs` · `MvpSampleDataFactory.Story.cs` · `Story/OpeningCutsceneController.cs` · `Story/StoryEventDirector.cs` · `Map/MapInteractionFlowController.Story.cs` · `StageController.cs` | 剧情开关走小学阶段链。活动结算和剧情标记决定对白调度，日内时段与阶段预算各自记录。 |
| 地图与手账 | `UI/Map/PrototypeMapHudView.cs` · `UI/Map/MapTaskBoardView.cs` · `Tasks/TaskBoardService.cs` · `UI/Core/GameUiStyle.cs` | 地图与手账已接通打开动作，两处各自生成目标文本，适合作为阶段二样板。 |
| 战斗与回图 | `Battle/BattleMapBridge.cs` · `Battle/BattleSessionFlow.cs` · `Battle/BattleResultConsumer.cs` · `Battle/BattleSettlementPlan.cs` · `UI/Battle/BattleView.cs` · `Battle/BattleReturnContext.cs` | 正式挑战叠在来源地图上，结算消费者提交状态，返回凭证负责坐标、朝向和地图刷新。 |
| 存档与恢复 | `Save/SaveLoadService.cs` · `Save/SaveGameCodec.cs` · `Save/SaveSlotRepository.cs` · `Save/GameFlowService.cs` | 槽位校验并按稳定 ID 解码，应用流程负责恢复会话与场景。 |

## EditMode 回归

通过 **96/96**，失败 0，跳过 0。Unity Test Runner 的 [原始结果](EditMode.xml) 已归档。

| 测试类 | 通过 |
| --- | --- |
| `MainMenuContractTests` | 10 |
| `LocationSceneRouterTests` | 6 |
| `StoryPrimaryChapterTests` | 13 |
| `StoryProgressionTests` | 26 |
| `BattleP3Tests` | 25 |
| `PauseSaveTests` | 16 |

隔离编辑器初次启动时包管理器报告路径未定义。为隔离启动进程补齐缺失的公共应用数据目录环境，并重新同步缓存中缺少的源码目录后，使用 Unity 的正常包加载运行了上述测试。

## Play 冒烟与截图

本次使用独立编辑器运行。测试脚本调用真实按钮、对话和地图交互入口，使用现有活动推进游戏时间。脚本没有调整剩余行动数、压力或路线标记。进入 Play 时，隔离工程没有预先设置的 Play 起始场景，测试入口按工程约定指定已核对的主菜单，实际运行的首场景已记录。“手动移动和按键映射”仍应在后续界面迁移中复验。

| 检查 | 观察到的结果 | 证据 |
| --- | --- | --- |
| 入口、卧室与 HUD | 主菜单「小学章试玩」创建新档，进入小学·绘画风波，阶段预算为 8。卧室播放妈妈开场，恢复控制后 HUD 提示再完成两次活动。 | [主菜单](01-main-menu.png) · [开场](02-opening.png) · [地图 HUD](03-map-hud.png) |
| 任务手账与场景切换 | 任务卡打开手账。手账按阶段展示 8 次行动及「击败课堂小测」。卧室、客厅与书房的门过渡保留会话，各场景只有一个活动玩家。 | [任务手账](04-task-journal.png) · [Play 记录](Play.txt) |
| 绘画风波 | 书房两次整理计划使预算 8 → 6，绘画风波实际播放。选择与妈妈约定继续画画后，路线标记写入。换日睡觉增加天数并保留阶段预算。 | [绘画风波](05-painting-incident.png) |
| 小测与结算 | 正常消耗 8 点阶段预算后开放挑战。「课堂小测」在书房上叠加战斗界面。通过结束回合获得失败结果，压力 10 → 15，没有增加胜利次数。结算区实际显示「小测失利，压力 +5。小升初备考照常开始。」 | [课堂小测](06-classroom-quiz.png) · [小测结算](07-quiz-result.png) |
| 回图与阶段衔接 | 返回书房并恢复原位置。小升初备考对白播放后恢复输入，地图任务卡和手账都切到小升初，手账显示剩余 5 次行动。 | [回图任务卡](08-exam-prep.png) · [回图手账](09-exam-prep-journal.png) |

[最终 Play 记录](Play.txt) 以 `PASS ALL` 结束。隔离编辑器启动期间报过一次 `UnityEditor.Search.SearchInit.IndexationOnStartup` 的超界异常，属于编辑器搜索初始化栈，游戏检查继续完成。保留 [异常原始记录](Editor-Search.txt) 供复核。

两条目标文案实机可见差异已保留。初始 HUD 说「再完成 2 次活动」，手账列出整个阶段剩余 8 次及挑战解锁条件。它们服务不同粒度的目标，阶段三要让二者共享当前目标、条件和下一步。正式结果时的压力与备考文本已实测显示，避免后续迁移时重复增加同一反馈。

本次路线覆盖到小升初备考。后续分别核对小升初结算、三条完整路线、毕业回应、旧档续玩与真实存读档，按路线图阶段三至五进行。

## 阶段二样板接续

- 从 `UI/Core/UIThemeConfig.cs`、`GameUiStyle.cs` 和 `UI/Components/PrototypeUiKit.cs` 整理纸面、墨字、木色操作和焦点状态的配置。地图 HUD 当前有自己的颜色常量，手账通过原型 UI 工具建造纸面、关闭按钮和页签。
- 第一小批让现有 HUD 卡片/入口和手账窗口/页签使用同一主题配置及状态样式。把手账遮罩、关闭与焦点整理成可复用行为，给后续弹窗迁移留入口。
- 以当前 1280×720 截图为对照，再验证 960×540，侧重文本溢出、选中状态和点击区域。保留现有地图视野和打开/关闭手账的操作，目标文本的合并按阶段三验收。
