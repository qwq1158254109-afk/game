using System.Collections.Generic;
using NUnit.Framework;
using StudentGrowth;
using UnityEditor;
using UnityEngine;

namespace StudentGrowth.Tests
{
    /// <summary>
    /// 剧情 P2 小学章（2026-11-16）：事件调度规则 + 用 Resources 里的真实资产把三条线各走一遍。
    ///
    /// 锁的契约：
    /// 1. 事件按阶段 / 已用行动数 / 条件触发，每局只弹一次，多个同时满足时按优先级；
    /// 2. 风波事件的两个选项分别开出地下线与考察期，各自接上对应的反应事件和书桌活动；
    /// 3. 地下线画到亲子关系掉线会被发现，谈开后改为妈妈知情的画画活动；
    /// 4. 考察期在小升初结算时转成许可线 / 禁画线，初中开头弹对应的结果事件；
    /// 5. 旧三阶段链上不会冒出任何剧情事件或路线活动。
    ///
    /// 这里走的是数据层（判定 + 奖励），不经过界面；界面接线要在 Play 里手动确认。
    /// </summary>
    public class StoryPrimaryChapterTests
    {
        private const string DeskHost = "activity_home_desk_plan";
        private const string EvIncident = "ev_p1_painting_incident";
        private const string EvAfterSecret = "ev_p1_after_secret";
        private const string EvAfterPromise = "ev_p1_after_promise";
        private const string EvGradeWarning = "ev_p1_grade_warning";
        private const string EvCaught = "ev_painting_caught";
        private const string EvReconcile = "ev_painting_reconcile";
        private const string EvAfterReconcile = "ev_painting_after_reconcile";
        private const string EvPermitResult = "ev_j1_permit_result";
        private const string EvBannedResult = "ev_j1_banned_result";

        private GameObject gameObject;
        private StageController stageController;
        private GameSessionState session;
        private List<StageData> stages;
        private readonly RewardResolver resolver = new RewardResolver { notifyItemToast = false };

        [SetUp]
        public void SetUp()
        {
            StoryEventDirector.InvalidateCache();
            StoryActivityCatalog.InvalidateCache();
            gameObject = new GameObject("StoryPrimaryChapterTests");
            stageController = gameObject.AddComponent<StageController>();
            session = new GameSessionState();
            stageController.SetSessionState(session);
            stages = MvpSampleDataFactory.CreateStoryStageSequence();
            stageController.stageSequence = stages;
            stageController.StartStage(stages[0]);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameObject);
        }

        // ---------- 调度规则（用内存里的假事件） ----------

        [Test]
        public void EventRespectsStageFilterAndActionCount()
        {
            StoryEventData storyEvent = FakeEvent("ev_fake", 0);
            storyEvent.stageIds.Add("stage_p2_primary_exam");
            storyEvent.minStageActionsUsed = 2;
            List<StoryEventData> events = new List<StoryEventData> { storyEvent };

            Assert.IsNull(StoryEventDirector.FindPending(session, events), "阶段不对不该触发");

            stageController.StartStage(StageProgression.FindStage(stages, "stage_p2_primary_exam"));
            SpendActions(1);
            Assert.IsNull(StoryEventDirector.FindPending(session, events), "行动数不够不该触发");

            SpendActions(1);
            Assert.AreSame(storyEvent, StoryEventDirector.FindPending(session, events));
        }

        [Test]
        public void EventFiresOnlyOnceAndRunsTriggerRewards()
        {
            StoryEventData storyEvent = FakeEvent("ev_fake", 0);
            storyEvent.triggerRewards.Add(new RewardData { rewardType = RewardType.AddPlayerStat, targetStat = PlayerStatKey.Mood, value = -10 });
            List<StoryEventData> events = new List<StoryEventData> { storyEvent };
            int moodBefore = session.playerState.mood;

            StoryEventDirector.Begin(storyEvent, session, resolver);

            Assert.AreEqual(moodBefore - 10, session.playerState.mood);
            Assert.IsNull(StoryEventDirector.FindPending(session, events));

            session.ClearStoryFlag(StoryEventDirector.SeenFlag("ev_fake"));
            Assert.AreSame(storyEvent, StoryEventDirector.FindPending(session, events), "清掉已看过标记后应能再弹");
        }

        [Test]
        public void HigherPriorityEventWinsAndEventsWithoutDialogueAreSkipped()
        {
            StoryEventData low = FakeEvent("ev_low", 1);
            StoryEventData high = FakeEvent("ev_high", 9);
            StoryEventData broken = FakeEvent("ev_broken", 99);
            broken.dialogue = null;

            Assert.AreSame(high, StoryEventDirector.FindPending(session, new List<StoryEventData> { low, broken, high }));
        }

        [Test]
        public void NoEventsAfterTheRunHasEnded()
        {
            session.endingReached = true;

            Assert.IsNull(StoryEventDirector.FindPending(session, new List<StoryEventData> { FakeEvent("ev_fake", 0) }));
        }

        [Test]
        public void StoryTextFillsCurrentNumbers()
        {
            session.playerState.chinese = 36;
            session.playerState.math = 36;
            session.playerState.english = 36;

            string text = StoryText.Format("平均 {avg}，约定 {promise_line}，还差 {promise_gap}", session);

            Assert.AreEqual("平均 36，约定 " + StoryThresholds.PromiseLine + "，还差 " + (StoryThresholds.PromiseLine - 36), text);
            Assert.AreEqual("没有占位符", StoryText.Format("没有占位符", session));
        }

        // ---------- 真实内容 ----------

        [Test]
        public void ContentAssetsAreBuiltAndWellFormed()
        {
            IReadOnlyList<StoryEventData> events = StoryEventDirector.LoadAll();
            Assert.GreaterOrEqual(events.Count, 9, "先跑菜单 Tools/Student Growth/Story/Build Primary Chapter Content");

            HashSet<string> eventIds = new HashSet<string>();
            foreach (StoryEventData storyEvent in events)
            {
                Assert.IsTrue(eventIds.Add(storyEvent.eventId), "事件 ID 重复：" + storyEvent.eventId);
                Assert.IsNotNull(storyEvent.dialogue, storyEvent.eventId + " 没有对话");
                Assert.Greater(storyEvent.dialogue.lines.Count, 0, storyEvent.eventId + " 的对话是空的");
                foreach (string stageId in storyEvent.stageIds)
                {
                    Assert.IsNotNull(StageProgression.FindStage(stages, stageId), storyEvent.eventId + " 指向不存在的阶段 " + stageId);
                }
            }

            HashSet<string> knownFlags = KnownFlags(eventIds);
            foreach (StoryEventData storyEvent in events)
            {
                AssertFlagsKnown(storyEvent.eventId, storyEvent.conditions, storyEvent.triggerRewards, knownFlags);
                foreach (DialogueLine line in storyEvent.dialogue.lines)
                {
                    foreach (DialogueOption option in line.options)
                    {
                        AssertFlagsKnown(storyEvent.eventId, option.requirements, option.rewards, knownFlags);
                    }
                }
            }

            IReadOnlyList<StoryActivityData> activities = StoryActivityCatalog.LoadAll();
            Assert.GreaterOrEqual(activities.Count, 3);
            foreach (StoryActivityData activity in activities)
            {
                Assert.IsFalse(string.IsNullOrEmpty(activity.hostActivityId), activity.activityId + " 没填寄宿的交互点");
                Assert.Greater(activity.fixedRewards.Count, 0, activity.activityId + " 没有任何效果");
                AssertFlagsKnown(activity.activityId, activity.appearConditions, activity.fixedRewards, knownFlags);
            }
        }

        [Test]
        public void IncidentWaitsForTwoActionsThenOffersTwoRoutes()
        {
            Assert.IsNull(StoryEventDirector.FindPending(session), "刚开局不该立刻弹风波事件");

            SpendActions(2);
            StoryEventData incident = StoryEventDirector.FindPending(session);

            Assert.IsNotNull(incident);
            Assert.AreEqual(EvIncident, incident.eventId);
            Assert.AreEqual(2, ChoiceLine(incident).options.Count);
            Assert.AreEqual(0, DeskActivities().Count, "做出选择之前书桌上不该有画画");
        }

        [Test]
        public void TeacherHelpOnLastActionSurvivesSaveLoadAndPlaysBeforeQuiz()
        {
            const string eventId = "ev_p1_teacher_help";
            const string activityPath = "Assets/Data/StudentGrowth/New2_0/SchoolMap/SchoolTeacherHelp.asset";
            const string scenePath = "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity";
            ActivityData teacherHelp = AssetDatabase.LoadAssetAtPath<ActivityData>(activityPath);
            Assert.IsNotNull(teacherHelp);

            SpendActions(2);
            PlayEvent(EvIncident, 0);
            PlayEvent(EvAfterSecret);
            SpendActions(session.stageState.remainingTime - 1);
            Assert.IsNull(StoryEventDirector.FindPending(session), "答疑前不能播放答疑对白");
            int mathBefore = session.playerState.math;
            int confidenceBefore = session.playerState.confidence;
            stageController.CompleteActivity(teacherHelp, null);

            Assert.AreEqual(0, session.stageState.remainingTime);
            Assert.AreEqual(mathBefore + 3, session.playerState.math);
            Assert.AreEqual(confidenceBefore + 3, session.playerState.confidence);
            Assert.AreEqual(StageChallengeStatus.PendingStory, StageProgression.GetChallengeStatus(session));

            var content = new SaveContentResolver();
            content.Register(stages[0]);
            var review = Resources.Load<CardData>("StudentGrowth/Battle/P2/card_study_after_class_review");
            Assert.IsNotNull(review);
            content.Register(review);
            var codec = new SaveGameCodec(content);
            session = codec.Decode(codec.Encode(codec.Capture(session, scenePath, 0, null, Vector2.down))).Session;
            PlayEvent(eventId);

            session = codec.Decode(codec.Encode(codec.Capture(session, scenePath, 0, null, Vector2.down))).Session;
            CollectionAssert.AreEqual(new[] { review }, session.deckState.masterDeck);
            Assert.IsNull(StoryEventDirector.FindPending(session), "答疑对白读档后不能重播");
            Assert.AreEqual(StageChallengeStatus.Ready, StageProgression.GetChallengeStatus(session));
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        public void DinnerAfterIncidentSurvivesSaveLoadAndPlaysBeforeTheExam(int paintingChoice, bool inExamPrep)
        {
            const string eventId = "ev_primary_dinner";
            const string activityPath = "Assets/Data/StudentGrowth/New2_0/HomeMap/New20_HomeFamilyDinner.asset";
            const string scenePath = "Assets/Scenes/StudentGrowth/Maps/HomeLivingRoomScene.unity";
            ActivityData dinner = AssetDatabase.LoadAssetAtPath<ActivityData>(activityPath);
            Assert.IsNotNull(dinner);

            var executor = gameObject.AddComponent<LocationActionExecutor>();
            var activities = gameObject.AddComponent<ActivityController>();
            var time = gameObject.AddComponent<TimeActionController>();
            time.SetSessionState(session);
            activities.SetSessionState(session);
            executor.Configure(session, stageController, activities, null, null, time);
            void EatDinner()
            {
                var result = executor.TryExecute(new LocationActionExecutionRequest
                {
                    source = LocationActionSource.Map,
                    requiresUnlockedLocation = false,
                    activity = dinner
                });
                Assert.IsTrue(result.success && result.activityResult.success, result.message);
            }

            EatDinner();
            Assert.IsNull(StoryEventDirector.FindPending(session), "风波前吃饭不会登记饭桌谈话");
            SpendActions(1);
            PlayEvent(EvIncident, paintingChoice);
            PlayEvent(inExamPrep ? EvAfterPromise : EvAfterSecret);
            if (inExamPrep)
            {
                ClearCurrentStage();
                PlayEvent("ev_p2_exam_start");
            }

            SpendActions(session.stageState.remainingTime - 1);
            Assert.IsNull(StoryEventDirector.FindPending(session), "风波前吃过饭也必须重新完成活动");
            int trustBefore = session.playerState.parentRelation;
            int moodBefore = session.playerState.mood;
            int dailyBefore = session.timeActionState.RemainingDailyActionPoints;
            EatDinner();
            Assert.AreEqual(0, session.stageState.remainingTime);
            Assert.AreEqual(dailyBefore - 1, session.timeActionState.RemainingDailyActionPoints);
            Assert.AreEqual(StageChallengeStatus.PendingStory, StageProgression.GetChallengeStatus(session));

            var content = new SaveContentResolver();
            content.Register(session.stageState.currentStage);
            var codec = new SaveGameCodec(content);
            GameSessionState RoundTrip() => codec.Decode(codec.Encode(codec.Capture(session, scenePath, 0, null, Vector2.down))).Session;

            session = RoundTrip();
            PlayEvent(eventId);
            session = RoundTrip();
            Assert.AreEqual(trustBefore + 5, session.playerState.parentRelation);
            Assert.AreEqual(moodBefore + 5, session.playerState.mood);
            Assert.IsNull(StoryEventDirector.FindPending(session), "饭桌谈话读档后不能重播");
            Assert.AreEqual(StageChallengeStatus.Ready, StageProgression.GetChallengeStatus(session));
        }

        [Test]
        public void PromiseRouteRunsThroughToPermit()
        {
            SpendActions(2);
            PlayEvent(EvIncident, 1);

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.PaintingPromise));
            Assert.AreEqual(60, session.playerState.parentRelation);
            Assert.AreEqual(40, session.playerState.autonomy);
            PlayEvent(EvAfterPromise);
            AssertDeskOffers("activity_story_paint_promise");

            Assert.IsNull(StoryEventDirector.FindPending(session), "预警要等到考察期中段");
            SpendActions(3);
            PlayEvent(EvGradeWarning);

            SetSubjects(StoryThresholds.PromiseLine);
            ClearCurrentStage();
            ClearCurrentStage();

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.PaintingPromise));
            PlayEvent(EvPermitResult);
            AssertDeskOffers("activity_story_paint_free");
            Assert.IsNull(StoryEventDirector.FindPending(session));
        }

        [Test]
        public void PromiseRouteMissedBecomesBanned()
        {
            SpendActions(2);
            PlayEvent(EvIncident, 1);
            PlayEvent(EvAfterPromise);
            SetSubjects(StoryThresholds.PromiseLine - 1);

            ClearCurrentStage();
            ClearCurrentStage();

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RouteBanned));
            PlayEvent(EvBannedResult);
            Assert.AreEqual(0, DeskActivities().Count, "禁画线书桌上不该有任何画画活动");
        }

        [Test]
        public void SecretRouteGetsCaughtThenReconcilesAndCanPaintOpenly()
        {
            SpendActions(2);
            PlayEvent(EvIncident, 0);

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RouteSecret));
            Assert.AreEqual(55, session.playerState.parentRelation);
            Assert.AreEqual(32, session.playerState.autonomy);
            PlayEvent(EvAfterSecret);
            StoryActivityData paint = AssertDeskOffers("activity_story_paint_secret");

            // 一次：绘画 +4、三科各 -1、亲子 -2。
            int interest = session.playerState.interest;
            int average = EndingController.GetSubjectAverage(session.playerState);
            resolver.ApplyRewards(paint.fixedRewards, session);
            Assert.AreEqual(interest + 4, session.playerState.interest);
            Assert.AreEqual(average - 1, EndingController.GetSubjectAverage(session.playerState));
            Assert.AreEqual(53, session.playerState.parentRelation);
            Assert.IsNull(StoryEventDirector.FindPending(session), "还没掉到线下不该被发现");

            // 画到亲子关系掉线。
            int guard = 0;
            while (session.playerState.parentRelation > StoryThresholds.SecretCaughtParentLine && guard++ < 50)
            {
                resolver.ApplyRewards(paint.fixedRewards, session);
            }

            int moodBefore = session.playerState.mood;
            PlayEvent(EvCaught);
            Assert.IsTrue(session.HasStoryFlag(StoryFlags.PaintingCaught));
            Assert.AreEqual(moodBefore - 10, session.playerState.mood);
            Assert.AreEqual(0, DeskActivities().Count, "被发现后不能再偷偷画");
            Assert.IsNull(StoryEventDirector.FindPending(session), "关系没缓和之前没有谈开的机会");

            // 关系回到线上 → 谈开。
            session.playerState.parentRelation = StoryThresholds.ReconcileParentLine;
            PlayEvent(EvReconcile, 0);
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.PaintingCaught));
            PlayEvent(EvAfterReconcile);
            AssertDeskOffers("activity_story_paint_reconciled");
            Assert.IsNull(StoryEventDirector.FindPending(session));

            // 谈开后的画画是妈妈知道的活动，不再扣除信任。
            var openPainting = AssertDeskOffers("activity_story_paint_reconciled");
            int trust = session.playerState.parentRelation;
            resolver.ApplyRewards(openPainting.fixedRewards, session);
            Assert.AreEqual(trust, session.playerState.parentRelation);
        }

        [Test]
        public void SecretRouteIsUntouchedByPrimaryExamSettlement()
        {
            SpendActions(2);
            PlayEvent(EvIncident, 0);
            PlayEvent(EvAfterSecret);
            SetSubjects(StoryThresholds.PromiseLine);

            ClearCurrentStage();
            ClearCurrentStage();

            Assert.IsTrue(session.HasStoryFlag(StoryFlags.RouteSecret));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RoutePermit));
            Assert.IsFalse(session.HasStoryFlag(StoryFlags.RouteBanned));
            PlayEvent("ev_j1_secret_result");
            Assert.IsNull(StoryEventDirector.FindPending(session));
        }

        [Test]
        public void NewGameUsesPrimaryStoryAndLegacySavesKeepTheirStages()
        {
            var bootstrap = gameObject.AddComponent<GameBootstrapper>();
            var newStages = bootstrap.GetStageSequence();
            Assert.AreEqual("stage_p1_painting", newStages[0].stageId);

            var oldStage = MvpSampleDataFactory.CreateThreeStageSequence()[1];
            Assert.AreEqual(oldStage.stageId, bootstrap.GetStageSequenceFor(oldStage)[1].stageId);
        }

        [Test]
        public void LegacyThreeStageChainSeesNoStoryContent()
        {
            List<StageData> legacy = MvpSampleDataFactory.CreateThreeStageSequence();
            stageController.stageSequence = legacy;
            foreach (StageData stage in legacy)
            {
                stageController.StartStage(stage);
                SpendActions(stage.timeLimit);

                Assert.IsNull(StoryEventDirector.FindPending(session), stage.stageId + " 上冒出了剧情事件");
                Assert.AreEqual(0, DeskActivities().Count, stage.stageId + " 的书桌上冒出了路线活动");
            }
        }

        // ---------- 辅助 ----------

        /// <summary>断言此刻该弹的正是这个事件，然后按界面的顺序走一遍：记账 → 触发奖励 →（可选）选项奖励。</summary>
        private void PlayEvent(string eventId, int optionIndex = -1)
        {
            StoryEventData pending = StoryEventDirector.FindPending(session);
            Assert.IsNotNull(pending, "此刻应该弹 " + eventId + "，但没有任何事件待触发");
            Assert.AreEqual(eventId, pending.eventId);

            StoryEventDirector.Begin(pending, session, resolver);
            if (optionIndex < 0)
            {
                return;
            }

            DialogueOption option = ChoiceLine(pending).options[optionIndex];
            Assert.IsTrue(EventConditionResolver.AreConditionsMet(option.requirements, session), "选项被置灰了：" + option.text);
            resolver.ApplyRewards(option.rewards, session);
        }

        private static DialogueLine ChoiceLine(StoryEventData storyEvent)
        {
            foreach (DialogueLine line in storyEvent.dialogue.lines)
            {
                if (line.HasOptions())
                {
                    return line;
                }
            }

            Assert.Fail(storyEvent.eventId + " 的对话里没有带选项的一行");
            return null;
        }

        private List<StoryActivityData> DeskActivities()
        {
            return StoryActivityCatalog.FindFor(DeskHost, session);
        }

        private StoryActivityData AssertDeskOffers(string activityId)
        {
            List<StoryActivityData> offered = DeskActivities();
            Assert.AreEqual(1, offered.Count, "书桌上应该恰好有一个路线活动");
            Assert.AreEqual(activityId, offered[0].activityId);
            return offered[0];
        }

        private void SpendActions(int count)
        {
            session.stageState.remainingTime = Mathf.Max(0, session.stageState.remainingTime - count);
        }

        private void ClearCurrentStage()
        {
            stageController.CompleteBoss(true);
            stageController.MoveToNextStage();
        }

        private void SetSubjects(int value)
        {
            session.playerState.chinese = value;
            session.playerState.math = value;
            session.playerState.english = value;
        }

        private static StoryEventData FakeEvent(string eventId, int priority)
        {
            StoryEventData storyEvent = ScriptableObject.CreateInstance<StoryEventData>();
            storyEvent.eventId = eventId;
            storyEvent.priority = priority;
            storyEvent.dialogue = ScriptableObject.CreateInstance<DialogueData>();
            storyEvent.dialogue.lines.Add(new DialogueLine { text = "……" });
            return storyEvent;
        }

        private static HashSet<string> KnownFlags(IEnumerable<string> eventIds)
        {
            HashSet<string> flags = new HashSet<string>
            {
                StoryFlags.RoutePermit, StoryFlags.RouteSecret, StoryFlags.RouteBanned,
                StoryFlags.PaintingPromise, StoryFlags.PaintingCaught, StoryFlags.SchoolQualityGood,
                StoryFlags.RouteArt, StoryFlags.RouteSports,
                StoryFlags.ExamArtPassed, StoryFlags.ExamSportsPassed, StoryFlags.ExamGaokaoPassed,
                "primary_story_two_numbers_v1", "primary_two_numbers_desk_tried",
                "primary_two_numbers_quiz_settled", "primary_two_numbers_quiz_passed", "primary_two_numbers_quiz_partial",
                "junior_same_numbers_question_noted", "junior_same_numbers_margin_noted"
            };
            foreach (string eventId in eventIds)
            {
                flags.Add(StoryEventDirector.SeenFlag(eventId));
            }

            return flags;
        }

        /// <summary>资产里填的标记名必须是已知的：拼错一个字母不会报错，只会让那条线静默失效。</summary>
        private static void AssertFlagsKnown(string owner, IEnumerable<EventConditionData> conditions, IEnumerable<RewardData> rewards, HashSet<string> known)
        {
            if (conditions != null)
            {
                foreach (EventConditionData condition in conditions)
                {
                    if (condition != null && condition.subject == ConditionSubject.StoryFlag)
                    {
                        Assert.IsTrue(known.Contains(condition.flagKey), owner + " 的条件用了未知标记：" + condition.flagKey);
                    }
                }
            }

            if (rewards != null)
            {
                foreach (RewardData reward in rewards)
                {
                    if (reward != null && (reward.rewardType == RewardType.SetStoryFlag || reward.rewardType == RewardType.ClearStoryFlag))
                    {
                        Assert.IsTrue(known.Contains(reward.flagKey), owner + " 的奖励用了未知标记：" + reward.flagKey);
                    }
                }
            }
        }
    }
}
