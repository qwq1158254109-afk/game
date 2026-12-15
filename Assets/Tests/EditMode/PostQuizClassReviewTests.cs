using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class PostQuizClassReviewTests
    {
        private const string Review = "ev_p2_same_numbers_review_plan";
        private const string Class = "Assets/Data/StudentGrowth/New2_0/SchoolMap/SchoolClassStudy.asset";

        [TestCase(false, 0, "card_study_correction_book", 6, BattleEffectKind.LegacyStat, PlayerStatKey.Math, 1)]
        [TestCase(true, 1, "card_social_help_classmate", 4, BattleEffectKind.LegacyStat, PlayerStatKey.Confidence, 2)]
        [TestCase(false, 2, "card_social_borrow_notes", 5, BattleEffectKind.Draw, PlayerStatKey.Chinese, 1)]
        [TestCase(true, 2, "card_social_borrow_notes", 5, BattleEffectKind.Draw, PlayerStatKey.Chinese, 1)]
        [TestCase(false, 3, "", 0, BattleEffectKind.Draw, PlayerStatKey.Chinese, 0)]
        public void CompletedClassOffersExactlyTwoTrainingRoutesOrSkip(bool passed, int pick,
            string cardId, int progress, BattleEffectKind kind, PlayerStatKey stat, int secondary)
        {
            var host = new GameObject("P2 review");
            try
            {
                var stage = host.AddComponent<StageController>();
                var session = new GameSessionState();
                stage.SetSessionState(session);
                var p2 = MvpSampleDataFactory.CreateStoryStageSequence()[1];
                stage.StartStage(p2);
                Assert.That(CardPoolCatalog.TryGetStarterCards(session.deckState.masterDeck), Is.True);
                int startingDeck = session.deckState.masterDeck.Count;
                session.SetStoryFlag("primary_story_two_numbers_v1");
                session.SetStoryFlag("primary_two_numbers_quiz_settled");
                session.SetStoryFlag(passed ? "primary_two_numbers_quiz_passed" : "primary_two_numbers_quiz_partial");
                var review = StoryEventDirector.FindById(Review);
                Assert.That(StoryEventDirector.CanTrigger(review, session), Is.False);
                var activity = AssetDatabase.LoadAssetAtPath<ActivityData>(Class);
                int actions = session.stageState.remainingTime;
                stage.CompleteActivity(activity, null);
                Assert.That(session.stageState.remainingTime, Is.EqualTo(actions-1));
                Assert.That(StoryEventDirector.CanTrigger(review, session), Is.True);
                var choices = StoryEventDirector.GetDialogue(review, session).lines.Last().options;
                Assert.That(choices.Select(c => EventConditionResolver.AreConditionsMet(c.requirements,session)).ToArray(),
                    Is.EqualTo(new[] {!passed, passed, true, true}));
                StoryEventDirector.Begin(review, session);
                var choice = choices[pick];
                Assert.That(choice.nextDialogueId, Is.Null.Or.Empty, "Subdialogues would return to the reward menu.");
                new RewardResolver().ApplyRewards(choice.rewards, session);
                Assert.That(session.deckState.masterDeck.Count, Is.EqualTo(startingDeck+(cardId=="" ? 0 : 1)));
                if (cardId != "")
                {
                    Assert.That(choice.rewards.Single().card.cardId, Is.EqualTo(cardId));
                    Assert.That(choice.rewardReceipt, Does.Contain(choice.rewards.Single().card.displayName));
                    Assert.That(session.deckState.masterDeck.Count(c => c.cardId == cardId), Is.EqualTo(1),
                        "It should not duplicate a default starter card.");
                }
                else Assert.That(choice.rewards, Is.Empty);

                // Runtime catalog, codec, and next boss use real saved cards, not fixture IDs or a loaned deck.
                var codec = new SaveGameCodec(SaveContentResolver.CreateRuntime());
                var reload = codec.Decode(codec.Encode(codec.Capture(session,
                    "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity", 0, null, Vector2.down))).Session;
                StoryEventDirector.RecordActivityCompletion(activity.activityId, reload);
                Assert.That(StoryEventDirector.CanTrigger(review, reload), Is.False);
                var next = reload.stageState.currentStage.bossChallenge;
                Assert.That(next.challengeId, Is.EqualTo("boss_p2_primary_exam"));
                Assert.That(next.loanDeck, Is.Null.Or.Empty);
                var compiled = BattleCompiler.Prepare(next, reload.deckState.masterDeck);
                Assert.That(compiled.Success, Is.True, string.Join("; ", compiled.Errors));
                Assert.That(compiled.Definition.Deck.Count, Is.EqualTo(session.deckState.masterDeck.Count));
                if (cardId == "") return;
                var card = compiled.Definition.Deck.Single(c => c.Id == cardId);
                Assert.That(card.Effects.Any(e => e.Kind == BattleEffectKind.Progress && e.Amount == progress), Is.True);
                Assert.That(card.Effects.Any(e => e.Kind == kind && e.Amount == secondary &&
                    (kind != BattleEffectKind.LegacyStat || e.Stat == stat)), Is.True);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
