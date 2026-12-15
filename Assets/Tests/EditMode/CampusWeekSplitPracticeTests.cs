using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    // Real course cards and compiler. Seed 175: 读完题面 / 一题两步 / 稳住呼吸, then 整理错题 / 课堂专注 / 数学练习.
    public sealed class CampusWeekSplitPracticeTests
    {
        const string Prefix = CampusWeekDeck.IdPrefix;
        GameSessionState s;
        ChallengeData challenge;
        BattleResultRecord record;
        BattleEngine engine;

        [SetUp]
        public void SetUp()
        {
            s = new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            CampusWeekDeck.InitializeChildhood(s);
            CampusWeekDeck.EnterSchool(s);
            s.timeActionState.currentDay = 3;
            s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            s.timeActionState.currentActionPoints = 1;
            s.playerState.energy = 70;
            s.playerState.pressure = 20;
        }

        [TearDown]
        public void TearDown()
        {
            engine?.Dispose();
            CampusWeekPractice.Release(challenge);
        }

        void Start(uint seed = 175, bool split = true, Action<ChallengeData> configure = null)
        {
            challenge = CampusWeekPractice.Create(s, CampusWeekDeck.LearningCards(s), split);
            configure?.Invoke(challenge);
            var prepared = BattleCompiler.Prepare(challenge, CampusWeekDeck.DeckForBattle(s, challenge));
            Assert.IsTrue(prepared.Success, string.Join("; ", prepared.Errors));
            record = s.BattleResults.Begin(challenge);
            engine = new BattleEngine(prepared.Definition, s.playerState, "wed-test", record.BattleId, new BattleRandom(seed));
            Assert.AreEqual(split, engine.Snapshot().Definition.IsSplitPractice);
        }

        CardInstance Hand(string key) => engine.Snapshot().InPile(BattlePile.Hand).Single(c => c.DefinitionId == Prefix + key);
        BattleRequest Request(string id = null, string target = null)
        {
            var state = engine.Snapshot();
            return new BattleRequest(state.RuntimeSessionId, state.BattleId, state.Revision, "action:" + state.Revision, id, target);
        }

        static BattleSnapshot Accepted(BattleActionReceipt r)
        {
            Assert.IsTrue(r.Accepted, r.Failure.ToString());
            Assert.AreEqual(BattleFailure.None, r.Failure);
            Assert.AreEqual(CampusWeekDeck.Size, r.State.Cards.Select(x => x.InstanceId).Distinct().Count());
            Assert.AreEqual(CampusWeekDeck.Size, r.State.Cards.Count);
            return r.State;
        }

        BattleSnapshot Play(string key)
        {
            var card = Hand(key);
            var target = card.Definition.Target == CardTargetType.SingleEnemy ? engine.EnemyTargetId :
                card.Definition.Target == CardTargetType.Self ? BattleEngine.SelfTargetId : null;
            return Accepted(engine.TryPlayCard(Request(card.InstanceId, target)));
        }

        BattleSnapshot End() => Accepted(engine.TryEndTurn(Request()));
        BattleSnapshot Clip(string id) => Accepted(engine.TrySelectPracticeClip(Request(id)));

        [Test]
        public void DocumentedHandCarriesOnePhysicalCardAndOnlyRefillsTwo()
        {
            Start();
            Assert.IsFalse(engine.Snapshot().CanClip);
            var first = Play("read_question");
            Assert.IsTrue(first.CanClip);
            Assert.AreEqual(1, first.Energy);
            Assert.AreEqual(7, first.FirstProgress);
            string id = Hand("two_steps").InstanceId;
            var marked = Clip(id);
            Assert.AreEqual(id, marked.ClippedInstanceId);
            Assert.AreEqual(1, marked.Energy);
            Assert.IsFalse(engine.GetCardPreview(id).Playable);
            var second = End();
            Assert.AreEqual(0, second.Progress);
            Assert.AreEqual(2, second.Energy);
            Assert.AreEqual(7, second.FirstProgress);
            Assert.AreEqual(3, second.InPile(BattlePile.Hand).Count);
            Assert.AreEqual(2, second.Events.Single(e => e.Kind == "Draw" && e.Source == "TurnStart").After);
            Assert.AreEqual(id, Hand("two_steps").InstanceId);
            Assert.IsFalse(second.Events.Any(e => e.Kind == "Move" && e.Source == id && e.After != (int)BattlePile.Hand));
            Assert.AreEqual(18, engine.GetCardPreview(id).ProgressChange);
            Assert.IsFalse(engine.Snapshot().UsedClip, "preview must not spend the retained card");
            var done = Play("two_steps");
            Assert.AreEqual(18, done.SecondProgress);
            Assert.AreEqual(0, done.Energy);
            Assert.IsTrue(done.UsedClip);
            Assert.AreEqual(BattleOutcome.Victory, engine.Result.Outcome);
            Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip), "unsettled battle");
        }

        [Test]
        public void ClipIsReversibleAndZeroApCanStillChooseButStaleAndDuplicateRequestsCannot()
        {
            Start();
            var read = Hand("read_question");
            var breathe = Hand("breathe");
            Assert.IsFalse(engine.TrySelectPracticeClip(Request(read.InstanceId)).Accepted);
            Assert.IsNull(engine.Snapshot().ClippedInstanceId);
            var paid = Play("two_steps");
            Assert.AreEqual(0, paid.Energy);
            Assert.AreEqual(18, paid.FirstProgress);
            Assert.IsNull(engine.Result);
            var select = Request(read.InstanceId);
            var stale = new BattleRequest("wed-test", record.BattleId, paid.Revision, "stale", breathe.InstanceId);
            Accepted(engine.TrySelectPracticeClip(select));
            Assert.AreEqual(BattleFailure.AlreadyHandled, engine.TrySelectPracticeClip(select).Failure);
            Assert.AreEqual(BattleFailure.StaleInput, engine.TrySelectPracticeClip(stale).Failure);
            Assert.AreEqual(BattleFailure.CardNotInHand, engine.TrySelectPracticeClip(Request("card:5")).Failure);
            Assert.AreEqual(breathe.InstanceId, Clip(breathe.InstanceId).ClippedInstanceId);
            Assert.IsNull(Clip(null).ClippedInstanceId);
            var flip = Request();
            var second = Accepted(engine.TryEndTurn(flip));
            Assert.AreEqual(BattleFailure.AlreadyHandled, engine.TryEndTurn(flip).Failure);
            Assert.AreEqual(3, second.Events.Single(e => e.Kind == "Draw" && e.Source == "TurnStart").After);
            Assert.AreEqual(0, second.Progress);
            Assert.IsFalse(engine.TrySelectPracticeClip(Request(Hand("math_practice").InstanceId)).Accepted);
            Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.Done));
            Assert.AreEqual(TimePeriod.Afternoon, CampusWeekV2.Moment(s));
        }

        [TestCase(true, false, 1)]
        [TestCase(false, true, 1)]
        [TestCase(false, false, 0)]
        [TestCase(true, true, 2)]
        public void IndependentQuestionsNeverPoolSurplusAndSettleOnce(bool answerFirst, bool answerSecond, int solved)
        {
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.SetStoryFlag(CampusWeekSocial.Missed);
            s.playerState.energy = 24;
            int math = s.playerState.math;
            Start();
            if (answerFirst) Play("two_steps");
            End();
            Play(answerSecond ? "math_practice" : "class_focus");
            if (engine.Result == null) End();
            var final = engine.Result.Final;
            Assert.AreEqual(answerFirst ? 18 : 0, final.FirstProgress);
            Assert.AreEqual(answerSecond ? 10 : 6, final.SecondProgress);
            Assert.AreEqual(solved, final.SolvedQuestions);
            Assert.AreEqual(solved == 2, engine.Result.Outcome == BattleOutcome.Victory);
            var initial = new BattleCheckpoint(s);
            for (int attempt = 0; attempt < 2; attempt++)
                Assert.IsTrue(s.BattleResults.CompleteEngine(record, engine.Result, initial, null), record.Failure);
            Assert.AreEqual(2, record.TargetProgress);
            Assert.AreEqual(solved, record.FinalProgress);
            Assert.AreEqual(math + (solved == 2 ? 1 : 0), s.playerState.math);
            Assert.AreEqual(14, s.playerState.energy);
            Assert.AreEqual(24, s.playerState.pressure);
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(s));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekPractice.Board));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekV2.QuizSettled));
            Assert.IsTrue(record.Plan.Rewards.Any(x => x.Contains("第一题") && x.Contains("第二题")));
            Assert.IsFalse(CampusWeekPractice.CanEnter(s, challenge), "stale request after settlement");
        }

        [Test]
        public void RollbackAndRetryOnlyCommitGenuineClipMemoryAndCostOnce()
        {
            Start();
            var initial = new BattleCheckpoint(s);
            int math = s.playerState.math;
            Play("read_question"); Clip(Hand("two_steps").InstanceId); End(); Play("two_steps");
            var probe = typeof(BattleResultConsumer).GetField("CommitProbe", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                probe.SetValue(s.BattleResults, (Action<string>)(at => { if (at == "AfterWrite") throw new Exception("rollback"); }));
                Assert.IsFalse(s.BattleResults.CompleteEngine(record, engine.Result, initial, null));
                Assert.IsTrue(initial.Matches(s));
                Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip));
            }
            finally { probe.SetValue(s.BattleResults, null); }
            Assert.IsTrue(s.BattleResults.CompleteEngine(record, engine.Result, initial, null), record.Failure);
            Assert.IsTrue(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip));
            Assert.AreEqual(60, s.playerState.energy);
            Assert.AreEqual(21, s.playerState.pressure);
            Assert.AreEqual(math + 1, s.playerState.math);
        }

        [Test]
        public void UnusedClipDoesNotInventAnAutobiographicalMemory()
        {
            Start();
            Play("read_question"); Clip(Hand("two_steps").InstanceId); End(); Play("wrong_book");
            Assert.IsFalse(engine.Result.Final.UsedClip);
            Assert.IsTrue(s.BattleResults.CompleteEngine(record, engine.Result, new BattleCheckpoint(s), null));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekPractice.Passed));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip));
        }

        [Test]
        public void ShelfDrawAndReshuffleCannotDuplicateTheClippedCardOrEditTheOriginal()
        {
            s.SetStoryFlag(CampusWeekBookShelf.Paired);
            var owned = CampusWeekDeck.Owned(s, Prefix + "wrong_book");
            int ownedEffects = owned.effects.Count;
            Start(13, true, c =>
            {
                var copy = c.loanDeck.Single(x => x.cardId == owned.cardId);
                Assert.That(copy.tags, Does.Contain(CampusWeekPractice.ShelfTag));
                Assert.AreEqual(1, copy.effects.Single(x => x.effectType == CardEffectType.DrawCards).value);
                // Force an oversized draw ON THE LOAN COPY to leave no draw pile at the page break.
                copy.effects.Add(new CardEffectData { effectType = CardEffectType.DrawCards, value = 50 });
                c.unifiedHandLimit = 5;
            });
            var played = Play("wrong_book");
            CollectionAssert.AreEqual(new[] { 1, 2 }, played.Events.Where(e => e.Kind == "Draw" && e.Source == "card:4").Select(e => e.After));
            Assert.AreEqual(0, played.InPile(BattlePile.Draw).Count);
            Assert.AreEqual(5, played.InPile(BattlePile.Hand).Count);
            string id = Hand("two_steps").InstanceId;
            Clip(id);
            var page = End();
            Assert.IsTrue(page.Events.Any(e => e.Reason == "Reshuffle"));
            Assert.AreEqual(1, page.Cards.Count(c => c.InstanceId == id));
            Assert.AreEqual(3, page.InPile(BattlePile.Hand).Count);
            Assert.AreEqual(id, Hand("two_steps").InstanceId);
            Assert.AreEqual(ownedEffects, owned.effects.Count);
            Assert.IsFalse(owned.effects.Any(e => e.effectType == CardEffectType.DrawCards));
            Assert.AreSame(owned, CampusWeekDeck.Owned(s, owned.cardId));
        }

        [Test]
        public void BorrowingRejectsTwoSwapsAndRespectsFluentCopyWithoutChangingEquippedCards()
        {
            CampusWeekDeck.PracticeMath(s, 3);
            CampusWeekDeck.LearnReview(s);
            CampusWeekDeck.Acquire(s, CampusWeekDeck.Find(Prefix + "notes"));
            var baseline = CampusWeekDeck.LearningCards(s);
            Assert.IsTrue(CampusWeekDeck.TryPreviewSwap(s, Prefix + "class_focus", Prefix + "after_class", out var loan, out _));
            challenge = CampusWeekPractice.Create(s, loan, true);
            Assert.AreEqual(11, challenge.loanDeck.Single(c => c.cardId == CampusWeekDeck.MathId).effects.Single().value);
            Assert.AreEqual(10, CampusWeekDeck.Owned(s, CampusWeekDeck.MathId).effects.Single().value);
            var two = loan.Select(c => c.cardId == Prefix + "breathe" ? CampusWeekDeck.Owned(s, Prefix + "notes") : c).ToList();
            Assert.IsTrue(CampusWeekDeck.Validate(s, two.Select(c => c.cardId), out string why), why);
            Assert.Throws<InvalidOperationException>(() => CampusWeekPractice.Create(s, two, true));
            CollectionAssert.AreEqual(baseline.Select(c => c.cardId), CampusWeekDeck.LearningCards(s).Select(c => c.cardId));
        }

        [Test]
        public void DisablingSplitKeepsTheCurrentBookButNewEntriesUseTheQuickRule()
        {
            Assert.IsTrue(CampusWeekPractice.BoardOnly(s), "no meeting on record");
            s.SetStoryFlag(CampusWeekSocial.Met);
            Assert.IsFalse(CampusWeekPractice.BoardOnly(s));
            Start();
            Assert.IsTrue(CampusWeekPractice.CanEnter(s, challenge));
            bool previous = CampusWeekPractice.SplitEnabled;
            ChallengeData fallback = null;
            try
            {
                CampusWeekPractice.SplitEnabled = false;
                Assert.IsFalse(CampusWeekPractice.CanEnter(s, challenge), "old offer cannot start");
                fallback = CampusWeekPractice.Create(s, CampusWeekDeck.LearningCards(s), split: true);
                Assert.IsTrue(CampusWeekPractice.CanEnter(s, fallback));
                var prepared = BattleCompiler.Prepare(fallback, fallback.loanDeck);
                Assert.IsTrue(prepared.Success);
                Assert.IsFalse(prepared.Definition.IsSplitPractice);
                Assert.AreEqual(14, prepared.Definition.Target);
                // Already-open play is immutable; the switch cannot convert 7 + 10 back to a pooled score.
                Play("read_question"); End(); Play("math_practice");
                Assert.IsTrue(s.BattleResults.CompleteEngine(record, engine.Result, new BattleCheckpoint(s), null));
                Assert.AreEqual(2, record.FinalProgress);
                Assert.IsTrue(s.HasStoryFlag(CampusWeekPractice.Peer));
            }
            finally
            {
                CampusWeekPractice.SplitEnabled = previous;
                CampusWeekPractice.Release(fallback);
            }
        }

        [Test]
        public void QuickRouteRetainsOneTurnFinishAndRejectsClip()
        {
            Start(split: false);
            Assert.IsFalse(engine.TrySelectPracticeClip(Request(Hand("read_question").InstanceId)).Accepted);
            Play("two_steps");
            Assert.AreEqual(BattleOutcome.Victory, engine.Result.Outcome);
            Assert.AreEqual(1, engine.Result.Final.Turn);
            Assert.AreEqual(14, engine.Result.Final.Progress);
            Assert.AreEqual(14, engine.Result.Final.Definition.Target);
        }
    }
}
