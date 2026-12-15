using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class PrimaryQuizPreparationTests
    {
        private const string Version = "primary_story_two_numbers_v1";
        private const string DeskTried = "primary_two_numbers_desk_tried";
        private const string QuizSettled = "primary_two_numbers_quiz_settled";

        [TestCase(false, false, true, 0, 0)] // no preparation
        [TestCase(true, false, true, 1, 0)]  // teacher: permanent card only
        [TestCase(false, true, true, 0, 1)]  // desk: opening choice only
        [TestCase(true, true, true, 1, 1)]   // additive and at most one extra card drawn
        [TestCase(false, true, false, 0, 0)] // legacy save keeps its rules
        public void PreparationChangesOpeningWithoutChangingEnergyOrCreatingADeckCard(
            bool askTeacher, bool tryDesk, bool newStory, int permanentReviewCards, int extraOpeningCards)
        {
            var stages = MvpSampleDataFactory.CreateStoryStageSequence();
            var state = MvpSampleDataFactory.CreateSessionWithStarterDeck();
            state.stageState.currentStage = stages[0];
            state.stageState.remainingTime = 4;
            if (newStory) state.SetStoryFlag(Version);
            if (tryDesk)
            {
                state.SetStoryFlag(DeskTried);
                state.SetStoryFlag(DeskTried);
            }

            if (askTeacher)
            {
                state.locationState.currentLocationId = "location_school";
                var help = StoryEventDirector.FindById("ev_p1_teacher_help");
                StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);
                Assert.That(StoryEventDirector.CanTrigger(help, state), Is.True);
                StoryEventDirector.Begin(help, state);
            }

            var quiz = stages[0].bossChallenge;
            var effect = GetOpening(state, quiz);
            var result = BattleCompiler.Prepare(quiz, state.deckState.masterDeck, effect == null ? null : new[] { effect });
            Assert.That(result.Success, Is.True, string.Join("\n", result.Errors));
            var opening = new BattleEngine(result.Definition, state.playerState, "prep", "quiz", new BattleRandom(77)).Snapshot();
            Assert.That(opening.InPile(BattlePile.Hand).Count, Is.EqualTo(quiz.startingHandSize + extraOpeningCards));
            Assert.That(opening.Energy, Is.EqualTo(quiz.startingEnergy));
            Assert.That(opening.Progress, Is.Zero);
            Assert.That(state.deckState.masterDeck.Count(c => c.cardId == "card_study_after_class_review"), Is.EqualTo(permanentReviewCards));
            if (effect != null)
                Assert.That(opening.Events.Single(e => e.Kind == "Draw" && e.Source == effect.SourceId).After, Is.EqualTo(1));

            Assert.That(GetOpening(state, stages[1].bossChallenge), Is.Null, "No assistance in another challenge.");
            state.SetStoryFlag(QuizSettled);
            Assert.That(GetOpening(state, quiz), Is.Null, "Settled quiz preparation does not apply again.");
            state.ClearStoryFlag(QuizSettled);
            state.stageState.currentStage = stages[1];
            Assert.That(GetOpening(state, quiz), Is.Null, "Flag does not affect the next stage.");
        }

        [Test]
        public void QuizPreparationKeepsTheNormalHandLimit()
        {
            var stages = MvpSampleDataFactory.CreateStoryStageSequence();
            var state = MvpSampleDataFactory.CreateSessionWithStarterDeck();
            state.stageState.currentStage = stages[0];
            state.SetStoryFlag(Version);
            state.SetStoryFlag(DeskTried);
            var quiz = Object.Instantiate(stages[0].bossChallenge);
            try
            {
                quiz.unifiedHandLimit = quiz.startingHandSize;
                var effect = GetOpening(state, quiz);
                Assert.That(effect, Is.Not.Null);
                var result = BattleCompiler.Prepare(quiz, state.deckState.masterDeck, new[] { effect });
                Assert.That(result.Success, Is.True, string.Join("\n", result.Errors));
                var opening = new BattleEngine(result.Definition, state.playerState, "prep", "quiz", new BattleRandom(77)).Snapshot();
                Assert.That(opening.InPile(BattlePile.Hand).Count, Is.EqualTo(quiz.unifiedHandLimit));
                Assert.That(opening.Events.Single(e => e.Kind == "Draw" && e.Source == effect.SourceId).After, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(quiz);
            }
        }

        private static BattleEffect GetOpening(GameSessionState state, ChallengeData challenge)
        {
            var type = typeof(BattleSessionFlow).Assembly.GetType("StudentGrowth.PrimarySameNumbers", true);
            var method = type.GetMethod("GetQuizOpeningEffect", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "A run-scoped quiz opening rule must exist.");
            return (BattleEffect)method.Invoke(null, new object[] { state, challenge });
        }
    }
}