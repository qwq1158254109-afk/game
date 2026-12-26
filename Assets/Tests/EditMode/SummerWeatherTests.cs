using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    // Forecast is an input to the fixture, never rerolled by the bench or the calendar.
    public sealed class SummerWeatherTests
    {
        GameSessionState state;
        SummerStoryState T => state.summerStory;
        const string Bench = "summer_picnic";

        SummerStoryBeat At(string id, params string[] choices)
        {
            var b = SummerStory.Interact(state, id);
            foreach (string key in choices)
            {
                Assert.AreEqual(b.options.Length, b.choices.Length, id);
                Assert.LessOrEqual(b.choices.Length, 4, id);
                CollectionAssert.Contains(b.choices, key, id + ": " + b.text);
                b = SummerStory.Interact(state, id, key);
            }
            return b;
        }

        void Sunday(string sky, params string[] plan)
        {
            state = new GameSessionState();
            state.SetStoryFlag("summer_home_opening_v1");
            T.sundaySky = sky;
            for (int d = 1; d < 4; d++) At("rest", "advance");
            if (plan.Length > 0) At("desk", plan);
            At("rest", "advance");
            Assert.AreEqual(5, T.day);
        }

        void Reload()
        {
            state.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(JsonConvert.SerializeObject(T));
            state.summerChallenge = JsonConvert.DeserializeObject<SummerChallengeState>(JsonConvert.SerializeObject(state.summerChallenge));
        }

        [Test]
        public void SundaySkySurvivesReloadAndChangingPlans()
        {
            var t = new SummerStoryState();
            SummerStory.RollForecast(t);
            CollectionAssert.Contains(new[] { "shower", "storm", "wind", "clear" }, t.sundaySky);
            string sky = t.sundaySky;
            Sunday(sky, "rainInvite", "rainJoin");
            Reload();
            SummerStory.RollForecast(T);
            Assert.AreEqual(sky, T.sundaySky);
            At(Bench, "word");
            Assert.AreEqual(sky, T.sundaySky);
            T.minuteOfDay = 12 * 60;
            Assert.AreEqual(sky == "shower" || sky == "storm", SummerStory.IsWet(T));
            Assert.IsEmpty(T.rain, "Environment is not an activity.");
            T.minuteOfDay = 14 * 60 + 1;
            CollectionAssert.DoesNotContain(At(Bench).choices, "seat");
            CollectionAssert.DoesNotContain(At("summer_shed").choices, "startWheel");
            T.minuteOfDay = 17 * 60;
            Assert.IsFalse(SummerStory.IsWet(T));
        }

        [Test]
        public void DryPicnicDoesNotGiveRainMemories()
        {
            Sunday("clear", "rainInvite", "rainJoin");
            var b = At(Bench, "seat");
            CollectionAssert.DoesNotContain(b.choices, "indoor");
            At(Bench, "seat", "nearPaper", "sit");
            Assert.IsTrue(T.attendedMeal && T.satByComic);
            Assert.IsFalse(T.wetLunch || T.wetComic || T.sawLatch || T.indoorMeal || SummerStory.IsWet(T));
            StringAssert.DoesNotContain("雨", SummerStory.SundayRecord(T));
            CollectionAssert.DoesNotContain(At(Bench).choices, "sit");
            CollectionAssert.DoesNotContain(At("summer_shed").choices, "startWheel");
        }

        [Test]
        public void WindRewardsArrivingBeforeNoon()
        {
            Sunday("wind", "rainInvite");
            At(Bench, "seat", "pinPage");
            Assert.IsTrue(T.paperPinned && !T.attendedMeal);
            Reload();
            At(Bench, "seat", "sit");
            Assert.IsTrue(T.attendedMeal && !T.pageBlown);
            Sunday("wind", "rainInvite");
            T.minuteOfDay = 12 * 60;
            CollectionAssert.DoesNotContain(At(Bench, "seat").choices, "pinPage");
            At(Bench, "seat", "sit");
            Assert.IsTrue(T.pageBlown && !T.wetComic);
        }

        [Test]
        public void StormMovesOrPostponesWithConsentAndLeavesAnotherAfternoonFree()
        {
            Sunday("storm", "rainInvite", "rainJoin");
            CollectionAssert.DoesNotContain(At(Bench, "seat").choices, "sit");
            At(Bench, "seat", "postpone");
            Assert.IsTrue(T.picnicPostponed && !T.attendedMeal && !T.indoorMeal);
            Reload();
            CollectionAssert.DoesNotContain(At(Bench).choices, "seat");
            At("summer_shed", "startWheel", "check");
            Assert.IsTrue(T.wheelFixed && !T.sawLatch);
            At("rest", "advance");
            Assert.IsFalse(T.seatWaited);
            Sunday("storm", "rainInvite", "rainJoin");
            At(Bench, "seat", "indoor", "rabbit");
            Assert.IsTrue(T.indoorMeal && T.attendedMeal && T.shadowRabbit);
            Assert.IsFalse(T.dismissedLunch || T.wetLunch || T.wetComic || T.photoTaken);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void OnlyAnUnreleasedPromiseLeavesSomeoneWaiting(bool promise, bool tellHer)
        {
            if (promise) Sunday("clear", "rainInvite", "rainCloth", "rainInvite", "rainJoin");
            else Sunday("clear", "rainInvite", "rainCloth");
            At(Bench, "hand", tellHer ? "word" : "later");
            At("rest", "advance");
            Assert.IsTrue(T.delivered && !T.attendedMeal && !T.leftEarly);
            Assert.AreEqual(promise && !tellHer, T.seatWaited);
            Assert.IsFalse(T.sawLatch || T.wetComic || T.photoTaken);
            At("rest", "advance");
            StringAssert.Contains(tellHer ? "说过" : promise ? "等" : "桌布", At(Bench).text);
        }

        [Test]
        public void WithoutAnInvitationNoPicnicIsSuggestedOrWritten()
        {
            Sunday("shower");
            CollectionAssert.DoesNotContain(At(Bench).choices, "seat");
            StringAssert.DoesNotContain("野餐", SummerStory.SundayHint(T));
            At("desk", "rainOffer", "rainStay", "rainRead");
            At("rest", "advance");
            Assert.IsTrue(T.listeningToRain);
            Assert.IsFalse(T.seatWaited || T.sawLatch || T.sandwichesMade);
            var pages = new List<string>();
            SummerStory.AddWeatherPages(T, pages);
            Assert.IsFalse(pages.Any(p => p.Contains("野餐") || p.Contains("饭盒")));
        }

        [Test]
        public void AShowerCanBeHandledWithoutAnEquippedDeckAndCannotBeReplayed()
        {
            Sunday("shower", "rainInvite", "rainPrep");
            At("desk", "rainPrepMore", "rainPack");
            Assert.IsFalse(SummerChallenge.Equipped(state, "team"));
            var preview = At(Bench, "seat", "sit", "together");
            CollectionAssert.Contains(preview.choices, "bothEnds");
            Assert.IsFalse(T.benchUsedFeature || T.benchUsedTeam || T.attendedMeal);
            int at = T.minuteOfDay;
            Reload();
            int energy = state.playerState.energy;
            At(Bench, "together", "bothEnds");
            Assert.AreEqual(at, T.minuteOfDay, "No extra time spent on cards.");
            Assert.AreEqual(energy, state.playerState.energy, "The card combination is free.");
            At(Bench, "stay");
            Assert.AreEqual(16 * 60, T.minuteOfDay, "Finishing the meal, not playing cards, uses the rest of the afternoon.");
            Assert.AreEqual(energy - 12, state.playerState.energy);
            Assert.IsTrue(T.benchUsedFeature && T.benchUsedTeam && T.attendedMeal && T.movedParcel && T.movedBook);
            Assert.IsFalse(T.wetLunch || T.wetComic || T.sawLatch);
            Assert.IsEmpty(T.pendingChallenge);
            Reload();
            CollectionAssert.DoesNotContain(At(Bench).choices, "together");
            SummerStory.Interact(state, Bench, "saveBook");
            Assert.IsFalse(T.wetLunch);
        }

        [Test]
        public void LeavingAfterOneRescueKeepsOnlyThatLoss()
        {
            Sunday("shower", "rainInvite", "rainJoin");
            At(Bench, "seat", "sit", "saveLunch", "early");
            Assert.IsTrue(T.leftEarly && T.wetComic && !T.wetLunch && !T.attendedMeal);
            At("rest", "advance");
            Assert.IsFalse(T.seatWaited || T.sawLatch || T.dismissedLunch);
            Assert.IsTrue(T.learnedRainCare);
            CollectionAssert.DoesNotContain(At(Bench).choices, "stay");
        }
    }
}
