using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class PrimaryQuizPreparationFlowPlayModeTests
    {
        [UnityTest]
        public IEnumerator UsingTheRealDeskAddsOneOpeningCardToTheQuizButNotToTheDeck()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("Batch mode isolates this route from player saves.");
            if (SceneManager.GetActiveScene().path != GameApplicationRuntime.MainMenuPath)
                yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            float deadline = Time.realtimeSinceStartup + 25f;
            while (UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady != true
                && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady, Is.True);
            app.Coordinator.BeginNewGame();
            yield return app.Coordinator.ConfirmAsync();
            yield return FinishDialogue("六和四");

            var persistentPlayer = PlayerManager.Instance.CurrentPlayer;
            Assert.That(persistentPlayer != null, Is.True);
            yield return EnterRoom("HomeLivingRoomScene", persistentPlayer);
            yield return EnterRoom("HomeStudyRoomScene", persistentPlayer);
            var map = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var interaction = UnityEngine.Object.FindAnyObjectByType<MapInteractionFlowController>();
            var desk = UnityEngine.Object.FindObjectsByType<MapInteractionTarget>()
                .Single(t => t.interactionId == "activity_home_desk_plan");
            Assert.That(map, Is.Not.Null);
            Assert.That(interaction, Is.Not.Null);
            var state = map.sessionState;
            var sessionBattle = state.BattleFlow;
            var controller = map.challengeController;
            var stageController = map.stageController;
            var deckCount = state.deckState.masterDeck.Count;
            Assert.That(state.stageState.remainingTime, Is.EqualTo(4));
            Assert.That(map.timeActionController.PreviewAction(1).canConsume, Is.True);
            Assert.That(state, Is.SameAs(GameBootstrapper.SharedSession));
            map.playerController.TeleportTo((Vector2)desk.transform.position + Vector2.down * 0.55f);
            map.playerController.SetFacingDirection(Vector2.up);
            yield return null;
            Assert.That(desk.CanSelect(map.playerController.transform.position, map.playerController.FacingDirection), Is.True);
            Assert.That(interaction.TryBeginInteraction(desk), Is.True);
            Assert.That(interaction.CurrentState, Is.EqualTo(MapInteractionFlowState.Confirming));
            var deskButton = interaction.confirmView.panelRoot.GetComponentsInChildren<Button>()
                .Single(b => b.name == "DeskBattle");
            Assert.That(deskButton.IsInteractable(), Is.True);
            deskButton.onClick.Invoke();
            var entryPrompt = interaction.promptView?.promptText?.text;
            yield return null;
            Assert.That(sessionBattle.Phase, Is.EqualTo(BattleFlowPhase.Active),
                "Desk click prompt: " + entryPrompt + " | Flow: " + sessionBattle.Failure);
            Assert.That(state.stageState.remainingTime, Is.EqualTo(3));
            yield return SettleWithoutCards(sessionBattle, controller);
            Assert.That(state.HasStoryFlag("primary_two_numbers_desk_tried"), Is.True);
            Assert.That(state.deckState.masterDeck.Count, Is.EqualTo(deckCount));
            Assert.That(sessionBattle.TryReturn(), Is.True, sessionBattle.Failure);
            yield return FinishDialogue("小测起手多抽 1 张牌");

            var commonActivity = stageController.GetAvailableActivities().First(a => a.activityId == "activity_focus_class");
            for (int i = 0; i < 3; i++) stageController.CompleteActivity(commonActivity, null);
            Assert.That(StageProgression.GetChallengeStatus(state), Is.EqualTo(StageChallengeStatus.Ready));
            var quiz = state.stageState.currentStage.bossChallenge;
            Assert.That(sessionBattle.Start(Guid.NewGuid().ToString("N"), quiz, null, stageController, null, controller,
                BattleReturnContext.Capture(), 112u, out var error), Is.True, error);
            var opening = controller.SandboxEngine.Snapshot();
            Assert.That(opening.InPile(BattlePile.Hand).Count, Is.EqualTo(quiz.startingHandSize + 1));
            Assert.That(opening.Energy, Is.EqualTo(quiz.startingEnergy));
            Assert.That(opening.Events.Single(e => e.Kind == "Draw" && e.Source == "primary_quiz_desk_preparation").After, Is.EqualTo(1));

            yield return SettleWithoutCards(sessionBattle, controller);
            CollectionAssert.Contains(sessionBattle.Result.Plan.Rewards, "书桌自习：本场起手多抽 1 张牌");
            Assert.That(state.HasStoryFlag("primary_two_numbers_quiz_settled"), Is.True);
            Assert.That(state.stageState.currentStage.stageId, Is.EqualTo("stage_p2_primary_exam"));
            Assert.That(state.deckState.masterDeck.Count, Is.EqualTo(deckCount));
            Assert.That(sessionBattle.TryReturn(), Is.True, sessionBattle.Failure);
        }

        private static IEnumerator EnterRoom(string destination, RpgPlayerController player)
        {
            var door = UnityEngine.Object.FindObjectsByType<RoomDoor>()
                .Single(d => d.targetSceneName == destination);
            var target = door.GetComponent<MapInteractionTarget>();
            var interaction = UnityEngine.Object.FindAnyObjectByType<MapInteractionFlowController>();
            Assert.That(interaction.TryBeginInteraction(target), Is.True, "Door to " + destination);
            string path = "Assets/Scenes/StudentGrowth/Maps/" + destination + ".unity";
            float deadline = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var map = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
                if (SceneManager.GetActiveScene().path == path && map != null && map.playerController != null
                    && map.playerController == player && !FadeController.Instance.canvasGroup.blocksRaycasts)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("Door to " + destination + " did not rebind the scene to the surviving player.");
        }

        private static IEnumerator SettleWithoutCards(BattleSessionFlow battle, ChallengeController controller)
        {
            for (int i = 0; i < 5 && battle.Phase == BattleFlowPhase.Active; i++)
            {
                var state = controller.SandboxEngine.Snapshot();
                var receipt = controller.EndEngineTurn(new BattleRequest(state.RuntimeSessionId, state.BattleId,
                    state.Revision, Guid.NewGuid().ToString("N")));
                Assert.That(receipt.Accepted, Is.True, receipt.Failure.ToString());
                battle.ProcessResult();
                yield return null;
            }
            Assert.That(battle.Phase, Is.EqualTo(BattleFlowPhase.ResultOpen), battle.Failure);
        }

        private static IEnumerator FinishDialogue(string text)
        {
            bool saw = false;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                foreach (var view in UnityEngine.Object.FindObjectsByType<DialogueView>()
                    .Where(v => v.panelRoot != null && v.panelRoot.activeInHierarchy))
                {
                    saw |= view.bodyText != null && view.bodyText.text.Contains(text);
                    view.Advance();
                }
                if (saw && !GameplayInputGate.IsBlocked) break;
                yield return new WaitForSecondsRealtime(0.15f);
            }
            Assert.That(saw, Is.True, "Expected dialogue: " + text);
            Assert.That(GameplayInputGate.IsBlocked, Is.False);
        }
    }
}