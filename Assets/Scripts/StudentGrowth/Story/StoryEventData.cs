using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 一个会自动弹出的剧情事件（2026-11-16，剧情 P2）。
    ///
    /// 约定（给写剧情的人看）：
    ///   · 资产放 Resources/StudentGrowth/Story/Events，放进去就生效，不用改代码、不用改场景。
    ///   · 玩家在任意地图里、手上没有别的界面时，条件全部满足的事件会自动弹出对话。
    ///   · 每个事件每局只弹一次。要让它能再弹，用奖励清掉它的「已看过」标记
    ///     （ClearStoryFlag，flagKey = StoryEventDirector.SeenFlag(eventId)）。
    ///   · 玩家的抉择写在对话最后一行的选项上：选项的 rewards 里写标记、改属性。
    ///     需要「选完之后的反应」时，另做一个事件，条件判那个刚写下的标记即可接上。
    ///   · 对话正文里可以写 {avg}、{promise_line}、{promise_gap} 等占位符，见 StoryText。
    /// </summary>
    [CreateAssetMenu(menuName = "Game Data/Story Event Data", fileName = "NewStoryEvent")]
    public class StoryEventData : ScriptableObject
    {
        [Tooltip("稳定 ID。「已看过」标记靠它记账，改了等于换了一个事件。")]
        public string eventId;

        [Tooltip("给策划看的备注，不参与逻辑。")]
        public string note;

        [Tooltip("要播放的对话。")]
        public DialogueData dialogue;

        [Tooltip("只在这些阶段触发（StageData.stageId）。留空 = 任何阶段。")]
        public List<string> stageIds = new List<string>();

        [Tooltip("本阶段至少已经用掉多少次行动才触发。0 = 一进阶段就可以触发。")]
        public int minStageActionsUsed;

        [Tooltip("成功完成此 ID 的活动后才触发。留空 = 不要求特定活动。")]
        public string afterActivityId;

        [Tooltip("只在这个地图触发。留空 = 不限制地图。")]
        public string requiredLocationId;

        [Tooltip("触发条件，全部满足才触发。可以判属性、三科均值、好感度、剧情标记。")]
        public List<EventConditionData> conditions = new List<EventConditionData>();

        [Tooltip("事件一触发就发的奖励（在对话播放之前）。用于「被发现 → 心情 -10、写监管标记」这类不由玩家选择的后果。")]
        public List<RewardData> triggerRewards = new List<RewardData>();

        [Tooltip("多个事件同时满足时，数值大的先弹。")]
        public int priority;
    }
}
