using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    // Public commands only. Reload round-trips the actual summer save contract in
    // memory; the matching PlayMode routes exercise a separate batch-only disk slot.
    public sealed class SummerExplorationTests
    {
        GameSessionState s;
        SummerStoryState T => s.summerStory;
        const string Home = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";

        [SetUp]
        public void OpenSummer()
        {
            s = new GameSessionState { runId = "summer-exploration-test" };
            s.SetStoryFlag("summer_home_opening_v1");
            s.locationState.currentLocationId = "location_home";
            s.playerState.money = 6;
            SummerStory.SyncClock(s);
        }

        SummerStoryBeat Use(string id, params string[] choices)
        {
            var beat = SummerStory.Interact(s, id);
            foreach (string choice in choices)
            {
                Assert.That(beat.choices, Does.Contain(choice), $"D{T.day} {id}: {beat.text}");
                Assert.AreEqual(beat.choices.Length, beat.options.Length);
                Assert.LessOrEqual(beat.options.Length, 4);
                beat = SummerStory.Interact(s, id, choice);
            }
            return beat;
        }

        void UntilDay(int day)
        {
            while (T.day < day)
            {
                int before = T.day;
                Assert.AreEqual("study", Use("rest", "advance").destination);
                Assert.AreEqual(before + 1, T.day);
            }
        }

        void Reload()
        {
            var codec = new SaveGameCodec(new SaveContentResolver());
            s = codec.Decode(codec.Encode(codec.Capture(s, Home, 0, null, Vector2.down))).Session;
            SummerStory.SyncClock(s);
        }

        [Test]
        public void FirstDayCanBeSkippedWithoutBorrowingOtherPeoplesMemories()
        {
            Use("desk", "other", "next", "advance");
            Reload();
            Assert.AreEqual(2, T.day);
            Assert.That(Use("desk", "air").choices, Does.Not.Contain("airRecall"));
            Assert.That(Use("desk", "other").choices, Does.Not.Contain("bookContinue"));
            UntilDay(7);
            Use("desk", "endEssay", "endEmpty");
            Assert.AreEqual(8, T.day);
            Assert.IsFalse(T.wentOut || T.metGirl || T.metBoy || T.metComic || T.invited || T.invitedToHill);
            Assert.IsFalse(T.attendedMeal || T.oldPhotoSeen || T.gotShot || T.sawPrint || T.knowsStone);
            Assert.IsEmpty(T.essay);
            Assert.IsEmpty(T.letter);
            Assert.IsEmpty(T.answer);
            Assert.IsEmpty(s.summerChallenge.learned);
        }

        [Test]
        public void WalkingAcrossARealSaveConsumesNeitherEnergyNorActionPoints()
        {
            int energy = s.playerState.energy, actions = s.timeActionState.currentActionPoints;
            int first = T.minuteOfDay;
            Assert.IsFalse(SummerStory.TickRoam(s, .75f));
            Reload();
            Assert.IsTrue(SummerStory.TickRoam(s, .5f));
            Assert.AreEqual(first + 1, T.minuteOfDay);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(actions, s.timeActionState.currentActionPoints);
            Assert.AreEqual(1, T.day);
        }

        [Test]
        public void AConversationAndAnUnacceptedOfferDoNotUseTheEvening()
        {
            UntilDay(3);
            s.playerState.energy = 0;
            int before = T.minuteOfDay;
            Use("summer_shop", "askTruck");
            Use("summer_girl", "tell", "watch", "later");
            Assert.IsEmpty(T.dusk);
            Assert.IsFalse(T.waitPromise || T.waitedTogether || T.gotShot);
            Assert.AreEqual(before, T.minuteOfDay);
            Assert.AreEqual(0, s.playerState.energy);
            Assert.AreEqual(6, s.playerState.money);
            UntilDay(4);
            Assert.IsFalse(T.waitedInVain);
        }

        [TestCase("untouched", false, false)]
        [TestCase("later", false, false)]
        [TestCase("declineWatch", false, false)]
        [TestCase("promise", false, true)]
        [TestCase("promise", true, false)]
        public void OnlyAnUncancelledAcceptedPromiseCanLeaveSomeoneWaiting(string reply, bool cancel, bool missed)
        {
            if (reply != "untouched")
            {
                Use("summer_shop", "askTruck");
                Use("summer_girl", "tell", reply);
            }
            if (cancel) Use("summer_girl", "cancelLookout");
            UntilDay(2);
            Reload();
            Assert.AreEqual(reply == "declineWatch", T.declinedWatch);
            Assert.AreEqual(cancel, T.relayedChange);
            Assert.AreEqual(missed, T.waitPromise);
            UntilDay(4);
            Assert.AreEqual(missed, T.waitedInVain);
            Assert.IsFalse(T.waitedTogether || T.gotShot);
        }

        [Test]
        public void OnlyARealTipUnlocksAnEarlierPhotoButNotTheCompanionOrThePrint()
        {
            Use("summer_shop", "askTruck");
            UntilDay(2);
            Assert.That(Use("summer_girl").choices, Does.Not.Contain("photo"));
            OpenSummer();
            Use("summer_shop", "askTruck");
            Use("summer_girl", "tell", "later");
            UntilDay(2);
            Reload();
            Use("summer_girl", "photo", "roof");
            Assert.AreEqual(2, T.borrowedDay);
            Assert.IsTrue(T.observedRoof);
            Assert.IsFalse(T.foundTogether || T.gotShot || T.waitPromise || T.sawPrint);
        }

        [TestCase("handBall")]
        [TestCase("callRound")]
        public void ReturningTheStrayBallIsNotAPlayedMatch(string mode)
        {
            s.playerState.energy = 0;
            Use("summer_ball", "returnBall", mode);
            Assert.IsFalse(T.kicked || T.disputed || T.drewLine || T.fieldTested);
            Assert.IsTrue(mode == "handBall" ? T.returnedByHand : T.ballRetrieved && !T.returnedByHand);
            Assert.AreEqual(0, s.playerState.energy);
        }

        [Test]
        public void OrdinaryReadingNeedsRecoveryAndActuallyResumesOnAnotherDay()
        {
            s.playerState.energy = 0;
            int before = T.minuteOfDay;
            var blocked = Use("desk", "other", "readBook");
            Assert.That(blocked.choices, Does.Contain("nap"));
            Assert.AreEqual(0, T.readingDay);
            Assert.AreEqual(before, T.minuteOfDay);
            Assert.AreEqual(0, T.capLossTomorrow);
            SummerStory.Interact(s, "desk", "nap");
            Assert.AreEqual(before + 45, T.minuteOfDay);
            Assert.AreEqual(18, s.playerState.energy);
            Use("desk", "other", "readBook");
            Assert.AreEqual(before + 80, T.minuteOfDay);
            Assert.AreEqual(10, s.playerState.energy);
            Assert.AreEqual(1, T.readingDay);
            UntilDay(2);
            Reload();
            Use("desk", "other", "bookContinue");
            Assert.IsTrue(T.readOn);
        }

        [Test]
        public void OnlyConfirmedOverdraftMayCommitDuskAndThePenaltyLastsOneDay()
        {
            Use("summer_shop", "askTruck");
            Use("summer_girl", "tell", "promise");
            UntilDay(3);
            s.playerState.energy = 0;
            int before = T.minuteOfDay;
            var offer = Use("summer_girl", "watch", "wait");
            Assert.That(offer.choices, Does.Contain("over:wait"));
            Assert.AreEqual(before, T.minuteOfDay);
            Assert.AreEqual(0, T.capLossTomorrow);
            Assert.IsFalse(T.waitedTogether || T.gotShot);
            var shot = SummerStory.Interact(s, "summer_girl", "over:wait");
            Assert.AreEqual("truck", T.dusk);
            Assert.AreEqual(19 * 60, T.minuteOfDay);
            Assert.AreEqual(12, T.capLossTomorrow);
            Assert.IsTrue(T.waitedTogether);
            Assert.IsFalse(T.gotShot);
            Assert.AreEqual(0, s.playerState.energy);
            Assert.That(shot.choices, Does.Contain("shutter"));
            SummerStory.Interact(s, "summer_girl", "shutter");
            Assert.IsTrue(T.gotShot);
            Assert.IsFalse(T.sawPrint);
            Reload();
            UntilDay(4);
            Assert.AreEqual(12, T.capLossToday);
            Assert.AreEqual(0, T.capLossTomorrow);
            Assert.IsFalse(T.waitedInVain);
            UntilDay(5);
            Assert.AreEqual(0, T.capLossToday);
        }

        [Test]
        public void LateArrivalDoesNotStartASecondEvening()
        {
            UntilDay(3);
            Assert.IsTrue(SummerStory.TickRoam(s, 211 * 1.25f));
            Assert.AreEqual(18 * 60 + 31, T.minuteOfDay);
            var girl = Use("summer_girl");
            if (girl.choices.Contains("watch")) girl = SummerStory.Interact(s, "summer_girl", "watch");
            Assert.That(girl.choices, Does.Not.Contain("wait"));
            Assert.IsFalse(T.waitedTogether || T.gotShot);
        }

        [Test]
        public void ExplorationUseIsAtomicAndCannotBeReplayedByReloadingTheMap()
        {
            Assert.IsFalse(SummerStory.CommitExploration(s, "desk_edge", "feature", "team"));
            Assert.IsFalse(SummerStory.CommitExploration(s, "desk_edge", "feature", "feature"));
            Assert.IsEmpty(T.explorationUses, "A rejected combination cannot spend one of the cards.");
            Use("desk", "air", "airNear", "airFly", "airAgain", "airWing", "airLog", "airCompare");
            Assert.IsFalse(SummerChallenge.Equipped(s, "trial"));
            Assert.IsTrue(SummerStory.CommitExploration(s, "desk_edge", "trial", "feature"));
            Reload();
            Assert.IsFalse(SummerStory.CommitExploration(s, "desk_edge", "trial"));
            Assert.IsFalse(SummerStory.CommitExploration(s, "desk_edge", "feature"));
            Assert.AreEqual(2, T.explorationUses.Count);
            Assert.IsTrue(SummerStory.CommitExploration(s, "street_window", "trial"));
            Assert.AreEqual(3, T.explorationUses.Count);
        }

        [TestCase(4, 600)]
        [TestCase(6, 960)]
        public void FixingABikeNotTheSameAsLearningOrHavingRidden(int day, int start)
        {
            T.sundaySky = "clear";
            UntilDay(day);
            T.minuteOfDay = start;
            SummerStory.SyncClock(s);
            int before = s.playerState.energy;
            Assert.IsFalse(SummerStory.CanRideStreet(T, 400, 300));
            Use("summer_shed", "adjustWheel", "check");
            Assert.IsTrue(T.wheelFixed && !T.rideLearned && !T.rodeStreet);
            Assert.IsFalse(SummerStory.CanRideStreet(T, 400, 300));
            Assert.AreEqual(start + 70, T.minuteOfDay);
            Assert.AreEqual(before - 12, s.playerState.energy);
            Reload();
            Use("summer_shed", "rideLesson");
            Reload();
            Assert.IsTrue(T.rideLearned && !T.rodeStreet);
            Assert.IsTrue(SummerStory.CanRideStreet(T, 300, 286));
            Assert.IsTrue(SummerStory.CanRideStreet(T, 675, 311));
            Assert.IsFalse(SummerStory.CanRideStreet(T, 299, 300));
            Assert.IsFalse(SummerStory.CanRideStreet(T, 676, 300));
            Assert.IsFalse(SummerStory.CanRideStreet(T, 500, 285));
            Assert.IsFalse(SummerStory.CanRideStreet(T, 500, 312));
            T.outdoor = true;
            Assert.IsFalse(SummerStory.CanRideStreet(T, 500, 300));
            T.outdoor = false;
            T.minuteOfDay = 1079;
            Assert.IsTrue(SummerStory.CanRideStreet(T, 500, 300));
            T.minuteOfDay++;
            Assert.IsFalse(SummerStory.CanRideStreet(T, 500, 300));
            Assert.AreEqual(before - 12, s.playerState.energy);
        }

        [Test]
        public void PassingTheRepairWindowAllowsALaterRetryWithoutPenalty()
        {
            T.sundaySky = "shower";
            UntilDay(4);
            T.minuteOfDay = 961;
            SummerStory.SyncClock(s);
            int before = s.playerState.energy;
            CollectionAssert.DoesNotContain(Use("summer_shed").choices, "adjustWheel");
            Assert.IsFalse(T.wheelFixed || T.rideLearned || T.rodeStreet);
            Assert.AreEqual(before, s.playerState.energy);
            UntilDay(6);
            Use("summer_shed", "adjustWheel", "check", "rideLesson");
            Assert.IsTrue(SummerStory.CanRideStreet(T, 400, 300));
        }

        [TestCase("clear", true)]
        [TestCase("wind", false)]
        [TestCase("storm", false)]
        [TestCase("shower", false)]
        public void HavingLearnedOnSaturdayDoesNotOverrideSundaysWeather(string sky, bool canRide)
        {
            T.sundaySky = sky;
            UntilDay(4);
            Use("summer_shed", "adjustWheel", "check", "rideLesson");
            UntilDay(5);
            Reload();
            Assert.AreEqual(canRide, SummerStory.CanRideStreet(T, 500, 300));
            Assert.IsFalse(T.rodeStreet || T.attendedMeal);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnOldPhotographCanBeTracedAndActuallyComparedAtTheHill(bool split)
        {
            if (split)
            {
                Use("desk", "other", "family", "famStrip", "famHand", "famAlign");
                Assert.IsTrue(SummerChallenge.Knows(s, "split"));
            }
            Use("summer_view");
            Use("summer_shop", "askTruck");
            Use("summer_girl", "tell", "later");
            UntilDay(2);
            int energy = s.playerState.energy, before = T.minuteOfDay;
            var preview = Use("summer_girl", "photo", "photoTools");
            Assert.AreEqual(split, preview.choices.Contains("traceRoof"));
            CollectionAssert.Contains(preview.choices, "traceRidge");
            Assert.IsFalse(T.sketchedRidge || T.sketchedEave);
            Assert.IsFalse(T.explorationUses?.Contains("photo_outline:feature") == true);
            var invite = SummerStory.Interact(s, "summer_girl", split ? "traceRoof" : "traceRidge");
            CollectionAssert.Contains(invite.choices, "bringAlong");
            SummerStory.Interact(s, "summer_girl", "bringAlong");
            Assert.AreEqual(before, T.minuteOfDay);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.IsTrue(T.sketchedRidge && !T.foundTogether && !T.printOverlay);
            Assert.AreEqual(split, T.sketchedEave);
            Reload();
            var feature = s.summerChallenge.learned.Single(m => m.id == "feature");
            Assert.IsTrue(feature.usedOnPhoto && !feature.matchedOutlines);
            Assert.AreEqual(1, feature.Proficiency);
            Assert.IsFalse(SummerStory.CommitExploration(s, "photo_outline", "feature"));
            Assert.AreEqual(1, feature.Proficiency);
            Use("summer_view", "matchSketch", "againShot");
            Assert.IsTrue(T.foundTogether && T.sketchUsed && !T.gotShot);
            Assert.AreEqual(2, T.retakeDay);
            Assert.AreEqual(split, T.negativeAligned);
            UntilDay(4);
            Reload();
            var print = Use("summer_girl", "retakePrint");
            Assert.AreEqual(split, print.choices.Contains("overlayPrint"));
            if (split) SummerStory.Interact(s, "summer_girl", "overlayPrint");
            Reload();
            Assert.AreEqual(split, T.printOverlay);
            feature = s.summerChallenge.learned.Single(m => m.id == "feature");
            Assert.AreEqual(split, feature.matchedOutlines);
            Assert.AreEqual(1, feature.Proficiency);
            if (split)
            {
                var method = s.summerChallenge.learned.Single(m => m.id == "split");
                Assert.IsTrue(method.usedOnPhoto && method.matchedOutlines);
                CollectionAssert.DoesNotContain(Use("summer_girl").choices, "overlayPrint");
            }
            Assert.IsFalse(T.waitPromise || T.sawPrint || T.attendedMeal);
        }

        [TestCase("storm", 719, false)]
        [TestCase("storm", 720, true)]
        [TestCase("storm", 1019, true)]
        [TestCase("storm", 1020, false)]
        [TestCase("shower", 720, false)]
        [TestCase("clear", 720, false)]
        [TestCase("wind", 720, false)]
        public void OnlyTheSteepRouteClosesDuringAStorm(string weather, int minute, bool closed)
        {
            T.sundaySky = weather;
            UntilDay(5);
            T.minuteOfDay = minute;
            SummerStory.SyncClock(s);
            Assert.AreEqual(closed, SummerStory.SlopeClosed(T));
            var entry = Use("summer_hill");
            Assert.AreEqual(!closed, entry.destination == "park_hill");
            Assert.AreEqual(!closed, T.outdoor);
            if (!closed) Assert.AreEqual("park_lane", Use("summer_lane").destination);
            Assert.AreEqual("park_bike", Use("summer_bike").destination);
            Assert.AreEqual("park_lane", Use("summer_lane").destination);
            Assert.AreEqual("park_picnic", Use("summer_shelter").destination);
            Assert.AreEqual("park_lane", Use("summer_lane").destination);
            Assert.IsFalse(T.attendedMeal || T.leftEarly || T.wheelFixed);
            Assert.AreEqual(minute, T.minuteOfDay);
        }

        [Test]
        public void PlayerAlreadyOnTheHillAtNoonCanWalkBackInTheStorm()
        {
            T.sundaySky = "storm";
            UntilDay(5);
            T.minuteOfDay = 719;
            SummerStory.SyncClock(s);
            Assert.AreEqual("park_hill", Use("summer_hill").destination);
            Assert.IsTrue(SummerStory.TickRoam(s, 1.25f));
            Assert.IsTrue(SummerStory.SlopeClosed(T));
            var lookout = Use("summer_view");
            CollectionAssert.DoesNotContain(lookout.choices, "align");
            Assert.IsFalse(T.viewpointSeen || T.foundTogether);
            Assert.AreEqual("park_lane", Use("summer_lane").destination);
            Assert.IsFalse(T.outdoor);
            Assert.AreNotEqual("park_hill", Use("summer_hill").destination);
        }

        [TestCase("location_park", 479, false)]
        [TestCase("location_park", 480, true)]
        [TestCase("location_shop", 1199, true)]
        [TestCase("location_park", 1199, true)]
        [TestCase("location_shop", 1200, false)]
        [TestCase("location_park", 1200, false)]
        public void NightShutterAppliesToBothTheStreetAndLegacyRegister(string place, int minute, bool open)
        {
            T.sundaySky = "clear";
            s.locationState.currentLocationId = place;
            T.minuteOfDay = minute;
            SummerStory.SyncClock(s);
            int money = s.playerState.money;
            Assert.AreEqual(!open, SummerStory.StoreClosed(T));
            var action = typeof(SummerStory).GetMethod("TryBuyIcePop",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(action, "Use the same transaction boundary as the purchase button.");
            bool Pay() => (bool)action.Invoke(null, new object[] { s, null });
            Assert.AreEqual(open, Pay());
            Assert.IsFalse(Pay());
            Assert.AreEqual(open ? money - 1 : money, s.playerState.money);
            Assert.AreEqual(open, T.iceDay == T.day);
            Assert.AreEqual(minute, T.minuteOfDay);
            if (!open && minute >= 1200)
            {
                CollectionAssert.DoesNotContain(Use("summer_shop").choices, "askTruck");
                if (place == "location_shop")
                    Assert.AreEqual("park_shop", Use("summer_counter", "shopExit").destination);
            }
        }

        [TestCase("shower", true)]
        [TestCase("clear", false)]
        [TestCase("wind", false)]
        public void OnlyARainWashedButtonCanBeFoundAndReturnedOnce(string sky, bool wet)
        {
            T.sundaySky = sky;
            UntilDay(5);
            T.minuteOfDay = 1019;
            SummerStory.SyncClock(s);
            Assert.IsFalse(SummerStory.ButtonExposed(T));
            CollectionAssert.DoesNotContain(Use("summer_clap").choices, "pickButton");
            SummerStory.TickRoam(s, 1.25f);
            Assert.AreEqual(wet, SummerStory.ButtonExposed(T));
            UntilDay(6);
            Reload();
            Assert.AreEqual(wet, SummerStory.ButtonExposed(T));
            if (!wet)
            {
                CollectionAssert.DoesNotContain(Use("summer_clap").choices, "pickButton");
                Assert.IsFalse(T.noticedButton || T.collectedButton || T.buttonReturned);
                return;
            }
            Use("summer_clap", "later");
            Assert.IsTrue(T.noticedButton && SummerStory.ButtonExposed(T) && !T.collectedButton);
            Use("summer_clap", "pickButton");
            Reload();
            Assert.IsFalse(SummerStory.ButtonExposed(T));
            Assert.IsTrue(T.collectedButton && !T.buttonReturned);
            CollectionAssert.DoesNotContain(Use("summer_clap").choices, "pickButton");
            Use("summer_comic", "returnButton");
            Reload();
            Assert.IsTrue(T.buttonReturned);
            CollectionAssert.DoesNotContain(Use("summer_comic").choices, "returnButton");
            Assert.IsFalse(SummerStory.ButtonExposed(T));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveningEchoIsOptionalPersistsAndAloneDeterminesItsEssayLine(bool listen)
        {
            const string line = "我在夜里的矮墙外拍了一下手，巷尾把那一声还给了我。";
            const string note = "夜里的门洞会还回来一声";
            T.minuteOfDay = 1139; SummerStory.SyncClock(s);
            CollectionAssert.DoesNotContain(Use("summer_clap").choices, "nightEcho");
            T.minuteOfDay = 1140; SummerStory.SyncClock(s);
            CollectionAssert.Contains(Use("summer_clap").choices, "nightEcho");
            Assert.IsFalse(T.heardNightEcho);
            if (listen) Use("summer_clap", "nightEcho");
            Reload();
            Assert.AreEqual(listen, T.heardNightEcho);
            Assert.AreEqual(listen, SummerStory.ExplorationJournal(s).Contains(note));
            Assert.IsFalse(T.meetDone || T.clapAnswered, "A solitary echo is not a partner meeting.");
            UntilDay(7);
            var page = Use("desk", "endEssay", "endPage0");
            // No other activity in this fixture; the autobiographical line, when earned, is on page one.
            int i = System.Array.IndexOf(page.options, line);
            Assert.AreEqual(listen, i >= 0);
            if (listen) {
                Use("desk", "endEssay", "endPage0", page.choices[i]);
                Reload();
                Assert.AreEqual(line, T.essay);
            }
        }

        void PicnicAt(int minute)
        {
            T.sundaySky = "shower";
            UntilDay(4);
            Use("desk", "rainInvite", "rainJoin");
            UntilDay(5);
            T.minuteOfDay = minute;
            SummerStory.SyncClock(s);
        }

        [TestCase(660, 720, false)]
        [TestCase(660, 720, true)]
        [TestCase(840, 870, false)]
        [TestCase(840, 870, true)]
        public void RainPicnicOnlyChargesTheTimeActuallySpent(int arrive, int firstStage, bool stay)
        {
            const string bench = "summer_picnic";
            PicnicAt(arrive);
            int start = s.playerState.energy;
            Use(bench, "seat", "sit");
            Assert.AreEqual(firstStage, T.minuteOfDay);
            Assert.AreEqual(start - 6, s.playerState.energy);
            Assert.IsFalse(T.attendedMeal || T.leftEarly || T.wetComic);
            Reload();
            Use(bench, "saveLunch");
            Assert.AreEqual(firstStage, T.minuteOfDay);
            Assert.AreEqual(start - 6, s.playerState.energy);
            Reload();
            Use(bench, stay ? "stay" : "early");
            Assert.AreEqual(stay, T.attendedMeal);
            Assert.AreEqual(!stay, T.leftEarly);
            Assert.AreEqual(stay ? 16 * 60 : firstStage, T.minuteOfDay);
            Assert.AreEqual(start - (stay ? 18 : 6), s.playerState.energy);
            Assert.IsTrue(T.wetComic && !T.wetLunch);
            Reload();
            var repeat = Use(bench);
            CollectionAssert.DoesNotContain(repeat.choices, "sit");
            CollectionAssert.DoesNotContain(repeat.choices, "stay");
            Assert.AreEqual(start - (stay ? 18 : 6), s.playerState.energy);
            Assert.AreEqual(stay ? 16 * 60 : firstStage, T.minuteOfDay);
        }

        [Test]
        public void MissedPicnicWindowDoesNotSilentlyChargeForLunch()
        {
            PicnicAt(14 * 60 + 1);
            int before = s.playerState.energy;
            var closed = Use("summer_picnic");
            CollectionAssert.DoesNotContain(closed.choices, "seat");
            CollectionAssert.DoesNotContain(closed.choices, "sit");
            Assert.AreEqual(14 * 60 + 1, T.minuteOfDay);
            Assert.AreEqual(before, s.playerState.energy);
            Assert.IsFalse(T.attendedMeal || T.leftEarly || T.sandwichesMade);
        }

        [Test]
        public void DecliningAnOverdraftAfterHelpingDoesNotBillTheRestOfThePicnic()
        {
            PicnicAt(11 * 60);
            s.playerState.energy = 6;
            var blocked = Use("summer_picnic", "seat", "sit", "saveLunch", "stay");
            CollectionAssert.Contains(blocked.choices, "over:stay");
            Assert.IsFalse(T.attendedMeal);
            Assert.AreEqual(0, T.capLossTomorrow);
            Assert.AreEqual(12 * 60, T.minuteOfDay);
            SummerStory.Interact(s, "summer_picnic", "later");
            Use("summer_picnic", "early");
            Assert.IsTrue(T.leftEarly && !T.attendedMeal);
            Assert.AreEqual(12 * 60, T.minuteOfDay);
            Assert.AreEqual(0, T.capLossTomorrow);
            Assert.AreEqual(0, s.playerState.energy);
        }

        [Test]
        public void APreClockSaveKeepsItsDuskAndUnlearnedSkills()
        {
            UntilDay(3);
            Use("summer_girl", "watch", "wait", "later");
            var codec = new SaveGameCodec(new SaveContentResolver());
            var obj = JObject.Parse(codec.Encode(codec.Capture(s, Home, 0, null, Vector2.down)));
            var old = (JObject)obj["summerStory"];
            foreach (string key in new[] { "clockDay", "minuteOfDay", "roamSeconds", "capLossToday", "capLossTomorrow",
                "journalStruckWishes", "explorationUses", "sundaySky" }) old.Remove(key);
            s = codec.Decode(obj.ToString()).Session;
            SummerStory.SyncClock(s);
            Assert.AreEqual(3, T.day);
            Assert.AreEqual(19 * 60, T.minuteOfDay);
            Assert.IsTrue(T.waitedTogether);
            Assert.IsFalse(T.gotShot || T.sawPrint || T.sawClassPicture);
            Assert.IsEmpty(T.explorationUses);
            Assert.IsEmpty(s.summerChallenge.learned);
            Assert.That(Use("summer_lot").choices, Does.Not.Contain("field"));
        }

        string JournalText()
        {
            var pages = TaskBoardService.Build(s, null);
            CollectionAssert.AreEqual(new[] { "summer_today", "summer_explore", "summer_people", "summer_memory" }, pages.Select(p => p.TaskId));
            CollectionAssert.AreEqual(new[] { "日常心愿", "探索记录", "人物记录", "成长日记" }, pages.Select(p => p.Title));
            Assert.IsTrue(pages.All(p => p.OptionalNote));
            return string.Join("\n", pages.Select(p => p.Description + p.ProgressText + p.SourceText + p.ReasonText +
                string.Join("", p.Requirements.Select(r => r.Label + r.Display))));
        }

        [Test]
        public void CrossingOutAWishSurvivesSaveWithoutWritingAnExperience()
        {
            string untouched = JournalText();
            foreach (string spoiler in new[] { "球", "相机", "三纹", "后巷" })
                StringAssert.DoesNotContain(spoiler, untouched);
            var before = JObject.FromObject(T);
            int energy = s.playerState.energy;
            SummerStory.ToggleJournalWish(s);
            Assert.AreEqual(1, T.journalStruckWishes);
            Reload();
            Assert.AreEqual(1, T.journalStruckWishes);
            Assert.AreNotEqual(untouched, JournalText());
            SummerStory.ToggleJournalWish(s);
            Assert.AreEqual(0, T.journalStruckWishes);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.IsTrue(JToken.DeepEquals(before, JObject.FromObject(T)), "Toggling an optional wish must not cause story or clock changes.");
            Use("summer_shop", "askTruck");
            string heard = JournalText();
            StringAssert.Contains("听说", heard);
            StringAssert.Contains("后巷", heard);
            StringAssert.DoesNotContain("等到了", heard);
            Assert.IsFalse(T.waitedTogether || T.toldGirl);
        }
    }
}
