using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed class CampusGatePlayModeTests
    {
        [UnityTest]
        public IEnumerator WorldMapArrivesAtGateAndGateConnectsToSchool()
        {
            if (!Application.isBatchMode) Assert.Ignore("Uses isolated batch saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true &&
                app.Coordinator.State==PauseMenuState.Title,"title ready");
            Assert.True(app.SelectCampusSlots(false));
            app.Coordinator.BeginNewGame();
            yield return app.Coordinator.ConfirmAsync();
            yield return Until(()=>Map()?.sessionState!=null && !app.Backend.IsBusy,"game ready");
            yield return ReadStory();
            var player = Map().playerController;
            var state = Map().sessionState;
            int ap = state.timeActionState.currentActionPoints, time = state.stageState.remainingTime;
            Map().ReturnToStageMap();
            yield return Until(()=>SceneManager.GetActiveScene().name=="StageHubMapScene" &&
                Object.FindAnyObjectByType<StageHubSelectionController>()?.locationInfoView?.confirmButton!=null, "world map interface");
            var mapUi = Object.FindAnyObjectByType<StageHubSelectionController>();
            mapUi.SelectNode(mapUi.nodes.Single(n=>n.locationId=="location_school"));
            Assert.That(mapUi.locationInfoView.confirmButtonText.text, Is.EqualTo("前往校门"));
            Assert.That(mapUi.locationInfoView.confirmButton.interactable, Is.True);
            mapUi.locationInfoView.confirmButton.onClick.Invoke();
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolFrontGateRoom" && Map()?.playerController==player &&
                !GameplayInputGate.IsBlocked, "world map led to school gate");
            Assert.AreSame(player, Map().playerController);
            Assert.That(Map().player.position.y, Is.EqualTo(-2.65f).Within(.08f));
            Assert.That(Map().defaultSpawnPointId, Is.EqualTo("gate_from_world"));
            Assert.That(Map().displayName, Is.EqualTo("校门"));
            Assert.That(GameObject.Find("SchoolArtRoot").GetComponent<SpriteRenderer>().sprite.pixelsPerUnit, Is.EqualTo(64));
            var exit = Object.FindObjectsByType<MapInteractionTarget>().Single(x=>x.interactionId=="gate_to_world");
            Assert.That(exit.CanSelect(player.transform.position,player.FacingDirection),Is.False,"arrival does not focus leaving school");
            Assert.That(state.stageState.remainingTime, Is.EqualTo(time));
            Assert.That(state.timeActionState.currentActionPoints, Is.EqualTo(ap));

            var output=Environment.GetEnvironmentVariable("STUDENTGROWTH_GATE_CAPTURE");
            if(!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                StringAssert.StartsWith(Path.GetFullPath("Logs")+Path.DirectorySeparatorChar,Path.GetFullPath(output));
                Directory.CreateDirectory(output);
                yield return Until(()=>Object.FindAnyObjectByType<LocationToastView>() == null,"gate arrival banner fades");
                var capture=typeof(CampusWeekPresentationCapturePlayModeTests)
                    .GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);
                yield return (IEnumerator)capture.Invoke(null,new object[]{output,"school-gate"});
            }

            yield return Interact("gate_to_world");
            yield return Until(()=>SceneManager.GetActiveScene().name=="StageHubMapScene" &&
                Object.FindAnyObjectByType<StageHubMapSceneController>()?.locationSceneRouter!=null, "leave through gate");
            var route=Object.FindAnyObjectByType<StageHubMapSceneController>().locationSceneRouter.EnterLocationScene("location_school");
            Assert.True(route.success && route.didLoadUnityScene,route.message);
            yield return CrossSchoolGate();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("SchoolMapScene"));
            Assert.AreSame(player, Map().playerController);
            Assert.That(state.stageState.remainingTime, Is.EqualTo(time));
            Assert.That(state.timeActionState.currentActionPoints, Is.EqualTo(ap));

            // The opening must still be allowed to start directly in the classroom.
            CommandResult reset = null;
            yield return app.Backend.ReturnToMenuAsync(r=>reset=r);
            Assert.True(reset?.Success==true,reset?.ErrorCode);
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName").text="林知夏";
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolMapScene" && Map()?.sessionState!=null &&
                app.Lifetime.IsActive && !app.Backend.IsBusy && !GameplayInputGate.IsBlocked,"campus opening finishes");
            state = Map().sessionState;
            var campusPlayer = Map().playerController;
            Assert.True(state.HasStoryFlag(CampusWeekIdentity.SchoolStart));
            int before = state.timeActionState.currentActionPoints;
            yield return Travel("location_school","SchoolFrontGateRoom");
            var building = GameObject.Find("gate_to_building").GetComponent<RoomDoor>();
            Assert.That(building.targetSceneName, Is.EqualTo("SchoolCorridorRoom"));
            Assert.NotNull(building.GetComponent<CampusSchoolWalk>());
            yield return Interact("gate_to_building");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolCorridorRoom" &&
                Map()?.playerController==campusPlayer && !GameplayInputGate.IsBlocked,"gate to corridor");
            void CheckArrival(Vector2 position, Vector2 facing, string returnId)
            {
                Assert.That(Vector2.Distance(campusPlayer.transform.position,position),Is.LessThan(.09f),returnId);
                Assert.That(campusPlayer.FacingDirection,Is.EqualTo(facing),returnId);
                var back=GameObject.Find(returnId).GetComponent<MapInteractionTarget>();
                Assert.False(back.CanSelect(campusPlayer.transform.position,facing),"return already focused: "+returnId);
            }
            CheckArrival(new Vector2(0,-3),Vector2.up,"corridor_to_gate");
            Assert.That((Vector2)GameObject.Find("corridor_to_gate").transform.position,Is.EqualTo(new Vector2(0,-5)));
            Assert.That((Vector2)GameObject.Find("corridor_to_field").transform.position,Is.EqualTo(new Vector2(10,1)));
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                yield return Until(()=>Object.FindAnyObjectByType<LocationToastView>() == null,"corridor arrival banner fades");
                yield return PanelCapture(output,"corridor-from-gate");
            }
            yield return Interact("corridor_to_field");
            yield return Until(()=>SceneManager.GetActiveScene().name==CampusSchoolWalk.Field &&
                Map()?.playerController==campusPlayer && !GameplayInputGate.IsBlocked,"east exit leads to playground");
            CheckArrival(SchoolFieldLayout.EntranceSpawn,Vector2.down,"field_to_corridor");
            yield return Interact("field_to_corridor");
            yield return Until(()=>SceneManager.GetActiveScene().name==CampusSchoolWalk.Corridor &&
                Map()?.playerController==campusPlayer && !GameplayInputGate.IsBlocked,"field returns to east exit");
            CheckArrival(new Vector2(8.1f,1),Vector2.left,"corridor_to_field");
            yield return Interact("corridor_to_school");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolMapScene" &&
                Map()?.playerController==campusPlayer && !GameplayInputGate.IsBlocked,"corridor to classroom");
            yield return Interact("school_to_corridor");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolCorridorRoom" && !GameplayInputGate.IsBlocked,"return to corridor");
            yield return Interact("corridor_to_gate");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolFrontGateRoom" && !GameplayInputGate.IsBlocked,"corridor to gate");
            CheckArrival(new Vector2(0,1.95f),Vector2.down,"gate_to_building");
            Assert.That(state.timeActionState.currentActionPoints, Is.EqualTo(before));

            // A fresh UI fixture deliberately sets the time and balance without testing plot advancement.
            state.timeActionState.currentPeriod = TimePeriod.Afternoon;
            state.playerState.money = 20;
            yield return Travel("location_shop","ShopMapScene");
            yield return Interact("action_shop_browse_goods");
            var shop = Map().shopView;
            Assert.NotNull(shop);
            Assert.That(shop.portraitImage.sprite.name, Is.EqualTo("ShopOwnerElder"));
            Assert.True(shop.portraitImage.preserveAspect);
            Assert.True(GameplayInputGate.IsBlocked,"the shop is a modal, not an overlay that lets the player walk");
            var bag = InventoryPanelView.Ensure();
            bag.Open(state);
            Assert.False(bag.IsOpen,"the shop blocks a second inventory overlay");
            var bookmark = CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark);
            var product = shop.stockListRoot.Find("ShopItem_1").GetComponent<Button>();
            var checkout = shop.GetComponentsInChildren<Button>().Single(b=>b.name=="Checkout");
            int cash = state.playerState.money;
            product.onClick.Invoke();
            Assert.That(state.playerState.money, Is.EqualTo(cash),"preview must not charge");
            Assert.That(checkout.IsInteractable());
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                yield return PanelCapture(output,"shop-desk");
            checkout.onClick.Invoke();
            Assert.That(state.playerState.money, Is.EqualTo(cash-bookmark.price));
            Assert.That(state.itemInventory.ownedItems.Count(i=>i!=null && i.itemId==bookmark.itemId), Is.EqualTo(1));
            Assert.True(CampusJournalModal.TryCloseActive(),"Esc takes the normal modal close route");
            yield return Until(()=>!GameplayInputGate.IsBlocked,"shop releases its input gate");
            yield return null;
            var thanks = GameObject.Find("NpcReaction")?.GetComponent<SpriteRenderer>();
            Assert.That(thanks != null && thanks.enabled && thanks.sprite?.name == "NpcReaction_Thanks", Is.True, "completed purchase shows a visible NPC reaction after closing");
            bag.Open(state);
            Assert.True(bag.IsOpen);
            yield return null;
            var cell=bag.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Slot",StringComparison.Ordinal) &&
                b.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(bookmark.displayName)));
            cell.onClick.Invoke();
            Assert.That(state.itemInventory.ownedItems.Any(i=>i!=null && i.itemId==bookmark.itemId));
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                yield return PanelCapture(output,"bag-desk");
            bag.Close();
            yield return Until(()=>!GameplayInputGate.IsBlocked,"bag releases its input gate");
            yield return Travel("location_library","LibraryMapScene");
            yield return Interact("library_librarian");
            var libraryCounter = Map().shopView;
            Assert.NotNull(libraryCounter);
            Assert.That(libraryCounter.portraitImage.sprite.name, Is.EqualTo("LibrarianApproved"));
            Assert.True(libraryCounter.portraitImage.preserveAspect);
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                yield return PanelCapture(output,"librarian-desk");
            Assert.True(CampusJournalModal.TryCloseActive());
            yield return Until(()=>!GameplayInputGate.IsBlocked,"library releases its input gate");
            yield return null;
            Assert.That(GameObject.Find("NpcReaction"), Is.Null, "browsing without a purchase does not trigger a reaction");
            reset = null;
            yield return app.Backend.ReturnToMenuAsync(r=>reset=r);
            Assert.True(reset?.Success==true,reset?.ErrorCode);
        }

        private static IEnumerator PanelCapture(string output,string name)
        {
            var capture=typeof(CampusWeekPresentationCapturePlayModeTests)
                .GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);
            return (IEnumerator)capture.Invoke(null,new object[]{output,name});
        }
    }
}
