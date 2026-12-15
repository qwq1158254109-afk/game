using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class CampusWeekDeckTests
    {
        const string P=CampusWeekDeck.IdPrefix;
        GameSessionState Fresh()
        {
            var s=new GameSessionState(); s.SetStoryFlag("campus_week_v2");
            CampusWeekDeck.InitializeChildhood(s);
            return s;
        }
        GameSessionState Monday()
        {
            var s=Fresh(); CampusWeekDeck.LearnBlocks(s); CampusWeekDeck.LearnBreathing(s);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            CampusWeekDeck.EnterSchool(s); s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            return s;
        }

        [Test] public void ChildhoodStartsEmptyAndCardSourcesAreIdempotent()
        {
            var s=Fresh();
            Assert.IsEmpty(s.deckState.masterDeck);
            Assert.IsTrue(CampusWeekDeck.LearnBlocks(s)); Assert.IsFalse(CampusWeekDeck.LearnBlocks(s));
            Assert.AreEqual(P+"read_question",s.deckState.masterDeck.Single().cardId);
            CampusWeekDeck.InitializeChildhood(s);
            Assert.IsTrue(CampusWeekDeck.LearnBreathing(s)); CampusWeekDeck.EnterSchool(s);
            CampusWeekDeck.EnterSchool(s);
            Assert.AreEqual(6,s.deckState.masterDeck.Select(c=>c.cardId).Distinct().Count());
            Assert.AreEqual(6,CampusWeekDeck.LearningCards(s).Count);
        }

        [Test] public void UniqueByIdEvenForOtherReferencesLegacyStillAllowsCopies()
        {
            var s=Monday(); var actual=CampusWeekDeck.Owned(s,CampusWeekDeck.MathId);
            var sameId=Object.Instantiate(actual);
            try
            {
                var rr=new RewardResolver(); rr.ApplyReward(new RewardData{rewardType=RewardType.AddCard,card=sameId},s);
                Assert.AreEqual(6,s.deckState.masterDeck.Count);
                Assert.IsFalse(CardChoiceService.Commit(s,sameId));
                var old=new GameSessionState();
                Assert.IsTrue(CardChoiceService.Commit(old,actual));
                Assert.IsTrue(CardChoiceService.Commit(old,sameId));
                Assert.AreEqual(2,old.deckState.masterDeck.Count);
            } finally { Object.DestroyImmediate(sameId); }
        }

        [Test] public void KeepsOriginalOnRejectedSwapAndNeverUsesMementos()
        {
            var s=Monday();
            Assert.IsTrue(CampusWeekDeck.AcquireSketch(s));
            Assert.IsTrue(CampusWeekDeck.AcquireSharedSketch(s));
            Assert.IsTrue(CampusWeekDeck.LearnReview(s));
            Assert.IsFalse(CampusWeekDeck.TrySwap(s,P+"breathe",P+"sketch",out _));
            Assert.IsFalse(CampusWeekDeck.TrySwap(s,P+"breathe",P+"read_question",out _));
            Assert.IsFalse(CampusWeekDeck.TryPreviewSwap(s,P+"breathe",P+"notes",out _,out _));
            var before=CampusWeekDeck.LearningCards(s).Select(c=>c.cardId).ToList();
            Assert.IsTrue(CampusWeekDeck.TryPreviewSwap(s,P+"read_question",P+"after_class",out var temp,out _));
            CollectionAssert.AreEqual(before,CampusWeekDeck.LearningCards(s).Select(c=>c.cardId));
            Assert.That(temp.Any(c=>c.cardId==P+"after_class"));
            Assert.IsTrue(CampusWeekDeck.TrySwap(s,P+"read_question",P+"after_class",out _));
            Assert.That(CampusWeekDeck.LearningCards(s).Any(c=>c.cardId==P+"after_class"));
            var quiz=ScriptableObject.CreateInstance<ChallengeData>();
            try {
                quiz.isBoss=true; quiz.challengeId="boss_p1_class_quiz";
                Assert.AreEqual(6,CampusWeekDeck.DeckForBattle(s,quiz).Count);
                Assert.That(CampusWeekDeck.DeckForBattle(s,quiz).All(CampusWeekDeck.Eligible));
                quiz.challengeId="unrelated";
                Assert.AreEqual(s.deckState.masterDeck.Count,CampusWeekDeck.DeckForBattle(s,quiz).Count);
            } finally { Object.DestroyImmediate(quiz); }
        }

        [Test] public void MathFluencyDoesNotChangeOtherRunsOrDuplicateOwnership()
        {
            var s=Monday();var b=Monday();CampusWeekDeck.PracticeMath(s,2);
            Assert.AreEqual(10,CampusWeekDeck.LearningCards(s).Single(c=>c.cardId==CampusWeekDeck.MathId).effects[0].value);
            CampusWeekDeck.PracticeMath(s); CampusWeekDeck.PracticeMath(s);
            Assert.AreEqual(4,CampusWeekDeck.PracticeCount(s));
            Assert.AreEqual(11,CampusWeekDeck.LearningCards(s).Single(c=>c.cardId==CampusWeekDeck.MathId).effects[0].value);
            Assert.AreEqual(10,CampusWeekDeck.LearningCards(b).Single(c=>c.cardId==CampusWeekDeck.MathId).effects[0].value);
            Assert.AreEqual(6,s.deckState.masterDeck.Count);
        }

        [Test] public void AftermathIsOnceOnlyAndIllegalChoiceDoesNotSpendIt()
        {
            var s=Monday();
            Assert.IsFalse(CampusWeekDeck.ClaimAftermath(s,false,"notes"));
            s.SetStoryFlag(CampusWeekV2.QuizSettled);
            Assert.IsFalse(CampusWeekDeck.ClaimAftermath(s,false,"teach"));
            Assert.IsTrue(CampusWeekDeck.ClaimAftermath(s,false,"correct"));
            Assert.IsFalse(CampusWeekDeck.ClaimAftermath(s,false,"notes"));
            Assert.IsFalse(CampusWeekDeck.TrySwap(s,P+"breathe",P+"correct",out var reason)); StringAssert.Contains("两张",reason);
            Assert.AreEqual(7,s.deckState.masterDeck.Count);
        }

        [Test] public void IdLoadoutAndMathFluencyRoundTripThroughInMemoryCodec()
        {
            var s=Monday(); CampusWeekDeck.LearnReview(s); CampusWeekDeck.AcquireSketch(s);
            Assert.IsTrue(CampusWeekDeck.TrySwap(s,P+"read_question",P+"after_class",out _));
            CampusWeekDeck.PracticeMath(s,3);
            var resolve=SaveContentResolver.CreateRuntime(); var codec=new SaveGameCodec(resolve);
            var json=codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/MainMenuScene.unity",0,null,Vector2.down));
            var restored=codec.Decode(json).Session;
            CollectionAssert.AreEqual(s.deckState.masterDeck.Select(c=>c.cardId),restored.deckState.masterDeck.Select(c=>c.cardId));
            CollectionAssert.AreEqual(CampusWeekDeck.LearningCards(s).Select(c=>c.cardId),CampusWeekDeck.LearningCards(restored).Select(c=>c.cardId));
            Assert.AreEqual(3,CampusWeekDeck.PracticeCount(restored));
        }
    }
}
