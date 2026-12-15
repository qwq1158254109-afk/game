using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public enum StageChallengeStatus
    {
        Unavailable,
        Complete,
        NeedsActions,
        PendingStory,
        Ready
    }

    /// <summary>
    /// 阶段推进规则的唯一出处（2026-11-16，剧情 P1）：通关结算规则、下一阶段分叉、Boss 失败即结局。
    ///
    /// 阶段切换在工程里有两条路径——正式战斗走 BattleSettlementPlan（在会话副本上试算后整体提交），
    /// 旧调试界面走 BattleResultConsumer.ApplyStage + StageController.MoveToNextStage。
    /// 两条路径都调这里，保证分叉结果一致；这里只读写传进来的 GameSessionState，不碰场景对象。
    /// </summary>
    public static class StageProgression
    {
        /// <summary>Use the saved pacing for this run without modifying the shared stage or older saves.</summary>
        public static int GetActionBudget(StageData stage, GameSessionState state)
        {
            if (CampusWeekV2.IsActive(state) && PrimarySameNumbers.IsFirstChapter(stage)) return 9;
            if (PrimarySameNumbers.IsFirstChapter(stage) && PrimarySameNumbers.IsActive(state)
                && state.HasStoryFlag(PrimarySameNumbers.DemoPacing))
            {
                return PrimarySameNumbers.DemoActionBudget;
            }

            return Mathf.Max(0, stage?.timeLimit ?? 0);
        }

        public static StageChallengeStatus GetChallengeStatus(GameSessionState state)
        {
            StageState stage = state?.stageState;
            if (stage?.currentStage == null)
            {
                return StageChallengeStatus.Unavailable;
            }

            ChallengeData challenge = stage.currentStage.bossChallenge;
            if (CampusWeekV2.IsActive(state))
            {
                if (state.HasStoryFlag(CampusWeekV2.QuizSettled)) return StageChallengeStatus.Complete;
                if (challenge==null || state.endingReached) return StageChallengeStatus.Unavailable;
                return CampusWeekV2.IsExamDue(state) ? StageChallengeStatus.Ready : StageChallengeStatus.NeedsActions;
            }
            if (stage.bossDefeated || state.BattleResults.IsStageCleared(stage.currentStage)
                || (!string.IsNullOrEmpty(challenge?.challengeId)
                    && state.defeatedBossIds?.Contains(challenge.challengeId) == true))
            {
                return StageChallengeStatus.Complete;
            }

            if (challenge == null || state.endingReached)
            {
                return StageChallengeStatus.Unavailable;
            }

            if (!stage.bossUnlocked && stage.remainingTime > 0)
            {
                return StageChallengeStatus.NeedsActions;
            }

            return StoryEventDirector.FindPending(state) == null
                ? StageChallengeStatus.Ready : StageChallengeStatus.PendingStory;
        }

        public static string ChallengeName(ChallengeData challenge)
        {
            return string.IsNullOrWhiteSpace(challenge?.displayName) ? "阶段挑战" : challenge.displayName.Trim();
        }

        public struct Outcome
        {
            /// <summary>true = 本局到此结束（终局阶段、命中结局分支、或找不到下一阶段）。</summary>
            public bool endsRun;

            /// <summary>endsRun 时可能带的指定结局；为空表示按常规打分选结局。</summary>
            public string endingId;

            public StageData nextStage;

            /// <summary>命中的分支；走 nextStageId 回落或终局时为 null。</summary>
            public StageBranch branch;
        }

        /// <summary>
        /// 通关结算：按顺序逐条求值，条件满足的规则都发奖励。后一条能读到前一条刚写的标记。
        /// 必须在 clearStageRewards 之后、ResolveNext 之前调用。
        /// </summary>
        public static void ApplyClearRules(StageData stage, GameSessionState state, RewardResolver resolver, Action<RewardData> onApplied = null)
        {
            if (stage == null || state == null || stage.clearStageRules == null)
            {
                return;
            }

            if (resolver == null)
            {
                resolver = new RewardResolver();
            }

            foreach (ConditionalRewardRule rule in stage.clearStageRules)
            {
                if (rule == null || rule.rewards == null
                    || !EventConditionResolver.AreConditionsMet(rule.conditions, state))
                {
                    continue;
                }

                foreach (RewardData reward in rule.rewards)
                {
                    if (reward == null)
                    {
                        continue;
                    }

                    resolver.ApplyReward(reward, state);
                    onApplied?.Invoke(reward);
                }
            }
        }

        /// <summary>只读：算出当前阶段通关后去哪。不修改 state。</summary>
        public static Outcome ResolveNext(StageData stage, GameSessionState state, IEnumerable<StageData> sequence)
        {
            if (stage == null || stage.isFinalStage)
            {
                return new Outcome { endsRun = true };
            }

            if (stage.nextStageBranches != null)
            {
                foreach (StageBranch branch in stage.nextStageBranches)
                {
                    if (branch == null || !EventConditionResolver.AreConditionsMet(branch.conditions, state))
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(branch.endingId))
                    {
                        return new Outcome { endsRun = true, endingId = branch.endingId, branch = branch };
                    }

                    StageData target = FindStage(sequence, branch.targetStageId);
                    if (target != null)
                    {
                        return new Outcome { nextStage = target, branch = branch };
                    }

                    // 分支命中但目标阶段不在序列里是配置错误。不能就此结束本局，继续往下找可用的去向。
                    Debug.LogWarning("[StageProgression] 阶段 " + stage.stageId + " 的分支目标 "
                        + branch.targetStageId + " 不在阶段序列里，已跳过该分支。");
                }
            }

            StageData fallback = FindStage(sequence, stage.nextStageId);
            return fallback != null ? new Outcome { nextStage = fallback } : new Outcome { endsRun = true };
        }

        /// <summary>Boss 失败时调用。阶段配了 bossFailureEndingId 才结束本局并返回 true；否则不动（失败可重试）。</summary>
        public static bool TryEndRunOnBossFailure(StageData stage, GameSessionState state)
        {
            if (stage == null || state == null || string.IsNullOrEmpty(stage.bossFailureEndingId))
            {
                return false;
            }

            EndRun(state, stage.bossFailureEndingId);
            return true;
        }

        public static void EndRun(GameSessionState state, string endingId)
        {
            if (state == null)
            {
                return;
            }

            state.endingReached = true;
            if (!string.IsNullOrEmpty(endingId))
            {
                state.forcedEndingId = endingId;
            }
        }

        public static StageData FindStage(IEnumerable<StageData> sequence, string stageId)
        {
            if (sequence == null || string.IsNullOrEmpty(stageId))
            {
                return null;
            }

            foreach (StageData candidate in sequence)
            {
                if (candidate != null && candidate.stageId == stageId)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
