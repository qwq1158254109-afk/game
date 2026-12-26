#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        [UnityTest] public IEnumerator GrowthWeekTableRetailArchivesSundayAndCopiesOnlyOrdinaryRowsNextWeek()
        {
            yield return BeginTuesdayAtSchool();
            yield return ExploreQaE(GrowthMeetWeek.Board);
            yield return NarrativeG7Pick(GrowthWeekTable.Open,"gWeeklyFirst","gTableDay2","gTableSlot8","gTableAdd8","gRowread8","gTableAdd8","gTableMore8","gRowfree8","gTableDay2",GrowthWeekTable.Open,"later");yield return NarrativeG7Close();
            yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);yield return MeetWeekFinishWednesday();
            yield return MeetWeekNext(GrowthMeetWeek.Board);yield return MeetWeekNext(GrowthMeetWeek.Board,"HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick(GrowthWeekTable.AdvancePreview,GrowthWeekTable.Advance);yield return Arrive("HomeLivingRoomScene");
            Assert.AreEqual(7,GrowthMeetWeek.Day(State));
            yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick(GrowthWeekTable.AdvancePreview,GrowthWeekTable.Advance);yield return NarrativeG7Close();
            var t=GrowthWeekTable.Data(State);Assert.True(t.archived);Assert.True(GrowthWeekTable.HasPrevious(t));
            yield return ExploreQaE(GrowthBed);Assert.That(ExploreQaChoices(),Does.Contain(GrowthOrdinary.WinterPreview));yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);yield return NarrativeG7Pick("growthWeeklyNew","growthWeeklyNewConfirm");yield return Arrive(CampusFrontGate.SceneName);
            Assert.AreEqual(1,GrowthMeetWeek.Day(State));Assert.True(GrowthWeekTable.Regular(State));
            yield return ExploreQaE(GrowthMeetWeek.Board);yield return NarrativeG7Pick(GrowthWeekTable.Open,GrowthWeekTable.Copy,GrowthWeekTable.CopyNow,"later");yield return NarrativeG7Close();
            var slot=GrowthWeekTable.Slot(t,2,2);Assert.That(slot.rows,Is.EqualTo(new[]{"read"}));Assert.AreEqual(0,slot.cursor);
            Assert.AreEqual(0,t.actualReading);Assert.False(State.summerChallenge.relayReceived);Assert.True(GrowthMeetWeek.Data(State).raceConcluded);
        }

        [UnityTest] public IEnumerator GrowthWeekTableRetailMondayEveningActuallyStudiesAfterArrivingHome()
        {
            yield return NarrativeG7Entry();yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.Open,GrowthWeekTable.MondayPreview,GrowthWeekTable.MondayStart);yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthMeetWeek.Board);
            yield return NarrativeG7Pick(GrowthWeekTable.Open,"gWeeklyFirst","gTableDay1","gTableSlot5","gTableAdd5","gRowhomeStudy5");
            var p=GrowthMeetWeek.Data(State);var table=GrowthWeekTable.Data(State);
            Assert.AreEqual(0,table.actualHomeStudy);Assert.False(GrowthWeekTable.HasPrevious(table));
            yield return NarrativeG7Pick("gTableWait5","gTableWaitYes5");
            int energy=State.playerState.energy;Assert.AreEqual(19*60,p.minute);
            yield return NarrativeG7Pick("gTableRun5");yield return Arrive(Study);
            Assert.AreEqual(30,table.actualHomeStudy);Assert.AreEqual(energy-6,State.playerState.energy);Assert.AreEqual(19*60+40,p.minute);
            Assert.AreEqual(1,GrowthWeekTable.Slot(table,1,2).cursor);
        }
    }
}
#endif
