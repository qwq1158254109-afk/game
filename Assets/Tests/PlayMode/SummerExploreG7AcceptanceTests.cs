#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        // Real summer title + foot interaction/choice UI. Only this batch profile is used.
        // Set the forecast and boundary clock instead of idling for several simulated days.
        static string[] ExploreQaChoices() => (string[])typeof(SummerStoryState).GetField("available",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(State.summerStory) ?? Array.Empty<string>();
        static IEnumerator ExploreQaClose()
        {
            if (GameplayInputGate.IsBlocked) yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked && !GameApplicationRuntime.Instance.Backend.IsBusy, "returned to live map");
        }
        // Use a controlled starting footpoint for isolated NPC boundary fixtures. Still resolve through
        // the actual interaction volume + native E; never call the story command or set completed-story flags.
        static IEnumerator ExploreQaE(string id)
        {
            yield return Until(()=>Map()?.playerController?.canMove==true && !GameplayInputGate.IsBlocked,"approach "+id);
            var p=Map().playerController;
            var target=Map().interactionTargets.Single(x=>x && x.isActiveAndEnabled && x.interactionId==id);
            Physics2D.SyncTransforms();
            Vector2 start=p.transform.position, offset=(Vector2)p.bodyCollider.bounds.center-start, foot=default;
            bool found=false; float best=float.PositiveInfinity;
            for(int iy=-10; iy<=10; iy++) for(int ix=-10; ix<=10; ix++)
            {
                var q=(Vector2)target.transform.position + new Vector2(ix,iy)*.125f;
                if (p.ClampMovePosition(q)!=q || Vector2.Distance(q,target.transform.position)>2f) continue;
                if(Physics2D.OverlapBoxAll(q+offset,(Vector2)p.bodyCollider.bounds.size*.99f,0).Any(c=>c && !c.isTrigger && c.attachedRigidbody!=p.body && !c.transform.IsChildOf(p.transform))) continue;
                if (p.facingInteractor.RefreshCurrentTarget(q)!=target) continue;
                float score=Vector2.Distance(q,target.transform.position);
                if (score<best){ foot=q;best=score;found=true; }
            }
            p.facingInteractor.RefreshCurrentTarget(start);
            Assert.IsTrue(found,"no free resolvable footpoint within 2 units of "+id);
            p.TeleportTo(foot);p.SetFacingDirection(Vector2.up);yield return null;yield return null;
            Assert.AreSame(target,p.facingInteractor.RefreshCurrentTarget(p.transform.position),id+" arming E");
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.E));yield return null;
        }
        static IEnumerator ExploreQaOut()
        {
            yield return WalkTo(Desk);yield return Pick("out");yield return Arrive(Street);
        }
        static IEnumerator ExploreQaBack(int minute)
        {
            State.summerStory.minuteOfDay=minute;
            yield return ExploreQaE("summer_home");yield return Pick("goHome");yield return Arrive(Study);
        }
        static IEnumerator ExploreQaNext()
        {
            yield return WalkTo(Desk); var offers=ExploreQaChoices();
            if (offers.Contains("next")) yield return Pick("next","advance");
            else yield return Pick("other","next","advance");
            yield return Arrive(Study);
        }
        static IEnumerator ExploreQaSunday(int minute, string forecast, bool invited)
        {
            yield return FourOpen();
            // Day 4 and forecast are the start conditions; if an invitation is required it must be accepted on screen.
            var t=State.summerStory;t.day=4;t.minuteOfDay=660;t.sundaySky=forecast;
            if(invited) {
                yield return WalkTo(Desk);yield return Pick("rainInvite","rainJoin");yield return ExploreQaClose();
                Assert.IsTrue(t.invited && t.joinedPlan);
            }
            yield return ExploreQaNext();Assert.AreEqual(5,t.day);t.minuteOfDay=minute;
            yield return WalkTo(Desk);yield return Pick("out");yield return Arrive(Street);
            yield return ExploreQaE("summer_shelter");yield return Until(()=>State.summerStory.outdoor && State.summerStory.outdoorEntry=="park_picnic" && !SceneTransitionManager.HasActiveTransition,"walk into real picnic district");yield return Arrive(Street);
            yield return WalkTo("summer_picnic",(Key.D,614),(Key.W,396));
        }

        [UnityTest] public IEnumerator ExploreG7_PhysicalStreetSchoolRoundTripAndFastMap()
        {
            yield return FourOpen(); var t=State.summerStory;
            yield return FourMouse("WorldMapButton");yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"map in study");
            var gate=TravelCanvas().nodes.Single(x=>x.locationId=="location_school");
            yield return EMouseClick(gate.hitArea); Assert.IsFalse(gate.CanConfirm,"first day home must leave through story/door first");
            yield return FourMouse("WorldMapClose");yield return Until(()=>!GameplayInputGate.IsBlocked,"closed map");
            yield return ExploreQaOut(); string run=State.runId; int actions=State.timeActionState.currentActionPoints;
            int money=State.playerState.money,energy=State.playerState.energy,minute=t.minuteOfDay;
            yield return WalkTo("summer_school_walk",(Key.S,488),(Key.A,329),(Key.W,454));
            yield return Arrive("SchoolFrontGateRoom"); Assert.IsNull(TravelCanvas());Assert.AreEqual("location_school",State.locationState.currentLocationId);
            var spawn=Object.FindObjectsByType<PlayerSpawnPoint>().Single(p=>p.gameObject.scene==Map().gameObject.scene && p.Matches("gate_from_world"));
            Assert.That(Vector2.Distance(Map().playerController.transform.position,spawn.transform.position),Is.LessThan(.09f));
            Assert.AreNotEqual("gate_to_world", Map().playerController.facingInteractor.currentTarget?.interactionId,"not already inside the return interaction");
            yield return Shot("ExploreG7-01-GateFoot");
            yield return WalkTo("gate_to_world",(Key.S,417)); yield return Arrive(Street); Assert.IsNull(TravelCanvas());
            var returnSpot=Object.FindObjectsByType<PlayerSpawnPoint>().Single(p=>p.gameObject.scene==Map().gameObject.scene && p.Matches("summer_school_return"));
            Assert.That(Vector2.Distance(Map().playerController.transform.position,returnSpot.transform.position),Is.LessThan(.09f));
            Assert.AreNotEqual("summer_school_walk",Map().playerController.facingInteractor.currentTarget?.interactionId);
            Assert.AreEqual("location_park",State.locationState.currentLocationId); Assert.AreEqual(run,State.runId);Assert.AreEqual(actions,State.timeActionState.currentActionPoints);
            Assert.AreEqual(money,State.playerState.money);Assert.AreEqual(energy,State.playerState.energy);
            Assert.That(t.minuteOfDay,Is.InRange(minute,minute+4),"walking clock, no paid time-skip");
            yield return Shot("ExploreG7-02-StreetFoot");yield return FourMouse("WorldMapButton");
            yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"original quick map still visible");Assert.IsTrue(PlaceOnMap("location_school").CanConfirm);
            yield return EMouseClick(TravelCanvas().locationInfoView.confirmButton);yield return Arrive("SchoolFrontGateRoom");
            Assert.AreEqual(run,State.runId); Assert.AreEqual(energy,State.playerState.energy);
            TestContext.WriteLine("Real WASD+E in both directions; map shortcut and first-day restriction both survived.");
        }

        [UnityTest] public IEnumerator ExploreG7_PicnicWalkPastObserveCluesAndNoBackfilledParticipation()
        {
            yield return ExploreQaSunday(660,"clear",false);var t=State.summerStory;
            Assert.IsFalse(t.invited || t.joinedPlan || t.attendedMeal || t.inPhoto || t.readSundayTrace);Assert.IsTrue(string.IsNullOrEmpty(t.sundayWitness));
            yield return Pick("watchPicnic");Assert.IsFalse(string.IsNullOrEmpty(t.sundayWitness));Assert.IsFalse(t.invited||t.attendedMeal||t.inPhoto||t.seatWaited);
            StringAssert.Contains("廊柱",SummerStory.ExplorationJournal(State));yield return Shot("ExploreG7-03-Onlooker");
            yield return ExploreQaClose();t.minuteOfDay=16*60;
            yield return ExploreQaE("summer_picnic");CollectionAssert.DoesNotContain(ExploreQaChoices(),"sit");yield return Pick("readPicnicTrace");
            Assert.IsTrue(t.readSundayTrace);Assert.IsFalse(t.invited||t.attendedMeal||t.joinedPlan||t.photoTaken||t.sawLatch||t.seatWaited||t.sandwichesMade);
            StringAssert.Contains("收摊后",SummerStory.ExplorationJournal(State));yield return Shot("ExploreG7-04-AfterTrace");
        }

        [UnityTest] public IEnumerator ExploreG7_PicnicLateOnlySeesPaperAndNeverTheOriginalConversation()
        {
            yield return ExploreQaSunday(960,"clear",false);var t=State.summerStory;
            Assert.IsFalse(t.noticedSundayTable || t.readSundayTrace || t.invited || t.attendedMeal);
            yield return Pick("readPicnicTrace");Assert.IsTrue(t.readSundayTrace);Assert.IsTrue(string.IsNullOrEmpty(t.sundayWitness));
            string text=SummerStory.ExplorationJournal(State);StringAssert.Contains("收摊后",text);StringAssert.DoesNotContain("廊柱旁",text);
            Assert.IsFalse(t.noticedSundayTable||t.seatWaited||t.attendedMeal||t.inPhoto||t.sawLatch);
        }

        [UnityTest] public IEnumerator ExploreG7_PasserCanAskToJoinWithoutInventingASaturdayPromise()
        {
            yield return ExploreQaSunday(660,"clear",false);var t=State.summerStory;
            yield return Pick("askPicnic","sit");Assert.IsTrue(t.attendedMeal);Assert.IsFalse(t.invited||t.joinedPlan||t.seatWaited);
            Assert.IsFalse(t.readSundayTrace||t.photoTaken);StringAssert.Contains("午饭",SummerStory.SundayRecord(t));
            yield return Shot("ExploreG7-05-JoinInPerson");
        }

        [UnityTest] public IEnumerator ExploreG7_InvitedAttendanceAndMissingTheSeatAreDifferent()
        {
            yield return ExploreQaSunday(660,"clear",true);var t=State.summerStory;
            Assert.IsTrue(t.invited && t.joinedPlan);yield return Pick("seat","sit");
            Assert.IsTrue(t.attendedMeal);Assert.IsFalse(t.seatWaited||t.inPhoto);
            yield return ExploreQaClose();
            // New real run. Leave the bench without choosing to sit or interact with a friend.
            yield return ReleaseIsolatedStorySession();yield return ExploreQaSunday(660,"clear",true);t=State.summerStory;yield return ExploreQaClose();
            yield return ExploreQaE("summer_lane");yield return Until(()=>!t.outdoor && !SceneTransitionManager.HasActiveTransition,"back on old street");yield return Arrive(Street);
            yield return ExploreQaE("summer_home");yield return Pick("next","advance");yield return Arrive(Study);
            Assert.IsTrue(t.invited && t.joinedPlan && t.seatWaited);Assert.IsFalse(t.attendedMeal||t.inPhoto||t.sawLatch||t.sandwichesMade);
            StringAssert.Contains("没去",SummerStory.SundayRecord(t));
        }

        [UnityTest] public IEnumerator ExploreG7_OldPhotoRidgeLearnAtHomeThenReturnForExactlyOneNewLayer()
        {
            yield return FourOpen(); yield return ExploreQaOut();
            yield return ExploreQaE("summer_hill");yield return Until(()=>State.summerStory.outdoor && !SceneTransitionManager.HasActiveTransition,"hill entrance");yield return Arrive(Street);
            yield return ExploreQaE("summer_view");yield return ExploreQaClose();Assert.IsTrue(State.summerStory.viewpointSeen);
            yield return ExploreQaE("summer_lane");yield return Until(()=>!State.summerStory.outdoor && !SceneTransitionManager.HasActiveTransition,"left hill");yield return Arrive(Street);
            yield return ExploreQaE("summer_shop");yield return Pick("askTruck");yield return ExploreQaClose();
            yield return ExploreQaE("summer_girl");yield return Pick("tell","later");yield return ExploreQaClose();
            yield return ExploreQaE("summer_home");yield return Pick("next","advance");yield return Arrive(Study);
            yield return ExploreQaOut();yield return ExploreQaE("summer_girl");yield return Pick("photo","photoTools","traceRidge");yield return ExploreQaClose();
            var t=State.summerStory;Assert.IsTrue(t.sketchedRidge);Assert.IsFalse(t.sketchedEave||SummerChallenge.Knows(State,"split"));
            yield return ExploreQaBack(600);
            yield return WalkTo(Desk); yield return Pick("other","family","famStrip","famHand","famAlign");yield return ExploreQaClose();
            Assert.IsTrue(SummerChallenge.Knows(State,"split"));StringAssert.Contains("单独描在", SummerStory.ExplorationJournal(State));
            yield return ExploreQaOut();yield return ExploreQaE("summer_girl");
            int e=State.playerState.energy,a=State.timeActionState.currentActionPoints;int first=State.summerChallenge.learned.Single(x=>x.id=="feature").Proficiency;
            int split=State.summerChallenge.learned.Single(x=>x.id=="split").Proficiency;
            var held=SummerPossessions.Held(State).Select(x=>x.Key+":"+x.Count).ToArray();
            yield return Pick("photoTools");yield return Shot("ExploreG7-06-NewPhotoIdea");yield return ExploreQaClose();
            Assert.IsFalse(t.sketchedEave);yield return ExploreQaE("summer_girl");yield return Pick("photoTools","addEave");
            Assert.IsTrue(t.sketchedEave);Assert.IsFalse(t.observedRoof||t.foundTogether||t.printOverlay);
            StringAssert.Contains("两张纸上",SummerStory.ExplorationJournal(State));yield return Shot("ExploreG7-07-TwoOutlines");
            yield return ExploreQaClose();yield return ExploreQaE("summer_girl");CollectionAssert.DoesNotContain(ExploreQaChoices(),"photoTools");
            Assert.AreEqual(first,State.summerChallenge.learned.Single(x=>x.id=="feature").Proficiency);
            Assert.AreEqual(split+1,State.summerChallenge.learned.Single(x=>x.id=="split").Proficiency);
            CollectionAssert.AreEquivalent(new[]{"photo_outline:feature","photo_outline:split"},t.explorationUses.Where(x=>x.StartsWith("photo_outline:")).ToArray());
            Assert.AreEqual(e,State.playerState.energy);Assert.AreEqual(a,State.timeActionState.currentActionPoints);
            CollectionAssert.AreEqual(held,SummerPossessions.Held(State).Select(x=>x.Key+":"+x.Count).ToArray());
        }

        [UnityTest] public IEnumerator ExploreG7_HomeSettlementIsOnePerDayUsesLastJourney()
        {
            yield return FourOpen(); yield return ExploreQaOut();yield return ExploreQaBack(19*60+10);
            var t=State.summerStory;Assert.IsTrue(t.lateHome);Assert.AreEqual(1,t.lateReturns);yield return Until(()=> GameToastView.Instance && FourText(GameToastView.Instance.transform).Contains("下次要晚回来"),"real greeting on the first entrance");yield return Shot("ExploreG7-HomeArrival");
            yield return ExploreQaOut();yield return ExploreQaBack(19*60+20);
            Assert.AreEqual(1,t.lateReturns,"two returns are still one late day");
            yield return WalkTo(Desk);yield return Pick("other","family");yield return Shot("ExploreG7-08-HomeAtNight");yield return ExploreQaClose();
            yield return ExploreQaNext();Assert.AreEqual(2,t.day);
            yield return ExploreQaOut();yield return ExploreQaBack(19*60+5);Assert.AreEqual(2,t.lateReturns,"two days can count twice");
            yield return ExploreQaNext(); Assert.AreEqual(3,t.day);t.minuteOfDay=8*60;
            yield return WalkTo(Desk);yield return Pick("other","family","famTell");yield return ExploreQaClose();Assert.AreEqual(t.day,t.reportedDay);
            yield return ExploreQaOut();yield return ExploreQaBack(9*60+10);Assert.AreEqual(1,t.lateReturns);
            yield return ExploreQaOut();yield return ExploreQaBack(9*60+20);Assert.AreEqual(1,t.lateReturns);
            yield return ExplorationRestore();t=State.summerStory;Assert.AreEqual(1,t.lateReturns);
            yield return ExploreQaOut();yield return ExploreQaBack(20*60+12);Assert.AreEqual(3,t.lateReturns,"later return replaces the provisional early credit; two prior late days + one late day");
            Assert.IsTrue(t.lateHome);Assert.IsFalse(t.shelteredLate);
        }

        [UnityTest] public IEnumerator ExploreG7_RealShelterWaitAndNightNoFalseExcuse()
        {
            yield return ExploreQaSunday(16*60+54,"shower",false);var t=State.summerStory;
            yield return Pick("waitRoofHome");yield return Arrive(Study);Assert.AreEqual(17*60,t.actualRoofWaitUntil);
            Assert.IsFalse(t.lateHome||t.shelteredLate,"actually sheltered, not a late trip");
            yield return ExploreQaOut();
            yield return ExploreQaE("summer_shelter");yield return Until(()=>t.outdoor && !SceneTransitionManager.HasActiveTransition,"park picnic");yield return Arrive(Street);
            t.minuteOfDay=21*60+30;yield return ExploreQaE("summer_picnic");CollectionAssert.DoesNotContain(ExploreQaChoices(),"waitRoofHome");
            yield return ExploreQaClose();yield return ExploreQaE("summer_lane");yield return Until(()=>!t.outdoor && !SceneTransitionManager.HasActiveTransition,"late street");yield return Arrive(Street);
            yield return ExploreQaBack(21*60+30);Assert.IsTrue(t.lateHome);Assert.IsFalse(t.shelteredLate,"previous afternoon cannot excuse a night trip");Assert.AreEqual(1,t.lateReturns);
        }
        [UnityTest] public IEnumerator ExploreG7_LeavingTheRainMealEarlyCannotExcuseTheNightReturn()
        {
            yield return ExploreQaSunday(660,"shower",true);var t=State.summerStory;
            yield return Pick("seat","sit");
            Assert.AreEqual("picnic",t.rain);Assert.IsFalse(t.attendedMeal||t.leftEarly);
            yield return ExploreQaClose();
            yield return ExploreQaE("summer_lane"); yield return Pick("leaveBench");
            yield return Until(()=>!t.outdoor && !SceneTransitionManager.HasActiveTransition,"left meal and stepped into old street");yield return Arrive(Street);
            Assert.IsTrue(t.leftEarly);Assert.IsFalse(t.attendedMeal);
            yield return ExploreQaBack(21*60+30);Assert.IsTrue(t.lateHome);Assert.IsFalse(t.shelteredLate);Assert.AreEqual(1,t.lateReturns);
        }
    }
}
#endif
