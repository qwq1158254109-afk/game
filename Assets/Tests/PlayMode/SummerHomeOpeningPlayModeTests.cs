using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed class SummerHomeOpeningPlayModeTests
    {
        const string Study = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";
        const string Summer = "summer_home_opening_v1", Paper = "summer_home_opening_plane_read";

        [UnityTest]
        public IEnumerator RealTitleStartsAtHomeAndContinuesBothStoryVersionsWithoutReplacingOlderSlot()
        {
            if (!Application.isBatchMode) Assert.Ignore("Requires isolated batch-mode save slots.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"main menu");

            var named=new SaveSlotRepository(CampusWeekIdentity.SaveDirectory(app.SaveDirectory));
            var oldSlot=new SaveSlotId(0);
            const string oldName="春季旧档";
            var old=new GameSessionState {runId=Guid.NewGuid().ToString("N")};
            Assert.IsTrue(CampusWeekIdentity.Initialize(old,oldName));
            old.SetStoryFlag(CampusWeekIdentity.SchoolStart);
            old.SetStoryFlag(CampusWeekIdentity.PrologueComplete);
            old.locationState.currentLocationId="location_school";
            old.stageState.currentStage=MvpSampleDataFactory.CreateStoryStageSequence()[0];
            old.stageState.remainingTime=9;
            var codec=new SaveGameCodec(new SaveContentResolver());
            named.WriteChecked(oldSlot,codec.Capture(old,CampusYardLink.School,1,null,Vector2.down),null,()=>true);
            var prior=named.ReadSummary(oldSlot);
            Assert.IsTrue(prior.IsValid);
            Assert.That(prior.CampusPlayerName,Is.EqualTo(oldName));

            yield return Click("CampusWeekEntry");
            var input=Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName");
            input.text="小满";
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().path==Study &&
                app.Lifetime.IsActive && !app.Backend.IsBusy && !GameplayInputGate.IsBlocked,"new game releases control in summer study");
            var state=Object.FindAnyObjectByType<FullscreenMapSceneController>().sessionState;
            Assert.That(CampusWeekIdentity.NameOf(state),Is.EqualTo("小满"));
            Assert.IsTrue(state.HasStoryFlag(Summer));
            Assert.IsTrue(app.UsesCampusSlots);
            Assert.IsFalse(CampusWeekV2.IsActive(state));
            Assert.IsFalse(OpeningCutsceneState.Pending);
            Assert.IsNull(state.stageState.currentStage);
            Assert.That(state.timeActionState.currentPeriod,Is.EqualTo(TimePeriod.Morning));
            Assert.IsNull(Object.FindAnyObjectByType<OpeningCutsceneController>());

            var map=Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var desk=map.interactionTargets.Single(t=>t.interactionId=="activity_home_desk_plan");
            Assert.IsTrue(desk.CanSelect(map.playerController.transform.position,map.playerController.FacingDirection),
                "New game stands at the desk instead of walking across the room.");
            yield return Interact("activity_home_desk_plan");
            Assert.IsTrue(MapEventChoiceView.Instance.IsOpen);
            yield return Click("Choice0");
            yield return Click("Confirm");
            Assert.IsTrue(state.HasStoryFlag(Paper));
            Assert.IsTrue(MapEventChoiceView.Instance.IsOpen, "The letter waits for a reply, not a transient toast.");
            yield return Click("Cancel");
            yield return Until(()=>!GameplayInputGate.IsBlocked,"the choice to ignore the letter must release control");
            Assert.IsFalse(state.summerStory.spokeNeighbor || state.summerStory.wentOut);
            Assert.That(state.timeActionState.currentPeriod,Is.EqualTo(TimePeriod.Morning));
            Assert.That(named.ReadSummary(oldSlot).Revision,Is.EqualTo(prior.Revision));

            var newSlot=new SaveSlotId(1);
            SaveOperationResult saved=null;
            yield return app.SaveService.SaveAsync(newSlot,r=>saved=r);
            Assert.IsTrue(saved?.Success==true,saved?.ErrorCode);
            Assert.IsTrue(named.ReadSummary(newSlot).IsSummerOpening);
            Assert.That(named.ReadSummary(oldSlot).Revision,Is.EqualTo(prior.Revision));
            CommandResult back=null;
            yield return app.Backend.ReturnToMenuAsync(r=>back=r);
            Assert.IsTrue(back?.Success==true,back?.ErrorCode);
            yield return Click("DeskTitleContinue");
            yield return Until(()=>SceneManager.GetActiveScene().path==Study &&
                !app.Backend.IsBusy && app.Coordinator.State==PauseMenuState.Gameplay,"title continue summer");
            state=Object.FindAnyObjectByType<FullscreenMapSceneController>().sessionState;
            Assert.IsTrue(state.HasStoryFlag(Paper));
            Assert.IsNull(state.stageState.currentStage);
            Assert.IsFalse(OpeningCutsceneState.Pending);

            yield return app.Backend.ReturnToMenuAsync(r=>back=r);
            Assert.IsTrue(back?.Success==true,back?.ErrorCode);
            yield return Click("CampusWeekEntry");
            yield return Click("CampusWeekArchives");
            yield return Click("CampusWeekLoad");
            Assert.IsTrue(app.Coordinator.SelectSlot(oldSlot).Success);
            yield return app.Coordinator.ConfirmAsync();
            yield return Until(()=>SceneManager.GetActiveScene().path==CampusYardLink.School &&
                !app.Backend.IsBusy && app.Coordinator.State==PauseMenuState.Gameplay,"old first-week save restores its classroom");
            state=Object.FindAnyObjectByType<FullscreenMapSceneController>().sessionState;
            Assert.That(CampusWeekIdentity.NameOf(state),Is.EqualTo(oldName));
            Assert.IsTrue(CampusWeekV2.IsActive(state));
            Assert.IsFalse(state.HasStoryFlag(Summer));
            Assert.IsFalse(OpeningCutsceneState.Pending);

            // The old entry, timetable and direct library saves keep their original route.
            yield return Travel("location_school","SchoolFrontGateRoom");
            Assert.AreSame(state, Map().sessionState);
            Assert.AreEqual("location_school", state.locationState.currentLocationId);
            Assert.IsFalse(Map().interactionTargets.Any(t => t.interactionId == "gate_to_library" && t.isActiveAndEnabled),
                "The summer gate wing must not expose a new route to spring library activities.");
            yield return Travel("location_library", CampusSchoolWalk.Library);
            Assert.AreEqual("location_library", state.locationState.currentLocationId);
            Assert.IsTrue(Map().interactionTargets.Any(t => t.interactionId == "library_exit" && t.isActiveAndEnabled));
            Assert.IsFalse(Map().interactionTargets.Any(t => t.interactionId == "library_to_gate" && t.isActiveAndEnabled));

            var shelf = Map().interactionTargets.Single(t => t.interactionId == CampusWeekLibraryFoldout.ShelfId);
            var reading = Map().interactionTargets.Single(t => t.interactionId == CampusWeekLibraryFoldout.TableId);
            Assert.AreEqual("MobileBookshelf", shelf.gameObject.name);
            Assert.IsTrue(shelf.isActiveAndEnabled);
            Assert.AreEqual("ReadingTable_BottomLeft", reading.gameObject.name);
            Assert.IsTrue(reading.CanSelect(new Vector2(-5.64f, -2.05f), Vector2.left));
            TestContext.WriteLine("R9B: legacy spring save retains both working foldout interaction points.");

            // Exercise old commerce on the actual loaded spring archive. The title's
            // New Game is deliberately summer, not a substitute for an old save.
            yield return Travel("location_shop", "ShopMapScene");
            state.timeActionState.currentPeriod = TimePeriod.Afternoon;
            state.playerState.money = 20;
            yield return Interact("action_shop_browse_goods");
            var oldShop = Map().shopView;
            Assert.IsTrue(oldShop.panelRoot.activeInHierarchy);
            Assert.AreEqual(new Vector2(1200f, 620f), ((RectTransform)oldShop.panelRoot.transform).sizeDelta);
            Assert.AreEqual("ShopOwnerElder", oldShop.portraitImage.sprite.name);
            yield return CampusWeekPresentationCapturePlayModeTests.Record("Spring-Shop-R12-legacy");
            var merchant = Map().interactionTargets.Single(t => t.interactionId == "action_shop_browse_goods");
            Assert.AreEqual("ShopOwnerElderIdle64", merchant.GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreEqual(Color.white, merchant.GetComponent<MapInteractionStateVisual>().nearbyColor);
            Assert.AreEqual("返回地图", oldShop.closeButton.GetComponentInChildren<Text>().text);
            CollectionAssert.AreEqual(new[] { CampusWeekEconomy.Snack, CampusWeekEconomy.Bookmark, CampusWeekEconomy.PencilCase },
                oldShop.stockItems.Select(item => item.itemId).ToArray());
            var bookmark = CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark);
            yield return Press("ShopItem_1");
            Assert.AreEqual(20, state.playerState.money, "Old stock still previews without charging.");
            yield return Press("Checkout");
            Assert.AreEqual(20 - bookmark.price, state.playerState.money);
            Assert.IsTrue(state.itemInventory.ownedItems.Contains(bookmark));
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "spring shop closed");
            Assert.That(named.ReadSummary(oldSlot).Revision,Is.EqualTo(prior.Revision));
            back = null;
            yield return app.Backend.ReturnToMenuAsync(r => back = r);
            Assert.IsTrue(back?.Success == true, back?.ErrorCode);
            yield return Until(() => !app.Lifetime.IsActive && !app.Backend.IsBusy &&
                app.Coordinator.State == PauseMenuState.Title, "release the test session before the next fixture");
        }
    }
}
