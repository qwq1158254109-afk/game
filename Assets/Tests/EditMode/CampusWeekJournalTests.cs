using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekJournalTests
    {
        static GameSessionState Week()
        {
            var s=new GameSessionState{runId="test-week-journal"};
            s.SetStoryFlag(CampusWeekV2.Version);s.SetStoryFlag(CampusWeekV2.Prologue);
            s.timeActionState.currentDay=1;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            s.playerState.maxEnergy=100;s.playerState.energy=40;s.playerState.money=20;
            return s;
        }
        static GameSessionState ReloadInMemory(GameSessionState s)
        {
            var codec=new SaveGameCodec(SaveContentResolver.CreateRuntime());
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/HomeMapScene.unity",0,null,Vector2.down))).Session;
        }
        [Test] public void ConsumedAndGiftedGoodsStillCount_BlockedAndDuplicateChargesDoNot()
        {
            var s=Week(); var shop=new ShopPurchaseService();
            var snack=CampusWeekEconomy.Load(CampusWeekEconomy.Snack);var bookmark=CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark);
            Assert.True(shop.TryPurchase(snack,s).success);
            Assert.False(shop.TryPurchase(snack,s).success);
            Assert.True(shop.TryPurchase(bookmark,s).success);
            Assert.True(CampusWeekEconomy.TryGiftBookmark(s,true,false,out _));
            s.timeActionState.currentDay=2;
            Assert.True(shop.TryPurchase(snack,s).success);
            Assert.False(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Workbook),s,true).success);
            Assert.IsEmpty(s.itemInventory.ownedItems);
            var flags=s.storyFlags.ToArray();
            const string expected="用品支出 13 元：小点心×2、书签；余额 7 元。";
            Assert.AreEqual(expected,CampusWeekJournal.Pocket(s));
            Assert.AreEqual(expected,CampusWeekJournal.Pocket(ReloadInMemory(s)));
            CollectionAssert.AreEqual(flags,s.storyFlags);
        }
        [Test] public void OriginalV2ReceiptsUseFixedOldTariff_NotTheBalanceOrTheCurrentShelf()
        {
            var s=Week();
            s.SetStoryFlag("campus_week_sold_week_workbook");
            s.SetStoryFlag("campus_week_sold_week_pencil_case");
            s.SetStoryFlag("campus_week_sold_week_pencil_case_paid_3"); // actual price when paid wins over tariff
            s.SetStoryFlag("campus_week_sold_week_bookmark_paid_5"); // not a successful purchase
            s.playerState.money=62; // independent income must not appear as negative spending
            Assert.AreEqual("用品支出 12 元：练习册、文具收纳袋；余额 62 元。",CampusWeekJournal.Pocket(s));
        }
        [Test] public void NoActivityDoesNotInventMemoriesOrSpend_NonV2Ignored()
        {
            var s=Week();s.playerState.money=1;
            Assert.AreEqual("没有用品支出记录；余额 1 元。",CampusWeekJournal.Pocket(s));
            Assert.IsEmpty(CampusWeekJournal.OptionalMemories(s)); Assert.IsEmpty(CampusWeekJournal.Preview(s));
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.IsEmpty(CampusWeekJournal.Pocket(s));
        }
        [Test] public void AKeptAppointmentIsNotReportedAsASoloDrawing_DinnerRequiresARealMeal()
        {
            var s=Week();s.SetStoryFlag(CampusWeekSocial.Met);s.SetStoryFlag(CampusWeekSocial.Tuesday);
            s.timeActionState.currentDay=2;
            Assert.True(CampusWeekSocial.TryKeep(s,out _));
            Assert.IsEmpty(CampusWeekJournal.OptionalMemories(s));
            Assert.True(CampusWeekLife.TryApply(s,2,TimePeriod.Evening,CampusWeekLifeAction.Dinner,out _));
            Assert.AreEqual("\n和妈妈在饭桌上聊过天。",CampusWeekJournal.OptionalMemories(s));
            s.timeActionState.currentDay=3;s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.True(CampusWeekV2.TryUseBlock(s,3,TimePeriod.Afternoon,CampusWeekSocial.ApplyDrawing,out _));
            Assert.AreEqual("\n自己画了 1 次画，和妈妈在饭桌上聊过天。",CampusWeekJournal.OptionalMemories(s));
        }
        [TestCase(0,"先圈出")]
        [TestCase(1,"留一页空纸")]
        [TestCase(2,"先把上次没赴约")]
        [TestCase(3,"先不排满")]
        public void ChosenPreviewIsShownNowAndAfterReload_NotASecondWeek(int intent,string preview)
        {
            var s=Week();s.timeActionState.currentDay=5;s.timeActionState.currentPeriod=TimePeriod.Evening;
            s.SetStoryFlag(CampusWeekV2.QuizSettled);s.SetStoryFlag("campus_week_v2_score_44");
            s.SetStoryFlag(CampusWeekSocial.Met);s.SetStoryFlag(CampusWeekSocial.Missed);
            Assert.IsEmpty(CampusWeekJournal.Preview(s)); Assert.True(CampusWeekV2.TryFinishWeek(s,intent,out string receipt));
            var text=CampusWeekJournal.Preview(s);
            StringAssert.Contains(preview,text);StringAssert.Contains(CampusWeekV2.Intentions[intent],text);
            StringAssert.Contains(text,receipt);Assert.AreEqual(text,CampusWeekJournal.Preview(ReloadInMemory(s)));
            Assert.False(CampusWeekV2.TryFinishWeek(s,(intent+1)%4,out _));
            Assert.False(CampusWeekV2.TryAdvanceBlock(s,out _));
            Assert.AreEqual(5,CampusWeekV2.Day(s));
        }
    }
}
