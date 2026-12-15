using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class CampusWeekPracticeTests
    {
        GameSessionState Wed()
        {
            var s=new GameSessionState();s.SetStoryFlag(CampusWeekV2.Version);s.SetStoryFlag(CampusWeekV2.Prologue);
            CampusWeekDeck.InitializeChildhood(s);CampusWeekDeck.EnterSchool(s);
            s.timeActionState.currentDay=3;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            s.playerState.energy=70;s.playerState.pressure=20;
            return s;
        }
        [Test] public void RealCompilerAcceptsTwoTurnQuietBattleNoLongTermCardEffectsAndNoPersistentSwap()
        {
            var s=Wed();var original=CampusWeekDeck.LearningCards(s).Select(c=>c.cardId).ToArray();
            CampusWeekDeck.LearnReview(s);
            Assert.IsTrue(CampusWeekDeck.TryPreviewSwap(s,CampusWeekDeck.IdPrefix+"class_focus",CampusWeekDeck.IdPrefix+"after_class",out var loan,out _));
            var challenge=CampusWeekPractice.Create(s,loan);
            try
            {
                var battle=BattleCompiler.Prepare(challenge,CampusWeekDeck.DeckForBattle(s,challenge));
                Assert.That(battle.Success,Is.True,string.Join("\n",battle.Errors));
                Assert.AreEqual(2,battle.Definition.MaxTurns);Assert.AreEqual(2,battle.Definition.Energy);
                Assert.AreEqual(3,battle.Definition.DrawCount);Assert.AreEqual(14,battle.Definition.Target);
                Assert.AreEqual(0,battle.Definition.Fallback.Effects.Count);
                Assert.IsTrue(battle.Definition.Deck.SelectMany(c=>c.Effects).All(e=>e.Kind==BattleEffectKind.Progress||e.Kind==BattleEffectKind.Draw));
                CollectionAssert.AreEqual(loan.Select(c=>c.cardId),battle.Definition.Deck.Select(c=>c.Id));
                Assert.That(challenge.loanDeck.Any(c=>ReferenceEquals(c,CampusWeekDeck.Owned(s,c.cardId))),Is.False);
                CollectionAssert.AreEqual(original,CampusWeekDeck.LearningCards(s).Select(c=>c.cardId));
                Assert.IsFalse(s.HasStoryFlag(CampusWeekPractice.Done)); Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(s));
            } finally { CampusWeekPractice.Release(challenge); }
        }
        [TestCase(13,false,70,1)][TestCase(14,true,70,1)][TestCase(14,true,24,4)]
        public void BothScoresConsumeExactlyOneBlockWithoutAdvancingFriday(int progress,bool passed,int startEnergy,int stress)
        {
            var s=Wed();s.playerState.energy=startEnergy;int math=s.playerState.math;
            Assert.IsTrue(CampusWeekPractice.TrySettle(s,progress,out _));
            Assert.That(s.HasStoryFlag(CampusWeekPractice.Done));Assert.AreEqual(passed,s.HasStoryFlag(CampusWeekPractice.Passed));
            Assert.AreEqual(startEnergy-10,s.playerState.energy);Assert.AreEqual(20+stress,s.playerState.pressure);
            Assert.AreEqual(math+(passed?1:0),s.playerState.math);Assert.That(!s.HasStoryFlag(CampusWeekV2.QuizSettled));
            Assert.AreEqual(3,CampusWeekV2.Day(s));Assert.AreEqual(TimePeriod.Evening,CampusWeekV2.Moment(s));
            Assert.IsFalse(CampusWeekPractice.TrySettle(s,14,out _));Assert.AreEqual(startEnergy-10,s.playerState.energy);
        }
        [Test] public void NoPracticeBeforeOrAfterWednesdayOrOnOldSaves()
        {
            var s=Wed();s.timeActionState.currentPeriod=TimePeriod.Morning;Assert.IsFalse(CampusWeekPractice.Available(s));
            s.timeActionState.currentDay=5;Assert.IsFalse(CampusWeekPractice.Available(s));
            s.timeActionState.currentDay=3;s.timeActionState.currentPeriod=TimePeriod.Afternoon;s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.IsFalse(CampusWeekPractice.Available(s));
        }
    }
}
