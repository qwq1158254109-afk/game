using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthWeekAutoTests
    {
        const string HomeStudy="Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";

        static GameSessionState Fixture()
        {
            var s=new GameSessionState{runId="week-auto-test"};
            Assert.True(SummerHomeOpening.TryBegin(s,"小满"));
            s.summerChallenge.growthSeason=GrowthRelay.Season;
            s.summerChallenge.growthAfternoon=new GrowthAfternoonState();
            s.locationState.currentLocationId="location_home";
            return s;
        }

        [Test] public void DraftCanBeEditedBeforeStartAndRoundTripsWithoutClockOrRewardChanges()
        {
            var s=Fixture();
            SummerStory.Interact(s,"desk");SummerStory.Interact(s,"desk",GrowthWeekTable.MondayPreview);
            var beat=SummerStory.Interact(s,"desk",GrowthWeekRunner.Draft);
            Assert.That(beat.speaker,Is.EqualTo("七天草稿"));
            string at=GrowthWeekTable.Key("gTableSlot",7,0);
            foreach(string choice in new[]{"gWeeklyLast","gTableDay7",at,GrowthWeekTable.Key("gTableAdd",7,0),GrowthWeekTable.Key("gRowhomeStudy",7,0)})
            {
                CollectionAssert.Contains(beat.choices,choice);
                beat=SummerStory.Interact(s,"desk",choice);
            }
            var c=new SaveGameCodec(new SaveContentResolver());
            int charge=s.playerState.energy;
            s=c.Decode(c.Encode(c.Capture(s,HomeStudy,0,null,Vector2.down))).Session;
            Assert.IsTrue(GrowthWeekRunner.InDraft(s));
            Assert.AreEqual(0,GrowthMeetWeek.Day(s));
            Assert.AreEqual(charge,s.playerState.energy);
            Assert.AreEqual("homeStudy",GrowthWeekTable.Slot(GrowthWeekTable.Data(s),7,0).rows[0]);
            GrowthWeekTable.Start(s);
            Assert.AreEqual("homeStudy",GrowthWeekTable.Slot(GrowthWeekTable.Data(s),7,0).rows[0]);
            Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge));
        }

        [Test] public void SaveReloadKeepsCursorAndDoesNotAutostartOrSettleAgain()
        {
            var s=Fixture();
            GrowthWeekTable.Start(s);
            var t=GrowthWeekTable.Data(s);
            var x=GrowthWeekTable.Slot(t,1,1,true);
            x.rows.Add("homeStudy");x.rows.Add("read");
            Assert.True(GrowthWeekTable.Run(s,x,"study",out _));
            t.autoBegan=true;t.autoRunning=true;t.autoStop="停在第二项";
            var c=new SaveGameCodec(new SaveContentResolver());
            s=c.Decode(c.Encode(c.Capture(s,HomeStudy,0,null,Vector2.down))).Session;
            t=GrowthWeekTable.Data(s);x=GrowthWeekRunner.FindNext(t,1,GrowthMeetWeek.Data(s).minute);
            Assert.False(t.autoRunning);
            Assert.True(t.autoBegan);
            Assert.AreEqual(1,x.cursor);
            Assert.AreEqual("read",x.rows[x.cursor]);
            Assert.True(GrowthWeekTable.Run(s,x,"study",out _));
            Assert.AreEqual(30,t.actualHomeStudy);
            Assert.AreEqual(35,t.actualReading);
            Assert.False(GrowthWeekTable.Run(s,x,"study",out _));
        }


        [Test] public void RepresentativeSummaryShowsActualWednesdayOnlyOnce()
        {
            var s=Fixture();GrowthWeekTable.Start(s);
            var t=GrowthWeekTable.Data(s);var p=GrowthMeetWeek.Data(s);
            p.studyMinutes=45;p.readingMinutes=35;p.restMinutes=20;t.actualLibraryStudy=15;t.actualReading=30;t.actualRest=10;
            Assert.That(GrowthWeekTable.ActualActivityLine(s),Does.Contain("图书馆自习 60 分、看书 65 分、锻炼 0 分、歇脚 30 分"));
            t.regularCycle=1;
            Assert.That(GrowthWeekTable.ActualActivityLine(s),Does.Contain("图书馆自习 15 分、看书 30 分、锻炼 0 分、歇脚 10 分"));
        }

        [Test] public void AutomatedClockStopsForEventsWithoutConfirmingAttendanceOrResults()
        {
            var s=Fixture();GrowthWeekTable.Start(s);
            var p=GrowthMeetWeek.Data(s);
            Assert.Null(GrowthWeekRunner.HoldPoint(s));
            p.weekDay=GrowthMeetWeek.Wednesday;p.minute=16*60;p.metRunner=true;
            Assert.That(GrowthWeekRunner.HoldPoint(s),Does.Contain("等你回话"));
            Assert.False(p.privateInviteHeard||p.privateInviteAgreed||p.trained);
            p.weekDay=GrowthMeetWeek.Thursday;p.minute=11*60+40;
            Assert.That(GrowthWeekRunner.HoldPoint(s),Does.Contain("12:00"));
            Assert.IsNull(p.weekRegistration);
            p.weekDay=GrowthMeetWeek.Friday;p.minute=GrowthMeetWeek.RaceStarts;
            Assert.That(GrowthWeekRunner.HoldPoint(s),Does.Contain("周五运动会"));
            Assert.False(s.summerChallenge.relayReceived||p.sawRace||p.raceConcluded);
        }
    }
}
