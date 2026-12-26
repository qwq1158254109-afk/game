#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator WednesdayAtBell(bool add=false)
        {
            yield return NarrativeG7Entry();yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);yield return NarrativeG7Pick(GrowthSchoolAfternoon.Open);
            if(add) yield return NarrativeG7Pick(GrowthSchoolAfternoon.Edit,GrowthSchoolAfternoon.Read);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.StartPreview,GrowthSchoolAfternoon.Start);
            yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
        }

        [UnityTest] public IEnumerator GrowthWednesdayRetailPlanRunsLibraryAndResumesSecondActivity()
        {
            yield return WednesdayAtBell(true);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.AskChoice,GrowthSchoolAfternoon.Show);
            Assert.That(GrowthSchoolAfternoon.Data(State).response,Is.Null.Or.Empty);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.StudyChoice,"commit_"+GrowthSchoolAfternoon.StudyChoice);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.Step);yield return Arrive(CampusSchoolWalk.Library);
            var p=GrowthSchoolAfternoon.Data(State);Assert.AreEqual(1,p.cursor);Assert.AreEqual(45,p.studyMinutes);Assert.That(p.minute,Is.InRange(1010,1014));
            yield return ExploreQaE(GrowthSchoolAfternoon.Library);yield return NarrativeG7Pick(GrowthSchoolAfternoon.Step,"later");yield return NarrativeG7Close();
            Assert.AreEqual(2,p.cursor);Assert.AreEqual(35,p.readingMinutes);Assert.False(p.asked||p.trained);
        }
        [UnityTest] public IEnumerator GrowthWednesdayRetailAskThenTrainOnlyAtRealField()
        {
            yield return WednesdayAtBell();
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.AskChoice,"commit_"+GrowthSchoolAfternoon.AskChoice);yield return NarrativeG7Close();
            var p=GrowthSchoolAfternoon.Data(State);Assert.False(p.asked||p.trained);
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_school");yield return Arrive(CampusSchoolWalk.Classroom);
            yield return ExploreQaE(GrowthSchoolAfternoon.Teacher);yield return NarrativeG7Pick(GrowthSchoolAfternoon.AskTeacher);yield return NarrativeG7Close();
            Assert.True(p.asked);Assert.False(p.trained);
            yield return ExploreQaE("school_to_corridor");yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_field");yield return Arrive(CampusSchoolWalk.Field);
            yield return ExploreQaE(GrowthSchoolAfternoon.Track);yield return NarrativeG7Pick(GrowthSchoolAfternoon.Wait,GrowthSchoolAfternoon.Train);yield return NarrativeG7Close();
            Assert.True(p.trained);Assert.That(State.summerChallenge.relayRole,Is.Null.Or.Empty);
            Assert.False(State.summerChallenge.relayReceived);
        }
        [UnityTest] public IEnumerator GrowthWednesdayRetailWalkedLibraryDoesNotChargeCommuteAgain()
        {
            yield return WednesdayAtBell();
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.StudyChoice,"commit_"+GrowthSchoolAfternoon.StudyChoice);yield return NarrativeG7Close();
            yield return ExploreQaE("gate_to_library");yield return Arrive(CampusSchoolWalk.Library);
            var p=GrowthSchoolAfternoon.Data(State);int clock=p.minute,energy=State.playerState.energy;
            yield return ExploreQaE(GrowthSchoolAfternoon.Library);yield return NarrativeG7Pick(GrowthSchoolAfternoon.Step,"later");yield return NarrativeG7Close();
            Assert.AreEqual(clock+45,p.minute);
            Assert.AreEqual(energy-8,State.playerState.energy);Assert.AreEqual(1,p.cursor);
        }
        [UnityTest] public IEnumerator GrowthWednesdayRetailFreeExploreReturnsWithoutInventedAttendance()
        {
            yield return WednesdayAtBell();
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.FreeChoice,"commit_"+GrowthSchoolAfternoon.FreeChoice);yield return NarrativeG7Close();
            var p=GrowthSchoolAfternoon.Data(State);int asOf=p.minute;
            yield return ExploreQaE(CampusFrontGate.Exit);yield return Arrive(Street);
            Assert.That(GrowthSchoolAfternoon.Facts(p),Is.Empty);Assert.AreEqual(0,p.cursor);
            yield return ExploreQaE(SummerWorldLayout.SchoolWalk);yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            Assert.That(ExploreQaChoices(),Does.Contain(GrowthSchoolAfternoon.Step));
            Assert.That(p.minute,Is.GreaterThanOrEqualTo(asOf));Assert.False(p.observed||p.trained||p.asked);
            yield return NarrativeG7Close();
        }
    }
}
#endif
