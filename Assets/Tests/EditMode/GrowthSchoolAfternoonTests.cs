using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthSchoolAfternoonTests
    {
        static GameSessionState Fresh() {
            var s=new GameSessionState{runId="growth-wednesday-unit"};
            Assert.True(SummerHomeOpening.TryBegin(s,"小满"));s.summerChallenge.growthSeason=GrowthRelay.Season;
            s.locationState.currentLocationId="location_home";
            return s;
        }
        static void Pick(GameSessionState s,string id,string key,bool open=true) {
            if(open)SummerStory.Interact(s,id);
            Assert.That(s.summerStory.available,Does.Contain(key));SummerStory.Interact(s,id,key);
        }
        static void Draft(GameSessionState s){
            Pick(s,"desk",GrowthSchoolAfternoon.Open);
        }
        static void Start(GameSessionState s) {
            Pick(s,"desk",GrowthSchoolAfternoon.StartPreview);
            Pick(s,"desk",GrowthSchoolAfternoon.Start,false);s.locationState.currentLocationId="location_school";
        }
        static GameSessionState Reload(GameSessionState s) {
            var codec=new SaveGameCodec(new SaveContentResolver());
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/SchoolFrontGateRoom.unity",0,null,Vector2.down))).Session;
        }
        [Test] public void PlacingMultiplePlansDoesNotConsumeTimeMoneyEnergyOrLearn(){
            var s=Fresh();Draft(s);
            int energy=s.playerState.energy,money=s.playerState.money;
            Pick(s,"desk",GrowthSchoolAfternoon.Edit,false);Pick(s,"desk",GrowthSchoolAfternoon.Read,false);
            Pick(s,"desk",GrowthSchoolAfternoon.Edit,false);Pick(s,"desk",GrowthSchoolAfternoon.Reorder,false);
            Pick(s,"desk",GrowthSchoolAfternoon.Rotate,false);
            CollectionAssert.AreEqual(new[]{"read","study"},GrowthSchoolAfternoon.Data(s).plan);
            Assert.AreEqual(energy,s.playerState.energy);Assert.AreEqual(money,s.playerState.money);
            Assert.False(GrowthSchoolAfternoon.Active(s));
            Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge));
        }
        [Test] public void WednesdayPauseAndRemainderCanReloadWithoutDuplicateReward(){
            var s=Fresh();Draft(s);Start(s);var p=GrowthSchoolAfternoon.Data(s);
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.AskChoice);
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.Show,false);
            Assert.That(p.response,Is.Null.Or.Empty);Assert.AreEqual(960,p.minute);
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.StudyChoice,false);
            Pick(s,GrowthSchoolAfternoon.Bell,"commit_"+GrowthSchoolAfternoon.StudyChoice,false);
            Assert.True(GrowthSchoolAfternoon.RunOne(s,out _));Assert.AreEqual(1010,p.minute);
            s=Reload(s);p=GrowthSchoolAfternoon.Data(s);int e=s.playerState.energy;
            Assert.AreEqual(1,p.cursor);Assert.AreEqual(45,p.studyMinutes);
            Assert.False(GrowthSchoolAfternoon.RunOne(s,out _));Assert.AreEqual(e,s.playerState.energy);
            Assert.False(p.asked||p.trained||p.observed);Assert.That(s.summerChallenge.relayRole,Is.Null.Or.Empty);
        }
        [Test] public void QueuingRealLibraryTravelDoesNotAwardAnythingAndManualArrivalIsNotChargedAgain()
        {
            var s=Fresh();Draft(s);Start(s);var p=GrowthSchoolAfternoon.Data(s);p.response="study";
            int e=s.playerState.energy;GrowthSchoolAfternoon.QueueLibrary(p,"campus",false);
            Assert.AreEqual(e,s.playerState.energy);Assert.AreEqual(0,p.cursor);Assert.AreEqual(960,p.minute);
            s=Reload(s);p=GrowthSchoolAfternoon.Data(s);Assert.AreEqual(-1,p.pendingLibraryCursor);
            Assert.True(GrowthSchoolAfternoon.RunOne(s,out _,"library"));
            Assert.AreEqual(1005,p.minute);Assert.AreEqual(45,p.studyMinutes);
        }
        [Test] public void NoEnergyOrLibraryClosedRejectsAnActivityWithoutAdvancingCursor(){
            var s=Fresh();Draft(s);Start(s);var p=GrowthSchoolAfternoon.Data(s);p.response="study";
            s.playerState.energy=2;Assert.False(GrowthSchoolAfternoon.RunOne(s,out var low));StringAssert.Contains("精力",low);
            Assert.AreEqual(0,p.cursor);Assert.AreEqual(960,p.minute);
            s.playerState.energy=50;p.minute=17*60+40;
            Assert.False(GrowthSchoolAfternoon.RunOne(s,out var shut));StringAssert.Contains("关门",shut);Assert.AreEqual(0,p.cursor);
        }
        [Test] public void LateArrivalCanOnlyWatchAndWeekDoesNotCompleteOrRegisterForYou(){
            var s=Fresh();Draft(s);Start(s);var p=GrowthSchoolAfternoon.Data(s);
            p.minute=17*60+10;
            Assert.That(SummerStory.Interact(s,GrowthSchoolAfternoon.Track).choices,Does.Not.Contain(GrowthSchoolAfternoon.Watch));
            p.minute=16*60+55;
            Assert.That(SummerStory.Interact(s,GrowthSchoolAfternoon.Track).choices,Does.Not.Contain(GrowthSchoolAfternoon.Train));
            Pick(s,GrowthSchoolAfternoon.Track,GrowthSchoolAfternoon.Watch,false);
            Assert.True(p.observed);Assert.False(p.trained||s.summerChallenge.relayReceived||s.summerChallenge.relayWroteResult);
            s.locationState.currentLocationId="location_home";
            Assert.That(SummerStory.Interact(s,"rest").choices,Does.Not.Contain(GrowthOrdinary.WinterPreview));
            Pick(s,"rest",GrowthSchoolAfternoon.FinishPreview,false);
            Pick(s,"rest",GrowthSchoolAfternoon.Finish,false);
            Assert.True(p.closed);Assert.That(SummerStory.Interact(s,"rest").choices,Does.Contain(GrowthOrdinary.WinterPreview));
        }
    }
}
