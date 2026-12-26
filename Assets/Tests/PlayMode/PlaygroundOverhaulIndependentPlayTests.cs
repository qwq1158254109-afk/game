#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        const string FieldReviewEntry = "field_from_corridor";
        const string FieldReviewExit = "field_to_corridor";
        const string FieldReviewHallDoor = "corridor_to_field";
        static MapInteractionTarget FieldReviewTarget(string id) =>
            Map().interactionTargets.Single(t => t && t.isActiveAndEnabled && t.interactionId == id);

        static bool FieldReviewFocused(string id)
        {
            var p = Map().playerController;
            return p.facingInteractor.RefreshCurrentTarget(p.transform.position)?.interactionId == id;
        }

        // Dispatch real Input System WASD, letting the player rigidbody and scene collision
        // decide movement. After the corridor spawn there is no teleport/fixture movement.
        static IEnumerator FieldReviewWalk(Keyboard keys, Vector2 destination, string stopAt = null,
            int budget = 1800)
        {
            var player = Map().playerController;
            string last = "";
            bool reached = false;
            try
            {
                for (int frame = 0; frame < budget; ++frame)
                {
                    Assert.AreSame(player, Map().playerController);
                    Vector2 remaining = destination - (Vector2)player.transform.position;
                    if (stopAt != null ? FieldReviewFocused(stopAt) : remaining.sqrMagnitude < .033f)
                    { reached = true; break; }
                    var input = new System.Collections.Generic.List<Key>(2);
                    // A slight alignment deadzone avoids a border overshoot when moving diagonally.
                    if (Mathf.Abs(remaining.x) > .07f) input.Add(remaining.x > 0 ? Key.D : Key.A);
                    if (Mathf.Abs(remaining.y) > .07f) input.Add(remaining.y > 0 ? Key.W : Key.S);
                    string command = string.Join("+", input);
                    if (command != last)
                    {
                        last = command;
                        InputSystem.QueueStateEvent(keys, new KeyboardState(input.ToArray()));
                    }
                    yield return null;
                }
            }
            finally { InputSystem.QueueStateEvent(keys, new KeyboardState()); }
            yield return null;
            Assert.True(reached,
                $"Physical path did not reach {stopAt ?? destination.ToString()} from input. Ended at {player.transform.position}, focused {player.facingInteractor.RefreshCurrentTarget(player.transform.position)?.interactionId}");
        }

        static IEnumerator FieldReviewRoute(System.Func<Keyboard, IEnumerator> actions)
        {
            float oldStep = Time.captureDeltaTime;
            try
            {
                // Run the ordinary controller with a fixed frame cadence when Unity is hidden.
                Time.captureDeltaTime = 1f / 60f;
                yield return ExplorationKeyboard(actions);
            }
            finally { Time.captureDeltaTime = oldStep; }
        }

        static IEnumerator FieldReviewMoveTo(string id, int maxFrames = 1800, bool press = false)
        {
            var t = FieldReviewTarget(id);
            Vector2 point = t.transform.position;
            yield return FieldReviewRoute(k => FieldReviewMoveToInput(k, point, id, maxFrames, press));
        }

        static IEnumerator FieldReviewMoveToInput(Keyboard k, Vector2 point, string id, int maxFrames, bool press)
        {
            yield return FieldReviewWalk(k, point, id, maxFrames);
            if (press) yield return TapExploration(k, Key.E);
        }

        static IEnumerator FieldReviewShot(string id)
        {
            var rig = Map().cameraController;
            var cam = rig.targetCamera;
            Assert.NotNull(cam);
            // The screenshot renderer switches both output sizes to 16:9 in the same
            // frame. Match the game camera's clamp to that aspect BEFORE rendering.
            // Otherwise a narrower batch GameView position can show past the east edge.
            cam.aspect = 16f / 9f;
            rig.SnapToTarget();
            try
            {
                if (id == "FieldReview-01-NorthGate")
                    Assert.Greater(cam.WorldToViewportPoint(SchoolFieldLayout.CourtEntrance).x, 1.02f,
                        "first capture at the player aspect does not reveal the east entrance");
                Bounds world = rig.cameraBounds.bounds;
                var center = cam.transform.position;
                float height = cam.orthographicSize;
                float width = height * cam.aspect;
                Assert.That(center.x - width, Is.GreaterThanOrEqualTo(world.min.x - .08f), "west edge fits");
                Assert.That(center.x + width, Is.LessThanOrEqualTo(world.max.x + .08f), "east edge fits");
                Assert.That(center.y - height, Is.GreaterThanOrEqualTo(world.min.y - .08f), "south edge fits");
                Assert.That(center.y + height, Is.LessThanOrEqualTo(world.max.y + .08f), "north edge fits");
                yield return CampusWeekPresentationCapturePlayModeTests.Record(id);
            }
            finally
            {
                cam.ResetAspect();
                rig.SnapToTarget();
            }
        }

        static Vector2 FieldReviewLanding()
        {
            var p = Map().playerController;
            var gate = FieldReviewTarget(FieldReviewExit);
            var spawns = UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>()
                .Where(x => x.gameObject.scene == Map().gameObject.scene && x.spawnPointId == FieldReviewEntry).ToArray();
            Assert.That(spawns.Length, Is.EqualTo(1), "north gate must not have duplicate legacy spawn IDs");
            Assert.That(Vector2.Distance(p.transform.position, spawns[0].transform.position), Is.LessThan(.18f));
            Assert.That(p.transform.position.y, Is.LessThan(gate.transform.position.y - .9f));
            Assert.That(p.FacingDirection, Is.EqualTo(Vector2.down), "every entrance faces into the playground");
            Assert.False(gate.CanSelect(p.transform.position, p.FacingDirection), "spawn point may not preselect Return");
            Assert.That(State.locationState.currentLocationId, Is.EqualTo("location_school"));
            TestContext.WriteLine($"North entry {p.transform.position}, gate {gate.transform.position}");
            return p.transform.position;
        }

        [UnityTest] public IEnumerator PlaygroundOverhaulIndependentNorthGateCentralSpaceAndEastReveal()
        {
            yield return NarrativeG7Entry();
            yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar", GrowthRelay.Preview, GrowthRelay.Advance);
            yield return NarrativeG7Close();
            yield return ViewWorldMap();
            Assert.True(PlaceOnMap("location_school").CanConfirm);
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name);
            yield return Arrive(CampusFrontGate.SceneName);
            // Use the standard E target helper for the school facade; the measured foot route starts in the corridor.
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);
            yield return Arrive(CampusSchoolWalk.Corridor);
            yield return FieldReviewMoveTo(FieldReviewHallDoor, 900, true);
            yield return Arrive(CampusSchoolWalk.Field);
            var north = FieldReviewLanding();
            var cam = Map().cameraController.GetComponent<Camera>();
            Assert.NotNull(cam);
            var eastCourtPoint = FieldReviewTarget("field_practice_east").transform.position;
            var eastEntrance = SchoolFieldLayout.CourtEntrance;
            var finish = FieldReviewTarget(GrowthRelay.Line).transform.position;
            var exchange = FieldReviewTarget(GrowthRelay.Zone).transform.position;
            Assert.That(finish.x, Is.GreaterThan(exchange.x + 5));
            Assert.That(Mathf.Abs(finish.y - exchange.y), Is.LessThan(1.5f), "exchange and finish are on the same north straight");
            Assert.Greater(cam.WorldToViewportPoint(eastEntrance).x, 1.02f,
                "the east court is not given away on first entering");
            yield return FieldReviewShot("FieldReview-01-NorthGate");

            float entered = Time.time;
            yield return FieldReviewMoveTo(GrowthRelay.Zone, 600, true);
            float toExchange = Time.time - entered;
            yield return Until(() => NarrativeG7Panel, "real field E opens the exchange");
            TestContext.WriteLine($"North gate to exchange ordinary walking: {toExchange:F2}s");
            Assert.That(toExchange, Is.LessThanOrEqualTo(10.05f));
            yield return NarrativeG7Close();
            yield return FieldReviewShot("FieldReview-02-NorthTrack");

            yield return FieldReviewRoute(k => FieldReviewToEast(k, exchange.x, eastCourtPoint));
            yield return Until(() => {
                var vp = cam.WorldToViewportPoint(eastCourtPoint);
                return vp.z > 0 && vp.x > .05f && vp.x < .95f && vp.y > .05f && vp.y < .95f;
            }, "camera follows the real player and reveals the east court");
            yield return FieldReviewShot("FieldReview-04-EastCourt");

            // Use the longer physical route through the south path, then the same
            // signed north exit. Do not replace the return with a map teleport.
            yield return FieldReviewRoute(k => FieldReviewSouthReturn(k, north));
            yield return Arrive(CampusSchoolWalk.Corridor);
            var p = Map().playerController;
            Assert.That(Vector2.Distance(p.transform.position, new Vector2(8.1f, 1)), Is.LessThan(.09f));
            Assert.That(p.FacingDirection, Is.EqualTo(Vector2.left));
            Assert.False(FieldReviewFocused(FieldReviewHallDoor));
        }

        static IEnumerator FieldReviewToEast(Keyboard k, float westX, Vector2 east)
        {
            Vector2 middle = SchoolFieldLayout.Infield;
            Vector2 entrance = SchoolFieldLayout.CourtEntrance;
            yield return FieldReviewWalk(k, new Vector2(westX, middle.y));
            yield return FieldReviewWalk(k, middle);
            yield return FieldReviewShot("FieldReview-03-CentralSpace");
            yield return FieldReviewWalk(k, new Vector2(middle.x, 11.6f));
            yield return FieldReviewWalk(k, new Vector2(entrance.x, 11.6f));
            yield return FieldReviewWalk(k, entrance);
            yield return FieldReviewWalk(k, east, "field_practice_east");
        }

        static IEnumerator FieldReviewSouthReturn(Keyboard k, Vector2 north)
        {
            float eastX = Map().player.position.x;
            // Actual openings in the east hedge and below the south fence. Root
            // coordinates leave the player's feet north of the decorative basin.
            yield return FieldReviewWalk(k, new Vector2(eastX, -5.8f));
            yield return FieldReviewWalk(k, new Vector2(35.2f, -5.8f));
            yield return FieldReviewWalk(k, new Vector2(35.2f, -12.85f));
            yield return FieldReviewWalk(k, new Vector2(5.85f, -12.85f));
            var basin = GameObject.Find("South wash basin (temporary ImageGen art)");
            Assert.IsNotNull(basin, "the south detour has a physical landmark");
            var at = Map().cameraController.targetCamera.WorldToViewportPoint(basin.transform.position);
            Assert.That(at.x, Is.InRange(.10f, .90f));
            Assert.That(at.y, Is.InRange(.10f, .90f));
            yield return FieldReviewShot("FieldReview-06-ShadedSouthReturn");
            yield return FieldReviewWalk(k, new Vector2(-34f, -12.85f));
            yield return FieldReviewWalk(k, new Vector2(-34f, 11.6f));
            yield return FieldReviewWalk(k, new Vector2(north.x, 11.6f));
            TestContext.WriteLine("East gap → south basin → west path → north gate, physical return verified");
            yield return FieldReviewWalk(k, FieldReviewTarget(FieldReviewExit).transform.position, FieldReviewExit);
            yield return TapExploration(k, Key.E);
        }

        [UnityTest] public IEnumerator PlaygroundOverhaulIndependentDailyShortcutAndPractice()
        {
            yield return DailyReviewStart("dBell");
            yield return ExploreQaE(AutumnDayLife.Gate);
            yield return NarrativeG7Pick("dField");
            yield return Arrive(CampusSchoolWalk.Field);
            FieldReviewLanding();
            float entered = Time.time;
            yield return FieldReviewMoveTo(AutumnDayLife.Wall, 900, true);
            float toPractice = Time.time - entered;
            TestContext.WriteLine($"North gate to equipment-yard ball by normal walking: {toPractice:F2}s");
            yield return Until(() => NarrativeG7Panel, "equipment-yard E opens ordinary practice");
            NarrativeG7Offer("dKick", "亲自");
            NarrativeG7Offer("dSet", "练");
            yield return FieldReviewShot("FieldReview-05-EquipmentYard");
            yield return NarrativeG7Close();
        }
    }
}
#endif