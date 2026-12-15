using NUnit.Framework;
namespace StudentGrowth.Tests
{
    public sealed class CampusWeekLibraryFoldoutTests
    {
        static GameSessionState Enter(int day)
        {
            var s=new GameSessionState();
            CampusWeekIdentity.Initialize(s,"陈静");s.SetStoryFlag(CampusWeekV2.Prologue);CampusWeekDeck.EnterSchool(s);
            s.timeActionState.currentDay=day;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            s.playerState.energy=45;s.playerState.pressure=20;return s;
        }
        [TestCase(CampusWeekLibraryFoldout.Reading.Measure)]
        [TestCase(CampusWeekLibraryFoldout.Reading.Sketch)]
        public void FoldoutReadersLeaveDifferentNotesAndCannotFarm(CampusWeekLibraryFoldout.Reading reading)
        {
            var s=Enter(1);int math=s.playerState.math,before=CampusWeekV2.FreeLeft(s);
            Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(s,1,reading,out _));
            CampusWeekLibraryFoldout.Open(s);Assert.AreEqual(before,CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekLibraryFoldout.TryRead(s,1,reading,out string receipt),receipt);
            bool measure=reading==CampusWeekLibraryFoldout.Reading.Measure;
            Assert.AreEqual(37,s.playerState.energy);Assert.AreEqual(before-1,CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(math+(measure?2:0),s.playerState.math);Assert.AreEqual(measure?1:0,CampusWeekDeck.PracticeCount(s));
            Assert.AreEqual(measure?20:17,s.playerState.pressure);Assert.AreEqual(measure?0:2,CampusWeekSocial.DrawingProgress(s));
            StringAssert.Contains(measure?"小箭头":"波纹",CampusWeekLibraryFoldout.Note(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
            StringAssert.Contains(measure?"少走两格":"晾衣绳在水里动",CampusWeekLibraryFoldout.Note(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(s,2,reading,out _));
            Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(s,2,measure?CampusWeekLibraryFoldout.Reading.Sketch:CampusWeekLibraryFoldout.Reading.Measure,out _));
        }
        [Test]
        public void LegacyFridayAndStaleBlockCannotConsumeAnAction()
        {
            var s=Enter(4);CampusWeekLibraryFoldout.Open(s);int before=CampusWeekV2.FreeLeft(s);
            Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(s,3,CampusWeekLibraryFoldout.Reading.Sketch,out _));Assert.AreEqual(before,CampusWeekV2.FreeLeft(s));
            var f=Enter(5);CampusWeekLibraryFoldout.Open(f);Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(f,5,CampusWeekLibraryFoldout.Reading.Sketch,out _));
            var classic=new GameSessionState();CampusWeekLibraryFoldout.Open(classic);Assert.IsFalse(classic.HasStoryFlag(CampusWeekLibraryFoldout.Opened));
            Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(classic,1,CampusWeekLibraryFoldout.Reading.Measure,out _));
        }
    }
}
