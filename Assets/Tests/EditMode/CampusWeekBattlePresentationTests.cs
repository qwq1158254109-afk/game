using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekBattlePresentationTests
    {
        GameSessionState s;
        ChallengeData challenge;
        BattleEngine engine;

        [SetUp]
        public void SetUp()
        {
            s = new GameSessionState();
            Assert.IsTrue(CampusWeekIdentity.Initialize(s, "小满"));
            Assert.IsTrue(CampusWeekIdentity.ChooseBlocks(s, true));
            Assert.IsTrue(CampusWeekIdentity.PackBag(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out string why), why);
            s.playerState.energy = s.playerState.maxEnergy = 5;
        }

        [TearDown]
        public void TearDown()
        {
            engine?.Dispose();
            if (challenge == null) return;
            if (challenge.challengeId == CampusWeekMondayLesson.Id) CampusWeekMondayLesson.Release(challenge);
            else CampusWeekPractice.Release(challenge);
        }

        void Begin(uint seed)
        {
            var prep = BattleCompiler.Prepare(challenge, challenge.loanDeck);
            Assert.IsTrue(prep.Success, string.Join("; ", prep.Errors));
            engine = new BattleEngine(prep.Definition, s.playerState, "paper", "paper-check", new BattleRandom(seed));
        }

        BattleRequest Request(string id = null, string target = null)
        {
            var snap = engine.Snapshot();
            return new BattleRequest(snap.RuntimeSessionId, snap.BattleId, snap.Revision, "play" + snap.Revision, id, target);
        }

        CardInstance Card(string suffix) => engine.Snapshot().InPile(BattlePile.Hand)
            .Single(x => x.DefinitionId == CampusWeekDeck.IdPrefix + suffix);

        BattleSnapshot Play(string suffix)
        {
            var c = Card(suffix);
            var target = c.Definition.Target == CardTargetType.SingleEnemy ? engine.EnemyTargetId :
                c.Definition.Target == CardTargetType.Self ? BattleEngine.SelfTargetId : null;
            var result = engine.TryPlayCard(Request(c.InstanceId, target));
            Assert.IsTrue(result.Accepted);
            return result.State;
        }

        [Test]
        public void SaveResultChangesOnlyItsSurfaceAndRecoveryRequiresAnExplicitChoice()
        {
            // No active component, repository, session, or actual user slots are needed to route a receipt.
            var type = typeof(GameApplicationRuntime);
            const BindingFlags member = BindingFlags.Instance | BindingFlags.NonPublic;
            const BindingFlags shared = BindingFlags.Static | BindingFlags.NonPublic;
            var instance = type.GetField("instance", shared);
            var before = instance.GetValue(null);
            var host = new GameObject("ReceiptFixture", typeof(RectTransform));
            host.SetActive(false);
            try
            {
                var app = host.AddComponent<GameApplicationRuntime>();
                instance.SetValue(null, app);
                var strings = new MenuTextService();
                type.GetProperty("TextService").SetValue(app, strings);
                type.GetProperty("SaveService").SetValue(app, new SaveLoadService(null, null, null, null));
                var map = PrototypeUiKit.NewRect((RectTransform)host.transform, "MapNotice");
                var text = PrototypeUiKit.Label(map, "Text", 0, 0, 1000, 112, "", 34, Color.white, TextAnchor.MiddleCenter);
                type.GetField("toast", member).SetValue(app, text);
                type.GetField("saveFeedbackPanel", member).SetValue(app, map.gameObject);
                void Present(SaveOperationResult result) =>
                    type.GetMethod("PresentAutoSaveResult", member).Invoke(app, new object[] { result });
                bool Queued() => (bool)type.GetField("showSaveAfterBattle", member).GetValue(app);

                Present(new SaveOperationResult(true));
                Assert.IsTrue(map.gameObject.activeSelf);
                var header = PrototypeUiKit.NewRect((RectTransform)host.transform, "Header");
                type.GetMethod("BindBattleNotice", shared).Invoke(null, new object[] { header });
                var status = header.Find("BattleSaveNotice").GetComponent<Text>();
                var link = header.Find("BattleSaveRetry").GetComponent<Button>();
                Assert.IsFalse(map.gameObject.activeSelf);
                Assert.IsFalse(status.raycastTarget);
                Assert.AreEqual("自动存档已完成", status.text);
                Assert.IsFalse(link.gameObject.activeSelf);

                const string code = "SAVE_CAMPUS_AUTOMATIC_OTHER_RUN";
                Present(new SaveOperationResult(false, code));
                Assert.AreEqual(strings.Notice(code), status.text);
                Assert.IsTrue(link.gameObject.activeSelf);
                Assert.IsFalse(Queued());
                link.onClick.Invoke();
                Assert.IsTrue(Queued());
                link.onClick.Invoke();
                Assert.IsFalse(Queued());
                type.GetField("toastUntil", member).SetValue(app, float.Epsilon);
                var update = type.GetMethod("UpdateAutoSaveFeedback", member);
                update.Invoke(app, null);
                Assert.IsTrue(status.gameObject.activeSelf, "An unresolved failure stays on the worksheet.");
                Object.DestroyImmediate(header.gameObject);
                update.Invoke(app, null);
                Assert.IsTrue(map.gameObject.activeSelf);
                Assert.AreEqual(strings.Notice(code), text.text);
            }
            finally
            {
                instance.SetValue(null, before);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BeadsDoNotMoveOnHoverOrRejectedPlaysAndPersistOnTheLastCard()
        {
            challenge = CampusWeekMondayLesson.Create(s);
            Begin(7);
            string math = Card("math_practice").InstanceId;
            Assert.AreEqual(10, engine.GetCardPreview(math).ProgressChange);
            Assert.IsFalse(engine.TryPlayCard(Request(math, "not-the-target")).Accepted);
            var start = new CampusStudyPaper.BeadState(engine.Snapshot());
            Assert.IsFalse(start.Read || start.Paired || start.Steady);
            var read = new CampusStudyPaper.BeadState(Play("read_question"));
            Assert.IsTrue(read.Read);
            StringAssert.Contains("<color=", read.Question);
            Assert.IsFalse(read.Paired);
            Assert.AreEqual(17, Play("math_practice").Progress);
            var last = new CampusStudyPaper.BeadState(engine.Result.Final);
            Assert.IsTrue(last.Paired && last.Read);
            Assert.IsFalse(last.Steady);
            Assert.AreEqual(1, engine.Result.Final.Turn);
        }

        [Test]
        public void ClearingTheHandIsNotPlayingItAndSteadySurvivesTheNextTurn()
        {
            challenge = CampusWeekMondayLesson.Create(s);
            Begin(7);
            var held = new CampusStudyPaper.BeadState(Play("breathe"));
            Assert.IsTrue(held.Steady);
            Assert.AreEqual(5, engine.GetIntentPreview().Hp);
            var after = new CampusStudyPaper.BeadState(engine.TryEndTurn(Request()).State);
            Assert.IsFalse(after.Paired || after.Read);
            Assert.IsTrue(after.Steady);
            Assert.IsTrue(new CampusStudyPaper.BeadState(Play("math_practice")).Paired);
            Assert.AreEqual(17, Play("read_question").Progress);
            Assert.AreEqual(2, engine.Result.Final.Turn);
        }

        [Test]
        public void SplitPageDistinguishesCarryFromTwoActualDraws()
        {
            s.timeActionState.currentDay = 3;
            challenge = CampusWeekPractice.Create(s, CampusWeekDeck.LearningCards(s), true);
            Begin(175);
            StringAssert.Contains("不能补", CampusStudyPaper.PageConsequence(engine.Snapshot()));
            StringAssert.Contains("抽 3 张", CampusStudyPaper.PageConsequence(Play("read_question")));
            var marked = engine.TrySelectPracticeClip(Request(Card("two_steps").InstanceId)).State;
            StringAssert.Contains("再抽 2 张", CampusStudyPaper.PageConsequence(marked));
            var next = engine.TryEndTurn(Request()).State;
            StringAssert.Contains("实际补抽 2 张", CampusStudyPaper.PageMessage(next));
            Assert.AreEqual(0, next.SecondProgress);
            var last = Play("two_steps");
            Assert.AreEqual(7, last.FirstProgress);
            Assert.AreEqual(18, last.SecondProgress);
            Assert.AreEqual(2, last.SolvedQuestions);
        }

        [TestCase(13, "wrong_book", CampusWeekBookShelf.Paired, "多抽 1 张")]
        [TestCase(175, "read_question", CampusWeekBookShelf.Explained, "实际推进 9")]
        public void OnlyResolvedBorrowedCardsHaveAShelfReceipt(int seed, string key, string flag, string effect)
        {
            s.timeActionState.currentDay = 3;
            s.SetStoryFlag(flag);
            challenge = CampusWeekPractice.Create(s, CampusWeekDeck.LearningCards(s), true);
            Begin((uint)seed);
            var cards = challenge.loanDeck.ToDictionary(x => x.cardId);
            var id = Card(key).DefinitionId;
            Assert.IsNotEmpty(CampusStudyPaper.ShelfTag(cards[id]));
            Assert.IsEmpty(CampusStudyPaper.ShelfTag(CampusWeekDeck.Owned(s, id)));
            engine.GetCardPreview(Card(key).InstanceId);
            Assert.IsEmpty(CampusStudyPaper.ShelfReceipt(engine.Snapshot(), cards));
            var done = Play(key);
            StringAssert.Contains(effect, CampusStudyPaper.ShelfReceipt(done, cards));
            Assert.IsEmpty(CampusStudyPaper.ShelfReceipt(done, cards, done.Events.Count));
        }
    }
}
