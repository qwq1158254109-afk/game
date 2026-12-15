using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed class JuniorBlankLineTests
    {
        private const string RouteVersion = "primary_story_two_numbers_v1";
        private const string FirstChoiceIntro = "ev_j1_same_numbers_blank_line";
        private const string OtherSchoolIntro = "ev_j1_same_numbers_blank_line_home";
        private const string FirstChoiceReply = "ev_j1_same_numbers_question_answered";
        private const string OtherSchoolReply = "ev_j1_same_numbers_margin_used";
        private const string ClassStudy = "Assets/Data/StudentGrowth/New2_0/SchoolMap/SchoolClassStudy.asset";
        private const string DeskPlan = "Assets/Data/StudentGrowth/New2_0/HomeMap/New20_HomeDeskPlan.asset";

        [TestCase(true, "stage_j1_good", FirstChoiceIntro, FirstChoiceReply, ClassStudy, DeskPlan,
            "junior_same_numbers_question_noted", PlayerStatKey.Confidence)]
        [TestCase(false, "stage_j1_bad", OtherSchoolIntro, OtherSchoolReply, DeskPlan, ClassStudy,
            "junior_same_numbers_margin_noted", PlayerStatKey.Mood)]
        public void AdmissionSelectsDistinctIntroAndMatchingActivityAcknowledgesSavedChoice(
            bool preferred, string stageId, string introId, string replyId, string actionPath,
            string otherActionPath, string choiceFlag, PlayerStatKey bonus)
        {
            WithJuniorEntry(preferred, true, (stage, session) =>
            {
                Assert.That(session.stageState.currentStage.stageId, Is.EqualTo(stageId));
                StoryEventData intro = StoryEventDirector.FindPending(session);
                Assert.That(intro?.eventId, Is.EqualTo(introId));
                var options = StoryEventDirector.GetDialogue(intro, session).lines[2].options;
                Assert.That(options.Count, Is.EqualTo(2));
                Assert.That(options[1].rewards, Is.Empty);
                Assert.That(options[0].rewards.Count, Is.EqualTo(1));

                var reply = StoryEventDirector.FindById(replyId);
                Assert.That(reply, Is.Not.Null);
                Assert.That(StoryEventDirector.CanTrigger(reply, session), Is.False);
                StoryEventDirector.Begin(intro, session);
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);

                // Apply the selected asset option exactly as DialogueRunner does.
                int beforeChoice = session.playerState.GetStat(bonus);
                new RewardResolver().ApplyRewards(options[0].rewards, session);
                Assert.That(session.HasStoryFlag(choiceFlag), Is.True);
                Assert.That(session.playerState.GetStat(bonus), Is.EqualTo(beforeChoice));
                Assert.That(StoryEventDirector.CanTrigger(reply, session), Is.False);

                session = Reload(session);
                stage.SetSessionState(session);
                Assert.That(session.HasStoryFlag(choiceFlag), Is.True);
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);
                CompleteMapActivity(stage, otherActionPath);
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);

                int timeBefore = session.stageState.remainingTime;
                CompleteMapActivity(stage, actionPath);
                Assert.That(StoryEventDirector.FindPending(session), Is.SameAs(reply));
                Assert.That(session.stageState.remainingTime, Is.EqualTo(timeBefore - 1));
                int beforeReply = session.playerState.GetStat(bonus);
                StoryEventDirector.Begin(reply, session);
                StoryEventDirector.Begin(reply, session);
                Assert.That(session.playerState.GetStat(bonus), Is.EqualTo(beforeReply + 1));
                Assert.That(session.stageState.remainingTime, Is.EqualTo(timeBefore - 1));
                Assert.That(StoryEventDirector.FindPending(Reload(session)), Is.Null);
            });
        }

        [TestCase(true, ClassStudy)]
        [TestCase(false, DeskPlan)]
        public void SkipAndPreviouslySeenSharedOpeningDoNotAddAChoiceOrFollowUp(bool preferred, string actionPath)
        {
            WithJuniorEntry(preferred, true, (stage, session) =>
            {
                var intro = StoryEventDirector.FindPending(session);
                Assert.That(intro, Is.Not.Null);
                StoryEventDirector.Begin(intro, session);
                new RewardResolver().ApplyRewards(intro.dialogue.lines[2].options[1].rewards, session);
                CompleteMapActivity(stage, actionPath);
                AssertNoNewChoice(session);
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);
            });
            WithJuniorEntry(preferred, true, (stage, session) =>
            {
                // Old opt-in saves in either admission route stored this one shared seen flag.
                session.SetStoryFlag(StoryEventDirector.SeenFlag(FirstChoiceIntro));
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);
                CompleteMapActivity(stage, actionPath);
                AssertNoNewChoice(session);
                Assert.That(StoryEventDirector.FindPending(session), Is.Null);
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LegacySaveCannotTriggerEitherNewIntroOrReply(bool preferred)
        {
            WithJuniorEntry(preferred, false, (stage, session) =>
            {
                CompleteMapActivity(stage, ClassStudy);
                CompleteMapActivity(stage, DeskPlan);
                foreach (string id in new[] { FirstChoiceIntro, OtherSchoolIntro, FirstChoiceReply, OtherSchoolReply })
                {
                    var ev = StoryEventDirector.FindById(id);
                    Assert.That(ev, Is.Not.Null);
                    Assert.That(StoryEventDirector.CanTrigger(ev, session), Is.False, id);
                }
            });
        }

        private static void AssertNoNewChoice(GameSessionState session)
        {
            Assert.That(session.HasStoryFlag("junior_same_numbers_question_noted"), Is.False);
            Assert.That(session.HasStoryFlag("junior_same_numbers_margin_noted"), Is.False);
            Assert.That(session.HasStoryFlag(StoryEventDirector.SeenFlag(FirstChoiceReply)), Is.False);
            Assert.That(session.HasStoryFlag(StoryEventDirector.SeenFlag(OtherSchoolReply)), Is.False);
        }

        private static void CompleteMapActivity(StageController stage, string assetPath)
        {
            ActivityData activity = AssetDatabase.LoadAssetAtPath<ActivityData>(assetPath);
            Assert.That(activity, Is.Not.Null, assetPath);
            Assert.That(EventConditionResolver.AreConditionsMet(activity.appearConditions, stage.sessionState), Is.True);
            stage.CompleteActivity(activity, null);
        }

        private static GameSessionState Reload(GameSessionState session)
        {
            var content = new SaveContentResolver();
            content.Register(session.stageState.currentStage);
            var codec = new SaveGameCodec(content);
            return codec.Decode(codec.Encode(codec.Capture(session,
                "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity", 0, null, Vector2.down))).Session;
        }

        private static void WithJuniorEntry(bool preferred, bool newStory,
            Action<StageController, GameSessionState> check)
        {
            var host = new GameObject("JuniorBlankLineTest");
            try
            {
                var stage = host.AddComponent<StageController>();
                stage.stageSequence = MvpSampleDataFactory.CreateStoryStageSequence();
                var session = new GameSessionState();
                if (newStory) session.SetStoryFlag(RouteVersion);
                if (preferred) session.SetStoryFlag("school_quality_good");
                stage.SetSessionState(session);
                stage.StartStage(stage.stageSequence[1]);
                stage.MoveToNextStage();
                check(stage, session);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
