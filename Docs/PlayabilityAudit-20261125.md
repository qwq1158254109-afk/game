# 可玩性体检报告（2026-11-25）

- 核对基线：分支 `feat/story-p2-integration`，HEAD `2a653d0a`（2026-11-25 15:23）。已跟踪文件没有未提交改动，工作区另有 102 个未跟踪文件。
- 核对方法：只读静态核对，包括读源码、读 `.asset`、`grep` 检索和 `git log`。**本次没有打开 Unity，没有进 Play，没有运行测试。**
- 口径：第 2 节是可验证事实，每一条都附文件与行号。第 3、4 节是基于这些事实的归纳和建议，属于个人判断。凡是无法从代码或资产核对的内容，我没有写；我没有核实的项目列在第 5 节。
- 本报告没有修改任何工程文件。

---

## 0. 结论速览

| 判断 | 依据（详见第 2 节） |
| --- | --- |
| 主回路的终点是断的 | 运行时没有结局界面（F2），6 个结局里有 4 个永远选不中（F3） |
| Boss 还没有做玩法设计 | Boss 只有工厂生成的目标进度和回合数，没有意图和机制；在这组占位数值下起始牌组必过，失败可以无限重试（F4） |
| 属性只有入口，没有出口 | 精力、心情、社交、好感度不影响任何玩法结果（F5） |
| 每局内容都相同 | 活动结果固定，没有每日事件和随机奖励（F5、F7） |
| 阶段成长报告不弹出 | 报告的入队只接在旧结算路径上（F9） |
| 新剧情默认不生效 | 九阶段链的开关是 0（F1） |

---

## 1. 默认流程现状

`MvpBootstrapperData.asset` 里 `stages` 为空、`useStoryStageChain` 为 0（"MvpBootstrapperData.asset" 15–27）。运行时因此走 `MvpSampleDataFactory.CreateThreeStageSequence()`，也就是旧三阶段：适应新学期（6 次行动）、月考压力（6 次）、期末冲刺（8 次）（"MvpSampleDataFactory.cs" 112–38；"GameBootstrapper.cs" 65–73）。

玩家在一局里实际能碰到的是：6 个地点上的 15 个地图活动、书房书桌上的 2 个练习战斗（"BattleMapBridge.cs" 30–44；"MapInteractionFlowController.cs" 529–60）、每阶段末尾的 1 场 Boss，以及商店、扭蛋、3 个 NPC 的对话。剧情 P2 已入库 9 个剧情事件、9 段对话和 3 个路线活动，但这些事件要么绑定在九阶段链的阶段 ID 上，要么依赖只有它们自己才会写入的路线标记，所以默认链不会触发它们。

---

## 2. 可验证事实

### F1 剧情九阶段链默认关闭

`useStoryStageChain: 0` 写在 `MvpBootstrapperData.asset` 第 27 行。开关只由编辑器菜单翻转（"StoryPrimaryChapterBuilder.cs" 79–83）。工厂代码的注释也写明“正式入口默认不启用这条链”（"MvpSampleDataFactory.Story.cs" 62–69）。

### F2 运行时没有结局界面

- `EndingController.SelectEnding()` 的唯一调用点在 Editor 专用程序集的旧 UI 里（"StudentGrowthMvpRuntimeUi.cs" 3650）。运行时代码没有任何地方调用它。
- 最终阶段 Boss 胜利后，代码只做两件事：不弹成长报告、把 `endingReached` 置为 true（"BattleResultConsumer.cs" 179–90）。注释里写的是“那边有结局界面”，但运行时没有任何类引用结局界面（全工程 `grep` `EndingView|EndingScreen|ShowEndingScreen` 只命中旧 UI）。
- 战斗结算面板上唯一的按钮是“继续 / 返回地图”（"BattleView.cs" 88–111）。
- `sessionState.currentEnding` 只被存档编解码读写（"SaveGameCodec.cs" 28、56），没有界面显示它。

### F3 六个结局里有四个永远选不中

结局按 `priority * 1000` 打分取最高（"EndingController.cs" 128–38）。六个结局资产的条件如下：

| 结局 | 优先级 | 条件 | 初始值是否已满足 |
| --- | ---: | --- | --- |
| 压力调整 | 60 | 压力 ≥ 30 | 否（初始 20） |
| 稳定升学 | 50 | 通关 ≥ 3、击败 Boss ≥ 3、三科均值 ≥ 32 | 通关数在终局时恒为 3；均值初始 35 |
| 兴趣成长 | 40 | 兴趣 ≥ 42、通关 ≥ 2 | 兴趣初始 40，一次赏花即可 |
| 家庭支持 | 40 | 亲子 ≥ 53 | 亲子初始 50，一次晚饭聊天即可 |
| 自主选择 | 40 | 自主 ≥ 34 且自信 ≥ 44 | 是（初始 35 和 45） |
| 普通但完整的成长 | 0 | 无 | — |

三科初始值都是 35（"PlayerState.cs" 36–49）。默认链里没有任何来源会降低三科数值（`ReducePlayerStat` 在资产中出现 0 次，负数值只出现在剧情活动的“偷偷画画”里）。因此结局判定时“稳定升学”恒成立，三个优先级为 40 的结局被它遮蔽，兜底结局也轮不到。实际结果只有两种：压力 ≥ 30 时得到“压力调整”，否则得到“稳定升学”。

内容体检报告写的是“不可达结局 0 / 6、阻塞级问题 0”（"内容体检报告" 14–23）。该工具只检查“属性上界能否到门槛”，不检查优先级遮蔽，所以它看不到这个问题。

### F4 Boss 还没有做玩法设计，占位数值下战斗没有代价

用户于 2026-11-25 在对话中说明 Boss 尚未设计。代码和文档与这句话一致：

- 三个 Boss 都由 `CreateBoss` 生成，只带目标进度、回合上限、行动能量、手牌数和两条奖励，没有任何意图（"MvpSampleDataFactory.cs" 381–403）。
- 规格书对 Boss 只有 5 条通用规则，没有具体设计（"Unity 学生成长模拟卡牌游戏" 764–70）。
- P2 沙盒里的“课堂小测”是同一组数值，唯一的意图是空条目（"boss_class_quiz.asset" 15–62）。

下面的事实描述的是这组占位数值的表现，不是平衡性缺陷：

- 占位参数是：课堂小测 45 进度 / 3 回合，月考 90 / 5，期末综合考试 150 / 7，每回合 3 点行动能量，每回合抽 5 张（"MvpSampleDataFactory.cs" 381–403）。
- 起始牌组是 5 张推进牌（6、8、18 需 2 费、10、7）加 1 张休息牌（"pool_starter.asset"；`Battle/Cards/` 下对应资产）。6 张牌里任意抽 5 张，3 点能量每回合最少能推进 25（10 + 8 + 7），手牌里有 18 费 2 的牌时至少 26。
- 需要的回合数是 2、4、6，都在上限 3、5、7 以内。
- Boss 没有配置意图，引擎用兜底攻击，每回合 6 点伤害（"BattleCompiler.cs" 58）。玩家体力等于精力，恒为 60（"BattleEngine.cs" 33）。7 回合最多受到 42 点伤害，低于 60，玩家不可能因体力耗尽而失败。
- 战斗里的体力损失不会写回玩家属性，结算只回写卡牌的长期效果（"BattleSettlementPlan.cs" 19–20）。
- Boss 战不消耗时间（"BattleSessionFlow.cs" 56）。失败后的后果只有压力 +5，并且可以无限重试（"BattleSettlementPlan.cs" 75–77；"MvpSampleDataFactory.cs" 400）。

构筑空间同样很窄：

- 战后选牌 `victoryCardChoice` 只在一个沙盒挑战上开启（"challenge_strategy_practice.asset" 99），3 个 Boss 都没有开。
- 商店卡牌货架固定 4 张，取卡池列表的前 4 张后截断（"MvpSampleDataFactory.cs" 14–15、61–110；"MapShopView.cs" 1038–1049）。
- 一局的总金钱是 100 + 50 × 3 = 250（"MvpSampleDataFactory.cs" 395–99）。扭蛋单价 40（"capsule_pack_default.asset" 16–20）。38 张正式卡牌（不含 6 张沙盒练习牌）里，玩家一局大约只能见到起始的 6 张加几张随机卡。

### F5 属性和资源只有入口，没有出口

- `ActivityData` 没有精力代价和压力代价字段（"DataDefinitions.cs" 77–103）。活动执行时只扣时间（"LocationActionExecutor.cs" 142–62）。
- 15 个地图活动里 12 个每阶段只能做 1 次，除“电脑学习”带压力 +3 之外全部是纯收益：

| 活动 | 地点 | 每阶段次数 | 效果 |
| --- | --- | ---: | --- |
| 社团讨论 / 策划社团活动 / 社团休息 | 社团（第三阶段起才开放） | 1 | 社交 +5 自信 +2 / 兴趣 +5 自主 +2 / 心情 +6 压力 −4 |
| 电脑学习 | 家 | 1 | 数学 +6 自主 +2 压力 +3 |
| 整理计划 | 家 | 不限 | 自主 +5 心情 +2 |
| 家庭晚饭聊天 | 家 | 不限 | 亲子 +5 心情 +5 |
| 早点休息 | 家 | 不限，仅夜晚 | 精力 +20 压力 −5 |
| 询问图书管理员 | 图书馆 | 不限 | 4 个选项，压力 ≥ 50 或兴趣 ≥ 45 解锁其中两个 |
| 长椅休息 / 赏花观察 / 池边散步 | 公园 | 1 | 精力 +3 心情 +2 压力 −3 / 兴趣 +2 心情 +3 压力 −2 / 压力 −5 心情 +3 |
| 课堂学习 / 老师答疑 | 学校 | 1 | 数学 +4 语文 +2 / 自信 +3 数学 +3 |
| 浏览商店 / 扭蛋抽卡 | 商店 | 1 / 不限 | 不消耗时间；扭蛋 40 金一抽 |

  数据来自 `Assets/Data/StudentGrowth/New2_0/` 下 15 个活动资产；社团的开放条件见 "StageMapLocationAvailabilityService.cs" 94–110。

- 精力：可达流程里只有恢复来源，没有任何消耗来源；精力上限固定 60（上限提升只挂在 F6 的不可达活动上）。所以精力恒为 60 / 60，“早点休息”的 +20 和两种饮料实际无效。
- 心情：影响玩法的读取方只有小游戏成功率公式（"MiniGameController.cs" 33–52），而这些小游戏不可达（见 F6）；成长报告只把它写进评语文字（"StageReportView.cs" 196–204）。
- 社交：没有任何条件、活动或结局读取它。
- NPC 好感度：全部资产里 `subject: 1`（好感度条件）出现 0 次，好感度不解锁任何内容。送礼加成是 `2 + 价格 / 8`，上限 8（"DialogueRunner.cs" 280–86）。
- 压力：唯一的玩法作用是 F3 里的 30 这条结局线。规格书写的“压力越高战斗越难”（"Codex 阶段制开发规格书" 211–22）没有实现，开战时传入的开场效果是 `null`（"BattleSessionFlow.cs" 50）。
- 活动的 `possibleRewards` 字段只被编辑器体检读取（"DataDefinitions.cs" 101；"ContentHealthAudit.cs" 923），运行时没有任何抽取逻辑。活动结果是确定的。

### F6 九个工厂阶段活动在地图流程里不可达

工厂为三个阶段各生成了 3 个活动：认真听课、早点休息、家庭晚饭聊天、数学刷题、单词记忆、听音乐放松、综合复习、专注计时、周末安排（"MvpSampleDataFactory.cs" 125–35）。内容体检把它们算作“实机来源”。

地图流程接入它们的唯一入口是 `BindAvailableActivities`：它只给 `fallbackActivity` 为空、且交互点 ID 或显示名与活动匹配的目标赋值（"FullscreenMapSceneController.cs" 754–800）。我检索了 `Assets/Scenes/StudentGrowth/Maps/` 全部场景和 `Assets/Prefabs/`：这 9 个活动的 ID 和显示名出现 0 次；`fallbackActivity` 为空的交互点全部是出口和房门（共 13 个）。

因此“小游戏”玩法对玩家不存在。即使可达，它也只是一次概率掷骰，没有任何操作（"MiniGameController.cs" 9–31）。

### F7 反馈层的缺口

- 阶段成长报告只显示属性的当前值，没有与阶段开始时的对比（"StageReportView.cs" 135–58）。玩家看不到“这一阶段涨了多少”。
- `tutorialSeen` 只被存档，没有任何新手引导逻辑读它（"GameSessionState.cs" 14）。
- `Assets/Resources/Audio/BGM/` 是空目录。音效有 68 个，背景音乐是 0 首。
- 成就只有接口骨架：运行时构造的是 `new AchievementSyncService(null, new AchievementRule[0])`，没有平台也没有规则（"GameApplicationRuntime.cs" 83；"PostLoadPipeline.cs" 14–46）。
- 每日事件、时段收益差异、精力与压力代价三项，日循环设计文档的“实施记录”写明“未实施”（"「有循环的一天」设计方案" 218–25），当前代码与该记录一致。

### F8 已经接通的部分

以下环节有完整实现，本报告不建议改动：一天 3 次行动与夜晚强制结算（"TimeActionState.cs" 22–28、137–46）、活动结果面板与道具提示、HUD 刷新、睡眠过场、存档槽位与自动存档、战斗引擎本身（同步规则、快照、事务式结算）。

### F9 阶段成长报告在正式战斗流程里不会弹出

- 成长报告的入队只发生在旧结算路径的 `ApplyStage` 里（"BattleResultConsumer.cs" 165–82）。
- 正式战斗走的是 `CompleteEngine`，它只把结算计划写回会话，不调用 `ApplyStage`（"BattleSessionFlow.cs" 109；"BattleResultConsumer.cs" 40–76）。
- 结算完成事件的订阅者只出现在测试里（"BattleP3Tests.cs" 151）。
- 地图上的报告面板只在队列非空时才弹出（"MapInteractionFlowController.cs" 119–52）。

因此按当前代码，正式战斗打赢 Boss 后没有成长报告。本条是 2026-11-25 第二次核对时发现的；本报告第一版把这一项误列在“已经接通”里，现已更正。

---

## 3. 反馈回路断点（归纳）

| 回路 | 已经接通 | 断点 |
| --- | --- | --- |
| 行动 → 属性 → 后果 | 活动发固定奖励，界面刷新 | 属性不进入战斗、不解锁活动、不决定结局 |
| 资源约束（时间 / 精力 / 压力） | 时间约束成立 | 精力没有消耗方，压力只对应一条结局线 |
| 卡牌构筑（战斗 → 选牌 → 变强 → 更难的战斗） | 引擎、商店、扭蛋、选牌代码都在 | Boss 尚未设计，占位数值下必过，战后选牌未开启 |
| 阶段 → 结局 → 重开 | 阶段切换本身成立 | 没有结局界面，成长报告不弹出，4 个结局被遮蔽，没有跨局沉淀 |
| NPC 关系（对话 → 送礼 → 好感 → 新内容） | 对话、送礼、心形显示 | 好感度没有解锁任何内容 |
| 日循环与随机性 | 3 次行动一天，睡眠过场 | 没有每日事件，没有随机奖励，每局相同 |

---

## 4. 改进方向与优先级（个人判断）

排序原则：先让主回路闭合，再让每局不同，最后补体感。P0 里除第 4 项 Boss 设计之外，其余各项都是小改动。

### P0：让主回路闭合

| 序号 | 做法 | 对应事实 | 验收标准 |
| ---: | --- | --- | --- |
| 1 | 最终 Boss 胜利后，运行时调用 `SelectEnding()` 并显示结局；旧 UI 的结局界面逻辑可以迁出 Editor 程序集复用。非最终阶段的 Boss 胜利后，给成长报告补上入队 | F2、F9 | 默认链通关后屏幕出现结局名称和描述；打赢非最终 Boss 后弹成长报告 |
| 2 | 结局选择不再让“稳定升学”遮蔽其他结局。可选做法：把它降为兜底，或改成按“超出门槛最多的结局”打分 | F3 | 三条不同的养成路线分别得到不同结局 |
| 3 | 给属性装出口，最小版本照搬日循环设计第 4 节已验算的数值：学习类活动扣精力，精力不足时收益减半；压力到阈值时战斗加入分心牌 | F5 | 全程只选学习的玩家至少被迫休息一次 |
| 4 | 先做 Boss 玩法设计，再按设计调数值。设计开始前要先定三条规则：失败是否推进、属性如何进入战斗、战后是否给选牌 | F4 | 每个 Boss 有一张意图表；不买卡、不抽卡的玩家在月考有失败可能 |
| 5 | 把 9 个工厂阶段活动接到交互点上，或者移除并修正内容体检的口径 | F6 | 地图上能点到它们，或体检报告不再把它们算作来源 |
| 6 | 内容体检新增三项检查：结局优先级遮蔽、工厂阶段活动接线、运行时结局呈现 | F2、F3、F6 | 报告能报出本报告的第 2 节 |

### P1：让每局不同

| 序号 | 做法 | 对应事实 |
| ---: | --- | --- |
| 1 | 实现每日事件池（日循环设计第 5 节），并让 `possibleRewards` 真正参与随机 | F5、F7 |
| 2 | 明确切换九阶段链的时间点；在 P3、P4 补齐之前，可以先让默认链触发小学章事件 | F1 |
| 3 | 让对话选项、活动和结局读取 NPC 好感度 | F5 |
| 4 | 成长报告改为“本阶段增量”，并加一个结局图鉴，给重开提供目标 | F7、F3 |
| 5 | 给扭蛋和商店加时间成本或阶段限购，让金钱决策成立 | F4 |

### P2：体感

背景音乐资源、新手引导、成就平台接入、夜晚回卧室睡觉的捷径。

---

## 5. 我没有核实的项目

- 实机手感。夜晚只能在卧室的床上睡觉（"TimeActionState.cs" 137–46），一局大约 6 到 7 个夜晚，但每次回家的实际耗时和玩家的厌烦程度我没有测量。
- “起始牌组必过 Boss”是根据代码常量做的下界推演，我没有做对局验证。
- 商店货架上具体是哪 4 张卡，取决于资源加载顺序，我没有实机确认。
- 九阶段链启用后的实际表现，我只读了配置和工厂代码，没有核对剧情资产的数值是否自洽。
- 次数上限“每阶段 1 次”在重开新阶段后是否按设计重置，我没有逐行核对 `actionUseCount` 的清空时机。

---

## 引用作品（MLA 第 9 版）

条目按标题字母顺序排列；日期取该文件的最后一次提交日期。作品集名称为仓库名“大创项目”。

- "BattleCompiler.cs." *大创项目*, 7 Sept. 2026, Assets/Scripts/StudentGrowth/Battle/BattleCompiler.cs.
- "BattleEngine.cs." *大创项目*, 7 Sept. 2026, Assets/Scripts/StudentGrowth/Battle/BattleEngine.cs.
- "BattleMapBridge.cs." *大创项目*, 7 Sept. 2026, Assets/Scripts/StudentGrowth/Battle/BattleMapBridge.cs.
- "BattleP3Tests.cs." *大创项目*, 16 Nov. 2026, Assets/Tests/EditMode/BattleP3Tests.cs.
- "BattleResultConsumer.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Battle/BattleResultConsumer.cs.
- "BattleSessionFlow.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Battle/BattleSessionFlow.cs.
- "BattleSettlementPlan.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Battle/BattleSettlementPlan.cs.
- "BattleView.cs." *大创项目*, 3 Nov. 2026, Assets/Scripts/StudentGrowth/UI/Battle/BattleView.cs.
- "boss_class_quiz.asset." *大创项目*, 28 Oct. 2026, Assets/Resources/StudentGrowth/Battle/P2/boss_class_quiz.asset.
- "capsule_pack_default.asset." *大创项目*, 25 Oct. 2026, Assets/Resources/StudentGrowth/NPC/capsule_pack_default.asset.
- "challenge_strategy_practice.asset." *大创项目*, 21 Oct. 2026, Assets/Resources/StudentGrowth/Battle/P4/challenge_strategy_practice.asset.
- "ContentHealthAudit.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Editor/ContentHealthAudit.cs.
- "DataDefinitions.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/DataDefinitions.cs.
- "DialogueRunner.cs." *大创项目*, 28 Oct. 2026, Assets/Scripts/StudentGrowth/Dialogue/DialogueRunner.cs.
- "EndingController.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/EndingController.cs.
- "FullscreenMapSceneController.cs." *大创项目*, 8 Nov. 2026, Assets/Scripts/StudentGrowth/Map/FullscreenMapSceneController.cs.
- "GameApplicationRuntime.cs." *大创项目*, 3 Nov. 2026, Assets/Scripts/StudentGrowth/Pause/GameApplicationRuntime.cs.
- "GameBootstrapper.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/GameBootstrapper.cs.
- "GameSessionState.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/GameSessionState.cs.
- "LocationActionExecutor.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Flow/LocationActionExecutor.cs.
- "MapInteractionFlowController.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Map/MapInteractionFlowController.cs.
- "MapShopView.cs." *大创项目*, 25 Nov. 2026, Assets/Scripts/StudentGrowth/UI/Map/MapShopView.cs.
- "MiniGameController.cs." *大创项目*, 7 Sept. 2026, Assets/Scripts/StudentGrowth/MiniGameController.cs.
- "MvpBootstrapperData.asset." *大创项目*, 16 Nov. 2026, Assets/Resources/StudentGrowth/MvpBootstrapperData.asset.
- "MvpSampleDataFactory.cs." *大创项目*, 25 Nov. 2026, Assets/Scripts/StudentGrowth/MvpSampleDataFactory.cs.
- "MvpSampleDataFactory.Story.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/MvpSampleDataFactory.Story.cs.
- "PlayerState.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/PlayerState.cs.
- "pool_starter.asset." *大创项目*, 21 Oct. 2026, Assets/Resources/StudentGrowth/Battle/Pools/pool_starter.asset.
- "PostLoadPipeline.cs." *大创项目*, 7 Sept. 2026, Assets/Scripts/StudentGrowth/Save/PostLoadPipeline.cs.
- "SaveGameCodec.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Save/SaveGameCodec.cs.
- "StageMapLocationAvailabilityService.cs." *大创项目*, 16 Nov. 2026, Assets/Scripts/StudentGrowth/Map/StageMapLocationAvailabilityService.cs.
- "StageReportView.cs." *大创项目*, 3 Nov. 2026, Assets/Scripts/StudentGrowth/UI/Map/StageReportView.cs.
- "StoryPrimaryChapterBuilder.cs." *大创项目*, 16 Nov. 2026, Assets/Editor/StudentGrowth/StoryPrimaryChapterBuilder.cs.
- "StudentGrowthMvpRuntimeUi.cs." *大创项目*, 25 Nov. 2026, Assets/Scripts/StudentGrowth/Editor/LegacyMvpUi/StudentGrowthMvpRuntimeUi.cs.
- "TimeActionState.cs." *大创项目*, 22 Oct. 2026, Assets/Scripts/StudentGrowth/TimeSystem/TimeActionState.cs.
- "Unity 学生成长模拟卡牌游戏：Codex 阶段制开发规格书." *大创项目*, 7 Sept. 2026, CODEX_GAME_SPEC_STAGE_MVP.md.
- "「有循环的一天」设计方案（草案 v0.1）." *大创项目 Docs*, 22 Oct. 2026, Docs/DayLoop-Design-2026-10-22.md.
- "内容体检报告." *大创项目 Docs*, 由 `ContentHealthAudit` 生成，8 Nov. 2026, Docs/ContentHealthReport.md.
