using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekPocketNoteTests
    {
        static GameSessionState PreparedDesk()
        {
            var s = new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version); s.SetStoryFlag(CampusWeekV2.Prologue);
            s.SetStoryFlag("campus_week_v2_found_desk");
            s.timeActionState.currentDay = 1; s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            s.playerState.money = 20; s.playerState.maxEnergy = 100; s.playerState.energy = 60;
            s.playerState.confidence = 40; s.playerState.pressure = 20;
            Assert.True(new ShopPurchaseService().TryPurchase(CampusWeekEconomy.Load(CampusWeekEconomy.Workbook),s,true).success);
            Assert.True(CampusWeekV2.TryAdvanceBlock(s,out _));
            return s;
        }

        [Test] public void CraftedNotPurchased_StaleOrClassicCannotProduce_CatalogRoundTrip()
        {
            var s = PreparedDesk();
            var note = CampusWeekEconomy.Load(CampusWeekPocketNote.ItemId);
            Assert.NotNull(note);
            Assert.False(new ShopPurchaseService().TryPurchase(note,s,true).success);
            Assert.AreEqual(11,s.playerState.money); Assert.AreEqual(0,InventoryModel.CountOf(s,note));
            s.ClearStoryFlag(CampusWeekV2.Version);
            Assert.False(CampusWeekPocketNote.TryWrite(s,1,out _)); s.SetStoryFlag(CampusWeekV2.Version);
            Assert.False(CampusWeekPocketNote.TryWrite(s,2,out _)); int budget = CampusWeekV2.FreeLeft(s);
            Assert.True(CampusWeekPocketNote.TryWrite(s,1,out _)); Assert.False(CampusWeekPocketNote.TryWrite(s,1,out _));
            Assert.AreEqual(52,s.playerState.energy); Assert.AreEqual(budget-1,CampusWeekV2.FreeLeft(s));
            Assert.IsEmpty(s.deckState.masterDeck); Assert.False(s.HasStoryFlag("primary_two_numbers_desk_tried"));
            Assert.AreEqual(1,InventoryModel.CountOf(s,note)); Assert.AreEqual(11,s.playerState.money);
            Assert.False(InventoryModel.TryUse(s,note,out _)); Assert.AreEqual(1,InventoryModel.CountOf(s,note));
            var resolver = SaveContentResolver.CreateRuntime();
            StringAssert.StartsWith("asset:",resolver.GetId(note));
            var codec = new SaveGameCodec(resolver);
            var restored = codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity",0,null,Vector2.down))).Session;
            Assert.True(restored.HasStoryFlag(CampusWeekPocketNote.Written));
            Assert.AreEqual(1, InventoryModel.CountOf(restored,note)); Assert.True(CampusWeekV2.TryAdvanceBlock(restored,out _));
            int before = restored.playerState.pressure;
            Assert.True(InventoryModel.TryUse(restored,note,out _));
            Assert.AreEqual(before-4,restored.playerState.pressure); Assert.True(restored.HasStoryFlag(CampusWeekPocketNote.ReadBeforeClass));
            Assert.False(InventoryModel.TryUse(restored,note,out _)); Assert.AreEqual(0,InventoryModel.CountOf(restored,note));
        }

        [Test] public void HoldUntilAfternoon_UsesOtherSide_CappedUseDoesNotWastePage_RealBackpack()
        {
            var s = PreparedDesk(); Assert.True(CampusWeekPocketNote.TryWrite(s,1,out _));
            Assert.True(CampusWeekV2.TryAdvanceBlock(s,out _));
            var note = CampusWeekEconomy.Load(CampusWeekPocketNote.ItemId);
            s.playerState.pressure = 0; Assert.False(InventoryModel.TryUse(s,note,out _));
            Assert.True(CampusWeekV2.TryAdvanceBlock(s,out _));
            int budget = CampusWeekV2.FreeLeft(s);
            s.playerState.confidence=100; Assert.False(InventoryModel.TryUse(s,note,out _)); Assert.AreEqual(1,InventoryModel.CountOf(s,note));
            s.playerState.confidence=99;
            var panel = InventoryPanelView.Ensure();
            try
            {
                panel.Open(s);
                var slot = panel.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Slot1"); slot.onClick.Invoke();
                var use=panel.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Use");
                Assert.True(use.interactable); StringAssert.Contains("记下做对的一步",use.GetComponentInChildren<Text>(true).text);
                use.onClick.Invoke();
                StringAssert.Contains("自信 +1",panel.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Feedback").text);
                Assert.True(s.HasStoryFlag(CampusWeekPocketNote.WroteAfterClass)); Assert.False(s.HasStoryFlag(CampusWeekPocketNote.ReadBeforeClass));
                Assert.AreEqual(100,s.playerState.confidence); Assert.AreEqual(budget,CampusWeekV2.FreeLeft(s));
                Assert.AreEqual(0,InventoryModel.CountOf(s,note)); Assert.False(InventoryModel.TryUse(s,note,out _));
            }
            finally { panel.GetComponentInChildren<CampusJournalModal>(true).SwitchTo(null); Object.DestroyImmediate(panel.gameObject); }
        }
    }
}
