using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    // Exercise the same action keys the scene offers; a calendar-only route is the control.
    public sealed class SummerPicnicDiscoveryTests
    {
        const string Bench = "summer_picnic", Shed = "summer_shed";
        GameSessionState s;
        SummerStoryState T => s.summerStory;

        SummerStoryBeat At(string id, params string[] choices)
        {
            var b = SummerStory.Interact(s, id);
            foreach (var key in choices)
            {
                Assert.AreEqual(b.options.Length, b.choices.Length);
                Assert.LessOrEqual(b.choices.Length, 4);
                CollectionAssert.Contains(b.choices, key, id + ": " + b.text);
                b = SummerStory.Interact(s, id, key);
            }
            return b;
        }

        void Start(string sky)
        {
            s = new GameSessionState();
            s.SetStoryFlag("summer_home_opening_v1");
            T.sundaySky = sky;
            while (T.day < 5) At("rest", "advance");
        }

        void GoToRoof(string entry = "summer_shelter")
        {
            Assert.AreEqual("park", At("exit_home").destination);
            Assert.AreEqual(entry == "summer_shelter" ? "park_picnic" : "park_bike", At(entry).destination);
        }

        void Reload() => s.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(JsonConvert.SerializeObject(T));

        List<string> CompositionMenu()
        {
            while (T.day < 7) At("rest", "advance");
            var b = At("desk", "endEssay", "endPage0");
            var lines = new List<string>();
            for (int n = 0; n < 32; ++n)
            {
                for (int i = 0; i < b.choices.Length; ++i)
                    if (b.choices[i].StartsWith("endWrite")) lines.Add(b.options[i]);
                var next = b.choices.FirstOrDefault(k => k.StartsWith("endPage"));
                if (next == null || next == "endPage0") return lines;
                b = SummerStory.Interact(s, "desk", next);
            }
            Assert.Fail("Composition page loop never closed");
            return lines;
        }

        void NoAttendance()
        {
            Assert.IsFalse(T.invited || T.joinedPlan || T.seatWaited || T.attendedMeal || T.leftEarly ||
                T.delivered || T.sentWord || T.sawLatch || T.photoTaken || T.sandwichesMade ||
                T.learnedRainCare || T.benchUsedTeam || T.benchUsedFeature || T.shadowRabbit);
            Assert.IsEmpty(T.explorationUses);
        }

        [TestCase("clear", "sun")]
        [TestCase("wind", "wind")]
        [TestCase("shower", "rain")]
        [TestCase("storm", "storm")]
        public void UninvitedObserverSeesWeatherButDoesNotAcquireAnotherChildsStory(string sky, string moment)
        {
            Start(sky);
            var absentEssay = CompositionMenu();
            Start(sky);
            StringAssert.DoesNotContain("野餐", SummerStory.SundayHint(T));
            GoToRoof();
            T.minuteOfDay = 12 * 60 + 5;
            Assert.IsFalse(T.noticedSundayTable, "Walking into the area alone is not witnessing lunch.");
            int time = T.minuteOfDay, energy = s.playerState.energy;
            string methods = JsonConvert.SerializeObject(s.summerChallenge);
            At(Bench, "watchPicnic", "later");
            Reload();
            Assert.AreEqual(time, T.minuteOfDay);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(moment, T.sundayWitness);
            Assert.AreEqual(methods, JsonConvert.SerializeObject(s.summerChallenge));
            StringAssert.Contains("廊柱旁", SummerStory.Journal(s));
            NoAttendance();
            CollectionAssert.AreEqual(absentEssay, CompositionMenu(), "Watching must not create a participation essay.");
            Assert.IsTrue(T.groupPicnicHeld);
            NoAttendance();
        }

        [TestCase("clear", "sit")]
        [TestCase("shower", "sit")]
        [TestCase("storm", "askHost")]
        public void MeetingAtBenchCanLeadToARealMealWithoutASaturdayPromise(string sky, string choice)
        {
            Start(sky);
            GoToRoof();
            T.minuteOfDay = 12 * 60;
            if (choice == "askHost") At(Bench, "askPicnic", choice, "indoor", "rabbit");
            else if (sky == "shower") At(Bench, "askPicnic", choice, "saveBook", "stay");
            else At(Bench, "askPicnic", choice);
            Assert.IsTrue(T.attendedMeal);
            Assert.IsFalse(T.invited || T.joinedPlan || T.seatWaited || T.sentWord);
            Assert.AreEqual(16 * 60, T.minuteOfDay);
            Assert.AreEqual(sky == "storm", T.indoorMeal);
            Assert.AreEqual(sky == "shower", T.wetLunch);
            Reload();
            CollectionAssert.DoesNotContain(At(Bench).choices, "askPicnic");
        }

        [Test]
        public void AfterCutoffYouCanWatchButCannotBuyIntoLunchAndAfterClosingOnlyTheTraceRemains()
        {
            Start("clear");
            GoToRoof();
            T.minuteOfDay = 14 * 60 + 1;
            var b = At(Bench);
            CollectionAssert.Contains(b.choices, "watchPicnic");
            CollectionAssert.DoesNotContain(b.choices, "askPicnic");
            CollectionAssert.DoesNotContain(b.choices, "seat");
            CollectionAssert.DoesNotContain(At(Bench, "watchPicnic").choices, "askPicnic");
            T.minuteOfDay = 16 * 60;
            b = At(Bench);
            CollectionAssert.DoesNotContain(b.choices, "watchPicnic");
            CollectionAssert.Contains(b.choices, "readPicnicTrace");
            Assert.IsFalse(T.readSundayTrace);
            At(Bench, "readPicnicTrace");
            Assert.IsTrue(T.readSundayTrace);
            NoAttendance();
        }

        [TestCase("clear")]
        [TestCase("storm")]
        public void TheGroupContinuesOffscreenButOnlyInspectingTheTraceMakesItKnown(string sky)
        {
            Start(sky);
            At("rest", "advance");
            Assert.IsTrue(T.groupPicnicHeld);
            Assert.IsFalse(T.noticedSundayTable || T.readSundayTrace);
            Assert.IsEmpty(SummerStory.SundayRecord(T));
            GoToRoof();
            var b = At(Bench);
            CollectionAssert.Contains(b.choices, "readPicnicTrace");
            Assert.IsFalse(T.readSundayTrace);
            At(Bench, "readPicnicTrace");
            string record = SummerStory.SundayRecord(T);
            StringAssert.Contains("收摊后", record);
            StringAssert.DoesNotContain("廊柱旁", record);
            Reload();
            Assert.AreEqual(record, SummerStory.SundayRecord(T));
            var words = new List<string>();
            SummerStory.AddWeatherPages(T, words);
            Assert.IsEmpty(words);
            NoAttendance();
        }

        [Test]
        public void IfTheHostAgreesToPostponeThereIsNoImaginaryMealOrLeftover()
        {
            Start("storm");
            GoToRoof();
            At(Bench, "askPicnic", "postpone");
            Assert.IsTrue(T.picnicPostponed);
            At("rest", "advance");
            Assert.IsFalse(T.groupPicnicHeld || T.attendedMeal || T.seatWaited);
            GoToRoof();
            CollectionAssert.DoesNotContain(At(Bench).choices, "readPicnicTrace");
        }

        [TestCase(Bench)]
        [TestCase(Shed)]
        public void OnlyARealTimedRoofWaitThatCrossesCurfewCanExcuseItsOwnTrip(string roof)
        {
            Start("");   // Legacy day-long rain; modern forecasts all clear before curfew.
            GoToRoof("summer_bike");
            At(Shed, "startWheel", "check");
            T.minuteOfDay = 18 * 60 + 55;
            var b = At(roof, "waitRoofHome");
            Assert.AreEqual("study", b.destination);
            Assert.AreEqual(19 * 60 + 10, T.minuteOfDay);
            Assert.AreEqual(18 * 60 + 55, T.actualRoofWaitFrom);
            Assert.AreEqual(T.minuteOfDay, T.actualRoofWaitUntil);
            Assert.IsTrue(T.shelteredLate);
            Assert.IsFalse(T.lateHome);
            Reload();
            GoToRoof();
            T.minuteOfDay = 21 * 60 + 30;
            At("summer_home", "goHome");
            Assert.IsFalse(T.shelteredLate, "The old wait cannot excuse a different trip.");
            Assert.IsTrue(T.lateHome);
        }

        [Test]
        public void ModernRainClearsAtFiveAndCannotExcuseANineThirtyReturn()
        {
            Start("shower");
            GoToRoof();
            T.minuteOfDay = 16 * 60 + 55;
            At(Bench, "waitRoofHome");
            Assert.AreEqual(17 * 60, T.minuteOfDay);
            Assert.IsFalse(T.shelteredLate);
            GoToRoof();
            T.minuteOfDay = 21 * 60 + 30;
            CollectionAssert.DoesNotContain(At(Bench).choices, "waitRoofHome");
            At("summer_home", "goHome");
            Assert.IsTrue(T.lateHome);
            Assert.IsFalse(T.shelteredLate);
        }
    }
}
