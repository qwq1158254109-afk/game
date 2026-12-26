#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator BeginTuesdayAtSchool(bool learnStreet=false)
        {
            if(learnStreet)
            {
                yield return NarrativeG7StartAtDesk();yield return NarrativeG7Pick("out");yield return Arrive(Street);
                yield return ExploreQaE("summer_shop");yield return NarrativeG7Pick(GrowthFirstExperience.Look);yield return NarrativeG7Close();
                yield return ExploreQaE("summer_brick");yield return NarrativeG7Pick(GrowthFirstExperience.Confirm);yield return NarrativeG7Close();
                yield return ExploreQaE("summer_home");yield return NarrativeG7Pick("goHome");yield return Arrive(Study);
                yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
                yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
            }
            else yield return NarrativeG7Entry();
            yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);
            yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.Open,GrowthMeetWeek.PreviewStart,GrowthMeetWeek.Start);
            yield return Arrive(CampusFrontGate.SceneName);
        }
        static IEnumerator MeetWeekField(){
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_field");yield return Arrive(CampusSchoolWalk.Field);
        }
        static IEnumerator MeetWeekGate(){
            yield return ExploreQaE("field_to_corridor");yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_gate");yield return Arrive(CampusFrontGate.SceneName);
        }
        static IEnumerator MeetWeekNext(string at,string next=CampusFrontGate.SceneName){
            yield return ExploreQaE(at);yield return NarrativeG7Pick(GrowthMeetWeek.PreviewNext,GrowthMeetWeek.Next);yield return Arrive(next);
        }
        static IEnumerator MeetWeekFinishWednesday()
        {
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.StudyChoice,"commit_"+GrowthSchoolAfternoon.StudyChoice);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            yield return NarrativeG7Pick(GrowthSchoolAfternoon.FinishPreview,GrowthSchoolAfternoon.Finish);yield return NarrativeG7Close();
            yield return MeetWeekNext(GrowthSchoolAfternoon.Bell);
            Assert.AreEqual(GrowthMeetWeek.Thursday,GrowthMeetWeek.Day(State));
        }

        [UnityTest] public IEnumerator GrowthMeetWeekRetailMeetThenRunRealRace()
        {
            yield return BeginTuesdayAtSchool();yield return MeetWeekField();
            yield return ExploreQaE(GrowthMeetWeek.Runway);yield return NarrativeG7Pick(GrowthMeetWeek.Jog,GrowthMeetWeek.Greet);yield return NarrativeG7Close();
            yield return MeetWeekGate();yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            Assert.True(GrowthMeetWeek.Data(State).privateInviteHeard);
            yield return MeetWeekFinishWednesday();
            yield return ExploreQaE(GrowthMeetWeek.Board);yield return NarrativeG7Pick(GrowthMeetWeek.Runner,"commit_"+GrowthMeetWeek.Runner);yield return NarrativeG7Close();
            Assert.False(State.summerChallenge.relayReceived);
            yield return MeetWeekNext(GrowthMeetWeek.Board);Assert.True(GrowthMeetWeek.LiveRace(State));
            yield return MeetWeekField();
            yield return ExploreQaE(GrowthRelay.Zone);yield return NarrativeG7Pick(GrowthRelayBattle.Start);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"formal Friday exchange");
            yield return RelayPlay(GrowthRelayBattle.Cadence);
            yield return RelayPlay(GrowthRelayBattle.Signal);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"formal Friday result");
            yield return FourMouse("Return");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Idle,"back to field");
            yield return ExploreQaE(GrowthRelay.Line);yield return NarrativeG7Pick(GrowthRelay.Finish);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.relayReceived&&State.summerChallenge.relayRanFinish);
            Assert.False(State.summerChallenge.relayWroteResult);
        }

        [UnityTest] public IEnumerator GrowthMeetWeekRetailSkipRaceThenReadOnlyItsAnnouncement()
        {
            yield return BeginTuesdayAtSchool();yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);Assert.False(GrowthMeetWeek.Data(State).privateInviteHeard);
            yield return MeetWeekFinishWednesday();yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return MeetWeekNext(GrowthMeetWeek.Board,"HomeLivingRoomScene");
            var p=GrowthMeetWeek.Data(State);Assert.True(p.raceConcluded);
            Assert.False(p.sawRace||p.readRaceResult);
            yield return FarewellMapChoice("location_school",CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthMeetWeek.Board);
            yield return NarrativeG7Pick(GrowthMeetWeek.ReadResult);yield return NarrativeG7Close();
            Assert.True(p.readRaceResult);Assert.False(p.sawRace||State.summerChallenge.relayWroteResult||State.summerChallenge.relayReceived);
        }
    }
}
#endif
