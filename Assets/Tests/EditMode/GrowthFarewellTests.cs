using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthFarewellTests
    {
        const string Bed="rest";
        static GameSessionState Fresh()
        {
            var s=new GameSessionState{runId="farewell-test"};Assert.True(SummerHomeOpening.TryBegin(s,"阿满"));Home(s);
            Choose(s,Bed,"calendar");Choose(s,Bed,GrowthRelay.Preview,false);Choose(s,Bed,GrowthRelay.Advance,false);
            Choose(s,Bed,GrowthOrdinary.WinterPreview);Choose(s,Bed,GrowthOrdinary.WinterConfirm,false);
            Choose(s,Bed,GrowthOrdinary.SpringPreview);Choose(s,Bed,GrowthOrdinary.SpringConfirm,false);
            return s;
        }
        static void Home(GameSessionState s)=>s.locationState.currentLocationId="location_home";
        static void Street(GameSessionState s)=>s.locationState.currentLocationId="location_park";
        static void School(GameSessionState s)=>s.locationState.currentLocationId="location_school";
        static void Choose(GameSessionState s,string where,string key,bool open=true) {
            if(open)SummerStory.Interact(s,where);
            Assert.That(s.summerStory.available,Does.Contain(key));SummerStory.Interact(s,where,key);
        }
        static void Begin(GameSessionState s){
            Home(s);Choose(s,Bed,GrowthFarewell.EnterPreview);Choose(s,Bed,GrowthFarewell.Enter,false);
        }
        static void Forward(GameSessionState s,string preview,string next){
            Home(s);Choose(s,Bed,preview);Choose(s,Bed,next,false);
        }
        static GameSessionState Copy(GameSessionState s){
            var codec=new SaveGameCodec(new SaveContentResolver());string map=s.locationState.currentLocationId=="location_park"?"ParkMapScene":"HomeBedroomScene";
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/"+map+".unity",0,null,Vector2.down))).Session;
        }

        [Test] public void SkippingIsWorldProgressNotPlayerAttendance()
        {
            var s=Fresh();Choose(s,Bed,GrowthFarewell.EnterPreview);Choose(s,Bed,"later",false);
            Assert.True(GrowthOrdinary.InSpring(s));Begin(s);
            Assert.True(GrowthFarewell.BoxesVisible(s)); Assert.False(GrowthFarewell.NeighborVisible(s)); Assert.False(GrowthFarewell.PrintReady(s));
            Forward(s,GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);
            Assert.True(GrowthFarewell.BoxesVisible(s));Assert.True(GrowthFarewell.NeighborVisible(s));
            Choose(s,Bed,GrowthFarewell.ClosePreview);Choose(s,Bed,"later",false);
            Assert.True(GrowthFarewell.NeighborVisible(s));Forward(s,GrowthFarewell.ClosePreview,GrowthFarewell.CloseDay);
            s=Copy(s); Assert.False(GrowthFarewell.BoxesVisible(s));Assert.False(GrowthFarewell.NeighborVisible(s));
            Assert.That(GrowthFarewell.Facts(s.summerChallenge),Is.Empty);
            Assert.False(SummerPossessions.Holds(s,GrowthFarewell.PhotoItem) || SummerPossessions.Holds(s,GrowthFarewell.SignedItem));
            Street(s);Choose(s,GrowthFarewell.Door,GrowthFarewell.CheckDoor);
            Assert.That(GrowthFarewell.Facts(s.summerChallenge),Has.Count.EqualTo(1));
            Assert.True(s.summerChallenge.farewellSawEmpty);Assert.False(s.summerChallenge.farewellSawOff);
        }

        [Test] public void PhotographRolePrintSignatureAndSeeOffAreSeparateAndPersistOnce()
        {
            var s=Fresh();Begin(s);School(s);
            Choose(s,GrowthFarewell.Group,GrowthFarewell.Camera);Assert.That(s.summerChallenge.farewellPhotoRole,Is.EqualTo("camera"));
            Assert.That(SummerStory.Interact(s,GrowthFarewell.Group).choices,Does.Not.Contain(GrowthFarewell.Pose));
            Assert.False(SummerPossessions.Holds(s,GrowthFarewell.PhotoItem));
            Street(s);Choose(s,GrowthFarewell.Door,GrowthFarewell.Read);
            Forward(s,GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);Street(s);
            Choose(s,GrowthFarewell.Door,GrowthFarewell.Sign);
            Assert.False(s.summerChallenge.farewellSawOff);Assert.True(SummerPossessions.Holds(s,GrowthFarewell.SignedItem));
            Choose(s,GrowthFarewell.Door,GrowthFarewell.SeeOff);
            int before=GrowthRelay.CheckpointStamp(s);SummerStory.Interact(s,GrowthFarewell.Door,GrowthFarewell.SeeOff);Assert.AreEqual(before,GrowthRelay.CheckpointStamp(s));
            Assert.False(SummerPossessions.Holds(s,GrowthFarewell.PhotoItem));
            Choose(s,GrowthFarewell.Print,GrowthFarewell.Collect);
            s=Copy(s);Assert.True(SummerPossessions.Holds(s,GrowthFarewell.PhotoItem) && SummerPossessions.Holds(s,GrowthFarewell.SignedItem));
            Assert.That(s.summerChallenge.farewellPhotoRole,Is.EqualTo("camera"));Assert.True(s.summerChallenge.farewellSawOff);
            Assert.That(SummerStory.Interact(s,GrowthFarewell.Print).choices,Does.Not.Contain(GrowthFarewell.Collect));
            Forward(s,GrowthFarewell.ClosePreview,GrowthFarewell.CloseDay); Street(s);
            Assert.That(SummerStory.Interact(s,GrowthFarewell.Door).choices,Does.Not.Contain(GrowthFarewell.SeeOff));
        }
        [Test] public void StandingInPhotoLocksCameraRoleAndDoesNotPutAPrintInBag()
        {
            var s=Fresh();Begin(s);School(s);Choose(s,GrowthFarewell.Group,GrowthFarewell.Pose);
            Assert.That(SummerStory.Interact(s,GrowthFarewell.Group).choices,Does.Not.Contain(GrowthFarewell.Camera));
            SummerStory.Interact(s,GrowthFarewell.Group,GrowthFarewell.Camera);
            Assert.That(s.summerChallenge.farewellPhotoRole,Is.EqualTo("pose"));
            Assert.False(SummerPossessions.Holds(s,GrowthFarewell.PhotoItem));
            Home(s);Assert.That(SummerStory.Interact(s,Bed).text,Does.Contain("已经拍过"));
        }
        [Test] public void DirectPhotoPickupWithoutPosingNeverClaimsBeingInFrame()
        {
            var s=Fresh();Begin(s);Forward(s,GrowthFarewell.MovePreview,GrowthFarewell.MoveDay);Street(s);
            Choose(s,GrowthFarewell.Print,GrowthFarewell.Collect);Assert.True(GrowthFarewell.HasOwnPrint(s));
            Assert.That(s.summerChallenge.farewellPhotoRole,Is.Null.Or.Empty);
            Assert.That(GrowthFarewell.Facts(s.summerChallenge),Has.Count.EqualTo(1));
        }
    }
}
