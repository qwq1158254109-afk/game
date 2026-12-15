using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekFridayPlanTests
    {
        static GameSessionState Week(int day)
        {
            var s=new GameSessionState{runId="thursday-journal-test"};
            s.playerState.maxEnergy=100;s.playerState.energy=50;
            s.SetStoryFlag(CampusWeekV2.Version);s.SetStoryFlag(CampusWeekV2.Prologue);
            s.timeActionState.currentDay=day;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            return s;
        }
        static GameSessionState Reload(GameSessionState s) {
            var codec=new SaveGameCodec(SaveContentResolver.CreateRuntime());
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity",0,null,Vector2.down))).Session;
        }
        static TaskBoardEntry Find(GameSessionState s,string id) {
            var entries=new List<TaskBoardEntry>(); CampusWeekFridayPlan.AddEntries(s,entries);
            return entries.Find(e=>e.TaskId==id);
        }
        static bool SettleQuiz(GameSessionState s,int score)
        {
            var settle=typeof(CampusWeekV2).GetMethod("SettleQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(settle, Is.Not.Null);
            return (bool)settle.Invoke(null,new object[]{s,score});
        }
        [Test] public void ChooseAmendEraseIsOptionalAndFree_NotForYesterdayOrAfterTheExam()
        {
            var s=Week(3); Assert.IsNull(Find(s,CampusWeekFridayPlan.Id));
            Assert.False(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Board));
            s.timeActionState.currentDay=4;
            var flags=s.storyFlags.ToArray();var before=CampusWeekV2.FreeLeft(s);
            Assert.That(Find(s,CampusWeekFridayPlan.Id).OptionalNote);
            CollectionAssert.AreEqual(flags,s.storyFlags);
            Assert.True(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Board));
            Assert.False(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Board));
            Assert.True(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Rest));
            Assert.AreEqual(CampusWeekFridayPlan.Choice.Rest,CampusWeekFridayPlan.Written(Reload(s)));
            Assert.True(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.None));
            CollectionAssert.AreEqual(flags,s.storyFlags);
            Assert.AreEqual(before,CampusWeekV2.FreeLeft(s));
            s.timeActionState.currentDay=5;Assert.False(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Rest));
            Assert.IsNull(Find(s,CampusWeekFridayPlan.Id)); Assert.AreEqual("",CampusWeekFridayPlan.Memory(s));
        }
        [TestCase(true,true,"照做了")]
        [TestCase(false,true,"交卷后还是选了回家先歇一会儿")]
        [TestCase(true,false,"交卷后还是选了去黑板复盘")]
        [TestCase(false,false,"照做了")]
        public void RealActionNotIntentionDecidesWeekMemory(bool intendRest,bool actualRest,string expected)
        {
            var s=Week(4);
            Assert.True(CampusWeekFridayPlan.TryWrite(s,intendRest?CampusWeekFridayPlan.Choice.Rest:CampusWeekFridayPlan.Choice.Board));
            s.timeActionState.currentDay=5;s.timeActionState.currentPeriod=TimePeriod.Morning;
            Assert.True(SettleQuiz(s,45));Assert.IsEmpty(CampusWeekFridayPlan.Memory(s));
            if (actualRest) Assert.True(CampusWeekLife.TryApply(s,5,TimePeriod.Afternoon,CampusWeekLifeAction.Rest,out _));
            else Assert.True(CampusWeekV2.TryUseBlock(s,5,TimePeriod.Afternoon,st=>Assert.True(CampusWeekDeck.ClaimAftermath(st,true,"notes")),out _));
            StringAssert.Contains(expected,CampusWeekFridayPlan.Memory(s));
            Assert.That(Find(s,CampusWeekFridayPlan.Id).Status,Is.EqualTo(intendRest==actualRest?TaskBoardStatus.Complete:TaskBoardStatus.Noted));
            Assert.True(CampusWeekV2.TryFinishWeek(s,3,out _));
            StringAssert.Contains(expected,CampusWeekJournal.OptionalMemories(Reload(s)));
        }
        [Test] public void DiscoveriesPageNeverListsUntouchedPlacesOrUnchosenPaths()
        {
            var s=Week(3); Assert.IsNull(Find(s,CampusWeekFridayPlan.DiscoveriesId));
            s.SetStoryFlag(CampusWeekLibraryFoldout.Opened);s.SetStoryFlag(CampusWeekPocketNote.Written);
            Assert.IsNull(Find(s,CampusWeekFridayPlan.DiscoveriesId));
            s.SetStoryFlag(CampusWeekLibraryFoldout.Sketched);s.SetStoryFlag(CampusWeekBookShelf.Paired);
            s.SetStoryFlag(CampusWeekPocketNote.ReadBeforeClass);
            var page=Find(Reload(s),CampusWeekFridayPlan.DiscoveriesId);
            Assert.AreEqual(TaskBoardStatus.Noted,page.Status);Assert.IsTrue(page.OptionalNote);
            CollectionAssert.AreEqual(new[]{"画下了街口的转角","给书封配上册次","在课前读过一句话"},page.Requirements.ConvertAll(x=>x.Display));
        }
        [Test] public void SkippingBlockDoesNotCompletePlannedAction()
        {
            var s=Week(4);Assert.True(CampusWeekFridayPlan.TryWrite(s,CampusWeekFridayPlan.Choice.Board));
            s.timeActionState.currentDay=5;s.timeActionState.currentPeriod=TimePeriod.Morning;
            Assert.True(SettleQuiz(s,44)); Assert.True(CampusWeekV2.TryAdvanceBlock(s,out _));
            StringAssert.Contains("没照着做",CampusWeekFridayPlan.Memory(s));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekDeck.AftermathDone));
            StringAssert.DoesNotContain("歇",CampusWeekJournal.OptionalMemories(s));
            s.ClearStoryFlag(CampusWeekV2.Version); Assert.IsEmpty(CampusWeekFridayPlan.Memory(s));
        }
        [Test] public void PeerPageDoesNotInventInviteOrCallDecliningACompletedErrand()
        {
            var s=Week(1); s.timeActionState.currentPeriod=TimePeriod.Morning;
            Assert.True(CampusWeekSocial.Meet(s,false));Assert.IsNull(Find(s,CampusWeekFridayPlan.PeerId));
            s.timeActionState.currentDay=2;
            Assert.True(CampusWeekSocial.AnswerInvite(s,CampusWeekSocial.InviteChoice.Decline));
            Assert.AreEqual(TaskBoardStatus.Noted,Find(s,CampusWeekFridayPlan.PeerId).Status);
            StringAssert.Contains("没有约定",Find(s,CampusWeekFridayPlan.PeerId).ProgressText);
            var other=Week(1);other.timeActionState.currentPeriod=TimePeriod.Morning;Assert.True(CampusWeekSocial.Meet(other,false));
            other.timeActionState.currentDay=2;Assert.True(CampusWeekSocial.AnswerInvite(other,CampusWeekSocial.InviteChoice.ThursdayInstead));
            other.timeActionState.currentDay=4; other.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.True(CampusWeekSocial.TryKeep(other,out _));
            Assert.AreEqual(TaskBoardStatus.Complete,Find(other,CampusWeekFridayPlan.PeerId).Status);
        }
    }
}
