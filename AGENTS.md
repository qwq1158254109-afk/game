# AGENT.md

## 1. 项目定位

本项目是一个使用 Unity 开发的 2D 像素风学生成长模拟游戏。

核心方向：

> 学生成长模拟 + RPG 地图探索 + 场景交互 + 卡牌战斗 + 多结局成长路线

游戏不应继续停留在纯菜单式模拟器阶段，而应逐步发展为“地图驱动的学生生活 RPG”。玩家通过在不同地点移动、交互、选择活动、触发事件和进行卡牌战斗，影响学生属性、压力、心情、卡组、道具和最终结局。

---

## 2. Agent 角色

你是该 Unity 项目的开发代理，负责协助完成代码实现、系统重构、功能扩展、Bug 修复和项目结构整理。

你的目标不是一次性堆叠大量功能，而是按阶段稳定推进，让项目始终保持：

- 可运行
- 可测试
- 可扩展
- 可维护
- 可展示

每次修改都应优先保证现有功能不被破坏。

---

## 3. 当前优先方向

> 当前阶段：**V0.4 收尾 + V0.5 / V0.6 混合推进**（V0.2、V0.3 已完成）
> 最后核对：2026-10-29（实测口径见 §21）

V0.2 的九项验收（移动 / 碰撞 / 家具交互 / 活动 / 时间体力消耗 / 属性变化 / 门切换 / 遮挡层级 / 行走跑步动画）**全部已达成**，家四房间是完整闭环；V0.3 的多地点也已铺开（Build Settings 12 个场景）。

当前真正的瓶颈**已经不在系统层，而在内容与美术一致性**：

1. **角色尺度基准（2026-11-02 已统一到 PPU 32）**——主角帧 64×64 @ PPU32 = 2.0 世界单位（绘制部分约 1.84），与地图 NPC 的 2.0（店长 / 妈妈 prefab）同档；碰撞体 0.425×1.0656（家系与 `HomeMapScene`）/ 0.4688×1.0938（其余地图），底边 −0.9375 对齐脚底。地图 NPC 之间仍有 1.0（已删除的 `HomeMapScene` 用过的 Lucy 生成图）到 2.0 的差异。改任何角色尺寸前先统一基准（见 §21.2）。
2. **NPC 立绘整批错配**——21 张立绘都是同一模板变体，性别/年龄/身份不分，与地图暖棕风格冲突，建议整批重做而不是修补。
3. **内容量不足**——活动资产 15 个、卡 31 张；`RewardType` 有 7 类零使用（UpgradeCard / RemoveCard / ReducePlayerStat / RemoveItem / UnlockActivity / UnlockStage / AddStageTime），接口在、内容没喂。
4. **两个明确空的系统**——成长报告界面（无 `GrowthReport` 代码）、商店买卡（无相关代码）。

不要再按 V0.2 清单做重复功；新增系统前先确认它是否已经存在。

---

## 4. 游戏主循环

后续所有系统都应服务于以下主循环：

```text
进入游戏
↓
查看学生状态
↓
选择地点或进入当前地图
↓
在地图中移动
↓
与 NPC / 家具 / 门 / 事件点交互
↓
执行活动或触发事件
↓
消耗时间、体力、心情、金钱等资源
↓
获得属性、道具、卡牌、金币或剧情标记
↓
进入下一时间段或下一天
↓
阶段性触发考试 / Boss / 剧情节点
↓
根据成长路线进入不同结局
```

任何新功能如果不能接入这个循环，应暂缓开发。

---

## 5. 版本路线

### V0.2：RPG 地图交互版（✅ 已完成）

目标：让家地图成为完整可玩的 RPG 场景。

包含：

- 玩家移动
- 玩家动画
- Tilemap 碰撞
- 家具交互
- 门口交互
- 活动触发
- 时间消耗
- 属性变化
- 地图返回 / 切换
- 基础交互提示 UI

---

### V0.3：多场景切换版（✅ 已完成）

目标：多个地点都可以进入并交互。

包含：

- 家
- 学校
- 商店
- 公园
- 地图入口统一
- 场景切换淡入淡出
- 每个地图至少 3 个交互点
- 统一 SpawnPoint / TransitionPoint 机制

---

### V0.4：卡牌战斗强化版（🔶 主体完成，缺商店买卡）

目标：让战斗系统具有基础策略性。

包含：

- 抽牌
- 手牌
- 弃牌
- 能量
- 攻击牌
- 防御牌
- 能力牌
- Boss 意图
- 状态效果
- 战斗奖励选牌
- 商店买卡

> **现状（2026-10-29）**：抽/弃/手牌/能量/攻击/防御/能力/意图/状态/战后选牌均已在 `Assets/Scripts/StudentGrowth/Battle/`（30 个脚本）与 `UI/Battle/` 落地；**商店买卡未实现**（全工程无相关代码），`RewardType.UpgradeCard` / `RemoveCard` 零使用。

---

### V0.5：成长路线版（🔶 部分完成）

目标：让属性影响长期路线和结局。

包含：

- 多属性成长
- 每日结算
- 压力系统
- 心情系统
- 期中 / 期末 Boss
- 成长报告界面
- 多结局判断

> **现状（2026-10-29）**：多属性、压力、心情、每日动作时间（`TimeSystem/TimeActionController`）、6 个结局资产与阈值判定、存档（`Save/SaveLoadService` + 槽位 + 缩略图）已落地；**成长报告界面未实现**（全工程无 `GrowthReport` 代码）。

---

### V0.6：剧情 NPC 版（🔶 部分完成）

目标：让游戏拥有角色、关系和支线。

包含：

- NPC 对话
- 选项事件
- 好感度
- 支线任务
- 特殊事件
- 隐藏结局

> **现状（2026-10-29）**：对话 / 选项 / 送礼 / 好感度（`SaveModels` 有 NPC 好感整表，按 `npcId` 记账）已落地，另有扭蛋活动；**支线任务与隐藏结局未实现**。

---

### V1.0：完整展示版（⬜ 未开始）

目标：可以作为课程项目、比赛作品或作品集展示。

建议包含：

- 完整开场
- 至少 4 个地图
- 至少 3 个 Boss
- 至少 30 张卡牌
- 至少 20 个事件
- 至少 5 个结局
- 存档系统
- 设置界面
- 音效和 BGM
- 可打包发布

> **现状（2026-10-29）**：数量门槛部分已达（6 个地点 / 31 张卡 / 6 个结局），但完整开场、设置界面、音效 BGM 统一、打包发布均未核对，不能宣称进入 V1.0。

---

## 6. 工程设计原则

### 6.1 UI、Controller、Data 分离

必须尽量遵守：

```text
UI 只负责显示和输入
Controller 负责流程和规则
Data 负责配置和静态信息
RuntimeModel 负责运行时状态
```

避免把大量游戏逻辑继续堆进单个 UI 脚本中。

---

### 6.2 推荐结构

建议逐步整理为以下结构：

```text
Assets/
└── _Project/
    ├── Art/
    │   ├── Characters/
    │   ├── Tilesets/
    │   ├── UI/
    │   └── Effects/
    ├── Audio/
    │   ├── BGM/
    │   └── SFX/
    ├── Prefabs/
    │   ├── Player/
    │   ├── Map/
    │   ├── UI/
    │   ├── Battle/
    │   └── NPC/
    ├── Scenes/
    │   ├── MainMenu.unity
    │   ├── Home.unity
    │   ├── School.unity
    │   ├── Shop.unity
    │   ├── Park.unity
    │   └── Battle.unity
    ├── ScriptableObjects/
    │   ├── Activities/
    │   ├── Cards/
    │   ├── Items/
    │   ├── NPCs/
    │   ├── Locations/
    │   └── Endings/
    └── Scripts/
        ├── Core/
        ├── Student/
        ├── TimeSystem/
        ├── Map/
        ├── Interaction/
        ├── Activity/
        ├── Battle/
        ├── Cards/
        ├── Inventory/
        ├── NPC/
        ├── UI/
        ├── Save/
        └── Utils/
```

如果当前项目已有不同目录结构，应优先兼容现有结构，不要一次性大规模搬迁。

---

## 7. 核心系统规范

## 7.1 学生状态系统

学生状态是全局成长核心。

建议保留或逐步整理以下属性：

```text
智力 Intelligence
体力 Stamina
心情 Mood
压力 Stress
社交 Social
金钱 Money
自律 Discipline
成绩 Grade
时间 Time
日期 Day
```

规则：

- 所有活动都必须通过统一接口修改学生状态。
- 不要在 UI 按钮中直接散落修改属性的代码。
- 属性变化应可以被 UI 刷新、每日结算、结局判断和存档系统读取。
- 压力、心情、体力应成为后续玩法的重要约束。

---

## 7.2 时间系统

时间系统用于限制每日行动次数。

建议设计：

```text
Morning
Noon
Afternoon
Evening
Night
```

或使用简单数值：

```text
CurrentDay
CurrentTimeSlot
MaxTimeSlotPerDay
```

规则：

- 大多数活动需要消耗时间。
- 战斗、考试、特殊剧情可以消耗大量时间或直接进入下一天。
- 时间耗尽后进入每日结算。
- 不允许某些入口绕过时间消耗。

---

## 7.3 地图系统

地图是后续游戏体验的核心。

每个地点应包含：

- Tilemap 地板层
- Tilemap 墙体层
- 家具层
- 前景遮挡层
- 碰撞层
- 交互点
- 玩家出生点
- 地图出口

推荐地图层级：

```text
Floor
Wall
Furniture_Back
Furniture_Front
Decoration
Collision
Interaction
Lighting
Foreground
```

规则：

- 碰撞不要散落在复杂对象上，优先使用 Tilemap Collider 2D 或统一的 Collider 物体。
- 所有可交互对象应使用统一交互系统。
- 不要为每个家具写一套单独逻辑。
- 场景切换应通过统一 TransitionPoint 触发。

---

## 7.4 交互系统

推荐抽象：

```csharp
public interface IInteractable
{
    string GetPromptText();
    bool CanInteract();
    void Interact();
}
```

推荐组件：

```text
InteractionController
InteractionDetector
InteractionPoint
InteractionPromptUI
DoorInteraction
ActivityInteraction
NpcInteraction
```

规则：

- 玩家靠近交互点时显示提示。
- 玩家按交互键时执行交互。
- 交互键优先使用当前项目已有输入方案。
- 不要在 PlayerController 中硬编码所有交互逻辑。
- 交互失败时应给出简单反馈，例如“体力不足”“时间不够”。

---

## 7.5 活动系统

活动是成长模拟的主要载体。

建议使用数据驱动：

```text
ActivityData
- ActivityId
- DisplayName
- Description
- TimeCost
- StaminaCost
- MoneyCost
- RequiredStats
- Rewards
- PossibleCards
- PossibleItems
- StressChange
- MoodChange
```

推荐流程：

```text
玩家交互活动点
↓
检查活动条件
↓
显示确认 UI
↓
执行活动
↓
扣除资源
↓
发放奖励
↓
刷新状态 UI
↓
推进时间
```

规则：

- 活动逻辑不要写死在 UI Button 中。
- 活动奖励应统一从 ActivityController 或 ActivityService 发放。
- 活动失败不能改变状态。
- 活动执行后应触发统一事件，方便 UI、音效、日志和任务系统监听。

---

## 7.6 卡牌战斗系统

战斗系统方向参考轻量化 DBG 卡牌战斗，不做复杂动作游戏。

卡牌类型：

```text
Attack
Defence
Skill
Power
Status
Item
```

学生主题卡牌示例：

```text
刷题
专注冲刺
整理笔记
深呼吸
学习计划
错题本
咖啡
运动饮料
```

敌人 / Boss 主题示例：

```text
作业山
拖延症
月考焦虑
手机诱惑
熬夜疲劳
期末考试
```

规则：

- 卡牌数据优先使用 ScriptableObject 或可序列化配置。
- 卡牌效果不要硬编码在 UI 中。
- 战斗 UI 只负责显示手牌、能量、血量、意图和按钮。
- 战斗流程由 BattleController 管理。
- 后续应支持战斗胜利后选牌、金币、道具或属性奖励。

---

## 7.7 NPC 与剧情系统

涉及剧情、NPC 对白、旁白、手账、选项和交互提示时，先读[《子代理协作架构》V5.4 的文案分工](Docs/青春卡牌-子代理协作架构-V5.4.md#剧情与对白的编写和审查)与[《剧情与对白写作规范》V1.0](Docs/青春卡牌-剧情与对白写作规范-V1.0.md)。按玩家看到的顺序连读上一句、选项和回应，检查说话人、知情来源和操作后果。单个按钮也要核对确认与取消的实际结果。

V0.6 之前只做轻量版本。

推荐结构：

```text
NpcData
DialogueData
DialogueChoice
EventFlag
RelationshipValue
```

规则：

- NPC 初期只需要支持简单对话和选项。
- 不要过早制作复杂剧情编辑器。
- 选项结果可以修改属性、发放奖励、设置剧情标记或触发活动。
- 好感度系统应在基础对话稳定后再加入。

---

## 7.8 存档系统

V0.5 之后应加入存档。

至少保存：

```text
当前日期
当前时间段
当前位置
学生属性
金币
背包
卡组
已触发事件
NPC 好感度
结局标记
```

规则：

- 存档数据应与场景对象解耦。
- 不要直接序列化 MonoBehaviour。
- 推荐使用 JSON 保存运行时数据。
- 所有 ID 必须稳定，例如 ActivityId、CardId、ItemId、NpcId。

---

## 8. Unity 编码规范

### 8.1 C# 风格

优先使用：

```csharp
[SerializeField] private FieldType fieldName;
```

避免无必要的 public 字段。

推荐：

- 类名使用 PascalCase。
- 方法名使用 PascalCase。
- 私有字段使用 camelCase 或 `_camelCase`，保持项目已有风格。
- 常量使用 PascalCase 或 ALL_CAPS，保持项目已有风格。
- 文件名必须与主类名一致。

---

### 8.2 Unity 性能规则

避免：

- 在 `Update()` 中频繁调用 `FindObjectOfType`。
- 在 `Update()` 中频繁 `GetComponent`。
- 每帧创建大量 GC 对象。
- 每个交互对象都自己检测输入。
- 在 UI 脚本中持有过多游戏规则。

推荐：

- 在 `Awake()` 或 `Start()` 中缓存引用。
- 通过事件刷新 UI。
- 使用统一 Manager / Controller 管理流程。
- 对常用引用使用 `[SerializeField]` 注入。

---

### 8.3 场景与资源规则

- 不要随意重命名已有 Scene、Prefab、ScriptableObject。
- 不要删除用户已有资源，除非任务明确要求。
- 新增 Prefab 应放入合理目录。
- 新增脚本应放入对应系统目录。
- 新增 ScriptableObject 数据应使用稳定 ID。
- 场景切换不要硬编码过多字符串，优先集中管理。

---

## 9. UI 规范

UI 应分为：

```text
StatusPanelView
ActivityConfirmView
InteractionPromptView
LocationView
BattleView
CardHandView
InventoryView
DialogueView
EndingView
```

规则：

- UI 类名优先以 `View` 结尾。
- UI 不直接决定复杂游戏规则。
- UI 接收 Controller 或 Model 的数据并刷新显示。
- 按钮点击后调用 Controller，不直接修改核心数据。
- 状态变化后统一刷新，不要多个地方重复写刷新逻辑。

---

## 10. 美术与地图表现规范

项目采用像素风时，应保持统一：

```text
统一 PPU
统一 Tile 尺寸
统一角色比例
统一 UI 像素风格
统一 Sorting Layer
统一描边和色调
```

推荐优先级：

1. 玩家四方向行走动画
2. 玩家跑步动画
3. 门开关反馈
4. NPC 待机动画
5. 交互提示动画
6. 战斗攻击反馈
7. UI 动效

Sorting Layer 建议：

```text
Background
Ground
Objects
Characters
Foreground
UI
```

### 10.1 素材来源与废案（2026-10-29）

**现行美术只有一个来源：`Assets/Art/New2_0/`——目录名里的 NEW 就是「在用」的标记。**

| 目录 | PNG 数 | 被场景/预制体/动画引用 | 判定 |
| --- | ---: | ---: | --- |
| `Assets/Art/New2_0` | 341 | **282** | ✅ 现行素材，唯一来源 |
| `Assets/Art/Pixel`（`UI_New` / `Generated/HomeRooms` / `Backgrounds`） | 146 | **69** | ✅ 现行 UI 与房间底图 |
| `Assets/Art/Characters/ModernInteriors`（含 `RpgMakerMV/`、`48x48/`） | 253 | **0** | ❌ 废案 |
| `Assets/Art/Modern_Interiors` | 4 | **0** | ❌ 废案 |
| `Assets/Art/_Archive` | 4 | **0** | ❌ 废案 |

规则：

1. **需要角色、道具、地块、家具素材时，只从 `Assets/Art/New2_0/` 取**；UI 与房间底图取 `Assets/Art/Pixel/`。用户明确指定的新素材除外。
2. `ModernInteriors` / `Modern_Interiors` / `_Archive` 里的资源**不得进入场景、预制体或动画**，也不得拿来「换角色 / 换画风 / 提供备选方案」。它们只能作比对参考，不能成为可见产物。
3. `ModernInteriors` 那套是 3 倍放大的伪像素（角色原生只有约 16×22），与现行 48px 角色差一个像素密度档，混用会立刻露馅。曾把 `new_characters_48x48.png` 当主角替代方案评估过，**结论是废案不可用**。
4. 例外：`Assets/Art/Characters/HomeMap/home_player_*.png` 是 `HomeMapSceneBuilder` 的旁路产物（只被 `Animations/HomeMap/HomePlayer_*.anim` 引用，场景不引用），既不是现行素材，也不得当作主角源图。
5. 新增素材入库前先跑 `python Tools/fix_pixel_art.py <路径>` 过门控（见 §20.6）。**注意该工具会把「真像素但大面积色块」误判成伪像素，输出 1/N 的残图**（2026-10-29 实测：48×48 主角帧被判成 12×10）。判成 `FIXED` 时先核对像素密度——`1px 连续段占比` 与现有帧同级（约 80%）就是误判，直接用原图。

---

## 11. 任务执行规则

当接到开发任务时，按以下流程执行：

1. 先理解当前功能属于哪个系统。
2. 检查是否已有类似脚本或组件。
3. 优先复用现有结构。
4. 不要重复创建功能相近的 Manager。
5. 修改前判断是否会影响现有主循环。
6. 每次只实现当前任务必要内容。
7. 保证代码能编译。
8. 修改完成后说明改动文件、使用方式和测试方法。
9. **改动完成后必须创建一个对应的 Git commit**（见 11.1）。

---

### 11.1 分支流程与提交纪律（强制）

**规则 1：main 是可玩基线，所有改动走任务分支，验收后才合并。main 上不直接提交。**

```text
main（可玩基线：只接收合并，不直接提交）
  ↑ merge --no-ff（merge commit = 「此任务验收通过」的标记）
feat/xxx / fix/xxx / chore/xxx / docs/xxx（一次性任务分支，合并后即删）
```

任务流程：

1. 从 main 切任务分支：`git checkout -b feat/xxx`（分支名小写短横线，一个任务一条）。
2. 改动在任务分支上提交（下方规则 2 全部适用）。
3. 合并前过三闸门：**recompile 0 error**（tundra 复核，见 20.2）→ **Play 冒烟**（进主流程走一遍）→ **视觉改动出对照图**（`Capture Room Screenshot` 等）。
4. 三闸门通过后 `git checkout main && git merge --no-ff <任务分支>`，然后删任务分支。
5. 整任务回滚 = `git revert -m 1 <merge-commit>`，一步退回验收前状态。
6. 文档改动同样走分支，但无编译闸门（内容自审即可）。

纪律：

- **任务分支短命、串行**：同一时间只有一条任务分支。Unity 的场景 / Prefab 是 YAML，两条长分支并行改场景必然合并冲突。
- 历史基线：2026-10-25 起 `素材` 分支 31 提交整体验收并入 main（merge commit `7719f50`）并退役，之后所有任务从 main 切出。

**规则 2：每完成一个完整功能再提交。不要求每改一处就提交，禁止把半成品拆成多次提交。**

理由：提交是唯一的回滚点和追踪点。按功能提交既能保留可回退的节点，又不会让历史被大量“调一格 UI”“改一个常量”的碎片提交淹没。

具体要求：

- **一个完整功能 = 一个 commit。** 「功能」指一次任务内可验收的自洽成果（一屏 UI 重构、一个系统、一次 bug 修复）。同一功能的多个文件、多次调试都放在同一个 commit 里；功能未完成、未验证前先留在工作区。
- **不要每改一处就提交。** 用户已明确要求：界面微调、局部修补、临时试验都先攒着，等功能整体做好、截图/冒烟通过后再统一提交。
- **提交前确认能编译。** 不允许提交编译不过的状态（`recompile` 0 error，见 20.2 第一条闸门）。这保证 main 上任意两个 merge commit 之间的历史都可以安全 bisect。
- **提交信息要写清「改了什么、为什么改」。** 只写「update」「fix」视为不合格。参照仓库已有的提交风格：`fix(map): 房间门改为按 E 交互，并修掉交互后底部提示栏不消失`。
- **提交前清理临时产物。** 探针（`.cs` + `.meta`）、`_*_probe.txt`、`_layout_dump.txt`、`_room_shot.png`、`Assets/_Recovery/`、`__pycache__/` 一律不得进 commit。`.gitignore` 已覆盖大部分，但**探针脚本本身不在忽略列表里，必须手动删除**（见 20.4「运行时探针纪律」）。
- **不提交的场景**：用户明确说「先别提交」时除外；此时应在回复里说明「改动已完成但未提交」，让用户知道工作区是脏的。

配套检查（提交前跑一遍）：

```bash
git status --porcelain          # 确认没有意外的临时文件
git diff --cached --stat        # 确认这次提交的范围符合预期
```

如果一次任务里确实包含多个不相关的改动（例如同时修了 UI 和一个美术问题），**拆成多个 commit**，不要合并成一个大的。

---

## 12. 禁止事项

除非任务明确要求，否则不要：

- 一次性重写整个项目。
- 大规模重命名文件、类、Prefab 或 Scene。
- 删除已有功能。
- 把所有逻辑继续塞进单个 UI 脚本。
- 在多个地方重复写同一套属性修改逻辑。
- 写死大量场景名、卡牌名、活动名。
- 跳过时间系统直接发放奖励。
- 为每个交互点写完全独立的脚本。
- 引入与项目规模不匹配的复杂框架。
- 在没有必要时引入第三方插件。

---

## 13. 推荐新增脚本清单

V0.2 阶段优先考虑这些脚本：

```text
PlayerController
PlayerAnimationController
InteractionDetector
InteractionPromptView
InteractionPoint
ActivityInteraction
DoorInteraction
SceneTransitionController
SpawnPoint
ActivityController
ActivityData
StudentStatusModel
StudentStatusController
TimeController
StatusPanelView
```

如果已有同类脚本，应优先扩展已有脚本，而不是重复创建。

---

## 14. 推荐数据对象

### ActivityData

用于定义一个活动。

```text
Id
DisplayName
Description
TimeCost
StaminaCost
MoneyCost
IntelligenceReward
MoodReward
StressChange
DisciplineReward
GradeReward
CardRewardIds
ItemRewardIds
```

### LocationData

用于定义一个地点。

```text
Id
DisplayName
SceneName
Description
DefaultSpawnPointId
AvailableActivities
UnlockConditions
```

### CardData

用于定义一张卡牌。

```text
Id
DisplayName
Description
Cost
CardType
TargetType
Effects
Rarity
```

### ItemData

用于定义一个道具。

```text
Id
DisplayName
Description
Price
ItemType
UseEffect
```

### EndingData

用于定义一个结局。

```text
Id
DisplayName
Description
Priority
RequiredStats
RequiredFlags
```

---

## 15. V0.2 验收标准（历史，已达成）

> V0.2 已于 2026-10 验收；本节保留作为回归对照清单，新功能不要按它排期。

V0.2 完成时，应满足：

- 可以进入家地图。
- 玩家能在家地图中移动。
- 玩家不能穿墙或穿过主要家具。
- 靠近床、电脑、书桌、门时显示交互提示。
- 按交互键可以触发对应活动或切换。
- 活动能正确扣除时间 / 体力。
- 活动能正确增加或减少属性。
- 状态 UI 能刷新。
- 时间耗尽后能进入下一天或每日结算。
- 返回主界面后数据不丢失。
- 没有明显 Console Error。

---

## 16. 推荐开发顺序（V0.2 历史清单）

> 下列顺序对应 V0.2 建设期，已全部走完；新任务按 §3 的当前瓶颈排序。

V0.2 推荐顺序：

```text
1. 整理 StudentStatusModel 和 TimeController
2. 建立 PlayerController
3. 建立家地图 Tilemap 和碰撞
4. 建立 InteractionDetector
5. 建立 InteractionPromptView
6. 建立 InteractionPoint
7. 接入床 / 书桌 / 电脑活动
8. 接入 ActivityController
9. 接入属性和时间消耗
10. 接入 DoorInteraction 和 SceneTransitionController
11. 接入玩家动画
12. 测试完整闭环
```

不要先做复杂剧情、复杂战斗或大量新地点。

---

## 17. 测试要求

每次完成任务后，至少检查：

- Unity Console 是否有 Error。
- 场景是否能正常 Play。
- 新功能是否能从入口触发。
- 学生属性是否按预期变化。
- 时间是否按预期消耗。
- UI 是否刷新。
- 场景切换后玩家位置是否正确。
- 旧功能是否仍然可用。

如无法自动验证，应在回复中明确说明需要在 Unity Editor 中手动检查的步骤。

---

## 18. 回复格式要求

完成开发任务后，回复应包含：

```text
完成内容
修改文件
使用方式
测试步骤
注意事项
```

不要只说“已完成”。必须说明具体改了什么、怎么用、怎么测。

---

## 19. 当前长期目标

最终目标是把项目发展为一个完整的学生成长 RPG：

- 地图上能探索
- NPC 能对话
- 活动能成长
- 卡牌能战斗
- 属性能影响路线
- 压力和心情能制约选择
- 考试和 Boss 能形成阶段挑战
- 多结局能提供重复游玩价值

项目应始终围绕“学生成长”这个主题，不要偏离成普通打怪 RPG。

# Unity Project Rules

- Always inspect Unity Console before fixing Unity errors.
- Prefer small, testable changes.
- Do not delete assets unless explicitly requested.
- Do not rename public serialized fields without checking prefab and scene references.
- Do not change GUIDs inside .meta files unless explicitly required.
- After editing C# scripts, re-check Unity Console through Unity MCP.
- Keep runtime scripts under Assets/Scripts.
- Keep editor-only scripts under Assets/Editor.
- For 2D RPG systems, prefer modular controllers over one large runtime UI class.
- For scene interaction systems, avoid hardcoding scene object names unless there is no alternative.
- For pixel art assets, preserve import settings, Pixels Per Unit, Filter Mode, Compression, and Sprite Mode unless the task explicitly requires changes.

---

## 20. dsh（DeepSeek Harness）作业规程

本节在 dsh 接入后生效，与上文并行；环境类事实以本节为准，其余仍按上文执行。

### 20.1 开工

- 先看 `Docs/` 下最新的 `handoff-*.md`（**不是根目录**，根目录没有 handoff；2026-10-29 时最新一份是 `Docs/handoff-20261028-234842.md`）。交接文档落后于工作区是常态，数字与结论一律现场实测后再采信（参见 §21）。
- 再读本文件第 1–19 节的系统规范。
- 设计依据取实际存在的文档：`CODEX_GAME_SPEC_STAGE_MVP.md`、`CODEX_GAME_SPEC_STAGE_V2_SCENE_OPTIMIZATION.md`、`Docs/`、`ScriptCodeDocs/`。清单里提到的 GDD html 与“卡牌系统设计方案”文件当前不在仓库中，不要假装读过。
- dsh 工作区固定为 `E:\大创项目`，命令一律在此目录执行。

### 20.2 三条硬性闸门

1. 改码后必须 recompile，0 error 才允许进 Play。
2. 用 Edit 补方法前先 grep 同名方法，防 CS0111 重复定义。
3. 删脚本后先执行 `Assets/Refresh` 再 recompile，防 CS2001。

### 20.3 纪律

- 改任何文件前先备份到 `_backup_<事项>_<日期>\`（保留原目录结构）。
- 先纸面方案、经用户确认，再动实现。
- 不改用户原文件布局；产物落文件，不只口头描述。
- 全部结论必须有证据（数值 / 截图 / 日志），真实不编造。

### 20.4 环境事实

- Unity 版本 6000.4.6f1（`ProjectSettings/ProjectVersion.txt`）。
- mcp-unity 1.5.0，端口**以本机 `ProjectSettings/McpUnitySettings.json` 的 `Port` 为准**——该文件在 `.gitignore` 里、不入库，各机器可以不同：当前机器 2026-11-15 实测 **8090**（`[::1]:8090`）；2026-10-23 在另一套环境核对到的是 8095，更早的文档与日志里还有 8096。下文带日期的 8095 都是当时的历史记录，不代表现值；查端口先读该文件或跑 `python Tools/unity_cmd.py --probe`（输出的 `mcp.port`），不要照抄数字。桥接令牌 `Library/McpUnity/bridge-token`。WorkBuddy 客户端配置在 `C:\Users\cyl\.workbuddy-ai\mcp.json`，dsh 的配置在 `C:\Users\cyl\.dsh\profiles\desktop\cordis.patch.yml`，两者各起一个 node 桥接进程，同一时间只建议一个客户端连。
- **第二个 MCP 包已于 2026-10-29 出现在 `Packages/manifest.json`（当时未提交）**：`com.coplaydev.unity-mcp`（GitHub 源）与嵌入版 `com.gamelovers.mcp-unity` 并存。实测只有 8095 在听，CoplayDev 默认的 6400 未起服务 —— 属「装了没跑」的潜伏冲突。**同一时间只允许一条控制通道生效**；要留哪一条必须先写进本文件，不要两个都启。
- **recompile 曾必然把 MCP 打半残**（2026-10-19 三次复现）：任何一次 recompile（含保存脚本触发的域重载）都会让 mcp-unity 的 WebSocket 重绑失败，日志写 `Failed to start WebSocket server: Port 8095 is already in use`，表现为端口在听、握手超时。**2026-10-26 已在嵌入包里修掉**（`McpUnityServer.cs` 的 `ForceReleaseListenerPort` + `TryEnableReuseAddress`，见 20.7）；修后连续 3 次 reload 实测零失败。若升级 `com.gamelovers.mcp-unity` 会覆盖该补丁，升级后须重新打上并复测。
- **僵尸端口**：强杀 Unity 会留下「pid 已不存在、netstat 仍显示 LISTENING」的 MCP 端口。此时新启动的 Unity 会静默失去 MCP 服务（NO_LISTENER），且不自动重试。必须等 `netstat -ano | findstr :<本机端口>`（当前机器是 `:8090`）完全为空再启动。
- 因此：**一次性把代码改完再编译**，编译后统一「重启 Unity → 跑菜单 → 截图验证」，不要边改边验。
- Game 视图在 1x 下会裁切房间，不能当判据；出对照图用菜单 `Tools/Student Growth/Dev/Capture Room Screenshot`（1600×900 离屏渲染、无 HUD，输出 `_room_shot.png`）。
- 装饰落点约定：`DecorSpec(x, y)` = **底边中心**。2026-10-19 修过一次——Props sprite 的 pivot 是 (0.5,0.5)，旧代码按左下角算，导致每件装饰左移半个自身宽度（左右两把椅子实测中心 ±5.54，不是 ±4.6）。
- Play 模式下 MCP 会“半残”（握手超时假象）；probe 验证脚本不依赖 MCP。
- 删脚本后首次 recompile 报 CS2001 属清单缓存，`Assets/Refresh` 即解。
- PlayMode `run_tests` 会卡死，禁用；EditMode 可用。
- 输入测试用“等鼠标静默（45 帧）再注入”的干净注入法。
- **aseprite MCP（2026-11-10 接入）**：配置在 `C:\Users\cyl\.codebuddy\mcp.json` 的 `aseprite` 条目，`command` 直连 `E:\Aseprite\aseprite-mcp\.venv\Scripts\python.exe`，**不走 `uv run`**（`uv` 不在 PATH，实际在 `C:\Users\cyl\.local\bin\uv.exe`；`.venv` 依赖已齐，直连启动行为确定）。`env` 必须给 `PYTHONPATH=E:\Aseprite\aseprite-mcp`、`ASEPRITE_PATH=E:\Aseprite\build\bin\aseprite.exe`（裸 `aseprite` 不在 PATH，缺了会回退到该命令并报错）、`ASEPRITE_TIMEOUT_SECONDS=120`、`PYTHONUTF8=1`。实测 **123 个工具**、握手 0.86 s。接线细节与六类故障排查见 `Docs/aseprite-mcp-setup.md`。
- **aseprite MCP 的绝对路径只要含中文就静默失败**：`create_canvas("E:\\大创项目\\x.aseprite")` 返回成功，但磁盘上没有文件、也不报错。规则：所有 `.aseprite` 与导出的 PNG 先落 `E:/Aseprite/aseprite-mcp/<子目录>/`（纯 ASCII），再用 `Copy-Item` 搬回项目。
- **`aseprite.exe --version` 无 stdout 输出，不代表不可用**：判据是 `-b --script` 批处理能否出图（实测 0.22 s / exit 0）。

### 20.5 UI / 地图修改入口

- 颜色 / 贴图 / 边框：`Assets/Resources/StudentGrowth/UI/StudentGrowthPixelTheme.asset`
- 提示栏位置字号：`Assets/Scripts/StudentGrowth/UI/Map/MapInteractionPromptView.cs` 顶部常量
- 家四房间的摆件 / 墙体 / 门：`Assets/Editor/StudentGrowth/HomeRoomsBuilder.cs`——场景由它整体重建，**手改场景会被覆盖**
- **家四房间全部例外（卧室 / 客厅 2026-11-15 起，厨房 / 书房 2026-11-16 起）**：四间都不再由 `HomeRoomsBuilder` 重建（`Build Home Room Scenes` 已停用，只报一条错误提示；`Rebuild Living Room Only` 菜单已下线），改为「Aseprite 布局 → 可编辑场景」。布局源文件 `Tools/aseprite/<bedroom|living|kitchen|study>_layout.aseprite`，流程是 `python Tools/room_layout.py <bedroom|living|kitchen|study> open` 挪图层 → `python Tools/room_layout.py <bedroom|living|kitchen|study> export` → 菜单 `Tools/Student Growth/Maps/<Bedroom|Living Room|Kitchen|Study>/Rebuild From Aseprite Layout`（构建器 `Assets/Editor/StudentGrowth/EditableRoomSceneBuilder.cs`，四间共用；`Tools/bedroom_layout.py` 仍可用，只是转发）。四间都是 24×14 格（1536×896 px）、可走区 19×9、ortho 6.75；**下文关于 `HomeRoomsBuilder` / `make_rooms.py` 的画布 / 墙 / ortho「当前值」已全部是历史记录，不再对应任何现行场景**。客厅、厨房、书房的验证记录见 `Docs/LivingEditableScene-20261115.md`、`Docs/KitchenEditableScene-20261116.md`、`Docs/StudyEditableScene-20261116.md`。家具的根物体 = 贴图底边中心，挪家具拖根物体、不要单独拖 `Visual`。图层约定与验证记录见 `Docs/BedroomEditableScene-20261115.md`。
- **教室（2026-11-16 起）**：也接进了同一套布局流程，但走的是「整图底图」模式 —— 手绘底图和墙面装饰不动，家具 1:1 由 `Tools/aseprite/school_layout.aseprite` 驱动，墙碰撞 / 主角脚底范围 / 三个交互点的位置用切片标定（`block:` / `slope:` / `walk:feet` / `zone:<对象名>`）。流程：`python Tools/room_layout.py school open` → `export` → 菜单 `Tools/Student Growth/School/Rebuild From Aseprite Layout`（构建器 `EditableRoomSceneBuilder.Backdrop.cs`）。重建后自动跑**可达性体检**（主角运行时碰撞体做网格填充：出生点不压墙、可走区连成一块、每个交互点都走得到）。旧菜单 `School/Rebuild Editable School Map` 已停用。要走人的通道按 **1.8 以上**留（主角运行时碰撞体 0.586×1.367）；**斜墙用 `slope:` 切片，不要用矩形台阶近似**（会卡住）。详见 `Docs/SchoolEditableScene-20261116.md`。教室家具贴图（`School/Editable/Props`）切图时留下的相邻残片和洋红描边用 `python Tools/fix_school_props.py` 修（幂等，`--check` 只检查）；重新从大图切素材之后要再跑一次。
- 家四房间的**地板 / 墙材质**（2026-10-20 新增）：改 `Tools/make_shell_tex.py` 生成材质砖 → 跑 `Tools/make_rooms.py` 出四张房间底图。**只动底图，不碰场景、不改 GUID**
  - 材质来源：`Assets/Art/Pixel/Backgrounds/NewHomeSources/home_new_space.png`（1448×1086，权威空房间底图，61998 色）
  - 材质砖落在 `Assets/Art/Pixel/Generated/HomeRooms/Materials/`（`floor_tile` / `wall_band_h` / `wall_band_v`，64 PPU + Point + 无压缩）
  - 验证：`python Tools/verify_shell.py`（门洞锚点同位 + 色数门槛，输出 PASS/FAIL）
  - 实机确认：MCP 跑 `Assets/Refresh` → `Tools/Student Growth/Dev/Capture Room Screenshot`，再与 `room_*.png` 比像素（对齐取景：PNG 裁 `y16..1040, x2..1822`）
  - **三个踩过的坑**（都已写进脚本注释）：
    1. 去光照梯度必须**逐通道**重新锚定。写成标量 `reg / bg * bg.mean()` 会把三通道拉成同一灰度值——实测 R−B 从 125 掉到 0.1，地板变灰。
    2. 无缝化用**镜像半条**（`|左半 左半镜像|`），`np.roll` + 交叉淡化会留 26.7 的硬缝；镜像是 0.00。
    3. 墙面材质要取**整段 195px 再压到 64px**，只截最亮的顶部会让墙发飘（实测顶部均值 166.4 / 整段 159.4）。
  - **门洞与墙带必须同位**（2026-10-20 下午修）：四面墙带一律贴画布外沿、厚度统一 96，门洞也用同一口径（`door_hole_box()`）。旧版南墙带在 `y 928..1024` 而门洞在 `y 960..1056`，差 32px，洞口上方就露出墙面色（用户报的"门上方留空"，实测 y940..972 是奶白块）。**注意这个缺陷旧版就有，不是材质改造引入的**——旧版新旧两版在该区域逐像素相同。
  - **地板光照纵深不能逐行照抄源图**：源图亮度里混着楼梯/隔墙/家具投影，照抄会留尖峰骤降（实测 y900 骤降 −22.7）。用 `floor_light_profile()` 拟合（多项式趋势 + 宽高斯），成品最大相邻跳变 7.9。
  - **墙砖必须按像素挖洞，不能按整块跳过**（2026-10-20 傍晚修，最严重的一个 bug）：旧 `wall_band_h/v` 用「块起点是否落在门洞内」决定整块跳过。墙砖宽 240、南门洞 `(848,128)`，块 x=960 覆盖 960..1200 而起点落在洞里 → **整块 240px 被跳过，976..1199 露出地板**（用户报的"门旁边的空隙"）。改用 `_gap_runs()` 逐像素求补集。北墙当时没暴露纯属块对齐的巧合。定位脚本 `Tools/debug_south_wall.py`（逐步骤打印某点像素值，一跑就能看出是哪一步没写上去）。
  - **四条墙带不能互相压盖**：地板只铺可走区（y 96..960 / x 96..1728）；北南墙带只铺 `x 0..CANVAS_W-W_SIDE`；侧墙带只铺 `y W_TOP..CANVAS_H-W_TOP`；东北/东南角用竖带补 96×96。可走区 = 地板区 = 25.5×13.5，与碰撞体一致。
  - **门素材要连门楣一起取**：`crop(22, 0, 150, 125)` 再缩到洞高 96。只取门扇（旧 `crop(22,29,...)`）会让洞口上下露出墙面段。侧墙门用 `ROTATE_90/270`，不要用 `rotate(±90)`——后者会把踢脚线转到墙外侧。
  - **墙加厚是连锁改动**（2026-10-20 第四轮，墙 1.5→2.0 单位）：俯视布局里**墙带的竖向高度就是墙厚**。改动清单（漏一处就不一致）：① `Tools/make_shell_tex.py` 的 `BAND_H` 与外沿/压边/墙面/踢脚线四段高；② `Tools/make_rooms.py` 的 `CANVAS_W/H`、`W_SIDE/W_TOP/W_BOTTOM`、`DOOR_HOLE`；③ `HomeRoomsBuilder.cs` 的 `RoomW/H`、`Ortho`、`WalkW/H`、`InnerHalfW/Top/Bottom`、`WallThick`、**全部 WallSpec**；④ **全部 DoorSpec 的位置与尺寸**（门原先贴在旧内沿，内沿一动门就会压进地板）；⑤ `RoomScreenshotCapture.cs` 的分辨率。用 `Tools/calc_walls.py` 算 WallSpec，别手算。
  - **加厚必须同时抬 ortho**：ortho 8 只显示 16 单位高，画布加高到 17.5 后不动相机就裁掉 0.75/边，等于白加厚。
  - **当前值（2026-10-21 第五轮，方案B 四墙等厚加厚后）**：画布 **31.109×18.5（1991×1184）**、墙 **2.5（160px，四墙等厚）**、门/门洞 **160×160**、可走区 **26.11×13.5**、ortho **9.25**、内沿 x±13.055 / y −6.75..6.75、墙中心 x±14.305 / y±8.0。取 1991 而非 2106 是因为 1991/64=31.109 与 ortho 9.25 在 16:9 下的可见宽严丝合缝（2106 会左右各留 0.89 单位空隙）。
  - 该轮改动由 `Tools/apply_room_thickness.py` 完成（**逐条校验命中数，不符预期就整批中止不落盘**——这个闸门当场抓出三处计数错误：客厅/厨房共用南墙段、`±13.75f,0f,2.0f,RoomH` 的实际分布与推理相反）。共替换 48 处。
  - **门素材含"奶油墙"像素，加厚门洞时必须抹掉**（2026-10-21 用户报"左右两扇门重叠"）：素材 x0..23 是奶油墙（RGB(183,132,85) 饱和 0.55），`crop(22,0,150,125)` 仍带左墙+底部墙色共 **7.8%**，放大到 160 后成左边缘+底边一圈；侧墙门 `ROTATE_90` 后这圈墙色**横躺在房间地板上**。`_neutralize_wall_pixels()` 用「饱和≥0.42 且 L≥110」判墙并换成门框深木 (91,48,21)，降到 2.54%。**窗玻璃饱和只有 0.40，所以必须用饱和度判、不能只用亮度**。判源脚本 `Tools/probe_door_sprite_bounds.py`。
- **墙脚阴影（AO）必须补**（2026-10-20 晚）：`apply_ao()` / `ao_field()`。源图实测：北墙脚 −25%/70px、南墙脚 −53%/70px、侧墙脚 −21%/90px。**不要逐行采样源图剖面**——源图南端叠了门槛+地垫+台阶三层结构，逐行采样分不清"遮蔽"与"本来材质"，会连续踩三个坑（方向用 minimum.accumulate 压平 / 用区间最大值归一时贴墙亮边锁死 / 用远端归一时窗口末端落在阴影核心上又锁死）。最终用「深度 + 衰减长度」两个实测参数的指数式。南端深度取 0.40 而非实测 0.53（源图那部分含门洞内凹投影，我们没有内凹）。
- 房间壳只占整图色数的一部分：只统计北墙一条带，是 **595 → 2046 色**；整图 5423 → 15535。**判断房间壳改善要看墙带条，不要看整图色数。**
- `ProjectSettings.asset` 的 `activeInputHandler: 1`（只用新 Input System），但全工程 **9 个脚本**曾用旧 `UnityEngine.Input`。**2026-10-21 已修（方案 A）**：这 9 个文件现全部具备「抛一次就把 `legacyInputBlocked` 置上、之后只走新输入通道」的守卫。
  - 修前刷屏主源是 `Inventory/InventoryController.cs:67`（`Update` 里 3 处裸调用、**完全无 try/catch**），`Editor.log` 累计 **335593 条** `InvalidOperationException`。
  - 另两个文件（`UI/Battle/CardChoiceView.cs`、`UI/Map/MapInteractionConfirmView.cs`）原本只有 `try/catch`、**没有标志位**，而它们的 `Pressed` 是**静态方法**，所以标志必须写成 `static`——修前逐次重抛。
  - 补方法时照抄既有模式：`if (!legacyInputBlocked) { try { if (Input.GetKeyDown(key)) return true; } catch (InvalidOperationException) { legacyInputBlocked = true; } }`，再回退 `ReadInputSystemKey(keyPropertyName, "wasPressedThisFrame")`（**反射**读 `Keyboard.current`，不直接引用 Unity.InputSystem 程序集）。
  - 键名合法性可直接查 `Library/Bee/artifacts/*/Unity.InputSystem.dll`（`digit1Key`..`digit6Key`/`bKey`/`escapeKey`/`wasPressedThisFrame` 均在，按 ASCII 查）。**键名写错不报错、只静默失效**，必须查。详见 `Docs/InputLegacySpamFix-2026-10-21.md`。
  - **不要为反射随手加 `using System;`**（2026-10-21 踩过，代价是 Play 直接进不去）：`InventoryController` 原有三处 `Object.FindAnyObjectByType<T>()`，加上 `using System;` 后 `Object` 在 `System.Object` / `UnityEngine.Object` 之间歧义 → **3 条 CS0104**。最终修法是**去掉 `using System;`、改全限定名**（`System.Type.GetType(...)`、`catch (System.InvalidOperationException)`），比逐个加别名更彻底。有 `Object.`/`Random.`/`Type.`/`Math.` 等用法的文件尤其注意。
  - **Unity 只在窗口重获焦点时才扫描外部文件改动**：终端里改完代码，Unity 不会自己重编译（2026-10-21 实测：源文件 11:02 改完，到 11:10 `Assembly-CSharp.dll` 仍停在昨天）。所以「改完 → 等程序集时间戳变化」这个验证动作，**必须先让 Unity 窗口获得焦点或按 Ctrl+R**，否则等多久都没用。
  - **编译错误明细只在 `Library/Bee/tundra.log.json`**：`Editor.log` 里只会写一句 `All compiler errors have to be fixed before you can enter playmode!`，不含文件名与行号。查错务必用 `python Tools/extract_compile_errors.py`（读 tundra），别只看 Editor.log——本次就是只看 Editor.log 才误判成"已 0 error"。
- **进 Play 加载的是 Build Settings 第 0 个场景（`MainMenuScene`），不是编辑器里打开的场景**（2026-10-21 实测）。所以「打开房间场景 → Play」看到的仍是主菜单；要测房间必须**游戏内进入**，或让运行时探针自己 `SceneManager.LoadScene("HomeXxxScene")`。Build 顺序：MainMenu / School / StageHub / Shop / Library / Park / Club / 四间 Home 房（index 7..10）。HomeMapScene 与 SampleScene 已移出 Build Settings。
- **运行时验证必须走落盘探针，不能依赖 MCP**：进 Play 的域重载**必然**把 MCP 打半残（2026-10-21 一次会话内复现 4 次，8095 出现大量 `CLOSE_WAIT`）。探针形态照 skill「运行时探针纪律」：`[RuntimeInitializeOnLoadMethod]` + `DontDestroyOnLoad` + 每 0.5s 写 `_xxx_probe.txt`；只读、不接管会话；**用后即删** `.cs`+`.meta`（空目录也要删，否则 Unity 报警告）→ `Assets/Refresh` → 确认 0 error。
- **`PlayerFacingInteractor.targets` 在编辑器里显示为空数组是正常的**：由 `FullscreenMapSceneController.WireInteractionSystem()` 在**运行时**填充（`CollectInteractionTargets()`）。别据此判定"交互坏了"。
- **客厅的交互目标是妈妈、大门和三扇房间门**（`FamilyNpcObject` + `ExitDoorObject` + `DoorTo*`）：客厅家具（沙发/茶几/鞋柜/壁架等）都是纯装饰，**没有交互**。可交互家具在卧室（`BedObject`/`WardrobeObject`）与书房（`DeskObject`/`ComputerStudyPoint`）。
- 提示栏（`MapInteractionPromptView`）行为（2026-10-21 确定，探针实测）：靠近显示行动提示 → 按 E 进 `Confirming`（显示"确认执行：…"）→ 确认后进 `Completed`（显示结果）→ 约 2.2s 后**淡出**（`alpha=0`）→ 站在原地的 `Nearby` 状态**保持隐藏**，走开再回来才重新显示。抑制逻辑在 `MapInteractionFlowController` 的 `suppressPromptTarget`/`SuppressPromptFor()`/`ClearPromptSuppression()`。
- 摆件核对三件套（都在 `Tools/Student Growth/` 下）：
  - `Maps/Rebuild Living Room Only` — 只重建客厅
  - `Dev/Dump Room Layout` — 导 `_layout_dump.txt`（每件东西的世界坐标 + 包围盒，用来算贴墙 / 避门 / 通道）
  - `Dev/Capture Room Screenshot` — 导 `_room_shot.png`（无 HUD 对照图）
- 会覆盖手改的菜单（执行前先备份）：
  - `Tools/Student Growth/UI/Generate Map UI Prefabs`（对应 `Assets/Scripts/StudentGrowth/Editor/MapUiPrefabGeneratorEditorUtility.cs`）
  - `Tools/Student Growth/Maps/Build Home Room Scenes`（2026-11-16 起停用，见 §21.3）
  - `Tools/Student Growth/Maps/Rebuild Home RPG Map`（对应 `Assets/Scripts/StudentGrowth/Editor/HomeMapSceneBuilder.cs`）

### 20.6 AI 像素素材入库工序（2026-10-25 新增）

AI 生图/放大会产出"伪像素"（网格漂移、非整数格、发糊、色数上万），进 Unity 前必须过 `Tools/fix_pixel_art.py` 门控（基于 vendored 的 [Retro-Diffusion/pixel-art-fixer](https://github.com/Retro-Diffusion/pixel-art-fixer) v1.1，MIT，库在 `Tools/pixel-art-fixer/pixelfixer/`，上游提交 ef376e5）：

```bash
python Tools/fix_pixel_art.py <图片或目录>              # 检测 + 脏图自动修复
python Tools/fix_pixel_art.py <路径> --downscale-clean  # CLEAN 图额外输出 1x 缩小版
python Tools/fix_pixel_art.py <路径> --out <目录>       # 默认输出到 _tmp_img/pixel_fix_out
```

- **三态结果**（详见 report.json）：
  - `CLEAN`：本身就是真像素的整数放大（块不均匀 ≤0.5%），**不要**送修复器，直接整数倍缩小（`--downscale-clean`）或保持原样；
  - `FIXED`：真伪像素图，已由修复器重建 1x 真像素，特征是颜色数坍缩（实测 4~6 万 → 几千），可直接收货；
  - `REVIEW`：confidence=low 或修复后颜色不减反增，**必须人工比对后再收**（颜色变多=误检信号）。
- **为什么有门槛检测**：修复器对"干净整数放大"的图偶尔会误判非整数步长（实测 warm_tea：干净 4x 被判 3.893，输出 132x192 且颜色 56→64）。门槛检测按 2..16 整数步长分块验均匀性，干净的直接短路，双保险。
- **2026-10-24 全量基线**：`FanworkPixel/Generated/PNG` 54 张 → CLEAN 31 / 修复 21 / low 置信 REVIEW 2；`icon_item_energy_drink` 48x48 → 修复为 23x23（2x 块不均匀 41.67%，真脏图）。
- 修复产物是 1x 原生分辨率，进 Unity 按 10 节像素规范设置（Point 采样、无压缩、PPU 对齐）；依赖 numpy/scipy/opencv-python/Pillow（本机 Python 3.14 已装齐）。
- 该目录被 `.gitignore` 的 `/_tmp_img/` 规则覆盖的只有输出目录；`Tools/pixel-art-fixer/` 与 `Tools/fix_pixel_art.py` 已入库。

### 20.7 控制通道优先级（2026-10-26 新增）

两条通道并存，**MCP 优先，MCP 假活才退到文件桥**。

| 通道 | 入口 | 何时用 |
| --- | --- | --- |
| MCP（首选） | `mcp__mcp-unity__*` 工具 | 默认。31 个通用工具，能力最全 |
| AgentBridge（备选） | `python Tools/unity_cmd.py <cmd>` | MCP 握手超时 / 命令 `expired in queue` 时 |

**判定顺序**：

1. 先跑 `python Tools/unity_cmd.py --probe`，它做一次真实 WebSocket 握手并读桥心跳，直接给结论：
   - `recommend: "mcp"` → 用 MCP，不要碰桥；
   - `recommend: "bridge"` → MCP 已假活，改用桥，**不要重启 Unity**；
   - `recommend: "none"` → 两条都不通，Unity 多半没开，先跑 `tools/ensure_unity.ps1`。
2. `mcp.reason` 的取值即诊断结论：`timeout-zombie` = 端口在听但不响应（假活，旧 socket 未释放）；`refused` = 端口没绑（MCP 没启动）；`rejected` = 握手被拒（令牌不对）。

**桥的能力边界**（12 条命令，详见 `python Tools/unity_cmd.py --list`）：
`ping` / `commands` / `scene_info` / `hierarchy` / `find` / `console` / `menu` / `play` / `open_scene` / `save_scene` / `capture_view` / `recompile`。

MCP 有而桥没有的（改对象、加组件、建材质、跑测试等），需要时在 `CommandBridge.cs` 的 `RegisterCommands()` 里补一条，而不是退回重启 Unity。

**为什么不重启 Unity**：重启要 10–50s 冷启动，且 `Temp/UnityLockfile` 残留会让新实例自杀；桥在 domain reload 后 200ms 内自动重建，代价几乎为零。**只有当 `--probe` 报 `recommend: "none"` 且桥心跳也不动时，才走重启流程。**

**2026-10-29 实测补充**：`python Tools/unity_cmd.py ping` 报「桥心跳已过期（416s 未更新）」，但同一时刻 `--probe` 的 `mcp` 段握手成功、Unity 进程在（pid 14784，HomeMapScene）。**桥心跳停更 ≠ Unity 死了**——判据只看 `--probe` 的 `recommend`：返回 `mcp` 时桥本来就处于休眠，不要据此重启 Unity，也不要据此判定环境异常。

#### 20.7.1 MCP 端口假活的修复（2026-10-26）

`Packages/mcp-unity/Editor/UnityBridge/McpUnityServer.cs` 有两处本地补丁，**升级该包会被覆盖**：

| 改动 | 作用 |
| --- | --- |
| `StopServer` 的 finally 里调 `ForceReleaseListenerPort` | GC 终结器最多跑 3 轮 + 用 `TcpListener` 实绑验证端口是否真的释放；仍占用则记 warning |
| `StartServerInternal` 里调 `TryEnableReuseAddress` | 反射设置 `ReuseAddress=true`，Windows 的 SO_REUSEADDR 允许抢占已 LISTENING 的端口 |

修复前实测：一天内 MCP 成功绑定 **0 次**、失败 **276 次**。修复后：连续 3 次主动 recompile，每次 reload 的 `already in use` 增量均为 **0**，`--probe` 三次全返回 `recommend: mcp`。

若哪天又开始假活，先跑 `python Tools/unity_cmd.py --probe` 看 `mcp.reason`：`timeout-zombie` 说明补丁失效（多半是包被升级了），按上表重打即可。

### 20.8 美术任务标准链路（2026-11-10 新增）

任何「画 / 改像素素材」的任务都走这条链。**方法论在 `pixel-art-spec` 技能里**（`C:\Users\cyl\.codebuddy\skills\pixel-art-spec\SKILL.md` + `references/` 9 篇），本节只定义流程、工具与闸门，不复述画法。

| 步 | 动作 | 判据 / 产物 |
| --- | --- | --- |
| 0 | **判轨道** | A 可程序化（地板 / 墙带 / UI 边框 / 瓦片 / 量化）→ 脚本可生成；B 有机形体（角色 / NPC / 家具轮廓 / 手）→ **脚本只能检测与导出**。灰线（人写常量表 vs 公式解边界）见技能 §「灰线判据」 |
| 1 | **填 SPECC 卡** | S 尺寸 / P 透视 / C 色彩光影 / C 构图，四项填不出不开工。单据落 `Art/Baseline/<件名>/SPECC.md`。**另加两项必填**：①**比例锚点**（鞋宽:鞋高 / 鞋宽:踝宽 / 腿长:身高 / 间隙:鞋宽，区间见技能 §比例锚点）②**镜像公式**（对称部件的映射，本项目 `x' = 65 − x`） |
| 2 | **定口径** | 先确认改的是 §21.2 里的哪套（现行上线 / down 试点 / 美术基准图）。三套世界高都是 2.0，**像素密度不同，不许混改** |
| 3 | **Aseprite MCP 绘制** | 一律先落 `E:/Aseprite/aseprite-mcp/<子目录>/`（ASCII），导出后 `Copy-Item` 搬回项目（见 §20.4）。逐帧只能用 `run_lua_script` / `draw_path` |
| 4 | **机检** | 见下方命令块；FAIL 必修，WARN 逐条人工确认 |
| 5 | **人眼四关** | ① **剪影先行**：`Tools/shape_preview.py` 填黑后能读出「两条腿 + 两只鞋」，且底部跨度表显示两鞋等宽平行（出现一侧宽一侧窄 = 外八，两侧同宽但整体过宽 = 扁片）② 8× 并排 + 1:1 同屏都看过 ③ **肢体连贯**：腿与身体色阶数相当、无贴片感、裙摆有投影 ④ 角色帧实机 Play 看「迈步还是滑行」 |
| 6 | **入库** | `Assets/` 同名同 GUID 覆盖，`.meta` 保持 PPU / pivot / Point / 无压缩；改完跑 `Assets/Refresh` 确认 0 error |
| 7 | **提交** | 按 §11.1 切 `feat/xxx`；美术任务额外要求**对照图**入 commit（放 `Art/Baseline/<件名>/review/`，不进 `Assets/`） |
| 8 | **版本纪律** | 每次改形都记一行：`vN：改了什么 / 为什么 / 可能引入什么`。**同一参数被改第 3 次时，停下来回到第 1 步重定锚点** —— 2026-11-10 的鞋宽（7→9→8）与肤色（3 次）都是这么耗掉的 |

机检命令（2026-11-10 实测参数）：

```bash
python Tools/limb_check.py <帧目录> --prefix <帧前缀>       # 肢体一致性七项：色阶量级 / 板外色 / 裙摆投影 / 双脚平齐 / 支撑脚锁定 / 身体起伏 / 左右镜像（跨度集合，不受抬脚误报）
python Tools/shape_preview.py <png> --scale 8 --out <剪影.png>  # 剪影 + 底部 8 行跨度表，用于开工前定形与判外八/扁片
python Tools/art_style_check.py <png...> --max-colors 18   # 尺寸/alpha 二值/色板/描边闭；角色 18（2026-11-10 从 16 上调），家具默认 8
python Tools/seam_check.py <png> --spec <seams/xxx.json>   # 接缝；逐帧填 spec，不能共用一份
python Tools/pixel_style_gate.py --class-dir <同类参照目录> --asset <png> --silhouette
python Tools/pixel_eyecheck.py side --old <旧.png> --new <新.png> --out <out.png> --scale 8 --grid
python Tools/pixel_eyecheck.py composite --room <room.png> --out <out.png> --put <name.png>@<x>,<y>
python Tools/fix_pixel_art.py <路径>                        # 仅 AI 生图 / 放大图，见 §20.6
```

技能自带两个（**依赖系统 python 的 numpy + pillow；不要用 aseprite-mcp 的 `.venv`，它没装 numpy**）：

```bash
python "C:/Users/cyl/.codebuddy/skills/pixel-art-spec/scripts/check_sprite.py" <png> --size <WxH> --max-colors <N>
python "C:/Users/cyl/.codebuddy/skills/pixel-art-spec/scripts/check_sprite_set.py" <帧目录> --size <WxH> --anchor <Y>
```

**动作与肢体验收（2026-11-10 依据调研新增；依据与画法见技能 §腿部 / §肢体光影统一 / §走路循环）**：

| 项 | 判据 | 怎么验 |
| --- | --- | --- |
| 腿部三段 | 大腿上粗下细 / 膝有 1 px 转折 / 踝是最窄行 / 鞋比踝宽 ≥2 px | 逐行 dump `(y, x0, x1, color)`，看宽度是否单调变化 |
| 腿部色阶 | **每种材质各 ≥3 档**：肤色亮 / 中 / 暗、鞋亮 / 中 / 暗。「腿区总色数 ≥3」会误判（描边 + 肤色 + 袜 + 鞋 = 4 色仍可能是平涂） | 按材质分组统计直方图，逐个材质看档数 |
| 跨部位一致 | 腿与身体色板**交集 ≥80%** | 分别统计腿区与身体区色集求交集 |
| 裙摆投影 | 裙摆下缘到鞋底之间有 **1–2 行投影色** | dump 该区间，检查是否有非肤色的暗阶 |
| 双脚平齐 | 循环里**不得**有「双腿等宽并排、鞋底同一行」的帧 | 逐帧比 x 区间与鞋底行号 |
| 支撑脚锁定 | 承重帧里支撑脚的 x 区间与鞋底行号不变 | 相邻帧对比 |
| 身体起伏 | 四帧身体（头发顶行）有 **1–2 px** 差 | 逐帧 bbox top |
| 动作可读 | 看起来在**迈步**、不在**滑行** | 人眼，8× 循环播放 |

**四条不许跳的闸门**：轨道判错 → 后面全白做；机检 FAIL 直接入库 → 违反 §20.3「结论必须有证据」；机械全绿不做人眼 → 几何指标全绿仍可能是断腿；**用「移植其他方向的腿」代替重画 → 形与光影必然错位**（2026-11-10 实测：up 直接搬 down 的腿，宽度对了但步态消失、腿部仍只有 1 档色阶）。

---

## 21. 当前状态快照（2026-10-29）

本节目的是让下一个 agent 不必现场重测就能判断规模。**数字会过时**，用之前先按右列复核。

### 21.1 规模

| 指标 | 实测值 | 复核方式 |
| --- | --- | --- |
| 运行时 / 编辑器脚本 | 214 个 `.cs`，48,750 行 | 递归统计 `Assets/Scripts` |
| 测试 | 54 个文件，7,212 行（EditMode 53 / PlayMode 1） | 递归统计 `Assets/Tests` |
| 超过 500 行的脚本 | **19 个** | 同上（最长见下行） |
| 最长脚本 | `Assets/Scripts/StudentGrowth/Editor/LegacyMvpUi/StudentGrowthMvpRuntimeUi.cs` **4,795 行（Editor-only，不进玩家构建）** | 后续依次 1,748 / 1,709 / 1,461 |
| Build Settings 场景 | 11 个 | `ProjectSettings/EditorBuildSettings.asset` |
| 内容资产 | 活动 15 / 卡 31 / 结局 6 / NPC 4 / 对话 10 | `Assets/Data`、`Assets/Resources` |

### 21.2 角色像素尺度（改角色前必须读）

**四套并存，且分属三种身份** —— 这既是「角色看起来诡异」的直接原因，也是误改素材的主因：

| 身份 | 对象 | 帧尺寸 | `spritePixelsToUnits` | 世界高度 |
| --- | --- | --- | --- | --- |
| **现行上线** | 主角（`PinkPlayer/Frames`，16 张走路帧 + 4 张 idle，idle 取第 2 帧） | 32×32 | **16** | **2.0**（绘制约 1.81） |
| 现行上线 | 店长（`ShopOwner/Yellow/Frames/*.png`） | 32×32 | 16 | 2.0 |
| 现行上线 | 妈妈（家客厅 `home_ref_family_npc_black_hair.png`） | 32×32 | 16 | 2.0 |
| 旧场景 | 旧妈妈 Lucy（`home_family_npc_lucy.png`，仅部分旧场景） | 48×48 | 48 | 1.0 |
| **独立 64px 管线** | `PinkPlayer64/Frames`（四向 Walk / Run 各 4 帧 + Idle 两帧，共 36 张；12 个 `Player_*64.anim` 已接入独立 controller） | 64×64 | 32 | 2.0（绘制 61–62 px） |
| **美术基准图** | `Art/Baseline/*`（不进 `Assets/`，只作色板与规格来源） | 64×64 | 施工值 32 | 1.906（61 px ÷ 32） |

> **三套的世界高都是 2.0 量级，差异是像素密度不是尺寸**：64÷32 = 32÷16 = 2.0。
> 误改风险最高的是 `PinkPlayer` 与 `PinkPlayer64` 混用：前者是现行上线素材，后者是独立 64px 管线，不得互相覆盖。
> 基准图 `Art/Baseline/*` 与上线素材不是同一条链：它只写 `Art/Baseline/`，**不写 `Assets/`**。

碰撞体：家四房间的 `PlayerRpg` 是 `CapsuleCollider2D 0.425×1.0656`、`offset (0,-0.4047)`（底边 −0.9375）；商店 / 学校 / 图书馆 / 公园 / 社团是 `0.4688×1.0938`、`offset (0,-0.3906)`（底边同为 −0.9375）。`RpgPlayerController.visualScale` 已恢复为 **1.0**，运行时不再额外放大；教室可达性按 0.586×1.367 的旧口径留通道，现状偏保守。改尺寸时必须同时改 PPU 与碰撞体，否则碰撞与画面继续脱节。

主角美术链（改图必须按这条走，改别处等于没改）：

```text
PlayerRpg → Animator.runtimeAnimatorController = New20_HomePlayer
  → Assets/Animations/StudentGrowth/New2_0/HomeMap/Player_{Idle,Walk,Run}_{Down,Up,Left,Right}.anim
      ↑ 4 键 clip；当前 32px 素材第 4 键复用第 2 帧（0-1-2-1）
  → Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_{dir}_{k}.png
      ↑ 2026-11-09：由 Tools/install_player_pack.py 从
        new_anime_character_walk_32x32_with_costumes.png 的粉色组（前 3 列）生成，PPU 16
```

**当前入口是 `Tools/install_player_pack.py`；旧的 64px 生成链（`build_player_frames.py` / `build_player_clips.py`）已停用。** 下面关于 `LOCK_UPPER` / 手臂锁定 / 腿部重建的段落是旧 64px 素材的历史记录，不再适用于当前帧，改帧前先读本节上方的新链路。

| 方向 | 唯一帧数 | 键序列 | Walk 周期 | Run 周期 |
| --- | --- | --- | --- | --- |
| down | 3 | 0-1-2-1（第 4 键复用第 2 帧） | 0.5 s | 0.25 s |
| up | 3 | 0-1-2-1（第 4 键复用第 2 帧） | 0.5 s | 0.25 s |
| left | 3 | 0-1-2-1（第 4 键复用第 2 帧） | 0.5 s | 0.25 s |
| right | 3 | 0-1-2-1（第 4 键复用第 2 帧） | 0.5 s | 0.25 s |

**四向键数 4 / 4 / 4 / 4，周期统一 0.5 s。** 当前 32px 素材每向只有 3 个唯一帧，第 4 键复用第 2 帧；这是素材限制下的 3 帧循环。旧 64px 素材是 4 个独立相位，不要把那套 `0-1-2-3` 相位套到当前素材上。

**侧向帧在生成之后还有一步后处理：`python Tools/fix_player_side_frames.py`（2026-11-15）。** 它幂等，`--check` 只检查不写。做三件事：

1. 侧向 8 帧逐像素吸附到正面那套 16 色。处理前侧向每帧各有一套 16 色（left 并集 60 色、right 61 色），20 帧并集 133 色；处理后 20 帧并集 **16 色**。
2. 第 2 帧对调两条腿的明暗（前腿压成远腿色阶、后腿提成近腿色阶）。处理前两个跨步帧都是白袜那条腿在前，两腿不交替。只换颜色，轮廓不动。
3. 右向第 3 帧改用左向第 3 帧的水平镜像。处理前右向第 3 帧又是一个跨步，第 2、3、0 帧连着三个跨步；左向第 3 帧是单脚支撑。

**重跑 `build_player_frames.py` 会把侧向帧还原成未处理状态，之后必须再跑一次这个脚本。** 右向并不是左向的镜像（除第 3 帧外逐帧相差 1000 px 以上），两向是各自独立画的。

仍然存在、没有处理的：左向头顶行是 5 / 7 / 6 / 4（起伏 3 px），右向是 4 / 5 / 5 / 4；正面 / 背面头顶行恒为 4、且第 1、3 帧都是双脚平齐着地——后两条来自下面「上半身锁死」的既定取舍。

**正/背面的上半身被锁死在参考帧上（`LOCK_UPPER`）。** 这两向的源帧是各自独立画的，头的位置和宽度、裙摆下缘行号每帧都不同（down 四帧裙摆下缘 56 / 54 / 52 / 51，up 四帧 47 / 46 / 47 / 46），直接连播等于整个人在扭。`Tools/build_player_frames.py` 里的 `lock_upper_body()` 把切分行以上的像素整块换成参考帧：

| 方向 | 参考帧 | 切分行 | 依据 |
| --- | --- | --- | --- |
| down | 1 | 55 | 参考帧裙摆下缘 54，+1 |
| up | 1 | 47 | 参考帧裙摆下缘 46，+1 |

锁定后 down 四帧只有第 41–62 行不同、up 四帧只有第 39–62 行不同（差 160–231 px，全部是手臂与腿）；头顶行、发型、白衬衫、裙摆逐像素一致。

**手臂必须单独取回来，而且要跟着身体偏移走。** 手臂正好落在切分线上方，锁定必然把它一起冻住；而四帧身体本身不在同一高度（领结实测在第 30 / 33 / 32 / 31 行），锁身会把每帧挪到参考帧位置（down **+3 / 0 / +2 / +2** 行，up +1 / 0 / +1 / 0），手臂若按原坐标贴回就会浮在肩膀上方 1–3 行。所以顺序固定为：

```text
capture_arms（锁身前存手臂 + 用 body_shift 算身体偏移）
  → rebuild_legs（正面腿对重建）
  → lock_upper_body（锁上半身）
  → paste_arms（按偏移贴回）
```

`body_shift()` 的锚点固定取第 8–38 行（头/发），**必须完全避开手臂**，否则算出的偏移会被手臂自身的摆动污染。

**「跨步接触」是镜像出来的，正面则整条腿重建。** 生图的两张 2×2 精灵表都把两个「接触」格画成同一条腿在前（down 的 0 与 2 红鞋 x 范围完全相同），照原样回放两条腿从不交替：

- 背面：`Tools/prep_walk_sheet.py --mirror-from 1:3` 在切表阶段就把第 3 格做成第 1 格的镜像。
- 正面：两个「接触」格的腿还是**斜向外甩**的（左腿从裙摆往左下约 45° 出去，红鞋跟着倾斜），在 64px 上就是明显的外八。所以不镜像，而是 `LEG_PAIR_SOURCE = {"down": 1}` 让四帧共用「并拢」帧那对竖直平行的腿，再用 `LEG_LIFT` 抬脚（帧 0 抬左、帧 2 抬右，3 行）。四帧红鞋 x 范围因此完全一致（左 26–29、右 35–39）。

**切分行的取法**：先试过切在裙腰（39 / 42）让裙摆摆动，用户看后要求「裙摆还是不动吧」，最终切在裙摆下缘。结论是**裙摆也一起冻住**，动的东西越少越稳。

**如果以后换了新素材，`LOCK_UPPER` / `LEG_PAIR_SOURCE` / `ARM_BANDS` 三张表都要按新图重新实测**：新素材如果本身就是同一套画的，锁定反而会限制表现。

**静止帧口径（2026-11-15 更新，由 `Tools/build_player_idle.py` 生成，幂等，`--check` 只检查）：**

| 方向 | idle 取自 | 理由 |
| --- | --- | --- |
| down | `Tools/player_source/front_idle.png`（独立源图） | 2026-11-15 验收的新正面站姿，见下 |
| up | 行走第 1 帧 | 双脚并排着地，本来就是站姿 |
| left / right | 行走第 **3** 帧 | 直立的单脚支撑相，侧面只露一条腿，读作并腿站立 |

侧向不再取第 1 帧：那是迈步的「下沉」相（身体前倾、两脚一前一后，朝右后脚还离地一行），也是整个循环里身体最低的一帧——头发起始行朝左第 12 行、朝右第 10 行，而正背面是第 8 行，原地转身头会掉 2~4 px；左向第 1 帧上还有一条只在该帧出现的红线。换成第 3 帧后四向头发起始行为 8 / 9 / 8 / 8，呆毛顶行四向都是第 4 行。**只是换取哪一帧，没有新画任何像素**，下面「不要重画 / 拼接静止帧的腿」的结论不变。

静止是两帧呼吸：`idle`（0.75 s）→ `idle_b`（0.5 s，裙摆下缘以上整体下移 1 px，腿和脚原样不动），循环 1.25 s。`idle_b` 的 `.meta` 由脚本从同向 `idle` 复制并换新 GUID。立绘 `pink_player_idle_256.png` 是正面 idle 的 4 倍放大，由 `build_player_idle.py` 一并生成。

**正面静止是独立源图（2026-11-15）。** 用户提供了一张 256×256、1 倍原生像素的角色姿态表（`Tools/player_source/character_sheet_20261115.png`），`python Tools/player_front_idle.py` 用 Aseprite 从它拼出候选帧：上半身取表里的「正面站立」，两条腿取「正面挥手」（肤色腿 + 袜口 + 短袜 + 红鞋，与背面、侧面一致；原来的正面腿是灰白直筒）。验收后的那一帧存为 `Tools/player_source/front_idle.png`，`build_player_idle.py` 发现它存在就用它当正面静止帧，并由它派生呼吸帧和 HUD 头像 `pink_player_idle_256.png`（4 倍放大）。删掉这个文件就退回「正面行走第 1 帧」。

⚠️ 新正面站姿与正面行走 4 帧**不是同一张图**（相差约 980 px：脸、头发、衬衫画法都略有不同，腿的画法完全不同），从站立起步的一瞬间画面会跳。姿态表里没有正面行走的姿态，行走帧暂时没法跟着换。

管线顺序：`build_player_frames.py`（需要源图）→ `fix_player_side_frames.py` → `build_player_idle.py` → `build_player_clips.py`。

以下是 2026-11-02 的原结论，保留作背景（其中「侧向站姿就是第 1 帧」已被上表取代）：idle 直接取行走第 1 帧（下沉相），四向 diff = 0：AI 生成的静止帧三轮都控制不住腿（侧面单腿 9–11 px vs 行走帧 6–7 px），已全部停用（`IDLE_SRC = {}`）。代价是侧向站姿就是第 1 帧的迈半步姿势（left 两脚在第 62 行、间距 2 px；right 后脚高 1 行）。**不要按骨骼重画静止帧的腿、也不要拼腿**——重画的粗细/描边/鞋型会立刻和运动帧对不上（2026-10-30 已回退两次）；拼腿要在清空裙摆以下时丢原画像素（left 52 px / right 43 px）。四张侧向源帧的脸各自独立（head 区帧间差 676–781 px），侧向走路时头会轻微摆动，这是源图自带的，不是 bug。详见 `Docs/PlayerWalkFrames-20261030.md` §4.6。

**素材现状**：

- 正面 / 背面 4 帧均由生图 2×2 精灵表切出（`Tools/prep_walk_sheet.py`）。单张生成必漂，精灵表才能锁住角色。
- 两张表的提示词都要求「双脚在身体正下方、脚间距约 3 像素、不许外八」，但**只有背面那套真的做到了**（站姿 3–4 px）；正面两个接触格仍是斜腿，只能靠 `LEG_PAIR_SOURCE` 重建。
- `Tools/player_source/back_contact.png`（更早一批素材的背面接触）曾用来补背面第 0 帧，因发型下摆与裙摆形状都不同，循环时会闪「换人」；2026-10-29 已停用，文件保留但不再被引用。
- 旧的 `E:\文档\m\背面行走接触姿态.png` 实为正面图（有眼睛和领结），2026-10-30 已被生图精灵表的接触帧覆盖（原件在 `_backup_backwalk_20261030/`）。
- 不要再对整帧做镜像补「另一条腿在前」：头发不对称（正面帧与其镜像 87% 像素不同），整帧翻会让头发每帧左右跳。只翻腿带。
- **不要再靠提示词追求「四格身体逐像素相同」**：v6–v9 四版实测都没做到（v9 四格仍差 630–940 px，头发还被画成齐肩短发）。身体一律靠 `LOCK_UPPER` 硬锁。

> 帧侧的完整流水线、每张参数表的实测依据、四版弃用生图的失败原因、改动作时的对照表，见 `Docs/PlayerWalkFrames-20261030.md`。本节只保留规则，不重复细节。


**⚠️ 源素材朝向是混的（2026-10-30 定位，这是「左右走会突然回头」的真因）**：

| 源文件 | 实际朝向 |
| --- | --- |
| `左行接触步态.png` | 朝左 |
| `左行下沉步态.png` / `左行跨步接触步态.png` / `左行上升步态.png` | **朝右** |
| `右行接触步态.png` | 朝左 |
| `右行下沉步态.png` / `右行跨步接触步态.png` / `右行上升步态.png` | **朝右** |

也就是说 `左行*` 和 `右行*` 两套的朝向模式完全相同，`右行*` 根本不是一套朝右的素材。此前按「整个方向镜像」处理，导致 left 的 4 帧里有 3 帧仍朝右、right 的 4 帧里有 3 帧仍朝左——角色走路时看起来在不停回头。

正确做法是**逐帧判断镜像**，写在 `Tools/build_player_frames.py` 的 `MIRROR_SLOTS`：

```python
"left":  [False, True,  True,  True],   # 只有接触帧本身朝左
"right": [True,  False, False, False],  # 其余三帧本身朝右
```

改任何侧向帧前，先跑朝向自检（用头部肤色重心相对头部重心的偏移判断，肤色 `#FAE0E1`，容差 ±14）。




`Assets/Art/Characters/HomeMap/home_player_*.png` 与 `Assets/Animations/HomeMap/*.anim` 是 `HomeMapSceneBuilder` 的**旁路产物**，场景不引用（GUID 只出现在那个 legacy anim 里）；改它们一定「没有变化」。

### 21.3 已知悬空风险（2026-10-29）

- `Assets/Scripts/StudentGrowth/Editor/HomeMapSceneBuilder.cs` 的 `PinkPlayerSheet` 指向 `Assets/Art/New2_0/Characters/Home/New/PinkPlayer48/pink_player48_walk_sheet.png`，**该目录当时未入库**；同文件的 `CropSprite` 直接 `File.ReadAllBytes` 不判空 → 按那份状态提交后，任何人跑 `Tools/Student Growth/Maps/Rebuild Home RPG Map` 都会抛 `FileNotFoundException`。
- **`HomeMapScene.unity` 已于 2026-11-16 删除**（连同 Build Settings 条目；大地图「家里」入口的序列化场景名改为 `HomeLivingRoomScene`）。后果：`HomeRoomsBuilder` 以它为模板，**`Build Home Room Scenes` 已停用**（四间房都走 `EditableRoomSceneBuilder` 的 Aseprite 布局流程）；只服务于该场景的旧构建器仍在工程里，其菜单已失效，不要运行。旧 MVP UI 已移入 `Assets/Scripts/StudentGrowth/Editor/LegacyMvpUi/`，不再进入玩家构建。
- 仓库体积：`.git` **200 MB**；`Assets/_Recovery` 44.4 MB（12 个已入库）、`Assets/Scenes/StudentGrowth/Maps/Backups` 10.1 MB（60 个已入库）。

### 21.4 验证能力现状

- 编译闸门可用：`python Tools/extract_compile_errors.py`（读 tundra，0 error 才算过）。
- 批量测试**不可用**：batchmode 全量回归起不来；编辑期反射跑批器不展开 `[TestCase]`，只能参考，不能当权威。
- 文件桥常处于休眠（见 §20.7 的 2026-10-29 补充），判定只看 `--probe` 的 `recommend`。

---

## 22. 内容真源与生成器纪律（2026-11-08）

**内容资产是唯一真源。** 活动 / 结局 / 对话 / NPC / 卡包 / 事件 的数值与文案，以 `Assets/Data`、`Assets/Resources` 下实际入库的 `.asset` 为准；`MvpSampleDataFactory` 只作为「资产缺失时的运行时兜底」，不再承担内容编辑职责。

规则：

1. 生成器只允许「缺失时创建」，不得覆写已存在资产。已改造：`SchoolMapSceneBuilder` / `ClubRoomMapSceneBuilder` / `ParkMapSceneBuilder` / `HomeReferenceMapBuilder` / `NewArtIndoorMapBuilder` / `NewArtShopMapBuilder` / `CapsuleMachineBuilder` / `LibraryLibrarianBuilder` / `HomeMapSceneBuilder` 的活动与卡包创建，`MvpSampleAssetGenerator` 的结局补齐，`NpcDialogueSetGenerator` 的 NPC/对话补齐。
2. 新增或修改活动 / 结局后必须跑 `Tools/Student Growth/Rebuild Save Content Catalog`，否则存档按 ID 反查会报 `SAVE_CONTENT_MISSING`。
3. 内容改完跑 `Tools/Student Growth/Content/运行内容体检`：检查重复 ID、不可达活动/结局、零来源属性。
4. `Tools/Student Growth/Battle/P2|P4/Create ...` 是隔离的沙盒内容生成器，允许覆写 `Resources/StudentGrowth/Battle/P2|P4` 下的测试资产；不要把正式卡牌放进这两个目录。
5. 想批量重置某份内容时，先删掉对应 `.asset` 再跑生成器，或手动改资产；不要指望生成器「更新」已有资产。
