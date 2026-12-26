#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        [UnityTest] public IEnumerator GrowthWeekAutoRetailDraftCancelThenRunsUntilFree()
        {
            yield return NarrativeG7Entry();yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.Open,GrowthWeekTable.MondayPreview);
            Assert.That(ExploreQaChoices(),Does.Contain("growthWeekDraft"),"seven-day plan can be filled before the week begins");
            yield return NarrativeG7Pick("growthWeekDraft","gWeeklyFirst","gTableDay1","gTableSlot4","gTableAdd4","gRowhomeStudy4");
            yield return NarrativeG7Pick("gTableDay1",GrowthWeekTable.Open,"gWeeklyFirst","gTableDay2","gTableSlot7","gTableAdd7","gTableMore7","gRowfree7");
            yield return NarrativeG7Pick("gTableDay2",GrowthWeekTable.Open,"growthWeekAutoPreview","growthWeekAutoCancel");
            Assert.False(GrowthMeetWeek.Data(State).started);
            Assert.AreEqual(0,GrowthWeekTable.Slot(GrowthWeekTable.Data(State),1,1).cursor);
            yield return NarrativeG7Pick("growthWeekAutoPreview","growthWeekAutoBegin");
            yield return Until(()=>GrowthMeetWeek.Day(State)==GrowthMeetWeek.Tuesday && !GameplayInputGate.IsBlocked
                && NarrativeG7Panel==false && GrowthWeekTable.Slot(GrowthWeekTable.Data(State),2,1).cursor==1,"after Monday routine, return player control at Tuesday free plan");
            Assert.AreEqual(30,GrowthWeekTable.Data(State).actualHomeStudy);
            Assert.False(GrowthMeetWeek.Data(State).metRunner||GrowthMeetWeek.Data(State).jogged);
            Assert.That(GrowthMeetWeek.Data(State).weekRegistration,Is.Null.Or.Empty);
            Assert.False(GrowthFirstExperience.HasC07(State.summerChallenge));
        }

        [UnityTest] public IEnumerator GrowthWeekAutoRetailWednesdayStopsAndResumesAfterActualDecision()
        {
            yield return NarrativeG7Entry();yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.Open,GrowthWeekTable.MondayPreview,GrowthWeekRunner.Draft,
                GrowthWeekRunner.Preview,GrowthWeekRunner.Begin);
            yield return Until(()=>GrowthMeetWeek.Day(State)==GrowthMeetWeek.Wednesday && !GrowthWeekTable.Data(State).autoRunning
                && !SceneTransitionManager.HasActiveTransition,"automatic timetable pauses at public/rain event");
            var p=GrowthMeetWeek.Data(State);Assert.IsNull(p.response);Assert.AreEqual(0,p.cursor);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            if(ExploreQaChoices().Contains(GrowthWeekTable.RainAck)) yield return NarrativeG7Pick(GrowthWeekTable.RainAck);
            else yield return NarrativeG7Pick(GrowthSchoolAfternoon.StudyChoice,"commit_"+GrowthSchoolAfternoon.StudyChoice);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            yield return NarrativeG7Pick(GrowthWeekTable.Open,GrowthWeekRunner.Resume);
            yield return Until(()=>GrowthMeetWeek.Day(State)==GrowthMeetWeek.Thursday && !GrowthWeekTable.Data(State).autoRunning
                && !SceneTransitionManager.HasActiveTransition,"routine weekday advances only to independent registration");
            Assert.AreEqual(45,p.studyMinutes,"native library arrival and existing Wednesday method counted once");
            Assert.True(p.closed);
            Assert.False(p.trained||p.privateInviteAgreed||State.summerChallenge.relayReceived);
            Assert.IsNull(p.weekRegistration);
            yield return ExploreQaE(GrowthMeetWeek.Board);
            yield return NarrativeG7Pick(GrowthWeekTable.Open);
            Assert.That(NarrativeG7Text("Body"),Does.Contain("图书馆自习 45 分"));
            yield return NarrativeG7Close();
        }
    }
}
#endif
