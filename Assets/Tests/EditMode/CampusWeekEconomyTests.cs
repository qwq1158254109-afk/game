using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekEconomyTests
    {
        private static GameSessionState Week(int money=20)
        {
            var s=new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version); s.SetStoryFlag(CampusWeekV2.Prologue);
            s.timeActionState.currentDay=1; s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            s.playerState.maxEnergy=100; s.playerState.energy=50; s.playerState.money=money;
            return s;
        }
        [Test]
        public void WorkbookIsRealSavedItem_NotCardOrMathPayment_OnceOnly()
        {
            var s=Week(); var service=new ShopPurchaseService(); var book=CampusWeekEconomy.Load(CampusWeekEconomy.Workbook);
            Assert.NotNull(book); int math=s.playerState.math, cards=s.deckState.masterDeck.Count;
            Assert.False(service.TryPurchase(book,s).success);
            Assert.AreEqual(20,s.playerState.money);
            Assert.True(service.TryPurchase(book,s,true).success);
            Assert.AreEqual(11,s.playerState.money); Assert.True(CampusWeekEconomy.OwnsWorkbook(s));
            Assert.AreSame(book,s.itemInventory.ownedItems[0]); Assert.AreEqual(math,s.playerState.math);
            Assert.AreEqual(cards,s.deckState.masterDeck.Count); Assert.False(service.TryPurchase(book,s,true).success);
            Assert.AreEqual(11,s.playerState.money); Assert.AreEqual(1,s.itemInventory.ownedItems.Count);
            Assert.AreEqual(TimePeriod.Afternoon,s.timeActionState.currentPeriod);
            var resolver=SaveContentResolver.CreateRuntime();
            Assert.AreSame(book,resolver.Resolve<ItemData>(resolver.GetId(book)));
        }
        [Test]
        public void BudgetExample_LeavesOne_OverBudgetAndRepeatNoDebit()
        {
            var s=Week(); var shop=new ShopPurchaseService();
            Assert.True(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Workbook),s,true).success);
            Assert.True(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Snack),s).success);
            Assert.True(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.PencilCase),s).success);
            Assert.AreEqual(1,s.playerState.money); Assert.AreEqual(60,s.playerState.energy);
            Assert.False(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark),s).success);
            Assert.AreEqual(2,s.itemInventory.ownedItems.Count); Assert.AreEqual(1,s.playerState.money);
        }
        [Test]
        public void SnackHasRealDailyReset_StoresNoItem_ClipsRecovery()
        {
            var s=Week(); var snack=CampusWeekEconomy.Load(CampusWeekEconomy.Snack); var shop=new ShopPurchaseService();
            s.playerState.energy=96; Assert.True(shop.TryPurchase(snack,s).success); Assert.AreEqual(100,s.playerState.energy);
            s.playerState.energy=51; Assert.False(shop.TryPurchase(snack,s).success);
            s.timeActionState.currentDay=2; Assert.True(shop.TryPurchase(snack,s).success); Assert.AreEqual(61,s.playerState.energy);
            Assert.AreEqual(12,s.playerState.money); Assert.IsEmpty(s.itemInventory.ownedItems);
        }
        [Test]
        public void PencilCaseRequiresActivation_FirstDeskOnly_ResetsByDay()
        {
            var s=Week(); var bag=CampusWeekEconomy.Load(CampusWeekEconomy.PencilCase);
            Assert.True(new ShopPurchaseService().TryPurchase(bag,s).success);
            Assert.AreEqual(0,CampusWeekEconomy.DeskEnergyDiscount(s,1));
            Assert.True(InventoryModel.TryUse(s,bag,out _)); Assert.AreEqual(2,CampusWeekEconomy.DeskEnergyDiscount(s,1));
            CampusWeekEconomy.MarkDeskUsed(s,1); Assert.AreEqual(0,CampusWeekEconomy.DeskEnergyDiscount(s,1));
            Assert.AreEqual(2,CampusWeekEconomy.DeskEnergyDiscount(s,2)); Assert.False(InventoryModel.TryUse(s,bag,out _));
        }
        [Test]
        public void RejectedGiftPreserved_AcceptedGiftUnique()
        {
            var s=Week(); var bookmark=CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark);
            Assert.True(new ShopPurchaseService().TryPurchase(bookmark,s).success);
            Assert.False(CampusWeekEconomy.TryGiftBookmark(s,false,false,out _));
            Assert.False(CampusWeekEconomy.TryGiftBookmark(s,true,true,out _));
            Assert.AreSame(bookmark,s.itemInventory.ownedItems[0]);
            Assert.True(CampusWeekEconomy.TryGiftBookmark(s,true,false,out _)); Assert.IsEmpty(s.itemInventory.ownedItems);
            Assert.True(s.HasStoryFlag(CampusWeekEconomy.GiftAccepted)); Assert.False(CampusWeekEconomy.TryGiftBookmark(s,true,false,out _));
        }
        [Test]
        public void Backpack_GuidesWorkbookAndBookmark_AndActivatesPencilCaseOnce()
        {
            var s = Week();
            var shop = new ShopPurchaseService();
            var bag = CampusWeekEconomy.Load(CampusWeekEconomy.PencilCase);
            Assert.IsTrue(shop.TryPurchase(bag, s).success);
            Assert.IsTrue(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Workbook), s, true).success);
            Assert.IsTrue(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Bookmark), s).success);

            var view = InventoryPanelView.Ensure();
            try
            {
                view.Open(s);
                Assert.IsTrue(view.IsOpen);
                Button FindButton(string name) => view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);
                Text FindText(string name) => view.GetComponentsInChildren<Text>(true).Single(label => label.name == name);
                var use = FindButton("Use");
                var title = use.GetComponentInChildren<Text>(true);
                var info = FindText("Info");
                var meta = FindText("Meta");
                var receipt = FindText("Feedback");

                Assert.IsTrue(use.interactable);
                Assert.AreEqual("启用收纳袋", title.text);
                StringAssert.Contains("小卖部", meta.text);
                use.onClick.Invoke();
                StringAssert.Contains("每天第一次书桌练习少耗 2 精力", receipt.text);
                StringAssert.Contains("今天首次书桌练习少耗 2 精力", info.text);
                Assert.AreEqual("已启用", title.text);
                Assert.IsFalse(use.interactable);
                Assert.AreEqual(50, s.playerState.energy);
                Assert.AreEqual(1, InventoryModel.CountOf(s, bag));

                CampusWeekEconomy.MarkDeskUsed(s, 1);
                FindButton("Slot0").onClick.Invoke();
                StringAssert.Contains("今天的首次书桌练习已完成", info.text);
                s.timeActionState.currentDay = 2;
                FindButton("Slot0").onClick.Invoke();
                StringAssert.Contains("今天首次书桌练习少耗 2 精力", info.text);

                s.timeActionState.currentDay = 5;
                FindButton("Slot0").onClick.Invoke();
                StringAssert.Contains("今天没有书桌练习", info.text);

                FindButton("Slot1").onClick.Invoke();
                Assert.IsFalse(use.interactable);
                Assert.AreEqual("在书房练习", title.text);
                StringAssert.Contains("图书馆", meta.text);
                StringAssert.Contains("用练习册分题练习", info.text);
                FindButton("Slot2").onClick.Invoke();
                Assert.IsFalse(use.interactable);
                Assert.AreEqual("到课桌赠送", title.text);
                StringAssert.Contains("拒收会留在背包", info.text);
                Assert.AreEqual(0, s.playerState.money);
                Assert.AreEqual(TimePeriod.Afternoon, s.timeActionState.currentPeriod);
            }
            finally
            {
                view.GetComponentInChildren<CampusJournalModal>(true).SwitchTo(null);
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void CounterVisit_CancelAndSwitchDiscardFeedback_PurchaseRequiresFreshConfirmation()
        {
            var s = Week();
            var canvas = new GameObject("WeekCounterCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var view = MapUiFactory.CreateShopView((RectTransform)canvas.transform);
                void SelectFirstStock()
                {
                    var button = view.stockListRoot.Find("ShopItem_0").GetComponent<UnityEngine.UI.Button>();
                    Assert.IsTrue(button.interactable);
                    button.onClick.Invoke();
                }

                view.Configure(s, null, false);
                view.Show();
                SelectFirstStock();
                StringAssert.Contains("确认支付 ¥4", view.feedbackText.text);
                view.closeButton.onClick.Invoke();
                Assert.AreEqual(20, s.playerState.money);
                Assert.AreEqual(50, s.playerState.energy);

                view.Show();
                Assert.IsEmpty(view.feedbackText.text);
                SelectFirstStock();
                Assert.AreEqual(20, s.playerState.money);
                Assert.AreEqual(50, s.playerState.energy);
                SelectFirstStock();
                StringAssert.Contains("支付 ¥4", view.feedbackText.text);
                Assert.AreEqual(16, s.playerState.money);
                Assert.AreEqual(60, s.playerState.energy);

                view.Configure(s, null, true);
                Assert.IsEmpty(view.feedbackText.text);
                SelectFirstStock();
                StringAssert.Contains("确认支付 ¥9", view.feedbackText.text);
                Assert.AreEqual(16, s.playerState.money);
                Assert.IsFalse(CampusWeekEconomy.OwnsWorkbook(s));
                SelectFirstStock();
                Assert.IsTrue(CampusWeekEconomy.OwnsWorkbook(s));
                Assert.AreEqual(7, s.playerState.money);
                Assert.AreEqual(TimePeriod.Afternoon, s.timeActionState.currentPeriod);
            }
            finally { Object.DestroyImmediate(canvas); }
        }

        [Test]
        public void NewWeekRejectsLegacyStockAndCards_OnlySellsAfterSchool()
        {
            var s=Week(100); var shop=new ShopPurchaseService();
            var card=ScriptableObject.CreateInstance<CardData>(); card.cardId="test_shop_control";
            var oldItem=ScriptableObject.CreateInstance<ItemData>(); oldItem.itemId="test_legacy_supply"; oldItem.price=5;
            try {
                Assert.False(shop.TryPurchaseCard(card,s).success); Assert.False(shop.TryPurchase(oldItem,s).success);
                s.timeActionState.currentPeriod=TimePeriod.Evening;
                Assert.False(shop.TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Snack),s).success);
                Assert.AreEqual(100,s.playerState.money); Assert.IsEmpty(s.deckState.masterDeck); Assert.IsEmpty(s.itemInventory.ownedItems);
                s.ClearStoryFlag(CampusWeekV2.Version); Assert.True(shop.TryPurchaseCard(card,s).success);
                Assert.AreEqual(1,s.deckState.masterDeck.Count);
            } finally {Object.DestroyImmediate(card);Object.DestroyImmediate(oldItem);}
        }
    }
}
