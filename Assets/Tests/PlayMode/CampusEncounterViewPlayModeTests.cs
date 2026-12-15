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

namespace StudentGrowth.Tests
{
    // Play in the real classroom and real isolated session. These UI checks don't claim
    // to exercise earning Compare, entering from the story or saving a result.
    public sealed class CampusEncounterViewPlayModeTests
    {
        string owned;
        Button opener;
        static CampusEncounterView View => Object.FindAnyObjectByType<CampusEncounterView>();
        static Button FindButton(string name) => View.GetComponentsInChildren<Button>().Single(b => b.name == "Encounter_" + name);
        static string Caption(string name) => View.GetComponentsInChildren<Text>().Single(t => t.name == "Encounter_" + name).text;
        static void Back() => GameApplicationRuntime.Instance.TogglePause();
        static void Focused(Button b) => Assert.AreSame(b.gameObject, EventSystem.current.currentSelectedGameObject);

        [UnityTest]
        public IEnumerator ClassroomCardsAndModalOwnership()
        {
            if (!Application.isBatchMode) Assert.Ignore("Requires isolated batch-mode saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "menu");
            bool titleHasOtherOwner = GameplayInputGate.IsHeldByOthers(app);
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(x => x.name == "CampusWeekPlayerName").text = "林知夏";
            yield return Click("CampusWeekStart");
            yield return Until(() => SceneManager.GetActiveScene().name == "HomeBedroomScene" && Map()?.sessionState != null &&
                app.Lifetime.IsActive && !app.Backend.IsBusy && app.Lifetime.RunId==Map().sessionState.runId &&
                app.Coordinator.State==PauseMenuState.Gameplay, "session bound");
            owned = app.Lifetime.RuntimeSessionId;
            yield return ReadStory();
            yield return Room("HomeLivingRoomScene");
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room("HomeBedroomScene");
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Travel("location_school", "SchoolMapScene");
            yield return Until(() => !GameplayInputGate.IsBlocked && !SceneTransitionManager.HasActiveTransition, "free classroom");

            var host = (RectTransform)MapEventChoiceView.Ensure().transform;
            opener = PrototypeUiKit.NewRect(host, "EncounterTestOpener").gameObject.AddComponent<Button>();
            opener.Select();
            var old = CampusJournalModal.Build(PrototypeUiKit.NewRect(host, "LegacyModal"), "Old", new Vector2(96, 96));
            Assert.True(old.TryOpen(null,opener));
            Back();
            Assert.False(old.IsOpen, "An unregistered old modal still closes normally.");
            Object.Destroy(old.gameObject);
            yield return null;
            Assert.False(GameplayInputGate.IsBlocked);

            var mapUi = Object.FindAnyObjectByType<FullscreenMapSceneController>();
            Assert.NotNull(mapUi);
            Assert.NotNull(mapUi.hudView);
            Assert.NotNull(mapUi.promptView);
            var layers = new Component[]{ mapUi.hudView, mapUi.promptView, mapUi.locationToastView, mapUi.timeActionHudView }
                .Where(x => x != null && x.GetComponent<Canvas>() == null).ToArray();
            Assert.GreaterOrEqual(layers.Length, 2);
            var beforeGroups = layers.Select(x => x.GetComponents<CanvasGroup>()).ToArray();
            Assert.True(beforeGroups.Any(g => g.Length==0), "Need a layer with no authored group.");
            Assert.NotNull(mapUi.promptView.GetComponent<CanvasGroup>(), "Use the real authored prompt group.");
            var authored = beforeGroups.SelectMany(g=>g).ToArray();
            var alpha = authored.Select(g=>g.alpha).ToArray();
            var blocks = authored.Select(g=>g.blocksRaycasts).ToArray();
            var canInteract = authored.Select(g=>g.interactable).ToArray();
            void SnapshotGroups()
            {
                for(int i=0; i<authored.Length; ++i)
                {
                    alpha[i]=authored[i].alpha;
                    blocks[i]=authored[i].blocksRaycasts;
                    canInteract[i]=authored[i].interactable;
                }
            }
            void VerifyRestored()
            {
                for(int i=0; i<authored.Length; ++i)
                {
                    Assert.NotNull(authored[i]);
                    Assert.AreEqual(alpha[i],authored[i].alpha,authored[i].name);
                    Assert.AreEqual(blocks[i],authored[i].blocksRaycasts,authored[i].name);
                    Assert.AreEqual(canInteract[i],authored[i].interactable,authored[i].name);
                }
            }
            void CheckMapLayers(bool covered)
            {
                for (int i=0; i<layers.Length; i++)
                {
                    var groups = layers[i].GetComponents<CanvasGroup>();
                    var previous = beforeGroups[i];
                    CollectionAssert.AreEqual(previous,groups.Take(previous.Length).ToArray(),layers[i].name);
                    Assert.AreEqual(previous.Length + (covered && previous.Length==0 ? 1 : 0),groups.Length,layers[i].name);
                    if (covered) Assert.AreEqual(0f,groups[groups.Length-1].alpha,layers[i].name);
                }
            }
            int completions = 0;
            CampusEncounterState last = null;
            void Receive(CampusEncounterState s) { VerifyRestored(); completions++; last = s; }
            CampusEncounter New(CampusEncounterKind kind, bool compare = true) =>
                CampusEncounter.Create(kind,compare,Map().sessionState.playerState,owned,System.Guid.NewGuid().ToString("N"),31u);
            var peer = New(CampusEncounterKind.Peer);
            var before = peer.Snapshot();
            Assert.True(CampusEncounterView.TryOpen(peer, Receive, opener));
            Assert.False(CampusEncounterView.TryOpen(New(CampusEncounterKind.Quiz), Receive, opener));
            yield return null;
            CheckMapLayers(true);
            Check(before);
            yield return Record("encounter-01-peer");
            var compare = FindButton("Card_campus_compare");
            FindButton("Card_campus_look").Select();
            Assert.True(ExecuteEvents.Execute(compare.gameObject,new PointerEventData(EventSystem.current),
                ExecuteEvents.pointerEnterHandler));
            Focused(compare);
            StringAssert.Contains(before.Hand.Single(c=>c.Id=="campus_compare").Hint, Caption("Preview"));
            Back();
            Back(); // same-frame duplicate is not a second decision
            Assert.True(GameplayInputGate.IsBlocked);
            Assert.AreEqual(before.Revision,peer.Snapshot().Revision);
            Assert.AreEqual(0,completions);
            Focused(FindButton("Stay"));
            CheckMapLayers(true);
            yield return Record("encounter-02-confirm");
            yield return null;
            Back();
            yield return null;
            Focused(compare);
            CheckMapLayers(true);
            Assert.AreEqual(before.Revision,peer.Snapshot().Revision);
            var stale = compare.onClick;
            yield return Press("Encounter_Card_campus_compare",true,true);
            var after = peer.Snapshot();
            Assert.AreEqual(before.Revision+1,after.Revision);
            Assert.True(after.HasEvidence);
            Assert.AreEqual(after.Feedback,Caption("Feedback"));
            stale.Invoke();
            Assert.AreEqual(after.Revision,peer.Snapshot().Revision, "An old button cannot play a different card.");
            Check(after);
            yield return Record("encounter-03-peer-evidence");
            yield return Press("Encounter_Exit");
            yield return Press("Encounter_Stay",true);
            yield return Press("Encounter_Exit",true);
            yield return Press("Encounter_Withdraw",false,true);
            Assert.AreEqual(CampusEncounterOutcome.Withdrew,peer.Snapshot().Outcome);
            Assert.AreEqual(0,completions);
            yield return Press("Encounter_Return",true,true);
            Assert.AreEqual(1,completions);
            Assert.AreEqual(CampusEncounterOutcome.Withdrew,last.Outcome);
            Assert.False(GameplayInputGate.IsBlocked);
            Focused(opener);

            CheckMapLayers(false);
            var quiz = New(CampusEncounterKind.Quiz, false);
            SnapshotGroups();
            Assert.True(CampusEncounterView.TryOpen(quiz, Receive, opener));
            yield return null;
            CheckMapLayers(true);
            Check(quiz.Snapshot());
            Assert.False(View.GetComponentsInChildren<Button>().Any(b=>b.name=="Encounter_Card_campus_compare"));
            yield return Record("encounter-04-quiz");
            int revision=quiz.Snapshot().Revision;
            yield return Press("Encounter_End",false,true);
            Assert.AreEqual(revision+1,quiz.Snapshot().Revision);
            if (!quiz.Snapshot().Finished)
            {
                var followup = new PointerEventData(EventSystem.current)
                    {button=PointerEventData.InputButton.Left, clickCount=2};
                Assert.True(ExecuteEvents.Execute(FindButton("End").gameObject,followup,ExecuteEvents.pointerClickHandler));
                Assert.AreEqual(revision+1,quiz.Snapshot().Revision,"A double click must not skip the next turn.");
                Check(quiz.Snapshot());
                yield return Record("encounter-05-quiz-turn");
                yield return Press("Encounter_End",true,true);
            }
            Assert.True(quiz.Snapshot().Finished);
            Assert.AreEqual(1,completions);
            yield return Record("encounter-06-receipt");
            yield return Press("Encounter_Return",false,true);
            Assert.AreEqual(2,completions);
            Assert.AreEqual(quiz.Snapshot().BattleId,last.BattleId);
            Focused(opener);

            CheckMapLayers(false);
            var abandoned = New(CampusEncounterKind.Peer);
            SnapshotGroups();
            Assert.True(CampusEncounterView.TryOpen(abandoned,Receive,opener));
            yield return null;
            Back();
            var staleLeave = FindButton("Withdraw").onClick;
            Object.Destroy(View.gameObject);
            yield return null;
            staleLeave.Invoke();
            VerifyRestored();
            CheckMapLayers(false);
            Assert.False(GameplayInputGate.IsBlocked);
            Focused(opener);
            Assert.False(abandoned.Snapshot().Finished);
            Assert.AreEqual(2,completions);
            Assert.IsNull(View);
            Assert.False(CampusEncounterView.TryOpen(CampusEncounter.Create(CampusEncounterKind.Peer,false,
                Map().sessionState.playerState,"expired-session","expired-battle",3u), Receive, opener));

            // Fault injection, NOT the player route: an unacknowledged but settleable
            // receipt must not claim a new scene's input or deliver the old result.
            var interrupted = New(CampusEncounterKind.Peer,false);
            int lateReports = 0;
            Assert.True(CampusEncounterView.TryOpen(interrupted, _=>lateReports++,opener));
            yield return null;
            yield return Press("Encounter_Card_campus_second");
            yield return Press("Encounter_End");
            Assert.True(interrupted.Snapshot().CanSettle);
            var oldReturn = FindButton("Return").onClick;
            var oldView = View;
            Assert.True(GameplayInputGate.IsBlocked);
            yield return Until(()=>!app.SaveService.IsBusy,"before forced unload");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath,LoadSceneMode.Single);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"after forced unload");
            yield return null;
            Assert.True(oldView==null,"The map-owned encounter must be destroyed with its scene.");
            Assert.IsNull(View);
            Assert.False(CampusJournalModal.TryCloseActive(),"No stale modal after unload.");
            Assert.AreEqual(titleHasOtherOwner,GameplayInputGate.IsHeldByOthers(app),"Map input leaked into title.");
            var titleFocus=EventSystem.current.currentSelectedGameObject;
            oldReturn.Invoke();
            Assert.AreEqual(0,lateReports);
            Assert.AreEqual(2,completions);
            Assert.AreSame(titleFocus,EventSystem.current.currentSelectedGameObject,"Stale result must not steal focus.");
        }

        static void Check(CampusEncounterState s)
        {
            Canvas.ForceUpdateCanvases();
            Assert.True(GameplayInputGate.IsBlocked);
            Assert.AreEqual(s.Title,Caption("Title"));
            Assert.AreEqual(s.Intent,Caption("Intent"));
            Assert.AreEqual(s.FirstGoal,Caption("First"));
            Assert.AreEqual(s.SecondGoal,Caption("Second"));
            StringAssert.Contains(s.Energy.ToString(),Caption("Energy"));
            foreach (var c in s.Hand)
            {
                var b=FindButton("Card_"+c.Id);
                AssertHit(b);
                Assert.That(b.GetComponentsInChildren<Text>().Any(t=>t.text==c.Cost.ToString()));
            }
            AssertHit(FindButton("End"));
            AssertHit(FindButton("Exit"));
            foreach(var t in View.GetComponentsInChildren<Text>())
                Assert.LessOrEqual(t.preferredHeight,t.rectTransform.rect.height+2f,t.name+": "+t.text);
        }

        [UnityTearDown]
        public IEnumerator Release()
        {
            if (View != null) Object.Destroy(View.gameObject);
            if (opener != null) Object.Destroy(opener.gameObject);
            yield return null;
            if (owned == null) yield break;
            var app=GameApplicationRuntime.Instance;
            if (!app.Lifetime.Matches(owned)) yield break;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>!app.SaveService.IsBusy,"settled writes");
            var result=app.EndSession(owned);
            Assert.True(result.Success,result.ErrorCode);
            owned=null;
        }
    }
}
#endif
