using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using static StudentGrowth.AutumnDayLife;

namespace StudentGrowth.Tests
{
    // Uses only a newly allocated OS-temp directory. Never binds Unity's application,
    // actual save slots, bootstrap session, editor prefs, player prefs or settings.
    public sealed class AutumnDailySaveRoundTripTests
    {
        const string Prefix = "YouthCards-AutumnSave-QA-";
        const string Home = "Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity";
        const string Class = "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity";
        static readonly SaveSlotId Slot = new SaveSlotId(1);
        string scratch;
        Guid scratchId;

        bool OwnsScratch() =>
            scratchId != Guid.Empty &&
            string.Equals(scratch, Path.GetFullPath(Path.Combine(Path.GetTempPath(),
                Prefix + scratchId.ToString("N"))), StringComparison.Ordinal);
        [SetUp] public void NewPrivateSlot()
        {
            scratchId = Guid.NewGuid();
            scratch = Path.GetFullPath(Path.Combine(Path.GetTempPath(), Prefix + scratchId.ToString("N")));
            Assert.True(OwnsScratch());
            Assert.False(Directory.Exists(scratch));
            Directory.CreateDirectory(scratch);
        }
        [TearDown] public void RemoveOnlyOurTemporaryFixture()
        {
            Assert.True(OwnsScratch());
            if (!Directory.Exists(scratch)) return;
            Assert.AreEqual(0, (int)(File.GetAttributes(scratch) & FileAttributes.ReparsePoint));
            Directory.Delete(scratch, true);
        }
        SaveSlotRepository Repo()
        {
            Assert.True(OwnsScratch());
            return new SaveSlotRepository(scratch);
        }
        static SaveGameCodec Codec() => new SaveGameCodec(new SaveContentResolver());
        static GameSessionState NewAutumn()
        {
            var s = new GameSessionState {runId = Guid.NewGuid().ToString("N")};
            Assert.True(SummerHomeOpening.TryBegin(s, "小满"));
            s.summerChallenge.growthSeason = GrowthRelay.Season;
            s.locationState.currentLocationId = "location_home";
            s.playerState.energy = s.playerState.maxEnergy = 60;
            return s;
        }
        static SummerStoryBeat Choose(GameSessionState s, string target, params string[] choices)
        {
            var page = SummerStory.Interact(s, target);
            foreach (string choice in choices)
            {
                CollectionAssert.Contains(page.choices, choice);
                page = SummerStory.Interact(s, target, choice);
            }
            return page;
        }
        GameSessionState Restart(GameSessionState s, string scene)
        {
            var snap = Codec().Capture(s, scene, 17, new Vector2(1,2), Vector2.left);
            var repo = Repo();
            repo.WriteChecked(Slot, snap, null, () => true);
            var fresh = Repo();
            var summary = fresh.ReadSummary(Slot);
            Assert.True(summary.IsValid); Assert.False(summary.IsEmpty);
            Assert.AreEqual(s.runId, summary.RunId); Assert.AreEqual(scene, summary.ScenePath);
            var loaded = Codec().Decode(fresh.ReadRecord(Slot));
            Assert.AreNotSame(s, loaded.Session);
            Assert.AreEqual(s.runId, loaded.Session.runId);
            Assert.AreEqual(scene, loaded.Record.scenePath);
            return loaded.Session;
        }
        [Test] public void HomeworkAfterRealSlotRestart_OnlyConfirmedMinutesCarry()
        {
            var s = NewAutumn();
            Choose(s, "rest", Enter, "dLunch");
            s.locationState.currentLocationId = CampusSchoolWalk.SchoolId;
            Choose(s, ClassDesk, "dWork", "dW1", "dClose");
            Assert.AreEqual(Lunch, D(s).minute);
            Assert.AreEqual(0, D(s).books[0].maths);
            Choose(s, ClassDesk, "dWork", "dW1", "dX1");
            s = Restart(s, Class); // Save with the next confirmation page still open.
            var d = D(s);
            Assert.AreEqual(5, d.books[0].maths); Assert.AreEqual(5, d.studySpent);
            Assert.AreEqual(Lunch+5, d.minute); Assert.AreEqual(60, s.playerState.energy);
            SummerStory.Interact(s, ClassDesk, "dX1"); // stale previous-session callback
            Assert.AreEqual(Lunch+5, d.minute);
            Choose(s, ClassDesk, "dWork", "dW1", "dX1", "dClose");
            SummerStory.Interact(s, ClassDesk, "dX1"); // same button after dismiss
            s = Restart(s, Class);
            Assert.AreEqual(10, D(s).books[0].maths); Assert.AreEqual(10, D(s).studySpent);
            Assert.AreEqual(Lunch+10, D(s).minute); Assert.AreEqual(59, s.playerState.energy);
            Assert.AreEqual(20, Left(D(s))); // English not assigned until the afternoon bell.
            Assert.IsNull(s.summerChallenge.relayRole);
        }
        [TestCase(true)] [TestCase(false)]
        public void SecondDayAfterRealSlotRestart_SketchAndBookLocationAreNotInvented(bool pack)
        {
            var s = NewAutumn();
            Choose(s, "rest", Enter, "dRecess");
            s.locationState.currentLocationId = CampusSchoolWalk.SchoolId;
            Choose(s, ClassDesk, "dSketch", "dStroke", "dStroke", "dClose");
            Choose(s, ClassDesk, "dBell");
            s.locationState.currentLocationId = "location_home";
            Choose(s, "rest", "dBook", "dNextPage", "dBedside", "dClose");
            if(pack) Choose(s, "rest", "dBook", "dBag", "dClose");
            Choose(s, "rest", "dRestPage", "dEvening");
            Choose(s, "rest", "dSleep", "dSleepYes");
            s = Restart(s, Home);
            Assert.AreEqual(2, D(s).day); Assert.AreEqual(2, D(s).sketches);
            Assert.AreEqual(1, D(s).bookmark); Assert.AreEqual(pack, D(s).inBag);
            int before = D(s).minute;
            Choose(s, "rest", "dBook", "dClose");
            Assert.AreEqual(before, D(s).minute); Assert.AreEqual(1, D(s).bookmark);
            Choose(s, "rest", "dPlan", "dRecess");
            s.locationState.currentLocationId = CampusSchoolWalk.SchoolId;
            var book = Choose(s, ClassDesk, "dBook");
            Assert.AreEqual(pack, Array.IndexOf(book.choices, "dNextPage")>=0);
            SummerStory.Interact(s, ClassDesk, "dReread");
            Assert.AreEqual(1, D(s).bookmark); Assert.AreEqual(Recess+(pack?5:0), D(s).minute);
            Choose(s, ClassDesk, "dSketch", "dStroke", "dClose");
            Assert.AreEqual(3, D(s).sketches); Assert.IsNull(s.summerChallenge.growthAfternoon);
        }
        [TestCase(0,false,false)] [TestCase(1,false,true)] [TestCase(2,true,false)] [TestCase(3,false,false)]
        public void MissingFeatureInActualGeneration_DoesNotActivateOrCreateHistory(int variant,bool meet,bool offer)
        {
            var s = NewAutumn();
            if(variant==0)s.summerChallenge.growthSeason=null; // summer opening
            if(variant==3)s.summerChallenge.growthExperienceVersion=0; // pre-growth save
            if(meet){s.summerChallenge.growthAfternoon=new GrowthAfternoonState(); GrowthMeetWeek.Begin(s);}
            s.summerStory.wentByBell=true; // independent pre-existing summer fact
            var snap = Codec().Capture(s, Home, 0, null, Vector2.down);
            var json = JObject.Parse(Codec().Encode(snap));
            ((JObject)json["summerChallenge"]).Remove("dailyLife");
            Repo().Write(Slot,json.ToString(),snap.time.currentDay,0,null); // legacy v1 generation
            var fresh=Repo();
            Assert.True(fresh.ReadSummary(Slot).IsValid);
            var resume=Codec().Decode(fresh.ReadRecord(Slot)).Session;
            Assert.False(Active(resume)); Assert.IsNull(D(resume));
            Assert.True(resume.summerStory.wentByBell);
            Assert.AreEqual(meet, GrowthMeetWeek.Active(resume));
            var page=Choose(resume,"rest");
            Assert.AreEqual(offer, Array.IndexOf(page.choices, Enter)>=0);
            Assert.IsNull(D(resume)); Assert.AreEqual(60,resume.playerState.energy);
        }
        [Test] public void RejectedTravelRollsBackOnce_AcceptedTravelAndBedPersistOnce()
        {
            var s=NewAutumn(); Choose(s,"rest",Enter,"dBell");
            s.locationState.currentLocationId=CampusSchoolWalk.SchoolId;
            var blocked=AutumnDayTravel.Capture(s,"dField"); Assert.NotNull(blocked);
            Choose(s,Gate,"dField"); blocked.Finish(false);
            Assert.AreEqual(Bell,D(s).minute);
            var accepted=AutumnDayTravel.Capture(s,"dField");
            Choose(s,Gate,"dField"); accepted.Finish(true); accepted.Finish(false); blocked.Finish(false);
            Assert.AreEqual(Bell+6,D(s).minute);
            s.locationState.currentLocationId="location_home";
            s.playerState.energy=20;
            CollectionAssert.DoesNotContain(Choose(s,"rest").choices,"dSleep");
            Choose(s,"rest","dRestPage","dEvening");
            var nap=AutumnDayTravel.Capture(s,"dSleepYes");
            Choose(s,"rest","dSleep","dSleepYes"); nap.Finish(false);
            Assert.AreEqual(1,D(s).day); Assert.AreEqual(1140,D(s).minute);
            Assert.AreEqual(20,s.playerState.energy); Assert.AreEqual(40,Left(D(s)));
            var sleep=AutumnDayTravel.Capture(s,"dSleepYes");
            Choose(s,"rest","dSleep","dSleepYes"); sleep.Finish(true); sleep.Finish(false);
            int rested=s.playerState.energy;
            s=Restart(s,Home);
            Assert.AreEqual(2,D(s).day); Assert.AreEqual(410,D(s).minute); Assert.AreEqual(40,Left(D(s)));
            Assert.Greater(rested,20); Assert.AreEqual(rested,s.playerState.energy);
        }
    }
}