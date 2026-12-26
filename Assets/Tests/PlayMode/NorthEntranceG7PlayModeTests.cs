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
        const string NorthG7Pilot = "NorthGate Visual Pilot";
        const string NorthG7Effects = "L4 - shade and soft ground detail";
        const string NorthG7Hard = "L5 - architecture and tree/Hard-Base - anchors, no new colliders";
        const string NorthG7Soft = "L5 - architecture and tree/Soft-Top - removable canopies";

        static Collider2D NorthG7Footprint(string exactName)
        {
            var owner = GameObject.Find(exactName);
            Assert.NotNull(owner, "Original north footprint missing: " + exactName);
            var collider = owner.GetComponent<Collider2D>();
            Assert.That(collider && collider.isActiveAndEnabled && !collider.isTrigger, Is.True,
                "Geometry proof needs a live blocking collider: " + exactName);
            Assert.That(owner.scene, Is.EqualTo(Map().gameObject.scene));
            return collider;
        }

        [UnityTest]
        public IEnumerator NorthEntranceG7_LiveSamePoseLayersRoutesAndDepth()
        {
            // Start from the actual title and approved chapter route. The fixture refuses
            // to boot outside the batch test profile before the first save can be made.
            yield return NarrativeG7Entry();
            yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar", GrowthRelay.Preview, GrowthRelay.Advance);
            yield return NarrativeG7Close();
            yield return ViewWorldMap();
            Assert.True(PlaceOnMap("location_school").CanConfirm);
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name);
            yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(CampusFrontGate.BuildingDoor);
            yield return Arrive(CampusSchoolWalk.Corridor);
            yield return FieldReviewMoveTo(FieldReviewHallDoor, 900, true);
            yield return Arrive(CampusSchoolWalk.Field);
            Vector2 spawn = FieldReviewLanding();
            var player = Map().playerController;
            string runId = State.runId;

            var pilot = GameObject.Find(NorthG7Pilot);
            Assert.NotNull(pilot, "North render must use the real scene pilot, not an external concept.");
            Assert.That(pilot.scene, Is.EqualTo(Map().gameObject.scene));
            Assert.That(pilot.transform.parent.name, Is.EqualTo("Playground Layout"));
            var effects = pilot.transform.Find(NorthG7Effects);
            var hard = pilot.transform.Find(NorthG7Hard);
            var soft = pilot.transform.Find(NorthG7Soft);
            Assert.NotNull(effects, NorthG7Effects);
            Assert.NotNull(hard, NorthG7Hard);
            Assert.NotNull(soft, NorthG7Soft);
            Assert.That(effects.GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled && r.sprite), Is.True,
                "There must be a visible effect layer to remove.");
            Assert.That(hard.GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled && r.sprite), Is.True);
            var top = soft.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite).ToArray();
            Assert.That(top, Is.Not.Empty);
            foreach (var sprite in pilot.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite))
            {
                Assert.That(sprite.sprite.pixelsPerUnit, Is.EqualTo(64f), sprite.name);
                Assert.That(sprite.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), sprite.name);
            }

            var left = NorthG7Footprint("Entrance west wing");
            var right = NorthG7Footprint("Entrance east wing");
            var cap = NorthG7Footprint("Upper stair wall");
            var trunk = NorthG7Footprint("North shade tree trunk");
            var original = new[] {left, right, cap, trunk, NorthG7Footprint("Stand front"), NorthG7Footprint("North boundary foot")};
            var originalBounds = original.Select(c => c.bounds).ToArray();
            var returnTarget = FieldReviewTarget(FieldReviewExit);
            float doorway = right.bounds.min.x - left.bounds.max.x;
            Assert.That(doorway, Is.GreaterThan(player.bodyCollider.bounds.size.x + .8f),
                "Existing body must fit with space beyond the width of the sprite silhouette.");
            Assert.That(returnTarget.transform.position.x, Is.InRange(left.bounds.max.x, right.bounds.min.x));
            soft.gameObject.SetActive(false);
            try
            {
                Assert.That(hard.gameObject.activeInHierarchy, Is.True, "Changing roof/canopy must not remove the hard base.");
                for (int i = 0; i < original.Length; ++i)
                    Assert.That(original[i].bounds, Is.EqualTo(originalBounds[i]), original[i].name);
                Assert.That(returnTarget.isActiveAndEnabled, Is.True);
            }
            finally { soft.gameObject.SetActive(true); }

            TestContext.WriteLine($"North G7: actual gate gap={doorway:F2}, player body={player.bodyCollider.bounds.size.x:F2}, unchanged anchor={returnTarget.transform.position}.");
            yield return NorthG7Triptych(spawn, effects.gameObject, original, returnTarget.transform.position,
                FieldReviewTarget(GrowthRelay.Zone).transform.position);

            float entered = Time.time;
            yield return FieldReviewMoveTo(GrowthRelay.Zone, 600, true);
            TestContext.WriteLine($"North G7: ordinary keyboard from entry to relay={Time.time - entered:F2}s.");
            Assert.That(Time.time - entered, Is.LessThanOrEqualTo(10.05f));
            yield return Until(() => NarrativeG7Panel, "original real-E relay opens from the north straight");
            yield return NarrativeG7Close();
            yield return FieldReviewShot("NorthEntranceG7-04-NorthStraight-HUD");

            var canopy = top.SingleOrDefault(r => r.name.ToLowerInvariant().Contains("tree") ||
                r.name.ToLowerInvariant().Contains("tree canopy") || r.name.ToLowerInvariant().Contains("treecanopy"));
            Assert.NotNull(canopy, "The independent sorting probe needs the removable north tree sprite.");
            Assert.That(canopy.sortingLayerID, Is.EqualTo(player.spriteRenderer.sortingLayerID),
                "Crossing a tree footline requires a shared sorting layer.");
            yield return FieldReviewRoute(keys => NorthG7WalkTreeAndReturn(keys, spawn, trunk, canopy, returnTarget));

            yield return Arrive(CampusSchoolWalk.Corridor);
            Assert.That(Vector2.Distance(Map().playerController.transform.position, new Vector2(8.1f, 1f)), Is.LessThan(.10f));
            Assert.That(Map().playerController.FacingDirection, Is.EqualTo(Vector2.left));
            Assert.That(State.runId, Is.EqualTo(runId));
            StringAssert.Contains("PauseBatchTests", GameApplicationRuntime.Instance.SaveDirectory);
        }

        static IEnumerator NorthG7WalkTreeAndReturn(Keyboard keys, Vector2 spawn, Collider2D trunk,
            SpriteRenderer canopy, MapInteractionTarget returnTarget)
        {
            var p = Map().playerController;
            var trunkArea = trunk.bounds;
            float footFromRoot = p.bodyCollider.bounds.min.y - p.transform.position.y;
            float x = trunkArea.center.x;
            float front = trunkArea.min.y - p.bodyCollider.bounds.size.y - .36f - footFromRoot;
            float behind = trunkArea.max.y + .48f - footFromRoot;
            float side = trunkArea.max.x + p.bodyCollider.bounds.extents.x + .9f;
            yield return FieldReviewWalk(keys, new Vector2(spawn.x, 9.9f), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(x, 9.9f), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(x, front), budget:600);
            Assert.That(p.bodyCollider.bounds.min.y, Is.LessThan(trunkArea.min.y));
            Assert.That(p.spriteRenderer.sortingOrder, Is.GreaterThan(canopy.sortingOrder), "Front of northern tree");
            TestContext.WriteLine($"North G7: front tree foot={p.bodyCollider.bounds.min.y:F2}, player/tree={p.spriteRenderer.sortingOrder}/{canopy.sortingOrder}.");
            yield return FieldReviewShot("NorthEntranceG7-05-TreeFront-HUD");

            yield return FieldReviewWalk(keys, new Vector2(side, front), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(side, behind), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(x, behind), budget:600);
            Assert.That(p.bodyCollider.bounds.min.y, Is.GreaterThan(trunkArea.max.y));
            Assert.That(p.spriteRenderer.sortingOrder, Is.LessThan(canopy.sortingOrder), "Behind northern tree");
            TestContext.WriteLine($"North G7: behind tree foot={p.bodyCollider.bounds.min.y:F2}, player/tree={p.spriteRenderer.sortingOrder}/{canopy.sortingOrder}.");
            yield return FieldReviewShot("NorthEntranceG7-06-TreeBehind-HUD");

            yield return FieldReviewWalk(keys, new Vector2(side, behind), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(side, 11.6f), budget:600);
            yield return FieldReviewWalk(keys, new Vector2(spawn.x, 11.6f), budget:600);
            yield return FieldReviewWalk(keys, returnTarget.transform.position, FieldReviewExit, 600);
            Assert.True(FieldReviewFocused(FieldReviewExit));
            yield return TapExploration(keys, Key.E);
        }

        static IEnumerator NorthG7Triptych(Vector2 spawn, GameObject effects,
            Collider2D[] blockers, Vector2 door, Vector2 relay)
        {
            var rig = Map().cameraController;
            var camera = rig.targetCamera;
            camera.aspect = 16f/9f;
            rig.SnapToTarget();
            var cameraAt = camera.transform.position;
            var pilotActive = effects.activeSelf;
            Assert.True(pilotActive);
            GameObject overlay = null;
            try
            {
                Assert.Greater(camera.WorldToViewportPoint(SchoolFieldLayout.CourtEntrance).x, 1.02f);
                yield return CampusWeekPresentationCapturePlayModeTests.Record("NorthEntranceG7-01-Full-HUD", .08f);
                effects.SetActive(false);
                Assert.False(effects.activeInHierarchy);
                yield return CampusWeekPresentationCapturePlayModeTests.Record("NorthEntranceG7-02-NoEffects-HUD", .08f);
                overlay = new GameObject("North G7 QA only", typeof(RectTransform), typeof(Canvas));
                var canvas = overlay.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 27900;
                var fill = new Color(.78f,.19f,.10f,.30f);
                foreach (var block in blockers)
                {
                    var bounds = block.bounds;
                    Vector2 lo = camera.WorldToViewportPoint(bounds.min);
                    Vector2 hi = camera.WorldToViewportPoint(bounds.max);
                    NorthG7Mark(canvas, block.name, lo, hi, fill);
                }
                // Marks are sampled from actual scene roots. These three diamonds/squares
                // mark locations, not guessed line corridors or interaction hitboxes.
                NorthG7Point(canvas, camera, "Live return target", door, new Color(1f,.67f,.15f,.90f));
                NorthG7Point(canvas, camera, "True arrival", spawn, new Color(.26f,.86f,.95f,.90f));
                NorthG7Point(canvas, camera, "True exchange target", relay, new Color(.20f,.9f,.37f,.90f));
                yield return CampusWeekPresentationCapturePlayModeTests.Record("NorthEntranceG7-03-L0Overlay-HUD", .08f);
                Assert.That(Vector2.Distance(Map().playerController.transform.position, spawn), Is.LessThan(.02f));
                Assert.That(Vector3.Distance(camera.transform.position, cameraAt), Is.LessThan(.05f));
                TestContext.WriteLine("North G7 same pose: red=live blocker bounds, amber=return target, cyan=arrival root, green=relay target.");
            }
            finally
            {
                if (overlay)
                {
                    overlay.SetActive(false);
                    Object.Destroy(overlay);
                }
                effects.SetActive(pilotActive);
                camera.ResetAspect();
                rig.SnapToTarget();
            }
        }

        static void NorthG7Point(Canvas canvas, Camera camera, string name, Vector2 world, Color color)
        {
            Vector2 v = camera.WorldToViewportPoint(world);
            var radius = new Vector2(.005f, .009f);
            NorthG7Mark(canvas, name, v - radius, v + radius, color);
        }

        static void NorthG7Mark(Canvas canvas, string name, Vector2 lo, Vector2 hi, Color color)
        {
            lo = Vector2.Max(lo, Vector2.zero);
            hi = Vector2.Min(hi, Vector2.one);
            if (hi.x <= lo.x || hi.y <= lo.y) return;
            var entry = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = entry.GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = lo; rect.anchorMax = hi;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = entry.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
#endif