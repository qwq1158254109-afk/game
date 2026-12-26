using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthJuniorTests
    {
        const string Bed="rest";
        static void Pick(GameSessionState s,string at,string action,bool open=true){
            if(open)SummerStory.Interact(s,at);
            Assert.That(s.summerStory.available,Does.Contain(action)); SummerStory.Interact(s,at,action);
        }
        static GameSessionState NewAtSummerEnd() {
            var s=new GameSessionState{runId="junior-save-test"};Assert.True(SummerHomeOpening.TryBegin(s,"阿满"));
            s.summerChallenge.growthSeason=GrowthFarewell.Season;s.summerChallenge.farewellPhase=2;s.locationState.currentLocationId="location_home";
            return s;
        }
        static void Junior(GameSessionState s){
            Pick(s,Bed,GrowthJunior.Preview);Pick(s,Bed,GrowthJunior.Enter,false);
            s.locationState.currentLocationId="location_school";
        }
        static GameSessionState Reload(GameSessionState s){
            var c=new SaveGameCodec(new SaveContentResolver());
            return c.Decode(c.Encode(c.Capture(s,"Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity",0,null,Vector2.down))).Session;
        }
        static void Building(GameSessionState s)=>GrowthJunior.ApplyDoorArrival(s,CampusFrontGate.SceneName,CampusSchoolWalk.Corridor,CampusFrontGate.HallArrival);
        static void CorrectDoor(GameSessionState s)=>GrowthJunior.ApplyDoorArrival(s,CampusSchoolWalk.Corridor,CampusSchoolWalk.Classroom,GrowthJunior.ClassArrival);
        [Test] public void ConfirmAfterTheMoveNeverFillsSummerAbsence(){
            var s=NewAtSummerEnd();s.summerChallenge.farewellPhase=1;
            Assert.That(SummerStory.Interact(s,Bed).choices,Does.Not.Contain(GrowthJunior.Preview));
            s.summerChallenge.farewellPhase=2;
            Pick(s,Bed,GrowthJunior.Preview);Pick(s,Bed,"later",false);Assert.False(GrowthJunior.Active(s));
            Junior(s);s=Reload(s);Assert.True(GrowthJunior.Active(s));Assert.AreEqual(2,s.summerChallenge.farewellPhase);
            Assert.False(GrowthFarewell.NeighborVisible(s));Assert.That(GrowthFarewell.Facts(s.summerChallenge),Is.Empty);
        }
        [Test] public void ActualSignThenCorrectDoorCanEarnFirstOriginAfterSummerWasSkipped(){
            var s=NewAtSummerEnd();Junior(s);
            Pick(s,GrowthJunior.Gate,GrowthJunior.Own);Building(s);
            Assert.That(SummerStory.Interact(s,GrowthJunior.Class).choices,Does.Not.Contain(GrowthJunior.ReadClass));
            Pick(s,GrowthJunior.Floor,GrowthJunior.ReadFloor);Pick(s,GrowthJunior.Class,GrowthJunior.ReadClass);
            Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge)); 
            GrowthJunior.ApplyDoorArrival(s,CampusSchoolWalk.Corridor,CampusSchoolWalk.Field,"field_from_corridor");
            GrowthJunior.ApplyDoorArrival(s,CampusSchoolWalk.Corridor,CampusSchoolWalk.Classroom,"wrong_spawn");
            Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge));
            CorrectDoor(s);CorrectDoor(s);s=Reload(s);
            Assert.True(s.summerChallenge.juniorGuidedSelf);
            Assert.That(s.summerChallenge.c07FirstSource,Is.EqualTo(GrowthJunior.FirstRouteSource));
            Assert.That(GrowthFirstExperience.SourceText(s.summerChallenge),Does.Contain("新学校"));
        }
        [Test] public void FollowGetsToClassNormallyWithoutClaimingNavigation(){
            var s=NewAtSummerEnd();Junior(s);Pick(s,GrowthJunior.Gate,GrowthJunior.Group);Building(s);
            CorrectDoor(s);s=Reload(s);Assert.True(s.summerChallenge.juniorReachedClass && s.summerChallenge.juniorFollowed);
            Assert.False(s.summerChallenge.juniorGuidedSelf || GrowthFirstExperience.HasC07(s.summerChallenge));
        }
        [Test] public void ReusingSkillPreservesFirstOldStreetOrigin() {
            var s=NewAtSummerEnd();s.summerChallenge.c07FirstSource=GrowthFirstExperience.OldStreet;Junior(s);
            Pick(s,GrowthJunior.Gate,GrowthJunior.Own);Building(s);
            Pick(s,GrowthJunior.Floor,GrowthJunior.ReadFloor);Pick(s,GrowthJunior.Class,GrowthJunior.ReadClass);CorrectDoor(s);s=Reload(s);
            Assert.True(s.summerChallenge.juniorGuidedSelf);Assert.AreEqual(GrowthFirstExperience.OldStreet,s.summerChallenge.c07FirstSource);
            Assert.That(GrowthFirstExperience.SourceText(s.summerChallenge),Does.Contain("老街"));
        }
    }
}
