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
using static StudentGrowth.Tests.CampusWeekPresentationCapturePlayModeTests;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth.Tests
{
    /// <summary>Real title and V2 route, batch-only save store. In the classroom a synthetic
    /// keyboard feeds the normal InputSystem and collision path: no teleport, direct target
    /// invocation, preview mode selection, injected story flags, or debug travel shortcut.</summary>
    public sealed class CampusWeekClassroomPlayModeTests
    {
        // Also used by the original appointment and Wednesday-loan regressions.
        internal static IEnumerator MatchShelfBooks()
        {
            yield return Press("ShelfPick17");
            yield return Press("ShelfLower");
            yield return Press("ShelfPick71", submit:true);
            yield return Press("ShelfUpper", submit:true);
            yield return Press("ShelfBind");
        }

#if UNITY_EDITOR
        const string Bed="HomeBedroomScene", Home="HomeLivingRoomScene", School="SchoolMapScene";
        Keyboard keyboard;
        InputSettings originalInput, batchInput;
        string session;
        SaveSlotSummary titleAuto;
        GameApplicationRuntime app;
        static GameSessionState State => Map().sessionState;
        static CampusExerciseDelivery Delivery => Object.FindAnyObjectByType<CampusExerciseDelivery>();
        static CampusWeekWindowDesk Paper => Object.FindAnyObjectByType<CampusWeekWindowDesk>();
        static SpriteRenderer Prop(string name) => GameObject.Find("StudentDesk_R01_C01/阿禾画本/"+name)
            .GetComponent<SpriteRenderer>();
        static SpriteRenderer Stack => Prop("练习本 · 书摞");
        static SpriteRenderer Echo => Prop("练习本 · 折角");

        IEnumerator StartWeek()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only with isolated batch save storage.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath);
            app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"menu");
            yield return Until(()=>!app.Lifetime.IsActive && !app.Backend.IsBusy && !app.SaveService.IsBusy &&
                app.Coordinator.State==PauseMenuState.Title,"title ready for a new isolated run");
            yield return Click("CampusWeekEntry");
            yield return Until(()=>Object.FindObjectsByType<InputField>().Any(x=>x.name=="CampusWeekPlayerName"),
                "name entry");
            Object.FindObjectsByType<InputField>().Single(x=>x.name=="CampusWeekPlayerName").text="林知夏";
            titleAuto=(SaveSlotSummary)app.SaveService.GetSlotSummaries()[0];
            Assert.True(titleAuto.IsValid,titleAuto.ErrorCode);
            yield return Click("CampusWeekStart");
            // Scene objects can be ready a frame before the backend binds this run.
            yield return Until(()=>SceneManager.GetActiveScene().name==Bed && Map()?.sessionState!=null &&
                !app.Backend.IsBusy && app.Lifetime.IsActive && app.Lifetime.RunId==State.runId &&
                app.Coordinator.State==PauseMenuState.Gameplay,"bound new campus game");
            session=app.Lifetime.RuntimeSessionId;
            yield return ReadStory();
            yield return Room(Home);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room(Bed);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Travel("location_school",School);
            yield return Quiet();
            // A headless Editor has no focused Game view; send the synthetic device
            // to its player loop. The project settings asset is neither changed nor saved.
            originalInput=InputSystem.settings;
            batchInput=Object.Instantiate(originalInput);
            batchInput.hideFlags=HideFlags.HideAndDontSave;
            batchInput.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batchInput.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            batchInput.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings=batchInput;
            keyboard=InputSystem.AddDevice<Keyboard>("WindowDeskTestKeyboard");
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            keyboard.MakeCurrent();
            Assert.True(CampusWeekSocial.CanHelpAtDesk(State));
            Assert.False(GameplayInputGate.IsBlocked);
            Assert.True(Stack.enabled && !Delivery.Carrying && !Paper.Visible);
            Assert.Null(Map().facingInteractor.currentTarget,"No forced interaction on arrival.");
            Assert.AreEqual(1,Map().interactionTargets.Count(t=>t.interactionId==CampusWeekSocial.SeatId));
            Assert.AreEqual(1,Map().interactionTargets.Count(t=>t.interactionId==CampusExerciseDelivery.PodiumId));
            Assert.AreEqual(CampusWeekWindowDeskPreview.Variant.Live,CampusWeekWindowDeskPreview.Selection);
            TestContext.WriteLine("New game school entry: "+Map().playerController.transform.position);
        }

        static IEnumerator Quiet()
        {
            yield return Until(()=>!GameplayInputGate.IsBlocked && !GameApplicationRuntime.Instance.SaveService.IsBusy &&
                Object.FindAnyObjectByType<LocationToastView>()==null && GameObject.Find("SaveFeedbackPanel")==null,
                "quiet school map");
            yield return new WaitForSecondsRealtime(.20f);
        }

        IEnumerator Walk(Key key,float until)
        {
            var player=Map().playerController;
            bool horizontal=key==Key.A||key==Key.D;
            float sign=key==Key.A||key==Key.S?-1:1;
            float Pos()=>horizontal ? player.transform.position.x : player.transform.position.y;
            float deadline=Time.realtimeSinceStartup+4;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            yield return null;
            TestContext.WriteLine("key="+key+" held="+keyboard[key].isPressed+" current="+(Keyboard.current==keyboard)+
                " enabled="+keyboard.enabled+" sim="+player.body.simulated+" canMove="+player.canMove+
                " moving="+player.IsMoving+" gate="+GameplayInputGate.IsBlocked+" scale="+Time.timeScale);
            while ((until-Pos())*sign>.055f && Time.realtimeSinceStartup<deadline) yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            TestContext.WriteLine(key+" -> "+player.transform.position+" target="+Map().facingInteractor.currentTarget?.interactionId);
            Assert.That(Pos(),Is.EqualTo(until).Within(.28f),"Walk "+key+" from aisle; player="+player.transform.position);
        }

        IEnumerator TowardBooks()
        {
            yield return Walk(Key.W,-.65f);
            yield return Walk(Key.A,-3.2f);
            AssertTarget(CampusWeekSocial.SeatId);
        }

        static void AssertTarget(string id)
        {
            var target=Map().facingInteractor.currentTarget;
            Assert.NotNull(target,"No target at "+Map().playerController.transform.position);
            Assert.AreEqual(id,target.interactionId,"Wrong interaction won at "+Map().playerController.transform.position);
        }

        IEnumerator Use(string id)
        {
            yield return Until(()=>!GameplayInputGate.IsBlocked,"E available");
            AssertTarget(id);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator Reload()
        {
            var state=State;
            var previous=Delivery;
            var originalPaper=Paper;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Quiet();
            LoadOperationResult result=null;
            var slots=app.SaveService.GetSlotSummaries().Cast<SaveSlotSummary>().ToArray();
            var slot=new SaveSlotId(0);
            // In a sequence the previous run still owns slot 0. Use an empty manual slot
            // in that case, never replace or load the previous character's checkpoint.
            if (!titleAuto.IsEmpty)
            {
                Assert.AreNotEqual(titleAuto.RunId,state.runId);
                Assert.AreEqual(titleAuto.Revision,slots[0].Revision,"Foreign autosave changed.");
                var blank=slots.First(x=>!x.SlotId.IsAutomatic && x.IsValid && x.IsEmpty);
                slot=blank.SlotId;
                SaveOperationResult saved=null;
                yield return app.SaveService.SaveExpectedAsync(slot,blank.Revision,false,x=>saved=x);
                Assert.True(saved!=null && saved.Success,saved?.ErrorCode);
            }
            TestContext.WriteLine("Checkpoint slot="+slot.Value+" protected prior run="+!titleAuto.IsEmpty);
            yield return app.SaveService.LoadAsync(slot,x=>result=x);
            Assert.True(result!=null && result.Success,result?.ErrorCode);
            Assert.AreNotSame(state,result.State.Session);
            Assert.AreEqual(state.runId,result.State.Session.runId);
            GameFlowRestoreResult restore=null;
            yield return app.FlowService.RestoreLoadedGameAsync(result.State,x=>restore=x);
            Assert.True(restore!=null && restore.Success,restore?.ErrorCode);
            session=app.Lifetime.RuntimeSessionId;
            yield return Until(()=>SceneManager.GetActiveScene().name==School && Map()?.sessionState!=null,"restored school");
            yield return Quiet();
            Assert.True(previous==null && originalPaper==null);
            Assert.AreSame(result.State.Session,State);
            keyboard.MakeCurrent();
        }

        IEnumerator Tuesday()
        {
            yield return Advance(State,1,TimePeriod.Afternoon);
            yield return Advance(State,1,TimePeriod.Evening);
            yield return Travel("location_home",Home);
            yield return Room(Bed);
            yield return Advance(State,1,TimePeriod.Night);
            yield return Advance(State,2,TimePeriod.Morning);
            yield return Travel("location_school",School);
            yield return Quiet();
            keyboard.MakeCurrent();
            Assert.True(Paper.Visible && Echo.enabled && !Stack.enabled);
            Assert.AreEqual(Part.None,Paper.Marks);
            yield return TowardBooks();
        }

        [UnityTest]
        public IEnumerator WalkHandOverAndDraw()
        {
            yield return StartWeek();
            var state=State;
            var flags=state.storyFlags.ToArray();
            int morningEnergy=state.playerState.energy;
            int left=CampusWeekV2.FreeLeft(state);
            var hud=Map().hudView.prototypeHud;
            var identity=hud.transform.Find("IdentityPanel");
            Assert.AreSame(identity,hud.taskButton.transform.parent);
            Assert.AreEqual(FontStyle.Normal,hud.taskObjectiveText.fontStyle);
            AssertHit(hud.taskButton);
            AssertHit(identity.Find("CampusWeekSchedule").GetComponent<Button>());
            var gate=Map().interactionTargets.Single(x=>x && x.interactionId=="school_exit");
            var facing=Map().facingInteractor;
            // Probe the real resolver at the threshold without moving the player or opening a portal.
            Assert.AreSame(gate,facing.RefreshCurrentTarget((Vector2)gate.transform.position+Vector2.down*.6f));
            Assert.Null(facing.RefreshCurrentTarget(Map().playerController.transform.position));
            yield return Record("01-arrival");
            var board=Map().taskBoardView;
            foreach (bool key in new[]{false,true})
            {
                yield return Press("TaskCard",submit:key);
                yield return Until(()=>board.panelRoot.activeInHierarchy,"open classroom journal");
                if (!key) yield return Record("01a-actual-journal");
                yield return Press(board.closeButton.name,submit:key);
                yield return Quiet();
                Assert.False(board.panelRoot.activeSelf);
            }
            keyboard.MakeCurrent();
            yield return TowardBooks();
            yield return Record("02-noticed");
            var hint=Map().promptView;
            StringAssert.Contains("扶住练习本",hint.promptText.text);
            Assert.AreEqual(1,Object.FindObjectsByType<MapInteractionPromptView>().Count(v=>v.panelRoot.activeInHierarchy));
            Assert.False(hint.canvasGroup.blocksRaycasts || hint.promptText.raycastTarget);
            Assert.Less(((RectTransform)hint.panelRoot.transform).rect.width,200);
            yield return Use(CampusWeekSocial.SeatId);
            yield return Record("03-in-room-choice");
            yield return Press("Desk_Leave",repeat:true);
            yield return Walk(Key.D,-2.30f);
            Assert.Null(Map().facingInteractor.currentTarget);
            CollectionAssert.AreEqual(flags,state.storyFlags);
            yield return Walk(Key.A,-3.20f);
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Take",repeat:true);
            Assert.True(Delivery.Carrying);
            yield return Use(CampusWeekSocial.SeatId);
            Assert.False(Delivery.Carrying);
            CollectionAssert.AreEqual(flags,state.storyFlags);
            yield return Record("04-cancelled");
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Take");
            yield return Walk(Key.W,1.40f);
            yield return Record("05-carry");
            yield return Walk(Key.D,-1.55f);
            AssertTarget(CampusExerciseDelivery.PodiumId);
            CollectionAssert.AreEqual(flags,state.storyFlags);
            yield return Record("06-podium-ready");
            StringAssert.Contains("放上讲台",hint.promptText.text);
            Assert.False(hint.canvasGroup.blocksRaycasts);
            yield return Use(CampusExerciseDelivery.PodiumId);
            Assert.True(state.HasStoryFlag(CampusWeekSocial.Accompanied) && state.HasStoryFlag(CampusWeekSocial.Met));
            Assert.False(Delivery.Carrying);
            Assert.AreEqual("两人一起垒齐",Stack.sprite.name);
            Assert.AreNotEqual(CampusExerciseDelivery.PodiumId,Map().facingInteractor.currentTarget?.interactionId);
            Assert.AreEqual(morningEnergy,state.playerState.energy);
            Assert.AreEqual(left,CampusWeekV2.FreeLeft(state));
            yield return Quiet();
            yield return Record("07-delivered");
            yield return Reload();
            Assert.True(State.HasStoryFlag(CampusWeekSocial.Accompanied) && !Delivery.Carrying);
            Assert.AreEqual("两人一起垒齐",Stack.sprite.name);
            yield return Record("08-delivery-reload");
            yield return Tuesday();
            Assert.AreEqual("并排的两个红折角",Echo.sprite.name);
            yield return Record("09-tuesday-pair");
            yield return Use(CampusWeekSocial.SeatId);
            yield return Record("10-invitation");
            yield return Press("Desk_Later");
            Assert.True(CampusWeekSocial.CanInviteAtDesk(State));
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Today",submit:true,repeat:true);
            Assert.True(State.HasStoryFlag(CampusWeekSocial.Tuesday));
            yield return Advance(State,2,TimePeriod.Afternoon);
            Assert.True(CampusWeekSocial.DueNow(State));
            yield return Quiet();
            yield return Record("11-ready");
            Assert.AreSame(Map().hudView.prototypeHud.transform,Map().hudView.prototypeHud.taskButton.transform.parent);
            Assert.AreEqual(420f,((RectTransform)Map().promptView.panelRoot.transform).rect.width);
            int before=State.playerState.energy, uses=CampusWeekSocial.DrawingCount(State);
            yield return Use(CampusWeekSocial.SeatId);
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("Pencil_Tree");
            yield return Press("WeekSketch_Chair");
            yield return Press("WeekSketch_Cancel");
            yield return Quiet();
            Assert.AreEqual(Part.None,Paper.Marks);
            Assert.AreEqual(before,State.playerState.energy);
            yield return Record("12-cancelled");
            yield return Use(CampusWeekSocial.SeatId);
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("Pencil_Tree");
            yield return Press("WeekSketch_Frame",submit:true);
            yield return Record("13-drawing");
            yield return Press("WeekSketch_Hand",repeat:true);
            yield return SelectStory("收好");
            yield return Quiet();
            Assert.AreEqual(Part.Frame|Part.Tree,Paper.Marks);
            Assert.AreEqual(before-8,State.playerState.energy);
            Assert.AreEqual(uses+1,CampusWeekSocial.DrawingCount(State));
            Assert.AreEqual(TimePeriod.Evening,CampusWeekV2.Moment(State));
            yield return Record("14-result");
            yield return Reload();
            Assert.AreEqual(Part.Frame|Part.Tree,Paper.Marks);
            Assert.AreEqual(before-8,State.playerState.energy);
            yield return Record("15-result-reload");
        }

        [UnityTest]
        public IEnumerator PointInsteadAndLeaveFrameBlank()
        {
            yield return StartWeek();
            yield return TowardBooks();
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Point",submit:true,repeat:true);
            Assert.True(State.HasStoryFlag(CampusWeekSocial.Met));
            Assert.False(State.HasStoryFlag(CampusWeekSocial.Accompanied));
            Assert.AreEqual("独自放的一叠",Stack.sprite.name);
            yield return Quiet();
            yield return Record("16-directed");
            yield return Tuesday();
            Assert.AreEqual("单个蓝折角",Echo.sprite.name);
            yield return Record("17-tuesday-single");
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Today");
            yield return Advance(State,2,TimePeriod.Afternoon);
            yield return Use(CampusWeekSocial.SeatId);
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("Pencil_Chair");
            yield return Press("Pencil_Tree");
            yield return Press("WeekSketch_Hand",repeat:true);
            yield return SelectStory("收好");
            yield return Quiet();
            Assert.AreEqual(Part.Chair|Part.Tree,Paper.Marks);
            yield return Record("18-alternate-art");
            yield return Travel("location_home",Home);
            yield return Travel("location_school",School);
            yield return Quiet();
            Assert.AreEqual(Part.Chair|Part.Tree,Paper.Marks);
            yield return Record("19-return");
        }

        [UnityTest]
        public IEnumerator CarryingNeverCommitsOnLeavingOrOpeningTheSchedule()
        {
            yield return StartWeek();
            yield return TowardBooks();
            yield return Use(CampusWeekSocial.SeatId);
            yield return Press("Desk_Take");
            yield return Click("CampusWeekSchedule");
            yield return Press("Desk_Continue");
            Assert.True(Delivery.Carrying);
            var old=Delivery;
            yield return Travel("location_home",Home);
            Assert.True(old==null);
            Assert.IsFalse(State.HasStoryFlag(CampusWeekSocial.Met));
            Assert.IsNull(GameObject.Find("练习本 · 书摞"));
            yield return Travel("location_school",School);
            yield return Quiet();
            Assert.True(Stack.enabled && !Delivery.Carrying);
            int energy=State.playerState.energy;
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("先上课，不打招呼");
            yield return Quiet();
            Assert.AreEqual(energy-8,State.playerState.energy);
            Assert.False(State.HasStoryFlag(CampusWeekSocial.Met));
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(State));
            Assert.False(Stack.enabled || Echo.enabled || Paper.Visible);
            yield return Record("20-walked-away");
        }

        IEnumerator AtShelf()
        {
            keyboard.MakeCurrent();
            var p = Map().playerController.transform;
            if (p.position.x < 7.65f) yield return Walk(Key.D, 7.9f);
            if (p.position.y > -5f) yield return Walk(Key.S, -5.20f);
            AssertTarget(CampusWeekBookShelf.PointId);
        }

        [UnityTest]
        public IEnumerator WalkPairCorrectAndRecall()
        {
            yield return StartWeek();
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("先上课，不打招呼");
            yield return Quiet();
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(State));
            var owned = State.deckState.masterDeck.Select(c => c.cardId).ToArray();
            int budget = CampusWeekV2.FreeLeft(State);
            void NoCommit()
            {
                Assert.AreEqual(budget, CampusWeekV2.FreeLeft(State));
                Assert.False(State.HasStoryFlag(CampusWeekMethods.CompareFact));
                Assert.False(CampusWeekMethods.KnowsCompare(State));
                Assert.False(CampusWeekBookShelf.Finished(State));
                StringAssert.EndsWith("shelf_mismatch", CampusWeekMapProps.Sleeve(State));
                CollectionAssert.AreEqual(owned, State.deckState.masterDeck.Select(c => c.cardId));
            }
            void PairedCue()
            {
                var world = GameObject.Find("OpenShelf/书脊签")?.GetComponent<SpriteRenderer>();
                Assert.True(world && world.enabled);
                var inset = MapEventChoiceView.Instance.GetComponentsInChildren<Image>()
                    .Single(layer => layer.name == "shelf_matched");
                Assert.True(inset.isActiveAndEnabled);
                Assert.False(inset.raycastTarget);
                Assert.AreEqual(world.sprite, inset.sprite, "Receipt must show the same two books as the shelf.");
            }
            void LearnedOnce()
            {
                Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(State));
                Assert.AreEqual(budget - 1, CampusWeekV2.FreeLeft(State));
                Assert.True(CampusWeekMethods.KnowsCompare(State));
                Assert.AreEqual(1, State.storyFlags.Count(f => f == CampusWeekMethods.CompareFact));
                Assert.AreEqual(1, State.storyFlags.Count(f => f == CampusWeekBookShelf.Paired));
                CollectionAssert.AreEqual(owned, State.deckState.masterDeck.Select(c => c.cardId));
            }

            yield return AtShelf();
            yield return Record("21-shelf-before");
            yield return Use(CampusWeekBookShelf.PointId);
            yield return SelectStory("按书脊给封套配册");
            yield return Record("22-register");
            yield return Press("ShelfPick17");
            yield return Press("ShelfUpper");
            Assert.False(GameObject.Find("ShelfBind").GetComponent<Button>().interactable);
            yield return Press("ShelfPick71");
            yield return Press("ShelfLower");
            yield return Press("ShelfBind");
            StringAssert.Contains("17", GameObject.Find("BooksHint").GetComponent<Text>().text);
            NoCommit();
            yield return Record("23-mismatch");
            // Remove the first book from the wrong sleeve, displacing the second.
            yield return Press("ShelfUpper");
            yield return Press("ShelfLower");
            Assert.False(GameObject.Find("ShelfBind").GetComponent<Button>().interactable);
            yield return Press("ShelfPick71");
            yield return Press("ShelfUpper");
            Assert.True(GameObject.Find("ShelfBind").GetComponent<Button>().interactable);
            NoCommit();
            yield return Record("24-correct-uncommitted");
            yield return Press("ShelfBack", repeat:true);
            yield return Quiet();
            Assert.IsNull(GameObject.Find("BookTable"));
            NoCommit();
            yield return Reload();
            NoCommit();
            yield return AtShelf();
            yield return Record("25-cancel-and-reload");
            yield return Use(CampusWeekBookShelf.PointId);
            yield return SelectStory("按书脊给封套配册");
            Assert.False(GameObject.Find("ShelfBind").GetComponent<Button>().interactable);
            // Follow the real focus links rather than selecting a correct target by name.
            var events = UnityEngine.EventSystems.EventSystem.current;
            void Focused(string name)
            {
                Assert.AreEqual(name, events.currentSelectedGameObject?.name);
                AssertHit(events.currentSelectedGameObject.GetComponent<Button>());
            }
            Focused("ShelfPick17");
            yield return Press("ShelfPick17", submit:true);
            Focused("ShelfUpper");
            var down = new UnityEngine.EventSystems.AxisEventData(events)
                { moveDir = UnityEngine.EventSystems.MoveDirection.Down, moveVector = Vector2.down };
            UnityEngine.EventSystems.ExecuteEvents.Execute(events.currentSelectedGameObject, down,
                UnityEngine.EventSystems.ExecuteEvents.moveHandler);
            Focused("ShelfLower");
            yield return Press("ShelfLower", submit:true);
            Focused("ShelfPick71");
            yield return Press("ShelfPick71", submit:true);
            Focused("ShelfUpper");
            yield return Press("ShelfUpper", submit:true);
            Focused("ShelfBind");
            NoCommit();
            yield return Press("ShelfBind", submit:true, repeat:true);
            LearnedOnce();
            PairedCue();
            yield return Record("26-learn-compare");
            yield return SelectStory("收好");
            yield return Quiet();
            yield return CheckMarker("OpenShelf/书脊签", "shelf_matched");
            yield return Record("27-filed");
            yield return Reload();
            LearnedOnce();
            yield return AtShelf();
            yield return CheckMarker("OpenShelf/书脊签", "shelf_matched");
            yield return Use(CampusWeekBookShelf.PointId);
            PairedCue();
            yield return Record("28-recall");
            yield return SelectStory("放回原处");
            yield return Quiet();
            LearnedOnce();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);
            keyboard=null;
            if (originalInput) InputSystem.settings=originalInput;
            if (batchInput) Object.Destroy(batchInput);
            batchInput=originalInput=null;
            if (!app || session==null || !app.Lifetime.Matches(session)) yield break;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            CampusJournalModal.TryCloseActive();
            MapEventChoiceView.Instance?.Close();
            yield return Until(()=>!app.SaveService.IsBusy,"settle classroom writes");
            yield return app.ReturnToMenuAsync();
            Assert.False(app.Lifetime.IsActive);
            Assert.AreEqual(PauseMenuState.Title,app.Coordinator.State);
            if (!titleAuto.IsEmpty)
                Assert.AreEqual(titleAuto.Revision,((SaveSlotSummary)app.SaveService.GetSlotSummaries()[0]).Revision,
                    "Returning to title must preserve another run's slot.");
            session=null;
        }
#endif
    }
}
