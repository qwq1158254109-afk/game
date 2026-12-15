using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekMondayLessonPlayModeTests
    {
        private const string Bedroom = "HomeBedroomScene", Living = "HomeLivingRoomScene", School = "SchoolMapScene";
        private string ownedRuntime;

        [UnityTest]
        public IEnumerator FirstClassDirectAnswerPreservesTheAfternoon() => RunFirstClass(false);

        [UnityTest]
        public IEnumerator SkipClassDrillAndTrySteadyApproachBeforeLeavingSchool() => RunFirstClass(true);

        private IEnumerator RunFirstClass(bool defer)
        {
            if (!Application.isBatchMode) Assert.Ignore("This route requires isolated batch-mode save slots.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            if (!defer) Assert.That(app.CampusAutoUnavailable, Is.False, "Run this fixture in a fresh batch process so the direct route owns the automatic slot.");
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "main menu");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = "王圆";
            yield return Click("CampusWeekStart");
            yield return Until(() => SceneManager.GetActiveScene().name == Bedroom && Map()?.sessionState != null, "new campus run");
            var state = Map().sessionState;
            ownedRuntime = app.Lifetime.RuntimeSessionId;
            Assert.That(app.UsesCampusSlots, Is.True);
            yield return ReadStory();
            yield return Room(Living);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("把长短先分开");
            yield return ReadStory();
            yield return Room(Bedroom);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Until(() => state.HasStoryFlag(CampusWeekIdentity.PrologueComplete), "school-day start");
            yield return Travel("location_school", School);

            yield return Click("CampusWeekSchedule");
            yield return SelectStory("指给他看");
            yield return ReadStory();
            Assert.That(CampusWeekV2.Day(state), Is.EqualTo(1));
            Assert.That(CampusWeekV2.Moment(state), Is.EqualTo(TimePeriod.Morning));

            int energy = state.playerState.energy, budget = CampusWeekV2.FreeLeft(state);
            int pressure = state.playerState.pressure;
            yield return Click("CampusWeekSchedule");
            Assert.That(HasChoice("上课并到放学"), Is.True, "The normal route remains available without the drill.");
            Assert.That(HasChoice("上课并试一道题"), Is.True);
            if (defer)
            {
                yield return SelectStory("上课并到放学");
                yield return ReadStory();
                Assert.That(state.BattleFlow.Phase, Is.EqualTo(BattleFlowPhase.Idle), "Skipping may not open the battle.");
                Assert.That(CampusWeekV2.FreeLeft(state), Is.EqualTo(budget));
                yield return Click("CampusWeekSchedule");
                yield return SelectStory("放学前补试一道题");
            }
            else yield return SelectStory("上课并试一道题");
            yield return Until(() => state.BattleFlow.Phase == BattleFlowPhase.Active, "real Monday warmup");
            Assert.That(CampusWeekV2.Moment(state), Is.EqualTo(TimePeriod.Afternoon));
            Assert.That(CampusWeekV2.FreeLeft(state), Is.EqualTo(budget));
            Assert.That(state.playerState.energy, Is.EqualTo(energy - 8), "Only the fixed class charges energy.");
            var engine = Map().challengeController.SandboxEngine;
            var opening = engine.Snapshot();
            Assert.That(opening.Definition.Id, Is.EqualTo(CampusWeekMondayLesson.Id));
            Assert.That(opening.Definition.MaxTurns, Is.LessThanOrEqualTo(2));
            var target = Object.FindAnyObjectByType<BattleView>().transform.Find("BattleContent/BattleTarget");
            Assert.That(target, Is.Not.Null);
            StringAssert.Contains("多几颗", target.Find("Intent").GetComponent<Text>().text);
            CheckBeads(target,false);

            if (defer)
            {
                yield return Play("card_week_breathe");
                Assert.That(engine.Snapshot().Block, Is.GreaterThan(0));
                yield return Play("card_week_math_practice");
                yield return Press("EndTurn", submit:true);
                Assert.That(engine.Snapshot().Turn, Is.EqualTo(2), "Steady play should survive to a second turn.");
                yield return Play("card_week_read_question");
            }
            else
            {
                yield return Play("card_week_read_question");
                yield return Play("card_week_math_practice");
            }

            IEnumerator Play(string id)
            {
                var card = engine.Snapshot().InPile(BattlePile.Hand).Single(c => c.DefinitionId == id);
                yield return Press("Card_" + card.InstanceId, submit:defer);
            }

            yield return Until(() => state.BattleFlow.Phase == BattleFlowPhase.ResultOpen, "warmup receipt");
            Assert.That(state.BattleFlow.Result.Consumption, Is.EqualTo(BattleResultConsumption.Applied));
            Assert.That(state.BattleFlow.Result.Success, Is.True);
            Assert.That(state.BattleFlow.Result.TurnsUsed, Is.EqualTo(defer ? 2 : 1));
            Assert.That(state.BattleFlow.Result.FinalProgress, Is.EqualTo(17));
            var receipt=Object.FindAnyObjectByType<BattleView>().transform.Find("BattleContent/BattleResult");
            CheckBeads(receipt,true);
            yield return Press("Return", submit:defer);
            yield return ReadStory();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(School));
            Assert.That(CampusWeekV2.Day(state), Is.EqualTo(1));
            Assert.That(CampusWeekV2.Moment(state), Is.EqualTo(TimePeriod.Afternoon));
            Assert.That(CampusWeekV2.FreeLeft(state), Is.EqualTo(budget));
            Assert.That(state.playerState.energy, Is.EqualTo(energy - 8));
            Assert.That(state.HasStoryFlag(CampusWeekMondayLesson.Done), Is.True);
            Assert.That(state.HasStoryFlag(defer ? CampusWeekMondayLesson.Steady : CampusWeekMondayLesson.Direct), Is.True);
            Assert.That(state.HasStoryFlag(defer ? CampusWeekMondayLesson.Direct : CampusWeekMondayLesson.Steady), Is.False);
            Assert.That(state.playerState.pressure, Is.EqualTo(pressure - (defer ? 3 : 0)));
            Assert.That(CampusWeekDeck.LearningCards(state).Count, Is.EqualTo(CampusWeekDeck.Size));
            if (!defer) yield return VerifyDirectCheckpoint(app, state, budget);
            yield return Click("CampusWeekSchedule");
            Assert.That(HasChoice("放学前补试一道题"), Is.False, "A finished worksheet cannot be replayed for extra rewards.");
            Assert.That(HasChoice("结束本时段"), Is.True, "The normal afternoon is still playable.");
        }

        private static IEnumerator VerifyDirectCheckpoint(GameApplicationRuntime app, GameSessionState live, int budget)
        {
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            Assert.That(app.UsesCampusSlots, Is.True);
            LoadOperationResult loaded = null;
            float end = Time.realtimeSinceStartup + 15f;
            do
            {
                if (!app.SaveService.IsBusy)
                {
                    yield return app.SaveService.LoadAsync(new SaveSlotId(0), r => loaded = r);
                    if (loaded?.Success == true && loaded.State.Session.runId == live.runId &&
                        loaded.State.Session.HasStoryFlag(CampusWeekMondayLesson.Done)) break;
                }
                yield return new WaitForSecondsRealtime(.15f);
            } while (Time.realtimeSinceStartup < end);
            Assert.That(loaded?.Success, Is.True, loaded?.ErrorCode);
            var copy = loaded.State.Session;
            Assert.That(copy.runId, Is.EqualTo(live.runId));
            Assert.That(CampusWeekIdentity.NameOf(copy), Is.EqualTo("王圆"));
            Assert.That(copy.HasStoryFlag(CampusWeekMondayLesson.Direct), Is.True);
            Assert.That(CampusWeekV2.Day(copy), Is.EqualTo(1));
            Assert.That(CampusWeekV2.Moment(copy), Is.EqualTo(TimePeriod.Afternoon));
            Assert.That(CampusWeekV2.FreeLeft(copy), Is.EqualTo(budget));
            Assert.That(copy.playerState.money, Is.EqualTo(live.playerState.money));
            Assert.That(loaded.State.Record.scenePath, Is.EqualTo(SceneManager.GetActiveScene().path));
        }

        private static bool HasChoice(string label) => MapEventChoiceView.Instance.GetComponentsInChildren<Button>()
            .Any(b => b.IsInteractable() && b.GetComponentsInChildren<Text>().Any(t => t.text == label));

        private static void CheckBeads(Transform panel,bool paired)
        {
            var beads=panel.Find("Beads");
            Assert.That(beads,Is.Not.Null);
            for(int i=1;i<=6;i++) Assert.That(beads.Find("White_"+i),Is.Not.Null);
            for(int i=1;i<=4;i++) Assert.That(beads.Find("Blue_"+i),Is.Not.Null);
            Assert.That(beads.Find("ExtraPair")!=null,Is.EqualTo(paired));
        }

        [UnityTearDown]
        public IEnumerator ReleaseOnlyThisTestRun()
        {
            if (ownedRuntime == null) yield break;
            var app = GameApplicationRuntime.Instance;
            if (!app.Lifetime.Matches(ownedRuntime)) yield break;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            MapEventChoiceView.Instance?.Close();
            yield return Until(() => !app.SaveService.IsBusy, "test checkpoint");
            var result = app.EndSession(ownedRuntime);
            Assert.That(result.Success, Is.True, result.ErrorCode);
            ownedRuntime = null;
        }
    }
}
