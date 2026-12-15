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
    // Counterpart to the default-deck / Tuesday-promise / blank-paper route.
    // Start through the real menu. Never seed a flag, move the clock directly, or award a card.
    public sealed class CampusWeekAlternatePlayModeTests
    {
        private const string School = "SchoolMapScene", Living = "HomeLivingRoomScene",
            Study = "HomeStudyRoomScene", Bedroom = "HomeBedroomScene";
        private const string Review = "card_week_after_class", Sketch = "card_week_shared_sketch";
        private const string PlayerName = "周宁", JournalIntention = "再约同桌";
        private const string Teach = "card_week_teach";
        private string ownedRuntime;

        [UnityTest]
        public IEnumerator PreparedChildKeepsThursdayPromisePassesQuizAndSavesWeekAtHome()
        {
            if (!Application.isBatchMode) Assert.Ignore("A separate batch test save directory is required.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>()?.IsReady == true, "main menu");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(f => f.name == "CampusWeekPlayerName").text = PlayerName;
            yield return Click("CampusWeekStart");
            yield return Until(() => SceneManager.GetActiveScene().name == Bedroom && Map()?.sessionState != null, "named V2 run");
            var s = Map().sessionState;
            Assert.That(CampusWeekV2.IsActive(s) && app.UsesCampusSlots, Is.True);
            ownedRuntime = app.Lifetime.RuntimeSessionId;
            Assert.That(CampusWeekIdentity.NameOf(s), Is.EqualTo(PlayerName));
            yield return ReadStory();
            yield return Room(Living);
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("把长短先分开");
            yield return ReadStory();
            Assert.That(s.HasStoryFlag(CampusWeekIdentity.TriedAlone), Is.True);
            yield return Room(Bedroom);
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Until(() => s.HasStoryFlag(CampusWeekIdentity.PrologueComplete), "bag packed");

            // Both Monday free blocks are preparation, not a gate that delays Tuesday.
            yield return Travel("location_school", School);
            yield return Morning(s, 1, "指给他看");
            int slots = CampusWeekV2.FreeLeft(s);
            Assert.That(CampusWeekDeck.Owned(s, Review), Is.Null);
            yield return Interact("school_teacher_help");
            yield return SelectStory("在讲桌答疑：");
            yield return ReadStory();
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Evening));
            Assert.That(CampusWeekDeck.Owned(s, Review), Is.Not.Null);
            yield return EquipReview(s);
            yield return Travel("location_home", Living);
            yield return Room(Study);
            int practice = CampusWeekDeck.PracticeCount(s);
            yield return Interact("activity_home_desk_plan");
            yield return SelectStory("做书桌习题：");
            yield return ReadStory();
            Assert.That(CampusWeekDeck.PracticeCount(s), Is.EqualTo(practice + 1));
            Assert.That(CampusWeekV2.FreeLeft(s), Is.EqualTo(slots - 2));
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Night));
            yield return Advance(s, 2, TimePeriod.Morning);

            for (int day = 2; day <= 4; day++)
            {
                yield return Travel("location_school", School);
                yield return Morning(s, day, day == 2 ? "改到周四" : "回到座位");
                Assert.That(s.HasStoryFlag(CampusWeekSocial.Thursday), Is.True);
                Assert.That(s.HasStoryFlag(CampusWeekSocial.Tuesday) || s.HasStoryFlag(CampusWeekSocial.Missed), Is.False);
                Assert.That(s.HasStoryFlag(CampusWeekSocial.Kept), Is.False);
                if (day == 4)
                {
                    var before = CampusWeekV2.FreeLeft(s);
                    yield return Interact("week_v2_ahe_desk");
                    yield return SelectStory("坐下，一起画完树影");
                    yield return Press("WeekSketch_Tree");
                    yield return Press("WeekSketch_Skip", submit:true);
                    Assert.That(CampusWeekSketch.Result(s), Is.EqualTo(CampusWeekSketch.Part.None),
                        "A draft abandoned to Ahe must not manufacture a personal sketch.");
                    yield return ReadStory();
                    Assert.That(s.HasStoryFlag(CampusWeekSocial.Kept), Is.True);
                    Assert.That(CampusWeekDeck.Owned(s, Sketch), Is.Not.Null);
                    Assert.That(CampusWeekV2.FreeLeft(s), Is.EqualTo(before - 1));
                }
                else yield return Advance(s, day, TimePeriod.Evening);
                yield return Travel("location_home", Living);
                yield return Advance(s, day, TimePeriod.Night);
                yield return Advance(s, day + 1, TimePeriod.Morning);
            }

            yield return Travel("location_school", School);
            Assert.That(CampusWeekV2.IsExamDue(s), Is.True);
            yield return Click("StageBossEntry");
            yield return Until(() => s.BattleFlow.Phase == BattleFlowPhase.Active, "Friday classroom test");
            Assert.That(s.stageState.currentStage.bossChallenge.challengeId, Is.EqualTo("boss_p1_class_quiz"));
            var opening = Map().challengeController.SandboxEngine.Snapshot();
            var hand = opening.InPile(BattlePile.Hand).Select(c => c.DefinitionId).ToArray();
            Assert.That(opening.Definition.DrawCount, Is.EqualTo(5));
            Assert.That(opening.Events.Count(e => e.Kind == "Draw" && e.Source == "primary_quiz_desk_preparation" && e.After == 1), Is.EqualTo(1));
            Assert.That(hand.Length, Is.EqualTo(6), "The desk must affect the actual hand, not just the reward text.");
            CollectionAssert.Contains(hand, Review);
            CollectionAssert.DoesNotContain(hand, Sketch);
            CollectionAssert.AreEquivalent(CampusWeekDeck.LearningCards(s).Select(c => c.cardId), hand);

            yield return PlayPreparedExam(s);
            var settled = s.BattleFlow.Result;
            Assert.That(settled.Consumption, Is.EqualTo(BattleResultConsumption.Applied));
            Assert.That(settled.Success, Is.True, "A prepared pupil who actually plays cards should reach 45.");
            int score = settled.FinalProgress;
            Assert.That(score, Is.InRange(45, 75));
            var receipt = BattleText("ResultDetail");
            StringAssert.Contains("得分 " + score + " / 75", receipt);
            StringAssert.Contains("理清题意", receipt);
            StringAssert.Contains("书桌练习让起手多抽 1 张", receipt);
            StringAssert.Contains("用到了答疑学来的《课后复盘》", receipt);
            StringAssert.Contains("生活结算：", receipt);
            StringAssert.Contains("教室黑板复盘", receipt);
            yield return PressBattle("Return");
            yield return ReadStory();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(School));
            Assert.That(CampusWeekV2.Day(s), Is.EqualTo(5));
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Afternoon));
            Assert.That(CampusWeekV2.QuizScore(s), Is.EqualTo(score));
            Assert.That(CampusWeekV2.IsExamDue(s), Is.False);
            Assert.That(CampusWeekV2.FreeLeft(s), Is.EqualTo(1));
            Assert.That(CampusWeekDeck.Owned(s, Teach), Is.Null);
            yield return Interact("school_blackboard_study");
            yield return SelectStory("黑板复盘：帮助同学");
            yield return ReadStory();
            Assert.That(CampusWeekDeck.Owned(s, Teach), Is.Not.Null);
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Evening));
            Assert.That(CampusWeekV2.FreeLeft(s), Is.Zero);

            yield return Travel("location_home", Living);
            yield return Room(Bedroom);
            yield return Click("CampusWeekSchedule");
            var body = JournalBody();
            Assert.That(MapEventChoiceView.Instance.GetComponentsInChildren<CampusWeekSketchArt>().Single().Marks,
                Is.EqualTo(CampusWeekSketch.Part.None));
            StringAssert.Contains(PlayerName + "的第一周：数学小测 " + score + "/75", body);
            StringAssert.Contains("在书桌圈过题目", body);
            StringAssert.Contains("张老师陪我读过", body);
            StringAssert.Contains("周四放学的约定", body);
            StringAssert.Contains("留给你的半张画", body);
            yield return SelectStory(JournalIntention);
            yield return ReadStory();
            Assert.That(CampusWeekV2.IsComplete(s), Is.True);
            Assert.That(CampusWeekV2.Day(s), Is.EqualTo(5), "The preview must not advance to a sixth day.");
            yield return Click("CampusWeekSchedule");
            StringAssert.Contains("下周意向：" + JournalIntention, JournalBody());
            StringAssert.Contains("问问阿禾，下次放学想一起做什么", JournalBody());
            yield return SelectStory("合上手账");
            yield return ReadStory();
            yield return VerifyPreparedJournalSave(app, s, score);
        }

        private static IEnumerator PlayPreparedExam(GameSessionState s)
        {
            var flow = s.BattleFlow;
            var engine = Map().challengeController.SandboxEngine;
            var opening = engine.Snapshot();
            yield return PressBattle("Card_" + opening.InPile(BattlePile.Hand).Single(c => c.DefinitionId == Review).InstanceId);
            yield return PressBattle("Card_" + opening.InPile(BattlePile.Hand).Single(c => c.DefinitionId == "card_week_two_steps").InstanceId);
            Assert.That(engine.Snapshot().Progress, Is.GreaterThanOrEqualTo(26));
            yield return PressBattle("EndTurn");

            // Five cards are drawn from a six-card deck, at least one of the two ways to review is available.
            var second = engine.Snapshot();
            Assert.That(second.Turn, Is.EqualTo(2));
            var review = second.InPile(BattlePile.Hand).First(c => c.DefinitionId == Review || c.DefinitionId == "card_week_wrong_book");
            yield return PressBattle("Card_" + review.InstanceId);
            Assert.That(engine.Snapshot().Events.Count(e => e.Kind == "QuizApproach" && e.Field == "Read"), Is.EqualTo(1));
            for (int input = 0; input < 12 && flow.Phase == BattleFlowPhase.Active; input++)
            {
                var state = engine.Snapshot();
                var best = state.InPile(BattlePile.Hand).Select(c => engine.GetCardPreview(c.InstanceId))
                    .Where(p => p.Playable && p.ProgressChange > 0)
                    .OrderByDescending(p => p.ProgressChange).ThenBy(p => p.Cost).FirstOrDefault();
                int revision = state.Revision;
                yield return PressBattle(best == null ? "EndTurn" : "Card_" + best.Card.InstanceId);
                Assert.That(engine.Snapshot().Revision, Is.GreaterThan(revision), "A stale battle button did not submit an input.");
            }
            Assert.That(flow.Phase, Is.EqualTo(BattleFlowPhase.ResultOpen), flow.Failure);
        }

        private static IEnumerator PressBattle(string name)
        {
            Button button = null;
            yield return Until(() =>
            {
                var view = Object.FindAnyObjectByType<BattleView>();
                button = view?.GetComponentsInChildren<Button>().SingleOrDefault(b => b.name == name && b.IsInteractable());
                return button != null;
            }, "battle button " + name);
            button.onClick.Invoke();
            yield return null;
        }

        private static string BattleText(string name) => Object.FindAnyObjectByType<BattleView>()
            .GetComponentsInChildren<Text>().Single(t => t.name == name).text;

        private static string JournalBody()
        {
            var view = MapEventChoiceView.Instance;
            Assert.That(view?.IsOpen, Is.True);
            return view.GetComponentsInChildren<Text>().Single(t => t.name == "Body").text;
        }

        private static IEnumerator VerifyPreparedJournalSave(GameApplicationRuntime app, GameSessionState live, int score)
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
                        CampusWeekV2.IsComplete(loaded.State.Session)) break;
                }
                yield return new WaitForSecondsRealtime(.15f);
            } while (Time.realtimeSinceStartup < end);
            Assert.That(loaded?.Success, Is.True, loaded?.ErrorCode);
            var copy = loaded.State.Session;
            Assert.That(copy, Is.Not.SameAs(live));
            Assert.That(copy.runId, Is.EqualTo(live.runId));
            Assert.That(CampusWeekIdentity.NameOf(copy), Is.EqualTo(PlayerName));
            Assert.That(CampusWeekV2.IsComplete(copy), Is.True, "No completed automatic journal checkpoint.");
            Assert.That(CampusWeekV2.Day(copy), Is.EqualTo(5));
            Assert.That(CampusWeekV2.Moment(copy), Is.EqualTo(TimePeriod.Night));
            Assert.That(CampusWeekV2.Moment(copy), Is.EqualTo(CampusWeekV2.Moment(live)));
            Assert.That(CampusWeekV2.QuizScore(copy), Is.EqualTo(score));
            Assert.That(CampusWeekV2.Intention(copy), Is.EqualTo(JournalIntention));
            Assert.That(copy.HasStoryFlag(CampusWeekSocial.Thursday) && copy.HasStoryFlag(CampusWeekSocial.Kept), Is.True);
            Assert.That(CampusWeekSketch.Result(copy), Is.EqualTo(CampusWeekSketch.Part.None));
            Assert.That(CampusWeekDeck.Owned(copy, Teach), Is.Not.Null);
            Assert.That(CampusWeekDeck.Owned(copy, Sketch), Is.Not.Null);
            CollectionAssert.AreEqual(CampusWeekDeck.LearningCards(live).Select(c => c.cardId),
                CampusWeekDeck.LearningCards(copy).Select(c => c.cardId));
            Assert.That(loaded.State.Record.scenePath, Is.EqualTo(SceneManager.GetActiveScene().path));
        }


        private static IEnumerator Morning(GameSessionState s, int day, string response)
        {
            Assert.That(CampusWeekV2.Day(s), Is.EqualTo(day));
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Morning));
            yield return Click("CampusWeekSchedule");
            yield return SelectStory(response);
            yield return ReadStory();
            yield return Advance(s, day, TimePeriod.Afternoon);
        }

        private static IEnumerator EquipReview(GameSessionState s)
        {
            // Same opener as the map's B shortcut. All selection and replacement use visible UI buttons.
            var bag = InventoryPanelView.Ensure();
            Assert.That(bag.CanOpen, Is.True);
            bag.Open(s);
            yield return PanelClick(bag, "TabCard");
            yield return CardCell(bag, "◆ 课堂专注");
            yield return PanelClick(bag, "Use");
            yield return CardCell(bag, "课后复盘");
            yield return PanelClick(bag, "Use");
            Assert.That(CampusWeekDeck.IsEquipped(s, Review), Is.True);
            Assert.That(CampusWeekDeck.IsEquipped(s, "card_week_class_focus"), Is.False);
            yield return PanelClick(bag, "Close");
            yield return Until(() => !bag.IsOpen && !GameplayInputGate.IsBlocked, "return from deck to map");
        }

        private static IEnumerator PanelClick(InventoryPanelView bag, string name)
        {
            var button = bag.GetComponentsInChildren<Button>().Single(b => b.name == name && b.isActiveAndEnabled && b.IsInteractable());
            button.onClick.Invoke();
            yield return null;
        }

        private static IEnumerator CardCell(InventoryPanelView bag, string caption)
        {
            var cell = bag.GetComponentsInChildren<Button>().Single(b => b.IsInteractable() &&
                b.transform.Find("Caption")?.GetComponent<Text>()?.text == caption);
            cell.onClick.Invoke();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ReleaseOnlyThisTestRun()
        {
            if (ownedRuntime == null) yield break;
            var app = GameApplicationRuntime.Instance;
            if (!app.Lifetime.Matches(ownedRuntime)) yield break;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Until(() => !app.SaveService.IsBusy, "finish any test-slot write");
            var result = app.EndSession(ownedRuntime);
            Assert.That(result.Success, Is.True, result.ErrorCode);
            ownedRuntime = null;
        }
    }
}
