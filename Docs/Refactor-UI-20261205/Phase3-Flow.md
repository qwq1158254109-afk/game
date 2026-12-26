# 《青春卡牌》阶段三 · 任务与课堂小测

2026-12-05（北京时间）。本轮在 `E:\大创项目` 的现有 Unity 编辑器和 `feat/primary-story-presentation` 分支执行。Play 使用临时存档目录。工作区延续阶段二的地图 HUD 和任务手账。

## 代码入口

| 范围 | 改动 |
| --- | --- |
| [TaskBoardService.cs](../../Assets/Scripts/StudentGrowth/Tasks/TaskBoardService.cs) | 地图便签和「校园事件簿」共用阶段名称、已用及剩余行动次数、下一步。绘画风波的行动门槛读取现有事件资产。挑战详情指出地图入口，成长目标继续读取结局条件。 |
| [StageProgression.cs](../../Assets/Scripts/StudentGrowth/StageProgression.cs) · [BattleMapBridge.cs](../../Assets/Scripts/StudentGrowth/Battle/BattleMapBridge.cs) | 任务详情、地图按钮和正式开战共用挑战资格。「参加课堂小测」随任务便签布局。手账或对白占用输入时，地图挑战按钮暂时隐藏。 |
| [BattleSessionFlow.cs](../../Assets/Scripts/StudentGrowth/Battle/BattleSessionFlow.cs) | 最后一次书桌练习若触发待播剧情，返回地图后先播放剧情。符合资格时，练习结算可直接接续挑战。回图完成后记下返回状态，重复点击保持结算结果。 |
| [BattleSettlementPlan.cs](../../Assets/Scripts/StudentGrowth/Battle/BattleSettlementPlan.cs) · [BattleView.cs](../../Assets/Scripts/StudentGrowth/UI/Battle/BattleView.cs) | 正式战斗回执显示挑战名、结果、目标完成度、回合、实际属性变化及下一阶段。奖励、属性限制和阶段切换仍通过原结算计划一起提交。 |

## 复现

1. 从主菜单选择「小学章试玩」。完成开场，比较地图任务便签和「校园事件簿」中的目标。
2. 到书房做两次「整理计划」，推进绘画风波并选择继续画。按日内行动规则完成共八次阶段行动，入夜时回卧室休息。
3. 在书房点任务便签下的「参加课堂小测」。结束回合，查看失利回执和压力变化。
4. 点「返回地图」，确认角色回到原书房和原位置。完成备考开场对白，查看地图便签和手账中的「小学·小升初」与五次剩余行动。

## 验证证据

- 原工程 EditMode 通过 **170 项**。新增覆盖最后一次练习与待播剧情、地图便签和手账进度同步、课堂小测胜败，以及压力 98 时受上限约束的实际 +2。旧阶段推进、存档、日内行动和重复提交回归同批通过。[EditMode 结果](EditMode.xml)
- 小学章试玩 Play 记录使用实际活动完成阶段预算。胜利分支由 EditMode 覆盖，Play 路线选择小测失利，核对压力 10 → 15、重复点击只结算一次、返回位置、备考对白与输入恢复。编译和本轮 Play 的 Unity Console 错误数均为 0。[Play 日志](play.txt)

| 界面 | 1280 × 720 | 960 × 540 |
| --- | --- | --- |
| 课堂小测入口 | [地图](06-quiz-entry.png) | [地图](06-quiz-entry-960x540.png) |
| 小测失利回执 | [结果](08-quiz-result.png) | [结果](08-quiz-result-960x540.png) |
| 小升初备考 | [地图](09-exam-prep.png) · [手账](10-exam-prep-journal.png) |  |

## 后续界面迁移

阶段四从主菜单开始，按路线图迁移各批界面。正式成长报告接入时沿用已结算回执，展示顺序为战斗结果与可选奖励、回到地图、适用的阶段成长报告、下一阶段剧情和恢复探索。终局沿用结局入口。存档 ID 与现有资产继续作为兼容基线。
