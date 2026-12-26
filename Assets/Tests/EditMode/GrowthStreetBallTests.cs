using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthStreetBallTests
    {
        const string Street="Assets/Scenes/StudentGrowth/Maps/ParkMapScene.unity";
        const string Field="summer_ball", Arcade="summer_picnic";

        static GameSessionState Fresh(bool legacy=false)
        {
            var s=new GameSessionState{runId="p00-loose-ball"};
            Assert.True(SummerHomeOpening.TryBegin(s,"小满"));
            if(legacy)s.summerChallenge.growthExperienceVersion=0;
            s.locationState.currentLocationId="location_park";
            return s;
        }

        static SummerStoryBeat Pick(GameSessionState s,string id,params string[] actions)
        {
            var result=SummerStory.Interact(s,id);
            foreach(string option in actions)
            {
                CollectionAssert.Contains(result.choices,option);
                result=SummerStory.Interact(s,id,option);
            }
            return result;
        }

        static GameSessionState Reload(GameSessionState s)
        {
            var c=new SaveGameCodec(new SaveContentResolver());
            return c.Decode(c.Encode(c.Capture(s,Street,0,null,Vector2.down))).Session;
        }

        static void Clock(GameSessionState s,int day,int at)
        {
            s.summerStory.day=s.summerStory.clockDay=day;s.summerStory.minuteOfDay=at;
            SummerStory.SyncClock(s);
        }

        [Test] public void PickedUpBallAndShelterReplyRoundTripWithoutDuplicateOrOtherRewards()
        {
            var s=Fresh();
            int before=s.playerState.energy;
            Assert.AreEqual(StreetBallResponse.HandOff,Pick(s,Field,"returnBall","handBall").streetBallResponse);
            Assert.AreEqual(before,s.playerState.energy);
            s=Reload(s);var t=s.summerStory;
            Assert.True(t.returnedByHand && t.ballRetrieved);
            Assert.False(t.kicked||t.streetBallSelfCollected||t.streetBallShelterSpoke);
            Assert.That(Pick(s,Field).choices,Does.Not.Contain("returnBall"));
            Assert.That(SummerStory.Interact(s,Field,"handBall").streetBallResponse,Is.EqualTo(StreetBallResponse.None));
            Clock(s,5,11*60);t.outdoor=true;t.sundaySky="clear";
            // Waiting without the actor must not consume the one opportunity.
            Assert.False(SummerStory.AthleteAtShelter(t));
            Assert.That(Pick(s,Arcade).text,Does.Not.Contain("从缺口递给我"));
            Assert.False(t.streetBallShelterSpoke);
            // Fixture: the existing day-three practice gives the actor a seat at the already existing picnic.
            t.fieldTested=true;Assert.True(SummerStory.AthleteAtShelter(t));
            var greeting=Pick(s,Arcade);
            Assert.That(greeting.text,Does.Contain("从缺口递给我"));
            Assert.That(greeting.text,Does.Contain("沿外墙"));
            Assert.True(t.knewClosedField && t.heardTrees && t.streetBallShelterSpoke);
            s=Reload(s);
            var again=Pick(s,Arcade);
            Assert.That(again.text,Does.Not.Contain("从缺口递给我"));
            CollectionAssert.AreEqual(greeting.choices,again.choices);
            Assert.False(GrowthFirstExperience.HasC07(s.summerChallenge));
            Assert.AreEqual(0,s.itemInventory.ownedItems.Count);
        }

        [Test] public void StepAsideIsNotHelpAndTheSamePhysicalRouteRemainsKnown()
        {
            var s=Fresh();var t=s.summerStory;
            Assert.AreEqual(StreetBallResponse.OwnPickup,Pick(s,Field,"returnBall","later").streetBallResponse);
            Assert.True(t.streetBallSelfCollected);
            Assert.False(t.returnedByHand||t.metBoy||t.ballRetrieved||t.heardTrees);
            s=Reload(s);t=s.summerStory;Assert.True(t.streetBallSelfCollected);
            Clock(s,3,15*60);
            Assert.That(Pick(s,Field).text,Does.Contain("网门过不去了"));
            Clock(s,5,11*60);t.outdoor=true;t.fieldTested=true;t.sundaySky="clear";
            string greeting=Pick(s,Arcade).text;
            Assert.That(greeting,Does.Contain("沿外墙"));
            Assert.That(greeting,Does.Not.Contain("从缺口递给我"));
            Assert.False(t.returnedByHand||t.ballRetrieved||t.metBoy);
        }

        [Test] public void CallingAroundMakesTheBoyPickItUpWithoutCreditingAHandOff()
        {
            var s=Fresh();
            Assert.AreEqual(StreetBallResponse.OwnPickup,Pick(s,Field,"returnBall","callRound").streetBallResponse);
            Assert.True(s.summerStory.ballRetrieved);
            Assert.False(s.summerStory.returnedByHand||s.summerStory.streetBallSelfCollected);
            s=Reload(s);
            var t=s.summerStory;Assert.True(t.ballRetrieved);
            Clock(s,5,11*60);t.outdoor=true;t.fieldTested=true;t.sundaySky="clear";
            var beat=Pick(s,Arcade);
            Assert.That(beat.text,Does.Contain("沿外墙"));
            Assert.That(beat.text,Does.Not.Contain("从缺口递给我"));
        }

        [Test] public void WorldTimeCanResolveUnseenBallWithoutConvertingLegacyTimeline()
        {
            var s=Fresh();
            Clock(s,2,StreetBallPilot.UntilMinute);
            Assert.False(s.summerStory.streetBallSelfCollected);
            Assert.True(SummerStory.TickRoam(s,1.25f));
            Assert.True(s.summerStory.streetBallSelfCollected);
            Assert.False(s.summerStory.returnedByHand||s.summerStory.ballRetrieved||s.summerStory.metBoy);
            var old=Fresh(true);
            Assert.True(Pick(old,Field,"returnBall","later").closeDialogue);
            Clock(old,3,15*60);
            Assert.False(old.summerStory.streetBallSelfCollected);
            Assert.That(Pick(old,Field).text,Does.Not.Contain("网门过不去了"));
        }
    }
}
