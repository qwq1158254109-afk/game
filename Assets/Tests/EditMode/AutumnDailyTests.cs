using NUnit.Framework;
using Newtonsoft.Json;
using UnityEngine;
using static StudentGrowth.AutumnDayLife;
namespace StudentGrowth.Tests
{
    public sealed class AutumnDailyTests
    {
        static GameSessionState Start(){
            var s=new GameSessionState{runId="ordinary-class-days"};
            Assert.True(SummerHomeOpening.TryBegin(s,"小满"));s.summerChallenge.growthSeason=GrowthRelay.Season;
            s.locationState.currentLocationId="location_home";s.playerState.energy=s.playerState.maxEnergy=60;
            Assert.Contains(Enter,SummerStory.Interact(s,"rest").choices);SummerStory.Interact(s,"rest",Enter);
            Assert.True(Active(s));Assert.IsNull(s.summerChallenge.growthAfternoon);return s;
        }
        [Test] public void LessonCanSkipStraightToGateWithoutAnySportHistory(){
            var s=Start();var b=SummerStory.Interact(s,"rest","dBell");
            Assert.AreEqual("school",b.destination);Assert.AreEqual(960,D(s).minute);Assert.IsNull(s.summerChallenge.relayRole);
            Assert.AreEqual(40,Left(D(s)));Assert.IsEmpty(SummerStory.Hint(s));}
        [TestCase(true,10)] [TestCase(false,40)] public void MorningHomeworkAndAfternoonAssignment(bool work,int expected){
            var s=Start();var d=D(s);TakeOver(d,Lunch);
            if(work){for(int i=0;i<2;i++)Work(s,0);for(int i=0;i<4;i++)Work(s,1);}
            else{ s.locationState.currentLocationId="location_school";SummerStory.Interact(s,ClassDesk);SummerStory.Interact(s,ClassDesk,"dNap");}
            TakeOver(d,Bell);Assert.AreEqual(expected,Left(d));}
        [Test] public void PauseSaveLoadAndReplayOfTheSameButtonNeverDoubleCharges(){
            var s=Start();var d=D(s);TakeOver(d,Lunch);s.locationState.currentLocationId="location_school";SummerStory.Interact(s,ClassDesk);
            int e=s.playerState.energy;SummerStory.Interact(s,ClassDesk,"dWork");SummerStory.Interact(s,ClassDesk,"dW1");
            Assert.AreEqual(Lunch,d.minute);Assert.AreEqual(e,s.playerState.energy);
            SummerStory.Interact(s,ClassDesk,"dX1");Assert.AreEqual(5,d.books[0].maths);Assert.AreEqual(Lunch+5,d.minute);
            SummerStory.Interact(s,ClassDesk,"dClose");SummerStory.Interact(s,ClassDesk,"dX1");Assert.AreEqual(5,d.books[0].maths);
            s.summerChallenge.dailyLife=JsonConvert.DeserializeObject<AutumnDailyRecord>(JsonConvert.SerializeObject(d));d=D(s);
            Work(s,1);Assert.AreEqual(10,d.books[0].maths);Assert.AreEqual(e-1,s.playerState.energy);}
        [TestCase(true)] [TestCase(false)] public void TwoPagesAndBookmarkPersistWithoutInventingCompanions(bool pack){
            var s=Start();var d=D(s);TakeOver(d,Recess);Assert.True(Sketch(d));Assert.True(Sketch(d));TakeOver(d,Bell);
            Assert.True(Read(d,true,false));d.inBag=pack;Sleep(s);TakeOver(d,Recess);Assert.AreEqual(2,d.sketches);
            Assert.True(Sketch(d));Assert.That(Pages(d),Does.Contain("落地"));Assert.AreEqual(pack,Read(d,false,false));int page=d.bookmark;TakeOver(d,Bell);
            Assert.True(Read(d,true,true));Assert.AreEqual(page,d.bookmark);Assert.IsFalse(s.summerStory.returnedByHand);Assert.IsNull(s.summerChallenge.growthAfternoon);}
        [Test] public void HandsOnAndRoutineExerciseHaveEqualTimeCostButOnlyRealKicksHaveDetail(){
            var a=Start();var b=Start();TakeOver(D(a),Bell);TakeOver(D(b),Bell);for(int i=0;i<8;i++)Assert.True(Practice(a,5,true,1));
            Assert.True(Practice(b,40,false));Assert.AreEqual(D(a).minute,D(b).minute);Assert.AreEqual(40,D(a).practiceMinutes);
            Assert.AreEqual(a.playerState.energy,b.playerState.energy);Assert.AreEqual(8,D(a).kicks);Assert.Zero(D(b).kicks);Assert.Zero(D(a).steady);
            Assert.AreEqual(-1,Judge(.6f,.12f));Assert.Zero(Judge(1.04f,.12f));Assert.AreEqual(1,Judge(1.2f,.12f));}
        [Test] public void EmptyPocketsAndTiredCanAlwaysReadAndGoToBedWithoutClearingHomework(){
            var s=Start();var d=D(s);TakeOver(d,Bell);s.playerState.energy=0;
            Assert.False(Practice(s,40,false));Assert.True(Read(d,true,false));Sleep(s);Assert.AreEqual(2,d.day);
            Assert.AreEqual(40,Left(d));Assert.Greater(s.playerState.energy,0);Assert.AreEqual(410,d.minute);}
    }
}
