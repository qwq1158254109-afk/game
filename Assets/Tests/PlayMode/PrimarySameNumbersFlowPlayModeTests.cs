using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace StudentGrowth.Tests
{
    public sealed class PrimarySameNumbersFlowPlayModeTests
    {
        [UnityTest]
        public IEnumerator FreshPrimaryGameCanSkipBothPreparationsAndReturnFromQuiz()
        {
            // The batch runtime isolates all save slots from the player's own files.
            if (!Application.isBatchMode)
                Assert.Ignore("Run in batch mode so save slots are isolated.");

            Debug.Log("PrimarySameNumbers smoke: starting in isolated batch.");
            if (SceneManager.GetActiveScene().path != GameApplicationRuntime.MainMenuPath)
                yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            var deadline = Time.realtimeSinceStartup + 30f;
            while (UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady != true
                && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady, Is.True);

            app.Coordinator.BeginNewGame();
            yield return app.Coordinator.ConfirmAsync();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameApplicationRuntime.BedroomPath));

            var map = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            Assert.That(map, Is.Not.Null);
            var session = map.sessionState;
            Assert.That(session.HasStoryFlag("primary_story_two_numbers_v1"), Is.True);
            Assert.That(session.stageState.remainingTime, Is.EqualTo(4));
            Assert.That(session.deckState.masterDeck.Count(c => c.cardId == "card_study_after_class_review"), Is.Zero);
            var openingVisible = false;
            deadline = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var views = UnityEngine.Object.FindObjectsByType<DialogueView>();
                foreach (var view in views.Where(v => v.panelRoot != null && v.panelRoot.activeInHierarchy))
                {
                    openingVisible |= view.bodyText != null && view.bodyText.text.Contains("六和四");
                    view.Advance();
                }
                if (openingVisible && !GameplayInputGate.IsBlocked) break;
                yield return new WaitForSecondsRealtime(0.18f);
            }
            Assert.That(openingVisible, Is.True, "Expected to see the new same-numbers opening.");
            Assert.That(GameplayInputGate.IsBlocked, Is.False);

            var stage = UnityEngine.Object.FindObjectsByType<StageController>()
                .First(s => ReferenceEquals(s.sessionState, session));
            var ordinary = stage.GetAvailableActivities().First(a => a.activityId == "activity_focus_class");
            for (var i = 0; i < 4; i++)
            {
                stage.CompleteActivity(ordinary, null);
                Assert.That(StoryEventDirector.FindPending(session)?.eventId,
                    Is.Not.EqualTo("ev_p1_painting_incident"));
            }
            Assert.That(StageProgression.GetChallengeStatus(session), Is.EqualTo(StageChallengeStatus.Ready));

            var controller = map.challengeController;
            var context = BattleReturnContext.Capture();
            var flow = session.BattleFlow;
            var quiz = session.stageState.currentStage.bossChallenge;
            Assert.That(flow.Start(Guid.NewGuid().ToString("N"), quiz, null, stage, null, controller,
                context, 112u, out var error), Is.True, error);
            for (var i = 0; i < 3 && flow.Phase == BattleFlowPhase.Active; i++)
            {
                var hand = controller.SandboxEngine.Snapshot();
                controller.EndEngineTurn(new BattleRequest(hand.RuntimeSessionId, hand.BattleId, hand.Revision, Guid.NewGuid().ToString("N"), null));
                flow.ProcessResult();
                yield return null;
            }

            Assert.That(flow.Phase, Is.EqualTo(BattleFlowPhase.ResultOpen), flow.Failure);
            Assert.That(session.HasStoryFlag("primary_two_numbers_quiz_partial"), Is.True);
            Assert.That(session.stageState.currentStage.stageId, Is.EqualTo("stage_p2_primary_exam"));
            Assert.That(flow.TryReturn(), Is.True, flow.Failure);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(context.ScenePath));
            Assert.That(session.stageState.remainingTime, Is.EqualTo(5));
            const string retryEventId = "ev_p1_same_numbers_quiz_retry";
            Assert.That(StoryEventDirector.FindPending(session)?.eventId, Is.EqualTo(retryEventId));

            // Finish the real queued post-quiz dialogue before visiting the board. A free gate
            // straight after a scene load does not mean the next automatic event has run yet.
            var retrySeenFlag = StoryEventDirector.SeenFlag(retryEventId);
            deadline = Time.realtimeSinceStartup + 10f;
            while ((!session.HasStoryFlag(retrySeenFlag) || GameplayInputGate.IsBlocked)
                && Time.realtimeSinceStartup < deadline)
            {
                foreach (var view in UnityEngine.Object.FindObjectsByType<DialogueView>()
                    .Where(v => v.panelRoot != null && v.panelRoot.activeInHierarchy))
                    view.Advance();
                yield return new WaitForSecondsRealtime(0.16f);
            }
            Assert.That(session.HasStoryFlag(retrySeenFlag), Is.True, "Expected the actual pending quiz dialogue to run.");
            Assert.That(GameplayInputGate.IsBlocked, Is.False, "Post-quiz dialogue did not return control.");

            // Use the production school scene/interaction entry, not a detached DialogueData instance.
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity", LoadSceneMode.Single);
            yield return null;
            Assert.That(GameplayInputGate.IsBlocked, Is.False, "School was not ready before opening the blackboard.");

            var board = UnityEngine.Object.FindObjectsByType<MapInteractionTarget>()
                .Single(t => t.interactionId == "school_blackboard_study");
            Assert.That(board.fallbackActivity.activityId, Is.EqualTo("activity_school_class_study"));
            var mapFlow = UnityEngine.Object.FindAnyObjectByType<MapInteractionFlowController>();
            Assert.That(mapFlow, Is.Not.Null);
            var budget = session.stageState.remainingTime;
            var dailyActions = session.timeActionState.RemainingDailyActionPoints;
            Assert.That(mapFlow.TryBeginInteraction(board), Is.True);
            yield return null;
            var dialog = mapFlow.dialogueRunner.view;
            Assert.That(dialog, Is.Not.Null);
            Assert.That(dialog.optionsRoot.gameObject.activeInHierarchy, Is.True);

            // Exercise both visible branches through the same buttons the player presses.
            foreach (var answer in new[] {
                new { choice = "12 格", feedback = "已经涂掉的 7 格不算" },
                new { choice = "5 格", feedback = "刚好 5 格。要找的是没涂的" } })
            {
                ChooseBoardResponse(dialog, answer.choice);
                deadline = Time.realtimeSinceStartup + 5f;
                while (!dialog.bodyText.text.Contains(answer.feedback) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                StringAssert.Contains(answer.feedback, dialog.bodyText.text);
                Assert.That(session.stageState.remainingTime, Is.EqualTo(budget), "Reading the board spent a stage action.");
                Assert.That(session.timeActionState.RemainingDailyActionPoints, Is.EqualTo(dailyActions), "Reading the board spent a daily action.");

                // Advance closes the feedback (or first completes its typewriter), then restores the menu.
                deadline = Time.realtimeSinceStartup + 3f;
                while (!dialog.optionsRoot.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
                {
                    dialog.Advance();
                    yield return null;
                }
                Assert.That(dialog.optionsRoot.gameObject.activeInHierarchy, Is.True, "The answer must return to the board menu.");
            }
            ChooseBoardResponse(dialog, "离开");
            Assert.That(dialog.panelRoot.activeInHierarchy, Is.False, "Leaving must close the blackboard dialogue immediately.");
            Assert.That(GameplayInputGate.IsHeldByOthers(null), Is.False, "Leaving must release the dialogue's input ownership.");
            yield return null;
            Assert.That(GameplayInputGate.IsBlocked, Is.False, "Leaving the blackboard must return control to the player.");
        }

        private static void ChooseBoardResponse(DialogueView dialog, string prefix)
        {
            // Each button contains two Text components: a keycap number AND the option caption.
            var matches = dialog.optionsRoot.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Where(button => button.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Any(label => label.text.StartsWith(prefix, StringComparison.Ordinal))).ToArray();
            Assert.That(matches.Length, Is.EqualTo(1), "Expected exactly one visible board option: " + prefix);
            Assert.That(matches[0].interactable, Is.True, "Board option is disabled: " + prefix);
            matches[0].onClick.Invoke();
        }
    }
}
