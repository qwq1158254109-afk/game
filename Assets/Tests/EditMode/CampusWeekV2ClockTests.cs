using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekV2ClockTests
    {
        static GameSessionState Fresh()
        {
            var s=new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            s.playerState.maxEnergy=100;s.playerState.energy=65;s.playerState.pressure=20;
            return s;
        }

        [Test] public void FourOrdinaryDaysHaveTwoIndependentFreeBlocksAndFridayIsNotSkippable()
        {
            var s=Fresh();int budget=9;
            for(int d=1;d<=4;d++)
            {
                Assert.AreEqual(d,CampusWeekV2.Day(s));
                Assert.AreEqual(budget,CampusWeekV2.FreeLeft(s));
                Assert.IsFalse(CampusWeekV2.IsFreeBlock(s));
                Assert.IsFalse(CampusWeekV2.IsExamDue(s));
                var energy=s.playerState.energy;
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
                Assert.AreEqual(energy-8,s.playerState.energy);
                foreach(var phase in new[]{TimePeriod.Afternoon,TimePeriod.Evening})
                {
                    Assert.AreEqual(phase,CampusWeekV2.Moment(s));
                    Assert.IsTrue(CampusWeekV2.TryUseBlock(s,d,phase,null,out _));
                    Assert.IsFalse(CampusWeekV2.TryUseBlock(s,d,phase,_=>Assert.Fail("stale reward paid"),out _));
                    Assert.AreEqual(--budget,CampusWeekV2.FreeLeft(s));
                }
                Assert.IsFalse(CampusWeekV2.IsFreeBlock(s));
                var pressure=s.playerState.pressure;energy=s.playerState.energy;
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
                Assert.AreEqual(Mathf.Min(100,energy+22),s.playerState.energy);
                Assert.AreEqual(Mathf.Max(0,pressure-3),s.playerState.pressure);
            }
            Assert.IsTrue(CampusWeekV2.IsExamDue(s));
            Assert.AreEqual(1,CampusWeekV2.FreeLeft(s));
            Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(s));
        }

        [Test] public void RestoredFridayCanSpendOneAfternoonAndWriteExactlyOneIntention()
        {
            var s=Fresh();s.SetStoryFlag(CampusWeekV2.QuizSettled);s.SetStoryFlag("campus_week_v2_score_42");
            s.timeActionState.currentDay=5;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.AreEqual(42,CampusWeekV2.QuizScore(s));
            Assert.IsFalse(CampusWeekV2.TryFinishWeek(s,0,out _));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.IsTrue(CampusWeekV2.IsRecapDue(s));
            Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.IsFalse(CampusWeekV2.TryFinishWeek(s,-1,out _));
            Assert.IsTrue(CampusWeekV2.TryFinishWeek(s,2,out _));
            Assert.IsTrue(CampusWeekV2.IsComplete(s));
            Assert.AreEqual("再约同桌",CampusWeekV2.Intention(s));
            Assert.IsFalse(CampusWeekV2.TryFinishWeek(s,0,out _));
            Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.AreEqual(5,s.timeActionState.currentDay);
            Assert.AreEqual(0,CampusWeekV2.FreeLeft(s));Assert.IsFalse(s.endingReached);
        }

        [TestCase(44,"尚未达标",5,0)]
        [TestCase(45,"达标",0,0)]
        [TestCase(59,"达标",0,0)]
        [TestCase(60,"优秀",0,2)]
        [TestCase(74,"优秀",0,2)]
        [TestCase(75,"满分",0,3)]
        public void QuizAwardHasRealThresholdsAndNoSecondPay(int score,string grade,int stress,int courage)
        {
            var s=Fresh();s.timeActionState.currentDay=5;
            int energy=s.playerState.energy, pressure=s.playerState.pressure, confidence=s.playerState.confidence;
            Assert.IsTrue(SettleQuiz(s,score));
            Assert.AreEqual(score,CampusWeekV2.QuizScore(s));Assert.AreEqual(grade,CampusWeekV2.GradeLabel(score));
            Assert.AreEqual(energy-8,s.playerState.energy);Assert.AreEqual(pressure+stress,s.playerState.pressure);
            Assert.AreEqual(confidence+courage,s.playerState.confidence);
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(s));Assert.IsTrue(CampusWeekV2.IsFreeBlock(s));
            Assert.IsFalse(SettleQuiz(s,75));Assert.AreEqual(score,CampusWeekV2.QuizScore(s));
        }

        [Test] public void LegacyCannotUseCampusCalendarAndPrologueDoesNotSpendTime()
        {
            var s=new GameSessionState();
            s.SetStoryFlag("primary_demo_four_actions_v1");
            Assert.IsFalse(CampusWeekV2.IsActive(s));Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s,out _));
            s.SetStoryFlag(CampusWeekV2.Version);int energy=s.playerState.energy;
            Assert.IsTrue(CampusWeekV2.IsActive(s));Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.AreEqual(energy,s.playerState.energy);
        }
    private static bool SettleQuiz(GameSessionState state, int score)
        {
            var settle = typeof(CampusWeekV2).GetMethod("SettleQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(settle, Is.Not.Null);
            return (bool)settle.Invoke(null, new object[] { state, score });
        }
    }
}
