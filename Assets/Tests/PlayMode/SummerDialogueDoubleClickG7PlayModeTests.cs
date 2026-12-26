#if UNITY_EDITOR
using System;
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
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    // Independent first-act notebook coverage. A single virtual pointer sends real
    // down/up edges repeatedly in the isolated test profile; no desktop input.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator DoubleG7Mouse(Func<Mouse, IEnumerator> steps)
        {
            var original = InputSystem.settings;
            var active = Object.Instantiate(original);
            active.hideFlags = HideFlags.HideAndDontSave;
            active.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            active.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            active.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            Mouse mouse = null;
            try
            {
                Assert.IsInstanceOf<InputSystemUIInputModule>(EventSystem.current?.currentInputModule);
                InputSystem.settings = active;
                mouse = InputSystem.AddDevice<Mouse>("DoubleChoiceG7Pointer");
                if (!mouse.enabled) InputSystem.EnableDevice(mouse);
                mouse.MakeCurrent();
                yield return steps(mouse);
            }
            finally
            {
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                InputSystem.settings = original;
                Object.Destroy(active);
            }
        }

        static IEnumerator DoubleG7Click(Mouse mouse, string name, bool requireHit = true)
        {
            var button = EButton(name);
            if (requireHit) AssertHit(button); else Canvas.ForceUpdateCanvases();
            var at = EBounds((RectTransform)button.transform).center;
            var released = new MouseState { position = at, buttons = 0 };
            var pressed = new MouseState { position = at, buttons = 1 };
            InputSystem.QueueStateEvent(mouse, released); yield return null;
            InputSystem.QueueStateEvent(mouse, pressed); yield return null; yield return null;
            Assert.IsTrue(mouse.leftButton.isPressed, "native pointer down: " + name);
            InputSystem.QueueStateEvent(mouse, released); yield return null; yield return null;
            Assert.IsFalse(mouse.leftButton.isPressed, "native pointer released: " + name);
        }

        static string DoubleG7RealRow(string action)
        {
            var index = Array.IndexOf(ExploreQaChoices(), action);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), action + " in visible first-act notebook");
            return "Choice" + index;
        }

        static void DoubleG7Selected(string name)
        {
            Assert.IsTrue(EButton(name).transform.Find("Selection").gameObject.activeInHierarchy);
            Assert.IsTrue(EButton("Confirm").IsInteractable(), "preview is now an explicit selection");
        }

        [UnityTest]
        public IEnumerator DoubleChoiceG7_RealDeskStartsWithPreviewThenChangingChoiceOnlySelects()
        {
            yield return NarrativeG7StartAtDesk();
            yield return DoubleG7Mouse(Play);
            IEnumerator Play(Mouse mouse)
            {
                var reading = DoubleG7RealRow("read");
                var others = DoubleG7RealRow("other");
                Assert.AreEqual("Choice0", reading);
                Assert.IsTrue(EButton(reading).transform.Find("Selection").gameObject.activeInHierarchy);
                Assert.IsFalse(EButton("Confirm").IsInteractable(), "default row is only visually previewed");
                int minute = State.summerStory.minuteOfDay;
                string body = NarrativeG7Text("Body");

                yield return DoubleG7Click(mouse, reading);
                DoubleG7Selected(reading);
                Assert.AreEqual(body, NarrativeG7Text("Body"));
                Assert.IsFalse(State.HasStoryFlag(Read));

                yield return DoubleG7Click(mouse, others);
                DoubleG7Selected(others);
                Assert.IsFalse(EButton(reading).transform.Find("Selection").gameObject.activeInHierarchy);
                Assert.AreEqual(body, NarrativeG7Text("Body"), "switching A to B must not advance");
                Assert.IsFalse(State.HasStoryFlag(Read));

                yield return ExplorationKeyboard(k=>TapExploration(k,Key.Digit3));
                Assert.AreEqual("Choice2", others);
                yield return DoubleG7Click(mouse, others);
                Assert.AreEqual(body, NarrativeG7Text("Body"), "keyboard selection cleared the pointer's first click");
                yield return new WaitForSecondsRealtime(.70f);
                yield return DoubleG7Click(mouse, others);
                Assert.IsTrue(NarrativeG7Panel);
                Assert.AreEqual("书桌旁", NarrativeG7Text("SpeakerName"));
                CollectionAssert.Contains(ExploreQaChoices(), "family");
                Assert.AreEqual(minute, State.summerStory.minuteOfDay);
                Assert.IsFalse(State.HasStoryFlag(Read) || State.summerStory.wentOut || State.summerStory.spokeNeighbor);
                Assert.IsFalse(EButton("Confirm").IsInteractable(), "the previous click must not preselect the next page");
            }
        }

        [UnityTest]
        public IEnumerator DoubleChoiceG7_RealSecondClickCollectsOnceAndConfirmKeysRetainMeaning()
        {
            yield return NarrativeG7StartAtDesk();
            yield return DoubleG7Mouse(Play);
            IEnumerator Play(Mouse mouse)
            {
                var reading = DoubleG7RealRow("read");
                yield return DoubleG7Click(mouse,reading);
                Assert.IsFalse(State.HasStoryFlag(Read));
                Assert.AreEqual(0, NarrativeG7Count("summer_plane"));
                yield return DoubleG7Click(mouse,reading);
                Assert.IsTrue(State.HasStoryFlag(Read));
                Assert.AreEqual(1, NarrativeG7Count("summer_plane"));
                Assert.AreEqual("纸飞机", NarrativeG7Text("SpeakerName"));
                Assert.IsFalse(State.summerStory.spokeNeighbor || EButton("Confirm").IsInteractable());

                yield return ExplorationKeyboard(k=>TapExploration(k,Key.Enter));
                Assert.AreEqual("纸飞机", NarrativeG7Text("SpeakerName"), "Enter does not accept the next preview");
                yield return DoubleG7Click(mouse,DoubleG7RealRow("neighbor"));
                Assert.IsFalse(State.summerStory.spokeNeighbor);
                yield return ExplorationKeyboard(k=>TapExploration(k,Key.Enter));
                Assert.IsTrue(State.summerStory.spokeNeighbor);
                Assert.AreEqual("隔壁女孩",NarrativeG7Text("SpeakerName"));

                yield return DoubleG7Click(mouse,DoubleG7RealRow("sayLine"));
                Assert.IsFalse(State.summerStory.essayHeardDownstairs);
                yield return DoubleG7Click(mouse,"Confirm");
                StringAssert.Contains("念给我听",NarrativeG7Text("Body"));
                Assert.IsTrue(NarrativeG7Panel);
                Assert.IsFalse(EButton("Confirm").IsInteractable());
                Assert.AreEqual(1,NarrativeG7Count("summer_plane"));
                Assert.IsFalse(State.summerStory.essayHeardDownstairs);
                yield return Shot("DialogueG7-ConfirmedNextPagePreview");
            }
        }

        [UnityTest]
        public IEnumerator DoubleChoiceG7_FreshPageDoesNotInheritClickAndDisabledOrReadOnlyAreSafe()
        {
            yield return NarrativeG7Entry();
            var line = MapEventChoiceView.Ensure();
            var enabled = new EventChoiceData { choiceText = "可用选项" };
            var disabled = new EventChoiceData { choiceText = "暂不可用" };
            var next = new EventChoiceData { choiceText = "下一句选项" };
            int firstPicks = 0, followPicks = 0, readOnlyPicks = 0;
            EventChoiceData recorded = null;
            line.Open("第一页","第一句。",new[]{enabled,disabled}, x => {
                firstPicks++;
                recorded=x;
                line.Open("第二页","第二句。",new[]{next}, _ => followPicks++, null);
            }, null);
            EButton("Choice1").interactable = false;
            yield return null; Canvas.ForceUpdateCanvases();
            yield return DoubleG7Mouse(Play);
            IEnumerator Play(Mouse mouse)
            {
                yield return DoubleG7Click(mouse,"Choice1",false);
                yield return DoubleG7Click(mouse,"Choice1",false);
                Assert.Zero(firstPicks);
                Assert.IsFalse(EButton("Confirm").IsInteractable());

                yield return DoubleG7Click(mouse,"Choice0");
                Assert.Zero(firstPicks);
                yield return DoubleG7Click(mouse,"Choice0");
                Assert.AreEqual(1,firstPicks);
                Assert.AreSame(enabled,recorded);
                Assert.AreEqual("第二句。",NarrativeG7Text("Body"));
                Assert.Zero(followPicks);
                Assert.IsFalse(EButton("Confirm").IsInteractable(),"a synchronously opened page starts with no armed answer");
                yield return DoubleG7Click(mouse,"Choice0");
                Assert.Zero(followPicks,"actual first click on the new page still only selects");
                yield return DoubleG7Click(mouse,"Confirm");
                Assert.AreEqual(1,followPicks);
                Assert.AreEqual(1,firstPicks);

                line.Open("只读","这里只看。",Array.Empty<EventChoiceData>(),_=>readOnlyPicks++,null);
                yield return null; Canvas.ForceUpdateCanvases();
                yield return DoubleG7Click(mouse,"Confirm",false);
                yield return DoubleG7Click(mouse,"Confirm",false);
                yield return ExplorationKeyboard(k=>TapExploration(k,Key.Enter));
                Assert.AreEqual("这里只看。",NarrativeG7Text("Body"));
                Assert.Zero(readOnlyPicks);
                Assert.IsTrue(line.IsOpen);
                yield return NarrativeG7Close();
                Assert.IsFalse(line.IsOpen);
            }
        }
    }
}
#endif
