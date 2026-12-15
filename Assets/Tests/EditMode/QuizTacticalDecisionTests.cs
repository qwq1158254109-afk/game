using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class QuizTacticalDecisionTests
    {
        private const string Math = "card_study_math_practice", Review = "card_study_wrong_book";
        private const string Approach = "QuizApproach";
        private static BattleEngine Make(int seed, bool allCards, bool realQuiz = true)
        {
            var quiz = MvpSampleDataFactory.CreateStoryStageSequence()[0].bossChallenge;
            if (!realQuiz) quiz.challengeId = "not_classroom_quiz";
            var deck = new List<CardData>();
            Assert.That(CardPoolCatalog.TryGetStarterCards(deck), Is.True);
            if (!allCards) deck.RemoveAll(c => c.cardId != Math && c.cardId != Review);
            var spec = BattleCompiler.Prepare(quiz, deck);
            Assert.That(spec.Success, Is.True, string.Join(";", spec.Errors));
            return new BattleEngine(spec.Definition, new PlayerState(), "tactics", "real-quiz", new BattleRandom((uint)seed));
        }
        private static List<CardInstance> Hand(BattleEngine e) => e.Snapshot().InPile(BattlePile.Hand).ToList();
        private static void End(BattleEngine e)
        {
            var s=e.Snapshot();
            Assert.That(e.TryEndTurn(new BattleRequest(s.RuntimeSessionId,s.BattleId,s.Revision,"end"+s.Revision)).Failure, Is.EqualTo(BattleFailure.None));
        }
        private static BattleSnapshot Play(BattleEngine e, CardInstance c)
        {
            var s=e.Snapshot(); var before=e.GetCardPreview(c.InstanceId);
            string target=c.Definition.Target==CardTargetType.SingleEnemy?e.EnemyTargetId:c.Definition.Target==CardTargetType.Self?BattleEngine.SelfTargetId:null;
            var receipt=e.TryPlayCard(new BattleRequest(s.RuntimeSessionId,s.BattleId,s.Revision,"play"+s.Revision,c.InstanceId,target));
            Assert.That(receipt.Failure, Is.EqualTo(BattleFailure.None)); Assert.That(receipt.State.Progress-s.Progress, Is.EqualTo(before.ProgressChange));
            return receipt.State;
        }
        private static int Pressure(BattleEngine e) => e.Snapshot().LegacyStats[PlayerStatKey.Pressure];
        [TestCase(true,18,22)]
        [TestCase(false,17,20)]
        public void ReversingTheSameTwoCardsTradesOnePointForPressure(bool hurry,int points,int pressure)
        {
            var e=Make(7,false); End(e); var hand=Hand(e);
            var first=hand.Single(c=>c.DefinitionId==(hurry?Math:Review));
            var second=hand.Single(c=>c!=first);
            int originalRevision=e.Snapshot().Revision;
            var forecast=e.GetCardPreview(first.InstanceId);
            Assert.That(e.GetCardPreview(first.InstanceId).Summary,Is.EqualTo(forecast.Summary));
            Assert.That(e.Snapshot().Revision,Is.EqualTo(originalRevision));
            StringAssert.Contains(hurry?"抢答":"理清题意",forecast.Summary);
            Play(e,first); Play(e,second);
            Assert.That(e.Snapshot().Progress,Is.EqualTo(points));
            Assert.That(Pressure(e),Is.EqualTo(pressure));
            Assert.That(e.Snapshot().Events.Count(x=>x.Kind==Approach),Is.EqualTo(1));
            Assert.That(e.Snapshot().Statuses.Any(x=>x.Kind==BattleStatusKind.Distraction),Is.EqualTo(hurry));
            End(e);
            var third=Hand(e).First(c=>c.DefinitionId==Math);
            Assert.That(e.GetCardPreview(third.InstanceId).ProgressChange,Is.EqualTo(10));
            Play(e,third);Assert.That(Pressure(e),Is.EqualTo(pressure));
        }
        [TestCase(true,27)][TestCase(false,25)]
        public void APartialExamCarriesTheChoiceAndFailurePressureOnceIntoTheFollowingStage(bool hurry,int expectedPressure)
        {
            var state=new GameSessionState();var stages=MvpSampleDataFactory.CreateStoryStageSequence();
            state.stageState.currentStage=stages[0];
            var e=Make(7,false);End(e);
            var hand=Hand(e);
            Play(e,hand.Single(c=>c.DefinitionId==(hurry?Math:Review)));
            Play(e,hand.Single(c=>c.DefinitionId==(hurry?Review:Math)));
            while(e.Result==null)End(e);
            var result=state.BattleResults.Begin(stages[0].bossChallenge);
            typeof(BattleResultRecord).GetProperty(nameof(result.BattleId)).SetValue(result,e.Result.Final.BattleId);
            typeof(BattleResultRecord).GetField("StageSequence",System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic).SetValue(result,stages);
            var baseline=new BattleCheckpoint(state);
            for(int attempt=0;attempt<2;attempt++)
            {
                Assert.That(state.BattleResults.CompleteEngine(result,e.Result,baseline,null),Is.True,result.Failure);
                Assert.That(result.Plan.ExamGrade,Is.EqualTo(MathExamGrade.Partial));
                Assert.That(state.playerState.pressure,Is.EqualTo(expectedPressure));
                Assert.That(result.Plan.Rewards.Count(x=>x.Contains(hurry?"抢答":"理清题意")),Is.EqualTo(1));
                Assert.That(state.stageState.currentStage.stageId,Is.EqualTo(MvpSampleDataFactory.PrimaryExamStageId));
            }
        }

        [Test]
        public void EquivalentNonClassroomChallengeRetainsUnmodifiedRules()
        {
            var e=Make(7,false,false); End(e);
            foreach(var c in Hand(e))Play(e,c);
            Assert.That(e.Snapshot().Progress,Is.EqualTo(14));
            Assert.That(Pressure(e),Is.EqualTo(20));
            Assert.That(e.Snapshot().Events.Any(v=>v.Kind==Approach),Is.False);
        }
        [TestCase(1)][TestCase(2)][TestCase(7)][TestCase(19)][TestCase(37)][TestCase(91)]
        public void BothEverydayStarterPlansCanPassWithoutPreparatoryRewards(int seed)
        {
            var scores=new List<int>();
            foreach(bool hurry in new[]{true,false})
            {
                var e=Make(seed,true); int openingGain=-1, openingPressure=-1, roundTwoScore=-1;
                for(int turn=1;turn<=3 && e.Result==null;turn++)
                {
                    for(int play=0;play<3 && e.Result==null;play++)
                    {
                        var held=Hand(e).Where(c=>c.Cost<=e.Snapshot().Energy).ToList();
                        CardInstance pick=null;
                        if(turn==2 && play==0)
                        {
                            // Recognise the player's named cards, not a privileged engine route flag.
                            pick=hurry?held.Where(c=>c.DefinitionId!=Review && c.Definition.IsStudy)
                                .OrderByDescending(c=>e.GetCardPreview(c.InstanceId).ProgressChange).FirstOrDefault():
                                held.FirstOrDefault(c=>c.DefinitionId==Review)??held.FirstOrDefault(c=>c.Definition.Effects.Any(f=>f.Kind==BattleEffectKind.Block));
                            Assert.That(pick,Is.Not.Null);
                        }
                        else pick=held.Where(c=>e.GetCardPreview(c.InstanceId).ProgressChange>0)
                            .OrderByDescending(c=>e.GetCardPreview(c.InstanceId).ProgressChange/(float)System.Math.Max(1,c.Cost))
                            .ThenBy(c=>c.DefinitionId).FirstOrDefault();
                        if(pick==null)break;
                        int prev=e.Snapshot().Progress;
                        Play(e,pick);
                        if(turn==2 && play==0){openingGain=e.Snapshot().Progress-prev;openingPressure=Pressure(e);}
                    }
                    if(turn==2)roundTwoScore=e.Snapshot().Progress;
                    if(e.Result==null)End(e);
                }
                var final=e.Snapshot();
                Assert.That(e.Result,Is.Not.Null);
                Assert.That(final.Progress,Is.GreaterThanOrEqualTo(45));
                Assert.That(final.Turn,Is.EqualTo(3),"默认牌的两种打法都应真正进入最后检查，而非两轮自动满分");
                scores.Add(final.Progress);
                Assert.That(final.Events.Count(x=>x.Kind==Approach),Is.EqualTo(1));
                Assert.That(hurry?openingPressure==22:openingPressure<=20,Is.True);
                TestContext.Out.WriteLine($"seed={seed} {(hurry?"抢答":"稳答")}：第2轮首牌 +{openingGain}，压力 {openingPressure}，本轮结束 {roundTwoScore}/{final.Definition.Target}，交卷 {final.Progress}/{final.Definition.Target}（第{final.Turn}轮）");
            }
            // Two fixed deals catch either route becoming strictly dominant.
            if(seed==2)Assert.That(scores[0],Is.GreaterThan(scores[1]));
            if(seed==7)Assert.That(scores[1],Is.GreaterThan(scores[0]));
        }

        [TestCase(1)][TestCase(2)][TestCase(7)][TestCase(19)][TestCase(37)][TestCase(91)]
        public void FirstAffordableStarterCardsCanPassWithoutForeknowledge(int seed)
        {
            var e=Make(seed,true);
            while(e.Result==null)
            {
                var s=e.Snapshot();
                var card=Hand(e).FirstOrDefault(c=>c.Cost<=s.Energy);
                if(card==null) End(e);
                else Play(e,card);
            }
            Assert.That(e.Result.Final.Progress,Is.GreaterThanOrEqualTo(45));
            TestContext.Out.WriteLine($"seed={seed} 不预判，按摸牌顺序出：{e.Result.Final.Progress}/{e.Result.Final.Definition.Target}");
        }
    }
}
