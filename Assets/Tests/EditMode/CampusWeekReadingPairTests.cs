using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class CampusWeekReadingPairTests
    {
        static GameSessionState SetUpWeek()
        {
            var s=new GameSessionState{runId=System.Guid.NewGuid().ToString("N")};
            s.SetStoryFlag(CampusWeekV2.Version);s.SetStoryFlag(CampusWeekV2.Prologue);
            s.timeActionState.currentDay=1; s.timeActionState.currentPeriod=TimePeriod.Morning;
            Assert.IsTrue(CampusWeekSocial.Meet(s,false));
            CampusWeekDeck.EnterSchool(s);
            s.timeActionState.currentDay=3;
            return s;
        }

        [TestCase(CampusWeekSocial.ReadingRole.SecondVoice)]
        [TestCase(CampusWeekSocial.ReadingRole.DeskSignal)]
        public void RoleSurvivesRealCodecAndUnlocksOnlyItsThursdayAction(CampusWeekSocial.ReadingRole role)
        {
            var s=SetUpWeek();
            int points=s.timeActionState.currentActionPoints;
            Assert.IsTrue(CampusWeekSocial.RehearseReading(s,role));
            Assert.IsFalse(CampusWeekSocial.RehearseReading(s,role));
            Assert.IsFalse(CampusWeekSocial.FinishReading(s,role));
            var codec=new SaveGameCodec(SaveContentResolver.CreateRuntime());
            s=codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/MainMenuScene.unity",0,null,Vector2.down))).Session;
            s.timeActionState.currentDay=4;
            var other=role==CampusWeekSocial.ReadingRole.SecondVoice?CampusWeekSocial.ReadingRole.DeskSignal:CampusWeekSocial.ReadingRole.SecondVoice;
            Assert.IsFalse(CampusWeekSocial.FinishReading(s,other));
            Assert.IsTrue(CampusWeekSocial.FinishReading(s,role));
            Assert.IsFalse(CampusWeekSocial.FinishReading(s,role));
            Assert.IsFalse(CampusWeekSocial.LetPeerReadAlone(s));
            Assert.That(s.timeActionState.currentActionPoints,Is.EqualTo(points));
            Assert.That(CampusWeekSocial.Relationship(s),Is.EqualTo(1));
            StringAssert.Contains(role==CampusWeekSocial.ReadingRole.SecondVoice?"两个人念":"轻敲桌沿",CampusWeekSocial.JournalLine(s));
        }

        [Test] public void CanLeaveTheSpotToThePeerWithoutPretendingThePlayerHelped()
        {
            var s=SetUpWeek();
            Assert.IsTrue(CampusWeekSocial.RehearseReading(s,CampusWeekSocial.ReadingRole.SecondVoice));
            s.timeActionState.currentDay=4;
            Assert.IsTrue(CampusWeekSocial.LetPeerReadAlone(s));
            Assert.IsFalse(CampusWeekSocial.FinishReading(s,CampusWeekSocial.ReadingRole.SecondVoice));
            Assert.IsFalse(CampusWeekSocial.LetPeerReadAlone(s));
            StringAssert.Contains("自己念完",CampusWeekSocial.JournalLine(s));
        }

        [Test] public void MissedWindowIsNotAnAppointmentFailureAndUnvisitedScenesStayUnwritten()
        {
            var s=SetUpWeek();
            Assert.That(CampusWeekSocial.ReadingMemory(s),Is.Empty);
            CampusWeekSocial.RehearseReading(s,CampusWeekSocial.ReadingRole.DeskSignal);
            s.timeActionState.currentDay=4; s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.IsFalse(CampusWeekSocial.CanFinishReading(s));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekSocial.Missed));
            StringAssert.Contains("没一起念",CampusWeekSocial.ReadingMemory(s));
            Assert.IsFalse(s.HasStoryFlag(CampusWeekSocial.ReadSignalled));
            var classic=new GameSessionState();
            Assert.IsFalse(CampusWeekSocial.RehearseReading(classic,CampusWeekSocial.ReadingRole.SecondVoice));
            Assert.That(CampusWeekSocial.ReadingMemory(classic),Is.Empty);
        }

        [Test] public void AStillUnrepairedPromiseBlocksTheOptionalRehearsal()
        {
            var s=SetUpWeek(); s.SetStoryFlag(CampusWeekSocial.Missed);
            Assert.IsFalse(CampusWeekSocial.CanTryReading(s));
            Assert.That(CampusWeekSocial.ReadingMemory(s),Is.Empty);
        }

        [Test] public void AllPlayerFacingBranchesHaveResourceCopy()
        {
            foreach(string id in new[]{"read_offer","read_split","read_tap","read_split_go","read_tap_go","read_split_done","read_tap_done","read_solo"})
                Assert.That(CampusWeekSocial.ReadScene(id).body,Is.Not.Empty,id);
        }
    }
}
