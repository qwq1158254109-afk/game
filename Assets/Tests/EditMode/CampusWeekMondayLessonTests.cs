using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekMondayLessonTests
    {
        static readonly FieldInfo Runtime = typeof(GameApplicationRuntime)
            .GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);

        [TestCase(CampusWeekMondayLesson.Direct, 20, 1, 17)]
        [TestCase(CampusWeekMondayLesson.Steady, 17, 2, 17)]
        [TestCase(CampusWeekMondayLesson.Partial, 20, 1, 10)]
        public void FirstLessonUsesRealCardsAndOnlySettlesTheAttemptOnce(string path,int pressure,int turns,int points)
        {
            var s = Monday();
            var equipped = CampusWeekDeck.LearningCards(s).Select(c => c.cardId).ToArray();
            var owned = s.deckState.masterDeck.ToArray();
            var host = new GameObject("Monday lesson fixture");
            host.SetActive(false);
            var stage = host.AddComponent<StageController>();
            var controller = host.AddComponent<ChallengeController>();
            var previous = Runtime.GetValue(null);
            var runtime = host.AddComponent<GameApplicationRuntime>();
            var challenge = CampusWeekMondayLesson.Create(s);
            try
            {
                Runtime.SetValue(null,runtime);
                runtime.Lifetime.Begin("monday-lesson");
                stage.SetSessionState(s);

                Assert.That(s.BattleFlow.Start("mon", challenge, null, stage, null, controller,
                    new BattleReturnContext(), 7, out string why, false), Is.True, why);
                var engine = controller.SandboxEngine;
                Assert.That(engine.Snapshot().Hp, Is.EqualTo(5));
                Assert.That(engine.Snapshot().InPile(BattlePile.Hand).Count, Is.EqualTo(3));
                Assert.That(engine.GetIntentPreview().Hp, Is.Zero);

                if(path==CampusWeekMondayLesson.Steady)
                {
                    Play(engine,"breathe");
                    Assert.That(engine.GetIntentPreview().Hp, Is.EqualTo(5));
                    Play(engine,"math_practice");
                    End(engine);
                    Assert.That(engine.Snapshot().InPile(BattlePile.Hand).Count, Is.EqualTo(3));
                    Play(engine,"read_question");
                }
                else
                {
                    Play(engine,"math_practice");
                    if(path==CampusWeekMondayLesson.Direct) Play(engine,"read_question"); else End(engine);
                }

                Assert.That(engine.Result, Is.Not.Null);
                Assert.That(engine.Result.Final.Progress, Is.EqualTo(points));
                Assert.That(engine.Result.Final.Turn, Is.EqualTo(turns));
                s.BattleFlow.ProcessResult();
                Assert.That(s.BattleFlow.Phase, Is.EqualTo(BattleFlowPhase.ResultOpen), s.BattleFlow.Failure);
                Assert.That(s.BattleFlow.Result.Plan.Rewards.Count, Is.EqualTo(2));
                Assert.That(s.BattleFlow.RetrySettlement(), Is.True);
                Assert.That(s.HasStoryFlag(CampusWeekMondayLesson.Done), Is.True);
                foreach (string flag in new[] { CampusWeekMondayLesson.Direct, CampusWeekMondayLesson.Steady, CampusWeekMondayLesson.Partial })
                    Assert.That(s.HasStoryFlag(flag), Is.EqualTo(flag == path));
                Assert.That(s.playerState.pressure, Is.EqualTo(pressure));
                Assert.That(s.playerState.energy, Is.EqualTo(57));
                Assert.That(s.stageState.remainingTime, Is.EqualTo(9));
                Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Afternoon));
                CollectionAssert.AreEqual(owned,s.deckState.masterDeck);
                CollectionAssert.AreEqual(equipped,CampusWeekDeck.LearningCards(s).Select(c => c.cardId));
                Assert.That(CampusWeekMondayLesson.Available(s), Is.False);
                Assert.That(s.HasStoryFlag(CampusWeekV2.QuizSettled), Is.False);
            }
            finally
            {
                s.BattleFlow.CancelSession();
                CampusWeekMondayLesson.Release(challenge);
                Runtime.SetValue(null,previous);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SkippingDoesNotBlockTheAfternoonOrOfferTheLessonOnOldRoutes()
        {
            var s=Monday();
            Assert.That(CampusWeekMondayLesson.Available(s),Is.True);
            Assert.That(CampusWeekV2.TryAdvanceBlock(s,out string why),Is.True,why);
            Assert.That(CampusWeekV2.Moment(s),Is.EqualTo(TimePeriod.Evening));
            Assert.That(CampusWeekMondayLesson.Available(s),Is.False);
            Assert.That(s.HasStoryFlag(CampusWeekMondayLesson.Done),Is.False);
            Assert.That(s.playerState.pressure,Is.EqualTo(20));
            Assert.That(s.playerState.energy,Is.EqualTo(57));

            var old=Monday();
            old.ClearStoryFlag(CampusWeekV2.Version);
            Assert.That(CampusWeekMondayLesson.Available(old),Is.False);
            s.timeActionState.currentDay=3;
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.That(CampusWeekMondayLesson.Available(s),Is.False);
            Assert.That(CampusWeekPractice.Available(s),Is.True);
        }

        static GameSessionState Monday()
        {
            var s=new GameSessionState();
            Assert.That(CampusWeekIdentity.Initialize(s,"小满"),Is.True);
            Assert.That(CampusWeekIdentity.ChooseBlocks(s,true),Is.True);
            Assert.That(CampusWeekIdentity.PackBag(s),Is.True);
            Assert.That(CampusWeekV2.TryAdvanceBlock(s,out string why),Is.True,why);
            Assert.That(CampusWeekV2.Moment(s),Is.EqualTo(TimePeriod.Afternoon));
            return s;
        }

        static void End(BattleEngine e)
        {
            var snap=e.Snapshot();
            var request=new BattleRequest(snap.RuntimeSessionId,snap.BattleId,snap.Revision,"end-"+snap.Revision);
            Assert.That(e.TryEndTurn(request).Accepted,Is.True);
        }

        static void Play(BattleEngine e,string suffix)
        {
            var snap=e.Snapshot();
            var card=snap.InPile(BattlePile.Hand).Single(c=>c.DefinitionId==CampusWeekDeck.IdPrefix+suffix);
            string target=card.Definition.Target==CardTargetType.SingleEnemy ? e.EnemyTargetId :
                card.Definition.Target==CardTargetType.Self ? BattleEngine.SelfTargetId : null;
            var request=new BattleRequest(snap.RuntimeSessionId,snap.BattleId,snap.Revision,"play-"+snap.Revision,card.InstanceId,target);
            Assert.That(e.TryPlayCard(request).Accepted,Is.True);
        }
    }
}
