#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        [UnityTest] public IEnumerator AutumnDailyRealCalendarRecessFieldBedAndNextDay(){
            yield return NarrativeG7Entry();yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance,AutumnDayLife.Enter,"dRecess");
            yield return Arrive(CampusSchoolWalk.Classroom);yield return ExploreQaE(AutumnDayLife.ClassDesk);
            yield return NarrativeG7Pick("dSketch","dStroke","dStroke","dClose");yield return NarrativeG7Close();
            Assert.AreEqual(2,AutumnDayLife.D(State).sketches);
            yield return ExploreQaE(AutumnDayLife.ClassDesk);yield return NarrativeG7Pick("dBell");yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(AutumnDayLife.Gate);yield return NarrativeG7Pick("dField");yield return Arrive(CampusSchoolWalk.Field);
            yield return ExploreQaE(AutumnDayLife.Wall);yield return NarrativeG7Pick("dSet","dSetYes");yield return NarrativeG7Close();
            Assert.AreEqual(40,AutumnDayLife.D(State).practiceMinutes);Assert.Zero(AutumnDayLife.D(State).kicks);
            yield return ExploreQaE(AutumnDayLife.Wall);yield return NarrativeG7Pick("dHome");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToStudy");yield return Arrive(Study);yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick("dWork","dW0","dX0","dClose");yield return NarrativeG7Close();
            yield return ExploreQaE(Desk);yield return NarrativeG7Pick("dBook","dNextPage","dClose");yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving");yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToBedroom");yield return Arrive(NarrativeBedroom);
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick("dRestPage","dEvening");yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick("dSleep","dSleepYes");yield return Arrive(NarrativeBedroom);
            Assert.AreEqual(2,AutumnDayLife.D(State).day);yield return ExploreQaE(GrowthBed);yield return NarrativeG7Pick("dPlan","dRecess");
            yield return Arrive(CampusSchoolWalk.Classroom);yield return ExploreQaE(AutumnDayLife.ClassDesk);yield return NarrativeG7Pick("dBook");
            Assert.That(NarrativeG7Text("Body"),Does.Contain("雨棚"));yield return NarrativeG7Pick("dClose");yield return NarrativeG7Close();
            yield return ExploreQaE(AutumnDayLife.ClassDesk);yield return NarrativeG7Pick("dSketch","dStroke","dFlip");yield return null;
            var picture=GameObject.Find("Sketch on paper")?.GetComponent<RawImage>();Assert.IsNotNull(picture);Assert.IsNotNull(picture.texture);
            Assert.AreEqual(384,picture.texture.width);Assert.AreEqual(128,picture.texture.height);Assert.That(picture.uvRect.width,Is.EqualTo(1f/3).Within(.002f));
            int seen=0;float deadline=Time.realtimeSinceStartup+4;
            do{int n=Mathf.RoundToInt(picture.uvRect.x*3);if(n>=0&&n<3&&(seen&(1<<n))==0){
                seen|=1<<n;yield return CampusWeekPresentationCapturePlayModeTests.Record("Daily-Flipbook-Page"+(n+1),0f);
            }yield return null;}while(seen!=7&&Time.realtimeSinceStartup<deadline);
            Assert.AreEqual(7,seen,"all three frames passed through the real field of view");
            yield return Shot("Daily-DeskFlipbook");yield return ExplorationKeyboard(k=>TapExploration(k,Key.E));
            Assert.AreEqual(3,AutumnDayLife.D(State).sketches);Assert.IsNull(State.summerChallenge.relayRole);
        }
    }
}
#endif
