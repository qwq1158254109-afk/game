#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        // Exercise the existing loan and both rims through a playable title path.
        // Movement, meter timing and shots are real keyboard input; never invoke handlers.
        [UnityTest] public IEnumerator CampusFieldLoanAndPractice()
        {
            yield return GrowthSchoolJourney();
            yield return FieldReviewRoute(LoanAndPracticeOnFoot);
        }

        static IEnumerator LoanAndPracticeOnFoot(Keyboard keys)
        {
            var initial = Map();
            var player = initial.playerController;
            var state = State;
            var flags = state.storyFlags.ToArray();
            int ap = state.timeActionState.currentActionPoints, energy = state.playerState.energy;
            int free = CampusWeekV2.FreeLeft(state);
            var period = CampusWeekV2.Moment(state);
            const string Desk = "field_practice_desk", Stand = "field_practice_stand";
            const string East = "field_practice_east", West = "field_practice_west";
            MapInteractionTarget Spot(string id) => FieldReviewTarget(id);
            SpriteRenderer Part(string id) => Map().transform.Find(id).GetComponent<SpriteRenderer>();
            Assert.AreEqual(4, initial.interactionTargets.Count(x => x && x.interactionId?.StartsWith("field_practice_") == true));
            Assert.AreEqual(64f, Part("FieldBall").sprite.pixelsPerUnit);
            Assert.AreEqual(64f, initial.transform.Find("Playground Layout/05 East basketball courtyard/Court surface")
                .GetComponent<SpriteRenderer>().sprite.pixelsPerUnit);
            Assert.False(Part("FieldTiming").enabled);
            var rack = Part("FieldBall").transform.position;
            var entrance = SchoolFieldLayout.CourtEntrance;
            var entranceWalk = new Vector2(entrance.x, 11.58f);

            IEnumerator LandAt(string id) => FieldReviewWalk(keys, Spot(id).transform.position, id);
            IEnumerator ApproachNorth(string id)
            {
                yield return FieldReviewWalk(keys, new Vector2(Spot(id).transform.position.x, 11.58f));
                yield return LandAt(id);
            }
            IEnumerator EnterCourt(string side)
            {
                yield return FieldReviewWalk(keys, entranceWalk);
                yield return FieldReviewWalk(keys, entrance);
                yield return LandAt(side);
            }
            IEnumerator LeaveCourt()
            {
                yield return FieldReviewWalk(keys, entrance);
                yield return FieldReviewWalk(keys, entranceWalk);
            }
            IEnumerator Use(string id)
            {
                Assert.True(FieldReviewFocused(id));
                yield return TapExploration(keys,Key.E);
            }
            IEnumerator Shoot(string id, bool accurate)
            {
                var meter = Part("FieldTiming");
                var pointer = Part("FieldNeedle");
                bool Ready() => meter.enabled && pointer.enabled;
                for(int i=0; i<160 && !Ready(); i++) yield return null;
                Assert.True(Ready(),"meter appears with the borrowed ball");
                Assert.True(FieldReviewFocused(id));
                bool aligned=false;
                for(int i=0; i<320 && !aligned;i++)
                {
                    float offset = Mathf.Abs((pointer.transform.position.x - meter.transform.position.x) * 32f);
                    aligned = accurate ? offset <= 2.1f : offset > 21;
                    if(!aligned) yield return null;
                }
                Assert.True(aligned,"matching live timing");
                yield return TapExploration(keys,Key.E);
                Assert.False(meter.enabled, "one shot at a time");
                yield return TapExploration(keys,Key.E);
                for(int i=0; i<200 && !meter.enabled;i++) yield return null;
                Assert.True(meter.enabled, "ball reached the shooter again");
            }

            yield return EnterCourt(East);
            yield return Use(East);
            Assert.AreEqual(rack, Part("FieldBall").transform.position, "no free ball at the rim");
            Assert.False(Part("FieldTiming").enabled);
            yield return LeaveCourt();
            yield return ApproachNorth(Desk);
            yield return Use(Desk);
            Assert.That(Spot(Desk).promptText, Does.Contain("还球"));
            Assert.That(Vector2.Distance(Part("FieldBall").transform.position, player.transform.position), Is.LessThan(.84f));

            yield return EnterCourt(East);
            yield return Shoot(East,false);
            Assert.AreEqual("FieldDigit0", Part("FieldEastUnits").sprite.name);
            yield return Shoot(East,true);
            Assert.AreEqual("FieldDigit1", Part("FieldEastUnits").sprite.name);
            yield return LandAt(West);
            yield return Shoot(West,true);
            Assert.AreEqual("FieldDigit1", Part("FieldWestUnits").sprite.name);
            yield return LeaveCourt();
            yield return ApproachNorth(Stand);
            yield return Use(Stand);
            yield return ApproachNorth(Desk);
            yield return Use(Desk);
            Assert.That(Spot(Desk).promptText,Does.Contain("借球"));
            Assert.AreEqual(rack,Part("FieldBall").transform.position);

            yield return Use(Desk); // Existing borrowed ball clears on exit, not saved as inventory.
            yield return ApproachNorth(FieldReviewExit);
            yield return Use(FieldReviewExit);
            yield return Arrive(CampusSchoolWalk.Corridor);
            Assert.AreSame(player, Map().playerController);
            Assert.AreSame(state, State);
            Assert.AreEqual(ap,state.timeActionState.currentActionPoints);
            Assert.AreEqual(energy,state.playerState.energy);
            Assert.AreEqual(period, CampusWeekV2.Moment(state));
            Assert.AreEqual(free, CampusWeekV2.FreeLeft(state));
            CollectionAssert.AreEquivalent(flags,state.storyFlags);
            Assert.IsNull(GameObject.Find("FieldBall"));
            yield return LandAt(FieldReviewHallDoor);
            yield return Use(FieldReviewHallDoor);
            yield return Arrive(CampusSchoolWalk.Field);
            Assert.AreEqual(rack,Part("FieldBall").transform.position);
            Assert.AreEqual("FieldDigit0",Part("FieldWestUnits").sprite.name);
            Assert.That(Spot(Desk).promptText,Does.Contain("借球"));
        }
    }
}
#endif
