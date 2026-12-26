using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        const string Desk = "activity_home_desk_plan", Study = "HomeStudyRoomScene", Street = "ParkMapScene";
        const string Passed = "summer_home_opening_plane_passed", Read = "summer_home_opening_plane_read";
        static GameSessionState State => Map().sessionState;

        static IEnumerator Arrive(string scene)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == scene && !SceneTransitionManager.HasActiveTransition &&
                Map()?.playerController?.interactionFlowController != null && !GameplayInputGate.IsBlocked &&
                !GameApplicationRuntime.Instance.Backend.IsBusy, "arrival " + scene);
            yield return null;
            Assert.IsTrue(State.HasStoryFlag("summer_home_opening_v1"));
            Assert.IsFalse(CampusWeekV2.IsActive(State));
            Assert.AreEqual(Map().mapId, State.locationState.currentLocationId);
        }

        static IEnumerator Choose(params int[] indexes)
        {
            foreach (int i in indexes)
            {
                yield return Click("Choice" + i);
                yield return Click("Confirm");
            }
        }

        static IEnumerator Shot(string name) => CampusWeekPresentationCapturePlayModeTests.Record("Summer-" + name);

        // Flood the live scene from the spawn using the real player's collision bounds.
        // Check the same target resolver as E, not just distance to a hidden transform.
        static void StreetReachability(bool closed)
        {
            Physics2D.SyncTransforms();
            var player = Map().playerController;
            var box = player.bodyCollider.bounds;
            Vector2 start = player.transform.position;
            Vector2 offset = (Vector2)box.center - start;
            Vector2 size = box.size;
            Assert.Greater(size.x, .05f);
            var available = new HashSet<string>(Map().interactionTargets.Where(t => t != null && t.isActiveAndEnabled &&
                t.interactionId.StartsWith("summer_", StringComparison.Ordinal)).Select(t => t.interactionId));
            bool hill = State.summerStory.outdoor;
            Assert.AreEqual(hill ? 6 : 14, available.Count);
            if (!hill) CollectionAssert.AreEquivalent(new[]{"summer_home","summer_school_walk","summer_counter_outside","summer_shop",
                "summer_girl","summer_comic","summer_ball","summer_lot","summer_brick","summer_clap","summer_gap","summer_shelter","summer_hill","summer_bike"},available);
            var todo = new Queue<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            var sides = new[] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
            todo.Enqueue(Vector2Int.zero);
            bool inCourt = false;
            while (todo.Count > 0)
            {
                Vector2Int cell = todo.Dequeue();
                if (!seen.Add(cell) || Mathf.Abs(cell.x)>110 || Mathf.Abs(cell.y)>75) continue;
                Vector2 at = start + (Vector2)cell * .25f;
                if (player.ClampMovePosition(at) != at) continue;
                bool blocked = Physics2D.OverlapBoxAll(at + offset, size * .99f, 0).Any(c => !c.isTrigger &&
                    c != player.bodyCollider && c.attachedRigidbody != player.body && !c.transform.IsChildOf(player.transform));
                if (cell == Vector2Int.zero) Assert.IsFalse(blocked, "spawn inside a wall: " + start);
                if (blocked) continue;
                if (at.x > 7.2f && at.y < -3.1f) inCourt = true;
                var point = player.facingInteractor.RefreshCurrentTarget(at);
                if (point != null) available.Remove(point.interactionId);
                foreach (var step in sides) todo.Enqueue(cell + step);
            }
            player.facingInteractor.RefreshCurrentTarget(start);
            Assert.IsEmpty(available, "not reachable by player: " + string.Join(", ", available));
            if (hill)
            {
                TestContext.WriteLine($"Live hillside: 6/6 targets, spawn={start}, bounds={size}, {seen.Count} cells");
                return;
            }
            Assert.AreEqual(!closed, inCourt, "closed gate must bar the inner court, not the street");
            Assert.AreEqual(closed, StreetSprite("Gate closed").enabled);
            Assert.AreEqual(!closed, StreetSprite("Ball").enabled);
            TestContext.WriteLine($"Live street: closed={closed}, inner court={inCourt}, 14/14 targets, spawn={start}, bounds={size}");
        }

        static Transform StreetRoot => Map().GetComponent<SummerWorld>().transform.Find("ParkMapRpgRoot/Summer street");
        static SpriteRenderer StreetSprite(string name) => StreetRoot.GetComponentsInChildren<SpriteRenderer>(true)
            .Single(r => r.name == name);

        static Vector2 StreetAt(int x, int y) => new Vector2((x - 384) / 32f, (294 - y) / 32f);

        static void CheckBlueBrick(bool waiting)
        {
            var player = Map().playerController;
            var resolver = player.facingInteractor;
            var brick = Map().interactionTargets.Single(t => t && t.interactionId == "summer_brick");
            Assert.AreSame(brick, resolver.RefreshCurrentTarget(StreetAt(555, 213)));
            Assert.AreSame(brick, resolver.RefreshCurrentTarget(StreetAt(525, 213)), "west edge of original brick");
            Assert.AreEqual(waiting, resolver.RefreshCurrentTarget(StreetAt(600, 210)) == brick, "reader's feet");
            Assert.AreEqual(waiting, resolver.RefreshCurrentTarget(StreetAt(624, 210)) == brick, "beside reader");
            Assert.IsFalse(brick.CanSelect(StreetAt(555, 173), Vector2.down), "do not widen brick radius");
            Assert.IsFalse(brick.CanSelect(StreetAt(631, 210), Vector2.left), "outside reader reach");
            Assert.AreEqual("summer_shelter", resolver.RefreshCurrentTarget(StreetAt(640, 194))?.interactionId);
            Assert.AreEqual(waiting ? "按 E：在蓝砖边碰头" : "按 E：墙角的蓝砖", brick.promptText);
            resolver.RefreshCurrentTarget(player.transform.position);
            TestContext.WriteLine($"Blue brick: reader reach={waiting}, west edge preserved, shelter separate.");
        }

        static IEnumerator StreetLayers()
        {
            var light = StreetRoot.Find("L4 Sun and shade").gameObject;
            var top = StreetRoot.Find("L5 Soft tops").gameObject;
            var hard = StreetRoot.Find("L5 Hard bases").gameObject;
            var marks = StreetRoot.Find("L0 Footprints");
            Assert.AreEqual(6, top.GetComponentsInChildren<SpriteRenderer>().Count(r => r.name.EndsWith(" crown")));
            Assert.AreEqual(6, hard.GetComponentsInChildren<SpriteRenderer>().Count(r => r.name.EndsWith(" trunk")));
            Assert.IsEmpty(top.GetComponentsInChildren<Collider2D>(true));
            Assert.IsNotNull(light.transform.Find("L4 Edges"));
            Assert.IsNotNull(top.transform.Find("Terrace roofs"));
            Assert.IsNotNull(top.transform.Find("Terrace trees"));
            var sprites = StreetRoot.GetComponentsInChildren<SpriteRenderer>(true);
            long bytes = sprites.Where(r => r.sprite && r.sprite.texture).Select(r=>r.sprite.texture).Distinct()
                .Sum(tex => (long)tex.width * tex.height * 4);
            TestContext.WriteLine($"Street sprite renderers={sprites.Length}; total equivalent RGBA32={bytes / 1048576f:F1} MiB (including reused art).");
            Assert.IsTrue(StreetSprite("L4 Dapple").enabled);
            Assert.IsFalse(StreetSprite("L4 Puddles").enabled);
            Assert.IsTrue(StreetSprite("Sign").enabled && StreetSprite("Tower").enabled);
            var anchors = marks.GetComponentsInChildren<BoxCollider2D>().Select(c => c.bounds).ToArray();
            var solids = new[] { "TreeNear trunk", "Shop base", "Wall east base", "Veranda posts" }
                .Select(StreetSprite).ToArray();
            var before = solids.Select(r => r.bounds).ToArray();
            try
            {
                light.SetActive(false);
                yield return Shot("03a-no-fx");
                top.SetActive(false);
                CollectionAssert.AreEqual(anchors, marks.GetComponentsInChildren<BoxCollider2D>().Select(c => c.bounds).ToArray());
                CollectionAssert.AreEqual(before, solids.Select(r => r.bounds).ToArray());
                Assert.IsTrue(solids.All(r => r.enabled && r.gameObject.activeInHierarchy));
                yield return Shot("03b-hard-bases");
                hard.SetActive(false);
                yield return Shot("03c-ground");
            }
            finally
            {
                hard.SetActive(true);
                top.SetActive(true);
                light.SetActive(true);
            }
            // Renderer-only fixture. Exercise an occupied gate and the alternate clap position
            // without putting synthetic flags in the current session or touching its save.
            var map = Map();
            var player = map.playerController;
            var start = player.transform.position;
            var probe = new GameSessionState();
            var story = probe.summerStory;
            story.day = 3;
            try
            {
                player.TeleportTo(new Vector2(7.6875f, -3.46875f));
                SummerWorld.Refresh(map, probe);
                Assert.IsFalse(marks.Find("CourtGate").gameObject.activeSelf, "cannot lock a player in");
                player.TeleportTo(start);
                SummerWorld.Refresh(map, probe);
                Assert.IsTrue(marks.Find("CourtGate").gameObject.activeSelf);
                story.day = story.meetDay = 2;
                story.meetPlan = "blue";
                story.day = 1;
                SummerWorld.Refresh(map, probe);
                CheckBlueBrick(false);
                story.day = 2;
                story.meetPlan = "clap";
                SummerWorld.Refresh(map, probe);
                CheckBlueBrick(false);
                Assert.IsFalse(StreetSprite("Comic reader").enabled);
                story.clapAnswered = true;
                SummerWorld.Refresh(map, probe);
                var boy = StreetSprite("Comic reader");
                Assert.IsTrue(boy.enabled);
                Assert.That(boy.transform.position.x, Is.EqualTo(2.625f).Within(.01f));
                story.day = 5;
                story.rain = "picnic";
                story.delivered = true;
                SummerWorld.Refresh(map, probe);
                Assert.IsTrue(StreetSprite("Blanket").enabled);
                story.leftEarly = true;
                SummerWorld.Refresh(map, probe);
                Assert.IsFalse(StreetSprite("Blanket").enabled);
            }
            finally
            {
                player.TeleportTo(start);
                SummerWorld.Refresh(map, State);
            }
            Assert.AreEqual(1, State.summerStory.day);
            Assert.IsFalse(StreetSprite("L4 Puddles").enabled);
            TestContext.WriteLine("Layer toggles preserve footprints. Local fixtures: occupied gate, clap reply and cloth OK.");
        }

#if UNITY_EDITOR
        // Use a transient local keyboard through the production input/physics controller.
        // Floor positions are expressed on the same 768 x 512 grid as the map artwork.
        static IEnumerator StreetWalk(bool fromShop) => WalkTo(fromShop ? "summer_lot" : "summer_shop");
        static IEnumerator WalkTo(string expected, params (Key key, int cell)[] path)
        {
            var old = InputSystem.settings;
            var batch = Object.Instantiate(old);
            batch.hideFlags = HideFlags.HideAndDontSave;
            batch.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batch.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            batch.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            Keyboard keys = null;
            var player = Map().playerController;
            IEnumerator Walk(Key key, int destination)
            {
                bool horizontal = key == Key.A || key == Key.D;
                int direction = key == Key.A || key == Key.W ? -1 : 1;
                float Pos() => horizontal ? 384 + 32 * player.transform.position.x : 294 - 32 * player.transform.position.y;
                float limit = Time.realtimeSinceStartup + 8f;
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                while (direction * (destination - Pos()) > 1.5f && Time.realtimeSinceStartup < limit) yield return null;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
                yield return null;
                TestContext.WriteLine($"{key}: {Pos():F1}/{destination}; pos={player.transform.position}");
                Assert.That(Pos(), Is.EqualTo(destination).Within(9f), "Walk " + key);
            }
            try
            {
                InputSystem.settings = batch;
                keys = InputSystem.AddDevice<Keyboard>("SummerStreetKeyboard");
                if (!keys.enabled) InputSystem.EnableDevice(keys);
                keys.MakeCurrent();
                yield return Until(() => player.canMove && !GameplayInputGate.IsBlocked, "keyboard for " + expected);
                if (path.Length > 0)
                {
                    foreach (var p in path) yield return Walk(p.key, p.cell);
                    yield return new WaitForSecondsRealtime(.18f);
                    if (expected == "summer_brick")
                    {
                        var pin = StreetRoot.Find("summer_brick/Near hint");
                        Assert.IsTrue(pin.gameObject.activeInHierarchy);
                        Assert.That(pin.position.x, Is.EqualTo(StreetSprite("Comic reader").transform.position.x).Within(.01f));
                    }
                    if (expected == IceCounterTarget)
                    {
                        yield return Shot("Shopkeeper-counter-D" + State.summerStory.day);
                        var owner = player.facingInteractor.currentTarget;
                        Assert.AreEqual(IceCounterTarget, owner?.interactionId);
                        var renderer = owner.GetComponent<SpriteRenderer>();
                        var cue = owner.GetComponent<MapInteractionStateVisual>();
                        Assert.AreEqual("ShopOwnerElderIdle64", renderer.sprite.name);
                        Assert.IsTrue(cue.nearbyIndicator.activeInHierarchy, "Approaching the merchant still has a visible prompt.");
                        Assert.AreEqual(Color.white, renderer.color,
                            "Approaching the counter must not recolor the elder's skin and grey hair.");
                    }
                    else yield return Shot("08-" + expected);
                }
                else if (expected == "summer_shop")
                {
                    var crown = StreetSprite("TreeNear crown");
                    var trunk = StreetSprite("TreeNear trunk");
                    yield return Walk(Key.S, 488);
                    yield return Walk(Key.A, 355);
                    yield return new WaitForSecondsRealtime(.18f);
                    Assert.Less(crown.sortingOrder, player.spriteRenderer.sortingOrder);
                    Assert.AreEqual(1f, crown.color.a);
                    yield return Shot("03d-tree-front");
                    yield return Walk(Key.D, 390);
                    yield return Walk(Key.W, 411);
                    yield return Walk(Key.A, 355);
                    yield return new WaitForSecondsRealtime(.19f);
                    Assert.Greater(crown.sortingOrder, player.spriteRenderer.sortingOrder);
                    Assert.Less(crown.color.a, .65f);
                    Assert.AreEqual(1f, trunk.color.a);
                    TestContext.WriteLine($"Behind tree: crown={crown.color.a:F2}, trunk={trunk.color.a:F2}");
                    yield return Shot("03e-tree-back");
                    yield return Walk(Key.D, 390);
                    yield return Walk(Key.W, 324);
                    yield return Walk(Key.A, 261);
                    yield return Walk(Key.W, 258);
                    yield return Walk(Key.A, 140);
                    yield return Walk(Key.W, 232);
                    yield return Shot("03f-shop");
                }
                else if (expected == "summer_lot")
                {
                    yield return new WaitForSecondsRealtime(.2f);
                    Assert.AreEqual(1f, StreetSprite("TreeCross crown").color.a);
                    yield return Shot("03g-return");
                    yield return Walk(Key.D, 261);
                    yield return Walk(Key.S, 324);
                    yield return Walk(Key.D, 455);
                    yield return Walk(Key.W, 253);
                    yield return new WaitForSecondsRealtime(.2f);
                    Assert.AreEqual(1f, StreetSprite("Wall west").color.a);
                    Assert.AreEqual(1f, StreetSprite("Wall east").color.a);
                    yield return Shot("03h-breach");
                    yield return Walk(Key.W, 220);
                    yield return Walk(Key.D, 671);
                    yield return Walk(Key.W, 157);
                    yield return new WaitForSecondsRealtime(.25f);
                    Assert.IsFalse(StreetSprite("Tower").enabled || StreetSprite("Sign").enabled);
                    Assert.IsTrue(StreetSprite("Tower cover").enabled);
                    Assert.Less(StreetSprite("Veranda canopy").color.a, .6f);
                    Assert.AreEqual(1f, StreetSprite("Veranda posts").color.a);
                    var hint = StreetRoot.Find("summer_shelter/Near hint");
                    Assert.IsTrue(hint.gameObject.activeInHierarchy);
                    Assert.Greater(hint.position.y, player.transform.position.y + 1.25f);
                    TestContext.WriteLine("Return crown and both breach walls opaque. Canopy translucent; columns solid; marker above head.");
                    yield return Shot("03i-under-roof");
                    yield return Walk(Key.S, 222);
                    yield return Walk(Key.A, 536);
                    yield return Walk(Key.W, 140);
                    Assert.IsTrue(StreetSprite("Tower").enabled && !StreetSprite("Tower cover").enabled);
                    yield return Shot("03j-lot");
                }
                Assert.AreEqual(expected, player.facingInteractor.currentTarget?.interactionId);
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
                yield return null;
                TestContext.WriteLine("E -> " + expected);
            }
            finally
            {
                if (keys != null && keys.added) InputSystem.RemoveDevice(keys);
                InputSystem.settings = old;
                Object.Destroy(batch);
            }
        }
#else
        static IEnumerator StreetWalk(bool fromShop) => Interact(fromShop ? "summer_lot" : "summer_shop");
#endif

        // A desk is behind a solid chair. The shared Interact test helper teleports
        // into furniture; use the natural arrival point and the live E resolver instead.
        static IEnumerator OpenDeskInPlace()
        {
            yield return Until(() => !GameplayInputGate.IsBlocked && Map().playerController.canMove, "desk ready");
            var player = Map().playerController;
            var target = player.facingInteractor.RefreshCurrentTarget(player.transform.position);
            Assert.AreEqual(Desk, target?.interactionId, "Desk must be in reach without a teleport.");
#if UNITY_EDITOR
            yield return WalkTo(Desk);
#else
            Assert.IsTrue(player.interactionFlowController.TryBeginInteraction(target));
            yield return null;
#endif
        }

        static IEnumerator RainAtBike()
        {
            yield return OpenDeskInPlace();
            yield return Choose(0);
            yield return Arrive(Street);
            Assert.IsTrue(StreetSprite("L4 Dapple").enabled);
            Assert.IsFalse(StreetSprite("L4 Puddles").enabled);
            yield return Interact("summer_bike");
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.outdoor);
            Assert.AreEqual("park_bike", State.summerStory.outdoorEntry);
            StreetReachability(false);
            yield return Shot("06a-before-rain");
#if UNITY_EDITOR
            yield return WalkTo("summer_shed",(Key.A,188),(Key.W,406));
#else
            yield return Interact("summer_shed");
#endif
            yield return Choose(0);
            Assert.AreEqual("bike", State.summerStory.rain);
            Assert.IsFalse(HillSprite("L4 Dapple").enabled);
            Assert.IsTrue(HillSprite("L3 Coursed rain").enabled);
            yield return Shot("06b-rain");
            yield return Choose(0, 0);
            yield return Until(() => Object.FindAnyObjectByType<SummerShedWheel>() != null, "valve timing opens");
            yield return Shot("06d-wheel");
            yield return Click("SummerWheelLeave");
            yield return Until(() => !GameplayInputGate.IsBlocked, "wheel releases gameplay");
            Assert.IsFalse(State.summerStory.wheelGame);
            yield return Interact("summer_shed");
            yield return Pick("wheel");
            var turn = Object.FindObjectsByType<RectTransform>().Single(x => x.name == "Valve angle");
            yield return Until(() => Mathf.Abs(Mathf.DeltaAngle(turn.localEulerAngles.z,0)) < 10f, "turn valve upwards");
            yield return Click("SummerWheelStop");
            Assert.IsTrue(State.summerStory.wheelGame && State.summerStory.wheelAtTop);
            yield return Shot("06e-valve");
            yield return Choose(0);
            yield return Until(() => !GameplayInputGate.IsBlocked, "rain releases input");
            yield return Interact("summer_lane");
            yield return Arrive(Street);
            Assert.IsFalse(State.summerStory.outdoor);
            Assert.IsFalse(StreetSprite("L4 Dapple").enabled);
            Assert.IsTrue(StreetSprite("L4 Puddles").enabled);
            StreetReachability(true);
            // Leave the live autosave notification alone and wait for it to expire.
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE")))
                yield return new WaitForSecondsRealtime(4.2f);
            yield return Shot("06c-wet-street");
            yield return Interact("summer_home");
            yield return Choose(1, 0);
            yield return Arrive(Study);
        }

        static void AssertDeclutteredHome(bool study)
        {
            var room = Map().transform.Find("HomeMapRpgRoot");
            var decor = room?.Find("DecorativeObjects");
            Assert.IsNotNull(decor, "original room map remains loaded");
            string[] retired = study ? new[] { "StudySmallCabinet", "Decor_TallPlant" } :
                new[] { "EntrySmallCabinet", "Decor_TallPlant", "Decor_SmallPlant" };
            Physics2D.SyncTransforms();
            foreach (var name in retired)
            {
                var original = decor.Find(name);
                Assert.IsNotNull(original, "Keep the source for restoring " + name);
                Assert.IsFalse(original.gameObject.activeInHierarchy, "No art or invisible blocker for " + name);
                var collider = original.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(collider, "This is an actual, previously solid furniture footprint");
                Vector2 at = original.TransformPoint(collider.offset);
                Vector2 probe = new Vector2(.18f, .12f);
                Assert.IsFalse(Physics2D.OverlapBoxAll(at, probe, 0).Any(c => !c.isTrigger &&
                    !c.transform.IsChildOf(Map().playerController.transform)), "Free floor at " + name);
                Debug.Log("[R9 clear foot] " + Map().displayName + "/" + name);
            }
            string[] kept = study ? new[] { "StudyLowCabinet", "ReadingCushion", "ReadingSideTable" } :
                new[] { "ShoeCabinet", "Decor_ShoeRack", "EntryMat", "LivingSofa", "CoffeeTableObjectVisual" };
            foreach (var name in kept)
                Assert.IsTrue(decor.Find(name)?.gameObject.activeInHierarchy == true, "Preserve " + name);
            if (study)
                Assert.IsTrue(room.Find("Summer interior/Bamboo mat")?.GetComponent<SpriteRenderer>()?.enabled == true,
                    "Keep the paper-plane landmark");
            else
                Assert.IsTrue(room.Find("InteractableObjects/FamilyNpcObject")?.gameObject.activeInHierarchy == true,
                    "Keep the mother at home");
        }

        [UnityTest]
        public IEnumerator TitleToStreetToCounterToRealDeckToTomorrow()
        {
            if (!Application.isBatchMode) Assert.Ignore("Uses only temporary batch-mode saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            AssertDeclutteredHome(true);
            yield return Shot("01-desk");
            // Trial is earned from two comparable flights on scrap paper, not by opening the letter.
            var player = Map().playerController;
            Assert.AreEqual("书房", Map().displayName);
            Assert.AreEqual(Desk, player.facingInteractor.currentTarget?.interactionId,
                "A new player pressing E without moving must reach the desk, not the deck.");
            Assert.IsTrue(player.interactionFlowController.TryBeginInteraction(player.facingInteractor.currentTarget));
            yield return Choose(1, 0, 0, 0, 0, 1, 0);
            Assert.AreEqual(2, State.summerStory.flights.Count);
            Assert.IsTrue(SummerChallenge.Knows(State, "trial"));
            Assert.IsFalse(SummerChallenge.Equipped(State, "trial"));
            yield return Shot("02-compare");
            yield return Click("Cancel");
            var book = Map().interactionTargets.Single(t => t.interactionId == "deck");
            Assert.AreEqual("deck", player.facingInteractor.RefreshCurrentTarget(
                (Vector2)book.transform.position + Vector2.up * 1.25f)?.interactionId);
            Assert.IsTrue(player.interactionFlowController.TryBeginInteraction(book));
            yield return Click("SummerLeave");
            yield return Until(() => !GameplayInputGate.IsBlocked, "reading nook releases input");
            InventoryPanelView.Ensure().Open(State);
            yield return Click("TabCard");
            yield return Shot("02b-pack");
            yield return Click("SummerLeave");
            yield return Until(() => !GameplayInputGate.IsBlocked, "backpack exits cleanly");
            yield return Room("HomeLivingRoomScene");
            AssertDeclutteredHome(false);
            yield return Shot("02c-living");
            yield return Room("HomeKitchenScene");
            yield return Shot("02d-kitchen");
            yield return Room("HomeLivingRoomScene");
            yield return Interact("exit_home");
            yield return Choose(1);
            yield return Arrive(Street);
            Assert.IsTrue(State.HasStoryFlag(Passed));
            Assert.IsFalse(State.HasStoryFlag(Read));
            StreetReachability(false);
            yield return Shot("03-street");
            yield return StreetLayers();
            yield return StreetWalk(false);
            yield return Pick("later");
            yield return Choose(0);
            int before = State.playerState.money;
            var stallStreet = Map();
            yield return WalkFromDoorToFreezer();
            var customer = Map().playerController;
            Vector2 beforeCheckout = customer.transform.position;
            TestContext.WriteLine($"Street counter E resolver: {customer.transform.position}");
            yield return Shot("03u-counter");
            yield return Press("ShopItem_0");
            yield return Press("Checkout");
            Assert.AreEqual(before - 1, State.playerState.money);
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close paid shop receipt");
            Assert.AreSame(stallStreet, Map(), "Shopping doesn't change scenes.");
            Assert.AreSame(customer, Map().playerController);
            Assert.Less(Vector2.Distance(customer.transform.position, beforeCheckout), .01f);
            yield return StreetWalk(true);
            Assert.IsTrue(State.summerStory.lotSeen);
            yield return Choose(0);
            yield return Interact("summer_comic");
            yield return Pick("trees");
            Assert.IsFalse(State.summerStory.hadMap);
            StringAssert.Contains("明天", SummerStory.Glance(State));
            yield return Shot("03v-trees");
            yield return Pick("later");
            yield return Choose(0);
            yield return Interact("summer_home");
            yield return Pick("next");
            yield return Shot("03w-first-evening");
            yield return Pick("advance");
            yield return Arrive(Study);
            Assert.AreEqual(2, State.timeActionState.currentDay);
            yield return Until(() => !app.SaveService.IsBusy, "first night checkpoint");
            StringAssert.Contains("两棵树", SummerStory.Glance(State));
            yield return Shot("03x-next-morning");
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return Interact("summer_ball");
            yield return Pick("save");
            yield return Choose(0);
            Assert.IsTrue(State.summerStory.stoppedBall);
            yield return Interact("summer_comic");
            yield return Pick("paper", "map_shop", "rehearse");
            Assert.AreEqual("map_shop", State.summerStory.pendingChallenge);
            yield return Click("SummerPack");
            yield return Click("SummerCard_5");
            yield return Click("SummerSpare_trial");
            yield return Click("SummerEquip");
            yield return Click("SummerLeave");
            yield return Click("SummerBegin");
            Assert.AreEqual("trial", State.summerChallenge.map.hand[5]);
            yield return Shot("04a-blank");
            yield return Click("SummerCard_1");
            yield return Shot("04b-order");
            Assert.AreEqual(3, State.summerChallenge.map.focus);
            yield return Click("SummerApply_arrow");
            yield return Shot("04c-order-drawn");
            Assert.AreEqual(2, State.summerChallenge.map.focus);
            yield return Click("SummerCard_2");
            yield return Shot("04-map");
            yield return Click("SummerApply_blue");
            yield return Shot("04d-blue-drawn");
            Assert.IsFalse(State.summerStory.paperGiven);
            yield return Click("SummerHandOver");
            Assert.AreEqual("blue", State.summerStory.meetPlan);
            Assert.IsTrue(State.summerStory.paperGiven);
            Assert.IsFalse(State.summerStory.meetDone);
            yield return Choose(0, 0);
            yield return Arrive(Study);
            Assert.AreEqual(3, State.timeActionState.currentDay);
            Assert.IsTrue(State.HasStoryFlag(Passed));
            Assert.IsFalse(State.HasStoryFlag(Read));
            yield return Until(() => !app.SaveService.IsBusy, "checkpoint settled");
            var slot = new SaveSlotId(2);
            SaveOperationResult saved = null;
            yield return app.SaveService.SaveAsync(slot, result => saved = result);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
            LoadOperationResult disk = null;
            yield return app.SaveService.LoadAsync(slot, result => disk = result);
            Assert.IsTrue(disk?.Success == true, disk?.ErrorCode);
            Assert.AreEqual(6, disk.State.Session.summerChallenge.equipped.Count);
            Assert.AreEqual("trial", disk.State.Session.summerChallenge.equipped[5]);
            CommandResult back = null;
            yield return app.Backend.ReturnToMenuAsync(r => back = r);
            Assert.IsTrue(back?.Success == true, back?.ErrorCode);
            yield return Until(() => app.Coordinator.State == PauseMenuState.Title && !app.Backend.IsBusy, "back at title");
            Assert.IsNotNull(app.TitleLatest(true, out var latestMessage), latestMessage);
            yield return Click("DeskTitleContinue");
            yield return Arrive(Study);
            Assert.AreEqual(3, State.summerStory.day);
            Assert.AreEqual("trial", State.summerChallenge.equipped[5]);
            Assert.AreEqual("blue", State.summerStory.meetPlan);
            Assert.AreEqual(2, State.summerStory.flights.Count);
            yield return OpenDeskInPlace();
            yield return Choose(2);
            yield return Arrive(Street);
            CheckBlueBrick(true);
#if UNITY_EDITOR
            // Approach from the porch. This is outside the old brick radius, not a direct dialogue call.
            Map().playerController.TeleportTo(StreetAt(644, 212));
            yield return null;
            yield return WalkTo("summer_brick", (Key.A, 624));
#else
            yield return Interact("summer_brick");
#endif
            yield return Shot("05-found");
            yield return Choose(0);
            Assert.IsTrue(State.summerStory.meetDone && State.summerStory.comicWent);
            yield return Choose(0);
            CheckBlueBrick(false);
            Assert.IsTrue(State.summerStory.stoppedBall);
            Assert.AreEqual(3, State.summerStory.day);
            StreetReachability(true);
            yield return Shot("06-closed");
            yield return Interact("summer_ball");
            yield return Pick("field");
            yield return Choose(0);
            yield return Interact("summer_lot");
            yield return Pick("field","test","push","turn","line");
            Assert.IsTrue(StreetSprite("Trial ball").enabled && StreetSprite("Ball player").enabled);
            Assert.IsTrue(StreetSprite("New touchline").enabled && State.summerStory.drewLine);
            yield return Choose(0);
            yield return Shot("06-start-field");
            yield return Interact("summer_home");
            yield return Choose(1, 0);
            yield return Arrive(Study);
            for (int day = 4; day <= 6; day++)
            {
                Assert.AreEqual(day, State.summerStory.day);
                if (day == 5)
                {
                    yield return RainAtBike();
                    continue;
                }
                yield return Room("HomeLivingRoomScene");
                yield return Room("HomeBedroomScene");
                if (day == 4) yield return Shot("05c-bedroom");
                yield return Interact("activity_home_rest_early_sleep");
                yield return Choose(0);
                yield return Arrive(Study);
            }
            yield return OpenDeskInPlace();
            yield return Choose(0, 2);
            Assert.AreEqual(8, State.summerStory.day);
            Assert.IsEmpty(State.summerStory.essay);
            Assert.IsFalse(State.HasStoryFlag(Read));
            yield return Shot("07-essay");
            yield return Choose(0);
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.SaveService.IsBusy, "release after ending");
        }
    }
}
