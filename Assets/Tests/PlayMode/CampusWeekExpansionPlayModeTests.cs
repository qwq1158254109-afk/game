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
    // An independent fresh run. Never grant the workbook, seed flags, or set the day directly.
    public sealed class CampusWeekExpansionPlayModeTests
    {
        private const string Home="HomeLivingRoomScene", Bed="HomeBedroomScene", School="SchoolMapScene";
        private string owned;
        [UnityTest]
        public IEnumerator LibraryWorkbookAndSchoolDiscoveriesBecomeDifferentLaterChoices()
        {
            if (!Application.isBatchMode) Assert.Ignore("Only run with batch-isolated saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath,LoadSceneMode.Single);
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"menu");
            yield return Click("CampusWeekEntry");
            Object.FindObjectsByType<InputField>().Single(x=>x.name=="CampusWeekPlayerName").text="辛禾";
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().name==Bed && Map()?.sessionState!=null,"new campus file");
            owned=app.Lifetime.RuntimeSessionId;
            var s=Map().sessionState;
            yield return ReadStory(); yield return Room(Home);
            yield return Interact("activity_home_family_dinner"); yield return SelectStory("把长短先分开"); yield return ReadStory();
            yield return Room(Bed); yield return Interact("activity_home_rest_early_sleep"); yield return ReadStory();
            yield return Travel("location_school",School);
            yield return Click("CampusWeekSchedule"); yield return SelectStory("指给他看"); yield return ReadStory();
            yield return Advance(s,1,TimePeriod.Afternoon);

            yield return Travel("location_library","LibraryMapScene");
            int cash=s.playerState.money, budget=CampusWeekV2.FreeLeft(s);
            yield return Interact("library_librarian");
            var shop=Object.FindAnyObjectByType<MapShopView>();
            Assert.That(shop,Is.Not.Null);
            var stock=shop.stockListRoot.Find("ShopItem_0").GetComponent<Button>();
            stock.onClick.Invoke();
            Assert.That(s.playerState.money,Is.EqualTo(cash),"A preview is not a purchase");
            stock.onClick.Invoke(); yield return null;
            Assert.That(CampusWeekEconomy.OwnsWorkbook(s),Is.True);
            Assert.That(s.playerState.money,Is.EqualTo(cash-9));
            shop.closeButton.onClick.Invoke(); yield return null;
            yield return Interact("week_library_foldout_shelf");
            yield return SelectStory("展开《小街折页》");
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(budget),"Discovery should not spend a block.");
            yield return SelectStory("数一数两条路"); yield return SelectStory("合上折页"); yield return ReadStory();
            Assert.That(s.HasStoryFlag("campus_week_v2_foldout_measured"),Is.True);
            yield return CheckMarker("MobileBookshelf/折页笔迹","route_arrow");
            yield return CheckMarker("ReadingTable_BottomLeft/折页笔迹","route_arrow");
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(budget-1));

            yield return Travel("location_home",Home); yield return Room("HomeStudyRoomScene");
            yield return Interact("activity_home_desk_plan"); yield return SelectStory("留一页给明天"); yield return ReadStory();
            Assert.That(CampusWeekV2.Moment(s),Is.EqualTo(TimePeriod.Night));
            Assert.That(s.itemInventory.ownedItems.Any(i=>i!=null && i.itemId=="week_pocket_note"),Is.True);
            yield return Room(Home); yield return Room(Bed); yield return Advance(s,2,TimePeriod.Morning);
            var bag=InventoryPanelView.Ensure();
            bag.Open(s); yield return null;
            var note=bag.GetComponentsInChildren<Button>().Single(b=>b.IsInteractable() && b.name.StartsWith("Slot") && b.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("提示条")));
            note.onClick.Invoke(); yield return null;
            var use=bag.GetComponentsInChildren<Button>().Single(b=>b.name=="Use" && b.IsInteractable());
            int before=s.playerState.pressure, morningBudget=CampusWeekV2.FreeLeft(s);
            use.onClick.Invoke(); yield return null;
            Assert.That(s.playerState.pressure,Is.EqualTo(System.Math.Max(0,before-4)));
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(morningBudget));
            Assert.That(s.itemInventory.ownedItems.Any(i=>i!=null && i.itemId=="week_pocket_note"),Is.False);
            bag.GetComponentsInChildren<Button>().Single(b=>b.name=="Close").onClick.Invoke(); yield return null;

            yield return Travel("location_school",School);
            yield return Click("CampusWeekSchedule"); yield return SelectStory("这次先不了"); yield return ReadStory();
            yield return Advance(s,2,TimePeriod.Afternoon);
            int shelfBudget=CampusWeekV2.FreeLeft(s);
            yield return Interact("campus_week_school_book_shelf");
            yield return SelectStory("按书脊给封套配册"); yield return CampusWeekClassroomPlayModeTests.MatchShelfBooks(); yield return ReadStory();
            Assert.That(s.HasStoryFlag("campus_week_v2_shelf_paired"),Is.True);
            yield return CheckMarker("OpenShelf/书脊签","shelf_matched");
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(shelfBudget-1));
            yield return SleepTo(3);
            yield return Travel("location_school",School);
            yield return Click("CampusWeekSchedule"); yield return SelectStory("看看阿禾手里的小纸条");
            yield return SelectStory("你来念，我敲桌子提醒你停一停"); yield return ReadStory();
            Assert.That(s.HasStoryFlag(CampusWeekSocial.ReadSignal),Is.True);
            yield return Advance(s,3,TimePeriod.Afternoon);
            // The shelf decision must affect a card actually played in Wednesday's lesson, not just its flavor text.
            yield return Click("CampusWeekSchedule"); yield return SelectStory("复习角：试两道题"); yield return SelectStory("用当前套牌开始");
            yield return Until(()=>s.BattleFlow.Phase==BattleFlowPhase.Active,"Wednesday practice after visiting the shelf");
            var engine=Map().challengeController.SandboxEngine;
            const string oldCard="card_week_wrong_book";
            var lasting=CampusWeekDeck.Owned(s,oldCard);
            Assert.That(CampusWeekDeck.EffectiveCard(s,lasting).effects.Any(e=>e.effectType==CardEffectType.DrawCards),Is.False);
            var opening=engine.Snapshot();
            Assert.That(opening.Definition.IsSplitPractice,Is.False);
            Assert.That(opening.CanClip,Is.False);
            Assert.That(opening.Definition.Deck.Single(c=>c.Id==oldCard).Effects.Where(e=>e.Kind==BattleEffectKind.Draw).Sum(e=>e.Amount),Is.EqualTo(1));
            var inHand=opening.InPile(BattlePile.Hand).SingleOrDefault(c=>c.DefinitionId==oldCard);
            if(inHand==null) {
                yield return BattleButton("EndTurn");
                inHand=engine.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==oldCard);
            }
            int eventsBefore=engine.Snapshot().Events.Count;
            yield return BattleButton("Card_"+inHand.InstanceId);
            Assert.That(engine.Snapshot().Events.Skip(eventsBefore).Any(e=>e.Kind=="Draw" && e.After==1),Is.True,"The borrowed card really drew one card.");
            for(int i=0;i<2 && s.BattleFlow.Phase==BattleFlowPhase.Active;i++) yield return BattleButton("EndTurn");
            yield return Until(()=>s.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"review receipt");
            yield return BattleButton("Return"); yield return ReadStory();
            Assert.That(CampusWeekDeck.EffectiveCard(s,CampusWeekDeck.Owned(s,oldCard)).effects.Any(e=>e.effectType==CardEffectType.DrawCards),Is.False);
            yield return SleepTo(4);
            yield return Travel("location_school",School);
            yield return Click("CampusWeekSchedule"); yield return SelectStory("听阿禾念借书提醒");
            yield return SelectStory("用指尖轻敲一下桌沿"); yield return ReadStory();
            Assert.That(s.HasStoryFlag(CampusWeekSocial.ReadSignalled),Is.True);
            Assert.That(s.HasStoryFlag(CampusWeekSocial.ReadTogether),Is.False);

            // Write a plan via the actual HUD journal. Prove changed plans remain a valid end-of-week result.
            var journal=Map().taskBoardView;
            Map().hudView.prototypeHud.taskButton.onClick.Invoke(); yield return null;
            var entry=journal.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Task_") && b.GetComponentsInChildren<Text>().Any(t=>t.text=="考完以后，留一行"));
            entry.onClick.Invoke(); yield return null;
            var pencil=journal.GetComponentsInChildren<Button>().Single(b=>b.name=="PlanBoard" && b.IsInteractable());
            int planBudget=CampusWeekV2.FreeLeft(s);
            pencil.onClick.Invoke(); yield return null;
            Assert.That(CampusWeekFridayPlan.Written(s),Is.EqualTo(CampusWeekFridayPlan.Choice.Board));
            Assert.That(CampusWeekV2.FreeLeft(s),Is.EqualTo(planBudget));
            journal.Hide(); yield return null;
            yield return Advance(s,4,TimePeriod.Afternoon);
            yield return Advance(s,4,TimePeriod.Evening);
            yield return SleepTo(5);
            yield return Travel("location_school",School);
            yield return Click("StageBossEntry");
            var flow=s.BattleFlow;
            yield return Until(()=>flow.Phase==BattleFlowPhase.Active,"Friday test");
            for(int i=0;i<3;i++) {
                var shot=Map().challengeController.SandboxEngine.Snapshot();
                Assert.That(Map().challengeController.EndEngineTurn(new BattleRequest(shot.RuntimeSessionId,shot.BattleId,shot.Revision,System.Guid.NewGuid().ToString("N"))).Accepted,Is.True);
                flow.ProcessResult(); yield return null;
            }
            Assert.That(flow.Phase,Is.EqualTo(BattleFlowPhase.ResultOpen));
            Assert.That(flow.TryReturn(),Is.True); yield return ReadStory();
            yield return Travel("location_home",Home); yield return Room(Bed);
            yield return Interact("activity_home_rest_early_sleep"); yield return SelectStory("考后休息一会儿");
            yield return Until(()=>CampusWeekV2.IsRecapDue(s),"Friday bed rest");
            StringAssert.Contains("交卷后还是选了回家先歇一会儿",CampusWeekFridayPlan.Memory(s));
            yield return Click("CampusWeekSchedule");
            yield return SelectStory("先观察"); yield return ReadStory();
            Assert.That(CampusWeekV2.IsComplete(s),Is.True);
            // The end-of-week checkpoint must keep all reached branches in the same named run.
            LoadOperationResult copy=null;
            float deadline=Time.realtimeSinceStartup+15f;
            do {
                if(!app.SaveService.IsBusy) {
                    yield return app.SaveService.LoadAsync(new SaveSlotId(0),x=>copy=x);
                    if(copy?.Success==true && copy.State.Session.runId==s.runId && CampusWeekV2.IsComplete(copy.State.Session)) break;
                }
                yield return new WaitForSecondsRealtime(.1f);
            } while(Time.realtimeSinceStartup<deadline);
            Assert.That(copy?.Success,Is.True);
            var saved=copy.State.Session;
            Assert.That(saved.runId,Is.EqualTo(s.runId)); Assert.That(CampusWeekV2.IsComplete(saved),Is.True);
            Assert.That(saved.HasStoryFlag(CampusWeekSocial.ReadSignalled),Is.True);
            Assert.That(saved.HasStoryFlag("campus_week_v2_foldout_measured"),Is.True);
            Assert.That(saved.HasStoryFlag("campus_week_v2_shelf_paired"),Is.True);
            StringAssert.Contains("交卷后还是选了回家先歇一会儿",CampusWeekFridayPlan.Memory(saved));
            IEnumerator SleepTo(int tomorrow) {
                yield return Travel("location_home",Home); yield return Room(Bed);
                yield return Advance(s,tomorrow-1,TimePeriod.Night);
                yield return Advance(s,tomorrow,TimePeriod.Morning);
            }
        }

        static IEnumerator BattleButton(string id)
        {
            Button found=null;
            yield return Until(()=>{
                found=Object.FindAnyObjectByType<BattleView>()?.GetComponentsInChildren<Button>().SingleOrDefault(x=>x.name==id && x.IsInteractable());
                return found!=null;
            },"battle UI "+id);
            found.onClick.Invoke(); yield return null;
        }

        [UnityTearDown]
        public IEnumerator ReleaseOnlyThisTestRun()
        {
            if(owned==null) yield break;
            var app=GameApplicationRuntime.Instance;
            if(!app.Lifetime.Matches(owned)) yield break;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            MapEventChoiceView.Instance?.Close();
            yield return Until(()=>!app.SaveService.IsBusy,"save writes settled");
            var result=app.EndSession(owned);
            Assert.That(result.Success,Is.True,result.ErrorCode);
            owned=null;
        }
    }
}