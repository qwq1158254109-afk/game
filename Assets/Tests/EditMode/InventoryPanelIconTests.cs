using System.Linq;
using NUnit.Framework;
using StudentGrowth;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    /// <summary>
    /// 背包图标链路（2026-10-28）：运行时道具由工厂建，只有 imagePath、icon 恒为 null。
    /// 背包必须自己从 PNG 读图，不能退化成主题兜底图标 —— 用户看到的
    /// 「背包里面的图标还是没有同步」就是同一个道具在商店 / 送礼条是真实图标、
    /// 到背包变成统一木箱 / 卡牌轮廓。
    /// </summary>
    public class InventoryPanelIconTests
    {
        private InventoryPanelView view;

        [TearDown]
        public void Cleanup()
        {
            if (view != null)
            {
                Object.DestroyImmediate(view.gameObject);
                view = null;
            }
        }

        [Test]
        public void RuntimeItemShowsOwnIconInsteadOfThemeFallback()
        {
            GameSessionState session = MvpSampleDataFactory.CreateSessionWithStarterDeck();
            MvpSampleDataFactory.AddDefaultStarterItems(session);

            view = InventoryPanelView.Ensure();
            view.Open(session);

            Image[] icons = view.GetComponentsInChildren<Image>(true)
                .Where(image => image.name == "Icon")
                .ToArray();
            Assert.Greater(icons.Length, 0, "背包格子必须有图标节点");

            Image first = icons.First(image => image.sprite != null);
            UIThemeConfig theme = GameUiStyle.ResolveTheme(null);
            Assert.AreNotEqual(theme.inventoryIcon, first.sprite,
                "第一名道具应显示自己的图标，而不是主题兜底图标（imagePath 没被读取）");
            Assert.AreNotEqual(theme.cardsIcon, first.sprite,
                "第一名道具应显示自己的图标，而不是卡牌兜底图标");
            Assert.AreEqual(Color.white, first.color, "真实图标不应被 itemId 染色（染色只给兜底图标用）");
        }

        [Test]
        public void RuntimeItemsWithDifferentIdsRemainDistinct()
        {
            GameSessionState session = new GameSessionState();
            MvpSampleDataFactory.AddDefaultStarterItems(session);

            ItemData drink = session.itemInventory.ownedItems.Single(item => item.itemId == "item_energy_drink");
            ItemData pen = session.itemInventory.ownedItems.Single(item => item.itemId == "item_lucky_pen");
            session.itemInventory.ownedItems.Reverse();

            Assert.IsTrue(InventoryModel.Drop(session, drink));
            CollectionAssert.AreEqual(new[] { pen }, session.itemInventory.ownedItems,
                "Dropping the drink must leave the pen in the inventory, even when their Unity object names match.");
            Assert.AreEqual(0, InventoryModel.CountOf(session, drink));
        }
    }
}
