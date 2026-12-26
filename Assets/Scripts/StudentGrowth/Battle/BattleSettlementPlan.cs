using System;
using System.Collections.Generic;
using System.Reflection;

namespace StudentGrowth
{
    public enum BattleRewardTiming { Participation, Victory, Failure, Stage, InheritActivity }
    public enum MathExamGrade { None, Partial, Good, Excellent, Outstanding }

    public sealed class BattleSettlementPlan
    {
        internal BattleCheckpoint Final { get; }
        public IReadOnlyList<string> Rewards { get; }
        public IReadOnlyList<(PlayerStatKey Stat, int Delta)> StatChanges { get; }
        public StageData NextStage { get; }
        public bool EndingReached { get; }
        public bool Success { get; }
        public MathExamGrade ExamGrade { get; }

        private BattleSettlementPlan(GameSessionState before, GameSessionState after, List<string> rewards,
            bool success, MathExamGrade examGrade)
        {
            Final = new BattleCheckpoint(after);
            Rewards = rewards.AsReadOnly();
            NextStage = after.stageState.currentStage != before.stageState.currentStage
                ? after.stageState.currentStage : null;
            EndingReached = after.endingReached;
            Success = success;
            ExamGrade = examGrade;

            var changes = new List<(PlayerStatKey Stat, int Delta)>();
            foreach (PlayerStatKey stat in Enum.GetValues(typeof(PlayerStatKey)))
            {
                int delta = after.playerState.GetStat(stat) - before.playerState.GetStat(stat);
                if (delta != 0)
                {
                    changes.Add((stat, delta));
                }
            }

            StatChanges = changes.AsReadOnly();
        }
        internal static BattleSettlementPlan Prepare(GameSessionState source,EngineBattleResult result,
            ChallengeData challenge,ActivityData activity,bool stageAlreadyCleared,IReadOnlyList<StageData> stageSequence)
        {
            var copy=BattleCheckpoint.Copy(source);
            if(GrowthRelayBattle.Match(challenge))
            {
                if(activity!=null || !GrowthRelayBattle.TrySettle(copy,result,out string receipt))
                    throw new InvalidOperationException("当前运动会记录不接受这笔交棒。");
                return new BattleSettlementPlan(source,copy,new List<string>{receipt},copy.summerChallenge.relayReceived,MathExamGrade.None);
            }
            // Set all final values together; SetStat would clamp against an intermediate cap.
            foreach(var f in typeof(PlayerState).GetFields(BindingFlags.Public|BindingFlags.Instance))
                if(Enum.TryParse(f.Name,true,out PlayerStatKey key))f.SetValue(copy.playerState,result.Final.LegacyStats[key]);
            var descriptions=new List<string>();var resolver=new RewardResolver { notifyItemToast = false };
            MathExamGrade examGrade = challenge.useMathExamRules
                ? GradeMathExam(result.Final.Progress, result.Final.Definition.Target)
                : MathExamGrade.None;
            bool success = examGrade == MathExamGrade.None
                ? result.Outcome == BattleOutcome.Victory
                : examGrade >= MathExamGrade.Good;
            bool boss=challenge.isBoss && copy.stageState.currentStage?.bossChallenge==challenge;
            void RecordReward(RewardData reward)
            {
                if (reward == null || reward.rewardType == RewardType.AddPlayerStat
                    || reward.rewardType == RewardType.ReducePlayerStat || reward.rewardType == RewardType.ReducePressure
                    || reward.rewardType == RewardType.IncreaseMaxEnergy || reward.rewardType == RewardType.AddMoney)
                {
                    return;
                }

                string description = MapInteractionPromptFormatter.FormatReward(reward);
                if (!string.IsNullOrWhiteSpace(description))
                {
                    descriptions.Add(description);
                }
            }

            void Apply(IEnumerable<RewardData> rewards)
            {
                if(rewards==null)return;
                foreach(var reward in rewards)
                {
                    resolver.ApplyReward(reward, copy);
                    RecordReward(reward);
                }
            }
            if (CampusWeekMondayLesson.IsMatch(copy,challenge))
            {
                int lessonPressure=copy.playerState.pressure;
                copy.playerState=BattleCheckpoint.Copy(source.playerState);
                copy.playerState.SetStat(PlayerStatKey.Pressure,lessonPressure);
                if (!CampusWeekMondayLesson.TrySettle(copy,result,out string receipt)) throw new InvalidOperationException(receipt);
                descriptions.Add(receipt);
                descriptions.Add("不占放学行动，回教室后照常安排。");
                return new BattleSettlementPlan(source,copy,descriptions,success,examGrade);
            }
            if (CampusWeekPractice.IsMatch(copy,challenge))
            {
                if (challenge.splitPractice!=result.Final.Definition.IsSplitPractice)
                    throw new InvalidOperationException("复习角的题本和本场记录不一致。");
                if (!CampusWeekPractice.TrySettle(copy,result,out string message)) throw new InvalidOperationException(message);
                descriptions.Add(message); copy.ClampAll();
                return new BattleSettlementPlan(source,copy,descriptions,success,examGrade);
            }
            if (boss && CampusWeekV2.IsActive(copy))
            {
                // Exam focus, energy, block and temporary stat modifiers are battle resources.
                // Carry only the pressure receipt into daily life, not a second energy debit.
                int examPressure=copy.playerState.pressure;
                copy.playerState=BattleCheckpoint.Copy(source.playerState);
                copy.playerState.SetStat(PlayerStatKey.Pressure,examPressure);
                if (!CampusWeekV2.SettleQuiz(copy,result.Final.Progress))
                    throw new InvalidOperationException("此时不是首次周五小测。");
                PrimarySameNumbers.RecordQuizOutcome(copy,challenge,success);
                descriptions.Add("交卷后仍回到周五的教室。放学还可以做一件事，晚上回家写周记。");
                if(copy.HasStoryFlag(PrimarySameNumbers.DeskTried)) descriptions.Add("书桌练过，开考多抽了 1 张。");
                if(copy.HasStoryFlag("campus_week_v2_teacher")) descriptions.Add("张老师：你是从圈出来的那个字开始看的吗？");
                copy.ClampAll(); return new BattleSettlementPlan(source,copy,descriptions,success,examGrade);
            }
            if(!boss||!stageAlreadyCleared)
            {
                if(activity!=null)
                {
                    foreach(var reward in activity.fixedRewards)
                    {
                        if(reward==null)continue;
                        var timing=reward.battleTiming==BattleRewardTiming.InheritActivity?activity.battleRewardTiming:reward.battleTiming;
                        if(timing==BattleRewardTiming.Participation || success&&timing==BattleRewardTiming.Victory
                            || !success&&timing==BattleRewardTiming.Failure || boss&&success&&timing==BattleRewardTiming.Stage)
                            Apply(new[]{reward});
                    }
                    string key="battle:"+activity.activityId+":"+(success?"victory":"defeat");
                    copy.locationState.actionUseCount.TryGetValue(key,out int attempts);copy.locationState.actionUseCount[key]=attempts+1;
                    PrimarySameNumbers.RecordDeskAttempt(copy, activity);
                }
                foreach (var entry in result.Final.Events)
                {
                    if (entry.Kind == "Draw" && entry.Source == PrimarySameNumbers.DeskQuizDrawSource && entry.After > 0)
                    {
                        descriptions.Add("书桌自习：本场起手多抽 1 张牌");
                        break;
                    }
                }
                foreach (var entry in result.Final.Events)
                    if (entry.Kind == ClassroomQuizTactics.EventKind) { descriptions.Add(entry.Reason); break; }
                if (examGrade == MathExamGrade.Excellent)
                    Apply(challenge.mathExamExcellentRewards);
                else if (examGrade != MathExamGrade.Good)
                    Apply(challenge.isBoss?(success?challenge.bossClearRewards:challenge.bossFailureRewards)
                        :(success?challenge.successRewards:challenge.failureRewards));
                if(boss)
                {
                    PrimarySameNumbers.RecordQuizOutcome(copy, challenge, success);
                    copy.stageState.bossDefeated=success;
                    if(success)
                    {
                        var stage=copy.stageState.currentStage;
                        copy.stageState.clearedStageCount++;copy.stageState.defeatedBossCount++;
                        if(!copy.clearedStageIds.Contains(stage.stageId))copy.clearedStageIds.Add(stage.stageId);
                        if(!copy.defeatedBossIds.Contains(challenge.challengeId))copy.defeatedBossIds.Add(challenge.challengeId);
                        Apply(stage.clearStageRewards);
                        // 结算规则与分叉都读「战斗结果 + 通关奖励」之后的副本，所以去向只能在这里定，不能在开战时预先算好。
                        StageProgression.ApplyClearRules(stage, copy, resolver, RecordReward);
                    }

                    var currentStage = copy.stageState.currentStage;
                    bool endsOnLoss = !success && StageProgression.TryEndRunOnBossFailure(currentStage, copy);
                    if (!endsOnLoss && (success || currentStage.advanceOnBossFailure))
                    {
                        var outcome = StageProgression.ResolveNext(currentStage, copy, stageSequence);
                        if (outcome.endsRun)
                        {
                            StageProgression.EndRun(copy, outcome.endingId);
                        }
                        else
                        {
                            var nextStage = outcome.nextStage;
                            copy.itemInventory.ClearStageOnlyItems();
                            copy.stageState.currentStage = nextStage;
                            copy.stageState.remainingTime = StageProgression.GetActionBudget(nextStage, copy);
                            copy.stageState.bossUnlocked = false;
                            copy.stageState.bossDefeated = false;
                            copy.timeActionState.ResetToDefaults();
                            copy.locationState.actionUseCount.Clear();
                            Apply(nextStage.enterStageRewards);
                        }
                    }
                }
            }
            copy.ClampAll();
            return new BattleSettlementPlan(source, copy, descriptions, success, examGrade);
        }

        // Round thresholds up for arbitrary authored targets, exactly as the grade percentages require.
        internal static int MathExamPassMark(int target) => (int)((60L * target + 99) / 100);
        internal static int MathExamExcellentMark(int target) => (int)((80L * target + 99) / 100);
        private static MathExamGrade GradeMathExam(int progress, int target)
        {
            if (progress >= target) return MathExamGrade.Outstanding;
            if (progress >= MathExamExcellentMark(target)) return MathExamGrade.Excellent;
            if (progress >= MathExamPassMark(target)) return MathExamGrade.Good;
            return MathExamGrade.Partial;
        }
    }
}
