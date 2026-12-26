#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Narrow acceptance for the actual summer notebook. Only transient InputSystem
    // devices in Unity's isolated batch profile; never send input to the desktop.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static Button EButton(string id) => MapEventChoiceView.Instance.GetComponentsInChildren<Button>()
            .Single(b => b.name == id);
        static Rect EBounds(RectTransform rt)
        {
            var root = rt.GetComponentInParent<Canvas>().rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            var corners = new Vector3[4]; rt.GetWorldCorners(corners);
            var lo = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var hi = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
        static void ECheckHud(bool visible)
        {
            var nodes = Map().hudView.prototypeHud.GetComponentsInChildren<RectTransform>(true);
            foreach (var id in new[] { "EnergyPanel", "TaskCard", "WorldMapButton", "BackpackButton" })
            {
                var node = nodes.Single(n => n.name == id);
                Assert.AreEqual(visible, node.gameObject.activeInHierarchy, id + " visibility");
            }
        }
        static IEnumerator EMouseClick(Button button)
        {
            // Raycast to the button's actual pixel location, then send press AND release
            // to the InputSystemUIInputModule. No Button.onClick/ExecuteEvents call.
            AssertHit(button);
            var id = button.name;
            var point = EBounds((RectTransform)button.transform).center;
            var released = new MouseState { position = point, buttons = 0 };
            var pressed = new MouseState { position = point, buttons = 1 };
            // Match ExplorationKeyboard: a hidden batch GameView has no app focus.
            // Keep these settings on a disposable clone, not the project's InputSettings asset.
            var originalSettings = InputSystem.settings;
            var testSettings = Object.Instantiate(originalSettings);
            testSettings.hideFlags = HideFlags.HideAndDontSave;
            testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testSettings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            Mouse mouse = null;
            var system = EventSystem.current;
            var ui = system.currentInputModule as InputSystemUIInputModule;
            var action = ui?.leftClick?.action;
            bool sawDown = false, sawUp = false;
            void Observe(InputAction.CallbackContext c)
            {
                if (c.control?.device != mouse) return;
                float value = c.ReadValue<float>();
                if (value > .5f) sawDown = true;
                else if (sawDown) sawUp = true;
            }
            try
            {
                Assert.IsNotNull(ui, "Expected the real scene InputSystemUIInputModule; current: " + system.currentInputModule);
                Assert.IsNotNull(action, "Scene must bind a native left click");
                TestContext.WriteLine($"Input {ui.name}; focused={system.isFocused}/{Application.isFocused}; pointer={ui.point?.action?.enabled}; click={action.enabled}; bindings={string.Join(",", action.controls.Select(c=>c.path))}; cursor={Cursor.lockState}");
                InputSystem.settings = testSettings;
                mouse = InputSystem.AddDevice<Mouse>("NotebookTestPointer");
                action.performed += Observe;
                action.canceled += Observe;
                if (!mouse.enabled) InputSystem.EnableDevice(mouse);
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, released); yield return null; yield return null;
                InputSystem.QueueStateEvent(mouse, pressed); yield return null; yield return null;
                Assert.IsTrue(mouse.leftButton.isPressed, "virtual state must contain the down edge");
                string hit = ui.GetLastRaycastResult(mouse.deviceId).gameObject?.name ?? "(no raycast)";
                InputSystem.QueueStateEvent(mouse, released); yield return null; yield return null;
                Assert.IsFalse(mouse.leftButton.isPressed, "virtual state must contain the release edge");
                TestContext.WriteLine($"Pointer {id} at {point.x:F1}, {point.y:F1}: hover={hit}; native action down={sawDown}, up={sawUp}");
                Assert.IsTrue(sawDown && sawUp, "native UI action must receive both down AND up");
            }
            finally
            {
                if (action != null) { action.performed -= Observe; action.canceled -= Observe; }
                try
                {
                    if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                }
                finally
                {
                    InputSystem.settings = originalSettings;
                    Object.Destroy(testSettings);
                }
            }
        }
        [UnityTest]
        public IEnumerator EventNotebookEDeskCancelReopenAndPointer()
        {
            yield return ExplorationTitle();
            yield return new WaitForSecondsRealtime(.3f);
            ECheckHud(false);
            int day = State.summerStory.day, money = State.playerState.money;
            Assert.GreaterOrEqual(MapEventChoiceView.Instance.GetComponentsInChildren<Button>()
                .Count(b => b.name.Length > 6 && b.name.StartsWith("Choice") && char.IsDigit(b.name[6])), 4);
            int frozen = State.summerStory.minuteOfDay;
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual(frozen, State.summerStory.minuteOfDay);
            yield return ExplorationKeyboard(k => TapExploration(k, Key.UpArrow, Key.Escape));
            yield return Until(() => !MapEventChoiceView.Instance.IsOpen && !GameplayInputGate.IsBlocked, "Esc returns to the room");
            yield return null;
            ECheckHud(true);
            Assert.AreEqual(day, State.summerStory.day); Assert.IsFalse(State.summerStory.wentOut);
            // The event owns only its dismissal press. An entirely new Esc still pauses normally.
            yield return ExplorationKeyboard(k => TapExploration(k, Key.Escape));
            yield return Until(() => GameApplicationRuntime.Instance.Coordinator.State == PauseMenuState.Paused, "fresh Esc in the room opens pause");
            yield return ExplorationKeyboard(k => TapExploration(k, Key.Escape));
            yield return Until(() => GameApplicationRuntime.Instance.Coordinator.State == PauseMenuState.Gameplay && !GameplayInputGate.IsBlocked, "fresh Esc resumes");
            yield return WalkTo(Desk);
            yield return new WaitForSecondsRealtime(.3f);
            ECheckHud(false);
            yield return ExplorationKeyboard(DeskPointer);
            yield return Arrive(Street);
            Assert.IsTrue(State.summerStory.wentOut);
            Assert.AreEqual(day, State.summerStory.day); Assert.AreEqual(money, State.playerState.money);
        }
        static IEnumerator DeskPointer(Keyboard keyboard)
        {
            // Select the first visible option. Clicking twice shouldn't be needed:
            // it is the existing Confirm control that commits. A fresh route is not started yet.
            yield return EMouseClick(EButton("Choice0"));
            Assert.IsTrue(EButton("Confirm").interactable);
            Assert.IsFalse(State.summerStory.wentOut);
            // Use arrow navigation to bring the last option into view if the desk has 4 rows.
            yield return TapExploration(keyboard, Key.Digit4);
            var go = EButton("Choice3");
            Assert.IsTrue(go.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("出门")));
            yield return EMouseClick(go);
            Assert.IsFalse(State.summerStory.wentOut);
            yield return EMouseClick(EButton("Confirm"));
        }
        [UnityTest]
        public IEnumerator EventNotebookELongCopyAndEightReplies()
        {
            yield return ExplorationTitle(); yield return Click("Cancel");
            yield return Until(() => !GameplayInputGate.IsBlocked, "clear real desk before layout fixture");
            int picked = -1, cancelled = 0;
            var replies = Enumerable.Range(0, 8).Select(i => new EventChoiceData { choiceText = "做法 " + (i+1) }).ToArray();
            var view = MapEventChoiceView.Ensure();
            view.Open("长文本布局检验", string.Join("\n", Enumerable.Range(1, 18).Select(i => "第" + i + "行，读长段落时不能挡住选项。")), replies,
                item => picked = System.Array.IndexOf(replies, item), () => ++cancelled);
            yield return null; Canvas.ForceUpdateCanvases();
            var scroll = view.GetComponentsInChildren<ScrollRect>().ToArray();
            var body = scroll.Single(x => x.name == "NarrativeViewport");
            var options = scroll.Single(x => x.name == "ChoiceViewport");
            Assert.IsTrue(body.vertical); Assert.IsTrue(options.vertical);
            yield return ExplorationKeyboard(k => TapExploration(k, Key.Enter));
            Assert.IsTrue(view.IsOpen); Assert.AreEqual(-1, picked, "preview is not a committed choice");
            yield return ExplorationKeyboard(k => TapExploration(k, Key.PageDown, Key.Digit8));
            Assert.Greater(body.content.anchoredPosition.y, 12f);
            Assert.Greater(options.content.anchoredPosition.y, 12f);
            Assert.AreEqual(-1, picked);
            AssertHit(EButton("Choice7")); AssertHit(EButton("Confirm"));
            yield return ExplorationKeyboard(k => TapExploration(k, Key.Enter));
            Assert.AreEqual(7, picked); Assert.AreEqual(0, cancelled);
            yield return Until(()=>!view.IsOpen && !GameplayInputGate.IsBlocked, "fixture releases same original scene");
        }
        [UnityTest]
        public IEnumerator EventNotebookEOldMarksPortraitAndKeys()
        {
            yield return ExplorationTitle();
            yield return Pick("air", "airNear", "airFly", "airAgain", "airWing", "airLog", "airCompare");
            yield return Click("Cancel"); yield return WalkTo(Desk);
            yield return Pick("other", "next", "advance"); yield return Arrive(Study);
            yield return WalkTo(Desk); yield return Pick("air", "airRecall");
            yield return new WaitForSecondsRealtime(4.45f);
            var view = MapEventChoiceView.Instance;
            var portrait = view.GetComponentsInChildren<Image>().Single(i=>i.name=="SpeakerPortrait");
            var expected = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/XiaomanDialogue");
            Assert.IsNotNull(expected); Assert.AreSame(expected, portrait.sprite);
            var labels = view.GetComponentsInChildren<Text>();
            Assert.IsTrue(labels.Any(t=>t.text=="小满"), "real protagonist speaker");
            var body = labels.Single(t=>t.text.Contains("道缝"));
            Canvas.ForceUpdateCanvases();
            var rect = EBounds(body.rectTransform);
            var choice = EBounds((RectTransform)EButton("Choice0").transform);
            Assert.Less(rect.center.y, Screen.height*.34f, "notebook speech is at the bottom");
            Assert.Greater(choice.center.x, Screen.width*.66f, "reply stack is on the right");
            Assert.Greater(choice.yMin, rect.yMax-3, "choice does not cover body copy");
            Assert.AreEqual(2,State.summerStory.flights.Count);
            ECheckHud(false);
            yield return ExplorationKeyboard(NotebookKeys);
            Assert.AreEqual(3, State.summerStory.flights.Count);
            Assert.AreEqual(2, State.summerStory.flightReturnDay);
        }
        static IEnumerator NotebookKeys(Keyboard k)
        {
            yield return TapExploration(k, Key.Digit1, Key.DownArrow, Key.UpArrow);
            Assert.AreEqual(2, State.summerStory.flights.Count);
            yield return Shot("E-OldMarks-Focused");
            yield return TapExploration(k,Key.Enter);
            yield return Until(()=>State.summerStory.flights.Count==3,"Enter settles once");
            yield return null;
            Assert.AreEqual(3, State.summerStory.flights.Count);
        }
    }
}
#endif
