#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator JuniorAtBed() {
            yield return GrowthWinterAtBed();yield return FarewellFromBed(GrowthOrdinary.SpringPreview,GrowthOrdinary.SpringConfirm);
            yield return FarewellFromBed(GrowthFarewell.EnterPreview,GrowthFarewell.Enter);
            yield return FarewellFromBed(GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);
            yield return FarewellFromBed(GrowthFarewell.ClosePreview,GrowthFarewell.CloseDay);
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick(GrowthJunior.Preview,"later");Assert.False(GrowthJunior.Active(State));
            yield return FarewellFromBed(GrowthJunior.Preview,GrowthJunior.Enter);
        }
        [UnityTest] public IEnumerator GrowthJuniorRetailSelfFindsClassAndReadsFirstOrigin()
        {
            yield return JuniorAtBed();
            yield return FarewellMapChoice("location_park",Street);Assert.False(FarewellBoxesOnScene());
            yield return ExploreQaE(GrowthJunior.EmptyDoor);yield return NarrativeG7Pick(GrowthJunior.LookEmpty);yield return NarrativeG7Close();
            Assert.False(State.summerChallenge.farewellSawOff);
            yield return ExploreQaE(SummerWorldLayout.SchoolWalk);yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthJunior.Gate);yield return NarrativeG7Pick(GrowthJunior.Own);yield return NarrativeG7Close();
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return Until(()=>State.summerChallenge.juniorEnteredHall && !CampusSchoolWalk.InTransit,"successfully crossed the gate into the actual hallway");
            yield return ExploreQaE(GrowthJunior.Floor);yield return NarrativeG7Pick(GrowthJunior.ReadFloor);yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthJunior.Class);yield return NarrativeG7Pick(GrowthJunior.ReadClass);yield return NarrativeG7Close();
            Assert.False(GrowthFirstExperience.HasC07(State.summerChallenge),"read twice is not completing the physical route");
            yield return ExploreQaE(GrowthJunior.ClassDoor);yield return Arrive(CampusSchoolWalk.Classroom);
            yield return Until(()=>State.summerChallenge.juniorGuidedSelf,"own door transition completed and checked room/spawn");
            Assert.AreEqual(GrowthJunior.FirstRouteSource,State.summerChallenge.c07FirstSource);
            yield return FourMouse("BackpackButton");yield return Until(()=>InventoryPanelView.Ensure().IsOpen,"collection shortcut");
            yield return FourMouse("TabCard");yield return FourMouse("SummerExperience");
            var album=Object.FindAnyObjectByType<SummerChallengeView>();
            var source=album.GetComponentsInChildren<Text>().Single(t=>t.name=="Source" && t.isActiveAndEnabled);
            StringAssert.Contains("新学校",source.text);
            yield return FourMouse("SummerBackFromExperience");yield return FourMouse("SummerLeave");
        }
        [UnityTest] public IEnumerator GrowthJuniorRetailFollowDoesNotLearnC07()
        {
            yield return JuniorAtBed();
            yield return FarewellMapChoice(CampusSchoolWalk.SchoolId,CampusFrontGate.SceneName);
            yield return ExploreQaE(GrowthJunior.Gate);yield return NarrativeG7Pick(GrowthJunior.Group);yield return NarrativeG7Close();
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);yield return Arrive(CampusSchoolWalk.Corridor);
            yield return Until(()=>State.summerChallenge.juniorEnteredHall && !CampusSchoolWalk.InTransit,"group hallway landing");
            yield return OldStreetG7Walk((Key.A,158),(Key.W,204));
            var p=Map().playerController;
            Assert.That(p.facingInteractor.RefreshCurrentTarget(p.transform.position)?.interactionId,Is.EqualTo(GrowthJunior.ClassDoor));
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.E));yield return Arrive(CampusSchoolWalk.Classroom);
            yield return Until(()=>State.summerChallenge.juniorFollowed,"also enters the real classroom");
            Assert.False(GrowthFirstExperience.HasC07(State.summerChallenge));
        }
    }
}
#endif
