#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator BallPilotOpen()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("out");yield return Arrive(Street);
            var imported=Resources.Load<Sprite>(SummerWorld.StreetBallStaticResource);
            Assert.That(imported,Is.Not.Null,"live new summer must load the actual static sprite asset");
            var live=Map().GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="Ball");
            Assert.AreSame(imported,live.sprite,"no painted fallback in the named summer");
            Assert.AreEqual(FilterMode.Point,imported.texture.filterMode);
            Assert.AreEqual(64f,imported.pixelsPerUnit);
            Assert.AreEqual(new Vector2(48,48),imported.rect.size);
            yield return ExploreQaE("summer_ball");
            yield return Until(()=>Quaternion.Angle(Quaternion.identity,live.transform.localRotation)>10,"same imported sprite genuinely rotates as it rolls");
        }

        static IEnumerator BallPilotMeetAtRoof()
        {
            // Set only boundary hours, never participation, the original roll, or recognition flags.
            NarrativeG7SetBoundary(3,15*60,"clear");Map().RefreshHud();
            yield return ExploreQaE("summer_ball");
            Assert.True(State.summerStory.knewClosedField);
            Assert.That(NarrativeG7Text("Body"),Does.Contain("沿外墙"));
            yield return NarrativeG7Close();
            yield return ExploreQaE("summer_lot");yield return NarrativeG7Pick("field","test");yield return NarrativeG7Close();
            Assert.True(State.summerStory.fieldTested);
            NarrativeG7SetBoundary(5,11*60,"clear");Map().RefreshHud();
            yield return ExploreQaE("summer_shelter");yield return Arrive(Street);
            Assert.True(State.summerStory.outdoor);
            Assert.True(Map().GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name=="Ball player"&&r.enabled));
            yield return ExploreQaE("summer_picnic");
        }

        [UnityTest] public IEnumerator GrowthStreetBallRetailHandToBoyThenRecognisedOnce()
        {
            yield return BallPilotOpen();
            var ball=Map().GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="Ball");
            Vector3 ground=ball.transform.position;
            int money=State.playerState.money, energy=State.playerState.energy;
            yield return NarrativeG7Pick("returnBall","handBall");
            Assert.True(State.summerStory.returnedByHand);
            Assert.That(NarrativeG7Text("Body"),Does.Contain("接住"));
            yield return Until(()=>Vector3.Distance(ground,ball.transform.position)>.04f,"existing ball visibly changes hand");
            yield return Until(()=>((Vector2)ball.transform.localPosition-SummerWorldLayout.At(514,369)).sqrMagnitude<.0002f,
                "ball settles at the adjusted hand position without covering the boy's face");
            Assert.AreEqual(money,State.playerState.money);Assert.AreEqual(energy,State.playerState.energy);
            Assert.False(GrowthFirstExperience.HasC07(State.summerChallenge));
            yield return NarrativeG7Close();
            yield return BallPilotMeetAtRoof();
            Assert.That(NarrativeG7Text("Body"),Does.Contain("从缺口递给我"));
            Assert.That(NarrativeG7Text("Body"),Does.Contain("外墙"));
            yield return NarrativeG7Close();yield return ExploreQaE("summer_picnic");
            Assert.That(NarrativeG7Text("Body"),Does.Not.Contain("从缺口递给我"));
            yield return NarrativeG7Close();
        }

        [UnityTest] public IEnumerator GrowthStreetBallRetailStepsAsideAndBoyDoesNotCreditPlayer()
        {
            yield return BallPilotOpen();
            var ball=Map().GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="Ball");
            Vector3 ground=ball.transform.position;
            yield return NarrativeG7Pick("returnBall","later");
            Assert.That(NarrativeG7Text("Body"),Does.Contain("自己"));
            yield return Until(()=>Vector3.Distance(ground,ball.transform.position)>.04f,"the boy gets the existing ball when the player steps aside");
            yield return Until(()=>((Vector2)ball.transform.localPosition-SummerWorldLayout.At(514,369)).sqrMagnitude<.0002f,
                "self pickup uses the same adjusted hand position");
            Assert.False(State.summerStory.returnedByHand||State.summerStory.ballRetrieved||State.summerStory.metBoy);
            yield return NarrativeG7Close();
            yield return BallPilotMeetAtRoof();
            Assert.That(NarrativeG7Text("Body"),Does.Contain("外墙"));
            Assert.That(NarrativeG7Text("Body"),Does.Not.Contain("从缺口递给我"));
            Assert.False(State.summerStory.returnedByHand||State.summerStory.ballRetrieved);
            yield return NarrativeG7Close();
        }
    }
}
#endif
