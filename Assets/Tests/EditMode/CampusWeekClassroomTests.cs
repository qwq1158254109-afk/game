using NUnit.Framework;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekClassroomTests
    {
        static GameSessionState FirstMorning()
        {
            var s = new GameSessionState { runId = "school-window" };
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            s.timeActionState.currentDay = 1;
            s.timeActionState.currentPeriod = TimePeriod.Morning;
            s.timeActionState.currentActionPoints = 1;
            return s;
        }

        [Test]
        public void SeeingBooksDoesNotWriteAnythingAndSkippingClassmateDoesNotInventAnInvite()
        {
            Assert.False(CampusWeekSocial.CanHelpAtDesk(null));
            Assert.False(CampusWeekSocial.CanInviteAtDesk(null));
            var s = FirstMorning();
            var flags = s.storyFlags.ToArray();
            Assert.True(CampusWeekSocial.CanHelpAtDesk(s));
            Assert.False(CampusWeekSocial.CanInviteAtDesk(s));
            CollectionAssert.AreEqual(flags,s.storyFlags);
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.False(CampusWeekSocial.CanHelpAtDesk(s));
            s.timeActionState.currentDay=2;
            s.timeActionState.currentPeriod=TimePeriod.Morning;
            Assert.False(CampusWeekSocial.CanInviteAtDesk(s));
            Assert.False(CampusWeekSocial.AnswerInvite(s,CampusWeekSocial.InviteChoice.Today));
            Assert.AreEqual(Part.None,CampusWeekWindowDesk.SubmittedMarks(s));
            CollectionAssert.AreEqual(flags,s.storyFlags);
        }

        [TestCase(false,CampusWeekSocial.InviteChoice.Today)]
        [TestCase(true,CampusWeekSocial.InviteChoice.Today)]
        [TestCase(false,CampusWeekSocial.InviteChoice.ThursdayInstead)]
        [TestCase(true,CampusWeekSocial.InviteChoice.Decline)]
        public void TwoWaysToMeetThenOnlyOneAnswer(bool helped,CampusWeekSocial.InviteChoice answer)
        {
            var s=FirstMorning();
            Assert.True(CampusWeekSocial.Meet(s,helped));
            Assert.False(CampusWeekSocial.Meet(s,!helped));
            Assert.AreEqual(helped,s.HasStoryFlag(CampusWeekSocial.Accompanied));
            Assert.False(CampusWeekSocial.CanHelpAtDesk(s));
            s.timeActionState.currentDay=2;
            Assert.True(CampusWeekSocial.CanInviteAtDesk(s));
            StringAssert.EndsWith("desk_open",CampusWeekMapProps.Notebook(s));
            Assert.True(CampusWeekSocial.AnswerInvite(s,answer));
            Assert.False(CampusWeekSocial.CanInviteAtDesk(s));
            Assert.False(CampusWeekSocial.AnswerInvite(s,CampusWeekSocial.InviteChoice.Decline));
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.AreEqual(answer==CampusWeekSocial.InviteChoice.Today,CampusWeekSocial.DueNow(s));
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            Assert.False(CampusWeekSocial.DueNow(s));
            Assert.AreEqual(Part.None,CampusWeekWindowDesk.SubmittedMarks(s));
            s.timeActionState.currentDay=4;
            Assert.AreEqual(answer==CampusWeekSocial.InviteChoice.ThursdayInstead,CampusWeekSocial.DueNow(s));
        }

        [TestCase(CampusWeekV2.CompleteFlag)]
        [TestCase(CampusWeekSocial.Kept)]
        [TestCase(CampusWeekSocial.Missed)]
        public void AClosedOrMissedAppointmentCannotReopenAsAnInvitation(string flag)
        {
            var s=FirstMorning();
            CampusWeekSocial.Meet(s,true);
            s.timeActionState.currentDay=2;
            s.SetStoryFlag(flag);
            Assert.False(CampusWeekSocial.CanInviteAtDesk(s));
            Assert.AreEqual(Part.None,CampusWeekWindowDesk.SubmittedMarks(s));
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.False(CampusWeekSocial.CanInviteAtDesk(s));
            Assert.IsNull(CampusWeekMapProps.Notebook(s));
        }
    }
}
