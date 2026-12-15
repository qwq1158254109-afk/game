using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekSaveContractTests
    {
        const string School = "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity";
        const string Home = "Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity";
        string tempRoot;
        ISaveContentResolver content;

        [SetUp] public void SetUp()
        {
            // No runtime singleton, PlayerPrefs, personal save directory, or live game scene is accessed.
            tempRoot = Path.Combine(Path.GetFullPath(Path.GetTempPath()), "CampusWeekSaveContract-" + Guid.NewGuid().ToString("N"));
            content = SaveContentResolver.CreateRuntime();
        }

        [TearDown] public void CleanUp()
        {
            if (!string.IsNullOrEmpty(tempRoot) && Directory.Exists(tempRoot) &&
                string.Equals(Path.GetDirectoryName(tempRoot), Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) &&
                Path.GetFileName(tempRoot).StartsWith("CampusWeekSaveContract-", StringComparison.Ordinal))
                Directory.Delete(tempRoot, true);
        }

        SaveLoadService Open(string directory, GameSessionState state = null, string scene = School)
        {
            var codec = new SaveGameCodec(content);
            var service = new SaveLoadService(new SaveSlotRepository(directory), codec,
                state == null ? (Func<SaveGameRecord>)null : () => codec.Capture(state, scene, 123, new Vector2(2,3), Vector2.left), null);
            if (state != null)
            {
                service.Lifetime = new GameSessionLifetime();
                service.Lifetime.Begin(state.runId); // Exercise the sequenced, checked write used by the game.
            }
            return service;
        }

        static void Drain(IEnumerator work)
        {
            while (work.MoveNext())
                if (work.Current is IEnumerator nested) Drain(nested);
        }

        static void RequireSave(Func<Action<SaveOperationResult>,IEnumerator> operation)
        {
            SaveOperationResult result = null;
            Drain(operation(r => result = r));
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Success, Is.True, result.ErrorCode);
        }

        static LoadedGameState Read(SaveLoadService service, int index)
        {
            LoadOperationResult result = null;
            Drain(service.LoadAsync(new SaveSlotId(index), r => result = r));
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Success, Is.True, result.ErrorCode);
            return result.State;
        }

        static SaveSlotSummary Latest(SaveLoadService service, int slot)
        {
            var found = service.Latest(out string notice);
            Assert.That(notice, Is.Null);
            Assert.That(found, Is.Not.Null);
            Assert.That(found.SlotId.Value, Is.EqualTo(slot));
            return found;
        }

        static void AdvanceTo(GameSessionState s, int day, TimePeriod period)
        {
            for (int i = 0; i < 20; i++)
            {
                if (CampusWeekV2.Day(s) == day && CampusWeekV2.Moment(s) == period) return;
                Assert.That(CampusWeekV2.TryAdvanceBlock(s, out string reason), Is.True, reason);
            }
            Assert.Fail("Calendar did not reach " + day + " / " + period);
        }

        static GameSessionState StartCampus(string name)
        {
            var s = new GameSessionState { runId = Guid.NewGuid().ToString("N") };
            Assert.That(CampusWeekIdentity.Initialize(s, name));
            Assert.That(CampusWeekIdentity.ChooseBlocks(s, true));
            Assert.That(CampusWeekIdentity.PackBag(s));
            return s;
        }

        static void RejectSave(string error, Func<Action<SaveOperationResult>,IEnumerator> operation)
        {
            SaveOperationResult result = null;
            Drain(operation(r => result = r));
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo(error));
        }

        [Test]
        public void NewSameNamedRunCannotOverwriteAnotherCharactersAutomaticOrManualSlot()
        {
            string week = CampusWeekIdentity.SaveDirectory(tempRoot);
            var original = StartCampus("阿遥");
            var old = Open(week, original, Home);
            var automatic = new SaveSlotId(0);
            var manual = new SaveSlotId(1);
            var empty = new SaveSlotId(2);
            RequireSave(done => old.AutoSaveAsync(done));
            RequireSave(done => old.SaveExpectedAsync(manual, null, false, done));
            var repository = new SaveSlotRepository(week);
            var oldAuto = repository.ReadSummary(automatic);
            var oldManual = repository.ReadSummary(manual);

            var next = StartCampus("阿遥");
            Assert.That(next.runId, Is.Not.EqualTo(original.runId));
            var save = Open(week, next, Home);
            var checkpoint = new SaveGameCodec(content).Capture(next, Home, 120, null, Vector2.down);
            RejectSave("SAVE_CAMPUS_AUTOMATIC_OTHER_RUN",
                done => save.SaveSnapshotAsync(checkpoint, save.Lifetime.RuntimeSessionId, done));
            RejectSave("SAVE_CAMPUS_AUTOMATIC_OTHER_RUN",
                done => save.SaveExpectedAsync(automatic, oldAuto.Revision, true, done));
            RejectSave("SAVE_CAMPUS_OTHER_RUN",
                done => save.SaveExpectedAsync(manual, oldManual.Revision, false, done));
            Assert.That(repository.ReadSummary(empty).IsEmpty, Is.True,
                "A blocked checkpoint must never claim a manual slot.");
            StringAssert.Contains("手动槽", new MenuTextService().Notice("SAVE_CAMPUS_AUTOMATIC_OTHER_RUN"));

            RequireSave(done => save.SaveExpectedAsync(empty, null, false, done));
            var mine = repository.ReadSummary(empty);
            next.playerState.money = 42;
            RequireSave(done => save.SaveExpectedAsync(empty, mine.Revision, false, done));
            var restarted = Open(week);
            Assert.That(Latest(restarted, 2).RunId, Is.EqualTo(next.runId));
            Assert.That(Read(restarted, 2).Session.playerState.money, Is.EqualTo(42));
            Assert.That(repository.ReadSummary(automatic).Revision, Is.EqualTo(oldAuto.Revision));
            Assert.That(repository.ReadSummary(manual).Revision, Is.EqualTo(oldManual.Revision));
        }

        [Test]
        public void CompletedWeekCheckpointCanBeReadBackForJournalWithoutResettling()
        {
            var s = StartCampus("小满");
            Assert.That(CampusWeekSocial.Meet(s, true));
            AdvanceTo(s, 2, TimePeriod.Morning);
            Assert.That(CampusWeekSocial.AnswerInvite(s, CampusWeekSocial.InviteChoice.Today));
            AdvanceTo(s, 2, TimePeriod.Afternoon);
            Assert.That(CampusWeekSocial.TryKeep(s, out string promise), Is.True, promise);
            AdvanceTo(s, 5, TimePeriod.Morning);
            var settle = typeof(CampusWeekV2).GetMethod("SettleQuiz",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(settle, Is.Not.Null);
            Assert.That(settle.Invoke(null, new object[] { s, 61 }), Is.True);
            AdvanceTo(s, 5, TimePeriod.Evening);
            Assert.That(CampusWeekV2.TryFinishWeek(s, 2, out string finish), Is.True, finish);
            string expectedPreview = CampusWeekJournal.Preview(s);
            string expectedMemory = CampusWeekSocial.JournalLine(s);
            s.locationState.currentLocationId = "location_home";

            string week = CampusWeekIdentity.SaveDirectory(tempRoot);
            var continued = Open(week, s, Home);
            var checkpoint = new SaveGameCodec(content).Capture(s, Home, 333, null, Vector2.down);
            RequireSave(done => continued.SaveSnapshotAsync(checkpoint, continued.Lifetime.RuntimeSessionId, done));

            var reader = Open(week);
            var summary = Latest(reader, 0);
            Assert.That(summary.CampusWeekCompleted, Is.True);
            StringAssert.Contains("可回看周记", new MenuTextService().Slot(summary));
            var loaded = Read(reader, 0).Session;
            Assert.That(CampusWeekV2.IsComplete(loaded), Is.True);
            Assert.That(CampusWeekV2.QuizScore(loaded), Is.EqualTo(61));
            Assert.That(CampusWeekJournal.Preview(loaded), Is.EqualTo(expectedPreview));
            Assert.That(CampusWeekSocial.JournalLine(loaded), Is.EqualTo(expectedMemory));
            StringAssert.Contains("再约同桌", expectedPreview);
            StringAssert.Contains("半张画", expectedMemory);
            Assert.That(CampusWeekV2.TryFinishWeek(loaded, 0, out _), Is.False);
        }

        [TestCase(CampusWeekSocial.InviteChoice.Today, 2)]
        [TestCase(CampusWeekSocial.InviteChoice.ThursdayInstead, 4)]
        public void ManualInviteCanBePlayedAfterFreshLoadAndLaterCheckpointWinsOnlyInWeekSlots(
            CampusWeekSocial.InviteChoice choice, int promisedDay)
        {
            // Put a real classic save in the SAME numbered manual and automatic slots.
            var classic = new GameSessionState { runId = Guid.NewGuid().ToString("N") };
            classic.playerState.money = 73;
            var old = Open(tempRoot, classic, Home);
            var manual = new SaveSlotId(1);
            RequireSave(done => old.SaveExpectedAsync(manual, null, false, done));
            RequireSave(done => old.AutoSaveAsync(done));
            var classicAuto = Latest(Open(tempRoot), 0);
            var classicManualRevision = new SaveSlotRepository(tempRoot).ReadSummary(manual).Revision;

            var s = new GameSessionState { runId = Guid.NewGuid().ToString("N") };
            Assert.That(CampusWeekIdentity.Initialize(s, "阿遥"));
            Assert.That(CampusWeekIdentity.ChooseBlocks(s, true));
            Assert.That(CampusWeekIdentity.PackBag(s));
            Assert.That(CampusWeekSocial.Meet(s, true));
            AdvanceTo(s, 2, TimePeriod.Morning);
            Assert.That(CampusWeekSocial.AnswerInvite(s, choice));
            AdvanceTo(s, 2, TimePeriod.Afternoon);
            s.locationState.currentLocationId = "location_school";
            string week = CampusWeekIdentity.SaveDirectory(tempRoot);
            var write = Open(week, s);
            RequireSave(done => write.SaveExpectedAsync(manual, null, false, done));

            var weekReader = Open(week);
            var before = Latest(weekReader, 1);
            var pending = Read(weekReader, 1);
            var resumed = pending.Session;
            Assert.That(resumed, Is.Not.SameAs(s));
            Assert.That(resumed.runId, Is.EqualTo(s.runId));
            Assert.That(CampusWeekIdentity.NameOf(resumed), Is.EqualTo("阿遥"));
            Assert.That(resumed.playerState.money, Is.EqualTo(20));
            Assert.That(resumed.timeActionState.currentDay, Is.EqualTo(2));
            Assert.That(resumed.timeActionState.currentPeriod, Is.EqualTo(TimePeriod.Afternoon));
            Assert.That(resumed.stageState.remainingTime, Is.EqualTo(7));
            Assert.That(resumed.locationState.currentLocationId, Is.EqualTo("location_school"));
            Assert.That(pending.Record.scenePath, Is.EqualTo(School));
            Assert.That(pending.Record.hasPlayerPosition && pending.Record.playerX == 2 && pending.Record.playerY == 3);
            Assert.That(resumed.HasStoryFlag(choice == CampusWeekSocial.InviteChoice.Today ? CampusWeekSocial.Tuesday : CampusWeekSocial.Thursday));
            Assert.That(CampusWeekSocial.DueNow(resumed), Is.EqualTo(promisedDay == 2));
            CollectionAssert.AreEqual(s.deckState.masterDeck.Select(c => c.cardId), resumed.deckState.masterDeck.Select(c => c.cardId));

            AdvanceTo(resumed, promisedDay, TimePeriod.Afternoon);
            Assert.That(CampusWeekSocial.TryKeep(resumed, out string receipt), Is.True, receipt);
            AdvanceTo(resumed, promisedDay + 1, TimePeriod.Morning);
            resumed.locationState.currentLocationId = "location_home";
            var checkpoint = new SaveGameCodec(content).Capture(resumed, Home, 240, new Vector2(-1,4), Vector2.down);
            var continued = Open(week, resumed, Home);
            RequireSave(done => continued.SaveSnapshotAsync(checkpoint, continued.Lifetime.RuntimeSessionId, done));

            var afterRestart = Open(week);
            var after = Latest(afterRestart, 0);
            Assert.That(after.Sequence, Is.GreaterThan(before.Sequence));
            Assert.That(after.CampusPlayerName, Is.EqualTo("阿遥"));
            var latest = Read(afterRestart, after.SlotId.Value);
            Assert.That(latest.Record.scenePath, Is.EqualTo(Home));
            Assert.That(latest.Session.locationState.currentLocationId, Is.EqualTo("location_home"));
            Assert.That(latest.Session.timeActionState.currentDay, Is.EqualTo(promisedDay + 1));
            Assert.That(latest.Session.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.That(CampusWeekSocial.Relationship(latest.Session), Is.EqualTo(3));
            Assert.That(CampusWeekDeck.Owned(latest.Session, CampusWeekDeck.IdPrefix + "shared_sketch"), Is.Not.Null);
            Assert.That(CampusWeekSocial.TryKeep(latest.Session, out _), Is.False);

            var untouched = Read(afterRestart, 1).Session;
            Assert.That(untouched.HasStoryFlag(CampusWeekSocial.Kept), Is.False);
            Assert.That(CampusWeekDeck.Owned(untouched, CampusWeekDeck.IdPrefix + "shared_sketch"), Is.Null);
            var classicReader = Open(tempRoot);
            Assert.That(Latest(classicReader, 0).Revision, Is.EqualTo(classicAuto.Revision));
            Assert.That(new SaveSlotRepository(tempRoot).ReadSummary(manual).Revision, Is.EqualTo(classicManualRevision));
            Assert.That(Read(classicReader, 1).Session.playerState.money, Is.EqualTo(73));
            Assert.That(CampusWeekV2.IsActive(Read(classicReader, 0).Session), Is.False);
        }
    }
}
