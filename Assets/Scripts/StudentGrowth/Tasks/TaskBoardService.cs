using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public enum TaskBoardCategory
    {
        Stage,
        Growth
    }

    public enum TaskBoardStatus
    {
        InProgress,
        Locked,
        Complete
    }

    /// <summary>
    /// 任务详情里的一条“达成条件”。全部来自阶段状态、玩家属性或结局资产。
    /// Display 非空时直接显示（如“已解锁”），否则显示 Current / Target。
    /// </summary>
    public sealed class TaskBoardRequirement
    {
        public string Label;
        public int Current;
        public int Target;
        public ComparisonType Comparison = ComparisonType.GreaterOrEqual;
        public bool Met;
        public string Display;
    }

    public sealed class TaskBoardEntry
    {
        public string TaskId;
        public TaskBoardCategory Category;
        public string Title;
        public string Description;
        public TaskBoardStatus Status;
        public int Progress;
        public int MaxProgress;
        public string ProgressText;
        public string SourceText;
        public string ReasonText;
        public readonly List<TaskBoardRequirement> Requirements = new List<TaskBoardRequirement>();
    }

    /// <summary>
    /// 只读目标板数据源（2026-11-05）。
    /// 工程没有 TaskData / 任务存档 / 领取逻辑，这里只把现有阶段与结局资产
    /// 翻译成可显示的目标条目，不做任何状态写入。
    /// </summary>
    public static class TaskBoardService
    {
        public static List<TaskBoardEntry> Build(GameSessionState state, IReadOnlyList<EndingData> endings)
        {
            List<TaskBoardEntry> entries = new List<TaskBoardEntry>();
            if (state == null || state.playerState == null)
            {
                return entries;
            }

            StageState stageState = state.stageState;
            StageData stage = stageState == null ? null : stageState.currentStage;
            if (stage != null)
            {
                entries.Add(BuildStageEntry(state, stageState, stage));
                if (stage.bossChallenge != null)
                {
                    entries.Add(BuildBossEntry(state, stageState, stage));
                }
            }

            EndingData growthEnding = ResolveGrowthEnding(endings);
            if (growthEnding != null)
            {
                entries.Add(BuildGrowthEntry(state, growthEnding));
            }

            return entries;
        }

        private static TaskBoardEntry BuildStageEntry(GameSessionState state, StageState stageState, StageData stage)
        {
            bool cleared = state.clearedStageIds != null
                && !string.IsNullOrEmpty(stage.stageId)
                && state.clearedStageIds.Contains(stage.stageId);
            string stageName = DisplayName(stage.displayName, stage.stageId, "当前阶段");

            TaskBoardEntry entry = new TaskBoardEntry
            {
                TaskId = "stage_" + (string.IsNullOrEmpty(stage.stageId) ? "current" : stage.stageId),
                Category = TaskBoardCategory.Stage,
                Title = "完成「" + stageName + "」",
                Description = string.IsNullOrWhiteSpace(stage.description)
                    ? "推进当前阶段，击败阶段 Boss 后通关。"
                    : stage.description.Trim(),
                Status = cleared ? TaskBoardStatus.Complete : TaskBoardStatus.InProgress,
                Progress = cleared ? 1 : 0,
                MaxProgress = 1,
                ProgressText = cleared
                    ? "已通关"
                    : "剩余 " + Mathf.Max(0, stageState.remainingTime) + " 次行动",
                SourceText = "来源：阶段状态 · " + stageName + IdSuffix(stage.stageId),
                ReasonText = cleared ? "阶段已通关。" : "阶段 Boss 通关后自动完成。"
            };
            return entry;
        }

        private static TaskBoardEntry BuildBossEntry(GameSessionState state, StageState stageState, StageData stage)
        {
            ChallengeData boss = stage.bossChallenge;
            string bossName = DisplayName(boss.displayName, boss.challengeId, "阶段 Boss");
            bool defeated = stageState.bossDefeated
                || (state.defeatedBossIds != null
                    && !string.IsNullOrEmpty(boss.challengeId)
                    && state.defeatedBossIds.Contains(boss.challengeId));
            bool unlocked = stageState.bossUnlocked || stageState.remainingTime <= 0;
            int remaining = Mathf.Max(0, stageState.remainingTime);

            TaskBoardStatus status = defeated
                ? TaskBoardStatus.Complete
                : unlocked ? TaskBoardStatus.InProgress : TaskBoardStatus.Locked;

            TaskBoardEntry entry = new TaskBoardEntry
            {
                TaskId = "boss_" + (string.IsNullOrEmpty(boss.challengeId) ? "current" : boss.challengeId),
                Category = TaskBoardCategory.Stage,
                Title = "击败「" + bossName + "」",
                Description = "完成本阶段行动后解锁 Boss 挑战；击败后本阶段通关。",
                Status = status,
                Progress = defeated ? 1 : 0,
                MaxProgress = 1,
                ProgressText = defeated
                    ? "已击败"
                    : unlocked ? "Boss 已解锁" : "剩余 " + remaining + " 次行动后解锁",
                SourceText = "来源：阶段 Boss · " + bossName + IdSuffix(boss.challengeId),
                ReasonText = defeated
                    ? "Boss 已击败。"
                    : unlocked
                        ? "Boss 已解锁，前往挑战。"
                        : "阶段还剩 " + remaining + " 次行动，用完后自动解锁 Boss。"
            };

            entry.Requirements.Add(new TaskBoardRequirement
            {
                Label = "Boss 解锁",
                Display = unlocked ? "已解锁" : "未解锁",
                Met = unlocked
            });
            return entry;
        }

        private static TaskBoardEntry BuildGrowthEntry(GameSessionState state, EndingData ending)
        {
            PlayerState player = state.playerState;
            StageState stageState = state.stageState ?? new StageState();
            string endingName = DisplayName(ending.displayName, ending.endingId, "成长结局");

            List<TaskBoardRequirement> requirements = new List<TaskBoardRequirement>();
            if (ending.minimumSubjectAverage > 0)
            {
                requirements.Add(Requirement("三科均值", EndingController.GetSubjectAverage(player),
                    ending.minimumSubjectAverage, ComparisonType.GreaterOrEqual));
            }

            if (ending.minimumClearedStages > 0)
            {
                requirements.Add(Requirement("通关阶段", stageState.clearedStageCount,
                    ending.minimumClearedStages, ComparisonType.GreaterOrEqual));
            }

            if (ending.minimumDefeatedBosses > 0)
            {
                requirements.Add(Requirement("击败 Boss", stageState.defeatedBossCount,
                    ending.minimumDefeatedBosses, ComparisonType.GreaterOrEqual));
            }

            if (ending.maximumPressure < 100)
            {
                requirements.Add(Requirement("压力不超过", player.pressure,
                    ending.maximumPressure, ComparisonType.LessOrEqual));
            }

            if (ending.conditions != null)
            {
                foreach (EventConditionData condition in ending.conditions)
                {
                    if (condition == null)
                    {
                        continue;
                    }

                    if (condition.subject == ConditionSubject.NpcRelationship)
                    {
                        int value = state.npcRelationships == null ? 0 : state.npcRelationships.Get(condition.npcId);
                        requirements.Add(Requirement(
                            string.IsNullOrEmpty(condition.npcId) ? "NPC 好感" : "与 " + condition.npcId + " 的好感",
                            value, condition.value, condition.comparison));
                    }
                    else
                    {
                        requirements.Add(Requirement(StatLabel(condition.statKey),
                            player.GetStat(condition.statKey), condition.value, condition.comparison));
                    }
                }
            }

            int met = 0;
            for (int i = 0; i < requirements.Count; i++)
            {
                if (requirements[i].Met)
                {
                    met++;
                }
            }

            bool reached = state.endingReached;
            // 等价于 EndingController.CanUseEnding 的判定：上面已把阶段数、Boss 数、
            // 三科均值、压力上限与全部事件条件逐条翻译成 requirements。
            bool allMet = requirements.Count == 0 || met == requirements.Count;
            bool canUse = allMet && (!ending.requireEndingReached || reached);
            TaskBoardStatus status = ending.requireEndingReached && !reached
                ? TaskBoardStatus.Locked
                : canUse ? TaskBoardStatus.Complete : TaskBoardStatus.InProgress;

            int total = requirements.Count;
            int progress = total == 0 ? (status == TaskBoardStatus.Complete ? 1 : 0) : met;
            int maxProgress = total == 0 ? 1 : total;
            string progressText = total == 0
                ? (status == TaskBoardStatus.Complete ? "已达成" : "未达成")
                : met + " / " + total;

            string reason;
            if (status == TaskBoardStatus.Locked)
            {
                reason = "完成全部阶段后进入结局判定。";
            }
            else if (status == TaskBoardStatus.Complete)
            {
                reason = "全部条件已达成。";
            }
            else
            {
                reason = "还有 " + (total - met) + " 项条件未达成。";
            }

            TaskBoardEntry entry = new TaskBoardEntry
            {
                TaskId = "growth_" + (string.IsNullOrEmpty(ending.endingId) ? "current" : ending.endingId),
                Category = TaskBoardCategory.Growth,
                Title = "达成「" + endingName + "」",
                Description = string.IsNullOrWhiteSpace(ending.description)
                    ? "满足结局资产中的门槛后，在最终判定中达成此结局。"
                    : ending.description.Trim(),
                Status = status,
                Progress = progress,
                MaxProgress = maxProgress,
                ProgressText = progressText,
                SourceText = "来源：结局资产 · " + endingName + IdSuffix(ending.endingId),
                ReasonText = reason
            };
            entry.Requirements.AddRange(requirements);
            return entry;
        }

        private static TaskBoardRequirement Requirement(string label, int current, int target, ComparisonType comparison)
        {
            return new TaskBoardRequirement
            {
                Label = label,
                Current = current,
                Target = target,
                Comparison = comparison,
                Met = Compare(current, target, comparison)
            };
        }

        private static bool Compare(int current, int target, ComparisonType comparison)
        {
            switch (comparison)
            {
                case ComparisonType.LessOrEqual:
                    return current <= target;
                case ComparisonType.Equal:
                    return current == target;
                case ComparisonType.NotEqual:
                    return current != target;
                default:
                    return current >= target;
            }
        }

        private static EndingData ResolveGrowthEnding(IReadOnlyList<EndingData> endings)
        {
            if (endings == null)
            {
                return null;
            }

            EndingData first = null;
            for (int i = 0; i < endings.Count; i++)
            {
                EndingData ending = endings[i];
                if (ending == null)
                {
                    continue;
                }

                if (ending.endingId == "ending_stable_admission")
                {
                    return ending;
                }

                if (first == null)
                {
                    first = ending;
                }
            }

            return first;
        }

        private static string DisplayName(string displayName, string fallbackId, string fallback)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName.Trim();
            }

            return string.IsNullOrEmpty(fallbackId) ? fallback : fallbackId;
        }

        private static string IdSuffix(string id)
        {
            return string.IsNullOrEmpty(id) ? string.Empty : "（" + id + "）";
        }

        private static string StatLabel(PlayerStatKey key)
        {
            switch (key)
            {
                case PlayerStatKey.Chinese: return "语文";
                case PlayerStatKey.Math: return "数学";
                case PlayerStatKey.English: return "英语";
                case PlayerStatKey.Energy: return "精力";
                case PlayerStatKey.MaxEnergy: return "精力上限";
                case PlayerStatKey.Pressure: return "压力";
                case PlayerStatKey.Mood: return "心情";
                case PlayerStatKey.ParentRelation: return "亲子";
                case PlayerStatKey.Social: return "社交";
                case PlayerStatKey.Interest: return "兴趣";
                case PlayerStatKey.Confidence: return "自信";
                case PlayerStatKey.Autonomy: return "自主";
                case PlayerStatKey.Money: return "金钱";
                case PlayerStatKey.Sports: return "体育";
                default: return "属性";
            }
        }
    }
}
