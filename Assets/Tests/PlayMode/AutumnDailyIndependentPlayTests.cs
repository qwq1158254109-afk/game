#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Starts at title, visits retail maps and presses the real E/choice/confirm bindings.
    // ExploreQaE approaches a collision-checked target by positioning the test avatar; this
    // does NOT measure route discoverability. No calendar, destination, book or ball state is seeded.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator DailyReviewStart(string stop)
        {
            yield return NarrativeG7Entry(); yield return ExploreQaE(GrowthBed);
            yield return NarrativeG7Pick("calendar",GrowthRelay.Preview,GrowthRelay.Advance,AutumnDayLife.Enter,stop);
            yield return Arrive(stop=="dBell"?CampusFrontGate.SceneName:CampusSchoolWalk.Classroom);
            Assert.That(SummerStory.Hint(State),Is.Empty);
            Assert.IsNull(State.summerChallenge.relayRole);
        }

        static IEnumerator DailyReviewBookAndWork(bool pack)
        {
            yield return DailyReviewStart("dLunch");
            yield return ExploreQaE(AutumnDayLife.ClassDesk);
            if(pack){
                yield return NarrativeG7Pick("dWork","dW0","dX0","dX0","dW1","dX1","dX1","dX1","dX1","dClose");
                yield return NarrativeG7Close();yield return ExploreQaE(AutumnDayLife.ClassDesk);
            }else yield return NarrativeG7Pick("dNap");
            yield return NarrativeG7Pick("dBell"); yield return Arrive(CampusFrontGate.SceneName);
            yield return ExploreQaE(AutumnDayLife.Gate); yield return NarrativeG7Pick("dHome");
            yield return Arrive("HomeLivingRoomScene"); yield return ExploreQaE("room_door_DoorToStudy"); yield return Arrive(Study);
            yield return ExploreQaE(Desk); yield return NarrativeG7Pick("dEvening"); yield return NarrativeG7Close();
            yield return ExploreQaE(Desk); yield return NarrativeG7Pick("dWork");
            var ids=ExploreQaChoices(); CollectionAssert.Contains(ids,"dW2");
            Assert.AreEqual(!pack,ids.Contains("dW0")); Assert.AreEqual(!pack,ids.Contains("dW1"));
            Assert.AreEqual(pack?10:40,AutumnDayLife.Left(AutumnDayLife.D(State)));
            yield return NarrativeG7Pick("dClose"); yield return NarrativeG7Close(); yield return ExploreQaE(Desk);
            yield return NarrativeG7Pick("dBook","dNextPage","dReread","dBedside");
            if(pack) yield return NarrativeG7Pick("dBag");
            Assert.That(NarrativeG7Text("Body"),Does.Contain("雨棚"));
            Assert.AreEqual(1,AutumnDayLife.D(State).bookmark);
            yield return NarrativeG7Pick("dClose"); yield return NarrativeG7Close();
            yield return ExploreQaE("room_door_DoorToLiving"); yield return Arrive("HomeLivingRoomScene");
            yield return ExploreQaE("room_door_DoorToBedroom"); yield return Arrive(NarrativeBedroom);
            yield return ExploreQaE(GrowthBed); yield return NarrativeG7Pick("dSleep","dSleepYes"); yield return Arrive(NarrativeBedroom);
            yield return ExploreQaE(GrowthBed); yield return NarrativeG7Pick("dPlan","dLunch");
            yield return Arrive(CampusSchoolWalk.Classroom);yield return ExploreQaE(AutumnDayLife.ClassDesk);
            // 'dBook' may be directly on the desk or nested in its visible notebook/bookbag submenu.
            if(!ExploreQaChoices().Contains("dBook")&&ExploreQaChoices().Contains("dDeskThings"))
                yield return NarrativeG7Pick("dDeskThings");
            yield return NarrativeG7Pick("dBook");
            string body=NarrativeG7Text("Body");
            Assert.That(body,Does.Contain(pack?"雨棚":"床头"));Assert.AreEqual(pack,ExploreQaChoices().Contains("dNextPage"));
            yield return Shot(pack?"DailyAudit-BookPackedSchool":"DailyAudit-BookAtHomeSchool");
            if(pack) { yield return NarrativeG7Pick("dNextPage"); Assert.That(NarrativeG7Text("Body"),Does.Contain("湿脚印")); }
            else Assert.AreEqual(1,AutumnDayLife.D(State).bookmark);
            yield return NarrativeG7Pick("dClose"); yield return NarrativeG7Close();
        }

        [UnityTest] public IEnumerator AutumnDailyIndependentPackedAndStudy() => DailyReviewBookAndWork(true);
        [UnityTest] public IEnumerator AutumnDailyIndependentBedsideAndNap() => DailyReviewBookAndWork(false);

        static bool DailyFeedback(string s)=>GameToastView.Instance&&GameToastView.Instance.GetComponentsInChildren<Text>()
            .Any(t=>t.isActiveAndEnabled && t.text.Contains(s));

        static IEnumerator DailyReviewKicks(Keyboard keys)
        {
            var ball=Map().GetComponentsInChildren<SpriteRenderer>().Single(x=>x.name=="Loose ball");
            var d=AutumnDayLife.D(State);
            // Let the production mode's opening key debounce clear before selecting a stand.
            for(int frame=0;frame<6;frame++)yield return null;
            Assert.IsTrue(GameplayInputGate.IsBlocked,"wall practice actually owns E before testing its controls");
            var start=Map().player.position; yield return TapExploration(keys,Key.RightArrow);
            Assert.Greater(Vector2.Distance(start,Map().player.position),.03f,"A change of stand must be visible on Xiaoman, not just move the ball.");
            float normal=Time.captureDeltaTime;
            try{
                // Fixed time-step for reproducible synthetic keys at real Unity Update cadence;
                // no call to Kick/Step/Judge and no read or write of private ball timers.
                Time.captureDeltaTime=1f/60;
                yield return CampusWeekPresentationCapturePlayModeTests.Record("DailyAudit-Ball-BeforeKick",0f);
                foreach(int result in new[]{-1,0,1}){
                    Vector2 foot=ball.transform.position;int kicks=d.kicks,stamp=d.revision;
                    yield return TapExploration(keys,Key.E);
                    Assert.AreEqual(kicks+1,d.kicks,"real E starts a kick");
                    if(result<0){for(int i=0;i<6;i++)yield return null;yield return TapExploration(keys,Key.E);}
                    else if(result==0){
                        bool departed=false,nearAgain=false;float max=0;
                        for(int frame=0;frame<180;frame++){
                            float dist=Vector2.Distance(foot,ball.transform.position);max=Mathf.Max(dist,max);
                            if(!departed&&max>.35f){
                                departed=true;
                                yield return CampusWeekPresentationCapturePlayModeTests.Record("DailyAudit-Ball-InFlight",0f);
                            }
                            if(departed&&dist<=.08f){nearAgain=true;break;}
                            yield return null;
                        }
                        Assert.IsTrue(nearAgain,"moving ball actually returned toward its starting shoe");
                        yield return TapExploration(keys,Key.E);
                    }
                    else{
                        // Observe the actual path. After the ball crosses back past the shoe
                        // but before it is out of reach, send a real late E (not a timeout).
                        Vector2 furthest=Vector2.zero;
                        bool crossed=false;
                        for(int frame=0;frame<180;frame++){
                            var position=(Vector2)ball.transform.position-foot;
                            if(furthest.sqrMagnitude>.13f && Vector2.Dot(position,furthest.normalized)<-.28f*furthest.magnitude){
                                crossed=true;break;
                            }
                            if(position.sqrMagnitude>furthest.sqrMagnitude)furthest=position;
                            yield return null;
                        }
                        Assert.IsTrue(crossed,"ball visibly crossed the shoe, allowing a late press");
                        Assert.AreEqual(stamp+1,d.revision,"late E must be pressed before the timeout records a result");
                        yield return TapExploration(keys,Key.E);
                        Assert.That(d.revision,Is.GreaterThanOrEqualTo(stamp+2),"late E, not the timeout, settled the kick");
                    }
                    string feedback=result<0?"早":result>0?"慢":"脚边";
                    // The fixed simulation can advance dozens of frames per wall-clock
                    // millisecond in batch. Poll every Update to observe the actual result.
                    bool visible=false;
                    for(int frame=0;frame<200;frame++){
                        if(d.revision>=stamp+2&&DailyFeedback(feedback)){visible=true;break;}
                        yield return null;
                    }
                    Assert.IsTrue(visible,"visible "+feedback+" feedback within 200 game frames");
                    Assert.AreEqual(result,d.lastBallResult); Vector2 cue=ball.transform.position;
                    float travel=0;for(int n=0;n<8;n++){yield return null;travel=Mathf.Max(travel,Vector2.Distance(cue,ball.transform.position));}
                    if(result==0)Assert.Less(travel,.09f,"held steady ball stays alongside the shoe");
                    else Assert.Greater(travel,.03f,"early or late kick must keep moving on screen");
                    TestContext.WriteLine("Daily physical ball: cue="+result+" visible travel="+travel);
                    yield return CampusWeekPresentationCapturePlayModeTests.Record("DailyAudit-Ball-"+(result<0?"Early":result>0?"Late":"Steady"),0f);
                    for(int n=0;n<60;n++)yield return null;
                }
                Assert.AreEqual(15,d.practiceMinutes);Assert.AreEqual(3,d.kicks);Assert.AreEqual(1,d.steady);
                yield return TapExploration(keys,Key.Escape);
            }finally{Time.captureDeltaTime=normal;}
        }
        [UnityTest] public IEnumerator AutumnDailyIndependentFootAndBall(){
            yield return DailyReviewStart("dBell");yield return ExploreQaE(AutumnDayLife.Gate);yield return NarrativeG7Pick("dField");
            yield return Arrive(CampusSchoolWalk.Field);yield return ExploreQaE(AutumnDayLife.Wall);yield return NarrativeG7Pick("dKick");
            yield return ExplorationKeyboard(DailyReviewKicks);
            yield return Until(()=>!GameplayInputGate.IsBlocked,"walking restored when collecting ball");
        }
    }
}
#endif