#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using static StudentGrowth.Tests.CampusWeekPresentationCapturePlayModeTests;
using Clip = StudentGrowth.CampusWeekClipPreview;
using Mode = StudentGrowth.CampusWeekClipPreview.Variant;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekClipPreviewPlayModeTests
    {
        const string Bed = "HomeBedroomScene", Home = "HomeLivingRoomScene", School = "SchoolMapScene";
        string owned;
        Mode previous;

        [SetUp] public void PreserveMode() => previous = Clip.Selection;
        [UnityTest] public IEnumerator ClipMovesWithOneCard() => Route(true);
        [UnityTest] public IEnumerator CancelThenDealThree() => Route(false);

        // Each route starts in a fresh, batch-only editor process. No injected scores or selected cards.
        IEnumerator Route(bool keep)
        {
            if (!Application.isBatchMode) Assert.Ignore("Requires isolated batch-mode saves.");
            // A fresh editor batch must exercise the default, not force the mode under test.
            // This is not a substitute for checking a non-Editor build.
            Assert.AreEqual(Mode.Turn, Clip.Selection, "Default split-practice presentation");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "menu");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(x => x.name == "CampusWeekPlayerName").text = "林知夏";
            yield return Click("CampusWeekStart");
            yield return Until(() => SceneManager.GetActiveScene().name == Bed && Map()?.sessionState != null, "bedroom");
            owned = app.Lifetime.RuntimeSessionId;
            var s = Map().sessionState;
            Assert.True(app.UsesCampusSlots);
            yield return ReadStory();
            yield return Room(Home);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room(Bed);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            for (int day = 1; day <= 3; ++day)
            {
                yield return Travel("location_school", School);
                yield return Click("CampusWeekSchedule");
                yield return SelectStory(day == 1 ? "陪他走到讲桌" : day == 2 ? "今天来" : "回到座位");
                yield return ReadStory();
                if (CampusWeekV2.Moment(s) == TimePeriod.Morning)
                    yield return Advance(s, day, TimePeriod.Afternoon);
                if (day == 3) break;
                if (day == 2)
                {
                    yield return Interact(CampusWeekSocial.SeatId);
                    yield return SelectStory("坐下，一起画完树影");
                    yield return Press("WeekSketch_Frame", submit: true);
                    yield return Press("Pencil_Tree");
                    yield return Press("WeekSketch_Hand");
                    yield return ReadStory();
                }
                else yield return Advance(s, day, TimePeriod.Evening);
                yield return Travel("location_home", Home);
                yield return Room(Bed);
                yield return Advance(s, day, TimePeriod.Night);
                yield return Advance(s, day + 1, TimePeriod.Morning);
            }

            int budget = CampusWeekV2.FreeLeft(s);
            var deck = CampusWeekDeck.LearningCards(s).Select(c => c.cardId).ToArray();
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("复习角：试两道题");
            yield return SelectStory("分两步讲");
            yield return Until(() => s.BattleFlow.Phase == BattleFlowPhase.Active, "Wednesday practice");
            var engine = Map().challengeController.SandboxEngine;
            var opening = engine.Snapshot();
            Assert.True(opening.Definition.IsSplitPractice);
            Assert.False(opening.CanClip);
            Check(null);
            int Gain(CardInstance card) => engine.GetCardPreview(card.InstanceId).ProgressChange;
            var solve = opening.InPile(BattlePile.Hand).OrderBy(Gain).First(c => Gain(c) >= CampusWeekPractice.FirstGoal);
            yield return Press("Card_" + solve.InstanceId);
            var solved = engine.Snapshot();
            Assert.True(solved.CanClip);
            Check(null);
            if (keep) yield return Record("01-solved");
            var remaining = solved.InPile(BattlePile.Hand).OrderByDescending(Gain).ToArray();
            string id = remaining[0].InstanceId, other = remaining[1].InstanceId;
            yield return Press("Clip_" + id, submit: true);
            Check(id);
            yield return Press("Clip_" + other);
            Check(other);
            if (keep) yield return Record("02-changed");
            yield return Press("Clip_" + other, submit: true);
            Check(null);
            Assert.Null(engine.Snapshot().ClippedInstanceId);
            // Preserve the physical hit tests above. Separately exercise an accelerated input
            // burst through the same EventSystem, before an animation or layout frame can finish.
            var prior = engine.Snapshot();
            var system = EventSystem.current;
            Button PinButton(string instance)
            {
                var button = GameObject.Find("Clip_" + instance).GetComponent<Button>();
                Assert.True(button.isActiveAndEnabled && button.IsInteractable());
                return button;
            }
            void SubmitPin(Button button)
            {
                button.Select();
                Assert.AreSame(button.gameObject, system.currentSelectedGameObject);
                Assert.True(ExecuteEvents.Execute(button.gameObject, new BaseEventData(system), ExecuteEvents.submitHandler));
            }
            Clip MovingPin(string instance)
            {
                var pin = Object.FindObjectsByType<Clip>().Single();
                Assert.True(pin.Moving);
                Assert.False(pin.raycastTarget);
                Assert.AreEqual(instance, pin.GetComponentInParent<BattleCardView>().InstanceId);
                return pin;
            }
            var start = PinButton(id);
            AssertHit(start);
            SubmitPin(start);
            var originalPin = MovingPin(id);
            var fastClick = new PointerEventData(system) { button = PointerEventData.InputButton.Left };
            Assert.True(ExecuteEvents.Execute(PinButton(other).gameObject, fastClick, ExecuteEvents.pointerClickHandler));
            Assert.False(originalPin.isActiveAndEnabled || originalPin.Moving);
            var replacement = MovingPin(other);
            SubmitPin(PinButton(other));
            Assert.False(replacement.isActiveAndEnabled || replacement.Moving);
            var released = engine.Snapshot();
            Assert.IsNull(released.ClippedInstanceId);
            Assert.AreEqual(prior.Revision + 3, released.Revision);
            Assert.AreEqual(prior.RandomDraws, released.RandomDraws);
            Assert.AreEqual(prior.Energy, released.Energy);
            Assert.AreEqual(prior.FirstProgress, released.FirstProgress);
            CollectionAssert.AreEqual(new[] { id, other, other },
                released.Events.Skip(prior.Events.Count).Where(e => e.Kind == "PracticeClip").Select(e => e.Source));
            Assert.IsNull(GameObject.Find("TurnPaperEdge"));
            Assert.IsNull(GameObject.Find("PracticePaperclip"));
            yield return null;
            Check(null);
            AssertHit(PinButton(id));
            if (keep) yield return Record("03-cancelled");
            if (keep)
            {
                yield return Press("Clip_" + id);
                Check(id);
                var held = engine.Snapshot();
                Assert.False(engine.GetCardPreview(id).Playable);
                yield return Record("04-C-held");
                var focus = EventSystem.current.currentSelectedGameObject;
                Clip.Select(Mode.Original);
                Check(null);
                yield return Record("04-A-held");
                Clip.Select(Mode.Paper);
                Check(id);
                yield return Record("04-B-held");
                Clip.Select(Mode.Turn);
                Assert.AreSame(focus, EventSystem.current.currentSelectedGameObject);
                Assert.AreEqual(held.Revision, engine.Snapshot().Revision);
                Assert.AreEqual(held.Events.Count, engine.Snapshot().Events.Count);
                // A rejected attempt to use a locked card must not replay the animation.
                yield return Press("Card_" + id);
                Assert.AreEqual(held.Revision, engine.Snapshot().Revision);
                Check(id);
                Assert.False(Object.FindAnyObjectByType<Clip>().Moving);
            }
            var before = engine.Snapshot();
            Assert.AreEqual(solved.Energy, before.Energy);
            Assert.AreEqual(solved.FirstProgress, before.FirstProgress);
            Assert.AreEqual(solved.RandomDraws, before.RandomDraws);
            CollectionAssert.AreEqual(solved.Cards.Select(c => (c.InstanceId, c.Pile)), before.Cards.Select(c => (c.InstanceId, c.Pile)));
            // Observe the synchronous receipt BEFORE yielding: even on a very slow frame the
            // transient paper edges must exist only on the newly dealt physical cards.
            var end = GameObject.Find("EndTurn").GetComponent<Button>();
            var oldFlip = end.onClick;
            AssertHit(end);
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Assert.True(ExecuteEvents.Execute(end.gameObject, click, ExecuteEvents.pointerClickHandler));
            var second = engine.Snapshot();
            Assert.AreEqual(before.Revision + 1, second.Revision);
            Assert.AreEqual(before.BattleId, second.BattleId);
            Assert.AreEqual(before.RuntimeSessionId, second.RuntimeSessionId);
            var delta = second.Events.Skip(before.Events.Count).ToArray();
            Assert.AreEqual(1, delta.Count(e => e.Kind == "PracticePage"));
            var drawn = delta.SkipWhile(e => e.Kind != "PracticePage")
                .TakeWhile(e => e.Kind != "Draw" || e.Source != "TurnStart")
                .Where(e => e.Kind == "Move" && e.Reason == "Draw" && e.After == (int)BattlePile.Hand)
                .Select(e => e.Source).ToArray();
            Assert.AreEqual(delta.Single(e => e.Kind == "Draw" && e.Source == "TurnStart").After, drawn.Length);
            var edges = Object.FindObjectsByType<Graphic>().Where(g => g.name == "TurnPaperEdge").ToArray();
            Assert.False(edges.Any(g => g.raycastTarget), "An animated edge must not intercept a card.");
            CollectionAssert.AreEquivalent(keep ? drawn : new string[0],
                edges.Select(g => g.GetComponentInParent<BattleCardView>().InstanceId).ToArray());
            if (keep) Assert.False(drawn.Contains(id), "The carried instance was not drawn.");
            yield return null;
            Assert.AreEqual(2, second.Turn);
            Assert.AreEqual(solved.FirstProgress, second.FirstProgress);
            Assert.Zero(second.SecondProgress);
            Assert.AreEqual(2, second.Energy);
            Assert.AreEqual(3, second.InPile(BattlePile.Hand).Count);
            Assert.AreEqual(keep ? id : null, second.ClippedInstanceId);
            Assert.AreEqual(keep ? 2 : 3, second.Events.Single(e => e.Kind == "Draw" && e.Source == "TurnStart").After);
            CollectionAssert.AreEquivalent(opening.Cards.Select(c => c.InstanceId), second.Cards.Select(c => c.InstanceId));
            Check(keep ? id : null);
            if (keep)
            {
                Assert.False(second.Events.Skip(before.Events.Count).Any(e => e.Kind == "Move" && e.Source == id));
                yield return Record("05-C-page-start", 0f);
                yield return Until(() => !Object.FindAnyObjectByType<Clip>().Moving, "settled paperclip");
                Assert.IsNull(GameObject.Find("TurnPaperEdge"));
                yield return Record("05-C-page");
                Clip.Select(Mode.StillTurn);
                Check(id);
                Assert.False(Object.FindAnyObjectByType<Clip>().Moving);
                yield return Record("05-still-page");
                Clip.Select(Mode.Original);
                Check(null);
                yield return Record("05-A-page");
                Clip.Select(Mode.Turn);
                Check(id);
                Assert.AreEqual(second.Revision, engine.Snapshot().Revision);
                oldFlip.Invoke(); // An old queued callback must not replay the page or pay twice.
                Assert.AreEqual(second.Revision, engine.Snapshot().Revision);
                Assert.AreEqual(second.Events.Count, engine.Snapshot().Events.Count);
                Assert.AreEqual(second.RandomDraws, engine.Snapshot().RandomDraws);
                Assert.IsNull(GameObject.Find("TurnPaperEdge"));
                Assert.False(Object.FindAnyObjectByType<Clip>().Moving);
                // Rejection rebuilds the Canvas. Keep synchronous replay checks above, then
                // allow exactly the same UI layout frame as Press() before testing hit targets.
                yield return null;
                Check(id);
                Assert.False(Object.FindAnyObjectByType<Clip>().Moving);
                yield return Press("Card_" + id, submit: true);
                Assert.True(engine.Snapshot().UsedClip);
                Check(null);
                if (s.BattleFlow.Phase == BattleFlowPhase.Active) yield return Record("06-clip-used");
            }
            else
            {
                Assert.IsNull(GameObject.Find("TurnPaperEdge"));
                yield return Record("05-no-clip-page");
            }
            if (s.BattleFlow.Phase == BattleFlowPhase.Active) yield return Press("EndTurn");
            yield return Until(() => s.BattleFlow.Phase == BattleFlowPhase.ResultOpen, "receipt");
            Check(null);
            var receipt = GameObject.Find("ResultDetail").GetComponent<Text>().text;
            Assert.AreEqual(keep, receipt.Contains("夹到第二页"));
            yield return Record(keep ? "07-clip-receipt" : "07-no-clip-receipt");
            yield return Press("Return");
            yield return ReadStory();
            Check(null);
            Assert.AreEqual(budget - 1, CampusWeekV2.FreeLeft(s));
            CollectionAssert.AreEqual(deck, CampusWeekDeck.LearningCards(s).Select(c => c.cardId));
        }

        static void Check(string expected)
        {
            var cards = Object.FindObjectsByType<BattleCardView>()
                .Where(v => v.InstancePreview?.State.Definition.IsSplitPractice == true).ToArray();
            var state = cards.FirstOrDefault()?.InstancePreview.State;
            if (state != null && state.Statuses.Count == 0)
            {
                var rail = GameObject.Find("PracticeDealRail");
                Assert.NotNull(rail);
                Assert.False(rail.GetComponentsInChildren<Graphic>().Any(g => g.raycastTarget),
                    "The forecast must never intercept input.");
                var forecast = rail.transform.Find("PracticeDealForecast").GetComponent<Text>().text;
                bool carried = !string.IsNullOrEmpty(state.ClippedInstanceId);
                int count = state.Turn == 1 ? state.Definition.DrawCount - (carried ? 1 : 0)
                    : state.Events.Single(e => e.Kind == "Draw" && e.Source == "TurnStart").After;
                StringAssert.Contains(state.Turn == 1 ? "下页" : "本页", forecast);
                StringAssert.Contains(count + " 张", forecast);
                Assert.AreEqual(carried, forecast.Contains("留 1 张"));
            }
            foreach (var view in cards)
            {
                bool pinned = !view.InstancePreview.State.UsedClip &&
                    view.InstanceId == view.InstancePreview.State.ClippedInstanceId;
                if (view.transform.Find("Artwork") is RectTransform art)
                    Assert.AreEqual(!pinned, art.gameObject.activeSelf, "native artwork");
                if (view.InstancePreview.Card.DefinitionId == CampusWeekDeck.IdPrefix + "breathe")
                {
                    Assert.AreEqual(!pinned,
                        view.transform.Find("Artwork/RollingBead")?.gameObject.activeInHierarchy == true,
                        "The unpinned breath card uses its native bead in every mode.");
                    Assert.AreEqual(pinned ? 0 : 1,
                        view.GetComponentsInChildren<Transform>(true).Count(t => t.name == "RollingBead"),
                        "Do not create a duplicate bead when switching previews.");
                }
            }
            var clips = Object.FindObjectsByType<Clip>();
            Assert.AreEqual(expected == null ? 0 : 1, clips.Length);
            if (expected == null) return;
            var pin = clips.Single();
            var card = pin.GetComponentInParent<BattleCardView>();
            Assert.False(pin.raycastTarget);
            Assert.AreEqual(expected, card.InstanceId);
            Assert.AreEqual(expected, card.InstancePreview.State.ClippedInstanceId);
            Assert.AreEqual(BattlePile.Hand, card.InstancePreview.Card.Pile);
            AssertHit(card.GetComponent<Button>());
            Canvas.ForceUpdateCanvases();
            var rect = pin.rectTransform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var bounds = card.RectTransform.rect;
            foreach (var point in corners)
            {
                var p = card.RectTransform.InverseTransformPoint(point);
                Assert.That(p.x, Is.InRange(bounds.xMin - .1f, bounds.xMax + .1f));
                Assert.That(p.y, Is.InRange(bounds.yMin - .1f, bounds.yMax + .1f));
            }
            foreach (var text in card.GetComponentsInChildren<Text>())
            {
                var lo = text.rectTransform.InverseTransformPoint(corners[0]);
                var hi = text.rectTransform.InverseTransformPoint(corners[2]);
                Assert.False(text.rectTransform.rect.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)), text.name);
            }
            foreach (var peer in Object.FindObjectsByType<BattleCardView>())
            {
                if (peer == card) continue;
                var lo = peer.RectTransform.InverseTransformPoint(corners[0]);
                var hi = peer.RectTransform.InverseTransformPoint(corners[2]);
                Assert.False(peer.RectTransform.rect.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)), peer.name);
            }
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Clip.Select(previous);
            if (owned == null) yield break;
            var app = GameApplicationRuntime.Instance;
            if (!app.Lifetime.Matches(owned)) yield break;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            MapEventChoiceView.Instance?.Close();
            yield return Until(() => !app.SaveService.IsBusy, "settled writes");
            var result = app.EndSession(owned);
            Assert.True(result.Success, result.ErrorCode);
            owned = null;
        }
    }
}
#endif
