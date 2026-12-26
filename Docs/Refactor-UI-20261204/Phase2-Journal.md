# 《青春卡牌》阶段二 · 地图 HUD 与任务手账

2026-12-04（北京时间）。[五阶段路线图](../Refactor-Roadmap.md) · [项目交接](../handoff-20261202-224726.md) · [用户确认的暖色手账设计](<../../../文档/ChatGPT/Workspeace01 大创项目/Docs/handoff-20261204-151704.md>)。

## 实施范围

真实工程为 `E:\大创项目`，分支 `feat/primary-story-presentation`、起点 `eaf28d32`，Unity 6000.4.6f1。现有构建首场景是 `MainMenuScene`，从「小学章试玩」进入卧室。沿阶段一已验收的正常入口接入 UI。

像素地图为主画面。地图 HUD 的米色纸卡、浅木描边和精力条、任务便签的纸胶带细节、任务手账的书页和橄榄绿选中态来自已确认的暖色设计。联动保留真实会话数据与现有行为。阶段二的两个布局使用现有地图和小满头像，内容截图显示实际起始精力 60 / 60，以及两次活动和阶段剩余 8 次行动。

| 文件 | 内容 |
| --- | --- |
| [CampusJournalTheme.asset](../../Assets/Resources/StudentGrowth/UI/CampusJournalTheme.asset) | 独立主题资源，纸色 #F7E7C9、浅木 #DEC29A、描边 #77583E、选中底 #D3DABE，复用现行像素字体。主题使用独立 GUID。 |
| [CampusJournalUi.cs](../../Assets/Scripts/StudentGrowth/UI/Components/CampusJournalUi.cs) | 基于现有样式工具和 PixelText 统一面板、按钮和文字。调用 `Surface` / `ApplySurface` 创建边框，`Button` 建立按钮，`SetButtonState` 标记活动页或选中条目。 |
| [CampusJournalModal.cs](../../Assets/Scripts/StudentGrowth/UI/Components/CampusJournalModal.cs) | 调用 `Build` 建窗，`TryOpen` 注册输入锁、接收初始及返回焦点，`Close` 归还输入与焦点。窗口按视口空间缩放，遮罩拦截底层点击。 |
| [PrototypeMapHudView.cs](../../Assets/Scripts/StudentGrowth/UI/Map/PrototypeMapHudView.cs) | 日期、行动点、地点、零花钱、头像、当前精力与上限、状态入口和可点击任务便签。 |
| [MapTaskBoardView.cs](../../Assets/Scripts/StudentGrowth/UI/Map/MapTaskBoardView.cs) | 「校园事件簿」双栏布局，全部、阶段、成长筛选，任务详情、真实条件和进度，方向键焦点和地图返回。 |
| [FullscreenMapSceneController.cs](../../Assets/Scripts/StudentGrowth/Map/FullscreenMapSceneController.cs) · [GameApplicationRuntime.cs](../../Assets/Scripts/StudentGrowth/Pause/GameApplicationRuntime.cs) · [SettingsMenuController.cs](../../Assets/Scripts/StudentGrowth/Settings/UI/SettingsMenuController.cs) | 地图任务便签绑定已有手账入口。游戏内 Esc 优先关闭校园手账弹窗。无键盘设备时暂停输入查询直接返回。 |
| [UiThemeAuditUtility.cs](../../Assets/Scripts/StudentGrowth/UI/Core/UiThemeAuditUtility.cs) · [UiThemeAuditEditorUtility.cs](../../Assets/Scripts/StudentGrowth/Editor/UiThemeAuditEditorUtility.cs) | 识别新按钮的原生状态色与边框，旧主题自动补挂组件工具避开校园手账节点。 |
| [MapTaskJournalTests.cs](../../Assets/Tests/EditMode/MapTaskJournalTests.cs) | 验证手账取得及归还输入锁、已有界面占用输入时拒绝打开，以及新窗口通过主题检查。 |

## 验收方法

从主菜单选择「小学章试玩」，推进卧室开场，点击右上的「翻开任务页」。用左右方向键切换焦点，Enter 应用筛选，上下方向键进入列表并按 Enter 查看详情。点「返回地图」或按 Esc 后，焦点回到任务便签，第二次按 Esc 打开原暂停菜单。

| 游戏画面 | 阶段一 | 阶段二 1280 × 720 | 阶段二 960 × 540 |
| --- | --- | --- | --- |
| 地图 HUD | [旧版](../Refactor-Baseline-20261204/03-map-hud.png) | [地图](Map-1280x720.png) | [地图](Map-960x540.png) |
| 任务手账 | [旧版](../Refactor-Baseline-20261204/04-task-journal.png) | [全部任务](Journal-1280x720.png) · [课堂小测详情](Journal-Quiz-1280x720.png) | [全部任务](Journal-960x540.png) · [课堂小测详情](Journal-Quiz-960x540.png) |

## 验证结果

- **自动 Play 测试通过。** 使用 `E:\Codex-Unity-Phase1-20261204` 的隔离副本和隔离存档。两种分辨率均检查窗口边界、遮罩拦截、指针射线及派发的点击事件、模拟方向键及 Enter、Esc 返回和焦点归还。也验证其他窗口占用输入时手账不打开，手账关闭后暂停按键正常。实体键鼠输入另见下方补记。[Play 记录](Play.txt) · [Play Console](Play-Console.txt)
- **主循环回归通过。** 使用实际活动完成绘画风波的 8 次行动，进入课堂小测并失利。压力 10 → 15，回到原书房及原位置，地图便签与手账更新为小升初并剩余 5 次行动。[回图 HUD](08-exam-prep.png) · [回图手账](09-exam-prep-journal.png)
- **编译无错误。** 同一编辑器内执行 511 项同步 EditMode 用例，502 通过、9 失败。阶段一的六组用例、背包图标和新版手账相关共 101 项全部通过。三个手账测试覆盖输入锁和主题检查。[本轮测试结果](EditMode.xml)
- **9 项失败在修改前均已复现。** 范围为三项美术路径断言、三项赠礼图标缓存、阶段链数量、学校旧 HUD 尺寸及旧版主题总审计。总审计在本轮调用旧 MVP 预览时报告编辑器脚本挂载异常，新任务手账的独立主题检查通过。[改动前的测试结果](EditMode-before.xml) · [本轮测试结果](EditMode.xml)
- 隔离验证期间按用户要求复用了同一个 Unity 实例，结束后保留编辑器。主工程沿用原场景、贴图和存档格式。代码、主题与文档均留在工作区，便于逐项核对。

## 2026-12-05 · 验证副本键鼠输入

- **观察。** Windows 识别到实体键鼠。Game 视图获焦时，Unity Input System 仍只列出 `Keyboard` 和 `Keyboard1` 两个虚拟键盘，鼠标为空。指针动作已启用，当时可绑定的鼠标控件为 `0 / 0`。对「设置」按钮中心做 UI 射线检查能命中按钮。原生设备未注册的底层原因待查。[现场输入日志](../../../Codex-Unity-Phase1-20261204/Phase2Evidence/menu-input-live.txt)
- **兼容范围。** Game 视图获焦且缺少对应原生设备时，Editor 专用脚本把窗口事件送入现有 Unity Input System。设备分别按鼠标和键盘判断，失焦时清空按下状态。实现位于验证副本，实际工程和玩家构建沿用原输入链。[鼠标兼容](../../../Codex-Unity-Phase1-20261204/Assets/EditorGameViewMouse.cs) · [键盘兼容](../../../Codex-Unity-Phase1-20261204/Assets/EditorGameViewKeyboard.cs)
- **前台复验。** 通过 Windows 窗口点击打开并关闭主菜单「设置」，通过实际按键 E 推进卧室对白、B 打开并关闭背包。保留同一个 Unity 编辑器，重新进入了小学章试玩。修复前后现有存档槽的记录指针一致。移动各方向、完整键鼠流程和原生设备恢复仍需独立核对。
- **后续验收。** 用实际工程中正常启动的 Unity 检查原生鼠标和键盘是否注册，再走主菜单、卧室移动、场景交互与任务手账的前台流程。自动派发 UI 事件与模拟按键用于功能回归，前台操作单独记录。

## 接续范围

阶段三统一地图任务便签、任务手账和挑战入口的目标、进度与挑战资格。阶段四按既定顺序迁移主菜单、对话及背包、角色状态、卡组、商店与战斗结算。HTML 中的五页导航与 1–5 键位、凭条跨页、领奖及练习借牌的演示关系仍待按相应阶段接入真实规则。旧档兼容、三条完整绘画路线与毕业后的恢复检查继续按路线图安排。
