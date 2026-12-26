using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        const string OutdoorFreezerTarget = "summer_counter_outside";
        const string HistoricalShopRoom = "ShopMapScene";

        static IEnumerator StartSummerShopRun()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only isolated batch saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            StringAssert.Contains("PauseBatchTests", GameApplicationRuntime.Instance.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "title");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
        }

        static IEnumerator OpenStreetFreezer(bool walkFromHome = false)
        {
#if UNITY_EDITOR
            if (walkFromHome)
                yield return WalkTo(OutdoorFreezerTarget, (Key.W, 325), (Key.A, 261), (Key.W, 258), (Key.A, 73), (Key.W, 244));
            else
                yield return WalkTo(OutdoorFreezerTarget);
#else
            yield return Interact(OutdoorFreezerTarget);
#endif
            Assert.AreEqual(Street, SceneManager.GetActiveScene().name, "E must not load a separate shop scene.");
            Assert.AreEqual("location_park", State.locationState.currentLocationId, "The purchase must not rebind the save's map.");
            Assert.IsTrue(Map().shopView?.panelRoot?.activeInHierarchy == true, "E at the street freezer opens the shelf.");
        }

        [UnityTest]
        public IEnumerator SummerShopLegacyShelfKeepsCheckout()
        {
            yield return StartSummerShopRun();
            var map = Map();
            var state = State;
            int before = state.playerState.money;
            int day = state.summerStory.day;
            int actions = state.timeActionState.currentActionPoints;
            int held = state.itemInventory?.ownedItems?.Count ?? 0;
            state.playerState.energy = Mathf.Max(0, state.playerState.maxEnergy - 10); // Isolated recovery fixture.
            int energy = state.playerState.energy;
            yield return OpenStreetFreezer(true);
            Assert.AreSame(map, Map());
            var period = state.timeActionState.currentPeriod;
            int minute = state.summerStory.minuteOfDay;
            var onStreet = map.playerController.transform.position;
            Assert.AreEqual(before, state.playerState.money);
            Assert.IsFalse(state.locationState.visitedLocationIds.Contains("location_shop"));
            Assert.IsFalse(state.summerStory.heardDetour, "Browsing is not hearing the truck clue.");
            var shop = map.shopView;
            Assert.AreEqual("ShopOwnerElder", shop.portraitImage.sprite.name);
            Assert.AreEqual("回到老街", shop.closeButton.GetComponentInChildren<Text>().text);
            CollectionAssert.AreEqual(new[] { "冰棍", "橘子汽水", "山楂片" }, shop.stockItems.Select(x => x.displayName).ToArray());
            Assert.AreEqual("冰棍", shop.stockItems[0].displayName);
            Assert.AreEqual(1, shop.stockItems[0].price);
            Assert.IsEmpty(shop.shopCards);
            Assert.IsFalse(shop.cardListRoot.gameObject.activeInHierarchy);
            Assert.IsFalse(shop.GetComponentsInChildren<Button>(true).Single(b => b.name == "TabCard").gameObject.activeSelf);
            Assert.AreEqual("¥" + before, shop.moneyText.text);
            Assert.IsTrue(GameplayInputGate.IsBlocked);
            yield return Until(() => map.promptView?.panelRoot?.activeInHierarchy != true, "world hint hides while the shelf owns input");
            Assert.IsFalse(LiveCheckout(shop).IsInteractable(), "Preview alone must not arm payment.");
            Assert.AreEqual("可购买", FreezerLabel(shop));
            yield return Shot("Shop-Legacy-ready");
            var panel = (RectTransform)shop.panelRoot.transform;
            Assert.AreEqual(new Vector2(1200f, 660f), panel.sizeDelta);
            Assert.IsNull(panel.Find("Receipt"), "The summer shop no longer uses the receipt screen.");
            Assert.NotNull(panel.Find("Counter/CounterLedge"));
            Assert.NotNull(panel.Find("Counter/DialoguePaper/ClerkLine"));
            Assert.NotNull(panel.Find("CounterLedger/Wallet"));
            Assert.AreEqual(shop.stockItems.Count, shop.stockListRoot.GetComponentsInChildren<Button>(true).Length,
                "Unstocked paper space must not become fake products or keyboard focus stops.");
            Assert.AreEqual(new Vector2(49f, -127f), shop.portraitRoot.anchoredPosition);
            Assert.AreEqual(new Vector2(382f, 369f), shop.portraitRoot.sizeDelta);
            Assert.AreEqual(new Vector2(382f, 369f), shop.portraitImage.rectTransform.sizeDelta);
            Assert.IsTrue(shop.portraitImage.isActiveAndEnabled);
            Assert.AreEqual(new Vector2(521f, -158f), shop.stockListRoot.anchoredPosition);
            Assert.AreEqual(new Vector2(652f, 219f), shop.stockListRoot.sizeDelta);
            var item = (RectTransform)shop.stockListRoot.Find("ShopItem_0");
            Assert.AreEqual(new Vector2(208f, 218f), item.sizeDelta);
            var icon = item.Find("MerchandiseFrame/ItemIcon").GetComponent<Image>();
            Assert.AreEqual(new Vector2(64f, 64f), icon.rectTransform.sizeDelta);
            Assert.NotNull(icon.sprite);
            var glass = panel.Find("Counter/CounterLedge").GetComponent<Image>();
            Assert.That(glass.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.IsFalse(glass.raycastTarget, "The illustrated counter ledge must not cover a clickable control.");
            var title = item.Find("Text").GetComponent<Text>();
            Assert.AreEqual("冰棍", title.text);
            Assert.IsTrue(title.cachedTextGenerator.Populate(title.text, title.GetGenerationSettings(title.rectTransform.rect.size)));
            Assert.Greater(title.cachedTextGenerator.verts.Count, 4, "The item title must fit and render on both tested sizes.");
            var price = item.Find("ShelfLabel/Price").GetComponent<Text>();
            Assert.AreEqual("¥1", price.text);
            Assert.IsTrue(price.cachedTextGenerator.Populate(price.text, price.GetGenerationSettings(price.rectTransform.rect.size)));
            Assert.Greater(price.cachedTextGenerator.verts.Count, 4, "The shelf price must actually render.");
            Assert.AreEqual("ShopItem_0", UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name);
            InventoryPanelView.Ensure().Open(state);
            Assert.IsFalse(InventoryPanelView.Ensure().IsOpen, "The freezer shares the shop modal input gate.");

            yield return Press("ShopItem_0");
            yield return Press("ShopItem_0"); // Even accidental double-selection is just a preview.
            Assert.AreEqual(before, state.playerState.money);
            Assert.AreNotEqual(day, state.summerStory.iceDay);
            Assert.IsTrue(LiveCheckout(shop).IsInteractable());
            Assert.AreEqual("已选中", FreezerLabel(shop));
            Assert.IsTrue(item.Find("SelectedBrass").gameObject.activeInHierarchy);
            var balance = panel.Find("BalancePreview").GetComponent<Text>();
            Assert.AreEqual("付款后剩 ¥" + (before - 1), balance.text);
            StringAssert.Contains("确认后才扣款", shop.feedbackText.text);
            yield return Shot("Shop-Legacy-review");
            Assert.IsTrue(CampusJournalModal.TryCloseActive());
            yield return Until(() => !GameplayInputGate.IsBlocked, "cancel shop visit releases input");
            Assert.AreEqual(before, state.playerState.money);
            Assert.IsFalse(state.summerStory.heardDetour);
            Assert.AreSame(map, Map());
            Assert.That(Vector2.Distance(onStreet, map.playerController.transform.position), Is.LessThan(.05f));
            Assert.AreNotEqual(day, state.summerStory.iceDay);

            yield return OpenStreetFreezer();
            Assert.IsFalse(LiveCheckout(shop).IsInteractable(), "A cancelled selection must not arm the next visit.");
            yield return Press("ShopItem_0");
            yield return null; // Let the selection tap leave the normal sound queue first.
            yield return Press("Checkout", submit: true, repeat: true);
            yield return null;
            Assert.AreEqual(before - 1, state.playerState.money);
            Assert.AreEqual(day, state.summerStory.iceDay);
            Assert.AreEqual(held, state.itemInventory?.ownedItems?.Count ?? 0, "The ice pop is eaten at the counter.");
            Assert.AreEqual(day, state.timeActionState.currentDay);
            Assert.AreEqual(period, state.timeActionState.currentPeriod);
            Assert.AreEqual(actions, state.timeActionState.currentActionPoints);
            Assert.AreEqual(minute, state.summerStory.minuteOfDay, "The modal does not advance outside travel time.");
            Assert.AreEqual(Mathf.Min(state.playerState.maxEnergy, energy + 8), state.playerState.energy);
            Assert.IsFalse(state.summerStory.heardDetour, "A payment cannot grant a story clue.");
            Assert.IsFalse(item.Find("SelectedBrass").gameObject.activeSelf);
            Assert.AreEqual("", balance.text);
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            StringAssert.Contains("当场", shop.feedbackText.text);
            Assert.AreEqual("已支付", FreezerLabel(shop));
            Assert.AreEqual("¥" + (before - 1), shop.moneyText.text);
            Assert.AreEqual("CloseButton", UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name);
            yield return Shot("Shop-Legacy-paid");
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close shelf");
            Assert.AreSame(map, Map());
            yield return OpenStreetFreezer();
            yield return Press("ShopItem_0");
            StringAssert.Contains("今天卖完", shop.feedbackText.text);
            Assert.AreEqual("今天卖完了", FreezerLabel(shop));
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            Assert.AreEqual(before - 1, state.playerState.money);
            yield return Shot("Shop-Legacy-sold-out");
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close sold out shelf");
            yield return Interact("summer_shop");
            Assert.IsFalse(State.summerStory.heardDetour, "Waiting at the door does not hear the story automatically.");
            yield return Pick("askTruck");
            Assert.AreEqual("ShopOwnerElder", GameObject.Find("SpeakerPortrait").GetComponent<Image>().sprite.name);
            yield return Shot("Shop-Legacy-dialogue");
            Assert.IsTrue(State.summerStory.heardDetour);
            Assert.AreEqual(before - 1, State.playerState.money, "Asking once is free.");
            yield return Choose(0);
            yield return Interact("summer_home");
            yield return Pick("next", "advance");
            yield return Arrive(Study);
            yield return OpenDeskInPlace();
            yield return Pick("out");
            yield return Arrive(Street);
            yield return OpenStreetFreezer(true);
            Assert.AreEqual("可购买", FreezerLabel(Map().shopView), "The next date restocks the same one slot.");
            Assert.IsTrue(CampusJournalModal.TryCloseActive());
            yield return Until(() => !GameplayInputGate.IsBlocked, "close preview before low-funds fixture");
            State.playerState.money = 0; // Isolated poor-customer fixture, not a manufactured sale.
            yield return OpenStreetFreezer();
            yield return Press("ShopItem_0");
            StringAssert.Contains("余额不足", Map().shopView.feedbackText.text);
            Assert.IsFalse(LiveCheckout(Map().shopView).IsInteractable());
            yield return Shot("Shop-Legacy-no-money");
            Assert.AreEqual(0, State.playerState.money);
            Assert.AreEqual(day, State.summerStory.iceDay);
            Assert.IsTrue(CampusJournalModal.TryCloseActive());
        }

        [UnityTest]
        public IEnumerator SummerHistoricalShopNightSaveHasAnExitButNoSecondRegister()
        {
            yield return StartSummerShopRun();
            yield return EnterHistoricalShopRoom();
            var app = GameApplicationRuntime.Instance;
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.Backend.IsBusy && !app.SaveService.IsBusy, "idle historical room");
            State.summerStory.minuteOfDay = 1200; SummerStory.SyncClock(State);
            int before = State.playerState.money, energy = State.playerState.energy;
            var slot = app.SaveService.GetSlotSummaries().LastOrDefault(x => x.IsEmpty && x.IsValid && !x.SlotId.IsAutomatic);
            Assert.NotNull(slot);
            SaveOperationResult saved = null; yield return app.SaveService.SaveAsync(slot.SlotId, r => saved = r);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
            LoadOperationResult disk = null; yield return app.SaveService.LoadAsync(slot.SlotId, r => disk = r);
            Assert.IsTrue(disk?.Success == true, disk?.ErrorCode);
            StringAssert.EndsWith("/ShopMapScene.unity", disk.State.Record.scenePath);
            CommandResult restored = null; yield return app.Backend.RestoreAsync(disk.State, r => restored = r);
            Assert.IsTrue(restored?.Success == true, restored?.ErrorCode);
            yield return Arrive(HistoricalShopRoom);
            Assert.IsTrue(SummerStory.StoreClosed(State.summerStory));
#if UNITY_EDITOR
            yield return WalkTo(IceCounterTarget, (Key.W, 407), (Key.A, 189), (Key.W, 198), (Key.D, 367));
#else
            yield return Interact(IceCounterTarget);
#endif
            yield return Until(() => Object.FindObjectsByType<Text>().Any(x => x.isActiveAndEnabled && x.text.Contains("打烊")), "original room explains its shutter");
            Assert.IsFalse(Map().shopView?.panelRoot?.activeInHierarchy == true);
            yield return Interact("exit_shop");
            yield return Arrive(Street);
            Assert.AreEqual("location_park", State.locationState.currentLocationId);
            Assert.AreEqual(before, State.playerState.money); Assert.AreEqual(energy, State.playerState.energy);
            Assert.AreNotEqual(State.summerStory.day, State.summerStory.iceDay);
        }

        static IEnumerator EnterHistoricalShopRoom()
        {
            // The production route is intentionally internal. Exercise it only to write
            // a real isolated fixture with the historical room's scene and player spawn.
            const System.Reflection.BindingFlags access =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var visit = typeof(SceneTransitionManager).GetMethod("VisitSummer", access);
            Assert.NotNull(visit, "The historical shop save route must remain supported.");
            visit.Invoke(SceneTransitionManager.Instance, new object[] { State, "shop", false });
            yield return Arrive(HistoricalShopRoom);
        }

        [UnityTest]
        public IEnumerator SummerHistoricalShopSaveStillLoadsAndExits()
        {
            yield return StartSummerShopRun();
            var state = State;
            var app = GameApplicationRuntime.Instance;
            // Only the fixture uses the historical route. The player's new E entry stays outside.
            yield return EnterHistoricalShopRoom();
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.Backend.IsBusy && !app.SaveService.IsBusy,
                "stable historical room save");
            var slot = app.SaveService.GetSlotSummaries().LastOrDefault(x => x.IsEmpty && x.IsValid && !x.SlotId.IsAutomatic);
            Assert.NotNull(slot, "This test uses a fresh slot in PauseBatchTests, not a production save.");
            SaveOperationResult saved = null;
            yield return app.SaveService.SaveAsync(slot.SlotId, r => saved = r);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
            LoadOperationResult disk = null;
            yield return app.SaveService.LoadAsync(slot.SlotId, r => disk = r);
            Assert.IsTrue(disk?.Success == true, disk?.ErrorCode);
            StringAssert.EndsWith("/ShopMapScene.unity", disk.State.Record.scenePath);
            Assert.AreEqual("location_shop", disk.State.Session.locationState.currentLocationId);

            CommandResult restored = null;
            yield return app.Backend.RestoreAsync(disk.State, r => restored = r);
            Assert.IsTrue(restored?.Success == true, restored?.ErrorCode);
            yield return Arrive(HistoricalShopRoom);
            Assert.AreEqual(state.runId, State.runId);
            Assert.AreEqual(state.playerState.money, State.playerState.money);
            yield return OpenSummerCounter(true);
            var shop = Map().shopView;
            Assert.AreEqual("ShopOwnerElder", shop.portraitImage.sprite.name);
            Assert.AreEqual("回到店里", shop.closeButton.GetComponentInChildren<Text>().text);
            Assert.AreEqual(new Vector2(1200f, 660f), ((RectTransform)shop.panelRoot.transform).sizeDelta);
            Assert.IsTrue(ShopIceOnShelf(), "The old shop can still present the player's ice.");
            yield return Shot("Shop-Legacy-loaded-interior");
            yield return Press("ShopItem_0");
            Assert.IsTrue(LiveCheckout(shop).IsInteractable());
            yield return Press("Checkout");
            Assert.AreEqual(state.playerState.money - 1, State.playerState.money);
            Assert.IsFalse(ShopIceOnShelf());
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "close restored counter");
            yield return Interact("exit_shop");
            yield return Arrive(Street);
            Assert.AreEqual("location_park", State.locationState.currentLocationId);
            Assert.AreEqual(State.summerStory.day, State.summerStory.iceDay);
            Assert.IsFalse(State.summerStory.heardDetour);
        }
    }
}
