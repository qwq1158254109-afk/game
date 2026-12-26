using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class SummerReturnLedgerTests
    {
        const string HomeScene = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";
        GameSessionState session;
        SummerStoryState T => session.summerStory;

        [SetUp]
        public void FreshSummer()
        {
            session = new GameSessionState { runId = "summer-return-ledger" };
            session.SetStoryFlag("summer_home_opening_v1");
            session.locationState.currentLocationId = "location_home";
            SummerStory.SyncClock(session);
        }

        SummerStoryBeat Use(string point, params string[] keys)
        {
            var beat = SummerStory.Interact(session, point);
            foreach (string key in keys)
            {
                CollectionAssert.Contains(beat.choices, key, point + ": " + beat.text);
                beat = SummerStory.Interact(session, point, key);
            }
            return beat;
        }

        void Outside()
        {
            var door = Use("exit_home");
            if (string.IsNullOrEmpty(door.destination))
            {
                CollectionAssert.Contains(door.choices, "out");
                door = SummerStory.Interact(session, "exit_home", "out");
            }
            Assert.AreEqual("park", door.destination);
        }

        void WalkTo(int minute)
        {
            int elapsed = minute - T.minuteOfDay;
            Assert.GreaterOrEqual(elapsed, 0);
            if (elapsed > 0) Assert.IsTrue(SummerStory.TickRoam(session, elapsed * 1.25f));
            Assert.AreEqual(minute, T.minuteOfDay);
        }

        void Back() => Assert.AreEqual("study", Use("summer_home", "goHome").destination);

        // The scene binder supplies this callback only on actual arrival. Physical door,
        // atlas and GUI route are also exercised by the separate PlayMode reviewer.
        string Arrive(string location) =>
            (string)typeof(SummerStory).GetMethod("Arrived", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { T, location });

        void Reload(bool preLedger = false)
        {
            var codec = new SaveGameCodec(new SaveContentResolver());
            var json = JObject.Parse(codec.Encode(codec.Capture(session, HomeScene, 0, null, Vector2.down)));
            if (preLedger) ((JObject)json["summerStory"]).Property("homeReturn")?.Remove();
            session = codec.Decode(json.ToString()).Session;
            SummerStory.SyncClock(session);
        }

        [Test]
        public void LateTwiceOneDay_ReportedEarlyTwiceNextDay_ChangesDebtOncePerDay()
        {
            Outside(); WalkTo(19 * 60 + 10); Back();
            Assert.AreEqual(1, T.lateReturns); Assert.IsTrue(T.lateHome);
            Assert.That(Arrive("location_home"), Does.Contain("先告诉我"));
            Assert.IsNull(Arrive("location_home"));
            Outside(); WalkTo(19 * 60 + 20); Back();
            Assert.AreEqual(1, T.lateReturns);
            Reload();
            Assert.IsNull(Arrive("location_home"), "loading at home is not a newly witnessed arrival");
            Use("rest", "advance");
            Assert.That(Use("family").text, Does.Not.Contain("先告诉我"), "yesterday's reaction isn't today's");
            Use("family", "famTell");
            Outside(); WalkTo(9 * 60 + 10); Back();
            Assert.AreEqual(0, T.lateReturns); Assert.IsTrue(T.keptPromise);
            Reload(); Outside(); WalkTo(9 * 60 + 20); Back();
            Assert.AreEqual(0, T.lateReturns);
        }

        [Test]
        public void EarlyReturnThenLate_UsesFinalOutcome_DoesNotBankCreditAcrossReload()
        {
            // Two real previous late days put today's promise at 19:00, not 20:00.
            for (int day = 1; day <= 2; day++)
            {
                Outside(); WalkTo(19 * 60 + 5); Back();
                Use("rest", "advance");
            }
            Assert.AreEqual(2, T.lateReturns);
            Assert.That(Use("family", "famTell").text, Does.Contain("七点"));
            Outside(); WalkTo(16 * 60); Back();
            Assert.AreEqual(1, T.lateReturns);
            Reload(); Outside(); WalkTo(18 * 60); Back();
            Assert.AreEqual(1, T.lateReturns, "a second early return cannot pay another day's debt");
            Outside(); WalkTo(19 * 60 + 1);
            Assert.That(Arrive("location_home"), Does.Contain("又热了一回"));
            Assert.AreEqual(3, T.lateReturns, "one final late day, on top of two earlier late days");
            Assert.IsTrue(T.lateHome);
            Assert.IsFalse(T.keptPromise, "the provisional early return was not a final fulfilled promise");
            Assert.IsNull(Arrive("location_home"));
        }

        [Test]
        public void AtlasAndRoomBindingWithoutGoingOutside_DoNotCountOrRepeat()
        {
            Assert.IsNull(Arrive("location_home"));
            WalkTo(19 * 60 + 10);
            Assert.IsNull(Arrive("location_home"));
            Assert.IsNull(T.homeReturn);
            Assert.IsNull(Arrive("location_park"));
            Assert.That(Arrive("location_home"), Does.Contain("先告诉我"));
            Assert.IsNull(Arrive("location_home"));
            Assert.AreEqual(1, T.lateReturns);
        }

        [Test]
        public void LegacyAlreadyReturnedAtHome_DoesNotInventASecondLateDay()
        {
            Outside(); WalkTo(19 * 60 + 10); Back();
            Reload(preLedger: true);
            Assert.IsNull(Arrive("location_home"));
            Assert.AreEqual(1, T.lateReturns);
            Outside(); WalkTo(19 * 60 + 20); Back();
            Assert.AreEqual(1, T.lateReturns);
            Assert.IsTrue(T.lateHome);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void BothDuskActivitiesExplainTheActualDeadlineBeforeCommitting(bool truck, bool toldMother)
        {
            Use("summer_shop", "askTruck");
            Use("summer_girl", "tell", "promise");
            Use("rest", "advance"); Use("rest", "advance");
            if (toldMother) Use("family", "famTell");
            Outside();
            SummerStoryBeat preview;
            if (truck) preview = Use("summer_girl", "watch");
            else { Use("summer_ball", "field"); preview = Use("summer_lot", "field"); }
            string action = truck ? "wait" : "test";
            CollectionAssert.Contains(preview.choices, action);
            Assert.That(preview.text, Does.Contain("19:00"));
            Assert.That(preview.text, Does.Contain(toldMother ? "20:00" : "再往家走就晚了"));
            Assert.AreEqual(15 * 60, T.minuteOfDay, "the preview must not spend time");
            SummerStory.Interact(session, truck ? "summer_girl" : "summer_lot", action);
            WalkTo(19 * 60 + 1); Back();
            Assert.AreEqual(!toldMother, T.lateHome);
        }
    }
}
