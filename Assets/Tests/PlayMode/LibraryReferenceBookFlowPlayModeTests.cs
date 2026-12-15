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
    public sealed class LibraryReferenceBookFlowPlayModeTests
    {
        private static Button FindChoice(DialogueView view, string text)
        {
            return view.optionsRoot.GetComponentsInChildren<Button>()
                .Single(b => b.transform.Find("Text")?.GetComponent<Text>()?.text == text);
        }

        [UnityTest]
        public IEnumerator LibrarianPurchaseUsesRealMenuAndRejectsBothInvalidClicks()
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
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameApplicationRuntime.BedroomPath));
            // Finish the bedroom introduction through its own dialogue view before changing scenes.
            bool sawOpening = false;
            deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                foreach (var v in UnityEngine.Object.FindObjectsByType<DialogueView>()
                    .Where(v => v.panelRoot != null && v.panelRoot.activeInHierarchy))
                {
                    sawOpening |= v.bodyText != null && v.bodyText.text.Contains("六和四");
                    v.Advance();
                }
                if (sawOpening && !GameplayInputGate.IsBlocked) break;
                yield return new WaitForSecondsRealtime(0.16f);
            }
            Assert.That(sawOpening, Is.True);
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/StudentGrowth/Maps/LibraryMapScene.unity", LoadSceneMode.Single);
            yield return null;
            var flow = UnityEngine.Object.FindAnyObjectByType<MapInteractionFlowController>();
            var target = UnityEngine.Object.FindObjectsByType<MapInteractionTarget>()
                .Single(t => t.interactionId == "library_librarian");
            var state = UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>().sessionState;
            const string flag = "library_reference_book_purchased";
            const string card = "card_study_topic_summary";
            var before = state.deckState.masterDeck.Count(c => c.cardId == card);
            Assert.That(state.HasStoryFlag(flag), Is.False);
            state.playerState.money = 14;
            Assert.That(flow.TryBeginInteraction(target), Is.True);
            yield return null;
            var view = flow.dialogueRunner.view;
            var unavailable = FindChoice(view, "买旧参考书（需要 15 金钱，余额不足）");
            Assert.That(unavailable.interactable, Is.False);
            unavailable.onClick.Invoke(); // simulates a stale/programmatic click as well as checking the disabled UI
            Assert.That(state.playerState.money, Is.EqualTo(14));
            Assert.That(state.HasStoryFlag(flag), Is.False);
            Assert.That(state.deckState.masterDeck.Count(c => c.cardId == card), Is.EqualTo(before));
            FindChoice(view, "告辞").onClick.Invoke();
            yield return null;

            state.playerState.money = 30; // enough to buy twice if the one-purchase guard were missing
            Assert.That(flow.TryBeginInteraction(target), Is.True);
            yield return null;
            var buy = FindChoice(view, "买旧参考书（15 金钱，获得卡牌《专题总结》）");
            Assert.That(buy.interactable, Is.True);
            buy.onClick.Invoke();
            yield return null;
            Assert.That(state.playerState.money, Is.EqualTo(15));
            Assert.That(state.deckState.masterDeck.Count(c => c.cardId == card), Is.EqualTo(before + 1));
            Assert.That(state.HasStoryFlag(flag), Is.True);

            bool sawCardReceipt = false;
            deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && !view.optionsRoot.gameObject.activeInHierarchy)
            {
                view.Advance();
                sawCardReceipt |= view.bodyText.text.Contains("《专题总结》已加入牌组");
                yield return new WaitForSecondsRealtime(0.12f);
            }
            Assert.That(sawCardReceipt, Is.True);
            var sold = FindChoice(view, "旧参考书（已购买）");
            Assert.That(sold.interactable, Is.False);
            sold.onClick.Invoke();
            Assert.That(state.playerState.money, Is.EqualTo(15));
            Assert.That(state.deckState.masterDeck.Count(c => c.cardId == card), Is.EqualTo(before + 1));
            FindChoice(view, "告辞").onClick.Invoke();
            yield return null;
        }
    }
}