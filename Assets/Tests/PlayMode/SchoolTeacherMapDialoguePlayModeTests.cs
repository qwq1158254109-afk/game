using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class SchoolTeacherMapDialoguePlayModeTests
    {
        [UnityTest]
        public IEnumerator TeacherDeskKeepsOldStudyAndOffersOneOptionalConversationAfterQuiz()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("Batch mode isolates this route from player saves.");

            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            float deadline = Time.realtimeSinceStartup + 25f;
            while (UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady != true
                && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady, Is.True);
            app.Coordinator.BeginNewGame();
            yield return app.Coordinator.ConfirmAsync();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameApplicationRuntime.BedroomPath));
            yield return null;
            bool sawOpening = false;
            deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                foreach (var v in UnityEngine.Object.FindObjectsByType<DialogueView>()
                    .Where(v => v.panelRoot != null && v.panelRoot.activeInHierarchy))
                {
                    sawOpening |= v.bodyText.text.Contains("六和四");
                    v.Advance();
                }
                if (sawOpening && !GameplayInputGate.IsBlocked)
                    break;
                yield return new WaitForSecondsRealtime(0.16f);
            }
            Assert.That(sawOpening && !GameplayInputGate.IsBlocked, Is.True, "The actual introduction must close first.");

            // Follow the real hub route, which rebinds the surviving player after scene load.
            // Raw SceneManager loads bypass the router's rebind hook.
            var bedroom = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            Assert.That(bedroom, Is.Not.Null);
            var survivor = PlayerManager.Instance.CurrentPlayer;
            Assert.That(survivor, Is.Not.Null);
            bedroom.ReturnToStageMap();
            var hub = default(StageHubMapSceneController);
            deadline = Time.realtimeSinceStartup + 10f;
            while ((SceneManager.GetActiveScene().name != "StageHubMapScene"
                || (hub = UnityEngine.Object.FindAnyObjectByType<StageHubMapSceneController>()) == null
                || hub.locationSceneRouter == null) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(hub?.locationSceneRouter, Is.Not.Null, "The real stage map did not initialize.");
            var route = hub.locationSceneRouter.EnterLocationScene("location_school");
            Assert.That(route.success && route.didLoadUnityScene, Is.True, route.message);
            yield return CampusWeekV2EndToEndPlayModeTests.CrossSchoolGate();

            var school = default(FullscreenMapSceneController);
            deadline = Time.realtimeSinceStartup + 10f;
            while ((SceneManager.GetActiveScene().name != "SchoolMapScene"
                || (school = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>()) == null
                || school.playerController != survivor || GameplayInputGate.IsBlocked)
                && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(school, Is.Not.Null, "School route did not load its map controller.");
            Assert.That(school.playerController, Is.SameAs(survivor), "School must rebind the persistent player.");
            Assert.That(GameplayInputGate.IsBlocked, Is.False);
            var flow = survivor.interactionFlowController;
            Assert.That(flow, Is.Not.Null);
            Assert.That(flow.gameObject.scene, Is.EqualTo(SceneManager.GetActiveScene()));
            var state = school.sessionState;
            var target = UnityEngine.Object.FindObjectsByType<MapInteractionTarget>().Single(t => t.interactionId == "school_teacher_help");
            var desk = GameObject.Find("TeacherDesk");
            Assert.That(desk, Is.Not.Null, "The encounter must have an existing classroom landmark.");
            var visual = desk.transform.Find("Visual");
            Assert.That(visual, Is.Not.Null, "The desk sprite lives on the Visual child, not its collision root.");
            Assert.That(visual.TryGetComponent<SpriteRenderer>(out var renderer), Is.True);
            Assert.That(renderer.enabled && visual.gameObject.activeInHierarchy, Is.True);
            Assert.That(renderer.sprite, Is.Not.Null);
            StringAssert.StartsWith("School_TeacherDesk", renderer.sprite.name);

            // Follow the same facing/selection logic as the map player, from the real free
            // standing space below the existing desk rather than the collision root.
            var player = school.playerController;
            var approach = (Vector2)desk.transform.position + Vector2.down * 0.75f;
            Assert.That(player.bodyCollider, Is.Not.Null);
            var currentBounds = player.bodyCollider.bounds;
            Vector2 approachCenter = (Vector2)currentBounds.center + approach - (Vector2)player.transform.position;
            var obstructions = Physics2D.OverlapBoxAll(approachCenter, currentBounds.size, 0f)
                .Where(c => !c.isTrigger && c.attachedRigidbody != player.body).Select(c => c.name).ToArray();
            Assert.That(obstructions, Is.Empty, "The teaching desk approach must be walkable.");
            var interactor = player.facingInteractor;
            Assert.That(interactor, Is.Not.Null);
            CollectionAssert.Contains(interactor.targets, target, "The bound player must see this scene's target.");
            player.TeleportTo(approach);
            player.SetFacingDirection(Vector2.up);
            yield return null;
            var selected = interactor.RefreshCurrentTarget(player.transform.position);
            Assert.That(selected, Is.SameAs(target));
            flow.RefreshTarget(selected);
            StringAssert.Contains("张老师", flow.promptView.promptText.text);
            Assert.That(target.npc?.npcId, Is.EqualTo("npc_teacher_zhang"));
            Assert.That(target.fallbackActivity.activityId, Is.EqualTo("activity_school_teacher_help"));
            Assert.That(target.fallbackActivity.timeCost, Is.EqualTo(1));
            StringAssert.Contains("张老师", target.promptText);
            int stageActions = state.stageState.remainingTime, dailyActions = state.timeActionState.RemainingDailyActionPoints;
            int pressure = state.playerState.pressure;
            Assert.That(pressure, Is.GreaterThanOrEqualTo(2));

            Assert.That(flow.TryBeginInteraction(target), Is.True);
            var dialogue = flow.dialogueRunner.view;
            const string discussed = "school_teacher_quiz_discussed";
            Assert.That(FindChoice(dialogue, "聊聊那次小测（小测结束后开放）").interactable, Is.False);
            var help = FindChoice(dialogue, "正式答疑（消耗 1 次行动）");
            Assert.That(help.interactable, Is.True);
            help.onClick.Invoke();
            Assert.That(flow.CurrentState, Is.EqualTo(MapInteractionFlowState.Confirming), "The original paid activity must still ask for confirmation.");
            flow.CancelPending();
            yield return null;
            Assert.That(state.stageState.remainingTime, Is.EqualTo(stageActions));
            Assert.That(state.timeActionState.RemainingDailyActionPoints, Is.EqualTo(dailyActions));

            // The main-flow test separately exercises the quiz. Only supply its settled marker here,
            // to exercise the real map UI both before and after unlock without replaying combat.
            state.SetStoryFlag("primary_two_numbers_quiz_settled");
            Assert.That(flow.TryBeginInteraction(target), Is.True);
            var talk = FindChoice(dialogue, "聊聊那次小测（压力 −2）");
            Assert.That(talk.interactable, Is.True);
            talk.onClick.Invoke();
            Assert.That(state.playerState.pressure, Is.EqualTo(pressure - 2));
            Assert.That(state.HasStoryFlag(discussed), Is.True);

            bool sawReply = false;
            deadline = Time.realtimeSinceStartup + 5f;
            while (!dialogue.optionsRoot.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
            {
                dialogue.Advance();
                sawReply |= dialogue.bodyText.text.Contains("从你想讲的那句开始");
                yield return new WaitForSecondsRealtime(0.14f);
            }
            Assert.That(sawReply, Is.True);
            var alreadyDiscussed = FindChoice(dialogue, "聊聊那次小测（已经聊过）");
            Assert.That(alreadyDiscussed.interactable, Is.False);
            alreadyDiscussed.onClick.Invoke();
            Assert.That(state.playerState.pressure, Is.EqualTo(pressure - 2));
            Assert.That(state.stageState.remainingTime, Is.EqualTo(stageActions));
            Assert.That(state.timeActionState.RemainingDailyActionPoints, Is.EqualTo(dailyActions));
            FindChoice(dialogue, "先离开").onClick.Invoke();
            yield return null;
            Assert.That(GameplayInputGate.IsBlocked, Is.False);
        }

        private static Button FindChoice(DialogueView view, string label)
        {
            var matches = view.optionsRoot.GetComponentsInChildren<Button>()
                .Where(b => b.transform.Find("Text")?.GetComponent<Text>()?.text == label).ToArray();
            Assert.That(matches.Length, Is.EqualTo(1), "Expected visible option: " + label);
            return matches[0];
        }
    }
}
