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
    // Reuse the isolated campus slots, normal title, walking, real keyboard and
    // teardown from CampusEncounterRoutePlayModeTests. No scene injection or cheats.
    public sealed partial class CampusEncounterRoutePlayModeTests
    {
        [UnityTest]
        public IEnumerator CampusFieldLoanAndPractice()
        {
            learned = false;
            yield return NewGame();
            yield return Reach(1);
            yield return Walk(Key.W, 1.45f);
            yield return Walk(Key.D, 2.3f);
            yield return Walk(Key.D, 8.5f);
            yield return Walk(Key.W, 2.55f);
            yield return Tap("school_to_corridor");
            yield return Until(() => Map()?.gameObject.scene.name == CampusSchoolWalk.Corridor, "arrive in school");
            yield return Quiet();
            yield return Walk(Key.D, 0f);
            yield return Walk(Key.D, 9.45f);
            yield return Tap("corridor_to_field");
            yield return Until(() => Map()?.gameObject.scene.name == CampusSchoolWalk.Field, "arrive on field");
            yield return Quiet();
            var room = Map();
            var player = P;
            var session = S;
            var before = S.storyFlags.ToArray();
            int actions = S.timeActionState.currentActionPoints, energy = S.playerState.energy, free = CampusWeekV2.FreeLeft(S);
            var period = CampusWeekV2.Moment(S);
            MapInteractionTarget Spot(string id) => room.interactionTargets.Single(x => x && x.interactionId == id);
            SpriteRenderer Part(string id) => room.transform.Find(id).GetComponent<SpriteRenderer>();
            Assert.AreEqual(4, room.interactionTargets.Count(x => x && x.interactionId?.StartsWith("field_practice_") == true));
            Assert.That(Part("FieldBall").sprite.pixelsPerUnit, Is.EqualTo(64f));
            Assert.AreEqual(64f, GameObject.Find("SchoolArtRoot").GetComponent<SpriteRenderer>().sprite.pixelsPerUnit);
            Assert.False(Part("FieldTiming").enabled);
            var rack = Part("FieldBall").transform.position;
            yield return Capture("field-01-track");

            yield return Walk(Key.D, 3.84f);
            yield return Walk(Key.S, 0f);
            yield return Tap("field_practice_east");
            Assert.That(Part("FieldBall").transform.position, Is.EqualTo(rack), "no free ball at the rim");
            Assert.False(Part("FieldTiming").enabled);
            yield return Walk(Key.W, 3.82f);
            yield return Walk(Key.D, 6.36f);
            yield return Tap("field_practice_desk");
            Assert.That(Spot("field_practice_desk").promptText, Does.Contain("还球"));
            Assert.That(Vector2.Distance(Part("FieldBall").transform.position, P.transform.position), Is.LessThan(.84f));
            yield return Capture("field-02-loan");

            // Use the visible indicator, not a forced success path. Test a miss
            // and both baskets, including a key repeat while the ball is in flight.
            IEnumerator Shoot(string id, bool accurate)
            {
                var meter = Part("FieldTiming");
                var pointer = Part("FieldNeedle");
                yield return Until(() => meter.enabled && pointer.enabled, "meter in a borrowed-ball zone");
                Assert.AreEqual(id, Map().facingInteractor.currentTarget.interactionId);
                yield return Until(() =>
                {
                    float offset = Mathf.Abs((pointer.transform.position.x - meter.transform.position.x) * 32f);
                    return accurate ? offset <= 2.1f : offset > 21;
                }, "align with the painted target");
                yield return KeyStroke(Key.E);
                Assert.False(meter.enabled, "one shot at a time");
                yield return KeyStroke(Key.E);
                yield return Until(() => meter.enabled, "ball reached the shooter");
            }
            yield return Walk(Key.A, 3.84f);
            yield return Walk(Key.S, 0f);
            yield return Capture("field-03-aim");
            yield return Shoot("field_practice_east", false);
            Assert.AreEqual("FieldDigit0", Part("FieldEastUnits").sprite.name);
            yield return Shoot("field_practice_east", true);
            Assert.AreEqual("FieldDigit1", Part("FieldEastUnits").sprite.name);
            yield return Walk(Key.A, -3.87f);
            yield return Shoot("field_practice_west", true);
            Assert.AreEqual("FieldDigit1", Part("FieldWestUnits").sprite.name);
            yield return Walk(Key.W, 3.82f);
            yield return Walk(Key.A, -4.88f);
            yield return Tap("field_practice_stand");
            yield return Capture("field-04-stand");

            yield return Walk(Key.D, 6.36f);
            yield return Tap("field_practice_desk");
            Assert.That(Spot("field_practice_desk").promptText, Does.Contain("借球"));
            Assert.That(Part("FieldBall").transform.position, Is.EqualTo(rack));
            yield return Tap("field_practice_desk"); // Leaving with a loan cannot block the north stair.
            yield return Walk(Key.A, 0f);
            yield return Tap("field_to_corridor");
            yield return Until(() => Map()?.gameObject.scene.name == CampusSchoolWalk.Corridor, "back in hall");
            yield return Quiet();
            Assert.AreSame(P, player); Assert.AreSame(S, session);
            Assert.AreEqual(actions, S.timeActionState.currentActionPoints);
            Assert.AreEqual(energy, S.playerState.energy);
            Assert.AreEqual(period, CampusWeekV2.Moment(S));
            Assert.AreEqual(free, CampusWeekV2.FreeLeft(S));
            CollectionAssert.AreEquivalent(before, S.storyFlags);
            Assert.IsNull(GameObject.Find("FieldBall"));
            yield return Walk(Key.D, 9.45f);
            yield return Tap("corridor_to_field");
            yield return Until(() => Map()?.gameObject.scene.name == CampusSchoolWalk.Field, "field revisit");
            yield return Quiet();
            room = Map();
            Assert.That(Part("FieldBall").transform.position, Is.EqualTo(rack));
            Assert.AreEqual("FieldDigit0", Part("FieldWestUnits").sprite.name);
            Assert.That(Spot("field_practice_desk").promptText, Does.Contain("借球"));
        }
    }
}
#endif
