using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class MapTaskJournalTests
    {
        private static readonly FieldInfo ConsumedFrame = typeof(GameplayInputGate)
            .GetField("consumeThroughFrame", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo Blockers = typeof(GameplayInputGate)
            .GetField("Blockers", BindingFlags.NonPublic | BindingFlags.Static);

        private GameObject root;
        private MapTaskBoardView journal;
        private int previousConsumedFrame;
        private HashSet<object> previousBlockers;

        [SetUp]
        public void SetUp()
        {
            // EditMode fixtures share the gate even when their scene objects have been destroyed.
            previousConsumedFrame = (int)ConsumedFrame.GetValue(null);
            ConsumedFrame.SetValue(null, -1);
            var blockers = (HashSet<object>)Blockers.GetValue(null);
            previousBlockers = new HashSet<object>(blockers);
            blockers.Clear();
            root = new GameObject("Map task journal test", typeof(RectTransform));
            journal = MapUiFactory.CreateTaskBoardView((RectTransform)root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            journal?.Hide();
            Object.DestroyImmediate(root);
            ConsumedFrame.SetValue(null, previousConsumedFrame);
            var blockers = (HashSet<object>)Blockers.GetValue(null);
            blockers.Clear();
            blockers.UnionWith(previousBlockers);
        }

        [Test]
        public void OpeningJournalOwnsInputUntilReturnToMap()
        {
            var hud = PrototypeMapHudView.Create((RectTransform)root.transform, null);
            journal.SetOpener(hud.taskButton);
            Assert.That(hud.taskButton.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            Assert.That(hud.transform.Find("MenuButton"), Is.Null);
            Assert.That(journal.panelRoot.activeSelf, Is.False, "The journal starts hidden.");
            Assert.That(GameplayInputGate.IsBlocked, Is.False);

            journal.Open();

            Assert.That(journal.panelRoot.activeSelf, Is.True);
            Assert.That(GameplayInputGate.IsBlocked, Is.True);

            journal.closeButton.onClick.Invoke();

            Assert.That(journal.panelRoot.activeSelf, Is.False);
            Assert.That(GameplayInputGate.IsBlocked, Is.False);
        }

        [Test]
        public void JournalDoesNotOpenWhenAnotherViewOwnsInput()
        {
            object otherView = new object();
            GameplayInputGate.Acquire(otherView);
            try
            {
                journal.Open();

                Assert.That(journal.panelRoot.activeSelf, Is.False);
            }
            finally
            {
                GameplayInputGate.Release(otherView);
            }
        }

        [Test]
        public void JournalControlsPassTheThemeAudit()
        {
            var summary = new UiThemeAuditSummary();

            UiThemeAuditUtility.AuditUiRoot(summary, journal.panelRoot, "Task journal");

            Assert.That(summary.Issues, Is.Empty);
        }

        [Test]
        public void TaskCardAndJournalUseTheSamePhaseAndChallengeProgress()
        {
            var stage = ScriptableObject.CreateInstance<StageData>();
            var quiz = ScriptableObject.CreateInstance<ChallengeData>();
            try
            {
                stage.stageId = MvpSampleDataFactory.PrimaryPaintingStageId;
                stage.displayName = "小学·绘画风波";
                stage.timeLimit = 8;
                stage.bossChallenge = quiz;
                quiz.displayName = "课堂小测";
                var session = new GameSessionState();
                session.stageState.currentStage = stage;
                session.stageState.remainingTime = 7;
                var hud = PrototypeMapHudView.Create((RectTransform)root.transform, null);
                hud.Refresh(session, "书房");
                journal.Configure(session, "书房", null);
                journal.Open();

                List<TaskBoardEntry> entries = TaskBoardService.Build(session, null);
                Assert.That(entries[0].Progress, Is.EqualTo(1));
                Assert.That(entries[0].MaxProgress, Is.EqualTo(8));
                Assert.That(hud.taskRemainingText.text, Is.EqualTo(journal.detailReasonText.text));

                session.stageState.remainingTime = 0;
                hud.Refresh(session, "书房");
                journal.Configure(session, "书房", null);
                entries = TaskBoardService.Build(session, null);
                Assert.That(entries[1].Status, Is.EqualTo(TaskBoardStatus.Locked));
                Assert.That(entries[1].ProgressText, Is.EqualTo("先完成当前剧情"));
                Assert.That(hud.taskRemainingText.text, Is.EqualTo(journal.detailReasonText.text));
            }
            finally
            {
                Object.DestroyImmediate(quiz);
                Object.DestroyImmediate(stage);
            }
        }
    }
}
