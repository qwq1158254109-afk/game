#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static readonly string[] OldStreetG7Anchors = {
            "summer_home","summer_school_walk","summer_counter_outside","summer_shop","summer_girl",
            "summer_comic","summer_ball","summer_lot","summer_brick","summer_clap","summer_gap",
            "summer_shelter","summer_hill","summer_bike"
        };

        // A geometry-only flood complements the physical loop below. Uses the actual
        // blocking colliders and the same nearest-target resolver as the live E key.
        static void OldStreetG7Reachable()
        {
            Physics2D.SyncTransforms();
            var p = Map().playerController;
            var box = p.bodyCollider.bounds;
            Vector2 start = p.transform.position;
            Vector2 offset = (Vector2)box.center - start;
            var possible = new HashSet<string>();
            var seen = new HashSet<Vector2Int>();
            var visit = new Queue<Vector2Int>();
            var ray = new List<Collider2D>(10);
            var filter = new ContactFilter2D { useTriggers = false };
            var axis = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            visit.Enqueue(Vector2Int.zero);
            float minX = start.x, maxX = start.x;
            while(visit.Count > 0)
            {
                var cell = visit.Dequeue();
                if(!seen.Add(cell) || Mathf.Abs(cell.x)>104 || Mathf.Abs(cell.y)>76) continue;
                Vector2 at = start + (Vector2)cell * .25f;
                if(p.ClampMovePosition(at) != at) continue;
                Physics2D.OverlapBox(at + offset, (Vector2)box.size*.97f, 0, filter, ray);
                if(ray.Any(c => c && !c.isTrigger && c.attachedRigidbody!=p.body && !c.transform.IsChildOf(p.transform))) continue;
                minX = Mathf.Min(minX,at.x); maxX = Mathf.Max(maxX,at.x);
                var chosen = p.facingInteractor.RefreshCurrentTarget(at);
                if(chosen != null) possible.Add(chosen.interactionId);
                foreach(var step in axis) visit.Enqueue(cell+step);
            }
            p.facingInteractor.RefreshCurrentTarget(start);
            CollectionAssert.IsSubsetOf(OldStreetG7Anchors, possible, "old E points remain reachable from the real entry");
            Assert.That(384 + minX*32, Is.LessThan(-45f),"reachable floor crosses the former western wall");
            Assert.That(384 + maxX*32, Is.GreaterThan(828f),"reachable floor crosses the former eastern wall");
            TestContext.WriteLine($"Original {OldStreetG7Anchors.Length} E targets reachable; physically connected x grid {384+minX*32:F1} .. {384+maxX*32:F1}.");
        }

        // Drive native movement, explicitly without pressing E at intermediate landmarks.
        static IEnumerator OldStreetG7Walk(params (Key key, int cell)[] path)
        {
            var p=Map().playerController;
            var world = SceneManager.GetActiveScene();
            yield return ExplorationKeyboard(Walk);
            IEnumerator Walk(Keyboard keyboard)
            {
                foreach(var step in path)
                {
                    yield return Until(()=>p.canMove && !GameplayInputGate.IsBlocked,"free street floor");
                    bool x=step.key==Key.A || step.key==Key.D;
                    int facing=step.key==Key.A || step.key==Key.W ? -1 : 1;
                    float Pos()=>x ? 384 + 32*p.transform.position.x : 294 - 32*p.transform.position.y;
                    float deadline=Time.realtimeSinceStartup + 9f;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(step.key));
                    while(facing*(step.cell-Pos())>1.5f && Time.realtimeSinceStartup<deadline) yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null; yield return null;
                    Assert.That(Pos(),Is.EqualTo(step.cell).Within(7),$"Physical route step {step.key} at {p.transform.position}");
                    Assert.IsTrue(world == SceneManager.GetActiveScene(),"walking the expanded floor may not teleport");
                    TestContext.WriteLine($"Native {step.key}: {Pos():F1}/{step.cell} world {p.transform.position}");
                }
            }
        }

        // The batch GameView has its own aspect. The evidence recorder swaps to a
        // 16:9 RenderTexture synchronously; have the real camera recompute its native
        // clamp for that viewport first, then fully restore test camera state.
        static IEnumerator OldStreetG7WideShot(string name)
        {
            var control = Map().cameraController;
            var camera = control.targetCamera;
            var area = control.cameraBounds.bounds;
            var view = camera.aspect;
            float half = camera.orthographicSize * view;
            TestContext.WriteLine($"{name} play aspect {view:F3}, viewport [{camera.transform.position.x-half:F2},{camera.transform.position.x+half:F2}], world [{area.min.x:F2},{area.max.x:F2}]");
            if (2*half<=area.size.x)
            {
                Assert.That(camera.transform.position.x-half,Is.GreaterThanOrEqualTo(area.min.x-.06f));
                Assert.That(camera.transform.position.x+half,Is.LessThanOrEqualTo(area.max.x+.06f));
            }
            try
            {
                camera.aspect = 16f/9f;
                control.SnapToTarget();
                yield return Shot(name);
            }
            finally
            {
                camera.aspect = view;
                control.SnapToTarget();
            }
        }

        static Vector2 OldStreetG7Foot()
        {
            var at=Map().playerController.transform.position;
            return new Vector2(384 + 32*at.x,294 - 32*at.y);
        }

        [UnityTest]
        public IEnumerator StreetExpandG7_WalkPhysicalLoopAndRevisitOriginalGates()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("out");
            yield return Arrive(Street);
            OldStreetG7Reachable();
            string run=State.runId;
            int energy=State.playerState.energy,money=State.playerState.money,day=State.summerStory.day;
            var before=OldStreetG7Foot();
            Assert.That(before.x,Is.InRange(377f,391f));
            yield return OldStreetG7Walk((Key.D,420),(Key.W,316),(Key.D,825),(Key.W,218));
            Assert.That(OldStreetG7Foot().x,Is.GreaterThan(812f));
            yield return OldStreetG7WideShot("OldStreetG7-NewEasternLoop");
            yield return OldStreetG7Walk((Key.A,455),(Key.S,316),(Key.A,420));
            Assert.IsFalse(State.summerStory.outdoor);
            Assert.AreEqual(run,State.runId);
            Assert.IsFalse(NarrativeG7Panel);
            yield return Shot("OldStreetG7-ReturnedThroughOldGap");

            yield return FourMouse("WorldMapButton");
            yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"original world map from expanded street");
            MatchWorldMapNodes();
            Assert.IsTrue(PlaceOnMap("location_school").CanConfirm);
            Assert.IsTrue(TravelCanvas().IsCurrentLocation("location_park"));
            yield return FourMouse("WorldMapClose");
            yield return Until(()=>TravelCanvas()==null && !GameplayInputGate.IsBlocked,"back at the same street feet");

            yield return WalkTo("summer_school_walk",(Key.S,488),(Key.A,329),(Key.W,454));
            yield return Arrive("SchoolFrontGateRoom");
            Assert.IsNull(TravelCanvas(),"the physical school lane is not the map modal");
            yield return WalkTo("gate_to_world",(Key.S,417));
            yield return Arrive(Street);
            var streetReturn=OldStreetG7Foot();
            Assert.That(streetReturn.x,Is.EqualTo(388).Within(4),"original school return spot");
            Assert.That(streetReturn.y,Is.EqualTo(431).Within(4));

            yield return WalkTo("summer_shop",(Key.W,324),(Key.A,261),(Key.W,258),(Key.A,140),(Key.W,232));
            NarrativeG7Offer("elderRoom","让");
            yield return NarrativeG7Close();
            // Original demonstration starts outside IceBox collision at y244; approach that aisle with the real keyboard.
            yield return WalkTo("summer_counter_outside",(Key.S,245),(Key.A,73));
            yield return OldStreetG7VerifyLiveCounter(money);
            yield return OldStreetG7WestAndHome(run, day, money, energy);
        }

        static IEnumerator OldStreetG7VerifyLiveCounter(int money)
        {
            var shop=Map().shopView;
            Assert.IsTrue(shop?.panelRoot?.activeInHierarchy==true,"the actual old freezer opens its shop page");
            // Last ice is a SpriteRenderer in the historical separate room, never a
            // dependency of the real outdoor purchase page or its existing stock.
            CollectionAssert.AreEqual(new[] { "冰棍", "橘子汽水", "山楂片" }, shop.stockItems.Select(x => x.displayName).ToArray());
            var item=shop.stockItems[0];
            Assert.AreEqual("冰棍",item.displayName);
            Assert.AreEqual(1,item.price);
            yield return Press("CloseButton");
            yield return Until(()=>!GameplayInputGate.IsBlocked, "return without purchase");
            Assert.AreEqual(money,State.playerState.money);
        }

        [UnityTest]
        public IEnumerator StreetExpandG7_WestShedReturnsToItsOwnDoorAndOriginalHome()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("out");
            yield return Arrive(Street);
            string run=State.runId;
            int day=State.summerStory.day,money=State.playerState.money,energy=State.playerState.energy;
            yield return OldStreetG7Walk((Key.W,418),(Key.A,205),(Key.A,73),(Key.W,393));
            yield return OldStreetG7WestAndHome(run, day, money, energy);
        }

        static IEnumerator OldStreetG7WestAndHome(string run,int day,int money,int energy)
        {
            // The western shop lane actually crosses the former edge. Entering its new
            // physical shed must take and return by this entrance, not the old road sign.
            yield return OldStreetG7Walk((Key.S,393),(Key.A,-42),(Key.W,365),(Key.A,-78),(Key.W,294),(Key.D,-57));
            Assert.That(OldStreetG7Foot().x,Is.LessThan(-45f));
            var west=Map().playerController.facingInteractor.RefreshCurrentTarget(Map().playerController.transform.position);
            Assert.IsNotNull(west,"the new physical shed, not just a painted prop");
            Assert.AreEqual("summer_bike",west.interactionId);
            yield return OldStreetG7WideShot("OldStreetG7-NewWesternRepair");
            yield return WalkTo(west.interactionId);
            yield return Until(()=>State.summerStory.outdoor && State.summerStory.outdoorEntry=="park_bike_west" &&
                !SceneTransitionManager.HasActiveTransition, "west shed opens the existing repair district");
            yield return Arrive(Street);
            yield return WalkTo("summer_lane",(Key.D,384),(Key.S,481));
            yield return Until(()=>!State.summerStory.outdoor && !SceneTransitionManager.HasActiveTransition,"back from the real west shed");
            yield return Arrive(Street);
            Assert.That(OldStreetG7Foot().x,Is.EqualTo(-42).Within(4),"western entrance may not return to the old central sign");
            Assert.That(OldStreetG7Foot().y,Is.EqualTo(306).Within(4));

            yield return WalkTo("summer_shelter",(Key.S,418),(Key.D,205),(Key.D,455),(Key.W,218),(Key.D,671));
            yield return Until(()=>State.summerStory.outdoor && State.summerStory.outdoorEntry=="park_picnic" &&
                !SceneTransitionManager.HasActiveTransition,"the actual long arcade path enters old picnic hillside");
            yield return Arrive(Street);
            Assert.AreEqual("望城坡",Map().displayName);
            yield return WalkTo("summer_lane",(Key.S,481),(Key.A,384));
            yield return Until(()=>!State.summerStory.outdoor && !SceneTransitionManager.HasActiveTransition,"back from the arcade");
            yield return Arrive(Street);

            var laneReturn=OldStreetG7Foot();
            Assert.That(laneReturn.x,Is.EqualTo(635).Within(4));
            Assert.That(laneReturn.y,Is.EqualTo(217).Within(4));
            yield return WalkTo("summer_home",(Key.A,455),(Key.S,477),(Key.A,384));
            Assert.AreEqual("回家的路",NarrativeG7Text("SpeakerName"));
            yield return NarrativeG7Pick("goHome");
            yield return Arrive(Study);
            Assert.AreEqual(run,State.runId);
            Assert.AreEqual(day,State.summerStory.day);
            Assert.AreEqual(money,State.playerState.money);
            Assert.AreEqual(energy,State.playerState.energy);
        }

        [UnityTest]
        public IEnumerator StreetExpandG7_NewEasternLaneDoesNotBypassCourtClosure()
        {
            yield return NarrativeG7OpenAfterBedside();
            NarrativeG7SetBoundary(3,900,"clear");
            yield return NarrativeG7Street();
            Assert.IsTrue(StreetSprite("Gate closed").enabled);
            yield return OldStreetG7Walk((Key.D,420),(Key.W,316),(Key.D,825),(Key.S,390));
            yield return ExplorationKeyboard(HoldWest);
            var foot=OldStreetG7Foot();
            Assert.That(foot.x,Is.InRange(755.5f,800f),"the character reaches, but cannot cross, the east fence");
            Assert.That(foot.y,Is.EqualTo(390).Within(7));
            Assert.IsTrue(StreetSprite("Gate closed").enabled);
            TestContext.WriteLine("Native key held west from x825 meets the east court fence at "+foot);
            IEnumerator HoldWest(Keyboard k)
            {
                InputSystem.QueueStateEvent(k,new KeyboardState(Key.A));
                yield return new WaitForSecondsRealtime(2.4f);
                InputSystem.QueueStateEvent(k,new KeyboardState());
                yield return null; yield return null;
            }
        }
    }
}
#endif
