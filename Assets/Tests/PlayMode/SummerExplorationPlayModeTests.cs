#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    // Start from the live title every time. WalkTo uses a temporary InputSystem
    // keyboard; Pick selects and confirms the offered buttons (never dispatches a
    // story command). No teleports or production saves. The night fixture alone
    // sets the clock explicitly to test a boundary without a long idle wait.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator ExplorationTitle()
        {
            if (!Application.isBatchMode) Assert.Ignore("Batch-only temporary profile.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            StringAssert.Contains("PauseBatchTests", GameApplicationRuntime.Instance.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "title");
            yield return Click("CampusWeekEntry");
            yield return Until(() => Object.FindObjectsByType<InputField>().Any(f => f.name == "CampusWeekPlayerName"), "summer name entry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(Study);
            Assert.AreEqual(1, State.summerStory.day);
            yield return WalkTo(Desk);
        }

        static IEnumerator ExplorationRestore()
        {
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => !GameplayInputGate.IsBlocked && !app.Backend.IsBusy && !app.SaveService.IsBusy, "desk checkpoint");
            int day = State.summerStory.day, minute = State.summerStory.minuteOfDay, energy = State.playerState.energy;
            var slot = app.SaveService.GetSlotSummaries().LastOrDefault(x => x.IsEmpty && x.IsValid && !x.SlotId.IsAutomatic);
            Assert.NotNull(slot, "Use a vacant batch slot, never overwrite another run.");
            SaveOperationResult saved = null;
            yield return app.SaveService.SaveAsync(slot.SlotId, r => saved = r);
            Assert.IsTrue(saved?.Success == true, saved?.ErrorCode);
            LoadOperationResult disk = null;
            yield return app.SaveService.LoadAsync(slot.SlotId, r => disk = r);
            Assert.IsTrue(disk?.Success == true, disk?.ErrorCode);
            Assert.AreEqual(day, disk.State.Session.summerStory.day);
            Assert.That(disk.State.Session.summerStory.minuteOfDay, Is.InRange(minute, minute + 1));
            CommandResult restore = null;
            yield return app.Backend.RestoreAsync(disk.State, r => restore = r);
            Assert.IsTrue(restore?.Success == true, restore?.ErrorCode);
            yield return Arrive(Study);
            Assert.AreEqual(day, State.summerStory.day);
            Assert.AreEqual(energy, State.playerState.energy);
            TestContext.WriteLine($"After disk reload: D{day}, minute {State.summerStory.minuteOfDay}, energy {energy}.");
        }

        [UnityTest]
        public IEnumerator SummerExplorationLeaveTheFirstPageUntouched()
        {
            yield return ExplorationTitle();
            yield return Shot("V14-01-home");
            yield return SelectStory("屋里");
            yield return Pick("next", "advance");
            yield return Arrive(Study);
            yield return ExplorationRestore();
            var t = State.summerStory;
            Assert.AreEqual(2, t.day);
            Assert.IsFalse(t.wentOut || t.spokeNeighbor || t.metGirl || t.waitPromise || t.metBoy || t.metComic);
            Assert.IsEmpty(t.flights);
            Assert.IsFalse(SummerChallenge.Knows(State, "trial"));
            yield return WalkTo(Desk);
            yield return Pick("out");
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.wentOut);
            Assert.IsFalse(State.summerStory.waitedInVain);
        }

        [UnityTest]
        public IEnumerator SummerExplorationMapLandsByTheIceboxWithoutSpending()
        {
            yield return ExplorationTitle();
            yield return Pick("out");
            yield return Arrive(Street);
            StreetReachability(false);
            int money = State.playerState.money;
            int energy = State.playerState.energy;
            yield return ViewWorldMap();
            Assert.IsTrue(PlaceOnMap("location_shop").CanConfirm);
            yield return Press(TravelCanvas().locationInfoView.confirmButton.name);
            yield return Until(() => !SceneTransitionManager.HasActiveTransition && !GameplayInputGate.IsBlocked &&
                Map()?.playerController?.facingInteractor?.currentTarget?.interactionId == "summer_counter_outside", "arrive by the actual freezer");
            yield return Arrive(Street);
            var origin = Map();
            var point = origin.playerController.transform.position;
            Assert.Less(Vector2.Distance(point, new Vector2((73-384)/32f, (294-244)/32f)), .09f);
            Assert.AreEqual("location_park", State.locationState.currentLocationId);
            Assert.IsFalse(origin.shopView.panelRoot.activeInHierarchy);
            yield return WalkTo("summer_counter_outside");
            Assert.IsTrue(origin.shopView.panelRoot.activeInHierarchy);
            yield return Press("CloseButton");
            yield return Until(() => !GameplayInputGate.IsBlocked, "remain by the street freezer");
            Assert.AreSame(origin, Map());
            Assert.Less(Vector2.Distance(point, origin.playerController.transform.position), .01f);
            Assert.AreEqual(money, State.playerState.money);
            Assert.AreEqual(energy, State.playerState.energy);
            Assert.IsFalse(State.summerStory.heardDetour || State.summerStory.toldGirl);
        }

        [UnityTest]
        public IEnumerator SummerExplorationCompareRealFlightsAndReturnTomorrow()
        {
            yield return ExplorationTitle();
            yield return SelectStory("另折");
            yield return Pick("airNear", "airFly");
            Assert.IsFalse(SummerChallenge.Knows(State, "trial"));
            yield return Pick("airAgain", "airWing", "airLog", "airCompare");
            Assert.AreEqual(2, State.summerStory.flights.Count);
            Assert.IsTrue(SummerChallenge.Knows(State, "trial"));
            Assert.IsFalse(SummerChallenge.Equipped(State, "trial"));
            yield return Shot("V14-02-plane");
            yield return Click("Cancel");
            yield return WalkTo(Desk);
            yield return Pick("other", "next", "advance");
            yield return Arrive(Study);
            yield return ExplorationRestore();
            Assert.AreEqual(2, State.summerStory.flights.Count);
            Assert.IsTrue(SummerChallenge.Knows(State, "trial"));
            yield return WalkTo(Desk);
            yield return Pick("air", "airRecall");
            yield return new WaitForSecondsRealtime(4.45f);
            yield return Shot("V14-03-repeat-yesterday");
            yield return ExplorationKeyboard(CompareAgain);
            var flights = State.summerStory.flights;
            Assert.AreEqual(3, flights.Count);
            Assert.AreEqual(2, flights[2].day);
            Assert.AreEqual(2, State.summerStory.flightReturnDay);
            Assert.AreEqual(flights[1].plane, flights[2].plane);
            Assert.AreEqual(flights[1].wing, flights[2].wing);
            Assert.IsFalse(State.summerStory.wentOut);
            yield return Click("Cancel");
        }

        [UnityTest]
        public IEnumerator SummerExplorationWalkTheBackLaneTwiceWithoutAPromise()
        {
            yield return ExplorationTitle();
            int startingMoney = State.playerState.money;
            int energy = State.playerState.energy;
            yield return SelectStory("出门");
            yield return Arrive(Street);
            int leftAt = State.summerStory.minuteOfDay, actions = State.timeActionState.currentActionPoints;
            yield return WalkTo("summer_shop", (Key.W,324), (Key.A,261), (Key.W,258), (Key.A,140), (Key.W,232));
            Assert.Greater(State.summerStory.minuteOfDay, leftAt, "Time should actually pass during WASD traversal.");
            Assert.AreEqual(actions, State.timeActionState.currentActionPoints);
            yield return SelectStory("冰棍的车");
            Assert.IsTrue(State.summerStory.heardDetour);
            Assert.IsFalse(State.summerStory.metGirl);
            yield return Choose(0);
            yield return WalkTo("summer_girl", (Key.S,303), (Key.A,120));
            yield return Pick("tell", "later");
            yield return Choose(0);
            Assert.AreEqual(energy, State.playerState.energy, "A question and a tip are not paid actions.");
            Assert.AreEqual(startingMoney, State.playerState.money);
            yield return WalkTo("summer_home", (Key.D,140), (Key.W,258), (Key.D,261), (Key.S,324), (Key.D,387), (Key.S,478));
            yield return Pick("next", "advance");
            yield return Arrive(Study);
            yield return ExplorationRestore();
            Assert.IsTrue(State.summerStory.toldGirl);
            Assert.IsFalse(State.summerStory.waitPromise || State.summerStory.oldPhotoSeen);
            yield return WalkTo(Desk);
            yield return Pick("out");
            yield return Arrive(Street);
            yield return WalkTo("summer_girl", (Key.W,324), (Key.A,261), (Key.W,258), (Key.A,140), (Key.S,303), (Key.A,120));
            yield return Shot("V14-04-second-visit");
            yield return Pick("photo", "roof");
            Assert.AreEqual(2, State.summerStory.borrowedDay);
            Assert.IsTrue(State.summerStory.observedRoof);
            Assert.IsFalse(State.summerStory.gotShot || State.summerStory.foundTogether || State.summerStory.waitPromise);
            yield return Shot("V14-05-roof");
            yield return Click("Cancel");
        }

        [UnityTest]
        public IEnumerator SummerExplorationJournalIsOptionalAndPausesTheClock()
        {
            yield return ExplorationTitle();
            yield return Click("Cancel");
            yield return Until(() => !GameplayInputGate.IsBlocked, "leave desk");
            yield return Press("TaskCard");
            yield return Until(() => GameplayInputGate.IsBlocked, "journal owns input");
            int minute = State.summerStory.minuteOfDay;
            var journal = Object.FindAnyObjectByType<MapTaskBoardView>();
            var titles = new[] { "日常心愿", "探索记录", "人物记录", "成长日记" };
            for (int i = 0; i < titles.Length; ++i)
            {
                yield return Press("Task_" + i);
                Assert.AreEqual(titles[i], journal.detailTitleText.text);
                if (i == 0)
                {
                    yield return Press("SummerWish0");
                    Assert.AreEqual(1, State.summerStory.journalStruckWishes);
                    yield return new WaitForSecondsRealtime(4.45f); // Let the isolated batch profile notice fade.
                    yield return Shot("V14-07-crossed-wish");
                }
                Assert.IsFalse(State.summerStory.wentOut || State.summerStory.metGirl || State.summerStory.waitPromise);
            }
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual(minute, State.summerStory.minuteOfDay);
            yield return Press("Close");
            yield return ExplorationRestore();
            Assert.AreEqual(1, State.summerStory.journalStruckWishes);
            yield return WalkTo(Desk);
            yield return Pick("air", "airNear", "airFly");
            Assert.AreEqual(1, State.summerStory.flights.Count, "A crossed wish never gates an action.");
            yield return Click("Cancel");
        }

        // Synthetic keyboard, real InputSystem bindings, on the isolated batch profile.
        static IEnumerator ExplorationKeyboard(System.Func<Keyboard, IEnumerator> action)
        {
            var normal = InputSystem.settings;
            var batch = Object.Instantiate(normal);
            batch.hideFlags = HideFlags.HideAndDontSave;
            batch.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batch.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            batch.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            Keyboard device = null;
            try
            {
                InputSystem.settings = batch;
                device = InputSystem.AddDevice<Keyboard>("ExplorationKeyboard");
                if (!device.enabled) InputSystem.EnableDevice(device);
                device.MakeCurrent();
                yield return null;
                yield return action(device);
            }
            finally
            {
                if (device != null && device.added) InputSystem.RemoveDevice(device);
                InputSystem.settings = normal;
                Object.Destroy(batch);
            }
        }

        static IEnumerator TapExploration(Keyboard device, params Key[] keys)
        {
            foreach (var key in keys)
            {
                InputSystem.QueueStateEvent(device, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(device, new KeyboardState());
                yield return null;
            }
        }

        static IEnumerator CompareAgain(Keyboard device)
        {
            // Select the second answer, return to the first, then actually launch.
            yield return TapExploration(device, Key.DownArrow, Key.DownArrow);
            Assert.AreEqual(2, State.summerStory.flights.Count);
            yield return Shot("V14-03b-choose-landing");
            yield return TapExploration(device, Key.UpArrow, Key.Enter);
            yield return Until(() => State.summerStory.flights.Count == 3, "confirm exactly one repeat flight");
        }

        [UnityTest]
        public IEnumerator SummerExplorationEscapeCancelsTheHighlightedExit()
        {
            yield return ExplorationTitle();
            yield return new WaitForSecondsRealtime(4.45f);
            yield return Shot("V14-08-four-choices");
            yield return ExplorationKeyboard(k => TapExploration(k, Key.UpArrow, Key.Escape));
            yield return Until(() => !GameplayInputGate.IsBlocked, "Esc releases the study");
            Assert.IsFalse(State.summerStory.wentOut, "A highlighted exit isn't a committed departure.");
            yield return WalkTo(Desk);
            yield return Press("Cancel");
            yield return Until(() => !GameplayInputGate.IsBlocked, "pointer cancel releases the study");
        }

        [UnityTest]
        public IEnumerator SummerExplorationBackpackReleasesTheStreetAndDoesNotSpend()
        {
            // Keep satchel coverage independent of whether keyboard Esc is working.
            yield return ExplorationTitle();
            yield return Press("Choice3");
            Assert.IsFalse(State.summerStory.wentOut, "Previewing an answer cannot commit it.");
            yield return Press("Confirm");
            yield return Arrive(Street);
            yield return new WaitForSecondsRealtime(4.45f);
            yield return Shot("V14-09-street");
            var actor = Map().playerController;
            var position = actor.transform.position;
            int money = State.playerState.money, energy = State.playerState.energy;
            yield return Press("BackpackButton");
            var bag = InventoryPanelView.Ensure();
            yield return Until(() => bag.IsOpen && GameplayInputGate.IsBlocked, "map satchel owns the input");
            int frozen = State.summerStory.minuteOfDay;
            yield return Shot("V14-10-bag");
            yield return Press("FilterConsumable");
            yield return Press("FilterPassive");
            yield return Shot("V14-11-bag-filter");
            yield return Press("FilterAll");
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual(frozen, State.summerStory.minuteOfDay);
            yield return Press("Close");
            yield return Until(() => !bag.IsOpen && !GameplayInputGate.IsBlocked, "return to the same street");
            yield return Press("BackpackButton");
            yield return Press("TabCard");
            yield return Until(() => !bag.IsOpen && GameplayInputGate.IsBlocked, "summer cards replace inventory");
            yield return Shot("V14-12-bag-cards");
            yield return Press("SummerLeave");
            yield return Until(() => !GameplayInputGate.IsBlocked, "deck exit frees street");
            yield return Press("TaskCard");
            yield return Until(() => GameplayInputGate.IsBlocked, "handbook still reachable");
            yield return Press("Close");
            yield return Until(() => !GameplayInputGate.IsBlocked, "handbook returns to street");
            yield return ViewWorldMap();
            yield return Press("WorldMapClose");
            yield return Until(() => TravelCanvas() == null && !GameplayInputGate.IsBlocked, "street available");
            Assert.AreSame(actor, Map().playerController);
            Assert.Less(Vector2.Distance(position, actor.transform.position), .01f);
            Assert.AreEqual(money, State.playerState.money);
            Assert.AreEqual(energy, State.playerState.energy);
        }

        // This fixture alone seeds time; it does not assert how long a player takes
        // to reach 20:00. From the ordinary street it uses real WASD and E, not a UI call.
        [UnityTest]
        public IEnumerator SummerExplorationNightCounterStaysShut()
        {
            yield return ExplorationTitle();
            yield return Pick("out");
            yield return Arrive(Street);
            var t = State.summerStory;
            t.minuteOfDay = 1200;
            SummerStory.SyncClock(State);
            int money = State.playerState.money, energy = State.playerState.energy;
            Assert.IsTrue(SummerStory.StoreClosed(t));
            yield return WalkTo("summer_counter_outside", (Key.W, 325), (Key.A, 261), (Key.W, 258), (Key.A, 73), (Key.W, 244));
            yield return Until(() => Object.FindObjectsByType<Text>().Any(label => label.isActiveAndEnabled &&
                label.text.Contains("打烊") && label.text.Contains("八点")), "night sign tells us when to return");
            if (Map().shopView != null && Map().shopView.panelRoot != null)
                Assert.IsFalse(Map().shopView.panelRoot.activeInHierarchy);
            yield return Shot("V14-16-closed");
            yield return Until(() => !GameplayInputGate.IsBlocked, "closed shop releases street input");
            Assert.AreEqual(money, State.playerState.money);
            Assert.AreEqual(energy, State.playerState.energy);
            Assert.AreNotEqual(t.day, t.iceDay);
            Assert.AreEqual("location_park", State.locationState.currentLocationId);
        }

        static IEnumerator VerifyRide(Keyboard device)
        {
            var avatar = Map().playerController;
            float X() => 384 + 32 * avatar.transform.position.x;
            float Y() => 294 - 32 * avatar.transform.position.y;
            yield return Until(() => avatar.canMove && !GameplayInputGate.IsBlocked, "street accepts input");
            Assert.IsFalse(State.summerStory.rodeStreet, "Learning is not travelling the street.");
            InputSystem.QueueStateEvent(device, new KeyboardState(Key.D));
            yield return Until(() => X() >= 403, "walk east of the shed");
            InputSystem.QueueStateEvent(device, new KeyboardState(Key.W));
            yield return Until(() => Y() <= 301, "walk onto the wide straight");
            InputSystem.QueueStateEvent(device, new KeyboardState());
            yield return null;
            yield return null;
            Assert.IsFalse(avatar.IsCycling || State.summerStory.rodeStreet);
            Assert.That(Y(), Is.InRange(286f,311f));
            var energy = State.playerState.energy;
            InputSystem.QueueStateEvent(device, new KeyboardState(Key.LeftShift, Key.D));
            yield return Until(() => avatar.IsCycling && X() >= 435f, "ride to the right, not just run");
            Assert.IsTrue(State.summerStory.rodeStreet);
            yield return CampusWeekPresentationCapturePlayModeTests.Record("Summer-V14-14-cycling", .06f);
            Assert.IsTrue(avatar.IsCycling);
            float middle = X();
            Assert.That(middle, Is.InRange(430f,675f));
            InputSystem.QueueStateEvent(device, new KeyboardState(Key.LeftShift, Key.S));
            yield return Until(() => avatar.IsRunning && !avatar.IsCycling && Y() > 305f, "release the bike before turning");
            InputSystem.QueueStateEvent(device, new KeyboardState());
            yield return null;
            yield return null;
            Assert.IsFalse(avatar.IsCycling);
            Assert.AreEqual(energy, State.playerState.energy);
            Assert.IsTrue(State.summerStory.rodeStreet);
            yield return Shot("V14-15-dismounted");
        }

        [UnityTest]
        public IEnumerator SummerExplorationFixesBikeAndRidesOnlyOnTheStraight()
        {
            yield return ExplorationTitle();
            yield return Pick("other", "next", "advance");
            for (int day = 2; day < 4; day++)
            {
                yield return Arrive(Study);
                Assert.AreEqual(day, State.summerStory.day);
                yield return WalkTo(Desk);
                yield return Pick("next", "advance");
            }
            yield return Arrive(Study);
            Assert.AreEqual(4, State.summerStory.day);
            yield return WalkTo(Desk);
            yield return Pick("out");
            yield return Arrive(Street);
            yield return WalkTo("summer_bike", (Key.A,219), (Key.W,452));
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.outdoor);
            yield return WalkTo("summer_shed", (Key.A,188), (Key.W,406));
            yield return Pick("adjustWheel","check");
            Assert.IsTrue(State.summerStory.wheelFixed && !State.summerStory.rideLearned);
            yield return Pick("rideLesson");
            Assert.IsTrue(State.summerStory.rideLearned);
            yield return Shot("V14-13-ride-lesson");
            yield return Click("Cancel");
            yield return WalkTo("summer_lane", (Key.S,447), (Key.D,384), (Key.S,478));
            yield return Arrive(Street);
            Assert.IsFalse(State.summerStory.outdoor);
            yield return ExplorationKeyboard(VerifyRide);
        }

        [UnityTest]
        public IEnumerator SummerExplorationMotherIsVisibleAtTheTable()
        {
            yield return ExplorationTitle();
            yield return Pick("other", "family", "famStrip");
            var portrait = MapEventChoiceView.Instance.GetComponentsInChildren<Image>().Single(x => x.name == "SpeakerPortrait");
            var expected = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/MotherDialogue");
            Assert.IsNotNull(expected);
            Assert.AreSame(expected, portrait.sprite);
            Assert.IsTrue(portrait.isActiveAndEnabled && portrait.color.a > .9f);
            yield return new WaitForSecondsRealtime(4.45f);
            yield return Shot("V14-06-mother");
            yield return Click("Cancel");
        }
    }
}
#endif
