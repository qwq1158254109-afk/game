using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class PrimarySameNumbersTests
    {
        private const string Version = "primary_story_two_numbers_v1";
        private const string DeskTried = "primary_two_numbers_desk_tried";
        private const string QuizSettled = "primary_two_numbers_quiz_settled";
        private const string QuizPassed = "primary_two_numbers_quiz_passed";
        private const string QuizPartial = "primary_two_numbers_quiz_partial";

        [Test]
        public void NewRunDoesNotShowOldIncidentButExistingStoryRemains()
        {
            var state = CreateState();
            state.stageState.remainingTime -= 2;
            var incident = StoryEventDirector.FindById("ev_p1_painting_incident");
            Assert.That(StoryEventDirector.CanTrigger(incident, state), Is.True);

            state.SetStoryFlag(Version);
            Assert.That(StoryEventDirector.CanTrigger(incident, state), Is.False);
            StringAssert.DoesNotContain("风波", TaskBoardService.DescribeStage(state).NextStep);
            Assert.That(state.HasStoryFlag(StoryEventDirector.SeenFlag(incident.eventId)), Is.False);
        }

        [Test]
        public void PreparingNeitherWayStillUnlocksQuizAtExistingBudget()
        {
            var state = CreateState();
            state.SetStoryFlag(Version);
            Assert.That(StageProgression.GetChallengeStatus(state), Is.EqualTo(StageChallengeStatus.NeedsActions));
            state.stageState.remainingTime = 0;
            Assert.That(StageProgression.GetChallengeStatus(state), Is.EqualTo(StageChallengeStatus.Ready));
        }

        [Test]
        public void TeacherHelpUsesNewDialogueAndKeepsSingleReward()
        {
            var state = CreateState();
            var answer = StoryEventDirector.FindById("ev_p1_teacher_help");
            Assert.That(StoryEventDirector.GetDialogue(answer, state), Is.SameAs(answer.dialogue));
            state.SetStoryFlag(Version);
            state.locationState.currentLocationId = "location_school";

            StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);
            Assert.That(StoryEventDirector.CanTrigger(answer, state), Is.True);
            Assert.That(StoryEventDirector.GetDialogue(answer, state).dialogueId, Is.EqualTo("story_p1_same_numbers_teacher_help"));
            StoryEventDirector.Begin(answer, state);
            StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);
            StoryEventDirector.Begin(answer, state);
            Assert.That(state.deckState.masterDeck.Count(card => card.cardId == "card_study_after_class_review"), Is.EqualTo(1));
        }

        [TestCase(true, "ev_p1_same_numbers_quiz_pass")]
        [TestCase(false, "ev_p1_same_numbers_quiz_retry")]
        public void QuizResponseMatchesOutcomeAndSuppressesOldDuplicate(bool passed, string expectedId)
        {
            var state = CreateState(afterQuiz: true);
            state.SetStoryFlag(Version);
            state.SetStoryFlag(QuizSettled);
            state.SetStoryFlag(passed ? QuizPassed : QuizPartial);
            Assert.That(StoryEventDirector.FindPending(state)?.eventId, Is.EqualTo(expectedId));
            Assert.That(StoryEventDirector.CanTrigger(StoryEventDirector.FindById("ev_p2_exam_start"), state), Is.False);
        }

        [Test]
        public void DinnerRequiresCompletedQuizAndRealDinnerAfterDeskTry()
        {
            var state = CreateState(afterQuiz: true);
            state.SetStoryFlag(Version);
            state.SetStoryFlag(DeskTried);
            state.locationState.currentLocationId = "location_home_living";
            var dinner = StoryEventDirector.FindById("ev_p1_same_numbers_dinner");

            StoryEventDirector.RecordActivityCompletion("activity_home_family_dinner", state);
            state.SetStoryFlag(QuizSettled);
            Assert.That(StoryEventDirector.CanTrigger(dinner, state), Is.False);
            StoryEventDirector.RecordActivityCompletion("activity_home_family_dinner", state);
            Assert.That(StoryEventDirector.CanTrigger(dinner, state), Is.True);
            StoryEventDirector.Begin(dinner, state);
            Assert.That(StoryEventDirector.CanTrigger(dinner, state), Is.False);
        }

        [Test]
        public void TeacherReplyCannotAppearOffSchoolMap()
        {
            var state = CreateState(afterQuiz: true);
            state.SetStoryFlag(Version);
            state.SetStoryFlag(QuizSettled);
            state.SetStoryFlag(StoryEventDirector.SeenFlag("ev_p1_teacher_help"));
            var reply = StoryEventDirector.FindById("ev_p1_same_numbers_teacher_reply");

            state.locationState.currentLocationId = "location_study";
            Assert.That(StoryEventDirector.CanTrigger(reply, state), Is.False);
            state.locationState.currentLocationId = "location_school";
            Assert.That(StoryEventDirector.CanTrigger(reply, state), Is.False);
            StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);
            Assert.That(StoryEventDirector.CanTrigger(reply, state), Is.True);
        }

        [TestCase(false, false, 8)]
        [TestCase(true, false, 8)]
        [TestCase(true, true, 4)]
        public void PacingPreservesExistingRunsAndRestoresAccurateJournal(bool newStory, bool demoPacing, int budget)
        {
            const string scene = "Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity";
            var stages = MvpSampleDataFactory.CreateStoryStageSequence();
            var session = new GameSessionState();
            if (newStory) session.SetStoryFlag(Version);
            if (demoPacing) session.SetStoryFlag("primary_demo_four_actions_v1");

            var host = new GameObject("PrimaryDemoPacing");
            var activity = ScriptableObject.CreateInstance<ActivityData>();
            activity.activityId = "activity_test_ordinary_day";
            activity.timeCost = 1;
            try
            {
                var stage = host.AddComponent<StageController>();
                stage.SetSessionState(session);
                stage.StartStage(stages[0]);
                Assert.That(stages[0].timeLimit, Is.EqualTo(8), "Do not mutate shared content");
                Assert.That(session.stageState.remainingTime, Is.EqualTo(budget));
                var journal = TaskBoardService.Build(session, null)[0];
                Assert.That(journal.Progress, Is.Zero);
                Assert.That(journal.MaxProgress, Is.EqualTo(budget));

                for (int i = 1; i < budget; i++)
                {
                    stage.CompleteActivity(activity, null);
                }

                Assert.That(StageProgression.GetChallengeStatus(session), Is.EqualTo(StageChallengeStatus.NeedsActions));
                var content = new SaveContentResolver();
                content.Register(stages[0]);
                var codec = new SaveGameCodec(content);
                var restored = codec.Decode(codec.Encode(codec.Capture(session, scene, 0, null, Vector2.down))).Session;
                Assert.That(restored.stageState.remainingTime, Is.EqualTo(1));
                var restoredJournal = TaskBoardService.Build(restored, null)[0];
                Assert.That(restoredJournal.Progress, Is.EqualTo(budget - 1));
                Assert.That(restoredJournal.MaxProgress, Is.EqualTo(budget));

                stage.SetSessionState(restored);
                stage.CompleteActivity(activity, null);
                Assert.That(restored.stageState.remainingTime, Is.Zero);
                if (newStory)
                {
                    Assert.That(StageProgression.GetChallengeStatus(restored), Is.EqualTo(StageChallengeStatus.Ready));
                }
                stage.StartStage(stages[1]);
                Assert.That(restored.stageState.remainingTime, Is.EqualTo(5));
            }
            finally
            {
                Object.DestroyImmediate(activity);
                Object.DestroyImmediate(host);
            }
        }

        private static GameSessionState CreateState(bool afterQuiz = false)
        {
            var state = new GameSessionState();
            state.stageState.currentStage = MvpSampleDataFactory.CreateStoryStageSequence()[afterQuiz ? 1 : 0];
            state.stageState.remainingTime = state.stageState.currentStage.timeLimit;
            return state;
        }
    }
}
