using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthRelayBattleTests
    {
        const string FieldPath="Assets/Scenes/StudentGrowth/Maps/SchoolFieldRoom.unity";

        static GameSessionState Runner(bool trained=false)
        {
            var s=new GameSessionState{runId="growth-b01-test"};
            Assert.True(SummerHomeOpening.TryBegin(s,"小满"));
            s.summerChallenge.growthSeason=GrowthRelay.Season;
            s.summerChallenge.relayRole=GrowthRelay.Runner;
            s.summerChallenge.growthAfternoon=new GrowthAfternoonState{started=true,fullWeek=true,weekDay=GrowthMeetWeek.Friday,
                minute=GrowthMeetWeek.RaceStarts,weekRegistration=GrowthRelay.Runner,trained=trained};
            s.locationState.currentLocationId="location_school";
            return s;
        }

        static BattleEngine Engine(GameSessionState s)
        {
            var cfg=GrowthRelayBattle.Create(s);
            Assert.NotNull(cfg);
            var compiled=BattleCompiler.Prepare(cfg,cfg.loanDeck);
            Assert.True(compiled.Success,string.Join("; ",compiled.Errors));
            Assert.AreEqual(6,compiled.Definition.Deck.Select(c=>c.Id).Distinct().Count());
            return new BattleEngine(compiled.Definition,s.playerState,"test","b01",new BattleRandom(1));
        }

        static BattleCardPreview Preview(BattleEngine e,string key)
        {
            var card=e.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==key);
            return e.GetCardPreview(card.InstanceId);
        }

        static BattleActionReceipt Play(BattleEngine e,string key)
        {
            var card=Preview(e,key);
            return e.TryPlayCard(new BattleRequest("test","b01",card.State.Revision,Guid.NewGuid().ToString(),card.Card.InstanceId,null));
        }

        [Test] public void TacticPreviewMatchesPlayAndNeedsActualPrepOrAction()
        {
            var s=Runner();var e=Engine(s);
            Assert.AreEqual(3,e.Snapshot().InPile(BattlePile.Hand).Count);
            Assert.AreEqual(2,Preview(e,GrowthRelayBattle.Signal).ProgressChange);
            Assert.That(Preview(e,GrowthRelayBattle.Cadence).Summary,Does.Contain("队友准备好了"));
            var first=Play(e,GrowthRelayBattle.Cadence);
            Assert.True(first.Accepted);Assert.AreEqual(0,first.State.Progress);Assert.AreEqual(1,first.State.Energy);
            Assert.That(GrowthRelayBattle.Cue(first.State),Does.Contain("已跟上"));
            Assert.AreEqual(9,Preview(e,GrowthRelayBattle.Signal).ProgressChange);
            var second=Play(e,GrowthRelayBattle.Signal);
            Assert.AreEqual(9,second.State.Progress);Assert.AreEqual(BattleOutcome.Victory,e.Result.Outcome);
            Assert.False(s.summerChallenge.relayReceived,"engine is isolated until formal settlement");
            e=Engine(Runner(true));Assert.AreEqual(9,Preview(e,GrowthRelayBattle.Signal).ProgressChange);
        }

        [Test] public void ProvenanceControlsIndependentSixSlotsAndActuallyChangesOpening()
        {
            var s=Runner();
            var p=GrowthMeetWeek.Data(s);p.relayUsesFeature=true; // stale config cannot bypass source check
            Assert.True(SummerChallengeRules.Knows(s.summerChallenge,GrowthFirstExperience.MethodId));
            CollectionAssert.DoesNotContain(GrowthRelayBattle.Slots(s),GrowthRelayBattle.Landmark);
            Assert.AreEqual(0,s.deckState.masterDeck.Count);
            p.relayUsesFeature=false;s.summerChallenge.c07FirstSource=GrowthFirstExperience.OldStreet;
            var beat=SummerStory.Interact(s,GrowthRelay.Zone);
            CollectionAssert.Contains(beat.choices,GrowthRelayBattle.Deck);
            beat=SummerStory.Interact(s,GrowthRelay.Zone,GrowthRelayBattle.Deck);
            CollectionAssert.Contains(beat.choices,GrowthRelayBattle.Equip);
            SummerStory.Interact(s,GrowthRelay.Zone,GrowthRelayBattle.Equip);
            CollectionAssert.Contains(GrowthRelayBattle.Slots(s),GrowthRelayBattle.Landmark);
            var e=Engine(s);
            Assert.AreEqual(1,Preview(e,GrowthRelayBattle.Landmark).ProgressChange);
            Assert.AreEqual(1,Play(e,GrowthRelayBattle.Landmark).State.Progress);
            Assert.AreEqual(8,Preview(e,GrowthRelayBattle.Signal).ProgressChange);
            Assert.AreEqual(BattleOutcome.Victory,Play(e,GrowthRelayBattle.Signal).Result.Outcome);
            var recovery=Engine(s);
            Assert.AreEqual(2,Play(recovery,GrowthRelayBattle.Signal).State.Progress);
            Assert.AreEqual(7,Preview(recovery,GrowthRelayBattle.Landmark).ProgressChange);
            var rescued=Play(recovery,GrowthRelayBattle.Landmark).Result;
            Assert.AreEqual(BattleOutcome.Victory,rescued.Outcome);
            Assert.True(GrowthRelayBattle.TrySettle(s,rescued,out _));
            Assert.AreEqual(GrowthFirstExperience.OldStreet,s.summerChallenge.c07FirstSource);
            Assert.False(CampusWeekDeck.IsActive(s));Assert.AreEqual(0,s.deckState.masterDeck.Count);
        }

        [Test] public void LostExchangePersistsOnceButDoesNotBecomeFinishOrWatching()
        {
            var s=Runner();var p=GrowthMeetWeek.Data(s);
            var e=Engine(s);Assert.AreEqual(2,Play(e,GrowthRelayBattle.Signal).State.Progress);
            Play(e,GrowthRelayBattle.Cadence);
            var end=e.TryEndTurn(new BattleRequest("test","b01",e.Snapshot().Revision,"end"));
            Assert.AreEqual(BattleOutcome.Defeat,end.Result.Outcome);
            Assert.True(GrowthRelayBattle.TrySettle(s,end.Result,out string note));
            Assert.That(note,Does.Contain("替补"));
            Assert.AreEqual(GrowthMeetWeek.RaceStarts+5,p.minute);
            Assert.False(GrowthRelayBattle.TrySettle(s,end.Result,out _));
            Assert.False(s.summerChallenge.relayReceived||s.summerChallenge.relayRanFinish||p.sawRace);
            var c=new SaveGameCodec(new SaveContentResolver());
            s=c.Decode(c.Encode(c.Capture(s,FieldPath,0,null,Vector2.down))).Session;
            Assert.AreEqual(GrowthRelayBattle.Dropped,GrowthMeetWeek.Data(s).relayBattleOutcome);
            Assert.That(SummerStory.Interact(s,GrowthRelay.Zone).choices,Does.Not.Contain(GrowthRelayBattle.Start));
            Assert.That(SummerStory.Interact(s,GrowthRelay.Zone).choices,Does.Not.Contain(GrowthRelay.Take));
        }

        [Test] public void PriorStandaloneResultIsArchivedWithoutBecomingThisFriday()
        {
            var s=Runner();var p=GrowthMeetWeek.Data(s);
            p.fullWeek=p.started=false;p.weekRegistration=null;s.summerChallenge.relayRole=null;
            void Pick(string at,string a) { Assert.That(SummerStory.Interact(s,at).choices,Does.Contain(a));SummerStory.Interact(s,at,a); }
            Pick(GrowthRelay.Table,GrowthRelay.Recorder);
            Pick(GrowthRelay.Line,GrowthRelay.Observe);
            Pick(GrowthRelay.Table,GrowthRelay.Write);
            Assert.True(s.summerChallenge.relayWroteResult);
            s.locationState.currentLocationId="location_home";
            var beat=SummerStory.Interact(s,"desk");
            Assert.That(beat.choices,Does.Contain(GrowthMeetWeek.PreviewStart));
            beat=SummerStory.Interact(s,"desk",GrowthMeetWeek.PreviewStart);
            Assert.That(beat.text,Does.Contain("另外保留"));
            Assert.True(s.summerChallenge.relayWroteResult,"preview is read-only");
            SummerStory.Interact(s,"desk",GrowthMeetWeek.Start);
            Assert.False(s.summerChallenge.relayWroteResult||s.summerChallenge.relayObservedFinish);
            Assert.IsNull(s.summerChallenge.relayRole);Assert.IsNull(p.weekRegistration);
            Assert.True(p.priorRelayScore);Assert.True(GrowthRelay.HasScoreSheet(s.summerChallenge));
            var codec=new SaveGameCodec(new SaveContentResolver());
            s=codec.Decode(codec.Encode(codec.Capture(s,FieldPath,0,null,Vector2.down))).Session;
            Assert.False(s.summerChallenge.relayWroteResult);
            Assert.True(GrowthRelay.HasScoreSheet(s.summerChallenge));
            Assert.That(SummerStory.JournalEntries(s).Find(x=>x.TaskId=="growth_relay_prior_notes").Description,Does.Contain("红队在前"));
        }

        [Test] public void RegistrationWatchingLateAndLegacyDoNotFabricateFormalAttempt()
        {
            var s=Runner();var p=GrowthMeetWeek.Data(s);
            p.weekDay=GrowthMeetWeek.Thursday;Assert.False(GrowthRelayBattle.CanAttempt(s));
            p.weekDay=GrowthMeetWeek.Friday;p.sawRace=true;Assert.False(GrowthRelayBattle.CanAttempt(s));
            p.sawRace=false;p.weekRegistration=GrowthRelay.Recorder;
            Assert.False(GrowthRelayBattle.CanAttempt(s));
            p.weekRegistration=GrowthRelay.Runner;p.minute=GrowthMeetWeek.RaceEnds-2;
            Assert.That(SummerStory.Interact(s,GrowthRelay.Zone).choices,Does.Not.Contain(GrowthRelay.Take));
            p.fullWeek=false;p.started=false;
            Assert.That(SummerStory.Interact(s,GrowthRelay.Zone).choices,Does.Contain(GrowthRelay.Take));
            Assert.False(GrowthRelayBattle.CanAttempt(s));Assert.IsNull(p.relayBattleOutcome);
        }
    }
}
