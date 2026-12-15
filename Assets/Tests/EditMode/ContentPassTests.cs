using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class ContentPassTests
    {
        private const string Version = "primary_story_two_numbers_v1";
        private const string QuizSettled = "primary_two_numbers_quiz_settled";

        [Test]
        public void PondWalkAndRunRetainDifferentRewardsAndUseOneStageAction()
        {
            const string path = "Assets/Data/StudentGrowth/New2_0/ParkMap/ParkPondWalk.asset";
            var activity = AssetDatabase.LoadAssetAtPath<ActivityData>(path);
            Assert.That(activity, Is.Not.Null);
            Assert.That(activity.activityType, Is.EqualTo(ActivityType.Event));
            Assert.That(activity.timeCost, Is.EqualTo(1));
            Assert.That(activity.maxUsesPerStage, Is.EqualTo(1));
            Assert.That(activity.linkedEvent, Is.TypeOf<ParkMapEventData>());

            var host = new GameObject("Park rewards test");
            try
            {
                var state = new GameSessionState();
                var resolver = host.AddComponent<ActivityController>();
                var stage = host.AddComponent<StageController>();
                resolver.SetSessionState(state);
                stage.SetSessionState(state);
                stage.StartStage(MvpSampleDataFactory.CreateStoryStageSequence()[0]);

                var choices = activity.linkedEvent.choices;
                var sports = state.playerState.sports;
                var energy = state.playerState.energy;
                var pressure = state.playerState.pressure;
                var remaining = state.stageState.remainingTime;
                var run = resolver.ResolveActivity(activity, choices[1]);
                Assert.That(run.selectedChoice, Is.SameAs(choices[1]));
                stage.CompleteActivity(activity, run);
                Assert.That(state.playerState.sports, Is.EqualTo(sports + 2));
                Assert.That(state.playerState.energy, Is.EqualTo(energy - 3));
                Assert.That(state.playerState.pressure, Is.EqualTo(pressure - 2));
                Assert.That(state.stageState.remainingTime, Is.EqualTo(remaining - 1));

                state.playerState.energy = 5;
                Assert.That(EventConditionResolver.AreConditionsMet(choices[1].requirements, state), Is.False);
                var walking = resolver.ResolveActivity(activity, choices[0]);
                Assert.That(walking.selectedChoice, Is.SameAs(choices[0]));
                stage.CompleteActivity(activity, walking);
                Assert.That(state.playerState.pressure, Is.EqualTo(pressure - 7));
                Assert.That(state.playerState.sports, Is.EqualTo(sports + 2));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ReviewPlanIsOptionalAfterQuizAndCannotReplay()
        {
            var state = new GameSessionState();
            var p2 = MvpSampleDataFactory.CreateStoryStageSequence()[1];
            state.stageState.currentStage = p2;
            state.stageState.remainingTime = p2.timeLimit - 1;
            state.SetStoryFlag(QuizSettled);
            var review = StoryEventDirector.FindById("ev_p2_same_numbers_review_plan");
            Assert.That(review, Is.Not.Null);
            Assert.That(StoryEventDirector.CanTrigger(review, state), Is.False);
            state.SetStoryFlag(Version);
            Assert.That(StoryEventDirector.CanTrigger(review, state), Is.False);
            StoryEventDirector.RecordActivityCompletion("activity_school_class_study", state);
            Assert.That(StoryEventDirector.CanTrigger(review, state), Is.True);
            StoryEventDirector.Begin(review, state);
            Assert.That(StoryEventDirector.CanTrigger(review, state), Is.False);
        }

        [TestCase(2, "ev_j1_same_numbers_blank_line", "ev_j1_same_numbers_blank_line_home")]
        [TestCase(3, "ev_j1_same_numbers_blank_line_home", "ev_j1_same_numbers_blank_line")]
        public void JuniorOpeningWorksOnEitherNewSchoolRouteButNotLegacy(int i, string expectedId, string otherId)
        {
            var state = new GameSessionState();
            var stage = MvpSampleDataFactory.CreateStoryStageSequence()[i];
            state.stageState.currentStage = stage;
            state.stageState.remainingTime = stage.timeLimit;
            var firstPage = StoryEventDirector.FindById(expectedId);
            var otherPage = StoryEventDirector.FindById(otherId);
            Assert.That(firstPage, Is.Not.Null);
            Assert.That(otherPage, Is.Not.Null);
            Assert.That(StoryEventDirector.CanTrigger(firstPage, state), Is.False);
            Assert.That(StoryEventDirector.CanTrigger(otherPage, state), Is.False);
            state.SetStoryFlag(Version);
            Assert.That(StoryEventDirector.FindPending(state), Is.SameAs(firstPage));
            Assert.That(StoryEventDirector.CanTrigger(otherPage, state), Is.False);
            StoryEventDirector.Begin(firstPage, state);
            Assert.That(StoryEventDirector.CanTrigger(firstPage, state), Is.False);
        }
    }
}
