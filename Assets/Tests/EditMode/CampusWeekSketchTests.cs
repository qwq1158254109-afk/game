using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekSketchTests
    {
        static GameSessionState Invited(bool thursday=false)
        {
            var s = new GameSessionState { runId = "first-window" };
            s.SetStoryFlag(CampusWeekV2.Version); s.SetStoryFlag(CampusWeekV2.Prologue);
            s.playerState.maxEnergy=100; s.playerState.energy=55; s.playerState.pressure=16;
            s.playerState.money=18;
            Assert.IsTrue(CampusWeekSocial.Meet(s,true));
            s.timeActionState.currentDay=2;
            Assert.IsTrue(CampusWeekSocial.AnswerInvite(s,thursday ?
                CampusWeekSocial.InviteChoice.ThursdayInstead : CampusWeekSocial.InviteChoice.Today));
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            if(thursday)
            {
                Assert.IsNull(CampusWeekSketch.Begin(s));
                s.timeActionState.currentDay=4;
            }
            return s;
        }

        // The same persistent-content resolver used by a real slot, but never touches disk.
        static GameSessionState Reload(GameSessionState s)
        {
            var codec = new SaveGameCodec(SaveContentResolver.CreateRuntime());
            var record = codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity",0,null,Vector2.down);
            return codec.Decode(codec.Encode(record)).Session;
        }

        static void Friday(GameSessionState s)
        {
            s.timeActionState.currentDay=5; s.timeActionState.currentPeriod=TimePeriod.Evening;
            s.SetStoryFlag(CampusWeekV2.QuizSettled); s.SetStoryFlag("campus_week_v2_score_27");
        }

        [Test] public void DraftNeverWritesAndCanEraseStartOverOrClose()
        {
            var s=Invited();
            var untouched=new BattleCheckpoint(s);
            var draft=CampusWeekSketch.Begin(s);
            Assert.IsFalse(draft.Toggle(Part.None));
            Assert.IsFalse(draft.Toggle(Part.Frame|Part.Tree));
            Assert.IsFalse(draft.Toggle((Part)8));
            Assert.IsFalse(draft.TryFinish(s,false,out _));
            Assert.IsTrue(draft.Toggle(Part.Tree));
            Assert.IsFalse(draft.TryFinish(s,false,out _));
            Assert.IsTrue(draft.Toggle(Part.Frame));
            Assert.AreEqual(Part.Chair,draft.Blank);
            Assert.IsFalse(draft.Toggle(Part.Chair));
            Assert.IsTrue(draft.Toggle(Part.Tree));
            Assert.AreEqual(Part.None,draft.Blank);
            Assert.IsTrue(draft.Toggle(Part.Chair));
            Assert.AreEqual(Part.Tree,draft.Blank);
            draft.Cancel();
            Assert.IsFalse(draft.Toggle(Part.Frame));
            Assert.IsFalse(draft.TryFinish(s,true,out _));
            Assert.IsTrue(untouched.Matches(s));
            Assert.AreEqual(Part.None,CampusWeekSketch.Begin(s).Marks);
            Assert.AreEqual(Part.None,CampusWeekSketch.Begin(Reload(s)).Marks);
        }

        [TestCase(Part.Frame,Part.Chair,Part.Tree,"树梢",false)]
        [TestCase(Part.Tree,Part.Chair,Part.Frame,"窗框",true)]
        [TestCase(Part.Tree,Part.Frame,Part.Chair,"椅背",false)]
        public void HandInUsesExactlyOneBlockAndPersistsOneBlank(Part first,Part second,Part blank,string expected,bool thursday)
        {
            var s=Invited(thursday);
            int before=CampusWeekV2.FreeLeft(s);
            var draft=CampusWeekSketch.Begin(s);
            var competing=CampusWeekSketch.Begin(s);
            Assert.IsTrue(draft.Toggle(first));
            Assert.IsTrue(draft.Toggle(second));
            Assert.IsTrue(draft.TryFinish(s,false,out string receipt),receipt);
            Assert.AreEqual(before-1,CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(TimePeriod.Evening,CampusWeekV2.Moment(s));
            Assert.AreEqual(47,s.playerState.energy);
            Assert.AreEqual(13,s.playerState.pressure);
            Assert.AreEqual(18,s.playerState.money);
            Assert.AreEqual(3,CampusWeekSocial.Relationship(s));
            Assert.AreEqual(1,CampusWeekSocial.DrawingCount(s));
            Assert.AreEqual(2,CampusWeekSocial.DrawingProgress(s));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.AreEqual(blank,CampusWeekSketch.Result(s));
            Assert.AreEqual(1,s.storyFlags.Count(f=>f.StartsWith("campus_week_peer_window_blank_")));
            Assert.AreEqual(1,s.deckState.masterDeck.Count(c=>c.cardId=="card_week_shared_sketch"));
            Assert.AreEqual(1,s.deckState.masterDeck.Count(c=>c.cardId=="card_week_sketch"));
            var settled=new BattleCheckpoint(s);
            Assert.IsFalse(draft.TryFinish(s,true,out _));
            Assert.IsFalse(competing.TryFinish(s,true,out _));
            Assert.IsNull(CampusWeekSketch.Begin(s));
            Assert.IsTrue(settled.Matches(s));

            var loaded=Reload(s);
            Assert.AreEqual(blank,CampusWeekSketch.Result(loaded));
            StringAssert.Contains(expected,CampusWeekSocial.JournalLine(loaded));
            Friday(loaded);
            string page=CampusWeekJournal.Page(loaded);
            Assert.Less(page.IndexOf(expected),page.IndexOf("数学小测 27/75"));
            StringAssert.Contains(expected,page);
            StringAssert.Contains("余额 18 元",page);
            Assert.IsTrue(CampusWeekV2.TryFinishWeek(loaded,2,out _));
            var reread=Reload(loaded);
            var snapshot=new BattleCheckpoint(reread);
            Assert.AreEqual(page,CampusWeekJournal.Page(reread));
            Assert.AreEqual(blank,CampusWeekSketch.Result(reread));
            Assert.IsTrue(snapshot.Matches(reread));
        }

        [Test] public void QuickFinishDiscardsTwoMarksAndUsesTheOldTiredDrawingReward()
        {
            var s=Invited(true); s.playerState.energy=23;
            var draft=CampusWeekSketch.Begin(s);
            draft.Toggle(Part.Tree); draft.Toggle(Part.Chair);
            Assert.IsTrue(draft.TryFinish(s,true,out _));
            Assert.AreEqual(15,s.playerState.energy);
            Assert.AreEqual(16,s.playerState.pressure);
            Assert.AreEqual(1,CampusWeekSocial.DrawingProgress(s));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
            Assert.IsFalse(s.storyFlags.Any(f=>f.StartsWith("campus_week_peer_window_blank_")));
            Assert.AreEqual(2,s.deckState.masterDeck.Count);
            Friday(s);
            string text=CampusWeekJournal.Page(Reload(s));
            StringAssert.Contains("周四放学的约定",text);
            StringAssert.Contains("留给你的半张画",text);
            StringAssert.DoesNotContain("树梢",text);
        }

        [Test] public void StaleSessionChangedDayOrSpentBlockCannotClaimTheDrawing()
        {
            var s=Invited();
            var draft=CampusWeekSketch.Begin(s);
            draft.Toggle(Part.Tree); draft.Toggle(Part.Chair);
            var copy=Reload(s);
            var before=new BattleCheckpoint(copy);
            Assert.IsFalse(draft.TryFinish(copy,false,out _));
            Assert.IsTrue(before.Matches(copy));
            s.timeActionState.currentDay=4;
            s.ClearStoryFlag(CampusWeekSocial.Tuesday);s.SetStoryFlag(CampusWeekSocial.Thursday);
            Assert.IsTrue(CampusWeekSocial.DueNow(s));
            var changed=new BattleCheckpoint(s);
            Assert.IsFalse(draft.TryFinish(s,false,out _));
            Assert.IsTrue(changed.Matches(s));

            var late=CampusWeekSketch.Begin(s);
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekSocial.Missed));
            var after=new BattleCheckpoint(s);
            Assert.IsFalse(late.TryFinish(s,true,out _));
            Assert.IsTrue(after.Matches(s));
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
        }

        [Test] public void FailedAwardRollsBackBothCardsClockAndArtwork()
        {
            var s=Invited();
            var draft=CampusWeekSketch.Begin(s);
            draft.Toggle(Part.Frame); draft.Toggle(Part.Tree);
            s.deckState=null; // force the existing atomic settlement's interrupted-reward path
            var before=new BattleCheckpoint(s);
            Assert.IsFalse(draft.TryFinish(s,false,out _));
            Assert.IsTrue(before.Matches(s));
            Assert.IsTrue(CampusWeekSocial.DueNow(s));
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
        }

        [Test] public void KeptOnlyUnknownOrConflictingOldDataNeverAssignsAPersonalBlank()
        {
            var s=new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version); s.SetStoryFlag(CampusWeekV2.Prologue);
            s.SetStoryFlag(CampusWeekSocial.Kept);
            Friday(s);
            StringAssert.Contains("留给你的半张画",CampusWeekJournal.Page(s));
            s.SetStoryFlag("campus_week_peer_window_blank_unknown");
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
            s.ClearStoryFlag("campus_week_peer_window_blank_unknown");
            s.SetStoryFlag("campus_week_peer_window_blank_tree");
            s.SetStoryFlag("campus_week_peer_window_blank_frame");
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
            s.ClearStoryFlag("campus_week_peer_window_blank_frame");
            s.ClearStoryFlag(CampusWeekSocial.Kept);
            Assert.AreEqual(Part.None,CampusWeekSketch.Result(s));
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.IsEmpty(CampusWeekJournal.Page(s));
            Assert.IsNull(CampusWeekSketch.Begin(s));
        }

        [Test] public void NoActionOrNoPromiseDoesNotStartAPanelAndJournalDoesNotAssumeProgress()
        {
            var s=Invited(); s.timeActionState.currentActionPoints=0;
            Assert.IsNull(CampusWeekSketch.Begin(s));
            s.timeActionState.currentActionPoints=1;
            s.ClearStoryFlag(CampusWeekSocial.Tuesday);
            s.SetStoryFlag(CampusWeekSocial.Declined);
            Assert.IsNull(CampusWeekSketch.Begin(s));
            Friday(s);
            string text=CampusWeekJournal.Page(s);
            StringAssert.Contains("这次没有约画画",text);
            StringAssert.DoesNotContain("留给你的半张画",text);
            StringAssert.DoesNotContain("第二题",text);
            s.SetStoryFlag(CampusWeekPractice.SolvedWithClip);
            StringAssert.Contains("第二题",CampusWeekJournal.Page(s));
        }
    }
}
