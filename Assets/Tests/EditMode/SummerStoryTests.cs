using System;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json;
using R = StudentGrowth.SummerChallengeRules;

namespace StudentGrowth.Tests
{
    // These are deterministic rule-level routes, not substitutes for the map / UI PlayMode test.
    public sealed class SummerStoryTests
    {
        GameSessionState s;
        SummerStoryState T => s.summerStory;

        [SetUp]
        public void StartSummer()
        {
            s = new GameSessionState();
            s.SetStoryFlag("summer_home_opening_v1");
        }

        SummerStoryBeat Walk(string id, params string[] steps)
        {
            var beat = SummerStory.Interact(s, id);
            foreach (var key in steps)
            {
                Assert.IsTrue(beat.choices.Contains(key), id + ": missing " + key + " in " + string.Join(",", beat.choices));
                Assert.AreEqual(beat.options.Length, beat.choices.Length);
                Assert.LessOrEqual(beat.options.Length, 4);
                beat = SummerStory.Interact(s, id, key);
            }
            return beat;
        }

        void To(int day)
        {
            while (T.day < day)
            {
                int before = T.day;
                Assert.AreEqual("study", Walk("rest", "advance").destination);
                Assert.AreEqual(before + 1, T.day);
            }
        }

        void Card(string id, string target)
        {
            Assert.IsTrue(R.Preview(s.summerChallenge.map, id));
            Assert.IsTrue(R.Apply(s.summerChallenge, s.summerChallenge.map, target));
        }

        void Snapshot()
        {
            s.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(JsonConvert.SerializeObject(T));
            s.summerChallenge = JsonConvert.DeserializeObject<SummerChallengeState>(JsonConvert.SerializeObject(s.summerChallenge));
        }

        [Test]
        public void PaperReplyDoesNotNeedASecondInteractionOrASecondPlane()
        {
            s.locationState.currentLocationId = "location_home";
            StringAssert.Contains("纸飞机", SummerStory.Glance(s));
            Assert.IsFalse(Walk("desk").choices.Contains("next"));
            var reply = Walk("desk", "read", "neighbor");
            StringAssert.Contains("日期", reply.text);
            Assert.IsTrue(T.spokeNeighbor);
            Assert.IsFalse(T.wentOut || T.gaveBackPlane);
            Assert.AreEqual(1, T.day);
            var toss = SummerStory.Interact(s, "desk", "toss");
            Assert.IsTrue(T.gaveBackPlane && toss.choices.Contains("air"));
            Snapshot();
            Assert.IsFalse(Walk("desk").choices.Contains("read"));
            Assert.IsFalse(Walk("desk", "other").choices.Contains("neighbor"));
            Assert.AreEqual("park", Walk("exit_home").destination);
            Assert.IsFalse(s.HasStoryFlag("summer_home_opening_plane_passed"));
        }

        [Test]
        public void FreeDayNeedsNoLetterNoFieldAndNoTask()
        {
            var evening = Walk("desk", "other", "next");
            Assert.AreEqual("日历", evening.speaker);
            StringAssert.Contains("片尾曲", evening.text);
            Assert.AreEqual(1, T.day);
            Walk("rest", "advance");
            Assert.IsFalse(T.wentOut || T.spokeNeighbor || T.metGirl || T.metBoy);
            Assert.IsEmpty(SummerStory.Glance(s));
            StringAssert.DoesNotContain("球", Walk("desk").text);
            Assert.AreEqual("park", Walk("desk", "out").destination);
            s.locationState.currentLocationId = "location_park";
            StringAssert.Contains("店门口", SummerStory.Hint(s));
            Walk("summer_home", "goHome");
            s.locationState.currentLocationId = "location_home";
            StringAssert.DoesNotContain("球", SummerStory.Hint(s));
            StringAssert.DoesNotContain("店门口", SummerStory.Hint(s));
        }

        [Test]
        public void ADetourIsNotAMeetingAndATipIsNotAPromise()
        {
            s.playerState.money = 6;
            Walk("exit_home", "out");
            var door = Walk("summer_shop");
            Assert.That(door.choices, Does.Not.Contain("enter"), "The door is for talking; only the outdoor freezer opens the shelf.");
            Assert.That(door.choices, Does.Contain("askTruck"));
            Assert.IsTrue(string.IsNullOrEmpty(door.destination));
            Assert.IsFalse(T.heardDetour);
            Walk("summer_shop", "askTruck");
            Assert.AreEqual(6, s.playerState.money);
            StringAssert.DoesNotContain("女孩", SummerStory.Hint(s));
            StringAssert.DoesNotContain("等车", Walk("summer_home", "next").text);
            Walk("summer_girl", "tell", "later");
            StringAssert.Contains("巷口", Walk("rest").text);
            To(2);
            Snapshot();
            StringAssert.Contains("巷口", Walk("desk").text);
            StringAssert.DoesNotContain("球", SummerStory.Journal(s));
            Assert.IsEmpty(SummerStory.Glance(s));
            Assert.IsFalse(T.waitPromise);
            StringAssert.Contains("是你", Walk("summer_girl").text);
            Walk("summer_girl", "promise");
            StringAssert.Contains("围板", SummerStory.Glance(s));
            StringAssert.Contains("今天还早", Walk("summer_girl").text);
            To(3);
            StringAssert.Contains("巷口", SummerStory.Glance(s));
            Assert.IsTrue(Walk("summer_girl").choices.Contains("watch"));
        }

        [Test]
        public void AQuestionAboutTheTruckNeedsBothWitnesses()
        {
            Walk("summer_girl");
            StringAssert.Contains("大爷", SummerStory.Hint(s));
            StringAssert.DoesNotContain("改道", SummerStory.Glance(s));
            Walk("summer_shop", "later");
            Assert.IsFalse(T.heardDetour);
            Walk("summer_shop", "askTruck");
            StringAssert.Contains("改道", SummerStory.Glance(s));
            Walk("summer_girl", "tell", "promise");
            To(2);
            StringAssert.Contains("围板", Walk("desk").text);
            Walk("summer_girl", "cancelLookout");
            Assert.IsFalse(T.waitPromise);
            StringAssert.DoesNotContain("围板", SummerStory.Glance(s));
        }

        [Test]
        public void RevisitUsesTheActualKickOrRemainingAirport()
        {
            Walk("desk", "air", "airNear", "airFly");
            To(2);
            StringAssert.Contains("第3道", Walk("desk").text);
            Walk("desk", "air", "airLog", "airCopy", "airClear");
            StringAssert.Contains("书里", Walk("desk").text);
            Walk("summer_ball", "save");
            StringAssert.Contains("挡", Walk("summer_ball").text);
            Walk("summer_ball", "game", "shot", "later");
            StringAssert.Contains("压线", SummerStory.Glance(s));
            Walk("summer_ball", "settle");
            Assert.IsTrue(Walk("summer_ball").choices.Contains("game"));
            StringAssert.DoesNotContain("压线", SummerStory.Hint(s));
        }

        [Test]
        public void FirstVisitCanWalkAwayOrWalkTogetherWithoutStartingCards()
        {
            Walk("summer_lot");
            Assert.IsFalse(Walk("summer_comic").choices.Contains("paper"));
            var later = Walk("summer_comic", "trees");
            Assert.IsFalse(later.choices.Contains("paper"));
            StringAssert.Contains("明天", later.text);
            Assert.IsFalse(T.hadMap || T.comicWent);
            Walk("summer_comic", "walk");
            Assert.IsTrue(T.comicWent);
            Assert.AreEqual(0, T.meetDay);
            To(2);
            Assert.IsFalse(Walk("summer_comic").choices.Contains("paper"));
            StringAssert.DoesNotContain("指指路", SummerStory.Glance(s));
        }

        [Test]
        public void ExistingDayOneDraftAndPickupSurviveTheChapterChange()
        {
            s.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(
                @"{""day"":1,""metComic"":true,""lotSeen"":true,""hadMap"":true,""comicWantsRoute"":true,""mapKind"":""map""}");
            Assert.IsTrue(Walk("summer_comic").choices.Contains("rehearse"));
            Walk("summer_comic", "pick");
            To(2);
            Snapshot();
            StringAssert.Contains("接人", SummerStory.Glance(s));
            Walk("summer_shop", "take");
            Assert.IsTrue(T.meetDone);
        }

        [Test]
        public void SameSeamSameWindTwoRealThrowsOrNone()
        {
            Walk("desk", "read");
            Assert.IsTrue(s.HasStoryFlag("summer_home_opening_plane_read"));
            var one = Walk("desk", "air", "airNear", "airFly", "airLog");
            Assert.IsFalse(one.choices.Contains("airCompare"));
            To(2);
            Assert.IsFalse(Walk("desk", "air", "airLog").choices.Contains("airCompare"));
            Assert.IsTrue(T.airportNextDay);
            var equal = Walk("desk", "air", "airAgain", "airFly", "airLog", "airCompare");
            StringAssert.Contains("一样远", equal.text);
            Assert.IsFalse(SummerChallenge.Knows(s, "trial"));
            Walk("desk", "air", "airAgain", "airWind", "airAgain", "airWing", "airLog", "airCompare");
            Assert.AreEqual(T.flights[2].wind, T.flights[3].wind);
            Assert.IsTrue(SummerChallenge.Knows(s, "trial"));
            Walk("desk", "air", "airLog", "airClear");
            Assert.IsFalse(Walk("desk", "air", "airLog").choices.Contains("airCompare"));
            Assert.IsTrue(SummerChallenge.Knows(s, "trial"));
        }

        [Test]
        public void SoloMoveAndPackAirportDoesNotAwardTrialOrExtraFlights()
        {
            To(5);
            Walk("desk", "rainOffer", "rainStay", "air", "airNear", "airFly", "air", "airMove", "airRepeat", "airLog", "airCopy", "airClear");
            Assert.IsTrue(T.landedAfterMove);
            Assert.IsFalse(T.airport);
            To(6);
            var equal = Walk("desk", "air", "airLog", "airCompare");
            StringAssert.Contains("一样远", equal.text);
            Assert.IsFalse(SummerChallenge.Knows(s, "trial"));
            Assert.AreEqual(2, T.flights.Count);
            Assert.IsFalse(T.invited);
            To(7);
            Walk("desk", "endEssay", "endPage0", "endWrite0");
            StringAssert.Contains("机场", T.essay);
            Assert.AreEqual(8, T.day);
        }

        [Test]
        public void NoMoneyNoSchoolNoImplicitPromise()
        {
            s.playerState.money = 0;
            Walk("exit_home", "out");
            Assert.IsTrue(s.HasStoryFlag("summer_home_opening_plane_passed"));
            Assert.IsFalse(Walk("desk").choices.Contains("read"));
            Assert.IsFalse(Walk("summer_girl").choices.Contains("tell"));
            Assert.IsFalse(Walk("summer_shop").choices.Contains("buy"));
            Assert.IsFalse(T.heardDetour);
            Walk("summer_shop", "askTruck");
            Assert.IsTrue(T.heardDetour, "The clue is available without any money.");
            To(2);
            Walk("summer_girl", "tell", "later");
            Assert.IsTrue(T.toldGirl);
            Assert.IsFalse(T.waitPromise || T.waitedTogether);
            To(3);
            Walk("summer_ball", "field");
            StringAssert.Contains("球门", Walk("summer_girl", "watch").text);
            Walk("summer_girl", "watch", "wait");
            Assert.IsTrue(T.waitedTogether);
            Assert.IsFalse(T.gotShot);
            Assert.IsFalse(Walk("summer_lot").choices.Contains("field"));
            Assert.AreEqual(0, s.playerState.money);
        }

        [Test]
        public void RealMapAndBlueBrickDoNotSettleAtTheWall()
        {
            Assert.IsFalse(Walk("summer_comic").choices.Contains("paper"));
            Walk("summer_lot");
            Walk("summer_comic", "trees", "later");
            To(2);
            Assert.AreEqual("map_shop", Walk("summer_comic", "paper", "map_shop", "rehearse").challengeId);
            Assert.IsTrue(R.Begin(s.summerChallenge, "map_shop"));
            Card("order", "arrow");
            Snapshot();
            Card("blue", "blue");
            Assert.IsTrue(R.HandOver(s.summerChallenge.map));
            SummerStory.Interact(s, "summer_comic", "map_blue");
            Snapshot();
            Assert.IsTrue(T.paperGiven);
            Assert.IsFalse(T.meetDone || T.hadMap);
            Assert.IsFalse(Walk("summer_brick").choices.Contains("found"));
            To(3);
            Assert.IsFalse(Walk("summer_clap").choices.Contains("clap"));
            Walk("summer_brick", "found");
            Snapshot();
            Assert.IsTrue(T.meetDone);
            Assert.IsFalse(Walk("summer_brick").choices.Contains("found"));
            Assert.IsFalse(Walk("summer_comic").choices.Contains("paper"));
        }

        [Test]
        public void GalleryHasNoBrickAndNeedsBothSignalAndGap()
        {
            Walk("summer_lot");
            To(2);
            Walk("summer_comic", "trees", "paper", "map_gallery", "rehearse");
            Assert.IsTrue(R.Begin(s.summerChallenge, "map_gallery"));
            Card("reverse", "arrow");
            Card("clap", "clap");
            Assert.IsTrue(R.HandOver(s.summerChallenge.map));
            SummerStory.Interact(s, "summer_comic", "map_clap");
            To(3);
            Assert.IsFalse(Walk("summer_brick").choices.Contains("found"));
            Assert.IsFalse(Walk("summer_gap").choices.Contains("found"));
            Walk("summer_clap", "clap");
            Snapshot();
            Assert.IsFalse(T.meetDone);
            Walk("summer_gap", "found");
            Assert.IsTrue(T.meetDone);
            Assert.IsFalse(Walk("summer_clap").choices.Contains("clap"));
        }

        [Test]
        public void DraftToPickupCrossesBlueAndDoesNotHandOver()
        {
            Walk("summer_lot");
            Walk("summer_comic", "trees", "later");
            To(2);
            Walk("summer_comic", "paper", "map", "rehearse");
            Assert.IsTrue(R.Begin(s.summerChallenge, "map"));
            Card("blue", "blue");
            SummerStory.Interact(s, "summer_comic", "draft");
            SummerStory.Interact(s, "summer_comic", "pick");
            Assert.IsTrue(s.summerChallenge.map.closed && s.summerChallenge.map.crossedBlue);
            Assert.AreEqual("pickup", T.meetPlan);
            Assert.IsFalse(T.paperGiven);
            To(3);
            Assert.IsFalse(Walk("summer_brick").choices.Contains("found"));
            Walk("summer_shop", "take");
            Assert.IsTrue(T.meetDone);
        }

        [Test]
        public void DraftToWalkTogetherDoesNotBookAPickup()
        {
            Walk("summer_lot");
            Walk("summer_comic", "trees", "later");
            To(2);
            Walk("summer_comic", "paper", "map", "rehearse");
            Assert.IsTrue(R.Begin(s.summerChallenge, "map"));
            Card("blue", "blue");
            SummerStory.Interact(s, "summer_comic", "draft");
            Walk("summer_comic", "walk");
            Assert.IsTrue(T.comicWent && s.summerChallenge.map.closed && s.summerChallenge.map.crossedBlue);
            Assert.IsEmpty(s.summerChallenge.map.meeting);
            Assert.IsEmpty(T.meetPlan);
            Assert.AreEqual(0, T.meetDay);
            To(2);
            Assert.IsFalse(Walk("summer_shop").choices.Contains("take"));
        }

        [Test]
        public void DeliveryIsNotAttendanceThenOneRealWheelGame()
        {
            Walk("family", "famDad", "famEarly");
            To(2);
            Walk("summer_shed", "waitDad");
            To(4);
            Walk("family", "famDad", "famRide");
            Walk("desk", "rainInvite", "rainJoin", "rainInvite", "rainCloth");
            To(5);
            Walk("summer_picnic", "hand", "later");
            Assert.IsTrue(T.delivered);
            Assert.IsFalse(T.sentWord || T.attendedMeal);
            StringAssert.Contains("留了座", Walk("summer_shed").text);
            Walk("summer_picnic", "word");
            Walk("summer_shed", "startWheel", "check", "wheel", "wheelTop");
            Assert.IsTrue(T.wheelGame && T.waitedForDad && SummerChallenge.Knows(s, "split"));
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("seat"));
            Assert.IsFalse(Walk("desk").choices.Contains("rainOffer"));
        }

        [Test]
        public void EarlyExitDoesNotReplayLunchOrShed()
        {
            Walk("summer_ball", "save");
            To(4);
            Walk("desk", "rainInvite", "rainPrep");
            To(5);
            Walk("desk", "rainPrepMore", "rainPack");
            Assert.IsTrue(SummerChallenge.Knows(s, "team"));
            Assert.IsFalse(Walk("summer_picnic", "seat", "sit").choices.Contains("together"));
            Walk("summer_picnic", "saveLunch", "early");
            Assert.IsTrue(T.leftEarly && T.movedParcel && T.wetComic);
            Assert.IsFalse(T.sawLatch || T.attendedMeal);
            Assert.IsFalse(Walk("summer_shed").choices.Contains("startWheel"));
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("stay"));
        }

        [Test]
        public void IdenticalLettersDifferentAnswerAndNoBurialKnowledge()
        {
            foreach (string answer in new[] { "endYes", "endNo" })
            {
                StartSummer();
                To(6);
                Walk("desk", "endLetter", "endMaybe", "endKnock", "endGive", answer);
                Snapshot();
                Assert.AreEqual("neighbor", T.letterWhere);
                Assert.AreEqual(answer == "endYes" ? "yes" : "no", T.answer);
                To(7);
                Assert.IsFalse(T.learnedDelivery);
                Walk("desk", "endPost");
                Assert.IsTrue(T.learnedDelivery);
                Assert.IsFalse(T.knowsStone || T.visitedGate);
                Assert.AreEqual(answer == "endYes", Walk("desk", "endEssay", "endPage0").options.Any(x => x.Contains("先到")));
            }
        }

        [Test]
        public void LunchLatchOnlyAfterTroubleAndHelpingReallyWorks()
        {
            Walk("summer_ball", "save");
            To(4);
            Walk("desk", "rainInvite", "rainJoin");
            To(5);
            var ending = Walk("summer_picnic", "seat", "sit", "saveBook", "stay", "help");
            Assert.IsTrue(T.sawLatch && T.wetLunch && T.spokeUp);
            StringAssert.Contains("两边", ending.text);
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("help"));
        }

        [Test]
        public void GettingReadyBeforeRainHasARealConsequence()
        {
            To(4);
            Walk("desk", "rainInvite", "rainPrep");
            To(5);
            Walk("desk", "rainPrepMore", "rainCover");
            Walk("summer_picnic", "seat", "sit");
            Assert.IsTrue(T.movedBook && T.movedParcel && T.attendedMeal);
            Assert.IsFalse(T.wetComic || T.wetLunch || T.sawLatch);
        }

        [Test]
        public void BusyFieldAndReturningLetterCarrierDoNotMakePromises()
        {
            Walk("desk", "read");
            Walk("summer_ball", "game", "shot");
            Walk("summer_shop", "askTruck");
            To(3);
            Walk("summer_lot", "field", "test", "turn", "line");
            Assert.IsFalse(Walk("summer_girl").choices.Contains("watch"));
            Assert.IsTrue(T.drewLine);
            To(6);
            Walk("summer_park_gate");
            Walk("summer_stone", "buryPlane");
            Assert.IsTrue(T.knowsStone && T.witnessedBurial && T.buriedPlane);
            Assert.IsEmpty(T.answer);
            Assert.IsEmpty(T.letter);
        }

        [Test]
        public void SeparateOutdoorTargetsAndGateDoesNotRevealCache()
        {
            To(6);
            Assert.AreEqual("park_hill", Walk("summer_hill").destination);
            Snapshot();
            Assert.IsTrue(T.outdoor);
            Assert.AreEqual("park_hill", T.outdoorEntry);
            StringAssert.Contains("南边园门", Walk("summer_stone").text);
            Assert.IsFalse(T.invitedToHill || T.witnessedBurial || T.knowsStone || T.visitedGate);
            Walk("summer_park_gate", "endAsk", "endYes");
            Assert.IsTrue(T.visitedGate);
            Assert.IsFalse(T.witnessedBurial || T.knowsStone);
            Assert.IsFalse(Walk("summer_park_gate").choices.Contains("endAsk"));
            Assert.AreEqual("park_lane", Walk("summer_lane").destination);
            Assert.IsFalse(T.outdoor);
            Assert.AreEqual("park_hill", T.outdoorEntry);
            To(7);
            Assert.IsFalse(T.witnessedBurial || T.knowsStone);
            Walk("desk", "endPost", "endStone");
            Assert.IsTrue(T.knowsStone && T.stoneByDrawing);
            Assert.IsFalse(T.witnessedBurial || T.learnedDelivery);
        }

        [Test]
        public void HandingThingsOverIsReversibleAndSeparateFromTheAnswer()
        {
            Walk("desk", "read");
            To(6);
            Walk("desk", "endLetter", "endLife", "endSave");
            var letter = T.letter;
            Walk("desk", "endLetter", "endRecover", "endKnock", "endMore", "endGiveBoth", "endNo");
            Snapshot();
            Assert.IsTrue(T.pendingPlane && T.carrierAccepted);
            Assert.AreEqual("neighbor", T.letterWhere);
            Walk("desk", "endKnock", "endMore", "endTakeBack");
            Assert.IsFalse(T.pendingPlane || T.carrierAccepted);
            Assert.AreEqual("mine", T.letterWhere);
            Walk("summer_park_gate");
            Walk("summer_stone", "buryBoth");
            Snapshot();
            Assert.IsTrue(T.witnessedBurial && T.buriedPlane && T.knowsStone);
            Assert.AreEqual("no", T.answer);
            Assert.AreEqual("buried", T.letterWhere);
            Assert.AreEqual(letter, T.letter);
            Assert.IsFalse(Walk("summer_stone").choices.Contains("buryBoth"));
            To(7);
            Walk("desk", "endPost");
            Assert.IsFalse(T.learnedDelivery || T.heardPlane);
        }

        [Test]
        public void PairedPaperMarkersNeverCreateAnExtraThrow()
        {
            Walk("desk", "air", "airNear", "airFly", "airLog", "airMark");
            Snapshot();
            To(2);
            var note = Walk("desk", "air", "airLog");
            Assert.IsTrue(T.airportNextDay && T.flights[0].pairedMarks);
            StringAssert.Contains("两张纸条", note.text);
            Assert.IsFalse(note.choices.Contains("airCompare") || note.choices.Contains("airMark"));
            Assert.AreEqual(1, T.flights.Count);
            StringAssert.Contains("一样远", Walk("desk", "air", "airAgain", "airFly", "airLog", "airCompare").text);
            Assert.IsFalse(SummerChallenge.Knows(s, "trial"));
            Assert.AreEqual(2, T.flights.Count);
        }

        [Test]
        public void RescheduledIsNotASecondBrokenPromiseOrAFreeWheelGame()
        {
            Walk("family", "famDad", "famEarly");
            To(2);
            Walk("family", "famDad", "famRide");
            Assert.IsTrue(T.warnedEarly && T.ridePromise);
            Assert.IsFalse(Walk("summer_shed").choices.Contains("waitDad"));
            To(5);
            Assert.AreEqual("park_bike", Walk("summer_bike").destination);
            var spin = Walk("summer_shed", "startWheel", "check", "wheel");
            Assert.IsTrue(spin.spinWheel && T.wheelSpun);
            Assert.IsFalse(T.wheelGame);
            Snapshot();
            SummerStory.Interact(s, "summer_shed", "wheelTop");
            Assert.IsFalse(T.wheelGame);
            Walk("summer_shed", "wheel", "wheelMiss");
            Assert.IsTrue(T.wheelGame);
            Assert.IsFalse(T.wheelAtTop);
            Walk("summer_shed", "wheel", "wheelTop");
            Assert.IsTrue(T.wheelAtTop);
            Assert.IsFalse(T.waitedForDad);
            Assert.IsFalse(Walk("summer_shed").choices.Contains("wheel"));
            To(7);
            Assert.IsFalse(Walk("desk", "endEssay", "endPage0").options.Any(x => x.Contains("终于")));
        }

        [Test]
        public void KnowingPeopleAloneDoesNotCreateAPhotoOrAComplaint()
        {
            Walk("summer_ball", "save");
            Walk("summer_girl");
            To(4);
            Walk("desk", "rainInvite", "rainCloth");
            To(5);
            Assert.AreEqual("park_picnic", Walk("summer_shelter").destination);
            Walk("summer_picnic", "hand", "later");
            Assert.IsEmpty(T.rain);
            Walk("summer_picnic", "seat", "sit", "saveBook", "stay");
            Assert.IsTrue(T.wetLunch && T.sandwichesMade);
            Assert.IsFalse(T.athleteAtMeal || T.sawLatch || T.dismissedLunch || T.cameraAtMeal);
            To(6);
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("print"));
            Assert.IsFalse(T.photoTaken || T.photoDeveloped || T.sawClassPicture || T.photoGiven);
        }

        [Test]
        public void EarlyDepartureRequiresAnActualCameraAndDelayedPhoto()
        {
            foreach (var invitedCamera in new[] { false, true })
            {
                StartSummer();
                Walk("summer_girl");
                To(4);
                Walk("desk", "rainInvite", "rainJoin");
                if (invitedCamera) Walk("summer_girl", "bringCamera");
                To(5);
                Walk("summer_shelter");
                Walk("summer_picnic", "seat", "sit", "saveLunch");
                Snapshot();
                Assert.AreEqual(invitedCamera, T.cameraAtMeal);
                Assert.IsFalse(T.photoTaken || T.photoDeveloped || T.sawClassPicture);
                Walk("summer_lane", "later");
                Assert.IsTrue(T.outdoor);
                Assert.IsFalse(T.leftEarly || Walk("summer_picnic").choices.Contains("saveBook"));
                Assert.IsTrue(Walk("summer_picnic").choices.Contains("stay"));
                Assert.AreEqual("park_lane", Walk("summer_lane", "leaveBench").destination);
                Assert.IsTrue(T.leftEarly);
                Assert.IsFalse(T.outdoor || T.sawLatch || T.photoTaken);
                Assert.IsFalse(Walk("summer_shed").choices.Contains("startWheel"));
                Assert.IsFalse(Walk("desk").choices.Contains("rainOffer"));
                To(6);
                Assert.AreEqual(invitedCamera, T.photoTaken && T.photoDeveloped);
                Assert.IsFalse(T.inPhoto || T.sawClassPicture);
                Assert.AreEqual(invitedCamera, Walk("summer_picnic").choices.Contains("print"));
                if (!invitedCamera) continue;
                StringAssert.Contains("没有我", Walk("summer_picnic", "print").text);
                Snapshot();
                Assert.IsTrue(T.sawClassPicture && !T.photoGiven);
                Walk("summer_picnic", "print", "keepPrint");
                Assert.IsTrue(T.photoGiven);
                Assert.IsFalse(Walk("summer_picnic").choices.Contains("print"));
                To(7);
                var page = Walk("desk", "endEssay", "endPage0");
                Assert.IsTrue(page.options.Any(x => x.Contains("空了一个位置")));
                Assert.IsFalse(page.options.Any(x => x.Contains("饭盒")));
            }
        }

        [Test]
        public void CameraTimerAndAllFiveRequireThosePeopleInFrame()
        {
            Walk("summer_ball", "save");
            To(4);
            Walk("desk", "rainInvite", "rainJoin");
            Walk("summer_girl", "bringCamera");
            To(5);
            Walk("desk", "rainPrepMore", "rainCover");
            Walk("summer_picnic", "seat", "sit", "timer");
            Assert.IsTrue(T.photoTaken && T.inPhoto && T.athleteAtMeal && T.cameraAtMeal);
            Assert.AreEqual(5, T.photoPeople);
            Assert.IsFalse(T.photoDeveloped || T.sawLatch || T.wetLunch || T.wetComic);
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("timer"));
            To(6);
            Walk("summer_picnic", "print");
            Assert.IsTrue(T.photoDeveloped && T.sawClassPicture);
            Assert.IsFalse(T.photoGiven);
        }

        [Test]
        public void AnIndoorTableHasItsOwnActionAndNoWetFood()
        {
            foreach (var comic in new[] { false, true })
            {
                StartSummer();
                if (comic) Walk("summer_comic");
                To(4);
                Walk("desk", "rainInvite");
                To(5);
                var table = Walk("summer_picnic", "seat", "indoor");
                Assert.AreEqual(comic, table.choices.Contains("pose"));
                Snapshot();
                Walk("summer_picnic", comic ? "pose" : "rabbit");
                Assert.IsTrue(T.attendedMeal && T.indoorMeal && (comic ? T.indoorPose : T.shadowRabbit));
                Assert.IsFalse(T.wetLunch || T.wetComic || T.sawLatch || T.leftEarly);
                Assert.IsFalse(Walk("summer_shed").choices.Contains("startWheel"));
            }
        }

        [Test]
        public void RainCardResumesOnlyTheProtectedTwoEnds()
        {
            To(4);
            Walk("desk", "rainInvite", "rainPrep");
            To(5);
            Walk("desk", "rainPrepMore", "rainPack");
            Assert.IsTrue(R.Equip(s.summerChallenge, 5, "team"));
            Assert.AreEqual("rain_team", Walk("summer_picnic", "seat", "sit", "together").challengeId);
            Assert.IsTrue(R.Begin(s.summerChallenge, "rain_team"));
            Snapshot();
            Assert.AreEqual("rain_team", Walk("summer_shed").challengeId);
            Assert.IsTrue(R.Preview(s.summerChallenge.rain, "team"));
            Assert.IsTrue(R.Apply(s.summerChallenge, s.summerChallenge.rain, "both"));
            s.summerChallenge.rain.closed = true;
            var b = SummerStory.Interact(s, "summer_picnic", "rain_both");
            Assert.IsTrue(b.choices.Contains("stay") && T.movedBook && T.movedParcel);
            Assert.IsFalse(T.wetLunch || T.wetComic || T.sawLatch);
            Assert.IsEmpty(T.pendingId);
            SummerStory.Interact(s, "summer_picnic", "stay");
            Assert.IsTrue(T.attendedMeal);
        }

        [Test]
        public void PreviousStreetCardCanFinishOrResumeWithoutReplayingLunch()
        {
            foreach (bool cancel in new[] { false, true })
            {
                StartSummer();
                To(4);
                Walk("desk", "rainInvite", "rainPrep");
                To(5);
                Walk("desk", "rainPrepMore", "rainPack");
                Assert.IsTrue(R.Equip(s.summerChallenge, 5, "team"));
                Walk("summer_picnic", "seat", "sit", "together");
                Assert.IsTrue(R.Begin(s.summerChallenge, "rain_team"));
                T.pendingId = "summer_shelter"; // the trigger saved by the street-only scene
                T.sandwichesMade = false;
                Snapshot();
                Assert.AreEqual("rain_team", Walk("summer_shelter").challengeId);
                if (cancel)
                {
                    SummerStory.Interact(s, "summer_shelter", "cancel");
                    Assert.IsEmpty(T.pendingId);
                    Assert.AreEqual("park_picnic", Walk("summer_shelter").destination);
                    Assert.IsFalse(Walk("summer_picnic").choices.Contains("seat"));
                    Walk("summer_picnic", "saveLunch", "stay");
                    Assert.IsTrue(T.attendedMeal && T.movedParcel && !T.movedBook);
                    continue;
                }
                Assert.IsTrue(R.Preview(s.summerChallenge.rain, "team"));
                Assert.IsTrue(R.Apply(s.summerChallenge, s.summerChallenge.rain, "both"));
                s.summerChallenge.rain.closed = true;
                var b = SummerStory.Interact(s, "summer_shelter", "rain_both");
                Assert.IsTrue(b.choices.Contains("stay") && T.movedBook && T.movedParcel);
                SummerStory.Interact(s, "summer_shelter", "stay");
                Assert.IsTrue(T.attendedMeal);
                Assert.IsEmpty(T.pendingId);
                Assert.IsFalse(T.wetLunch || T.wetComic || T.sawLatch);
                Assert.AreEqual("park_picnic", Walk("summer_shelter").destination);
            }
        }

        [Test]
        public void EmptyStoolDoesNotIntroduceTheArtistAtTheShop()
        {
            To(4);
            Walk("desk", "rainInvite");
            To(5);
            StringAssert.Contains("矮凳", Walk("summer_comic").text);
            Assert.IsFalse(T.metComic);
            Assert.IsFalse(Walk("summer_picnic", "seat", "indoor").choices.Contains("pose"));
        }

        [Test]
        public void RecognizingAViewIsNotAPrintOrACompanion()
        {
            Walk("summer_view");
            Walk("summer_girl");
            To(4);
            Walk("summer_girl", "photo", "roof");
            Walk("summer_view", "align");
            Assert.IsTrue(T.gotAngle);
            Assert.IsFalse(T.foundTogether || T.retakeSeen);
            Walk("summer_girl", "bringAlong");
            Walk("summer_view", "align", "againShot");
            Assert.IsTrue(T.foundTogether);
            Assert.IsFalse(T.retakeSeen || T.sawPrint);
            Assert.IsFalse(Walk("summer_girl").choices.Contains("retakePrint"));
            To(6);
            Walk("summer_girl", "retakePrint");
            Assert.IsTrue(T.retakeSeen);
            Assert.IsFalse(T.sawPrint || T.photoGiven || T.sawClassPicture);
        }

        [Test]
        public void PreviousSaveWithARealLetterDoesNotLoseItsCarrier()
        {
            s.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(
                @"{""day"":6,""invitedToHill"":true,""letter"":""我还不知道。"",""letterWhere"":""neighbor"",""answer"":""no""}");
            To(7);
            Assert.AreEqual("delivered", T.letterWhere);
            Assert.IsFalse(T.learnedDelivery || T.pendingPlane || T.deliveredPlane);
            StringAssert.Contains("放进去啦", Walk("desk", "endPost").text);
            Assert.IsTrue(T.learnedDelivery);
            Assert.IsFalse(T.knowsStone || T.visitedGate || T.witnessedBurial);
            Assert.AreEqual("no", T.answer);
            StartSummer();
            s.summerStory = JsonConvert.DeserializeObject<SummerStoryState>(@"{""day"":6,""letterWhere"":""neighbor""}");
            To(7);
            Walk("desk", "endPost");
            Assert.IsFalse(T.learnedDelivery || T.knowsStone);
        }

        [Test]
        public void WaitingForHerAtTheGateDoesNotDuplicateHerAtTheShelter()
        {
            Walk("summer_ball", "save");
            To(4);
            Walk("desk", "rainInvite", "rainJoin");
            Walk("summer_girl", "bringCamera");
            To(5);
            Walk("summer_picnic", "seat", "sit", "saveBook", "stay", "help", "outsideFrame");
            To(6);
            Walk("summer_shelter");
            Walk("summer_picnic", "askLunch", "listen");
            Assert.IsTrue(T.heardApology);
            Walk("summer_picnic", "print", "giveBackPrint");
            Assert.IsTrue(T.photoReturned && T.sawClassPicture);
            Assert.IsFalse(T.photoGiven || T.inPhoto);
            Walk("summer_park_gate", "gateWait");
            Assert.IsTrue(T.visitedGate);
            Assert.IsFalse(Walk("summer_picnic").choices.Contains("listen"));
            Assert.IsFalse(T.knowsStone);
            Assert.IsEmpty(T.answer);
        }

        [Test]
        public void ADeliveredCancellationOnlyChangesTheRelevantAppointment()
        {
            To(4);
            Walk("family", "famDad", "famRide");
            To(5);
            Walk("summer_shed", "dadWord");
            Assert.IsFalse(SummerStory.Hint(s).Contains("爸爸在车棚等"));
            Assert.IsFalse(Walk("desk", "rainOffer").text.Contains("赶不上和爸爸"));
            Assert.IsEmpty(T.rain);
            Walk("desk", "rainOffer", "rainStay", "rainRead");
            Assert.IsFalse(Walk("summer_shed").choices.Contains("startWheel"));
            Assert.IsFalse(T.waitedForDad || T.wheelGame);
            To(7);
            Assert.IsTrue(Walk("desk", "endEssay", "endPage0").options.Any(x => x.Contains("水管")));
        }

        [Test]
        public void QuietestSummerNeedsNoCardsNoLetterNoPromises()
        {
            To(7);
            Assert.IsFalse(T.invited || T.invitedToHill || T.metGirl || T.metBoy || T.wentOut);
            Assert.AreEqual(0, T.flights.Count);
            Assert.AreEqual(0, s.summerChallenge.learned.Count);
            Walk("desk", "endEssay", "endEmpty");
            Assert.AreEqual(8, T.day);
            Assert.IsEmpty(T.essay);
            Assert.IsEmpty(T.answer);
        }
    }
}
