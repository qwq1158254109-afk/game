using System.Linq;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    public class CampusWeekBookShelfTests
    {
        private static GameSessionState InSchool(int day)
        {
            var s = new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version); s.SetStoryFlag(CampusWeekV2.Prologue);
            CampusWeekDeck.InitializeChildhood(s); CampusWeekDeck.EnterSchool(s);
            s.timeActionState.currentDay = day; s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            s.timeActionState.currentActionPoints = 1;
            return s;
        }

        [TestCase(CampusWeekBookShelf.Method.PairSpines)]
        [TestCase(CampusWeekBookShelf.Method.WriteLabel)]
        public void OptionalFilingChangesOnlyTheMatchingWednesdayLoan(CampusWeekBookShelf.Method method)
        {
            var s = InSchool(2);
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s, 2, method, false, out string hint));
            Assert.IsNotEmpty(hint);
            Assert.IsFalse(CampusWeekBookShelf.Finished(s));
            Assert.AreEqual(TimePeriod.Afternoon, CampusWeekV2.Moment(s));
            Assert.IsTrue(CampusWeekBookShelf.TryFile(s, 2, method, true, out string receipt), receipt);
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(s));
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s, 2, method, true, out _));
            bool pair = method == CampusWeekBookShelf.Method.PairSpines;
            Assert.AreEqual(pair, s.HasStoryFlag(CampusWeekBookShelf.Paired));
            Assert.AreEqual(!pair, s.HasStoryFlag(CampusWeekBookShelf.Explained));
            Assert.False(CampusWeekMethods.KnowsCompare(s), "An old receipt is not an observed pairing.");
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _)); // Tuesday evening -> night
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _)); // wake on Wednesday
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _)); // finish class
            var cards = CampusWeekDeck.LearningCards(s);
            var challenge = CampusWeekPractice.Create(s, cards);
            try
            {
                var ownedRead = CampusWeekDeck.Owned(s, "card_week_read_question");
                var ownedWrong = CampusWeekDeck.Owned(s, "card_week_wrong_book");
                var loanRead = challenge.loanDeck.Single(x=>x.cardId == ownedRead.cardId);
                var loanWrong = challenge.loanDeck.Single(x=>x.cardId == ownedWrong.cardId);
                var battle=BattleCompiler.Prepare(challenge,CampusWeekDeck.DeckForBattle(s,challenge));
                Assert.That(battle.Success,Is.True,string.Join("\n",battle.Errors));
                Assert.That(loanWrong.effects.Where(x=>x.effectType == CardEffectType.DrawCards).Sum(x=>x.value), Is.EqualTo(pair?1:0));
                Assert.That(loanRead.effects.Single(x=>x.effectType == CardEffectType.AddChallengeProgress).value, Is.EqualTo(pair?7:9));
                Assert.AreEqual(7, ownedRead.effects.Single(x=>x.effectType == CardEffectType.AddChallengeProgress).value);
                Assert.IsFalse(ownedWrong.effects.Any(x => x.effectType == CardEffectType.DrawCards));
            }
            finally { CampusWeekPractice.Release(challenge); }
        }

        [Test]
        public void PlacementIsFreeAndCanBeCorrectedButOnlyBothSpinesCommitOnce()
        {
            var s = InSchool(1);
            int before = CampusWeekV2.FreeLeft(s);
            s.SetStoryFlag(CampusWeekMethods.PilotFact);
            var cards = s.deckState.masterDeck.ToArray();
            var flags = s.storyFlags.ToArray();
            var p = CampusWeekBookShelf.BeginPairing(s);
            Assert.False(p.Place(81, true));
            Assert.True(p.Place(17, true));
            Assert.False(p.Seal(out _));
            Assert.True(p.Place(71, false));
            Assert.False(p.Seal(out var hint));
            StringAssert.Contains("71", hint);
            Assert.False(p.Submit(s, false, out _));
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            Assert.True(p.Place(17, false));
            Assert.AreEqual(0, p.Top, "A displaced book stays loose until the player puts it back.");
            Assert.False(p.Full);
            Assert.True(p.Place(71, true));
            Assert.True(p.Seal(out _));
            Assert.False(p.Place(71, false));
            CollectionAssert.AreEqual(flags, s.storyFlags);
            Assert.AreEqual(before, CampusWeekV2.FreeLeft(s));
            var stale = Matched(s);
            Assert.True(p.Submit(s, false, out string result), result);
            StringAssert.Contains("《对照》", result);
            Assert.False(p.Submit(s, false, out _));
            Assert.False(stale.Submit(s, false, out _));
            Assert.Null(CampusWeekBookShelf.BeginPairing(s));
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(s));
            Assert.AreEqual(before - 1, CampusWeekV2.FreeLeft(s));
            Assert.True(CampusWeekMethods.KnowsCompare(s));
            Assert.AreEqual(1, s.storyFlags.Count(f => f == CampusWeekMethods.CompareFact));
            CollectionAssert.AreEqual(cards, s.deckState.masterDeck);
            StringAssert.EndsWith("shelf_matched", CampusWeekMapProps.Sleeve(s));
            var signal = UnityEngine.Resources.Load<UnityEngine.Sprite>(CampusWeekMapProps.Sleeve(s));
            Assert.NotNull(signal);
            Assert.AreEqual(32f, signal.pixelsPerUnit);
            Assert.AreEqual(UnityEngine.FilterMode.Point, signal.texture.filterMode);
            Assert.AreEqual(1, signal.texture.mipmapCount);
            Assert.AreEqual(new UnityEngine.Vector2(26, 28), signal.rect.size);
        }

        static CampusWeekBookShelf.Pairing Matched(GameSessionState s)
        {
            var p = CampusWeekBookShelf.BeginPairing(s);
            Assert.True(p.Place(71, true));
            Assert.True(p.Place(17, false));
            Assert.True(p.Seal(out _));
            return p;
        }

        [Test]
        public void AbandonedStaleOrForeignDraftCannotTeach()
        {
            var a = InSchool(1);
            var b = InSchool(1);
            var flags = a.storyFlags.ToArray();
            var p = Matched(a);
            p.Cancel();
            Assert.False(p.Submit(a, false, out _));
            Assert.False(Matched(a).Submit(b, false, out _));
            Assert.False(CampusWeekMethods.KnowsCompare(b));
            var old = Matched(a);
            a.timeActionState.currentDay = 2;
            Assert.False(old.Submit(a, false, out _));
            CollectionAssert.AreEqual(flags, a.storyFlags);
            Assert.False(CampusWeekBookShelf.Finished(a));
        }

        [Test]
        public void LegacyOrAutomaticFilingNeverCreatesTheMethod()
        {
            var s = InSchool(1);
            s.SetStoryFlag(CampusWeekBookShelf.Paired);
            StringAssert.EndsWith("shelf_paired", CampusWeekMapProps.Sleeve(s));
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            Assert.Null(CampusWeekBookShelf.BeginPairing(s));
            s = InSchool(2);
            s.SetStoryFlag(CampusWeekMethods.CompareFact);
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            Assert.True(CampusWeekBookShelf.TryFile(s, 2, CampusWeekBookShelf.Method.PairSpines, true, out _));
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            s.SetStoryFlag(CampusWeekMethods.CompareFact);
            s.SetStoryFlag(CampusWeekBookShelf.Explained);
            Assert.False(CampusWeekMethods.KnowsCompare(s));
        }

        [Test]
        public void ComparingBothIsNotConsentToMissAnAppointment()
        {
            var s = InSchool(2);
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.SetStoryFlag(CampusWeekSocial.Tuesday);
            var flags = s.storyFlags.ToArray();
            Assert.False(Matched(s).Submit(s, false, out _));
            CollectionAssert.AreEqual(flags, s.storyFlags);
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            Assert.True(Matched(s).Submit(s, true, out string receipt));
            Assert.False(s.HasStoryFlag(CampusWeekMethods.PilotFact), "Filing does not upgrade a legacy week.");
            StringAssert.DoesNotContain("《对照》", receipt);
            StringAssert.Contains("17 号下册", receipt);
            Assert.True(CampusWeekMethods.KnowsCompare(s));
            Assert.True(s.HasStoryFlag(CampusWeekSocial.Missed));
        }
        [Test] public void DoesNotSpendFromOldWrongDayStaleOrCompletedRoutes()
        {
            var s=InSchool(1);
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s,2,CampusWeekBookShelf.Method.WriteLabel,true,out _));
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s,1,CampusWeekBookShelf.Method.WriteLabel,true,out _));
            s=InSchool(4);
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s,4,CampusWeekBookShelf.Method.WriteLabel,true,out _));
            Assert.IsFalse(CampusWeekBookShelf.Finished(s));
        }
    }
}
