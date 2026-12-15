using NUnit.Framework;
using StudentGrowth;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class ItemEffectResolverTests
    {
        private ItemEffectResolver itemEffectResolver;

        [SetUp]
        public void SetUp()
        {
            itemEffectResolver = new ItemEffectResolver();
        }

        [Test]
        public void ConsumableUseAppliesEffectAndRemovesItem()
        {
            GameSessionState sessionState = new GameSessionState();
            sessionState.playerState.SetStat(PlayerStatKey.Energy, 20);
            ItemData item = CreateItem(ItemType.Consumable, ItemTriggerTiming.OnUse, CardEffectType.GainEnergy, PlayerStatKey.Energy, 15);
            item.canUseInStageScreen = true;
            item.consumedOnUse = true;
            sessionState.itemInventory.AddItem(item);

            ItemUseResult result = itemEffectResolver.UseItem(item, sessionState, inBattle: false);

            Assert.IsTrue(result.success);
            Assert.IsTrue(result.consumed);
            Assert.AreEqual(35, sessionState.playerState.energy);
            Assert.IsFalse(sessionState.itemInventory.ContainsItem(item));
        }

        [Test]
        public void PassiveBattleStartItemAppliesAtBattleStart()
        {
            GameSessionState sessionState = new GameSessionState();
            ChallengeRuntimeState challengeState = new ChallengeRuntimeState();
            ItemData item = CreateItem(ItemType.Passive, ItemTriggerTiming.OnBattleStart, CardEffectType.AddChallengeProgress, PlayerStatKey.Chinese, 10);
            sessionState.itemInventory.AddItem(item);

            int appliedCount = itemEffectResolver.ApplyPassiveItems(ItemTriggerTiming.OnBattleStart, sessionState, challengeState);

            Assert.AreEqual(1, appliedCount);
            Assert.AreEqual(10, challengeState.currentProgress);
        }

        [Test]
        public void PassiveBossStartItemAppliesWhenChallengeStartsAsBoss()
        {
            GameObject gameObject = new GameObject("ItemEffectResolverTests");
            ChallengeController challengeController = gameObject.AddComponent<ChallengeController>();
            GameSessionState sessionState = new GameSessionState();
            ItemData item = CreateItem(ItemType.Passive, ItemTriggerTiming.OnBossStart, CardEffectType.AddChallengeProgress, PlayerStatKey.Chinese, 12);
            sessionState.itemInventory.AddItem(item);
            ChallengeData challengeData = ScriptableObject.CreateInstance<ChallengeData>();
            challengeData.isBoss = true;
            challengeData.targetProgress = 100;
            challengeData.maxTurns = 3;
            challengeData.startingEnergy = 3;
            challengeData.startingHandSize = 0;

            challengeController.SetSessionState(sessionState);
            challengeController.StartChallenge(challengeData);

            Assert.AreEqual(12, challengeController.runtimeState.currentProgress);
            Object.DestroyImmediate(gameObject);
        }

        [Test]
        public void StageOnlyItemsAreCleared()
        {
            GameSessionState sessionState = new GameSessionState();
            ItemData stageOnlyItem = ScriptableObject.CreateInstance<ItemData>();
            stageOnlyItem.itemType = ItemType.StageOnly;
            ItemData passiveItem = ScriptableObject.CreateInstance<ItemData>();
            passiveItem.itemType = ItemType.Passive;
            sessionState.itemInventory.AddItem(stageOnlyItem);
            sessionState.itemInventory.AddItem(passiveItem);

            int removedCount = itemEffectResolver.ClearStageOnlyItems(sessionState);

            Assert.AreEqual(1, removedCount);
            Assert.IsFalse(sessionState.itemInventory.ContainsItem(stageOnlyItem));
            Assert.IsTrue(sessionState.itemInventory.ContainsItem(passiveItem));
        }

        [Test]
        public void StageControllerClearsStageOnlyItemsWhenMovingToNextStage()
        {
            GameObject gameObject = new GameObject("StageOnlyMoveTests");
            StageController stageController = gameObject.AddComponent<StageController>();
            StageData firstStage = ScriptableObject.CreateInstance<StageData>();
            firstStage.stageId = "stage_first";
            firstStage.nextStageId = "stage_second";
            StageData secondStage = ScriptableObject.CreateInstance<StageData>();
            secondStage.stageId = "stage_second";
            stageController.stageSequence.Add(firstStage);
            stageController.stageSequence.Add(secondStage);
            ItemData stageOnlyItem = ScriptableObject.CreateInstance<ItemData>();
            stageOnlyItem.itemType = ItemType.StageOnly;
            stageController.sessionState.itemInventory.AddItem(stageOnlyItem);

            stageController.StartStage(firstStage);
            stageController.MoveToNextStage();

            Assert.AreEqual(secondStage, stageController.sessionState.stageState.currentStage);
            Assert.IsFalse(stageController.sessionState.itemInventory.ContainsItem(stageOnlyItem));
            Object.DestroyImmediate(gameObject);
        }

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(1, false)]
        public void PurchasedSchoolSuppliesOnlyImproveOpeningAndBossPenIsExclusive(int stageIndex, bool boss)
        {
            var session = MvpSampleDataFactory.CreateSessionWithStarterDeck();
            var shop = new ShopPurchaseService();
            var stock = MvpSampleDataFactory.CreateDefaultShopItems();
            var challenge = MvpSampleDataFactory.CreateStoryStageSequence()[stageIndex].bossChallenge;
            challenge.isBoss = boss; // The third case is a comparable ordinary battle, not a change to the stage.
            var empty = BattleCompiler.Prepare(challenge, session.deckState.masterDeck);
            Assert.IsTrue(empty.Success, string.Join("; ", empty.Errors));
            var baseline = new BattleEngine(empty.Definition, session.playerState, "s", "base", new BattleRandom(9));
            var before = baseline.Snapshot();
            foreach (string id in new[] { "item_wrong_book", "item_pencil_case", "item_lucky_pen" })
            {
                var item = stock.Find(i => i.itemId == id);
                Assert.IsTrue(shop.TryPurchase(item, session).success, id);
                session.itemInventory.AddItem(item); // A second copy stays available for a gift.
            }
            Assert.AreEqual(30, session.playerState.money);
            Assert.AreEqual(6, session.itemInventory.ownedItems.Count);

            var prepared = BattleCompiler.Prepare(challenge, session.deckState.masterDeck, passiveItems: session.itemInventory.ownedItems);
            Assert.IsTrue(prepared.Success, string.Join("; ", prepared.Errors));
            var game = new BattleEngine(prepared.Definition, session.playerState, "s", "exam", new BattleRandom(9));
            try
            {
                var opening = game.Snapshot();
                Assert.AreEqual(challenge.startingHandSize, before.InPile(BattlePile.Hand).Count);
                Assert.AreEqual(before.InPile(BattlePile.Hand).Count + 1, opening.InPile(BattlePile.Hand).Count);
                Assert.AreEqual(challenge.startingEnergy, before.Energy);
                Assert.AreEqual(before.Energy + 1, opening.Energy);
                Assert.AreEqual(before.Progress + (boss ? 10 : 0), opening.Progress);
                Assert.IsTrue(game.TryEndTurn(new BattleRequest("s", "exam", opening.Revision, "next")).Accepted);
                Assert.AreEqual(2, game.Snapshot().Turn);
                Assert.AreEqual(challenge.startingEnergy, game.Snapshot().Energy);
                Assert.AreEqual(60, session.playerState.energy);
                Assert.AreEqual(6, session.itemInventory.ownedItems.Count);
            }
            finally { game.Dispose(); baseline.Dispose(); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LegacyBattleUsesTheSameSchoolSuppliesWithoutChangingPlayerEnergy(bool boss)
        {
            var session = MvpSampleDataFactory.CreateSessionWithStarterDeck();
            var stock = MvpSampleDataFactory.CreateDefaultShopItems();
            foreach (string id in new[] { "item_wrong_book", "item_pencil_case", "item_lucky_pen" })
            {
                var item = stock.Find(i => i.itemId == id);
                session.itemInventory.AddItem(item);
                session.itemInventory.AddItem(item);
            }
            var challenge = MvpSampleDataFactory.CreateStoryStageSequence()[1].bossChallenge;
            challenge.isBoss = boss;
            var obj = new GameObject("LegacySchoolSupplies");
            try
            {
                var battle = obj.AddComponent<ChallengeController>();
                battle.SetSessionState(session);
                battle.StartChallenge(challenge);
                Assert.AreEqual(challenge.startingHandSize + 1, session.deckState.hand.Count);
                Assert.AreEqual(challenge.startingEnergy + 1, battle.runtimeState.currentEnergy);
                Assert.AreEqual(boss ? 10 : 0, battle.runtimeState.currentProgress);
                battle.EndTurn();
                Assert.AreEqual(challenge.startingEnergy, battle.runtimeState.currentEnergy);
                Assert.AreEqual(60, session.playerState.energy);
            }
            finally { Object.DestroyImmediate(obj); }
        }

        private static ItemData CreateItem(
            ItemType itemType,
            ItemTriggerTiming triggerTiming,
            CardEffectType effectType,
            PlayerStatKey targetStat,
            int value)
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();
            item.itemType = itemType;
            item.triggerTiming = triggerTiming;
            item.effects.Add(new CardEffectData
            {
                effectType = effectType,
                targetStat = targetStat,
                value = value
            });
            return item;
        }
    }
}
