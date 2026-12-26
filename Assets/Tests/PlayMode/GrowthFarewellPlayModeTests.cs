#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using System.Linq;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator FarewellMapChoice(string id,string scene) {
            yield return ViewWorldMap();
            Assert.True(PlaceOnMap(id).CanConfirm);yield return Press(TravelCanvas().locationInfoView.confirmButton.name);yield return Arrive(scene);
        }
        static IEnumerator FarewellFromBed(string preview,string next) {
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick(preview,next);yield return NarrativeG7Close();
        }
        static IEnumerator FarewellHomeFromStreet(){
            yield return FarewellMapChoice("location_home","HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
        }
        static bool FarewellBoxesOnScene()=>UnityEngine.Object.FindObjectsByType<SpriteRenderer>()
            .Any(r=>r.enabled && r.gameObject.activeInHierarchy && r.name=="Farewell packed cartons" && r.gameObject.scene.name==Street);
        [UnityTest] public IEnumerator GrowthFarewellRetailCameraPrintSignatureAndSendoff()
        {
            yield return GrowthWinterAtBed();yield return FarewellFromBed(GrowthOrdinary.SpringPreview,GrowthOrdinary.SpringConfirm);
            yield return FarewellFromBed(GrowthFarewell.EnterPreview,GrowthFarewell.Enter);
            yield return FarewellMapChoice("location_school",CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthFarewell.Group);yield return NarrativeG7Pick(GrowthFarewell.Camera);yield return NarrativeG7Close();
            Assert.That(State.summerChallenge.farewellPhotoRole,Is.EqualTo("camera"));Assert.False(GrowthFarewell.HasOwnPrint(State));
            yield return ExploreQaE(CampusFrontGate.Exit);yield return Arrive(Street);Assert.True(FarewellBoxesOnScene());
            // Walk from the physical school entrance down the south lane toward the real yard.
            yield return OldStreetG7Walk((Key.D,432),(Key.S,455));
            var p=Map().playerController;
            Assert.That(p.facingInteractor.RefreshCurrentTarget(p.transform.position)?.interactionId,Is.EqualTo(GrowthFarewell.Door));
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.E));yield return NarrativeG7Pick(GrowthFarewell.Read);yield return NarrativeG7Close();
            yield return FarewellHomeFromStreet();
            yield return FarewellFromBed(GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);
            yield return FarewellMapChoice("location_park",Street);Assert.True(FarewellBoxesOnScene());
            yield return ExploreQaE(GrowthFarewell.Door);yield return NarrativeG7Pick(GrowthFarewell.Sign);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthFarewell.Door);yield return NarrativeG7Pick(GrowthFarewell.SeeOff);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthFarewell.Print);yield return NarrativeG7Pick(GrowthFarewell.Collect);yield return NarrativeG7Close();
            Assert.True(SummerPossessions.Holds(State,GrowthFarewell.SignedItem));Assert.True(SummerPossessions.Holds(State,GrowthFarewell.PhotoItem));
            Assert.True(State.summerChallenge.farewellSawOff);Assert.That(State.summerChallenge.farewellPhotoRole,Is.EqualTo("camera"));
        }
        [UnityTest] public IEnumerator GrowthFarewellRetailSkipThenVisitEmptyYard()
        {
            yield return GrowthWinterAtBed();yield return FarewellFromBed(GrowthOrdinary.SpringPreview,GrowthOrdinary.SpringConfirm);
            yield return FarewellFromBed(GrowthFarewell.EnterPreview,GrowthFarewell.Enter);
            yield return FarewellFromBed(GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);
            yield return FarewellFromBed(GrowthFarewell.ClosePreview,GrowthFarewell.CloseDay);
            Assert.That(GrowthFarewell.Facts(State.summerChallenge),Is.Empty);
            yield return FarewellMapChoice("location_park",Street);
            Assert.False(FarewellBoxesOnScene());var neighbor=UnityEngine.Object.FindObjectsByType<SpriteRenderer>().FirstOrDefault(r=>r.name=="Neighbor by courtyard gate");
            Assert.True(!neighbor || !neighbor.enabled);
            yield return ExploreQaE(GrowthFarewell.Door);yield return NarrativeG7Pick(GrowthFarewell.CheckDoor);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.farewellSawEmpty);Assert.False(State.summerChallenge.farewellSawOff);
            Assert.False(SummerPossessions.Holds(State,GrowthFarewell.PhotoItem) || SummerPossessions.Holds(State,GrowthFarewell.SignedItem));
        }
    }
}
#endif
