using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    // Isolated Friday fixtures: use the real week loadout, class cost, opening bonuses,
    // compiler, seeded shuffle, player commands and settlement. Never load or write a save.
    public sealed class CampusWeekBattleBalanceTests
    {
        const string P = CampusWeekDeck.IdPrefix;
        static readonly FieldInfo RuntimeField = typeof(GameApplicationRuntime)
            .GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        List<StageData> stages;
        GameObject host;
        object oldRuntime;
        GameSessionState session;

        [OneTimeSetUp]
        public void LoadContent() => stages = MvpSampleDataFactory.CreateStoryStageSequence();

        [OneTimeTearDown]
        public void ReleaseContent()
        {
            if (stages == null) return;
            foreach (var stage in stages)
            {
                if (stage.bossChallenge != null) Object.DestroyImmediate(stage.bossChallenge);
                Object.DestroyImmediate(stage);
            }
        }

        [SetUp]
        public void OpenIsolatedRuntime()
        {
            oldRuntime = RuntimeField.GetValue(null);
            host = new GameObject("Isolated campus-week Friday fixture");
            host.SetActive(false);
            var runtime = host.AddComponent<GameApplicationRuntime>();
            RuntimeField.SetValue(null, runtime);
            runtime.Lifetime.Begin("campus-week-balance");
        }

        [TearDown]
        public void RestoreRuntime()
        {
            session?.BattleFlow.CancelSession();
            RuntimeField.SetValue(null, oldRuntime);
            if (host != null) Object.DestroyImmediate(host);
        }

        BattleEngine Start(int seed, bool prepared, int energyBeforeClass, int pressure)
        {
            session?.BattleFlow.CancelSession();
            var s = session = new GameSessionState();
            Assert.That(CampusWeekIdentity.Initialize(s, "小满"), Is.True);
            Assert.That(CampusWeekIdentity.ChooseBlocks(s, true), Is.True);
            Assert.That(CampusWeekIdentity.PackBag(s), Is.True);
            CampusWeekDeck.EnterSchool(s);
            s.stageState.currentStage = stages[0];
            s.timeActionState.currentDay = 5;
            s.timeActionState.currentPeriod = TimePeriod.Morning;
            s.stageState.remainingTime = CampusWeekV2.FreeLeft(s);
            s.playerState.energy = energyBeforeClass;
            s.playerState.pressure = pressure;

            if (prepared)
            {
                // Already completed one desk visit and one teacher visit; here we test
                // their exam consequences, not the map buttons that grant those flags.
                s.SetStoryFlag("primary_two_numbers_desk_tried");
                s.SetStoryFlag("campus_week_v2_teacher");
                CampusWeekDeck.PracticeMath(s);
                Assert.That(CampusWeekDeck.LearnReview(s), Is.True);
                Assert.That(CampusWeekDeck.TrySwap(s, P+"read_question", P+"after_class", out var reason), Is.True, reason);
            }
            var stage = host.GetComponent<StageController>() ?? host.AddComponent<StageController>();
            var controller = host.GetComponent<ChallengeController>() ?? host.AddComponent<ChallengeController>();
            stage.stageSequence = stages;
            stage.challengeController = controller;
            stage.SetSessionState(s);
            var quiz = s.stageState.currentStage.bossChallenge;
            var ok = s.BattleFlow.Start("fri", quiz, null, stage, null, controller, new BattleReturnContext(),
                (uint)seed, out var error, false);
            Assert.That(ok, Is.True, error);
            var engine = controller.SandboxEngine;
            var shot = engine.Snapshot();
            Assert.That(shot.Definition.IsClassroomQuiz, Is.True);
            Assert.That(shot.MaxHp, Is.EqualTo(18));
            Assert.That(shot.Definition.DrawCount, Is.EqualTo(5));
            Assert.That(shot.Energy, Is.EqualTo(3));
            Assert.That(shot.Definition.Target, Is.EqualTo(75));
            Assert.That(shot.Definition.MaxTurns, Is.EqualTo(3));
            Assert.That(s.playerState.energy, Is.EqualTo(energyBeforeClass-8), "Morning class is charged once before the focus snapshot.");
            CollectionAssert.AreEqual(CampusWeekDeck.LearningCards(s).Select(c=>c.cardId),
                shot.Definition.Deck.Select(c=>c.Id));
            Assert.That(shot.InPile(BattlePile.Hand).Count, Is.EqualTo(prepared ? 6 : 5));
            Assert.That(shot.InPile(BattlePile.Draw).Count, Is.EqualTo(prepared ? 0 : 1));
            Assert.That(shot.Definition.Deck.Any(c=>c.Id==P+"after_class"), Is.EqualTo(prepared));
            return engine;
        }

        static void End(BattleEngine e)
        {
            var s=e.Snapshot();
            Assert.That(e.TryEndTurn(new BattleRequest(s.RuntimeSessionId,s.BattleId,s.Revision,"end-"+s.Revision)).Failure,
                Is.EqualTo(BattleFailure.None));
        }

        static void Play(BattleEngine e, CardInstance card)
        {
            var s=e.Snapshot();
            var target=card.Definition.Target==CardTargetType.Self ? BattleEngine.SelfTargetId :
                card.Definition.Target==CardTargetType.SingleEnemy ? e.EnemyTargetId : null;
            var preview=e.GetCardPreview(card.InstanceId);
            var command=e.TryPlayCard(new BattleRequest(s.RuntimeSessionId,s.BattleId,s.Revision,"play-"+s.Revision,card.InstanceId,target));
            Assert.That(command.Failure, Is.EqualTo(BattleFailure.None));
            Assert.That(command.State.Progress-s.Progress, Is.EqualTo(preview.ProgressChange));
        }

        // Only visible hand/intent, no future draws: defend against a lethal intent if possible,
        // otherwise clear distraction with a review, then pick live previewed progress per action.
        static CardInstance Pick(BattleEngine e, BattleSnapshot s)
        {
            var cards=s.InPile(BattlePile.Hand).Where(c=>c.Cost<=s.Energy).ToList();
            if (s.Turn<3 && e.GetIntentPreview().Hp==0)
            {
                var guard=cards.FirstOrDefault(c=>e.GetCardPreview(c.InstanceId).BlockChange>0);
                if (guard!=null) return guard;
            }
            var ranked=cards.Select(c=>new {Card=c, Gain=e.GetCardPreview(c.InstanceId).ProgressChange})
                .Where(x=>x.Gain>0).OrderByDescending(x=>x.Gain/(float)Math.Max(1,x.Card.Cost));
            if (s.Turn==2 && !s.Events.Any(x=>x.Kind=="QuizApproach"))
            {
                var review=ranked.FirstOrDefault(x=>x.Card.Definition.ReviewsExamWork || x.Card.Definition.IgnoresDistraction);
                if (review!=null) return review.Card;
            }
            return ranked.FirstOrDefault()?.Card;
        }

        int Submit(BattleEngine e)
        {
            int steps=0;
            while(e.Result==null && steps++<16)
            {
                var s=e.Snapshot();
                var pick=Pick(e,s);
                if(pick!=null) Play(e,pick); else End(e);
            }
            Assert.That(e.Result, Is.Not.Null);
            Assert.That(e.Result.Outcome, Is.Not.EqualTo(BattleOutcome.Faulted));
            var f=e.Result.Final;
            Assert.That(f.Events.Count(x=>x.Kind=="QuizApproach"),Is.EqualTo(1));
            Assert.That(f.Events.Where(x=>x.Kind=="Draw" && x.Source=="TurnStart").Select(x=>x.After),Is.All.EqualTo(5));
            int lifeEnergy=session.playerState.energy;
            session.BattleFlow.ProcessResult();
            Assert.That(session.BattleFlow.Phase,Is.EqualTo(BattleFlowPhase.ResultOpen),session.BattleFlow.Failure);
            Assert.That(CampusWeekV2.QuizScore(session),Is.EqualTo(f.Progress));
            Assert.That(session.playerState.energy,Is.EqualTo(lifeEnergy),"Focus damage does not consume life energy.");
            Assert.That(session.timeActionState.currentPeriod,Is.EqualTo(TimePeriod.Afternoon));
            return f.Progress;
        }

        [TestCase(1)] [TestCase(2)] [TestCase(7)] [TestCase(19)] [TestCase(37)] [TestCase(91)]
        public void SameSeedBothRoutesReachAPassWithTheRealSixCardLoadout(int seed)
        {
            var baseline=Start(seed,false,48,20); // 48-8=40: starts at focus 15.
            Assert.That(baseline.Snapshot().Hp,Is.EqualTo(15));
            var plain=Submit(baseline);
            var prepared=Start(seed,true,48,20);
            Assert.That(prepared.Snapshot().Hp,Is.EqualTo(15));
            var withPrep=Submit(prepared);
            TestContext.Out.WriteLine($"seed={seed}: 默认组 {plain}/75；一次书桌+答疑换牌 {withPrep}/75；同为专注15。");
            Assert.That(plain,Is.InRange(45,75));
            Assert.That(withPrep,Is.InRange(45,75));
        }

        [TestCase(false,20,18,5)]
        [TestCase(true,20,11,7)]
        [TestCase(true,100,11,0)]
        public void ReceiptExplainsRecordedFirstCardAndOnlyActualPressure(bool hurry,int pressure,int score,int netPressure)
        {
            var e=Start(7,true,78,pressure);
            if(!hurry) Play(e,e.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==P+"after_class"));
            End(e);
            string chosen=hurry ? CampusWeekDeck.MathId : P+"wrong_book";
            Play(e,e.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==chosen));
            while(e.Result==null) End(e);
            session.BattleFlow.ProcessResult();

            string receipt=BattlePresentationText.CampusWeekQuizReceipt(e.Result,session.BattleFlow.Result.Plan);
            StringAssert.Contains($"得分 {score} / 75",receipt);
            StringAssert.Contains("书桌练习让起手多抽 1 张",receipt);
            StringAssert.Contains(hurry?"带了《课后复盘》，本场未打出":"用到了答疑学来的《课后复盘》",receipt);
            StringAssert.Contains(hurry?"先出《数学练习》":"先出《整理错题》",receipt);
            StringAssert.Contains(hurry?"普通学习牌仍受分心影响":"后续普通学习牌恢复原分",receipt);
            if(hurry)
            {
                StringAssert.Contains(pressure==100?"抢答额外得分 +4、压力 +0":"抢答额外得分 +4、压力 +2",receipt);
            }
            StringAssert.Contains(netPressure==0?"生活结算：压力不变":"生活结算：压力 +"+netPressure,receipt);
            StringAssert.Contains("自信不变",receipt);
        }

        [TestCase(59,18,3,2,BattleEndReason.TurnLimit)]
        [TestCase(60,16,2,0,BattleEndReason.HpDepleted)]
        public void BlankSubmissionSeparatesPressureBoundaryFromThirdTurnTimeout(
            int pressure,int initial,int turn,int finalHp,BattleEndReason reason)
        {
            var e=Start(7,false,78,pressure);
            Assert.That(e.Snapshot().Hp,Is.EqualTo(initial));
            End(e);
            Assert.That(e.Snapshot().Hp,Is.EqualTo(initial-6));
            End(e);
            if(turn==3)
            {
                Assert.That(e.Result,Is.Null);
                Assert.That(e.Snapshot().Hp,Is.EqualTo(2));
                End(e);
            }
            Assert.That(e.Result.Reason,Is.EqualTo(reason));
            Assert.That(e.Result.Final.Turn,Is.EqualTo(turn));
            Assert.That(e.Result.Final.Hp,Is.EqualTo(finalHp));
            Assert.That(e.Result.Final.Progress,Is.Zero);
            session.BattleFlow.ProcessResult();
            Assert.That(CampusWeekV2.QuizScore(session),Is.Zero);
            Assert.That(session.playerState.pressure,Is.EqualTo(pressure+5));
            Assert.That(session.playerState.energy,Is.EqualTo(70));
            string receipt=BattlePresentationText.CampusWeekQuizReceipt(e.Result,session.BattleFlow.Result.Plan);
            StringAssert.Contains(turn==3?"完成最后检查，交卷":"专注耗尽，保留已得分",receipt);
            StringAssert.Contains("未触发理题或抢答",receipt);
            StringAssert.Contains("本场没有额外起手或复盘牌",receipt);
            StringAssert.Contains("放学后可到教室黑板复盘",receipt);
            Assert.That(session.BattleFlow.RetrySettlement(),Is.True);
            Assert.That(session.playerState.pressure,Is.EqualTo(pressure+5),"Settlement is idempotent.");
        }
    }
}
