using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 剧情事件的调度规则（2026-11-16，剧情 P2）。只做判定与记账，不碰界面——
    /// 界面由 MapInteractionFlowController 在地图空闲时来问「现在有没有该弹的事件」。
    /// </summary>
    public static class StoryEventDirector
    {
        public const string ResourceRoot = "StudentGrowth/Story/Events";
        private const string SeenPrefix = "seen:";
        private const string ActivityReadyPrefix = "activity_ready:";

        private static StoryEventData[] cachedEvents;

        /// <summary>事件「已看过」标记的键名。和路线标记放在同一张表里，所以自动进存档。</summary>
        public static string SeenFlag(string eventId)
        {
            return SeenPrefix + eventId;
        }

        public static IReadOnlyList<StoryEventData> LoadAll()
        {
            if (cachedEvents == null)
            {
                cachedEvents = Resources.LoadAll<StoryEventData>(ResourceRoot);
            }

            return cachedEvents;
        }

        public static StoryEventData FindById(string eventId)
        {
            foreach (StoryEventData storyEvent in LoadAll())
            {
                if (storyEvent != null && storyEvent.eventId == eventId)
                {
                    return storyEvent;
                }
            }

            return null;
        }

        /// <summary>资产在编辑器里增删后调用，下一次 LoadAll 重新读盘。</summary>
        public static void InvalidateCache()
        {
            cachedEvents = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            cachedEvents = null;
        }

        public static StoryEventData FindPending(GameSessionState state)
        {
            return FindPending(state, LoadAll());
        }

        /// <summary>只读：返回此刻该弹的事件（优先级最高的一个），没有则为 null。</summary>
        public static StoryEventData FindPending(GameSessionState state, IEnumerable<StoryEventData> events)
        {
            if (state == null || events == null || state.endingReached)
            {
                return null;
            }

            StoryEventData best = null;
            foreach (StoryEventData candidate in events)
            {
                if (!CanTrigger(candidate, state))
                {
                    continue;
                }

                if (best == null || candidate.priority > best.priority)
                {
                    best = candidate;
                }
            }

            return best;
        }

        public static bool CanTrigger(StoryEventData storyEvent, GameSessionState state)
        {
            return MeetsEventConditions(storyEvent, state)
                && (string.IsNullOrEmpty(storyEvent.afterActivityId)
                    || state.HasStoryFlag(ActivityReadyPrefix + storyEvent.eventId));
        }

        /// <summary>活动结算后登记符合条件的剧情。和已播标记一样，待播状态随剧情标记存档。</summary>
        public static void RecordActivityCompletion(string activityId, GameSessionState state)
        {
            if (string.IsNullOrEmpty(activityId) || state == null || state.endingReached)
            {
                return;
            }

            foreach (StoryEventData storyEvent in LoadAll())
            {
                if (storyEvent != null && storyEvent.afterActivityId == activityId
                    && MeetsEventConditions(storyEvent, state))
                {
                    state.SetStoryFlag(ActivityReadyPrefix + storyEvent.eventId);
                }
            }
        }

        public static DialogueData GetDialogue(StoryEventData storyEvent, GameSessionState state)
        {
            if (storyEvent?.eventId == "ev_p1_teacher_help" && PrimarySameNumbers.IsActive(state))
            {
                return Resources.Load<DialogueData>(PrimarySameNumbers.TeacherHelpDialogue) ?? storyEvent.dialogue;
            }

            return storyEvent?.dialogue;
        }

        private static bool MeetsEventConditions(StoryEventData storyEvent, GameSessionState state)
        {
            if (CampusWeekV2.IsActive(state) || SummerHomeOpening.IsActive(state)) return false; // Named routes own their story events.
            if (storyEvent == null || state == null || state.endingReached || string.IsNullOrEmpty(storyEvent.eventId)
                || storyEvent.dialogue?.lines == null || storyEvent.dialogue.lines.Count == 0
                || state.HasStoryFlag(SeenFlag(storyEvent.eventId)))
            {
                return false;
            }

            if (PrimarySameNumbers.IsActive(state) && PrimarySameNumbers.SuppressesOldEvent(storyEvent.eventId))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(storyEvent.requiredLocationId)
                && state.locationState?.currentLocationId != storyEvent.requiredLocationId)
            {
                return false;
            }

            StageData stage = state.stageState == null ? null : state.stageState.currentStage;
            if (storyEvent.stageIds != null && storyEvent.stageIds.Count > 0
                && (stage == null || !storyEvent.stageIds.Contains(stage.stageId)))
            {
                return false;
            }

            if (storyEvent.minStageActionsUsed > 0 && GetStageActionsUsed(state) < storyEvent.minStageActionsUsed)
            {
                return false;
            }

            return EventConditionResolver.AreConditionsMet(storyEvent.conditions, state);
        }

        /// <summary>本阶段已经用掉的行动次数 = 阶段预算 − 剩余次数。</summary>
        public static int GetStageActionsUsed(GameSessionState state)
        {
            if (state == null || state.stageState == null || state.stageState.currentStage == null)
            {
                return 0;
            }

            int budget = StageProgression.GetActionBudget(state.stageState.currentStage, state);
            return Mathf.Max(0, budget - state.stageState.remainingTime);
        }

        /// <summary>
        /// 事件开始播放时调用：记「已看过」并发触发奖励。
        /// 必须在播对话之前记账——否则对话没播完时读档 / 切场景，同一个事件会再弹一次。
        /// </summary>
        public static void Begin(StoryEventData storyEvent, GameSessionState state, RewardResolver resolver = null)
        {
            if (storyEvent == null || state == null || state.HasStoryFlag(SeenFlag(storyEvent.eventId)))
            {
                return;
            }

            state.SetStoryFlag(SeenFlag(storyEvent.eventId));
            (resolver ?? new RewardResolver()).ApplyRewards(storyEvent.triggerRewards, state);
        }
    }
}
