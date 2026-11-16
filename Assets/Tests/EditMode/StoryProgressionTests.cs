using System.Collections.Generic;
using NUnit.Framework;
using StudentGrowth;
using UnityEngine;

namespace StudentGrowth.Tests
{
    /// <summary>
    /// 剧情 P1 骨架（2026-11-16）：剧情标记、体育属性、阶段分叉、九阶段链。
    ///
    /// 锁的契约：
    /// 1. 标记能被奖励写入 / 清除，能被条件读到，并且进出存档不丢；
    /// 2. 只传 PlayerState 的旧判定重载读不到标记时判「不满足」，不会把路线内容错放出来；
    /// 3. 九阶段链两处真分叉（初中校质、高中方向）按标记走对，默认走差校 / 文化线；
    /// 4. 中考落榜两个口子（Boss 失败、均值不到线）都以指定结局结束本局；
    /// 5. 旧三阶段链行为不变（由 StageControllerTests 覆盖，这里只补分叉相关的）。
    /// </summary>
    public class StoryProgressionTests
    {
        private const string ScenePath = "Assets/Scenes/StudentGrowth/Maps/ShopMapScene.unity";

        private GameObject gameObject;
        private StageController stageController;
        private GameSessionState session;
        private List<StageData> stages;

        [SetUp]
        public void SetUp()
        {
            gameObject = new GameObject("StoryProgressionTests");
            stageController = gameObject.AddComponent<StageController>();
            session = new GameSessionState();
            stageController.SetSessionState(session);
            stages = MvpSampleDataFactory.CreateStoryStageSequence();
            stageController.stageSequence = stages;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameObject);
        }

        // ---------- 标记 ----------

        [Test]
        public void RewardsSetAndClearStoryFlags()
        {
            RewardResolver resolver = new RewardResolver();

            resolver.ApplyReward(new RewardData { rewardType = RewardType.SetStoryFlag, flagKey = "flag_a" }, session);
            resolver.ApplyReward(new RewardData { rewardType = RewardType.SetStoryFlag, flagKey = "flag_a" }, session);
            Assert.IsTrue(session.HasStoryFlag("flag_a"));
            Assert.AreEqual(1, session.storyFlags.Count, "重复写同一个标记不应产生重复项");

            resolver.ApplyReward(new RewardData { rewardType = RewardType.ClearStoryFlag, flagKey = "flag_a" }, session);
            Assert.IsFalse(session.HasStoryFlag("flag_a"));
        }

        [Test]
        public void StoryFlagConditionReadsSessionFlags()
        {
            EventConditionData isSet = FlagCondition("flag_a", ComparisonType.Equal);
            EventConditionData isUnset = FlagCondition("flag_a", ComparisonType.NotEqual);

            Assert.IsFalse(EventConditionResolver.IsConditionMet(isSet, session));
            Assert.IsTrue(EventConditionResolver.IsConditionMet(isUnset, session));

            session.SetStoryFlag("flag_a");

            Assert.IsTrue(EventConditionResolver.IsConditionMet(isSet, session));
            Assert.IsFalse(EventConditionResolver.IsConditionMet(isUnset, session));
        }

        [Test]
        public void PlayerStateOnlyOverloadRejectsStoryFlagConditions()
        {
            session.SetStoryFlag("flag_a");

            // 旧重载拿不到标记表：无论标记在不在，都不能放行。
            Assert.IsFalse(EventConditionResolver.IsConditionMet(FlagCondition("flag_a", ComparisonType.Equal), session.playerState));
            Assert.IsFalse(EventConditionResolver.IsConditionMet(FlagCondition("flag_b", ComparisonType.NotEqual), session.playerState));
        }

        [Test]
        public void SubjectAverageConditionUsesThreeSubjectMean()
        {
            session.playerState.chinese = 40;
            session.playerState.math = 50;
            session.playerState.english = 60;
            EventConditionData atLeast50 = new EventConditionData
            {
                subject = ConditionSubject.SubjectAverage, comparison = ComparisonType.GreaterOrEqual, value = 50
            };
            EventConditionData atLeast51 = new EventConditionData
            {
                subject = ConditionSubject.SubjectAverage, comparison = ComparisonType.GreaterOrEqual, value = 51
            };

            Assert.IsTrue(EventConditionResolver.IsConditionMet(atLeast50, session));
            Assert.IsFalse(EventConditionResolver.IsConditionMet(atLeast51, session));
        }

        [Test]
        public void ActivityAppearConditionsCanReadStoryFlags()
        {
            StageData stage = ScriptableObject.CreateInstance<StageData>();
            stage.stageId = "stage_flag_gate";
            stage.timeLimit = 3;
            ActivityData gated = ScriptableObject.CreateInstance<ActivityData>();
            gated.activityId = "activity_gated";
            gated.appearConditions.Add(FlagCondition(StoryFlags.RouteSecret, ComparisonType.Equal));
            stage.availableActivities.Add(gated);
            stageController.StartStage(stage);

            Assert.AreEqual(0, stageController.GetAvailableActivities().Count);

            session.SetStoryFlag(StoryFlags.RouteSecret);

            Assert.AreEqual(1, stageController.GetAvailableActivities().Count);
        }

        [Test]
        public void EndingConditionsCanReadStoryFlags()
        {
            EndingData ending = ScriptableObject.CreateInstance<EndingData>();
            ending.endingId = "ending_flag_gate";
            ending.maximumPressure = 100;
            ending.conditions.Add(FlagCondition(StoryFlags.ExamArtPassed, ComparisonType.Equal));
            EndingController controller = gameObject.AddComponent<EndingController>();

            Assert.IsFalse(controller.CanUseEnding(ending, session));

            session.SetStoryFlag(StoryFlags.ExamArtPassed);

            Assert.IsTrue(controller.CanUseEnding(ending, session));
        }

        // ---------- 体育属性 ----------

        [Test]
        public void SportsStatHasDefaultAndClamps()
        {
            Assert.AreEqual(30, session.playerState.sports);

            session.playerState.AddStat(PlayerStatKey.Sports, 6);
            Assert.AreEqual(36, session.playerState.GetStat(PlayerStatKey.Sports));

            session.playerState.AddStat(PlayerStatKey.Sports, 1000);
            Assert.AreEqual(ValueClampUtility.StatMax, session.playerState.sports);
        }

        [Test]
        public void SportsStaysLastInPlayerStatKey()
        {
            // 存量资产按序号序列化 PlayerStatKey：Money 必须还是 12，新值只能排在它后面。
            Assert.AreEqual(12, (int)PlayerStatKey.Money);
            Assert.AreEqual(13, (int)PlayerStatKey.Sports);
            Assert.AreEqual(13, (int)RewardType.AddRelationship);
            Assert.AreEqual(1, (int)ConditionSubject.NpcRelationship);
        }

        // ---------- 存档 ----------

        [Test]
        public void StoryFlagsSportsAndForcedEndingSurviveRoundtrip()
        {
            SaveGameCodec codec = new SaveGameCodec(new SaveContentResolver());
            session.SetStoryFlag(StoryFlags.RoutePermit);
            session.SetStoryFlag(StoryFlags.SchoolQualityGood);
            session.playerState.sports = 47;
            session.forcedEndingId = MvpSampleDataFactory.EndingNoHighSchoolId;

            string json = codec.Encode(codec.Capture(session, ScenePath, 0, null, Vector2.down));
            GameSessionState restored = codec.Decode(json).Session;

            Assert.IsTrue(restored.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsTrue(restored.HasStoryFlag(StoryFlags.SchoolQualityGood));
            Assert.AreEqual(2, restored.storyFlags.Count);
            Assert.AreEqual(47, restored.playerState.sports);
            Assert.AreEqual(MvpSampleDataFactory.EndingNoHighSchoolId, restored.forcedEndingId);
        }

        [Test]
        public void OldSaveWithoutNewFieldsLoadsWithDefaults()
        {
            SaveGameCodec codec = new SaveGameCodec(new SaveContentResolver());
            string json = codec.Encode(codec.Capture(session, ScenePath, 0, null, Vector2.down));

            // 模拟旧档：把本次新增的三个字段从 JSON 里删掉。
            Newtonsoft.Json.Linq.JObject root = Newtonsoft.Json.Linq.JObject.Parse(json);
            root.Remove("storyFlags");
            root.Remove("forcedEndingId");
            ((Newtonsoft.Json.Linq.JObject)root["player"]).Remove("sports");

            GameSessionState restored = codec.Decode(root.ToString()).Session;

            Assert.AreEqual(0, restored.storyFlags.Count);
            Assert.IsNull(restored.forcedEndingId);
            Assert.AreEqual(30, restored.playerState.sports, "旧档缺 sports 应读成默认值，而不是 0");
        }

        // ---------- 九阶段链 ----------

        [Test]
        public void StoryChainHasNineStagesWithUniqueIdsAndThreeFinals()
        {
            Assert.AreEqual(9, stages.Count);
            HashSet<string> ids = new HashSet<string>();
            int finals = 0;
            foreach (StageData stage in stages)
            {
                Assert.IsTrue(ids.Add(stage.stageId), "阶段 ID 重复：" + stage.stageId);
                Assert.IsNotNull(stage.bossChallenge, stage.stageId + " 没有 Boss");
                Assert.Greater(stage.availableActivities.Count, 0, stage.stageId + " 没有活动，时间耗不完");
                Assert.Greater(stage.locationTier, 0, stage.stageId + " 没配地点档位");
                if (stage.isFinalStage)
                {
                    finals++;
                }
            }

            Assert.AreEqual(3, finals);
        }

        [Test]
        public void EveryStageReferenceInTheChainResolves()
        {
            foreach (StageData stage in stages)
            {
                if (!stage.isFinalStage)
                {
                    Assert.IsNotNull(StageProgression.FindStage(stages, stage.nextStageId), stage.stageId + " 的 nextStageId 悬空");
                }

                foreach (StageBranch branch in stage.nextStageBranches)
                {
                    if (string.IsNullOrEmpty(branch.endingId))
                    {
                        Assert.IsNotNull(StageProgression.FindStage(stages, branch.targetStageId), stage.stageId + " 的分支目标悬空");
                    }
                }
            }
        }

        [Test]
        public void DefaultPathWalksBadSchoolAndCultureLine()
        {
            List<string> visited = PlayToEnd();

            CollectionAssert.AreEqual(
                new[]
                {
                    "stage_p1_painting", "stage_p2_primary_exam", "stage_j1_bad",
                    "stage_j2_zhongkao", "stage_h1_direction", "stage_h2_culture"
                },
                visited);
            Assert.IsTrue(session.endingReached);
            Assert.IsNull(session.forcedEndingId);
            Assert.IsTrue(session.HasStoryFlag(StoryFlags.ExamGaokaoPassed));
            Assert.AreEqual(6, session.stageState.defeatedBossCount);
        }

        [Test]
        public void HighAverageAtPrimaryExamBranchesToGoodSchool()
        {
            SetSubjects(StoryThresholds.GoodSchoolLine);

            List<string> visited = PlayToEnd();

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.SchoolQualityGood));
            Assert.AreEqual("stage_j1_good", visited[2]);
            CollectionAssert.DoesNotContain(visited, "stage_j1_bad");
        }

        [Test]
        public void PromiseMetBecomesPermitRoute()
        {
            session.SetStoryFlag(StoryFlags.PaintingPromise);
            SetSubjects(StoryThresholds.PromiseLine);

            ClearThrough("stage_p2_primary_exam");

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RouteBanned));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.PaintingPromise), "考察期标记结算后应清除");
        }

        [Test]
        public void PromiseMissedBecomesBannedRouteWithMoodPenalty()
        {
            session.SetStoryFlag(StoryFlags.PaintingPromise);
            SetSubjects(StoryThresholds.PromiseLine - 1);

            ClearThrough("stage_p1_painting");
            int moodBefore = session.playerState.mood;
            ClearThrough("stage_p2_primary_exam");

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RouteBanned));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.PaintingPromise));
            Assert.AreEqual(moodBefore - 15, session.playerState.mood);
        }

        [Test]
        public void NoPromiseLeavesPrimaryRouteFlagsUntouched()
        {
            session.SetStoryFlag(StoryFlags.RouteSecret);

            ClearThrough("stage_p2_primary_exam");

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RouteSecret));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RouteBanned));
        }

        [Test]
        public void ArtRouteBranchesToArtExam()
        {
            session.SetStoryFlag(StoryFlags.RouteArt);

            List<string> visited = PlayToEnd();

            Assert.AreEqual("stage_h2_art", visited[visited.Count - 1]);
            Assert.IsTrue(session.HasStoryFlag(StoryFlags.ExamArtPassed));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.ExamGaokaoPassed));
        }

        [Test]
        public void SportsRouteBranchesToSportsExam()
        {
            session.SetStoryFlag(StoryFlags.RouteSports);

            List<string> visited = PlayToEnd();

            Assert.AreEqual("stage_h2_sports", visited[visited.Count - 1]);
            Assert.IsTrue(session.HasStoryFlag(StoryFlags.ExamSportsPassed));
        }

        [Test]
        public void LosingZhongkaoBossEndsRunWithNoHighSchoolEnding()
        {
            ClearThrough("stage_j1_bad");
            Assert.AreEqual("stage_j2_zhongkao", session.stageState.currentStage.stageId);

            stageController.CompleteBoss(false);

            Assert.IsTrue(session.endingReached);
            Assert.AreEqual(MvpSampleDataFactory.EndingNoHighSchoolId, session.forcedEndingId);
            Assert.AreEqual("stage_j2_zhongkao", session.stageState.currentStage.stageId);
        }

        [Test]
        public void WinningZhongkaoBelowLineStillEndsRun()
        {
            ClearThrough("stage_j1_bad");
            SetSubjects(StoryThresholds.ZhongkaoLine - 1);

            stageController.CompleteBoss(true);
            stageController.MoveToNextStage();

            Assert.IsTrue(session.endingReached);
            Assert.AreEqual(MvpSampleDataFactory.EndingNoHighSchoolId, session.forcedEndingId);
            Assert.AreEqual("stage_j2_zhongkao", session.stageState.currentStage.stageId, "落榜后不应进入高中阶段");
        }

        [Test]
        public void LosingOrdinaryBossStaysRetryable()
        {
            stageController.StartStage(stages[0]);

            stageController.CompleteBoss(false);

            Assert.IsFalse(session.endingReached);
            Assert.IsNull(session.forcedEndingId);
            Assert.AreEqual(0, session.stageState.clearedStageCount);
        }

        [Test]
        public void ForcedEndingWinsOverScoring()
        {
            List<EndingData> endings = MvpSampleDataFactory.CreateDefaultEndings();
            endings.AddRange(MvpSampleDataFactory.CreateStoryEndings());
            EndingController controller = gameObject.AddComponent<EndingController>();
            session.endingReached = true;

            Assert.AreNotEqual(MvpSampleDataFactory.EndingNoHighSchoolId, controller.SelectEnding(session, endings).endingId,
                "没被剧情指定时，中途结局不该靠打分被选中");

            session.forcedEndingId = MvpSampleDataFactory.EndingNoHighSchoolId;

            Assert.AreEqual(MvpSampleDataFactory.EndingNoHighSchoolId, controller.SelectEnding(session, endings).endingId);
        }

        // ---------- 分叉规则本身 ----------

        [Test]
        public void BranchWithMissingTargetFallsBackToNextStageId()
        {
            StageData current = ScriptableObject.CreateInstance<StageData>();
            current.stageId = "stage_a";
            current.nextStageId = "stage_b";
            current.nextStageBranches.Add(new StageBranch { targetStageId = "stage_missing" });
            StageData fallback = ScriptableObject.CreateInstance<StageData>();
            fallback.stageId = "stage_b";

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("stage_missing"));
            StageProgression.Outcome outcome = StageProgression.ResolveNext(current, session, new List<StageData> { current, fallback });

            Assert.IsFalse(outcome.endsRun);
            Assert.AreSame(fallback, outcome.nextStage);
        }

        [Test]
        public void FirstMatchingBranchWins()
        {
            session.SetStoryFlag(StoryFlags.RouteArt);
            session.SetStoryFlag(StoryFlags.RouteSports);
            StageData h1 = StageProgression.FindStage(stages, "stage_h1_direction");

            StageProgression.Outcome outcome = StageProgression.ResolveNext(h1, session, stages);

            // 两个互斥标记同时存在是配置 / 流程错误，但结果必须确定：按分支顺序取第一条。
            Assert.AreEqual("stage_h2_art", outcome.nextStage.stageId);
        }

        [Test]
        public void StoryStagesUseLocationTierForMapUnlocks()
        {
            StageMapLocationAvailabilityService service = new StageMapLocationAvailabilityService();
            StageData p1 = StageProgression.FindStage(stages, "stage_p1_painting");
            StageData j1 = StageProgression.FindStage(stages, "stage_j1_bad");

            Assert.AreEqual(StageMapLocationStatus.Locked, ClubStatus(service, p1));
            Assert.AreEqual(StageMapLocationStatus.Unlocked, ClubStatus(service, j1));
            Assert.AreEqual(j1.displayName, MvpSampleDataFactory.CreateDefaultStageMapData(j1).title);
        }

        // ---------- 辅助 ----------

        private StageMapLocationStatus ClubStatus(StageMapLocationAvailabilityService service, StageData stage)
        {
            session.stageState.currentStage = stage;
            StageMapData mapData = MvpSampleDataFactory.CreateDefaultStageMapData(stage);
            foreach (StageMapLocationEntry entry in mapData.locations)
            {
                if (entry.locationId == "location_club")
                {
                    return service.ResolveStatus(entry, session, null, null);
                }
            }

            Assert.Fail("阶段地图里没有社团活动室");
            return StageMapLocationStatus.Hidden;
        }

        /// <summary>从 p1 开始一路打赢 Boss 直到结局，返回走过的阶段 ID。</summary>
        private List<string> PlayToEnd()
        {
            List<string> visited = new List<string>();
            stageController.StartStage(stages[0]);
            for (int guard = 0; guard < 20 && !session.endingReached; guard++)
            {
                visited.Add(session.stageState.currentStage.stageId);
                stageController.CompleteBoss(true);
                if (!session.endingReached)
                {
                    stageController.MoveToNextStage();
                }
            }

            return visited;
        }

        /// <summary>从 p1 开始打赢 Boss，直到打完 lastStageId 并进入它之后的阶段。</summary>
        private void ClearThrough(string lastStageId)
        {
            if (session.stageState.currentStage == null)
            {
                stageController.StartStage(stages[0]);
            }

            for (int guard = 0; guard < 20; guard++)
            {
                string current = session.stageState.currentStage.stageId;
                stageController.CompleteBoss(true);
                stageController.MoveToNextStage();
                if (current == lastStageId)
                {
                    return;
                }
            }

            Assert.Fail("没走到阶段 " + lastStageId);
        }

        private void SetSubjects(int value)
        {
            session.playerState.chinese = value;
            session.playerState.math = value;
            session.playerState.english = value;
        }

        private static EventConditionData FlagCondition(string flagKey, ComparisonType comparison)
        {
            return new EventConditionData { subject = ConditionSubject.StoryFlag, flagKey = flagKey, comparison = comparison };
        }
    }
}
