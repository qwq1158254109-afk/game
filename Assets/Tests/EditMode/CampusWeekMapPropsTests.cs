using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekMapPropsTests
    {
        static GameSessionState At(int day)
        {
            var s = new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.timeActionState.currentDay = day;
            s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            s.timeActionState.currentActionPoints = 1;
            return s;
        }

        [TestCase(CampusWeekBookShelf.Method.PairSpines, "shelf_paired")]
        [TestCase(CampusWeekBookShelf.Method.WriteLabel, "shelf_note")]
        public void WaitingAtDesk_IsNotMissedByInspectingRetryingOrBackingOut(CampusWeekBookShelf.Method method, string art)
        {
            var s = At(2);
            s.SetStoryFlag(CampusWeekSocial.Tuesday);
            var flags = s.storyFlags.ToArray();
            int before = CampusWeekV2.FreeLeft(s);
            Assert.AreEqual("这会用掉周二放学。阿禾在左前排等你。", CampusWeekMapProps.AppointmentNotice(s));
            StringAssert.EndsWith("desk_open", CampusWeekMapProps.Notebook(s));
            StringAssert.EndsWith("shelf_mismatch", CampusWeekMapProps.Sleeve(s));
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s, 2, method, false, out _));
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s, 2, method, true, out _), "The solution isn't consent to miss the meeting");
            CollectionAssert.AreEqual(flags, s.storyFlags);
            Assert.AreEqual(before, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekBookShelf.TryFile(s, 2, method, true, out var reply, true), reply);
            Assert.IsTrue(s.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.AreEqual(before - 1, CampusWeekV2.FreeLeft(s));
            Assert.AreEqual("", CampusWeekMapProps.AppointmentNotice(s));
            StringAssert.EndsWith("desk_closed", CampusWeekMapProps.Notebook(s));
            StringAssert.EndsWith(art, CampusWeekMapProps.Sleeve(s));
            Assert.IsFalse(CampusWeekBookShelf.TryFile(s, 2, method, true, out _, true));
            Assert.AreEqual(before - 1, CampusWeekV2.FreeLeft(s));
        }

        [Test]
        public void RescheduledThursdayDoesNotBlockTuesdayFilingOrAuthorizeThursdayReading()
        {
            var s = At(2);
            s.SetStoryFlag(CampusWeekSocial.Thursday);
            Assert.IsEmpty(CampusWeekMapProps.AppointmentNotice(s));
            StringAssert.EndsWith("desk_closed", CampusWeekMapProps.Notebook(s));
            Assert.IsTrue(CampusWeekBookShelf.TryFile(s, 2, CampusWeekBookShelf.Method.PairSpines, true, out _));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekSocial.Missed));
            for (int i = 0; i < 7 && (CampusWeekV2.Day(s) < 4 || CampusWeekV2.Moment(s) != TimePeriod.Afternoon); ++i)
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
            StringAssert.Contains("周四放学", CampusWeekMapProps.AppointmentNotice(s));
            StringAssert.EndsWith("desk_open", CampusWeekMapProps.Notebook(s));
            int before = CampusWeekV2.FreeLeft(s);
            CampusWeekLibraryFoldout.Open(s);
            Assert.IsFalse(CampusWeekLibraryFoldout.TryRead(s, 4, CampusWeekLibraryFoldout.Reading.Sketch, out _));
            Assert.IsNull(CampusWeekMapProps.FoldoutInk(s));
            Assert.AreEqual(before, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekSocial.DueNow(s));
            Assert.IsTrue(CampusWeekLibraryFoldout.TryRead(s, 4, CampusWeekLibraryFoldout.Reading.Sketch, out _, true));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.AreEqual(before - 1, CampusWeekV2.FreeLeft(s));
            StringAssert.EndsWith("route_wave", CampusWeekMapProps.FoldoutInk(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
            StringAssert.EndsWith("route_wave", CampusWeekMapProps.FoldoutInk(s));
            StringAssert.Contains("晾衣绳在水里动", CampusWeekLibraryFoldout.Note(s));
        }

        [Test]
        public void ClassicAndUnchosenRoutesDoNotFabricateMarkers()
        {
            var s = At(3);
            Assert.IsNull(CampusWeekMapProps.Sleeve(s));
            Assert.IsFalse(CampusWeekBookShelf.Finished(s));
            s.SetStoryFlag(CampusWeekLibraryFoldout.Measured);
            StringAssert.EndsWith("route_arrow", CampusWeekMapProps.FoldoutInk(s));
            s.SetStoryFlag(CampusWeekBookShelf.Explained);
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.IsNull(CampusWeekMapProps.Notebook(s));
            Assert.IsNull(CampusWeekMapProps.Sleeve(s));
            Assert.IsNull(CampusWeekMapProps.FoldoutInk(s));
            Assert.IsFalse(CampusWeekMapProps.ShowSlip(s));
        }

        [TestCase(0)]
        [TestCase(44)]
        [TestCase(45)]
        [TestCase(75)]
        public void ReviewPaperAppearsOnlyDuringTheOpenPostQuizBlock(int score)
        {
            var s = At(5);
            Assert.IsFalse(CampusWeekMapProps.ShowSlip(s));
            s.SetStoryFlag(CampusWeekV2.QuizSettled);
            s.SetStoryFlag("campus_week_v2_score_" + score);
            Assert.AreEqual(score, CampusWeekV2.QuizScore(s));
            Assert.IsTrue(CampusWeekMapProps.ShowSlip(s));
            Assert.AreEqual(1, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _), "Walking home without review is valid");
            Assert.IsFalse(CampusWeekMapProps.ShowSlip(s));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekDeck.AftermathDone));
            Assert.IsTrue(CampusWeekV2.IsRecapDue(s));
        }

        [Test]
        public void NativeMapSignalsArePointSampledAndFitTheEventInset()
        {
            foreach (string name in new[] { "shelf_mismatch", "shelf_paired", "shelf_note", "desk_open", "desk_closed",
                "desk_bookmark", "route_arrow", "route_wave", "board_slip" })
            {
                var art = Resources.Load<Sprite>(CampusWeekMapProps.Art + name);
                Assert.NotNull(art, name);
                Assert.AreEqual(32f, art.pixelsPerUnit, name);
                Assert.AreEqual(FilterMode.Point, art.texture.filterMode, name);
                Assert.AreEqual(1, art.texture.mipmapCount, name);
                Assert.LessOrEqual(art.rect.width * 2f, 96f, name);
                Assert.LessOrEqual(art.rect.height * 2f, 56f, name);
            }
        }
    }
}
