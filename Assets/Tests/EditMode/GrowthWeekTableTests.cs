using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthWeekTableTests
    {
        static GameSessionState Week(){
            var s=new GameSessionState{runId="week-table-test-loop"};Assert.True(SummerHomeOpening.TryBegin(s,"小满"));
            s.summerChallenge.growthSeason=GrowthRelay.Season;s.summerChallenge.growthAfternoon=new GrowthAfternoonState();GrowthWeekTable.Start(s);
            return s;
        }
        [Test] public void PreviousSnapshotCopiesOnlyOrdinaryPlansAndNeverTheirExecution()
        {
            var s=Week();var t=GrowthWeekTable.Data(s);Assert.False(GrowthWeekTable.CopyPrevious(t,1));
            var x=GrowthWeekTable.Slot(t,1,GrowthWeekTable.Evening,true);x.rows.AddRange(new[]{"homeStudy","free","rest"});x.cursor=2;t.actualHomeStudy=30;
            GrowthWeekTable.Capture(t);t.slots.Clear();Assert.True(GrowthWeekTable.CopyPrevious(t,1));
            x=GrowthWeekTable.Slot(t,1,GrowthWeekTable.Evening);Assert.That(x.rows,Is.EqualTo(new[]{"homeStudy","rest"}));
            Assert.AreEqual(0,x.cursor);Assert.AreEqual(30,t.actualHomeStudy);Assert.False(s.summerChallenge.relayReceived);
        }
        [Test] public void EveningPaysOnlyActualTimeAndHalfwaySaveKeepsCursorAndSameDetails()
        {
            var s=Week();var p=GrowthMeetWeek.Data(s);var t=GrowthWeekTable.Data(s);var x=GrowthWeekTable.Slot(t,1,GrowthWeekTable.Evening,true);x.rows.Add("homeStudy");
            Assert.False(GrowthWeekTable.Run(s,x,"home",out _));p.minute=19*60;
            int energy=s.playerState.energy;Assert.True(GrowthWeekTable.Run(s,x,"home",out _));
            Assert.AreEqual(1170,p.minute);Assert.AreEqual(energy-6,s.playerState.energy);
            var codec=new SaveGameCodec(new SaveContentResolver());s=codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity",0,null,Vector2.down))).Session;
            t=GrowthWeekTable.Data(s);x=GrowthWeekTable.Slot(t,1,GrowthWeekTable.Evening);
            Assert.AreEqual(1,x.cursor);Assert.False(GrowthWeekTable.Run(s,x,"home",out _));Assert.AreEqual(30,t.actualHomeStudy);
        }
        [Test] public void WaitPreviewsMissedRegistrationAndCannotRecreateFormerEventsNextWeek()
        {
            var s=Week();var p=GrowthMeetWeek.Data(s);var t=GrowthWeekTable.Data(s);s.locationState.currentLocationId="location_school";
            p.weekDay=GrowthMeetWeek.Thursday;p.minute=700;
            SummerStory.Interact(s,GrowthMeetWeek.Board);SummerStory.Interact(s,GrowthMeetWeek.Board,GrowthWeekTable.Open);
            SummerStory.Interact(s,GrowthMeetWeek.Board,"gWeeklyFirst");SummerStory.Interact(s,GrowthMeetWeek.Board,"gTableDay4");SummerStory.Interact(s,GrowthMeetWeek.Board,"gTableSlot13");
            var warning=SummerStory.Interact(s,GrowthMeetWeek.Board,"gTableWait13");
            Assert.That(warning.text,Does.Contain("12:00"));Assert.AreEqual(700,p.minute);Assert.That(p.weekRegistration,Is.Null.Or.Empty);
            t.regularCycle=1;p.weekDay=2;
            Assert.That(SummerStory.Interact(s,GrowthMeetWeek.Runway).choices,Does.Not.Contain(GrowthMeetWeek.Jog));
            p.weekDay=5;p.minute=GrowthMeetWeek.RaceStarts;Assert.False(GrowthMeetWeek.LiveRace(s));
        }
        [TestCase(0)] [TestCase(1)] public void ArchivedSundayPreservesOriginalExitIntoWinter(int cycle)
        {
            var s=Week();var p=GrowthMeetWeek.Data(s);var t=GrowthWeekTable.Data(s);s.locationState.currentLocationId="location_home";
            p.weekDay=7;p.closed=true;t.regularCycle=cycle;GrowthWeekTable.Capture(t);
            Assert.That(SummerStory.Interact(s,"rest").choices,Does.Contain(GrowthOrdinary.WinterPreview));
            SummerStory.Interact(s,"rest",GrowthOrdinary.WinterPreview);
            SummerStory.Interact(s,"rest",GrowthOrdinary.WinterConfirm);
            Assert.True(GrowthOrdinary.InWinter(s));
        }
        [Test] public void NoClassroomMorningSlotAndRainStopsOutdoorActivityAndInvitation()
        {
            var s=Week();var p=GrowthMeetWeek.Data(s);var t=GrowthWeekTable.Data(s);p.weekDay=3;p.metRunner=true;t.wednesdayRain=true;
            Assert.False(GrowthWeekTable.ValidSlot(1,0));Assert.True(GrowthWeekTable.ValidSlot(6,0));
            s.locationState.currentLocationId="location_school";
            Assert.That(SummerStory.Interact(s,GrowthSchoolAfternoon.Bell).speaker,Is.EqualTo("雨天通知"));
            Assert.That(SummerStory.Interact(s,GrowthSchoolAfternoon.Track).choices,Does.Not.Contain(GrowthSchoolAfternoon.Train));
            var x=GrowthWeekTable.Slot(t,3,1,true);x.rows.Add("field");Assert.False(GrowthWeekTable.Run(s,x,"campus",out var why));StringAssert.Contains("下雨",why);
            Assert.False(p.privateInviteHeard||p.trained);
        }
    }
}
