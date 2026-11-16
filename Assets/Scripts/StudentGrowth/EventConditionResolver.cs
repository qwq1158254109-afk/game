using System.Collections.Generic;

namespace StudentGrowth
{
    public static class EventConditionResolver
    {
        /// <summary>
        /// 全量判定：属性、三科均值、好感度、剧情标记（EventConditionData.subject）都认。
        /// 所有运行时调用方都应走这个重载；只传 PlayerState 的旧重载读不到好感度与剧情标记。
        /// </summary>
        public static bool AreConditionsMet(IEnumerable<EventConditionData> conditions, GameSessionState sessionState)
        {
            if (conditions == null)
            {
                return true;
            }

            foreach (EventConditionData condition in conditions)
            {
                if (!IsConditionMet(condition, sessionState))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsConditionMet(EventConditionData condition, GameSessionState sessionState)
        {
            if (condition == null || sessionState == null)
            {
                return true;
            }

            if (condition.subject == ConditionSubject.NpcRelationship)
            {
                if (string.IsNullOrEmpty(condition.npcId))
                {
                    // 没填 npcId 的好感度条件视为永远满足，避免剧情被配置笔误卡死。
                    return true;
                }

                return Compare(sessionState.npcRelationships.Get(condition.npcId), condition);
            }

            if (condition.subject == ConditionSubject.StoryFlag)
            {
                if (string.IsNullOrEmpty(condition.flagKey))
                {
                    // 与 npcId 同口径：没填 flagKey 视为永远满足。
                    return true;
                }

                return IsFlagComparisonMet(sessionState.HasStoryFlag(condition.flagKey), condition.comparison);
            }

            return IsConditionMet(condition, sessionState.playerState);
        }

        /// <summary>
        /// 只有属性上下文的旧重载：能判 PlayerStat 与 SubjectAverage。
        /// 好感度 / 剧情标记条件在这里拿不到数据，一律判不满足（宁可挡住，也不要把路线内容错放出来）。
        /// </summary>
        public static bool AreConditionsMet(IEnumerable<EventConditionData> conditions, PlayerState playerState)
        {
            if (conditions == null)
            {
                return true;
            }

            foreach (EventConditionData condition in conditions)
            {
                if (!IsConditionMet(condition, playerState))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsConditionMet(EventConditionData condition, PlayerState playerState)
        {
            if (condition == null || playerState == null)
            {
                return true;
            }

            switch (condition.subject)
            {
                case ConditionSubject.SubjectAverage:
                    return Compare(EndingController.GetSubjectAverage(playerState), condition);
                case ConditionSubject.NpcRelationship:
                case ConditionSubject.StoryFlag:
                    return false;
                default:
                    return Compare(playerState.GetStat(condition.statKey), condition);
            }
        }

        /// <summary>剧情标记只有「有 / 没有」：Equal、GreaterOrEqual 读作已设置，NotEqual、LessOrEqual 读作未设置。</summary>
        private static bool IsFlagComparisonMet(bool hasFlag, ComparisonType comparison)
        {
            switch (comparison)
            {
                case ComparisonType.NotEqual:
                case ComparisonType.LessOrEqual:
                    return !hasFlag;
                default:
                    return hasFlag;
            }
        }

        private static bool Compare(int currentValue, EventConditionData condition)
        {
            switch (condition.comparison)
            {
                case ComparisonType.GreaterOrEqual:
                    return currentValue >= condition.value;
                case ComparisonType.LessOrEqual:
                    return currentValue <= condition.value;
                case ComparisonType.Equal:
                    return currentValue == condition.value;
                case ComparisonType.NotEqual:
                    return currentValue != condition.value;
                default:
                    return false;
            }
        }
    }
}
