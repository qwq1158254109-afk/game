using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed class PostQuizClassReviewMapTests
    {
        [UnityTest]
        public IEnumerator BlackboardStudyGrantsOnlyChosenCardAndCarriesItIntoNextExam()
        {
            if (!Application.isBatchMode) Assert.Ignore("Run with isolated batch saves only.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "main menu");
            app.Coordinator.BeginNewGame();
            yield return app.Coordinator.ConfirmAsync();
            yield return ReadThrough("六和四");
            var bedroom = Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var player = PlayerManager.Instance.CurrentPlayer;
            bedroom.ReturnToStageMap();
            yield return Until(() => SceneManager.GetActiveScene().name == "StageHubMapScene" &&
                Object.FindAnyObjectByType<StageHubMapSceneController>()?.locationSceneRouter != null, "stage hub");
            var route = Object.FindAnyObjectByType<StageHubMapSceneController>().locationSceneRouter.EnterLocationScene("location_school");
            Assert.That(route.success && route.didLoadUnityScene, Is.True, route.message);
            yield return CampusWeekV2EndToEndPlayModeTests.CrossSchoolGate();
            yield return Until(() => SceneManager.GetActiveScene().name == "SchoolMapScene" &&
                Object.FindAnyObjectByType<FullscreenMapSceneController>()?.playerController == player &&
                !GameplayInputGate.IsBlocked, "routed school player");
            var school = Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var state = school.sessionState;
            var stage = school.stageController;
            // Use one real game from the first quiz through the entrance exam.
            Assert.That(state.stageState.remainingTime, Is.EqualTo(4));
            var ordinary = stage.GetAvailableActivities().First(a => a.activityId == "activity_focus_class");
            for (int i=0; i<4; i++) stage.CompleteActivity(ordinary,null);
            var quiz = state.stageState.currentStage.bossChallenge;
            Assert.That(quiz.challengeId, Is.EqualTo("boss_p1_class_quiz"));
            var battle = state.BattleFlow;
            var controller = school.challengeController;
            Assert.That(battle.Start(Guid.NewGuid().ToString("N"), quiz, null, stage, null, controller,
                BattleReturnContext.Capture(), 112u, out var quizError), Is.True, quizError);
            yield return EndTurnsAndReturn(battle,controller,quiz.maxTurns);
            Assert.That(state.HasStoryFlag("primary_two_numbers_quiz_settled"), Is.True);
            Assert.That(state.HasStoryFlag("primary_two_numbers_quiz_partial"), Is.True);
            Assert.That(state.stageState.currentStage.stageId, Is.EqualTo("stage_p2_primary_exam"));
            Assert.That(state.stageState.remainingTime, Is.EqualTo(5));
            yield return ReadThrough("下次课堂学习");
            Assert.That(state.HasStoryFlag(StoryEventDirector.SeenFlag("ev_p1_same_numbers_quiz_retry")), Is.True);
            var board = Object.FindObjectsByType<MapInteractionTarget>().Single(t => t.interactionId == "school_blackboard_study");
            var flow = player.interactionFlowController;
            Assert.That(board.fallbackActivity.activityId, Is.EqualTo("activity_school_class_study"));
            int left = state.stageState.remainingTime, daily = state.timeActionState.RemainingDailyActionPoints;
            int cards = state.deckState.masterDeck.Count;
            Assert.That(flow.TryBeginInteraction(board), Is.True);
            yield return ChooseMenu(flow, "课堂学习（消耗 1 次行动）");
            Assert.That(flow.CurrentState, Is.EqualTo(MapInteractionFlowState.Confirming));
            yield return null; // skip the same-frame confirm guard
            flow.ConfirmPending();
            yield return Until(() => state.stageState.remainingTime == left - 1, "one completed classroom action");
            Assert.That(state.timeActionState.RemainingDailyActionPoints, Is.EqualTo(daily-1));
            if (flow.resultView?.panelRoot != null && flow.resultView.panelRoot.activeInHierarchy)
                flow.resultView.closeButton.onClick.Invoke();
            yield return Until(() => {
                var v = flow.dialogueRunner?.view;
                if (v == null || v.panelRoot == null || !v.panelRoot.activeInHierarchy) return false;
                if (FindButton(v, "对照解法") != null) return true;
                v.Advance(); return false;
            }, "review menu after classroom result");
            var view = flow.dialogueRunner.view;
            var locked = FindButton(view, "讲给同桌");
            Assert.That(locked.interactable, Is.False);
            locked.onClick.Invoke(); // disabled options also reject manual/stale callbacks
            Assert.That(state.deckState.masterDeck.Count, Is.EqualTo(cards));
            var pick = FindButton(view, "对照解法");
            Assert.That(FindButton(view, "自己重做").interactable, Is.True);
            Assert.That(FindButton(view, "收起卷子").interactable, Is.True);
            pick.onClick.Invoke();
            pick.onClick.Invoke(); // double tap before end-of-frame destruction
            Assert.That(state.deckState.masterDeck.Count, Is.EqualTo(cards+1));
            Assert.That(state.deckState.masterDeck.Last().cardId, Is.EqualTo("card_social_borrow_notes"));
            Assert.That(GameToastView.Instance.GetComponentsInChildren<Text>().Any(t => t.text.Contains("已加入牌组：《借阅笔记》")), Is.True);
            Assert.That(GameplayInputGate.IsHeldByOthers(null), Is.False, "Choice must release map input.");
            yield return null; // shield the dismissal frame against a repeated interaction
            Assert.That(GameplayInputGate.IsBlocked, Is.False);
            Assert.That(state.stageState.remainingTime, Is.EqualTo(left-1));
            var review = StoryEventDirector.FindById("ev_p2_same_numbers_review_plan");
            StoryEventDirector.RecordActivityCompletion(board.fallbackActivity.activityId, state);
            Assert.That(StoryEventDirector.CanTrigger(review, state), Is.False);

            var common = stage.GetAvailableActivities().First(a => a.activityId == "activity_focus_class");
            while (state.stageState.remainingTime > 0) stage.CompleteActivity(common, null);
            var boss = state.stageState.currentStage.bossChallenge;
            Assert.That(boss.challengeId, Is.EqualTo("boss_p2_primary_exam"));
            Assert.That(battle.Start(Guid.NewGuid().ToString("N"), boss, null, stage, null, controller,
                BattleReturnContext.Capture(), 123u, out var error), Is.True, error);
            Assert.That(controller.SandboxEngine.Snapshot().Definition.Deck.Count(c => c.Id == "card_social_borrow_notes"), Is.EqualTo(1));
            yield return EndTurnsAndReturn(battle,controller,boss.maxTurns);
        }

        private static IEnumerator EndTurnsAndReturn(BattleSessionFlow battle, ChallengeController controller, int maxTurns)
        {
            for (int turn=0; turn<maxTurns+1 && battle.Phase == BattleFlowPhase.Active; turn++)
            {
                var snapshot=controller.SandboxEngine.Snapshot();
                var result=controller.EndEngineTurn(new BattleRequest(snapshot.RuntimeSessionId, snapshot.BattleId,
                    snapshot.Revision, Guid.NewGuid().ToString("N")));
                Assert.That(result.Accepted, Is.True);
                battle.ProcessResult();
                yield return null;
            }
            Assert.That(battle.Phase, Is.EqualTo(BattleFlowPhase.ResultOpen), battle.Failure);
            Assert.That(battle.TryReturn(), Is.True, battle.Failure);
        }

        private static Button FindButton(DialogueView v, string prefix) =>
            v.optionsRoot == null ? null : v.optionsRoot.GetComponentsInChildren<Button>()
                .FirstOrDefault(b => b.transform.Find("Text")?.GetComponent<Text>()?.text.StartsWith(prefix) == true);

        private static IEnumerator ChooseMenu(MapInteractionFlowController flow, string label)
        {
            yield return Until(() => {
                var v = flow.dialogueRunner?.view;
                if (v == null) return false;
                var button = FindButton(v, label);
                if (button == null) { v.Advance(); return false; }
                Assert.That(button.interactable, Is.True);
                button.onClick.Invoke(); return true;
            }, label);
        }

        private static IEnumerator ReadThrough(string text)
        {
            bool seen = false;
            yield return Until(() => {
                foreach (var v in Object.FindObjectsByType<DialogueView>().Where(v =>
                    v.panelRoot != null && v.panelRoot.activeInHierarchy))
                {
                    seen |= v.bodyText?.text.Contains(text) == true;
                    v.Advance();
                }
                return seen && !GameplayInputGate.IsBlocked;
            }, text);
        }

        private static IEnumerator Until(Func<bool> predicate, string description)
        {
            float deadline = Time.realtimeSinceStartup + 22f;
            do
            {
                if (predicate()) yield break;
                yield return new WaitForSecondsRealtime(0.15f);
            } while (Time.realtimeSinceStartup < deadline);
            Assert.Fail("Timed out: " + description);
        }
    }
}
