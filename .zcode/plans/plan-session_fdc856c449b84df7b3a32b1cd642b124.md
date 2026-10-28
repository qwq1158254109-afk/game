# 本轮执行计划（九个任务，串行分支，逐个过闸门）

## 背景与现状

- 分支 `fix/gift-flow`：1 个已提交（`8e15682`）+ 8 个未提交文件（4 改 4 新）。
- **编译闸门已过**：tundra 2026-10-27 23:32，`extract_compile_errors.py` 无 error CS，新符号已进 `StudentGrowth.Runtime.dll`。
- **测试未跟上**：最后一次测试 XML 停在 20:14，早于 20:42 / 23:30 两轮源码改动——重写的 6 条送礼测试从未跑过当前代码。
- 已拍板：购买参考书保持回菜单（不改）；妈妈对话挂客厅；15 条存量失败测试修掉；商店左侧立绘位（3 列缩窄方案）；扭蛋音效程序合成；全部合并后推送 GitHub。
- 用户本轮新增四项：送礼界面优化（图标加载失败 + 格子与面板背景不贴合）、商店地图空格/鬼影货架、扭蛋抽卡记录显示修复、扭蛋动画加音效光效。

## T0 收尾 fix/gift-flow（当前分支，硬闸门）

1. `python Tools/unity_cmd.py --probe` 确认 MCP；用 MCP `run_tests` 单类跑 `DialogueGiftFlowTests`（6 条）+ `MapShopViewLayoutTests`（9 条），全 PASS。
2. 全量 EditMode 回归（需关 Unity，batchmode）：预期 453 条 / 恰好原来那 15 条失败，**不能新增**。
3. 请用户 Play 冒烟 4 条：①商店格子常态无黄条、悬停无亮条 ②关店回售货员菜单 ③送礼播完回菜单 ④打招呼回菜单。
4. 未提交改动拆两条 commit（MapShopView.cs 同文件两块改动用 `git add -p` 拆 hunk）：
   - `fix(shop): 格子底图/悬停图去拉伸伪影`（2 png + meta + MapShopView 的 skin 部分）
   - `feat(dialogue): 关店/送礼/打招呼都回到对话菜单`（Runner + Flow + View 回调 + 测试）
5. `git checkout main && git merge --no-ff fix/gift-flow`，删分支。

## T1 fix/mother-dialogue（客厅挂妈妈对话）

- 先确认资产存在：`Dialogue_npc_mother_Menu.asset` 与 `npc_mother.asset`（Resources/StudentGrowth/NPC/ 下）。
- `HomeRoomsBuilder.cs` 客厅 FamilyNpcObject 的 `MapInteractionTarget` 补 `dialogue = <菜单对话资产>`、`npc = <npc_mother.asset>`（组件字段已确认存在，注释明说「剧情组只填资产不改场景逻辑」）。
- Edit mode 下跑菜单 `Tools/Student Growth/Maps/Rebuild Living Room Only` 重建。
- 冒烟：客厅按 E 弹菜单 → 打招呼播完回菜单 → 送礼好感度记到 npcId。参照 DialogueGiftFlowTests 补一条挂接断言测试。

## T2 fix/gift-picker-ui（送礼界面两项）

- **图标「有时候无法加载」**：根因是 `GiftPickerView.LoadIconSprite` 的静态缓存命中后不验活——域重载/场景切换后 Sprite 被销毁，缓存返回假 null 引用，图标从此消失（与商店第 7 轮「第二次打开图标丢失」同类）。修法照商店配方：`TryGetValue` 命中后验 `cached == null`（Unity 假 null 会判真），失效重读；失败不缓存 null，防永久坏；重建的 Texture2D 加 DontUnloadUnusedAsset 防御。
- **格子背景与面板不贴合**：`ApplySlotStyle` 现在是纯色深棕块贴在米黄纸纹面板上。改用主题 `quickbarSlotSprite` 纸纹格（同背包 `ApplySlotVisual` 配方），选中态暖黄保留，边界用格内边距解决。
- 验证：真实流程打开送礼界面截图对照 + 新增一条「缓存假 null 后能恢复」的 EditMode 回归。

## T3 fix/shop-map-ghost（商店空格/鬼影货架）

- 诊断先行：PIL 采样 `new20_shop_aisle_shelf_middle.png` 等 CropProp 产物的 alpha 分布。嫌疑根因：`CropProp` 颜色键抠图 `alpha = Clamp01((distance-0.07)/0.18)` 对与键色相近的像素留了连续半透明——像素风应该二值 alpha，整片货架因此呈鬼影。
- 修法（以诊断为准）：给 CropProp 加硬阈值（distance>阈值 → alpha=1，否则 0），**只重生成受影响的 PNG，不重跑 NewArtShopMapBuilder 全量重建**（场景里有手挂的扭蛋机与对话引用，重建会冲掉）。
- 验证：`capture_view` / `Capture Room Screenshot` 前后对照截图。

## T4 fix/capsule-history（抽卡记录看不见）

- 根因（已从代码读出）：`BuildHistoryPanel` 里汇总/列表两个 Text 只走 `ApplyTextFromFontSpec` → 主题默认**深色**文字压在黑色蒙层上不可见；标题走了 `ApplyTextWhite` 所以看得见。修法：汇总/列表同样 ApplyTextWhite。
- 顺带修「最近 20 条」循环 off-by-one（实际会列 21 条）。
- 验证存档链：确认 `capsulePulls` 真进了存档序列化，重启游戏记录还在；EditMode 补一条统计/文本断言。

## T5 feat/capsule-presentation（演出音效 + 光效）

- 新增 `Tools/make_gacha_sfx.py`：numpy 合成 8-bit 芯片音（coin_drop / 摇蛋 rattle / 炸壳 pop / 悬念 tick / 稀有 fanfare / 翻卡 flip），落 `Assets/Resources/Audio/SFX/Gacha/`。
- `Sfx` 加 `Capsule` 组；`PlayReveal` 各阶段接入：投币（复用已有 `World.Coin`）→ 晃动 rattle → 出蛋 pop → 摇蛋 rattle 变调加速 → 漏光 tick 脉冲 → 炸壳 pop + 按稀有度分层的 fanfare → 翻卡 flip。
- 光效增强：稀有加屏幕震动 + 光柱/放射光晕加强，非凡蓝色泛光，普通保持简洁。
- 冒烟：三种稀有度各抽几次听声看光（EditMode 概率测试已有，不动）。

## T6 feat/shop-portrait（左侧立绘位，3 列缩窄）

- `MapShopView` 顶部常量区（布局唯一入口）：格子 372→292（3×292+2×22=920），列表区缩窄左移，左侧立绘列约 230 宽；格内图标/名字/价格/效果偏移同步。
- 立绘先用现有售货员角色图（`yellow_shop_owner_down_1.png`）放大 + Point 采样，真立绘后补。
- `MapShopViewLayoutTests` 更新 + 新增「立绘不与列表区重叠」一条；截图对照验收。

## T7 test/editmode-baseline（15 条存量失败归零）

- 读 `Logs/editmode_all_20261027.xml` 列全 15 条；逐条定性：断言过期→修测试（GameBootstrapper 数据条数类）；代码 bug→修代码；EditMode 天生做不了（场景切换 / DontDestroyOnLoad）→ 按**工程既有惯例**标 `[Explicit]`/`[Ignore]` 并注明原因。
- 全量 batchmode 复跑：目标 0 失败（或只剩明确标注项），更新基线记录。

## T8 推送

- 全部合并后 `git push origin main`；失败则 `git -c http.proxy=http://127.0.0.1:7897 push origin main`。

## 全程纪律

- 每任务独立分支串行（main 只收 merge --no-ff），一个改动一个 commit，提交信息写清改了什么/为什么。
- 改前备份 `_backup_<事项>_<日期>\`；每次改码后 Ctrl+R 编译 → `python Tools/extract_compile_errors.py` 0 error 才算过闸。
- UI 验收一律截图；怀疑渲染问题先 PIL 像素采样，不信肉眼。
- Unity 开着时 batchmode 进不去：全量测试/批处理安排在你关 Unity 的窗口；Play 冒烟需要你手动的我会明确列步骤。
- batchmode 跑完检查 `Library/LastSceneManagerSetup.txt`。

## 账上还挂着、本轮不动的（需要时点名即做）

金钱补给（候选方案已列）｜卡牌价格阶梯验证｜商店图标丢失复现（等你再遇到发 Console 警告）｜CS0618 清理 5 处｜HomeMapScene 旧场景登记或删除｜10 个历史遗留 Windows 计划任务清理｜设计层三项（结局阈值 80% 偏窄 / Boss 无机制差异 / 事件系统近空）。