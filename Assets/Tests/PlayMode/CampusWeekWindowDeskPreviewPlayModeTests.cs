#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;
using static StudentGrowth.Tests.CampusWeekPresentationCapturePlayModeTests;
using Part = StudentGrowth.CampusWeekSketch.Part;
using View = StudentGrowth.CampusWeekWindowDeskPreview;
using Mode = StudentGrowth.CampusWeekWindowDeskPreview.Variant;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekWindowDeskPreviewPlayModeTests
    {
        const string Bed = "HomeBedroomScene", Home = "HomeLivingRoomScene", School = "SchoolMapScene";
        string owned;
        Mode previous;

        [SetUp] public void PreserveMode() => previous = View.Selection;

        [Test]
        public void NoInventedMarksForSkippedMissingOrConflictingResults()
        {
            var s = new GameSessionState { runId = "window-check" };
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            s.playerState.maxEnergy = 100;
            s.playerState.energy = 55;
            Assert.True(CampusWeekSocial.Meet(s, true));
            s.timeActionState.currentDay = 2;
            Assert.True(CampusWeekSocial.AnswerInvite(s, CampusWeekSocial.InviteChoice.Today));
            s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            var draft = CampusWeekSketch.Begin(s);
            Assert.True(draft.Toggle(Part.Chair));
            Assert.True(draft.Toggle(Part.Frame));
            Assert.AreEqual(Part.None, View.SubmittedMarks(s));
            Assert.True(draft.TryFinish(s, true, out _));
            Assert.True(s.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.AreEqual(Part.None, View.SubmittedMarks(s));
            s.SetStoryFlag("campus_week_peer_window_blank_tree");
            Assert.AreEqual(Part.Chair | Part.Frame, View.SubmittedMarks(s));
            s.SetStoryFlag("campus_week_peer_window_blank_frame");
            Assert.AreEqual(Part.None, View.SubmittedMarks(s));
            s.ClearStoryFlag("campus_week_peer_window_blank_tree");
            Assert.AreEqual(Part.Tree | Part.Chair, View.SubmittedMarks(s));
            s.ClearStoryFlag(CampusWeekSocial.Kept);
            Assert.AreEqual(Part.None, View.SubmittedMarks(s));
        }

        // Reuses the real menu, interaction helpers and isolated batch slots. No grant or clock
        // injection on this route. Controlled placement makes all desk frames comparable.
        [UnityTest]
        public IEnumerator DeskFollowsActualCancelSubmitAndReturn()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only run with batch-isolated saves.");
            View.Select(Mode.Result);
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
            yield return ReadStory();
            yield return Room(Home);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room(Bed);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            for (int day = 1; day <= 2; ++day)
            {
                yield return Travel("location_school", School);
                yield return Click("CampusWeekSchedule");
                yield return SelectStory(day == 1 ? "陪他走到讲桌" : "今天来");
                yield return ReadStory();
                if (CampusWeekV2.Moment(s) == TimePeriod.Morning)
                    yield return Advance(s, day, TimePeriod.Afternoon);
                if (day == 2) break;
                yield return Advance(s, 1, TimePeriod.Evening);
                yield return Travel("location_home", Home);
                yield return Room(Bed);
                yield return Advance(s, 1, TimePeriod.Night);
                yield return Advance(s, 2, TimePeriod.Morning);
            }
            var view = Object.FindAnyObjectByType<View>();
            Assert.IsNotNull(view, "No view attached to the existing school marker.");
            Assert.True(CampusWeekSocial.DueNow(s));
            Assert.True(view.Visible);
            int left = CampusWeekV2.FreeLeft(s), energy = s.playerState.energy;
            PlaceBesideDesk();
            yield return Until(() => Object.FindAnyObjectByType<LocationToastView>() == null, "toast");
            yield return WaitForQuietMap();
            View.Select(Mode.Original);
            Assert.False(view.Visible);
            yield return Record("01-A-before-HUD");
            View.Select(Mode.Paper);
            Assert.True(view.Visible);
            Assert.AreEqual(Part.None, view.Marks);
            yield return Record("02-B-before-HUD");
            var copy = view.GetComponentInChildren<CampusWeekSketchArt>(true);
            Assert.NotNull(copy);
            var rect = copy.transform.parent;
            Vector3 origin = rect.localPosition;
            View.Select(Mode.Result);
            yield return Interact(CampusWeekSocial.SeatId);
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("WeekSketch_Tree");
            yield return Press("WeekSketch_Chair");
            Assert.AreEqual(Part.None, view.Marks);
            yield return Press("WeekSketch_Cancel");
            yield return ReadStory();
            PlaceBesideDesk();
            Assert.AreEqual(left, CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(Part.None, view.Marks);
            yield return WaitForQuietMap();
            Assert.AreEqual(origin, rect.localPosition);
            yield return Record("03-C-cancel-HUD");
            yield return Interact(CampusWeekSocial.SeatId);
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("WeekSketch_Frame", submit: true);
            yield return Press("Pencil_Tree");
            yield return Record("04-C-draft");
            Assert.AreEqual(Part.None, view.Marks);
            yield return Press("WeekSketch_Hand", repeat: true);
            Assert.AreEqual(origin, rect.localPosition, "Paper moved behind a receipt.");
            PlaceBesideDesk();
            yield return SelectStory("收好");
            yield return Record("04b-C-slide-start-HUD", 0f);
            const float leftEdge = -11f / 32f;
            var deadline = Time.realtimeSinceStartup + 2f;
            do
            {
                Vector3 delta = rect.localPosition - origin;
                Assert.That(delta.x, Is.InRange(leftEdge, 0f));
                Assert.Zero(delta.y);
                if (delta.x == leftEdge) break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.AreEqual(leftEdge, rect.localPosition.x - origin.x);
            yield return ReadStory();
            yield return WaitForQuietMap();
            Assert.AreEqual(Part.Chair, CampusWeekSketch.Result(s));
            Assert.AreEqual(Part.Tree | Part.Frame, view.Marks);
            Assert.AreEqual(left - 1, CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(energy - 8, s.playerState.energy);
            yield return Record("05-C-submit-HUD", .65f);
            View.Select(Mode.Original);
            Assert.False(view.Visible);
            yield return Record("06-A-submit-HUD");
            View.Select(Mode.StillResult);
            Assert.AreEqual(Part.Tree | Part.Frame, view.Marks);
            yield return Record("07-C-still-HUD");
            yield return Interact(CampusWeekSocial.SeatId);
            yield return SelectStory("翻开我们那半张画");
            Assert.AreEqual(view.Marks, Object.FindObjectsByType<CampusWeekSketchArt>().Single().Marks);
            yield return Press("WeekSketch_Close");
            yield return ReadStory();
            // Read the existing V2 automatic slot only. Never request or force a save for this test.
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            Assert.True(app.UsesCampusSlots);
            yield return Until(() => !app.SaveService.IsBusy, "checkpoint");
            LoadOperationResult loaded = null;
            yield return app.SaveService.LoadAsync(new SaveSlotId(0), result => loaded = result);
            Assert.True(loaded != null && loaded.Success, loaded?.ErrorCode);
            Assert.AreNotSame(s, loaded.State.Session);
            Assert.AreEqual(s.runId, loaded.State.Session.runId);
            Assert.AreEqual(Part.Tree | Part.Frame, View.SubmittedMarks(loaded.State.Session));
            View.Select(Mode.Result);
            GameFlowRestoreResult restored = null;
            yield return app.FlowService.RestoreLoadedGameAsync(loaded.State, result => restored = result);
            Assert.True(restored != null && restored.Success, restored?.ErrorCode);
            owned = app.Lifetime.RuntimeSessionId;
            yield return Until(() => SceneManager.GetActiveScene().name == School && Map()?.sessionState != null, "restore at desk");
            Assert.IsTrue(view == null && copy == null, "The old preview or its page survived a reload.");
            s = Map().sessionState;
            Assert.AreSame(loaded.State.Session, s);
            var reloaded = Object.FindAnyObjectByType<View>();
            Assert.NotNull(reloaded);
            Assert.AreEqual(Part.Tree | Part.Frame, reloaded.Marks);
            Assert.AreEqual(leftEdge, reloaded.GetComponentInChildren<CampusWeekSketchArt>().transform.parent.localPosition.x);
            PlaceBesideDesk();
            yield return WaitForQuietMap();
            yield return Record("07b-C-reload-HUD");
            var page = reloaded.GetComponentInChildren<CampusWeekSketchArt>();
            yield return Travel("location_home", Home);
            Assert.IsTrue(reloaded == null && page == null, "The view or its page survived a scene unload.");
            yield return Room(Bed);
            yield return Advance(s, 2, TimePeriod.Night);
            yield return Advance(s, 3, TimePeriod.Morning);
            yield return Travel("location_school", School);
            var next = Object.FindAnyObjectByType<View>();
            Assert.IsNotNull(next);
            Assert.AreEqual(Part.Tree | Part.Frame, next.Marks);
            PlaceBesideDesk();
            yield return Until(() => Object.FindAnyObjectByType<LocationToastView>() == null, "toast");
            yield return WaitForQuietMap();
            yield return Record("08-C-return-HUD");

            // Separate overlap check after the reference frames. Use the real purchase service
            // (not a store UI test) and the real seat choice; never inject a ribbon or flag.
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("回到座位");
            yield return ReadStory();
            if (CampusWeekV2.Moment(s) == TimePeriod.Morning)
                yield return Advance(s, 3, TimePeriod.Afternoon);
            var sold = CampusWeekEconomy.Buy(s, CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark), false);
            Assert.True(sold.success, sold.message);
            yield return Interact(CampusWeekSocial.SeatId);
            yield return SelectStory("送出背包里的书签");
            yield return ReadStory();
            Assert.True(s.HasStoryFlag(CampusWeekEconomy.GiftAccepted));
            yield return CheckMarker("StudentDesk_R01_C01/阿禾的书签", "desk_bookmark");
            PlaceBesideDesk();
            yield return WaitForQuietMap();
            yield return Record("09-C-bookmark-HUD");

            // Occlusion probes only: these are controlled poses, not a walkability claim.
            var player = Map().playerController;
            var desk = (Vector2)GameObject.Find("StudentDesk_R01_C01").transform.position;
            player.TeleportTo(desk + Vector2.down * .46875f);
            player.SetFacingDirection(Vector2.up);
            yield return Record("10-C-front-HUD");
            player.TeleportTo(desk + Vector2.up * 2.0625f);
            player.SetFacingDirection(Vector2.down);
            yield return Record("11-C-back-HUD");
        }

        static IEnumerator WaitForQuietMap()
        {
            // Wait out real transient notices rather than hiding UI for the screenshots.
            yield return new WaitForSecondsRealtime(.3f);
            yield return Until(() => !GameApplicationRuntime.Instance.SaveService.IsBusy &&
                GameObject.Find("SaveFeedbackPanel") == null &&
                Object.FindAnyObjectByType<LocationToastView>() == null, "quiet HUD");
        }

        static void PlaceBesideDesk()
        {
            var player = Map().playerController;
            player.TeleportTo((Vector2)GameObject.Find("StudentDesk_R01_C01").transform.position + new Vector2(-2, .1f));
            player.SetFacingDirection(Vector2.right);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            View.Select(previous);
            if (owned == null) yield break;
            var app = GameApplicationRuntime.Instance;
            if (!app.Lifetime.Matches(owned)) yield break;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            MapEventChoiceView.Instance?.Close();
            yield return Until(() => !app.SaveService.IsBusy, "save writes settled");
            var result = app.EndSession(owned);
            Assert.IsTrue(result.Success, result.ErrorCode);
            owned = null;
        }
    }
}
#endif
