using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using static StudentGrowth.Tests.CampusWeekPresentationCapturePlayModeTests;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    // Integration contract: no flags, clocks, rewards or scores are injected by this test.
    public sealed class CampusWeekV2EndToEndPlayModeTests
    {
        private const string Name = "林知夏";
        private const string School = "SchoolMapScene";
        private const string Bedroom = "HomeBedroomScene";
        private const string Living = "HomeLivingRoomScene";
        private const string DonePrologue = "campus_week_v2_prologue_complete";

        [UnityTest]
        public IEnumerator NamedChildKeepsPromiseTakesFridayQuizAndSavesWeekAtHome()
        {
            if (!Application.isBatchMode) Assert.Ignore("This route requires isolated batch-mode save slots.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            // Refuse to press even the first New Game button against the real user's slots.
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "main menu");
            var legacyRevision=app.TitleLatest(false,out _)?.Revision;
            yield return Click("CampusWeekEntry");
            var nameField = Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName");
            nameField.text = Name;
            yield return Click("CampusWeekStart");
            yield return Until(() => Scene() == Bedroom && Map()?.sessionState != null, "new V2 childhood map");
            var state = Map().sessionState;
            Assert.That(CampusWeekV2.IsActive(state), Is.True);
            Assert.That(CampusWeekIdentity.NameOf(state), Is.EqualTo(Name));
            Assert.That(app.UsesCampusSlots,Is.True,"V2 may not write to legacy slots.");
            Assert.That(state.HasStoryFlag(DonePrologue), Is.False, "An opt-in file must start in childhood, not skip it.");
            yield return ReadStory();
            Assert.That(Find("CampusWeekSchedule"),Is.Null,"The map schedule must not interrupt the childhood prologue.");
            yield return Room(Living);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            Assert.That(state.HasStoryFlag("campus_week_v2_child_ask"), Is.True, "Mother's memory was not recorded.");
            Assert.That(state.HasStoryFlag(DonePrologue), Is.False);
            yield return Room(Bedroom);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Until(() => state.HasStoryFlag(DonePrologue), "packing completes childhood");
            At(state, 1, TimePeriod.Morning);
            Assert.That(CampusWeekV2.FreeLeft(state),Is.EqualTo(9));

            for (int day = 1; day <= 4; ++day)
            {
                At(state,day,TimePeriod.Morning);
                Assert.That(CampusWeekV2.IsExamDue(state), Is.False);
                yield return Travel("location_school", School);
                Assert.That(Find("StageBossEntry"), Is.Null, "An exam button appeared before Friday.");
                yield return Attend(state, day);
                At(state,day,TimePeriod.Afternoon);
                Assert.That(CampusWeekV2.FreeLeft(state),Is.EqualTo(11 - 2*day),"Fixed morning must not spend either free block.");
                if (day == 2)
                {
                    Assert.That(state.HasStoryFlag(CampusWeekSocial.Tuesday), Is.True, "Tuesday invitation did not persist.");
                    yield return PaintWindow(state);
                }
                else if(day==3) yield return PlayWednesdayReview(state);
                else yield return Advance(state,day,TimePeriod.Evening);
                At(state,day,TimePeriod.Evening);
                yield return Travel("location_home", Living);
                yield return Room(Bedroom);
                yield return Advance(state,day,TimePeriod.Night);
                yield return Advance(state,day+1,TimePeriod.Morning);
            }

            At(state,5,TimePeriod.Morning);
            yield return Travel("location_school", School);
            Assert.That(CampusWeekV2.IsExamDue(state), Is.True);
            yield return Click("StageBossEntry");
            yield return Until(() => state.BattleFlow.Phase == BattleFlowPhase.Active, "real Friday exam");
            var controller = Map().challengeController;
            var battle = state.BattleFlow;
            Assert.That(state.stageState.currentStage.bossChallenge.challengeId, Is.EqualTo("boss_p1_class_quiz"));
            var equipped=CampusWeekDeck.LearningCards(state).Select(c=>c.cardId).ToArray();
            var opening=controller.SandboxEngine.Snapshot();
            Assert.That(opening.MaxHp,Is.EqualTo(18),"V2 exams use the temporary 18-point focus meter.");
            Assert.That(opening.Hp,Is.EqualTo(Math.Max(8,Math.Min(18,11+state.playerState.energy/10-
                (state.playerState.pressure>=60?2:0)))));
            Assert.That(equipped.Distinct().Count(),Is.EqualTo(6));
            CollectionAssert.AreEqual(equipped,opening.Definition.Deck.Select(c=>c.Id).ToArray());
            Assert.That(opening.InPile(BattlePile.Hand).Count,Is.GreaterThan(0));
            CollectionAssert.DoesNotContain(equipped,"card_week_shared_sketch","A memory from the promise is not a maths card.");
            int playedRounds = 0;
            // An unprepared pupil may hand in a blank paper and must still be able to finish the week.
            while (battle.Phase == BattleFlowPhase.Active && playedRounds < 4)
            {
                var shot = controller.SandboxEngine.Snapshot();
                var command = controller.EndEngineTurn(new BattleRequest(shot.RuntimeSessionId, shot.BattleId,
                    shot.Revision, Guid.NewGuid().ToString("N")));
                Assert.That(command.Accepted, Is.True, command.Failure.ToString());
                ++playedRounds;
                battle.ProcessResult();
                yield return null;
            }
            Assert.That(playedRounds,Is.EqualTo(3));
            Assert.That(battle.Phase,Is.EqualTo(BattleFlowPhase.ResultOpen),battle.Failure);
            Assert.That(battle.TryReturn(),Is.True,battle.Failure);
            yield return ReadStory();
            Assert.That(Scene(), Is.EqualTo(School));
            At(state,5,TimePeriod.Afternoon);
            Assert.That(CampusWeekV2.FreeLeft(state),Is.EqualTo(1));
            Assert.That(CampusWeekV2.IsExamDue(state),Is.False);
            Assert.That(state.HasStoryFlag("campus_week_v2_quiz_settled"),Is.True);
            yield return CheckMarker("Blackboard/考后卷角","board_slip");
            yield return Record("16b-after-quiz-HUD",4.8f);
            int score=CampusWeekV2.QuizScore(state);
            Assert.That(score,Is.InRange(0,44),"A blank paper shouldn't pass.");
            Assert.That(Find("StageBossEntry"),Is.Null,"Quiz was offered a second time.");
            yield return Travel("location_home",Living);
            yield return Room(Bedroom);
            int stressBeforeRest=state.playerState.pressure;
            yield return Interact("activity_home_rest_early_sleep");
            yield return SelectStory("考后休息一会儿");
            yield return Until(()=>CampusWeekV2.IsRecapDue(state),"bedroom rest consumes exactly the last Friday block");
            Assert.That(state.playerState.pressure,Is.EqualTo(Math.Max(0,stressBeforeRest-6)));
            Assert.That(CampusWeekV2.FreeLeft(state),Is.Zero);
            StringAssert.Contains("周五考完先歇了会儿",CampusWeekJournal.OptionalMemories(state));
            yield return Click("CampusWeekSchedule");
            yield return ChooseFinalJournal();
            yield return ReadStory();
            Assert.That(Object.FindObjectsByType<CampusWeekSketchArt>(),Is.Empty,"Journal thumbnail outlived the journal.");
            Assert.That(CampusWeekV2.IsComplete(state),Is.True);
            Assert.That(CampusWeekV2.Day(state),Is.EqualTo(5),"Week preview must not advance the clock to day six.");
            yield return VerifySave(app,state,score);
            Assert.That(app.TitleLatest(false,out _)?.Revision,Is.EqualTo(legacyRevision),"V2 changed the classic save slots.");
        }

        internal static IEnumerator CheckMarker(string path,string spriteName)
        {
            yield return null;
            yield return null;
            var marker=GameObject.Find(path)?.GetComponent<SpriteRenderer>();
            Assert.That(marker,Is.Not.Null,"Missing in-world cue: "+path);
            Assert.That(marker.enabled,Is.True,"Hidden in-world cue: "+path);
            var expected=Resources.Load<Sprite>(CampusWeekMapProps.Art+spriteName);
            Assert.That(expected,Is.Not.Null,spriteName);
            Assert.That(marker.sprite,Is.EqualTo(expected),path);
        }

        private static IEnumerator PaintWindow(GameSessionState s)
        {
            int left=CampusWeekV2.FreeLeft(s), drawing=CampusWeekSocial.DrawingCount(s);
            int energy=s.playerState.energy, pressure=s.playerState.pressure;
            var original=s.deckState.masterDeck.Select(c=>c.cardId).ToArray();
            void StillFree()
            {
                At(s,2,TimePeriod.Afternoon);
                Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(left));
                Assert.That(CampusWeekSocial.DrawingCount(s),Is.EqualTo(drawing));
                Assert.That(s.HasStoryFlag(CampusWeekSocial.Kept),Is.False);
                Assert.That(CampusWeekSketch.Result(s),Is.EqualTo(CampusWeekSketch.Part.None));
                Assert.That(s.playerState.energy,Is.EqualTo(energy));
                Assert.That(s.playerState.pressure,Is.EqualTo(pressure));
                CollectionAssert.AreEqual(original,s.deckState.masterDeck.Select(c=>c.cardId));
            }

            yield return CheckMarker("StudentDesk_R01_C01/阿禾画本","desk_open");
            yield return Record("10a-open-desk-HUD",4.8f);
            yield return CheckMarker("OpenShelf/书脊签","shelf_mismatch");
            // Preview the competing option. Returning to the desk is a decision, not an action.
            yield return Interact("campus_week_school_book_shelf");
            yield return SelectStory("按书脊给封套配册");
            yield return CampusWeekClassroomPlayModeTests.MatchShelfBooks();
            yield return Record("10-shelf-or-promise");
            yield return SelectStory("先去找阿禾");
            yield return ReadStory();
            StillFree();
            Assert.That(s.HasStoryFlag("campus_week_v2_shelf_paired"),Is.False);

            yield return Interact("week_v2_ahe_desk");
            yield return SelectStory("坐下，一起画完树影");
            yield return Press("WeekSketch_Tree");
            Assert.That(Find("WeekSketch_Hand"),Is.Null,"One mark isn't a finished sketch.");
            yield return Press("WeekSketch_Chair",submit:true);
            Assert.That(Find("WeekSketch_Hand"),Is.Not.Null);
            yield return Press("WeekSketch_Chair",submit:true);
            Assert.That(Find("WeekSketch_Hand"),Is.Null,"Erasing a mark should close hand-in again.");
            StillFree();
            yield return Press("WeekSketch_Cancel");
            yield return ReadStory();
            StillFree();

            yield return Interact("week_v2_ahe_desk");
            yield return SelectStory("坐下，一起画完树影");
            yield return Record("11-sketch-new");
            yield return Press("WeekSketch_Frame",submit:true);
            Assert.That(Find("WeekSketch_Hand"),Is.Null,"Closing the book leaked the previous pencil stroke.");
            yield return Press("Pencil_Tree");
            yield return Record("12-sketch-two-marks");
            StillFree();
            yield return Press("WeekSketch_Hand",repeat:true);
            yield return ReadStory();
            Assert.That(s.HasStoryFlag(CampusWeekSocial.Kept),Is.True);
            Assert.That(CampusWeekSketch.Result(s),Is.EqualTo(CampusWeekSketch.Part.Chair));
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(left-1));
            Assert.That(CampusWeekSocial.DrawingCount(s),Is.EqualTo(drawing+1));
            Assert.That(s.playerState.energy,Is.EqualTo(Math.Max(0,energy-8)));
            Assert.That(s.playerState.pressure,Is.EqualTo(Math.Max(0,pressure-(energy<25?0:3))));
            yield return CheckMarker("StudentDesk_R01_C01/阿禾画本","desk_closed");
            yield return Interact("week_v2_ahe_desk");
            yield return SelectStory("翻开我们那半张画");
            yield return Record("12b-desk-revisit");
            Assert.That(Object.FindObjectsByType<CampusWeekSketchArt>().Single().Marks,
                Is.EqualTo(CampusWeekSketch.Part.Tree|CampusWeekSketch.Part.Frame));
            yield return Press("WeekSketch_Close");
            yield return ReadStory();
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(left-1));
            Assert.That(CampusWeekSocial.DrawingCount(s),Is.EqualTo(drawing+1));
            foreach(var id in new[]{"card_week_sketch","card_week_shared_sketch"})
                Assert.That(s.deckState.masterDeck.Count(c=>c.cardId==id),Is.EqualTo(1),id);
        }

        private static IEnumerator PlayWednesdayReview(GameSessionState s)
        {
            var equipped=CampusWeekDeck.LearningCards(s).Select(c=>c.cardId).ToArray();
            int budget=CampusWeekV2.FreeLeft(s);
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("复习角：试两道题");
            int energy=s.playerState.energy, math=s.playerState.math, pressure=s.playerState.pressure;
            yield return SelectStory("分两步讲");
            yield return Until(()=>s.BattleFlow.Phase==BattleFlowPhase.Active,"Wednesday split practice");
            var flow=s.BattleFlow;
            var engine=Map().challengeController.SandboxEngine;
            var opening=engine.Snapshot();
            Assert.That(opening.Definition.MaxTurns,Is.EqualTo(2));
            Assert.That(opening.Definition.DrawCount,Is.EqualTo(3));
            Assert.That(opening.Definition.IsSplitPractice,Is.True);
            Assert.That(opening.CanClip,Is.False);
            Assert.That(opening.Energy,Is.EqualTo(2));
            CollectionAssert.AreEqual(equipped,opening.Definition.Deck.Select(c=>c.Id));
            yield return Record("13-split-first");
            // Play the weakest sufficient card: this works for every default 3-of-6 opening,
            // including hands whose entire remaining budget is zero after solving page one.
            int Gain(CardInstance card)=>engine.GetCardPreview(card.InstanceId).ProgressChange;
            var first=opening.InPile(BattlePile.Hand).OrderBy(Gain).First(c=>Gain(c)>=6);
            yield return Press("Card_"+first.InstanceId);
            var solved=engine.Snapshot();
            Assert.That(solved.CanClip,Is.True);
            Assert.That(solved.FirstProgress,Is.GreaterThanOrEqualTo(6));
            var clip=solved.InPile(BattlePile.Hand).OrderByDescending(Gain).First();
            yield return Press("Clip_"+clip.InstanceId,submit:true);
            Assert.That(engine.Snapshot().ClippedInstanceId,Is.EqualTo(clip.InstanceId));
            yield return Record("14-split-held");
            yield return Press("EndTurn");
            var second=engine.Snapshot();
            Assert.That(second.Turn,Is.EqualTo(2));
            Assert.That(second.FirstProgress,Is.EqualTo(solved.FirstProgress));
            Assert.That(second.Progress,Is.Zero,"Surplus from the first question cannot solve the second.");
            Assert.That(second.Energy,Is.EqualTo(2));
            var hand=second.InPile(BattlePile.Hand);
            Assert.That(hand.Count,Is.EqualTo(3));
            Assert.That(hand.Count(c=>c.InstanceId==clip.InstanceId),Is.EqualTo(1));
            Assert.That(second.Cards.Select(c=>c.InstanceId).Distinct().Count(),Is.EqualTo(6));
            yield return Record("15-split-second");
            var answer=hand.OrderByDescending(c=>c.InstanceId==clip.InstanceId).First(c=>Gain(c)>=10);
            yield return Press("Card_"+answer.InstanceId,submit:true);
            yield return Until(()=>flow.Phase==BattleFlowPhase.ResultOpen,"both pages checked");
            var final=engine.Snapshot();
            Assert.That(final.SolvedQuestions,Is.EqualTo(2));
            Assert.That(final.UsedClip,Is.EqualTo(answer.InstanceId==clip.InstanceId));
            Assert.That(flow.Result.Success,Is.True);
            yield return Record("16-split-receipt");
            yield return Press("Return");
            yield return ReadStory();
            Assert.That(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip),Is.EqualTo(final.UsedClip));
            Assert.That(s.playerState.math,Is.EqualTo(math+1));
            Assert.That(s.playerState.energy,Is.EqualTo(Math.Max(0,energy-10)));
            Assert.That(s.playerState.pressure,Is.EqualTo(pressure+(energy<25?4:1)));
            Assert.That(Scene(),Is.EqualTo(School));
            At(s,3,TimePeriod.Evening);
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(budget-1));
            Assert.That(s.HasStoryFlag(CampusWeekPractice.Done),Is.True);
            Assert.That(s.HasStoryFlag(CampusWeekV2.QuizSettled),Is.False);
            CollectionAssert.AreEqual(equipped,CampusWeekDeck.LearningCards(s).Select(c=>c.cardId));
        }

        private static void At(GameSessionState s,int day,TimePeriod moment)
        {
            Assert.That(CampusWeekV2.Day(s),Is.EqualTo(day));
            Assert.That(CampusWeekV2.Moment(s),Is.EqualTo(moment),"day " + day);
        }
        private static string Scene() => SceneManager.GetActiveScene().name;
        internal static FullscreenMapSceneController Map() => Object.FindAnyObjectByType<FullscreenMapSceneController>();
        private static Button Find(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(b =>
            b.name == name && b.isActiveAndEnabled && b.IsInteractable());
        // Unlike invoking onClick directly, dispatch through the event system. Check the
        // top hit at the visible centre, so a transparent overlay cannot hide a dead button.
        internal static void AssertHit(Button button)
        {
            var system=EventSystem.current;
            Assert.That(system,Is.Not.Null,"A visible button needs an event system.");
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)button.transform;
            var root=button.GetComponentInParent<Canvas>().rootCanvas;
            var camera=root.renderMode==RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            var hits=new System.Collections.Generic.List<RaycastResult>();
            system.RaycastAll(new PointerEventData(system){position=point},hits);
            Assert.That(hits,Is.Not.Empty,"Nothing received the click on "+button.name+" at "+point);
            var target=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Assert.That(target,Is.EqualTo(button.gameObject),button.name+" blocked by "+hits[0].gameObject.name);
        }

        internal static IEnumerator Press(string name,bool submit=false,bool repeat=false)
        {
            yield return Until(()=>Find(name)!=null,"ready to press "+name);
            var button=Find(name);
            var system=EventSystem.current;
            Assert.That(system,Is.Not.Null);
            var savedCallback=button.onClick;
            if(submit)
            {
                button.Select();
                Assert.That(system.currentSelectedGameObject,Is.EqualTo(button.gameObject),name);
                Assert.That(ExecuteEvents.Execute(button.gameObject,new BaseEventData(system),ExecuteEvents.submitHandler),Is.True,name);
            }
            else
            {
                AssertHit(button);
                var pointer=new PointerEventData(system){button=PointerEventData.InputButton.Left};
                Assert.That(ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler),Is.True,name);
            }
            if(repeat)savedCallback.Invoke(); // A queued stale click must not commit the action twice.
            yield return null;
        }

        internal static IEnumerator Click(string name)
        {
            yield return Until(() => Find(name) != null,"enabled button " + name);
            var button=Find(name);
            if(name=="CampusWeekSchedule")
            {
                var hud=Map().hudView.prototypeHud;
                var card=hud.transform.Find("IdentityPanel") as RectTransform;
                Assert.That(card,Is.Not.Null);
                Assert.That(card.anchorMin,Is.EqualTo(new Vector2(0f,1f)));
                Assert.That(card.anchorMax,Is.EqualTo(new Vector2(0f,1f)));
                Assert.That(button.transform==card || button.transform.IsChildOf(card),Is.True,
                    "The date card must open the schedule; no second floating control.");
                Assert.That(Object.FindObjectsByType<Button>().Count(b=>b.name=="CampusWeekSchedule"),Is.EqualTo(1));
                StringAssert.Contains(CampusWeekV2.Weekday(Map().sessionState),hud.dateText.text);
                var state=Map().sessionState;
                bool compactMorning=CampusWeekV2.Moment(state)==TimePeriod.Morning
                    && !CampusWeekV2.IsExamDue(state) && !CampusWeekV2.IsComplete(state)
                    && (state.HasStoryFlag(CampusWeekIdentity.SchoolStart) || Map().gameObject.scene.name=="SchoolMapScene");
                StringAssert.Contains(compactMorning ? "课前" : CampusWeekV2.PhaseName(state),hud.dateText.text);
            }
            button.onClick.Invoke();
            yield return null;
        }
        internal static IEnumerator Interact(string id)
        {
            var target = Object.FindObjectsByType<MapInteractionTarget>().Single(t => t.interactionId == id || t.interactionPoint?.actionId == id);
            yield return Until(() => !GameplayInputGate.IsBlocked && Map()?.playerController?.interactionFlowController != null,"map ready: " + id);
            var player=Map().playerController;
            player.TeleportTo((Vector2)target.transform.position + Vector2.down*.4f);
            player.SetFacingDirection(Vector2.up);
            yield return null;
            Assert.That(target.CanSelect(player.transform.position,player.FacingDirection),Is.True,"unreachable target: " + id);
            Assert.That(player.interactionFlowController.TryBeginInteraction(target),Is.True,id);
            yield return null;
        }
        internal static IEnumerator Room(string destination)
        {
            if (Scene() == destination) yield break;
            var player = PlayerManager.Instance.CurrentPlayer;
            var door = Object.FindObjectsByType<RoomDoor>().Single(d => d.targetSceneName == destination);
            var target = door.GetComponent<MapInteractionTarget>();
            Assert.That(player.interactionFlowController.TryBeginInteraction(target),Is.True,"door to " + destination);
            yield return Until(() => Scene()==destination && Map()?.playerController == player &&
                !FadeController.Instance.canvasGroup.blocksRaycasts,"rebound door to " + destination);
            yield return null;
        }
        internal static IEnumerator Travel(string id,string destination)
        {
            if (Scene()==destination) yield break;
            var player=PlayerManager.Instance.CurrentPlayer;
            Map().ReturnToStageMap();
            yield return Until(() => Scene()=="StageHubMapScene" &&
                Object.FindAnyObjectByType<StageHubMapSceneController>()?.locationSceneRouter!=null,"world map");
            var route=Object.FindAnyObjectByType<StageHubMapSceneController>().locationSceneRouter.EnterLocationScene(id);
            Assert.That(route.success && route.didLoadUnityScene,Is.True,route.message);
            if (id=="location_school" && destination=="SchoolMapScene" && route.sceneName=="SchoolFrontGateRoom")
                yield return CrossSchoolGate();
            yield return Until(() => Scene()==destination && Map()?.playerController==player &&
                !FadeController.Instance.canvasGroup.blocksRaycasts,"routed " + id);
            yield return null;
        }
        internal static IEnumerator CrossSchoolGate()
        {
            yield return Until(() => Scene()=="SchoolFrontGateRoom" && Map()?.playerController!=null &&
                !FadeController.Instance.canvasGroup.blocksRaycasts && !GameplayInputGate.IsBlocked,"school gate arrival");
            string next = Object.FindObjectsByType<RoomDoor>().Single(d=>d.name=="gate_to_building").targetSceneName;
            yield return Interact("gate_to_building");
            yield return Until(() => Scene()==next && Map()?.playerController!=null &&
                !FadeController.Instance.canvasGroup.blocksRaycasts && !GameplayInputGate.IsBlocked,"entered school building");
            if (next!="SchoolMapScene")
            {
                yield return Interact("corridor_to_school");
                yield return Until(() => Scene()=="SchoolMapScene" && Map()?.playerController!=null &&
                    !FadeController.Instance.canvasGroup.blocksRaycasts && !GameplayInputGate.IsBlocked,"entered classroom");
            }
        }
        private static DialogueView Dialogue() => Object.FindObjectsByType<DialogueView>().FirstOrDefault(v =>
            v.panelRoot != null && v.panelRoot.activeInHierarchy);
        private static bool IsChoiceRow(Button b) => b != null && b.name.StartsWith("Choice",StringComparison.Ordinal) && int.TryParse(b.name.Substring(6),out _);
        private static bool ChoicesOpen() => MapEventChoiceView.Instance?.IsOpen == true;
        private static bool ChoiceMatches(Button b,string text) => b.isActiveAndEnabled && b.IsInteractable() &&
            b.GetComponentsInChildren<Text>().Any(t => t.text != null && t.text.Contains(text));

        // Only advance authored lines with no options. An unexpected branch blocks the test
        // rather than silently taking the first row.
        internal static IEnumerator ReadStory()
        {
            float quietSince=Time.realtimeSinceStartup;
            yield return Until(() => {
                var v = Dialogue();
                if (v != null)
                {
                    quietSince=Time.realtimeSinceStartup;
                    if (v.optionsRoot?.gameObject.activeInHierarchy == true &&
                        v.optionsRoot.GetComponentsInChildren<Button>().Any(b => b.IsInteractable()))
                        Assert.Fail("Unexpected required dialogue choice in " + Scene() + ": " + v.bodyText?.text + " | " + Options());
                    v.Advance();return false;
                }
                if (ChoicesOpen())
                {
                    // Social confirmation may show a one-row receipt, not another choice.
                    var view=MapEventChoiceView.Instance;
                    var receipt=view.GetComponentsInChildren<Button>().Where(b => IsChoiceRow(b) && b.IsInteractable()).ToArray();
                    if (receipt.Length==1 && ChoiceMatches(receipt[0],"收好"))
                    {
                        receipt[0].onClick.Invoke();
                        view.GetComponentsInChildren<Button>().Single(b=>b.name=="Confirm" && b.IsInteractable()).onClick.Invoke();
                    }
                    quietSince=Time.realtimeSinceStartup;
                    return false;
                }
                return !GameplayInputGate.IsBlocked && Time.realtimeSinceStartup-quietSince > .25f;
            },"finish authored lines");
        }
        internal static IEnumerator SelectStory(string text)
        {
            Button option=null;
            yield return Until(() => {
                if (ChoicesOpen())
                    option=MapEventChoiceView.Instance.GetComponentsInChildren<Button>().FirstOrDefault(b =>
                        IsChoiceRow(b) && ChoiceMatches(b,text));
                else
                {
                    var v=Dialogue();
                    if (v != null)
                    {
                        option=v.optionsRoot?.GetComponentsInChildren<Button>().FirstOrDefault(b=>ChoiceMatches(b,text));
                        if(option==null) v.Advance();
                    }
                }
                return option!=null;
            },"story choice: " + text);
            bool confirmation=ChoicesOpen();
            option.onClick.Invoke();
            if(confirmation)
            {
                var ok=MapEventChoiceView.Instance.GetComponentsInChildren<Button>().Single(b=>b.name=="Confirm");
                Assert.That(ok.IsInteractable(),Is.True,text);
                ok.onClick.Invoke();
            }
            yield return null;
        }
        private static IEnumerator Attend(GameSessionState s,int day)
        {
            yield return Click("CampusWeekSchedule");
            yield return SelectStory(day==1 ? "陪他走到讲桌" : day==2 ? "今天来" : "回到座位");
            yield return ReadStory();
            if (day==1) Assert.That(s.HasStoryFlag(CampusWeekSocial.Accompanied),Is.True);
            if (CampusWeekV2.Moment(s)==TimePeriod.Morning)
                yield return Advance(s,day,TimePeriod.Afternoon);
            At(s,day,TimePeriod.Afternoon);
        }
        internal static IEnumerator Advance(GameSessionState s,int nextDay,TimePeriod next)
        {
            yield return Click("CampusWeekSchedule");
            yield return SelectStory(next == TimePeriod.Afternoon ? "上课并到放学" :
                next == TimePeriod.Morning ? "睡觉，迎接明天" : "结束本时段");
            yield return Until(()=> CampusWeekV2.Day(s)==nextDay && CampusWeekV2.Moment(s)==next,
                "schedule to " + nextDay + " " + next);
            yield return ReadStory();
        }
        private static IEnumerator ChooseFinalJournal()
        {
            yield return Until(ChoicesOpen,"four journal intentions at home");
            var art=MapEventChoiceView.Instance.GetComponentsInChildren<CampusWeekSketchArt>().Single();
            Assert.That(art.Marks,Is.EqualTo(CampusWeekSketch.Part.Tree|CampusWeekSketch.Part.Frame));
            yield return Record("17-week-journal");
            yield return Record("17b-journal-settled",4.8f);
            var rows=MapEventChoiceView.Instance.GetComponentsInChildren<Button>().Where(b=>
                IsChoiceRow(b) && b.IsInteractable()).ToArray();
            Assert.That(rows.Length,Is.EqualTo(4),"Four different intentions must be available.");
            var first=rows.Single(b=>b.name=="Choice0");
            var label=first.transform.Find("Label")?.GetComponent<Text>()?.text;
            Assert.That(label,Is.Not.Null.And.Not.Empty);
            yield return SelectStory(label);
        }
        private static IEnumerator VerifySave(GameApplicationRuntime app,GameSessionState s,int score)
        {
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            // Checkpoint capture and disk write may start on different frames. Read only
            // the real V2 automatic slot, never forcing a save to make the test succeed.
            LoadOperationResult loaded=null;
            float end=Time.realtimeSinceStartup+15f;
            do
            {
                if (!app.SaveService.IsBusy)
                {
                    yield return app.SaveService.LoadAsync(new SaveSlotId(0),r=>loaded=r);
                    if (loaded?.Success==true && CampusWeekV2.IsComplete(loaded.State.Session)) break;
                }
                yield return new WaitForSecondsRealtime(.15f);
            } while(Time.realtimeSinceStartup<end);
            Assert.That(loaded?.Success,Is.True,loaded?.ErrorCode);
            var copy=loaded.State.Session;
            Assert.That(copy,Is.Not.SameAs(s));
            Assert.That(copy.runId,Is.EqualTo(s.runId));
            Assert.That(CampusWeekIdentity.NameOf(copy),Is.EqualTo(Name));
            Assert.That(copy.HasStoryFlag(DonePrologue) && copy.HasStoryFlag(CampusWeekSocial.Kept),Is.True);
            Assert.That(CampusWeekSketch.Result(copy),Is.EqualTo(CampusWeekSketch.Part.Chair));
            Assert.That(copy.HasStoryFlag(CampusWeekPractice.SolvedWithClip),Is.EqualTo(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip)));
            Assert.That(copy.HasStoryFlag(CampusWeekPractice.Passed),Is.True);
            Assert.That(CampusWeekV2.IsComplete(copy),Is.True,"Automatic slot is missing the completed journal.");
            Assert.That(CampusWeekV2.Intention(copy),Is.EqualTo(CampusWeekV2.Intentions[0]));
            Assert.That(CampusWeekV2.Day(copy),Is.EqualTo(5));
            Assert.That(CampusWeekV2.Moment(copy),Is.EqualTo(CampusWeekV2.Moment(s)));
            Assert.That(CampusWeekV2.QuizScore(copy),Is.EqualTo(score));
            StringAssert.Contains("周五考完先歇了会儿",CampusWeekJournal.OptionalMemories(copy));
            Assert.That(copy.playerState.money,Is.EqualTo(s.playerState.money));
            Assert.That(loaded.State.Record.scenePath,Is.EqualTo(SceneManager.GetActiveScene().path));
            CollectionAssert.AreEqual(s.deckState.masterDeck.Select(c=>c.cardId),copy.deckState.masterDeck.Select(c=>c.cardId));
            CollectionAssert.Contains(copy.deckState.masterDeck.Select(c=>c.cardId).ToArray(),"card_week_shared_sketch");
            CollectionAssert.AreEqual(CampusWeekDeck.LearningCards(s).Select(c=>c.cardId),CampusWeekDeck.LearningCards(copy).Select(c=>c.cardId));
        }
        private static string Options() => string.Join(" | ",Object.FindObjectsByType<Button>().Where(b=>
            b.isActiveAndEnabled && b.IsInteractable()).Select(b=>b.name+":"+string.Join("/",b.GetComponentsInChildren<Text>().Select(t=>t.text))).Take(35));
        internal static IEnumerator Until(Func<bool> predicate,string description)
        {
            float end=Time.realtimeSinceStartup+15f;
            do
            {
                if (predicate()) yield break;
                yield return new WaitForSecondsRealtime(.07f);
            } while(Time.realtimeSinceStartup<end);
            Assert.Fail("Timed out: " + description + " ["+ Scene()+"] "+Options());
        }
    }
}
