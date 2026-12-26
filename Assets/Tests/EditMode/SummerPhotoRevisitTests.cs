using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class SummerPhotoRevisitTests
    {
        GameSessionState s;
        SummerStoryState T => s.summerStory;
        const string Girl = "summer_girl";
        const string Idea = "要是把屋檐单独描在另一张纸上呢";
        const string Sheets = "山尖和屋瓦画在两张纸上";
        const string Home = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";

        [SetUp]
        public void Begin()
        {
            s = new GameSessionState { runId = "summer-photo-revisit" };
            s.SetStoryFlag("summer_home_opening_v1");
            s.locationState.currentLocationId = "location_home";
            SummerStory.SyncClock(s);
        }

        SummerStoryBeat Use(string id, params string[] choices)
        {
            var beat = SummerStory.Interact(s, id);
            foreach (string choice in choices)
            {
                Assert.That(beat.choices, Does.Contain(choice), $"D{T.day} {id}: {beat.text}");
                Assert.LessOrEqual(beat.options.Length, 4);
                beat = SummerStory.Interact(s, id, choice);
            }
            return beat;
        }

        void NewDay() => Assert.AreEqual("study", Use("rest", "advance").destination);
        void LearnAtHome() => Use("family", "famStrip", "famHand", "famAlign");

        void FirstTracing()
        {
            Use("summer_view");
            Use("summer_shop", "askTruck");
            Use(Girl, "tell", "later");
            NewDay();
            Use(Girl, "photo", "photoTools", "traceRidge");
        }

        void Reload()
        {
            var codec = new SaveGameCodec(new SaveContentResolver());
            s = codec.Decode(codec.Encode(codec.Capture(s, Home, 0, null, Vector2.down))).Session;
            SummerStory.SyncClock(s);
        }

        [Test]
        public void SameDayReturnAddsOneLayerAndNothingFromTheUnplayedFuture()
        {
            FirstTracing();
            Assert.That(SummerStory.ExplorationJournal(s), Does.Not.Contain(Idea));
            Assert.That(Use(Girl).choices, Does.Not.Contain("photoTools"));
            Assert.AreEqual("study", Use("summer_home", "goHome").destination);
            LearnAtHome();
            Reload();
            Assert.That(SummerStory.ExplorationJournal(s), Does.Contain(Idea).And.Not.Contain(Sheets));
            Use("exit_home");
            int time = T.minuteOfDay, energy = s.playerState.energy, ap = s.timeActionState.currentActionPoints;
            int count = s.itemInventory.ownedItems.Count;
            string[] held = SummerPossessions.Held(s).Select(i => i.Key).ToArray();
            var feature = s.summerChallenge.learned.Single(m => m.id == "feature");
            var split = s.summerChallenge.learned.Single(m => m.id == "split");
            int originalFeature = feature.Proficiency, originalSplit = split.Proficiency;
            string source = split.source;
            Use(Girl, "photoTools", "later");
            Assert.IsFalse(T.sketchedEave || split.usedOnPhoto);
            var saved = Use(Girl, "photoTools", "addEave");
            CollectionAssert.Contains(saved.choices, "bringAlong");
            Assert.AreEqual(originalFeature, feature.Proficiency);
            Assert.AreEqual(originalSplit + 1, split.Proficiency);
            Assert.AreEqual(source, split.source);
            Assert.IsTrue(feature.usedOnPhoto && split.usedOnPhoto);
            Assert.IsFalse(feature.matchedOutlines || split.matchedOutlines);
            Assert.AreEqual(time, T.minuteOfDay);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(ap, s.timeActionState.currentActionPoints);
            Reload();
            Assert.IsTrue(T.sketchedRidge && T.sketchedEave);
            Assert.IsFalse(T.observedRoof || T.foundTogether || T.printOverlay || T.retakeSeen);
            Assert.That(SummerStory.ExplorationJournal(s), Does.Contain(Sheets).And.Not.Contain(Idea));
            CollectionAssert.AreEquivalent(new[] {"photo_outline:feature", "photo_outline:split"},
                T.explorationUses.Where(x => x.StartsWith("photo_outline:")).ToArray());
            Assert.That(Use(Girl).choices, Does.Not.Contain("photoTools"));
            SummerStory.Interact(s, Girl, "addEave");
            Assert.AreEqual(originalSplit + 1, s.summerChallenge.learned.Single(m => m.id == "split").Proficiency);
            Assert.AreEqual(count, s.itemInventory.ownedItems.Count);
            CollectionAssert.AreEqual(held, SummerPossessions.Held(s).Select(i => i.Key).ToArray());
        }

        [Test]
        public void LaterLoanAllowsNewLayerButCannotRetroactivelyChangeEarlierPhotograph()
        {
            FirstTracing();
            Use(Girl, "bringAlong");
            Use("summer_view", "matchSketch", "againShot");
            Assert.IsTrue(T.foundTogether && T.sketchUsed);
            Assert.IsFalse(T.negativeAligned);
            Assert.AreEqual("study", Use("summer_home", "goHome").destination);
            LearnAtHome();
            // She is still at the viewpoint today, not secretly at the counter.
            Assert.That(Use(Girl).choices ?? new string[0], Does.Not.Contain("photoTools"));
            NewDay(); // fence day: she is waiting for the truck, not carrying the print
            Assert.That(Use(Girl).choices ?? new string[0], Does.Not.Contain("photo"));
            NewDay();
            Assert.That(Use(Girl).choices, Does.Not.Contain("photoTools"));
            Use(Girl, "photo", "photoTools", "addEave");
            Reload();
            Assert.IsTrue(T.sketchedEave);
            Assert.AreEqual(2, T.retakeDay);
            Assert.IsFalse(T.negativeAligned || T.printOverlay || T.retakeSeen);
        }

        [Test]
        public void AfterDinnerAndWithoutAnObservedRidgeTheJournalDoesNotInventAccess()
        {
            LearnAtHome();
            Assert.That(SummerStory.ExplorationJournal(s), Does.Not.Contain(Idea).And.Not.Contain(Sheets));
            FirstTracing();
            T.minuteOfDay = 18 * 60;
            Assert.That(Use(Girl).choices, Does.Not.Contain("photoTools"));
            SummerStory.Interact(s, Girl, "addEave");
            Assert.IsFalse(T.sketchedEave);
            CollectionAssert.DoesNotContain(T.explorationUses, "photo_outline:split");
        }
    }
}
