using System;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthRelayTests
    {
        static GameSessionState New(){
            var s=new GameSessionState{runId="growth-relay-local-test"};
            Assert.IsTrue(SummerHomeOpening.TryBegin(s,"小满"));s.locationState.currentLocationId="location_home";
            return s;
        }
        static SummerStoryBeat At(GameSessionState s,string id,string a="")=>SummerStory.Interact(s,id,a);
        static void Choose(GameSessionState s,string id,string a) {
            Assert.That(At(s,id).choices,Does.Contain(a)); At(s,id,a);
        }
        static void ToAutumn(GameSessionState s) {
            Choose(s,"rest","calendar");At(s,"rest",GrowthRelay.Preview); At(s,"rest",GrowthRelay.Advance);
            Assert.True(GrowthRelay.InAutumn(s));
        }
        static GameSessionState Reload(GameSessionState s) {
            var codec=new SaveGameCodec(new SaveContentResolver());
            var scene=s.locationState.currentLocationId=="location_school" ? "SchoolFieldRoom":"HomeBedroomScene";
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/"+scene+".unity",0,null,Vector2.down))).Session;
        }
        [Test] public void PreviewAndCancelAreNotASeasonOrAFabricatedExperience(){
            var s=New(); Choose(s,"rest","calendar");At(s,"rest",GrowthRelay.Preview);
            At(s,"rest","quietExit");At(s,"rest",GrowthRelay.Advance);
            Assert.False(GrowthRelay.InAutumn(s));int day=s.summerStory.day;bool outBefore=s.summerStory.wentOut;
            ToAutumn(s);s=Reload(s);Assert.AreEqual(day,s.summerStory.day);Assert.AreEqual(outBefore,s.summerStory.wentOut);
            Assert.That(GrowthRelay.KnownFacts(s.summerChallenge),Is.Empty);Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge));
            Assert.That(SummerStory.TimeLabel(s),Does.Contain("六年级秋"));Assert.False(SummerStory.TickRoam(s,120f));
            var legacy=New();legacy.summerChallenge.growthExperienceVersion=0;Choose(legacy,"rest","calendar");
            Assert.That(legacy.summerStory.available,Does.Not.Contain(GrowthRelay.Preview));
            At(legacy,"rest",GrowthRelay.Preview);At(legacy,"rest",GrowthRelay.Advance);Assert.False(GrowthRelay.InAutumn(legacy));
        }
        [Test] public void RunnerCannotFinishBeforePhysicalHandoffOrWriteRecorderPage(){
            var s=New();ToAutumn(s);At(s,GrowthRelay.Table,GrowthRelay.Runner);Assert.That(s.summerChallenge.relayRole,Is.Null.Or.Empty);
            s.locationState.currentLocationId="location_school";Choose(s,GrowthRelay.Table,GrowthRelay.Runner);
            Assert.That(At(s,GrowthRelay.Line).choices,Does.Not.Contain(GrowthRelay.Finish));At(s,GrowthRelay.Line,GrowthRelay.Finish);
            Choose(s,GrowthRelay.Zone,GrowthRelay.Take);s=Reload(s);Assert.True(s.summerChallenge.relayReceived);
            Choose(s,GrowthRelay.Line,GrowthRelay.Finish);int stamp=GrowthRelay.CheckpointStamp(s);
            At(s,GrowthRelay.Line,GrowthRelay.Finish); s=Reload(s);Assert.AreEqual(stamp,GrowthRelay.CheckpointStamp(s));
            Assert.True(s.summerChallenge.relayRanFinish);Assert.False(s.summerChallenge.relayWroteResult);Assert.False(s.summerChallenge.relayObservedFinish);
            Assert.That(GrowthRelay.KnownFacts(s.summerChallenge),Has.Count.EqualTo(3));
        }
        [Test] public void RaceDayShopDoesNotReuseTheFrozenSummerStock()
        {
            var s=New();s.summerStory.iceDay=1;ToAutumn(s);s.locationState.currentLocationId="location_park";
            Assert.True(SummerStory.TryBuyCounterFood(s,"summer_ice_pop",out string _));
            Assert.That(SummerStory.CounterBlockReason(s,"summer_ice_pop"),Is.EqualTo("今天卖完了"));
            Assert.True(SummerStory.TryBuyCounterFood(s,SummerStory.HawId,out _));
            Assert.AreEqual(0,s.summerStory.hawDay);
            Assert.That(SummerStory.Glance(s),Does.Contain("接力报名"));
        }
        [Test] public void RecorderNeedsObservationThenWritingAndNeverTakesBaton(){
            var s=New();ToAutumn(s);s.locationState.currentLocationId="location_school";
            Choose(s,GrowthRelay.Table,GrowthRelay.Recorder);Assert.That(At(s,GrowthRelay.Table).choices,Does.Not.Contain(GrowthRelay.Write));
            At(s,GrowthRelay.Table,GrowthRelay.Write);Assert.False(s.summerChallenge.relayWroteResult);
            Choose(s,GrowthRelay.Line,GrowthRelay.Observe);s=Reload(s);Assert.True(s.summerChallenge.relayObservedFinish);Assert.False(s.summerChallenge.relayWroteResult);
            Choose(s,GrowthRelay.Table,GrowthRelay.Write);s=Reload(s);
            Assert.True(s.summerChallenge.relayWroteResult);Assert.False(s.summerChallenge.relayReceived);Assert.False(s.summerChallenge.relayRanFinish);
            Assert.That(string.Join(" ",GrowthRelay.KnownFacts(s.summerChallenge)),Does.Contain("红队在前"));
            Assert.That(At(s,GrowthRelay.Table).choices,Does.Not.Contain(GrowthRelay.Write));
        }
    }
}
