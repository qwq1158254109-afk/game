using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 路线专属活动（2026-11-16，剧情 P2）：寄宿在一个现有交互点上，条件满足时才出现。
    ///
    /// 例：「偷偷画画」寄宿在书房书桌（hostActivityId = activity_home_desk_plan）。
    /// 走地下线的玩家在书桌按 E，会先看到「整理计划 / 偷偷画画」二选一；其他玩家看到的和以前完全一样。
    ///
    /// 约定：
    ///   · 资产放 Resources/StudentGrowth/Story/Activities，放进去就生效，不用改场景。
    ///   · 出现条件写在 appearConditions（继承自 ActivityData），通常判路线标记。
    ///   · 时间消耗、奖励与普通活动相同：timeCost + fixedRewards。
    /// </summary>
    [CreateAssetMenu(menuName = "Game Data/Story Activity Data", fileName = "NewStoryActivity")]
    public class StoryActivityData : ActivityData
    {
        [Tooltip("寄宿在哪个活动所在的交互点上（那个活动的 activityId）。")]
        public string hostActivityId;

        [Tooltip("同一个交互点上有多个路线活动时的排列顺序，小的在前。")]
        public int sortOrder;
    }

    public static class StoryActivityCatalog
    {
        public const string ResourceRoot = "StudentGrowth/Story/Activities";

        private static StoryActivityData[] cachedActivities;

        public static IReadOnlyList<StoryActivityData> LoadAll()
        {
            if (cachedActivities == null)
            {
                cachedActivities = Resources.LoadAll<StoryActivityData>(ResourceRoot);
            }

            return cachedActivities;
        }

        public static void InvalidateCache()
        {
            cachedActivities = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            cachedActivities = null;
        }

        public static List<StoryActivityData> FindFor(string hostActivityId, GameSessionState state)
        {
            return FindFor(hostActivityId, state, LoadAll());
        }

        /// <summary>某个交互点上此刻可见的路线活动，按 sortOrder 排好。没有则返回空表。</summary>
        public static List<StoryActivityData> FindFor(string hostActivityId, GameSessionState state, IEnumerable<StoryActivityData> activities)
        {
            List<StoryActivityData> result = new List<StoryActivityData>();
            if (string.IsNullOrEmpty(hostActivityId) || state == null || activities == null)
            {
                return result;
            }

            foreach (StoryActivityData activity in activities)
            {
                if (activity != null && activity.hostActivityId == hostActivityId
                    && EventConditionResolver.AreConditionsMet(activity.appearConditions, state))
                {
                    result.Add(activity);
                }
            }

            result.Sort((a, b) => a.sortOrder.CompareTo(b.sortOrder));
            return result;
        }
    }
}
