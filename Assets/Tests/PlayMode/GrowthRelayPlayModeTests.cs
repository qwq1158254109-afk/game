#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator GrowthSchoolJourney(){
            yield return NarrativeG7Entry();
            yield return ExploreQaE("activity_home_rest_early_sleep");
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,"quietExit");
            Assert.False(GrowthRelay.InAutumn(State));
            yield return ExploreQaE("activity_home_rest_early_sleep");
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);
            yield return NarrativeG7Close();
            Assert.True(GrowthRelay.InAutumn(State)); Assert.False(State.summerStory.wentOut);
            yield return ViewWorldMap(); Assert.True(PlaceOnMap("location_school").CanConfirm);
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name);yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_field");yield return Arrive(CampusSchoolWalk.Field);
        }
        // Unlike the interaction coverage above, stay on the untouched physical controller
        // from the actual field entrance through the clipboard, handoff and finish.
        static IEnumerator AtRelayByFoot(string id) => FieldReviewMoveTo(id, 1200, true);
        [UnityTest] public IEnumerator GrowthRelayPhysicalNorthStraight()
        {
            yield return GrowthSchoolJourney();
            yield return AtRelayByFoot(GrowthRelay.Table);
            yield return NarrativeG7Pick(GrowthRelay.Runner);yield return NarrativeG7Close();
            yield return AtRelayByFoot(GrowthRelay.Zone);
            yield return NarrativeG7Pick(GrowthRelay.Take);yield return NarrativeG7Close();
            yield return AtRelayByFoot(GrowthRelay.Line);
            yield return NarrativeG7Pick(GrowthRelay.Finish);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.relayReceived && State.summerChallenge.relayRanFinish);
        }
        [UnityTest] public IEnumerator GrowthRelayRetailRunner(){
            yield return GrowthSchoolJourney();yield return ExploreQaE(GrowthRelay.Table);
            yield return NarrativeG7Pick(GrowthRelay.Runner);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthRelay.Zone);yield return NarrativeG7Pick(GrowthRelay.Take);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthRelay.Line);yield return NarrativeG7Pick(GrowthRelay.Finish);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.relayReceived && State.summerChallenge.relayRanFinish);
            Assert.False(State.summerChallenge.relayObservedFinish || State.summerChallenge.relayWroteResult);
        }
        [UnityTest] public IEnumerator GrowthRelayRetailRecorder(){
            yield return GrowthSchoolJourney();yield return ExploreQaE(GrowthRelay.Table);
            yield return NarrativeG7Pick(GrowthRelay.Recorder);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthRelay.Line);yield return NarrativeG7Pick(GrowthRelay.Observe);yield return NarrativeG7Close();
            Assert.False(State.summerChallenge.relayWroteResult);yield return ExploreQaE(GrowthRelay.Table);
            yield return NarrativeG7Pick(GrowthRelay.Write);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.relayObservedFinish && State.summerChallenge.relayWroteResult);
            Assert.False(State.summerChallenge.relayReceived || State.summerChallenge.relayRanFinish);
        }
    }
}
#endif
