using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class LibraryReferenceBookTests
    {
        private const string Scene = "Assets/Scenes/StudentGrowth/Maps/LibraryMapScene.unity";
        private const string BookFlag = "library_reference_book_purchased";
        private static DialogueOption Purchase() =>
            Resources.Load<DialogueData>("StudentGrowth/Dialogue/Dialogue_LibraryLibrarian").lines[0].options
                .Single(o => o.nextDialogueId == "dialogue_library_buy");

        [TestCase(0)] [TestCase(1)]
        public void BookGrantsOneMoreTopicCardAndPersistentlyLocksTheOffer(int copiesFromElsewhere)
        {
            var option = Purchase();
            var card = Resources.Load<CardData>("StudentGrowth/Battle/Cards/card_study_topic_summary");
            Assert.That(card, Is.Not.Null);
            var session = new GameSessionState();
            session.playerState.money = 30;
            if (copiesFromElsewhere > 0) session.deckState.AddCardToMasterDeck(card);
            Assert.That(EventConditionResolver.AreConditionsMet(option.requirements, session), Is.True);
            new RewardResolver().ApplyRewards(option.rewards, session);
            Assert.That(session.playerState.money, Is.EqualTo(15));
            Assert.That(session.deckState.masterDeck.Count(c => c == card), Is.EqualTo(copiesFromElsewhere + 1));
            Assert.That(session.HasStoryFlag(BookFlag), Is.True);
            var codec = new SaveGameCodec(SaveContentResolver.CreateRuntime());
            var restored = codec.Decode(codec.Encode(codec.Capture(session, Scene, 0, null, Vector2.down))).Session;
            Assert.That(restored.playerState.money, Is.EqualTo(15));
            Assert.That(restored.deckState.masterDeck.Count(c => c == card), Is.EqualTo(copiesFromElsewhere + 1));
            Assert.That(restored.HasStoryFlag(BookFlag), Is.True);
            Assert.That(EventConditionResolver.AreConditionsMet(option.requirements, restored), Is.False);
        }

        [TestCase(14, false)] [TestCase(15, true)]
        public void PriceThresholdIsFifteen(int money, bool eligible)
        {
            var session = new GameSessionState();
            session.playerState.money = money;
            Assert.That(EventConditionResolver.AreConditionsMet(Purchase().requirements, session), Is.EqualTo(eligible));
        }
    }
}