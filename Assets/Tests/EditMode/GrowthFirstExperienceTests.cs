using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class GrowthFirstExperienceTests
    {
        const string Park = "Assets/Scenes/StudentGrowth/Maps/ParkMapScene.unity";
        const string Shop = "summer_shop", Brick = "summer_brick";

        GameSessionState Fresh()
        {
            var s = new GameSessionState { runId = "growth-first-experience" };
            Assert.IsTrue(SummerHomeOpening.TryBegin(s, "小满"));
            s.locationState.currentLocationId = "location_park";
            return s;
        }

        static void Pick(GameSessionState s, string where, string what)
        {
            Assert.That(SummerStory.Interact(s, where).choices, Does.Contain(what));
            SummerStory.Interact(s, where, what);
        }

        static GameSessionState Reload(GameSessionState s)
        {
            var codec = new SaveGameCodec(new SaveContentResolver());
            return codec.Decode(codec.Encode(codec.Capture(s, Park, 0, null, Vector2.down))).Session;
        }

        [Test] public void ReadingAndWalkingAreNotAcquisitionUntilPlayerRecognisesTurn()
        {
            var s = Fresh();
            Assert.That(SummerStory.Interact(s, Brick).choices, Does.Not.Contain(GrowthFirstExperience.Confirm));
            SummerStory.Interact(s, Brick, GrowthFirstExperience.Confirm);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
            Pick(s, Shop, GrowthFirstExperience.Look);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
            Pick(s, Brick, "later");
            s = Reload(s);
            Assert.IsTrue(s.summerChallenge.noticedStoreSign);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
            Pick(s, Brick, GrowthFirstExperience.Confirm);
            s = Reload(s);
            Assert.IsTrue(GrowthFirstExperience.HasC07(s.summerChallenge));
            StringAssert.Contains("老街", GrowthFirstExperience.SourceText(s.summerChallenge));
            Assert.That(SummerStory.Interact(s, Brick).choices, Does.Not.Contain(GrowthFirstExperience.Confirm));
            Assert.IsFalse(GrowthFirstExperience.RecordOldStreet(s));
            Assert.AreEqual(GrowthFirstExperience.OldStreet, s.summerChallenge.c07FirstSource);
        }

        [Test] public void OldSixAreNotFormalCardsAndLegacySavesDoNotChange()
        {
            var s = new GameSessionState { runId = "growth-old-test" };
            s.SetStoryFlag(SummerHomeOpening.Version);
            s.locationState.currentLocationId = "location_park";
            var old = s.summerChallenge;
            Assert.IsTrue(SummerChallengeRules.Knows(old, GrowthFirstExperience.MethodId));
            Assert.IsTrue(SummerChallengeRules.ValidDeck(old, old.equipped));
            Assert.IsFalse(SummerHomeOpening.TryBegin(s, "小满"));
            Assert.That(SummerStory.Interact(s, Shop).choices, Does.Not.Contain(GrowthFirstExperience.Look));
            var codec = new SaveGameCodec(new SaveContentResolver());
            string previous = codec.Encode(codec.Capture(s, Park, 0, null, Vector2.down));
            foreach (string field in new[] { "growthExperienceVersion", "noticedStoreSign", "c07FirstSource", "sodaDay", "hawDay" })
            {
                // The old save quite literally has no property for any later field.
                string pattern = "\"" + field + "\"\\s*:\\s*(?:0|false|null|\"\")\\s*,";
                previous = System.Text.RegularExpressions.Regex.Replace(previous, pattern, "");
                Assert.That(previous, Does.Not.Contain("\"" + field + "\""));
            }
            s = codec.Decode(previous).Session;
            s = Reload(s);
            Assert.AreEqual(0, s.summerChallenge.growthExperienceVersion);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
        }

        [Test] public void CounterFoodsUseSeparateStockTheirOwnEffectAndRoundTrip()
        {
            var s = Fresh(); s.playerState.energy = 30; s.playerState.mood = 80;
            Assert.IsNull(SummerStory.CounterBlockReason(s, SummerStory.SodaId));
            Assert.AreEqual(6, s.playerState.money, "Browsing is not payment.");
            Assert.IsTrue(SummerStory.TryBuyCounterFood(s, SummerStory.SodaId, out _));
            Assert.AreEqual(4, s.playerState.money); Assert.AreEqual(42, s.playerState.energy);
            Assert.IsFalse(SummerStory.TryBuyCounterFood(s, SummerStory.SodaId, out _));
            Assert.IsTrue(SummerStory.TryBuyCounterFood(s, SummerStory.HawId, out _));
            Assert.AreEqual(83, s.playerState.mood);
            s = Reload(s);
            Assert.IsFalse(SummerStory.TryBuyCounterFood(s, SummerStory.HawId, out _));
            Assert.IsTrue(SummerStory.TryBuyCounterFood(s, SummerStory.IcePopId, out _));
            Assert.AreEqual(2, s.playerState.money);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
            s.summerStory.day=2; s.playerState.money=1;
            Assert.IsFalse(SummerStory.TryBuyCounterFood(s, SummerStory.SodaId, out _));
            Assert.AreEqual(1,s.playerState.money);
            Assert.IsFalse(SummerStory.TryBuyCounterFood(s, "summer_eraser", out _));
            Assert.IsEmpty(s.itemInventory.ownedItems);
        }

        [Test] public void IcePopOnlyDoesNotWriteExperienceEvenAfterLoad()
        {
            var s = Fresh();
            Assert.IsTrue(SummerStory.TryBuyIcePop(s, out _));
            s = Reload(s);
            Assert.AreEqual(5, s.playerState.money);
            Assert.IsFalse(s.summerChallenge.noticedStoreSign);
            Assert.IsFalse(GrowthFirstExperience.HasC07(s.summerChallenge));
        }
    }
}
