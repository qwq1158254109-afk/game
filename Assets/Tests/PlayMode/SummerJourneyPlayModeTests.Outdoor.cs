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
        static Transform HillRoot => Map().GetComponent<SummerWorld>().transform.Find("ParkMapRpgRoot/Summer hillside");
        static SpriteRenderer HillSprite(string name) => HillRoot.GetComponentsInChildren<SpriteRenderer>(true).Single(x => x.name == name);

        // Read only the IDs offered to the actual UI. Selection/confirmation always go
        // through its two live buttons; no direct mutation of the session or its flags.
        static IEnumerator Pick(params string[] steps)
        {
            foreach (var id in steps)
            {
                string[] visible = typeof(SummerStoryState).GetField("available",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.GetValue(State.summerStory) as string[] ?? Array.Empty<string>();
                int index = Array.IndexOf(visible,id);
                Assert.GreaterOrEqual(index,0,"not offered: " + id + " choices=" + string.Join(",",visible));
                TestContext.WriteLine($"D{State.summerStory.day} {Map().displayName} choice #{index} => {id}");
                yield return Choose(index);
            }
        }

        static IEnumerator SaveDistrict()
        {
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.SaveService.IsBusy, "capture outdoor slot");
            SaveOperationResult saved = null;
            yield return app.SaveService.SaveAsync(new SaveSlotId(3), r => saved = r);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
        }

        static IEnumerator ReloadDistrict(Vector2 feet, string destination)
        {
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.SaveService.IsBusy, "reload outdoor slot");
            LoadOperationResult disk = null;
            yield return app.SaveService.LoadAsync(new SaveSlotId(3), r => disk = r);
            Assert.IsTrue(disk?.Success == true, disk?.ErrorCode);
            Assert.IsTrue(disk.State.Session.summerStory.outdoor);
            CommandResult result = null;
            yield return app.Backend.RestoreAsync(disk.State, r => result = r);
            Assert.IsTrue(result?.Success == true, result?.ErrorCode);
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.outdoor);
            Assert.AreEqual(destination,State.summerStory.outdoorEntry);
            Assert.AreEqual("望城坡",Map().displayName);
            Assert.IsNotNull(HillRoot);
            Assert.IsNull(StreetRoot);
            Assert.That(Vector2.Distance(feet,Map().playerController.transform.position),Is.LessThan(.15f),"exact save location");
            StreetReachability(false);
            TestContext.WriteLine("Disk restore: " + destination + " @ " + feet);
        }

        static IEnumerator HillLayers()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE"))) yield break;
            var root = HillRoot;
            var lighting = root.Find("L4 Sun and shade").gameObject;
            var weather = root.Find("L3 Wet stones").gameObject;
            var overlay = new GameObject("Footprints (test only)");
            try
            {
                yield return Shot("09a-hillside");
                lighting.SetActive(false);
                weather.SetActive(false);
                yield return Shot("09b-no-light");
                var pixel = GameUiStyle.GetSolidSprite();
                foreach (var collider in root.Find("L0 Footprints").GetComponentsInChildren<BoxCollider2D>())
                {
                    var cell = new GameObject(collider.name).AddComponent<SpriteRenderer>();
                    cell.transform.SetParent(overlay.transform,false);
                    cell.sprite = pixel;
                    cell.sortingOrder = 22000;
                    cell.color = new Color32(255,80,54,140);
                    var bounds = collider.bounds;
                    cell.transform.localScale = new Vector3(bounds.size.x / pixel.bounds.size.x,
                        bounds.size.y / pixel.bounds.size.y,1);
                    cell.transform.position = bounds.center - cell.bounds.center;
                }
                yield return Shot("09c-collider-overlay");
            }
            finally
            {
                overlay.SetActive(false);
                Object.Destroy(overlay);
                lighting.SetActive(true);
                weather.SetActive(true);
            }
        }

#if UNITY_EDITOR
        // Turn on the stair landing to pass the west gatepost, never through it.
        static IEnumerator ToLookout() =>
            WalkTo("summer_view",(Key.W,244),(Key.A,330),(Key.W,185),(Key.A,163),(Key.W,151));
#endif

        [UnityTearDown]
        public IEnumerator ReleaseIsolatedStorySession()
        {
            if (!Application.isBatchMode) yield break;
            var app = GameApplicationRuntime.Instance;
            if (!app || !app.Lifetime.IsActive) yield break;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => !app.Backend.IsBusy && !app.SaveService.IsBusy, "release isolated session");
            CommandResult back = null;
            yield return app.Backend.ReturnToMenuAsync(r => back = r);
            Assert.IsTrue(back?.Success == true,back?.ErrorCode);
            yield return Until(() => !app.Lifetime.IsActive && !app.Backend.IsBusy &&
                app.Coordinator.State == PauseMenuState.Title, "session released to title");
        }

        static IEnumerator VisitSummerJournal(bool withClue)
        {
            var hud = Map().hudView.prototypeHud;
            string clue = SummerStory.Glance(State);
            Assert.AreEqual(withClue, !string.IsNullOrEmpty(clue));
            Assert.LessOrEqual(clue.Length, 14);
            Assert.AreEqual(clue, hud.taskObjectiveText.text);
            Assert.IsFalse(hud.taskRemainingText.gameObject.activeInHierarchy);
            yield return Press("TaskCard");
            yield return Until(() => GameplayInputGate.IsBlocked && !hud.taskButton.gameObject.activeInHierarchy, "journal covers HUD");
            yield return Shot(withClue ? "01e-journal" : "01h-no-clue-journal");
            yield return Press("Close");
            yield return Until(() => !GameplayInputGate.IsBlocked && hud.taskButton.gameObject.activeInHierarchy, "journal releases control");
        }

        static StageHubSelectionController TravelCanvas() =>
            Object.FindObjectsByType<StageHubSelectionController>().SingleOrDefault(v => v.isActiveAndEnabled);

        static IEnumerator ViewWorldMap()
        {
            yield return Press("WorldMapButton");
            yield return Until(() => TravelCanvas()?.SelectedNode != null && GameplayInputGate.IsBlocked, "actual world map visible");
        }

        static StageHubLocationNodeView PlaceOnMap(string id)
        {
            var view = TravelCanvas();
            var selected = view.nodes.Single(n => n != null && n.locationId == id);
            Assert.That(selected.gameObject.activeInHierarchy);
            view.SelectNode(selected);
            return selected;
        }

        static void MatchWorldMapNodes()
        {
            CollectionAssert.AreEquivalent(
                new[] { "location_home", "location_school", "location_shop", "location_park" },
                TravelCanvas().nodes.Where(n => n && n.gameObject.activeInHierarchy).Select(n => n.locationId));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator WorldMapKeepsSummerAndSchoolIsOneConnectedDestination()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only isolated temporary saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            var state = State;
            var player = Map().playerController;
            string runId = state.runId;
            int ap = state.timeActionState.currentActionPoints, money = state.playerState.money;
            Vector2 desk = player.transform.position;
            yield return ViewWorldMap();
            MatchWorldMapNodes();
            Assert.IsFalse(PlaceOnMap("location_school").CanConfirm, "First departure is still at the courtyard door.");
            StringAssert.Contains("院门", TravelCanvas().locationInfoView.availabilityReasonText.text);
            yield return Shot("R8-world-map-at-home");
            app.TogglePause(); // the same injected input callback as Esc, not a direct destroy
            yield return Until(() => TravelCanvas() == null && !GameplayInputGate.IsBlocked, "close preview with Esc");
            Assert.AreEqual(PauseMenuState.Gameplay, app.Coordinator.State);
            Assert.That(Vector2.Distance(player.transform.position, desk), Is.LessThan(.01f));
            Assert.AreSame(state, State);
            Assert.IsFalse(State.HasStoryFlag(Passed) || State.HasStoryFlag(Read));

            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return ViewWorldMap();
            MatchWorldMapNodes();
            Assert.IsTrue(PlaceOnMap("location_school").CanConfirm);
            Assert.That(TravelCanvas().locationInfoView.confirmButtonText.text, Is.EqualTo("前往校门"));
            yield return Shot("R8-world-map-school");
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name);
            yield return Arrive("SchoolFrontGateRoom");
            CheckVisit("gate_from_world");
            Assert.IsTrue(State.HasStoryFlag(Passed) && !State.HasStoryFlag(Read));
            Assert.IsTrue(GameObject.Find("Library wing entrance").TryGetComponent<SpriteRenderer>(out var sign) && sign.sprite);
            Assert.IsTrue(Map().interactionTargets.Any(t => t.interactionId == "gate_to_library" && t.isActiveAndEnabled));
            yield return Shot("R8-campus-gate-library-wing");
            yield return WalkTo("gate_to_library", (Key.A, 250), (Key.W, 197));
            yield return Arrive(CampusSchoolWalk.Library);
            CheckVisit("library_from_gate");
            Assert.IsFalse(Map().interactionTargets.Any(t => t.interactionId == "library_exit" && t.isActiveAndEnabled));
            // Active physics in the former shelf footprint, and a continuous aisle to the reading table.
            var props = GameObject.Find("EditableLibraryProps").transform;
            var reserve = props.Find("Bookshelf_Row2");
            Assert.IsNotNull(reserve?.GetComponent<BoxCollider2D>(), "Keep the editable reserve shelf");
            Assert.IsFalse(reserve.gameObject.activeInHierarchy, "Retired prop must not leave a ghost collider");
            Assert.IsTrue(props.Find("MobileBookshelf").gameObject.activeInHierarchy);
            Assert.IsTrue(props.Find("ReadingTable_BottomLeft").gameObject.activeInHierarchy);
            Assert.IsTrue(props.Find("ReadingTable_BottomRight").gameObject.activeInHierarchy);
            Physics2D.SyncTransforms();
            var shape = player.bodyCollider;
            Vector2 start = player.transform.position;
            Vector2 offset = (Vector2)shape.bounds.center - start;
            foreach (Vector2 end in new[] { new Vector2(-3f, -2.4f), new Vector2(-5.64f, -2.05f) })
            {
                var delta = end - start;
                var blockers = Physics2D.BoxCastAll(start + offset, shape.bounds.size, 0f, delta.normalized, delta.magnitude)
                    .Select(hit => hit.collider).Where(c => c != null && !c.isTrigger &&
                        c.attachedRigidbody != player.body && !c.transform.IsChildOf(player.transform))
                    .Select(c => c.name).ToArray();
                Assert.IsEmpty(blockers, "Library path is physically clear at " + end);
                start = end;
            }
            TestContext.WriteLine("R9B: full player-shaped aisle clear via former Bookshelf_Row2 to reading table.");
            yield return Shot("R8-campus-library");

            SaveOperationResult saved = null;
            LoadOperationResult loaded = null;
            CommandResult restored = null;
            var empty = app.SaveService.GetSlotSummaries().FirstOrDefault(v => v.IsEmpty && !v.SlotId.IsAutomatic);
            Assert.IsNotNull(empty, "Use an empty test slot rather than overriding another fixture's character.");
            var slot = empty.SlotId;
            yield return app.SaveService.SaveAsync(slot, r => saved = r);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
            yield return app.SaveService.LoadAsync(slot, r => loaded = r);
            Assert.IsTrue(loaded?.Success == true, loaded?.ErrorCode);
            yield return app.Backend.RestoreAsync(loaded.State, r => restored = r);
            Assert.IsTrue(restored?.Success == true, restored?.ErrorCode);
            yield return Arrive(CampusSchoolWalk.Library);
            state = State;
            player = Map().playerController;
            CheckVisit("library_from_gate");
            yield return WalkTo("library_to_gate", (Key.S, 470));
            yield return Arrive("SchoolFrontGateRoom");
            CheckVisit("gate_from_library");
            yield return WalkTo("gate_to_building", (Key.D, 384), (Key.W, 195));
            yield return Arrive(CampusSchoolWalk.Corridor);
            CheckVisit("corridor_from_gate");
            yield return Shot("R8-campus-hall");
            yield return WalkTo("corridor_to_school", (Key.A, 160), (Key.W, 209));
            yield return Arrive(CampusSchoolWalk.Classroom);
            CheckVisit("school_from_corridor");
            yield return WalkTo("school_to_corridor", (Key.W, 213));
            yield return Arrive(CampusSchoolWalk.Corridor);
            CheckVisit("corridor_from_school");
            yield return WalkTo("corridor_to_club", (Key.D, 576), (Key.W, 210));
            yield return Arrive(CampusSchoolWalk.Club);
            CheckVisit("club_from_corridor");
            yield return Shot("R8-campus-club");
            yield return WalkTo("club_to_corridor", (Key.S, 407));
            yield return Arrive(CampusSchoolWalk.Corridor);
            CheckVisit("corridor_from_club");
            yield return WalkTo("corridor_to_field", (Key.D, 699));
            yield return Arrive(CampusSchoolWalk.Field);
            CheckVisit("field_from_corridor");
            yield return Shot("R8-campus-field");
            yield return WalkTo("field_to_corridor", (Key.W, 178));
            yield return Arrive(CampusSchoolWalk.Corridor);
            CheckVisit("corridor_from_field");
            yield return WalkTo("corridor_to_gate", (Key.A, 384), (Key.S, 440));
            yield return Arrive("SchoolFrontGateRoom");
            CheckVisit("gate_from_corridor");
            yield return WalkTo("gate_to_world", (Key.S, 417));
            yield return Arrive(Street);
            Assert.IsNull(TravelCanvas(),"The south gate is now a direct footpath.");
            yield return ViewWorldMap(); // The same quick map remains available after the actual return.
            MatchWorldMapNodes();
            Assert.IsTrue(PlaceOnMap("location_park").CanConfirm, "Known street remains unlocked.");
            Assert.IsTrue(TravelCanvas().IsCurrentLocation("location_park"), "Foot travel updates the quick map.");
            Assert.IsFalse(TravelCanvas().locationInfoView.confirmButton.interactable, "Cannot travel to the current street again.");
            yield return Press("WorldMapClose");
            yield return Until(()=>TravelCanvas()==null && !GameplayInputGate.IsBlocked,"return to the street");
            Assert.AreSame(state, State);
            Assert.AreSame(player, Map().playerController);
            Assert.AreEqual("location_park", State.locationState.currentLocationId);
            Assert.AreEqual(1, State.summerStory.day);
            Assert.AreEqual(money, State.playerState.money);
            Assert.False(CampusWeekV2.IsActive(State));

            void CheckVisit(string spawn)
            {
                Assert.AreSame(state, State);
                Assert.AreSame(player, Map().playerController);
                Assert.AreEqual(runId, State.runId);
                Assert.AreEqual("location_school", State.locationState.currentLocationId);
                Assert.AreEqual(ap, State.timeActionState.currentActionPoints);
                Assert.AreEqual(money, State.playerState.money);
                Assert.AreEqual(1, State.summerStory.day);
                Assert.False(CampusWeekV2.IsActive(State));
                Assert.False(State.locationState.visitedLocationIds.Contains("location_library") ||
                             State.locationState.visitedLocationIds.Contains("location_club"));
                var marker = Object.FindObjectsByType<PlayerSpawnPoint>().Single(v => v.gameObject.scene == SceneManager.GetActiveScene() && v.Matches(spawn));
                Assert.That(Vector2.Distance(player.transform.position, marker.transform.position), Is.LessThan(.09f), spawn);
                var shape = player.bodyCollider;
                Physics2D.SyncTransforms();
                foreach (var c in Physics2D.OverlapBoxAll(shape.bounds.center, shape.bounds.size, 0f))
                    if (c && !c.isTrigger && c.attachedRigidbody != player.body && !c.transform.IsChildOf(player.transform))
                        Assert.That(shape.Distance(c).distance, Is.GreaterThanOrEqualTo(-.005f), spawn + " overlaps " + c.name);
            }
        }
#endif

        const string IceCounterTarget = "action_shop_browse_goods";

        // Door conversation and street purchase are two different interactions.
        static IEnumerator WalkFromDoorToFreezer()
        {
#if UNITY_EDITOR
            yield return WalkTo("summer_counter_outside", (Key.A, 73));
#else
            yield return Interact("summer_counter_outside");
#endif
            Assert.AreEqual(Street, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Map().shopView.panelRoot.activeInHierarchy, "Street E must open goods, not send the player inside.");
        }

        static IEnumerator OpenSummerCounter(bool walkFromDoor = false)
        {
#if UNITY_EDITOR
            if (walkFromDoor)
                yield return WalkTo(IceCounterTarget, (Key.W, 407), (Key.A, 189), (Key.W, 198), (Key.D, 367));
            else
                yield return WalkTo(IceCounterTarget);
#else
            yield return Interact(IceCounterTarget);
#endif
            Assert.IsTrue(Map().shopView.panelRoot.activeInHierarchy,
                "E at the real freezer must open the original shelf and receipt, not a purchase dialogue.");
        }

        static Button LiveCheckout(MapShopView view) =>
            view.GetComponentsInChildren<Button>().Single(b => b.name == "Checkout");

        static string FreezerLabel(MapShopView view) =>
            view.stockListRoot.Find("ShopItem_0/ShelfLabel/Status").GetComponent<Text>().text;

        static string ReceiptText(MapShopView view, string name) =>
            view.panelRoot.transform.Find("Receipt/" + name).GetComponent<Text>().text;

        [UnityTest]
        public IEnumerator SummerFreezerUsesItsOwnShelfAndOnlyChargesAfterCheckout()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only isolated batch saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return EnterHistoricalShopRoom();

            var map = Map();
            var state = State;
            int before = state.playerState.money;
            int day = state.summerStory.day;
            int actions = state.timeActionState.currentActionPoints;
            var period = state.timeActionState.currentPeriod;
            int held = state.itemInventory?.ownedItems?.Count ?? 0;
            yield return OpenSummerCounter(true);
            Assert.IsFalse(state.summerStory.heardDetour, "Entering the shop is not hearing the truck clue.");
            var shop = map.shopView;
            Assert.AreEqual("ShopOwnerElder", shop.portraitImage.sprite.name);
            Assert.AreEqual("回到店里", shop.closeButton.GetComponentInChildren<Text>().text);
            CollectionAssert.AreEqual(new[] { "冰棍", "橘子汽水", "山楂片" }, shop.stockItems.Select(x => x.displayName).ToArray());
            Assert.AreEqual("冰棍", shop.stockItems[0].displayName);
            Assert.AreEqual(1, shop.stockItems[0].price);
            Assert.IsEmpty(shop.shopCards);
            Assert.IsFalse(shop.cardListRoot.gameObject.activeInHierarchy);
            Assert.IsFalse(shop.GetComponentsInChildren<Button>(true).Single(b => b.name == "TabCard").gameObject.activeSelf);
            Assert.AreEqual("¥" + before, shop.moneyText.text);
            Assert.IsTrue(GameplayInputGate.IsBlocked);
            yield return Until(() => map.promptView?.panelRoot?.activeInHierarchy != true, "world hint hides while the receipt owns input");
            Assert.IsFalse(LiveCheckout(shop).IsInteractable(), "Preview alone must not arm payment.");
            Assert.AreEqual("可购买", FreezerLabel(shop));
            yield return Shot("Shop-R12-ready");
            var shopRect = (RectTransform)shop.panelRoot.transform;
            Assert.That(shopRect.sizeDelta.x, Is.InRange(900f, 1000f), "One item should not require the legacy six-slot shelf width.");
            Assert.That(shopRect.sizeDelta.y, Is.InRange(400f, 470f));
            Assert.AreEqual("先选商品", ReceiptText(shop, "ReceiptTitle"));
            Assert.AreEqual("—", ReceiptText(shop, "ReceiptPrice"));
            var icon = (RectTransform)shop.stockListRoot.Find("ShopItem_0/MerchandiseFrame/ItemIcon");
            Assert.That(icon.sizeDelta.x, Is.LessThanOrEqualTo(64f), "Keep the original 16px icon on an integer-size block.");
            Assert.AreEqual("ShopItem_0", UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name);
            InventoryPanelView.Ensure().Open(state);
            Assert.IsFalse(InventoryPanelView.Ensure().IsOpen, "The freezer shares the shop modal input gate.");

            yield return Press("ShopItem_0");
            yield return Press("ShopItem_0"); // Even accidental double-selection is just a preview.
            Assert.AreEqual(before, state.playerState.money);
            Assert.AreNotEqual(day, state.summerStory.iceDay);
            Assert.IsTrue(LiveCheckout(shop).IsInteractable());
            Assert.AreEqual("已选中", FreezerLabel(shop));
            Assert.AreEqual("¥1", ReceiptText(shop, "ReceiptPrice"));
            var subtotal = shop.panelRoot.transform.Find("Receipt/ReceiptPrice").GetComponent<Text>();
            var generation = subtotal.GetGenerationSettings(subtotal.rectTransform.rect.size);
            Assert.IsTrue(subtotal.cachedTextGenerator.Populate(subtotal.text, generation));
            Assert.That(subtotal.cachedTextGenerator.verts.Count, Is.GreaterThan(4), "The subtotal must generate real glyphs, not only hold a string.");
            StringAssert.Contains("¥" + (before - 1), ReceiptText(shop, "ReceiptBalance"));
            yield return Shot("Shop-R12-review");
            Assert.IsTrue(CampusJournalModal.TryCloseActive());
            yield return Until(() => !GameplayInputGate.IsBlocked, "cancel shop visit releases input");
            Assert.AreEqual(before, state.playerState.money);
            Assert.IsFalse(state.summerStory.heardDetour);
            Assert.AreSame(map, Map());
            Assert.IsTrue(ShopIceOnShelf());

            yield return OpenSummerCounter();
            Assert.IsFalse(LiveCheckout(shop).IsInteractable(), "A cancelled ticket must not arm the next visit.");
            yield return Press("ShopItem_0");
            yield return null; // Let the selection tap leave the normal sound queue first.
            var audio = Object.FindAnyObjectByType<SfxPlayer>();
            var privateFields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var cursor = typeof(SfxPlayer).GetField("cursor", privateFields);
            var clip = typeof(SfxPlayer).GetField("pendingPath", privateFields);
            int channel = (int)cursor.GetValue(audio);
            yield return Press("Checkout", submit: true, repeat: true);
            yield return null;
            Assert.AreEqual("Campus/change", (string)clip.GetValue(audio));
            Assert.AreEqual((channel + 1) % audio.transform.childCount, (int)cursor.GetValue(audio),
                "One successful payment plays exactly one coin cue, even if a stale click is queued.");
            Assert.AreEqual(before - 1, state.playerState.money);
            Assert.AreEqual(day, state.summerStory.iceDay);
            Assert.AreEqual(held, state.itemInventory?.ownedItems?.Count ?? 0, "The ice pop is eaten at the counter.");
            Assert.AreEqual(day, state.timeActionState.currentDay);
            Assert.AreEqual(period, state.timeActionState.currentPeriod);
            Assert.AreEqual(actions, state.timeActionState.currentActionPoints);
            Assert.IsFalse(state.summerStory.heardDetour, "A paid ticket cannot grant a story clue.");
            Assert.IsFalse(ShopIceOnShelf(), "The ice pop actually leaves the physical freezer.");
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            StringAssert.Contains("当场", shop.feedbackText.text);
            Assert.AreEqual("已支付", FreezerLabel(shop));
            Assert.AreEqual("¥" + (before - 1), shop.moneyText.text);
            StringAssert.Contains("已付", ReceiptText(shop, "ReceiptStatus"));
            Assert.AreEqual("CloseButton", UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name);
            yield return Shot("Shop-R12-paid");
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close receipt");
            Assert.AreSame(map, Map());
            yield return OpenSummerCounter();
            Assert.AreEqual("今日售完", ReceiptText(shop, "ReceiptTitle"), "Reopening is sold out, not a fresh or duplicate receipt.");
            yield return Press("ShopItem_0");
            StringAssert.Contains("今天卖完", shop.feedbackText.text);
            Assert.AreEqual("今天卖完了", FreezerLabel(shop));
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            Assert.AreEqual(before - 1, state.playerState.money);
            yield return Shot("Shop-R12-sold-out");
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close sold out receipt");
            yield return Interact("exit_shop");
            yield return Arrive(Street);
            yield return Interact("summer_shop");
            Assert.IsFalse(State.summerStory.heardDetour, "Waiting at the door does not hear the story automatically.");
            yield return Pick("askTruck");
            Assert.AreEqual("ShopOwnerElder", GameObject.Find("SpeakerPortrait").GetComponent<Image>().sprite.name);
            yield return Shot("Shopkeeper-dialogue");
            Assert.IsTrue(State.summerStory.heardDetour);
            Assert.AreEqual(before - 1, State.playerState.money, "Asking once is free.");
            yield return Choose(0);
            yield return Interact("summer_home");
            yield return Pick("next", "advance");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return EnterHistoricalShopRoom();
            State.playerState.money = 0; // Isolated poor-customer fixture, not a manufactured sale.
            yield return OpenSummerCounter(true);
            Assert.IsTrue(ShopIceOnShelf(), "The next date restocks the same one slot.");
            yield return Press("ShopItem_0");
            StringAssert.Contains("余额不足", Map().shopView.feedbackText.text);
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            yield return Shot("Shop-R12-no-money");
            Assert.AreEqual(0, State.playerState.money);
            Assert.AreEqual(day, State.summerStory.iceDay);
            Assert.IsTrue(CampusJournalModal.TryCloseActive());
        }

        static bool ShopIceOnShelf() =>
            Map().GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == "Last ice").enabled;

        [UnityTest]
        public IEnumerator PassingOnTheNewsDoesNotMakeADate()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only isolated batch saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true,"title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            yield return VisitSummerJournal(true);
            yield return OpenDeskInPlace();
            yield return Pick("read", "neighbor", "out");
            yield return Arrive(Street);
            yield return Interact("summer_shop");
            yield return Pick("askTruck");
            yield return Choose(0);
            var streetBefore = Map();
            yield return WalkFromDoorToFreezer();
            Vector2 freezerFeet = streetBefore.playerController.transform.position;
            yield return Press("ShopItem_0");
            yield return Press("Checkout");
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close paid shop receipt");
            Assert.AreSame(streetBefore, Map());
            Assert.Less(Vector2.Distance(freezerFeet, Map().playerController.transform.position), .01f);
            Assert.AreEqual(5, State.playerState.money);
            Assert.IsFalse(State.summerStory.metGirl);
            StringAssert.DoesNotContain("等车", SummerStory.Hint(State));
            yield return Interact("summer_girl");
            yield return Pick("tell", "later");
            yield return Choose(0);
            yield return Interact("summer_home");
            yield return Pick("next", "advance");
            yield return Arrive(Study);
            yield return Until(() => !app.SaveService.IsBusy, "day two checkpoint");
            Assert.IsTrue(State.summerStory.toldGirl);
            Assert.IsFalse(State.summerStory.waitPromise);
            Assert.AreEqual(2, State.summerStory.day);
            StringAssert.DoesNotContain("球", SummerStory.Hint(State));
            StringAssert.Contains("巷口", SummerStory.Hint(State));
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE")))
                yield return new WaitForSecondsRealtime(4.2f);
            yield return Shot("01g-day-two-five-yuan");
            yield return VisitSummerJournal(false);
            yield return OpenDeskInPlace();
            yield return Shot("01i-day-two-desk");
            yield return Pick("out");
            yield return Arrive(Street);
            yield return Interact("summer_girl");
            yield return Shot("01j-day-two-return");
            yield return Pick("promise");
            yield return Choose(0);
            Assert.IsTrue(State.summerStory.waitPromise);
            StringAssert.Contains("围板", SummerStory.Glance(State));
        }

        [UnityTest]
        public IEnumerator RainPhotoAndTenYearLetterFromTitle()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only isolated batch saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true,"title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("read");
            Assert.IsTrue(State.HasStoryFlag(Read));
            yield return Shot("01b-plane");
            yield return Pick("neighbor");
            Assert.IsTrue(State.summerStory.spokeNeighbor);
            yield return Shot("01c-neighbor");
            yield return Pick("stay");
            yield return Choose(0);
            yield return Until(() => !GameplayInputGate.IsBlocked, "neighbor leaves without forcing the street");
            Assert.IsFalse(State.summerStory.wentOut);
            for (int day=1;day<4;day++)
            {
                Assert.AreEqual(day,State.summerStory.day);
                yield return OpenDeskInPlace();
                yield return Pick("next","advance");
                yield return Arrive(Study);
            }
            yield return OpenDeskInPlace();
            yield return Pick("rainInvite","rainCloth","rainInvite","rainJoin","rainInvite","later");
            yield return Choose(0);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return Interact("summer_girl");
            yield return Pick("bringCamera");
            yield return Choose(0);
            yield return Interact("summer_home");
            yield return Pick("next","advance");
            yield return Arrive(Study);
            Assert.AreEqual(5,State.summerStory.day);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            Assert.IsFalse(StreetSprite("Comic reader").enabled);
            Assert.IsFalse(StreetSprite("Photographer").gameObject.activeInHierarchy);
            yield return Interact("summer_shelter");
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.outdoor);
            StreetReachability(false);
            yield return HillLayers();
            Vector2 original = Map().playerController.transform.position;
            yield return SaveDistrict();
#if UNITY_EDITOR
            yield return WalkTo("summer_picnic",(Key.D,614),(Key.W,396));
#else
            yield return Interact("summer_picnic");
#endif
            yield return Pick("hand","seat","indoor");
            yield return Shot("10a-indoor");
            yield return Pick("rabbit");
            Assert.IsTrue(State.summerStory.shadowRabbit);
            yield return Shot("10b-shadow");
            yield return Choose(0);
            yield return Until(() => !GameplayInputGate.IsBlocked && !GameObject.Find("Summer meal"),"indoor meal returns");
            yield return ReloadDistrict(original,"park_picnic");
            Assert.IsFalse(State.summerStory.indoorMeal);
            yield return Interact("summer_picnic");
            yield return Pick("seat","sit","saveBook");
            yield return Shot("10c-incomplete");
            yield return Click("Cancel");
            yield return Until(() => !GameplayInputGate.IsBlocked,"leave live bench");
            Map().ReturnToStageMap();
            yield return Pick("leaveBench");
            yield return Arrive(Street);
            Assert.IsFalse(State.summerStory.outdoor);
            Assert.IsTrue(State.summerStory.leftEarly);
            StreetReachability(true);
            yield return Interact("summer_shelter");
            yield return Arrive(Street);
            yield return Interact("summer_picnic");
            yield return Choose(0);
            Assert.IsTrue(State.summerStory.leftEarly && !State.summerStory.attendedMeal);
            yield return ReloadDistrict(original,"park_picnic");
            yield return Interact("summer_picnic");
            yield return Pick("hand","seat");
            Assert.IsTrue(HillSprite("L5 Delivered cloth").enabled && !HillSprite("L5 Rolled cloth").enabled);
            yield return Pick("sit");
            Assert.AreEqual("picnic",State.summerStory.rain);
            Assert.IsTrue(HillSprite("L3 Coursed rain").enabled && HillSprite("L5 Rolled cloth").enabled);
            Assert.IsFalse(HillSprite("L5 Delivered cloth").enabled);
            yield return Shot("10d-rain");
            yield return Click("Cancel");
            yield return Until(() => !GameplayInputGate.IsBlocked, "rain holds on bench");
            yield return ViewWorldMap();
            Assert.IsFalse(PlaceOnMap("location_home").CanConfirm, "The world map cannot bypass the picnic departure choice.");
            StringAssert.Contains("长廊出口", TravelCanvas().locationInfoView.availabilityReasonText.text);
            yield return Press("WorldMapClose");
            yield return Until(() => TravelCanvas() == null && !GameplayInputGate.IsBlocked, "return to picnic");
            Assert.IsFalse(State.summerStory.leftEarly);
            Assert.IsTrue(HillSprite("Comic reader").enabled && HillSprite("Neighbor").enabled);
            yield return Shot("10d-bench");
            yield return Interact("summer_picnic");
            yield return Pick("saveLunch","stay");
            Assert.IsTrue(State.summerStory.wetComic && !State.summerStory.wetLunch);
            yield return Pick("timer");
            Assert.IsTrue(State.summerStory.inPhoto && State.summerStory.photoTaken);
            Assert.AreEqual(4,State.summerStory.photoPeople);
            yield return Shot("10e-picture");
            yield return Choose(0);
            yield return Interact("summer_lane");
            yield return Arrive(Street);
            Assert.IsFalse(State.summerStory.outdoor);
            yield return Interact("summer_home");
            yield return Pick("next","advance");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("endLetter","endLife");
            yield return Shot("11a-letter");
            yield return Pick("out");
            yield return Arrive(Street);
            yield return Interact("summer_shelter");
            yield return Arrive(Street);
            Assert.IsFalse(HillSprite("L3 Coursed rain").enabled);
            Assert.IsTrue(HillSprite("Photographer").gameObject.activeInHierarchy);
            yield return Interact("summer_picnic");
            yield return Pick("print");
            var print = GameObject.Find("Summer print");
            Assert.IsTrue(print);
            Assert.IsTrue(print.transform.Find("Print border/Exposure/Player"));
            var front = print.transform.Find("Print border/Exposure/Player").GetComponent<Image>().sprite;
            Assert.IsTrue(front);
#if UNITY_EDITOR
            Assert.That(UnityEditor.AssetDatabase.AssetPathToGUID(UnityEditor.AssetDatabase.GetAssetPath(front)),
                Is.EqualTo("b6b34b9bebfc47389ef22a91808f55cd"), "The photograph must use our front-idle asset.");
#endif
            Assert.IsFalse(print.transform.Find("Print border/Exposure/Ball player"));
            yield return Shot("11b-print");
            yield return Pick("keepPrint");
            yield return Choose(0);
            Assert.IsTrue(State.summerStory.photoGiven);
            yield return Interact("summer_lane");
            yield return Arrive(Street);
            yield return Interact("summer_hill");
            yield return Arrive(Street);
            Assert.AreEqual("park_hill",State.summerStory.outdoorEntry);
            StreetReachability(false);
#if UNITY_EDITOR
            yield return ToLookout();
#else
            yield return Interact("summer_view");
#endif
            yield return Choose(0);
            yield return Interact("summer_lane");
            yield return Arrive(Street);
            yield return Interact("summer_girl");
            yield return Pick("photo","roof","bringAlong");
            yield return Choose(0);
            yield return Interact("summer_hill");
            yield return Arrive(Street);
            Assert.IsTrue(HillSprite("Photographer").gameObject.activeInHierarchy);
#if UNITY_EDITOR
            yield return ToLookout();
#else
            yield return Interact("summer_view");
#endif
            yield return Pick("align","againShot");
            Assert.IsTrue(State.summerStory.foundTogether);
            Assert.AreEqual(6,State.summerStory.retakeDay);
            yield return Shot("11b-retake");
            yield return Choose(0);
#if UNITY_EDITOR
            yield return WalkTo("summer_park_gate",(Key.S,185),(Key.D,330),(Key.S,235),(Key.D,470),(Key.W,199));
#else
            yield return Interact("summer_park_gate");
#endif
            Assert.IsTrue(State.summerStory.visitedGate);
            Assert.IsFalse(State.summerStory.knowsStone || State.summerStory.witnessedBurial);
            yield return Pick("endAsk");
            var companion = HillSprite("Neighbor");
            Assert.IsTrue(companion.enabled);
            Assert.That(companion.transform.localPosition.y, Is.GreaterThan(4f), "Keep both feet above the hedge.");
            yield return Shot("11c-promise");
            yield return Pick("endNo");
            yield return Choose(0);
            Assert.AreEqual("no",State.summerStory.answer);
            original = Map().playerController.transform.position;
            yield return SaveDistrict();
            yield return ReloadDistrict(original,"park_hill");
            Assert.IsTrue(State.summerStory.visitedGate);
            Assert.IsFalse(State.summerStory.knowsStone);
#if UNITY_EDITOR
            yield return WalkTo("summer_stone",(Key.W,128),(Key.D,646));
#else
            yield return Interact("summer_stone");
#endif
            yield return Pick("buryBoth");
            Assert.IsTrue(State.summerStory.witnessedBurial && State.summerStory.knowsStone && State.summerStory.buriedPlane);
            Assert.AreEqual("buried",State.summerStory.letterWhere);
            Assert.IsTrue(HillSprite("L2 Settled soil").enabled);
            Assert.IsTrue(HillSprite("Neighbor").enabled, "She is still speaking as we brush off our hands.");
            yield return Shot("11d-stone");
            yield return Choose(0);
            Map().ReturnToStageMap();
            yield return Arrive(Street);
            Assert.IsFalse(State.summerStory.outdoor);
            StreetReachability(true);
            yield return Interact("summer_home");
            yield return Pick("next","advance");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("endEssay","endPage0");
            yield return Shot("11e-page");
            yield return Pick("endWrite0");
            Assert.AreEqual(8,State.summerStory.day);
            Assert.IsNotEmpty(State.summerStory.essay);
            yield return Shot("11f-last");
            yield return Choose(0);
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.SaveService.IsBusy,"done");
        }
    }
}
