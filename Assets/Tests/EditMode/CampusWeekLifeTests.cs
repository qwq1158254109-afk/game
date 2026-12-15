using NUnit.Framework;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekLifeTests
    {
        private static GameSessionState InBlock(int day, TimePeriod period, int energy = 24)
        {
            var state = new GameSessionState();
            state.SetStoryFlag("campus_week_v2");
            state.SetStoryFlag("campus_week_v2_prologue_complete");
            state.stageState.remainingTime = 9;
            state.timeActionState.currentDay = day;
            state.timeActionState.currentPeriod = period;
            state.timeActionState.currentActionPoints = 1;
            state.playerState.energy = energy;
            state.playerState.pressure = 20;
            state.playerState.sports = 10;
            return state;
        }

        private static GameSessionState Spring(int day, TimePeriod period)
        {
            var s = InBlock(day, period, 65);
            s.runId = "spring-pace";
            s.SetStoryFlag(CampusWeekIdentity.SchoolStart);
            s.SetStoryFlag(CampusWeekMethods.PilotFact);
            s.locationState.currentLocationId = "location_school";
            s.stageState.remainingTime = CampusWeekV2.FreeLeft(s);
            return s;
        }

        [TestCase(2, CampusWeekSocial.Tuesday)]
        [TestCase(4, CampusWeekSocial.Thursday)]
        public void SpringSketchSurvivesRoomAndSaveChangesWithoutSpendingThePromise(int day, string promise)
        {
            var s = Spring(day, TimePeriod.Afternoon);
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.SetStoryFlag(promise);
            int before = CampusWeekV2.FreeLeft(s);
            Assert.IsTrue(CampusWeekLife.TrySketch(s, day, "SchoolFieldRoom", out var note), note);
            StringAssert.Contains("篮架", note);
            Assert.AreEqual(57, s.playerState.energy);
            Assert.AreEqual(1, CampusWeekSocial.DrawingCount(s));
            Assert.AreEqual(2, CampusWeekSocial.DrawingProgress(s));
            Assert.AreEqual(1, s.timeActionState.currentActionPoints);
            Assert.AreEqual(before, s.stageState.remainingTime);
            Assert.IsTrue(CampusWeekSocial.DueNow(s));

            var codec = new SaveGameCodec(SaveContentResolver.CreateRuntime());
            var record = codec.Capture(s, "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity", 0,
                null, UnityEngine.Vector2.down);
            var resumed = codec.Decode(codec.Encode(record)).Session;
            var saved = new BattleCheckpoint(resumed);
            Assert.IsFalse(CampusWeekLife.TrySketch(resumed, day, "SchoolMapScene", out _));
            Assert.IsTrue(saved.Matches(resumed), "换教室、读档不能多领一次绘画收益");
            Assert.IsTrue(CampusWeekSocial.DueNow(resumed));
            Assert.IsTrue(CampusWeekSocial.TryKeep(resumed, out string msg), msg);
            Assert.IsTrue(resumed.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.IsFalse(resumed.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.AreEqual(before - 1, CampusWeekV2.FreeLeft(resumed));
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(resumed));
            Assert.AreEqual(2, CampusWeekSocial.DrawingCount(resumed));
            Assert.IsFalse(CampusWeekLife.TrySketch(resumed, day, "SchoolFieldRoom", out _));
            Assert.IsTrue(CampusWeekLife.TryApply(resumed, day, TimePeriod.Evening, CampusWeekLifeAction.Dinner,
                out _, out string dinner));
            StringAssert.Contains("操场的篮架", dinner);
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(resumed));
        }

        [Test]
        public void SpringWalkAndDinnerPayOnceAndFullCommitmentsStillMoveTheClock()
        {
            var s = Spring(2, TimePeriod.Afternoon);
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.SetStoryFlag(CampusWeekSocial.Tuesday);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Afternoon, CampusWeekLifeAction.Walk, out _));
            var walked = new BattleCheckpoint(s);
            Assert.IsFalse(CampusWeekLife.TryApply(s, 2, TimePeriod.Afternoon, CampusWeekLifeAction.Walk, out _));
            Assert.IsTrue(walked.Matches(s));
            Assert.IsTrue(CampusWeekSocial.DueNow(s));
            Assert.AreEqual(7, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Afternoon, CampusWeekLifeAction.Jog, out _));
            Assert.IsTrue(s.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.AreEqual(6, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Evening, CampusWeekLifeAction.Dinner, out _, out var reply));
            StringAssert.Contains("我把步子放慢了", reply);
            Assert.AreEqual(1, s.npcRelationships.Get("npc_mother"));
            var ate = new BattleCheckpoint(s);
            Assert.IsFalse(CampusWeekLife.TryApply(s, 2, TimePeriod.Evening, CampusWeekLifeAction.Dinner, out _));
            Assert.IsTrue(ate.Matches(s));
            Assert.AreEqual(6, CampusWeekV2.FreeLeft(s));
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Evening, CampusWeekLifeAction.Rest, out _));
            Assert.AreEqual(TimePeriod.Night, CampusWeekV2.Moment(s));
            Assert.AreEqual(5, CampusWeekV2.FreeLeft(s));
        }

        [Test]
        public void SpringShortActionsNeverReplaceClassFridayShowcaseOrRecap()
        {
            var s = Spring(1, TimePeriod.Morning);
            for (int day = 1; day <= 4; day++)
            {
                Assert.IsFalse(CampusWeekLife.TrySketch(s, day, "SchoolMapScene", out _));
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
                Assert.IsFalse(CampusWeekLife.TrySketch(s, day - 1, "SchoolMapScene", out _));
                Assert.IsFalse(CampusWeekLife.TrySketch(s, day, "HomeStudyRoomScene", out _));
                Assert.IsFalse(CampusWeekLife.TrySketch(s, day, "SchoolYardRoom", out _));
                Assert.IsTrue(CampusWeekLife.TrySketch(s, day, "SchoolMapScene", out _));
                Assert.IsTrue(CampusWeekLife.TryApply(s, day, TimePeriod.Afternoon, CampusWeekLifeAction.Walk, out _));
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
                Assert.IsTrue(CampusWeekLife.TryApply(s, day, TimePeriod.Evening, CampusWeekLifeAction.Dinner, out _));
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
            }
            Assert.AreEqual(4, CampusWeekSocial.DrawingCount(s));
            Assert.IsTrue(CampusWeekV2.IsExamDue(s));
            Assert.IsFalse(CampusWeekV2.TryAdvanceBlock(s, out _));
            Assert.AreEqual(1, CampusWeekV2.FreeLeft(s));
            s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            Assert.IsFalse(CampusWeekLife.TrySketch(s, 5, "SchoolMapScene", out _));
            s.SetStoryFlag(CampusWeekV2.QuizSettled);
            Assert.IsTrue(CampusWeekLife.TrySketch(s, 5, "SchoolMapScene", out _));
            Assert.IsFalse(CampusWeekV2.IsRecapDue(s));
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out _));
            Assert.IsTrue(CampusWeekV2.IsRecapDue(s));
            Assert.IsTrue(CampusWeekV2.TryFinishWeek(s, 3, out _));
            Assert.IsFalse(CampusWeekV2.TryFinishWeek(s, 3, out _));
            Assert.AreEqual(0, CampusWeekV2.FreeLeft(s));
        }

        [TestCase(24, 11, 20)]
        [TestCase(25, 12, 17)]
        public void LowEnergyStillAllowsRunningButChangesItsBenefits(int energy, int sports, int pressure)
        {
            var s = InBlock(1, TimePeriod.Afternoon, energy);
            Assert.That(CampusWeekLife.TryApply(s, 1, TimePeriod.Afternoon, CampusWeekLifeAction.Jog, out var result), Is.True, result);
            Assert.That(s.playerState.energy, Is.EqualTo(energy - 10));
            Assert.That(s.playerState.sports, Is.EqualTo(sports));
            Assert.That(s.playerState.pressure, Is.EqualTo(pressure));
            Assert.That(s.HasStoryFlag("campus_week_v2_jog_day_1"), Is.True);
            Assert.That(CampusWeekV2.Moment(s), Is.EqualTo(TimePeriod.Evening));
            Assert.That(CampusWeekLife.TryApply(s, 1, TimePeriod.Afternoon, CampusWeekLifeAction.Jog, out _), Is.False);
            Assert.That(s.playerState.sports, Is.EqualTo(sports));
        }

        [Test]
        public void LateJogHasDiminishingGainAndDinnerBelongsAtHomeInTheEvening()
        {
            var s = InBlock(3, TimePeriod.Afternoon, 40);
            s.SetStoryFlag("campus_week_v2_jog_day_1");
            s.SetStoryFlag("campus_week_v2_jog_day_2");
            Assert.That(CampusWeekLife.TryApply(s, 3, TimePeriod.Afternoon, CampusWeekLifeAction.Dinner, out _), Is.False);
            Assert.That(s.npcRelationships.Get("npc_mother"), Is.Zero);
            Assert.That(CampusWeekLife.TryApply(s, 3, TimePeriod.Afternoon, CampusWeekLifeAction.Jog, out var result), Is.True, result);
            Assert.That(s.playerState.sports, Is.EqualTo(11));
            Assert.That(CampusWeekLife.TryApply(s, 3, TimePeriod.Evening, CampusWeekLifeAction.Dinner, out result), Is.True, result);
            Assert.That(s.npcRelationships.Get("npc_mother"), Is.EqualTo(1));
            Assert.That(s.HasStoryFlag("campus_week_v2_family_dinner"), Is.True);
        }

        [TestCase(CampusWeekLifeAction.Walk, "沿池边慢慢走", 54, 14, 10)]
        [TestCase(CampusWeekLifeAction.Jog, "我把步子放慢了", 40, 17, 12)]
        public void FirstParkChoiceReachesTheDinnerTableWithoutChangingItsCost(
            CampusWeekLifeAction outing, string story, int energy, int pressure, int sports)
        {
            var s = InBlock(1, TimePeriod.Afternoon, 50);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 1, TimePeriod.Afternoon, outing, out var receipt), receipt);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(pressure, s.playerState.pressure);
            Assert.AreEqual(sports, s.playerState.sports);
            Assert.AreEqual(TimePeriod.Evening, CampusWeekV2.Moment(s));

            Assert.IsTrue(CampusWeekLife.TryApply(s, 1, TimePeriod.Evening, CampusWeekLifeAction.Dinner,
                out receipt, out var dialogue), receipt);
            Assert.IsNotNull(dialogue);
            StringAssert.Contains(story, dialogue);
            Assert.AreEqual(energy, s.playerState.energy);
            Assert.AreEqual(pressure - 4, s.playerState.pressure);
            Assert.AreEqual(1, s.npcRelationships.Get("npc_mother"));
            Assert.AreEqual(TimePeriod.Night, CampusWeekV2.Moment(s));

            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out receipt), receipt);
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out receipt), receipt);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Afternoon, outing, out receipt), receipt);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Evening, CampusWeekLifeAction.Dinner,
                out receipt, out var repeat), receipt);
            Assert.IsNull(repeat, "只有第一次在同日饭桌聊公园，不重复播放。");
        }

        [Test]
        public void RestInsteadOfDinnerDoesNotInventAConversationTheFollowingDay()
        {
            var s = InBlock(1, TimePeriod.Afternoon, 50);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 1, TimePeriod.Afternoon, CampusWeekLifeAction.Walk, out var receipt), receipt);
            Assert.IsTrue(CampusWeekLife.TryApply(s, 1, TimePeriod.Evening, CampusWeekLifeAction.Rest, out receipt, out var rest), receipt);
            Assert.IsNull(rest);
            Assert.AreEqual(0, s.npcRelationships.Get("npc_mother"));

            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out receipt), receipt); // Tue at school
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out receipt), receipt); // Tue after school
            Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s, out receipt), receipt); // no new outing
            Assert.IsTrue(CampusWeekLife.TryApply(s, 2, TimePeriod.Evening, CampusWeekLifeAction.Dinner,
                out receipt, out var dayTwo), receipt);
            Assert.IsNull(dayTwo, "不把昨天散步当成今天的事。");
        }

        [TestCase(true,"这次你先说你要问什么")]
        [TestCase(false,"你已经把两排分好了")]
        public void WednesdayDinnerPaysOnceAndCallsBackToTheChildhoodChoice(bool asked,string words)
        {
            var s=InBlock(3,TimePeriod.Evening,40);
            s.SetStoryFlag("primary_two_numbers_desk_tried");
            s.SetStoryFlag(asked ? CampusWeekIdentity.AskedMother : CampusWeekIdentity.TriedAlone);
            Assert.That(CampusWeekLife.TryApply(s,3,TimePeriod.Evening,CampusWeekLifeAction.Dinner,out var receipt,out var dialogue),Is.True,receipt);
            StringAssert.Contains(words,dialogue);
            StringAssert.Contains("六根和四根",dialogue);
            Assert.That(s.playerState.pressure,Is.EqualTo(16));
            Assert.That(s.npcRelationships.Get("npc_mother"),Is.EqualTo(1));
            StringAssert.Contains("给妈妈讲两道题的问法",CampusWeekJournal.OptionalMemories(s));

            Assert.That(CampusWeekLife.TryApply(s,3,TimePeriod.Evening,CampusWeekLifeAction.Dinner,out _,out _),Is.False);
            Assert.That(s.playerState.pressure,Is.EqualTo(16));
            Assert.That(s.npcRelationships.Get("npc_mother"),Is.EqualTo(1));

            // Reopening in an older save still inside Wednesday's window must not repeat the echo.
            s.timeActionState.currentPeriod=TimePeriod.Evening;
            Assert.That(CampusWeekLife.TryApply(s,3,TimePeriod.Evening,CampusWeekLifeAction.Dinner,out _,out var repeated),Is.True);
            Assert.That(repeated,Is.Null);
        }

        [TestCase(2,true)]
        [TestCase(3,false)]
        [TestCase(4,true)]
        public void OrdinaryDinnerDoesNotInventASpecialConversation(int day,bool practiced)
        {
            var s=InBlock(day,TimePeriod.Evening,40);
            if(practiced)s.SetStoryFlag("primary_two_numbers_desk_tried");
            Assert.That(CampusWeekLife.TryApply(s,day,TimePeriod.Evening,CampusWeekLifeAction.Dinner,out _,out var dialogue),Is.True);
            Assert.That(dialogue,Is.Null);
            Assert.That(CampusWeekJournal.OptionalMemories(s),Is.EqualTo("\n和妈妈在饭桌上聊过天。"));
        }

        [TestCase(44)]
        [TestCase(75)]
        public void SameBedroomRestUsesLastFridayBlockWithoutSkippingJournal(int score)
        {
            var s=InBlock(5,TimePeriod.Afternoon,40);
            Assert.That(CampusWeekLife.TryApply(s,5,TimePeriod.Afternoon,CampusWeekLifeAction.Rest,out _),Is.False);
            s.SetStoryFlag(CampusWeekV2.QuizSettled);
            s.SetStoryFlag("campus_week_v2_score_"+score);
            Assert.That(CampusWeekLife.TryApply(s,5,TimePeriod.Afternoon,CampusWeekLifeAction.Rest,out var receipt),Is.True);
            Assert.That(s.playerState.energy,Is.EqualTo(58));
            Assert.That(s.playerState.pressure,Is.EqualTo(14));
            Assert.That(CampusWeekV2.Day(s),Is.EqualTo(5));
            Assert.That(CampusWeekV2.QuizScore(s),Is.EqualTo(score));
            Assert.That(CampusWeekV2.IsRecapDue(s),Is.True);
            StringAssert.Contains("考完试",receipt);
            StringAssert.Contains("周五考完先歇了会儿",CampusWeekJournal.OptionalMemories(s));
            Assert.That(CampusWeekLife.TryApply(s,5,TimePeriod.Afternoon,CampusWeekLifeAction.Rest,out _),Is.False);
            Assert.That(CampusWeekV2.TryFinishWeek(s,3,out _),Is.True);
            Assert.That(CampusWeekV2.TryAdvanceBlock(s,out _),Is.False);
        }

        [Test]
        public void FridayMotherRepliesToTheFamilyTimeAndCurrentPressureOnlyInRecap()
        {
            var s=InBlock(5,TimePeriod.Afternoon,55);
            s.SetStoryFlag(CampusWeekV2.QuizSettled);
            Assert.That(CampusWeekJournal.MotherRecapLine(s),Is.Empty);
            Assert.That(CampusWeekV2.TryAdvanceBlock(s,out _),Is.True);
            string lowNever=CampusWeekJournal.MotherRecapLine(s);
            s.playerState.pressure=60;
            string highNever=CampusWeekJournal.MotherRecapLine(s);
            s.SetStoryFlag("campus_week_v2_family_dinner");
            string highTalked=CampusWeekJournal.MotherRecapLine(s);
            s.playerState.pressure=59;
            string lowTalked=CampusWeekJournal.MotherRecapLine(s);
            CollectionAssert.AllItemsAreUnique(new[]{lowNever,highNever,highTalked,lowTalked});
            StringAssert.Contains("书包放下",highNever);
            StringAssert.Contains("晚饭",highTalked);
            StringAssert.Contains("我还记着",lowTalked);
        }

        [Test]
        public void ClassicAndFixedClassDoNotConsumeOrRewardCampusLife()
        {
            var s = InBlock(1, TimePeriod.Morning);
            Assert.That(CampusWeekLife.TryApply(s, 1, TimePeriod.Morning, CampusWeekLifeAction.Walk, out _), Is.False);
            s.ClearStoryFlag("campus_week_v2");
            s.timeActionState.currentPeriod = TimePeriod.Afternoon;
            Assert.That(CampusWeekLife.TryApply(s, 1, TimePeriod.Afternoon, CampusWeekLifeAction.Walk, out _), Is.False);
            Assert.That(s.playerState.energy, Is.EqualTo(24));
            Assert.That(s.playerState.pressure, Is.EqualTo(20));
        }
    }
}
