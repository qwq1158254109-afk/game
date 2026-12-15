using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class MathQuizTests
    {
        [TestCase("card_study_math_practice", false, 10)]
        [TestCase("card_study_math_practice", true, 7)]
        [TestCase("card_study_after_class_review", true, 8)]
        public void CardPreviewAndPlayUseTheQuizTraits(string cardId, bool distracted, int expectedProgress)
        {
            var quiz = MvpSampleDataFactory.CreateStoryStageSequence()[0].bossChallenge;
            var card = Resources.Load<CardData>("StudentGrowth/Battle/P2/" + cardId);
            var opening = distracted ? new[] { new BattleEffect(BattleEffectKind.Distraction, 7500) } : null;
            var prepared = BattleCompiler.Prepare(quiz, new[] { card }, opening);
            Assert.That(prepared.Success, Is.True, string.Join("\n", prepared.Errors));

            var engine = new BattleEngine(prepared.Definition, new PlayerState(), "quiz-test", "quiz", new BattleRandom(4));
            var snapshot = engine.Snapshot();
            var held = snapshot.InPile(BattlePile.Hand).Single();
            var request = new BattleRequest(snapshot.RuntimeSessionId, snapshot.BattleId, snapshot.Revision,
                "play", held.InstanceId, engine.EnemyTargetId);

            Assert.That(engine.GetCardPreview(held.InstanceId).ProgressChange, Is.EqualTo(expectedProgress));
            Assert.That(engine.TryPlayCard(request).State.Progress, Is.EqualTo(expectedProgress));
        }

        [TestCase(0, MathExamGrade.Partial, false, 0, 5, 0)]
        [TestCase(44, MathExamGrade.Partial, false, 0, 5, 0)]
        [TestCase(45, MathExamGrade.Good, true, 0, 0, 0)]
        [TestCase(59, MathExamGrade.Good, true, 0, 0, 0)]
        [TestCase(60, MathExamGrade.Excellent, true, 2, 0, 0)]
        [TestCase(74, MathExamGrade.Excellent, true, 2, 0, 0)]
        [TestCase(75, MathExamGrade.Outstanding, true, 3, 0, 50)]
        public void FinishedQuizGradesProgressAndEntersExamPrep(int progress, MathExamGrade grade, bool passed,
            int confidenceGain, int pressureGain, int moneyGain)
        {
            var state = new GameSessionState();
            var stages = MvpSampleDataFactory.CreateStoryStageSequence();
            state.stageState.currentStage = stages[0];
            var quiz = stages[0].bossChallenge;
            var card = ScriptableObject.CreateInstance<CardData>();
            try
            {
                card.cardId = "quiz_test_progress";
                card.effects.Add(new CardEffectData { effectType = CardEffectType.AddChallengeProgress, value = progress });
                var prepared = BattleCompiler.Prepare(quiz, new[] { card });
                Assert.That(prepared.Success, Is.True, string.Join("\n", prepared.Errors));
                var engine = new BattleEngine(prepared.Definition, state.playerState, "quiz-test", "quiz", new BattleRandom(4));
                var snap = engine.Snapshot();
                var held = snap.InPile(BattlePile.Hand).Single();
                engine.TryPlayCard(new BattleRequest(snap.RuntimeSessionId, snap.BattleId, snap.Revision,
                    "play", held.InstanceId, engine.EnemyTargetId));
                for (int turn = 1; turn <= quiz.maxTurns && engine.Result == null; turn++)
                {
                    snap = engine.Snapshot();
                    engine.TryEndTurn(new BattleRequest(snap.RuntimeSessionId, snap.BattleId, snap.Revision, "end-" + turn));
                }

                Assert.That(engine.Result, Is.Not.Null);
                int confidenceBefore = state.playerState.confidence;
                int pressureBefore = state.playerState.pressure;
                int moneyBefore = state.playerState.money;
                var result = state.BattleResults.Begin(quiz);
                typeof(BattleResultRecord).GetProperty(nameof(result.BattleId)).SetValue(result, "quiz");
                typeof(BattleResultRecord).GetField("StageSequence", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(result, stages);
                var baseline = new BattleCheckpoint(state);

                Assert.That(state.BattleResults.CompleteEngine(result, engine.Result, baseline, null), Is.True, result.Failure);
                Assert.That(state.BattleResults.CompleteEngine(result, engine.Result, baseline, null), Is.True);
                Assert.That(result.Plan.ExamGrade, Is.EqualTo(grade));
                Assert.That(result.Success, Is.EqualTo(passed));
                Assert.That(result.FinalProgress, Is.EqualTo(progress));
                Assert.That(state.stageState.currentStage.stageId, Is.EqualTo(MvpSampleDataFactory.PrimaryExamStageId));
                Assert.That(state.playerState.confidence, Is.EqualTo(confidenceBefore + confidenceGain));
                Assert.That(state.playerState.pressure, Is.EqualTo(pressureBefore + pressureGain));
                Assert.That(state.playerState.money, Is.EqualTo(moneyBefore + moneyGain));
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }

        [Test]
        public void FirstTeacherHelpDialogueGrantsOnePermanentReviewCard()
        {
            var state = new GameSessionState();
            state.stageState.currentStage = MvpSampleDataFactory.CreateStoryStageSequence()[0];
            state.stageState.remainingTime = state.stageState.currentStage.timeLimit;
            var scene = Resources.Load<StoryEventData>("StudentGrowth/Story/Events/ev_p1_teacher_help");
            Assert.That(scene, Is.Not.Null);
            Assert.That(StoryEventDirector.CanTrigger(scene, state), Is.False);

            StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);
            Assert.That(StoryEventDirector.CanTrigger(scene, state), Is.True);
            StoryEventDirector.Begin(scene, state);
            StoryEventDirector.RecordActivityCompletion("activity_school_teacher_help", state);

            Assert.That(state.deckState.masterDeck.Count(card => card.cardId == "card_study_after_class_review"), Is.EqualTo(1));
            Assert.That(StoryEventDirector.CanTrigger(scene, state), Is.False);
        }
    }
}
