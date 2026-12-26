#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using System.Linq;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        const string GrowthBed="activity_home_rest_early_sleep";
        static IEnumerator GrowthWinterAtBed() {
            yield return NarrativeG7Entry();
            yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick(GrowthOrdinary.WinterPreview,GrowthOrdinary.WinterConfirm);yield return NarrativeG7Close();
        }
        static IEnumerator GrowthSpringFromBed() {
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick(GrowthOrdinary.SpringPreview,GrowthOrdinary.SpringConfirm);
            yield return NarrativeG7Close();
            yield return ViewWorldMap();Assert.True(PlaceOnMap("location_school").CanConfirm);
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name); yield return Arrive(CampusFrontGate.SceneName);
        }
        [UnityTest] public IEnumerator GrowthOrdinaryRetailSkipAndSplit()
        {
            yield return GrowthWinterAtBed();Assert.True(GrowthOrdinary.InWinter(State));
            yield return GrowthSpringFromBed();Assert.True(GrowthOrdinary.InSpring(State));
            Assert.That(GrowthOrdinary.KnownWinter(State.summerChallenge),Is.Empty);
            yield return ExploreQaE("gate_to_library");yield return Arrive(CampusSchoolWalk.Library);
            yield return ExploreQaE(GrowthOrdinary.Practice);yield return NarrativeG7Pick(GrowthOrdinary.Given);
            Assert.False(GrowthOrdinary.HasC08(State.summerChallenge));
            yield return NarrativeG7Pick(GrowthOrdinary.Goal);yield return NarrativeG7Close();
            yield return FourMouse("BackpackButton");yield return Until(()=>InventoryPanelView.Ensure().IsOpen,"collection shortcut");
            yield return FourMouse("TabCard");yield return FourMouse("SummerExperience");
            var album=Object.FindAnyObjectByType<SummerChallengeView>();
            var source=album.GetComponentsInChildren<Text>().Single(t=>t.name=="Source" && t.isActiveAndEnabled);
            StringAssert.Contains("图书馆",source.text);
            yield return FourMouse("SummerBackFromExperience");yield return FourMouse("SummerLeave");
            Assert.True(GrowthOrdinary.HasC08(State.summerChallenge));
        }
        [UnityTest] public IEnumerator GrowthOrdinaryRetailPhoneNoPactKeepsAutomaticCheckpoint()
        {
            yield return GrowthWinterAtBed();
            var app=GameApplicationRuntime.Instance;
            SaveSlotSummary Auto()=>app.SaveService.GetSlotSummaries().OfType<SaveSlotSummary>().Single(x=>x.SlotId.IsAutomatic);
            var last=Auto(); bool owned=last.IsEmpty || last.RunId==State.runId;
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE(GrowthOrdinary.Phone);yield return NarrativeG7Pick(GrowthOrdinary.Answer,"later");yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.winterCalled);Assert.False(State.summerChallenge.winterPact);
            if(owned) {
                yield return Until(()=>!app.SaveService.IsBusy && Auto().IsValid && Auto().RunId==State.runId && Auto().Revision!=last.Revision,"call was checkpointed without promising to meet");
                LoadOperationResult loaded=null;yield return app.SaveService.LoadAsync(Auto().SlotId,r=>loaded=r);
                Assert.True(loaded?.Success==true);Assert.True(loaded.State.Session.summerChallenge.winterCalled);
                Assert.False(loaded.State.Session.summerChallenge.winterPact);
            } else Assert.AreEqual(last.Revision,Auto().Revision,"never replace another run's automatic slot");
        }
        [UnityTest] public IEnumerator GrowthOrdinaryRetailPhoneAndNote()
        {
            yield return GrowthWinterAtBed();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE(GrowthOrdinary.Phone);yield return NarrativeG7Pick(GrowthOrdinary.Answer,GrowthOrdinary.Agree);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.winterPact);
            yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
            yield return GrowthSpringFromBed();
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return ExploreQaE("corridor_to_school");yield return Arrive(CampusSchoolWalk.Classroom);
            yield return ExploreQaE(GrowthOrdinary.Classmate);yield return NarrativeG7Pick(GrowthOrdinary.Greet);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthOrdinary.Classmate);yield return NarrativeG7Pick(GrowthOrdinary.Letter);yield return NarrativeG7Close();
            Assert.That(State.summerChallenge.springNote,Is.Not.Empty);
            Assert.That(GrowthOrdinary.KnownSpring(State.summerChallenge)[0],Does.Contain("约定"));
            Assert.False(GrowthOrdinary.HasC08(State.summerChallenge));
        }
    }
}
#endif
