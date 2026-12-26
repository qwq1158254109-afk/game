using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthMeetWeekTests
    {
        static GameSessionState Fresh(){
            var s=new GameSessionState{runId="growth-meet-week-test"};Assert.True(SummerHomeOpening.TryBegin(s,"小满"));
            s.summerChallenge.growthSeason=GrowthRelay.Season;
            s.summerChallenge.growthAfternoon=new GrowthAfternoonState();
            GrowthMeetWeek.Begin(s);s.locationState.currentLocationId="location_school";return s;
        }
        static void Pick(GameSessionState s,string id,string action,bool start=true){
            if(start)SummerStory.Interact(s,id);
            Assert.That(s.summerStory.available,Does.Contain(action));SummerStory.Interact(s,id,action);
        }
        static void Thu(GameSessionState s){GrowthMeetWeek.Advance(s);GrowthMeetWeek.Data(s).closed=true;GrowthMeetWeek.Advance(s);}
        static GameSessionState Reload(GameSessionState s){
            var c=new SaveGameCodec(new SaveContentResolver());
            return c.Decode(c.Encode(c.Capture(s,"Assets/Scenes/StudentGrowth/Maps/SchoolFrontGateRoom.unity",0,null,Vector2.down))).Session;
        }
        [Test] public void OnlyActuallyGreetingRaisesPrivateInvitationAndCancellingDoesNotPromise(){
            var s=Fresh();var p=GrowthMeetWeek.Data(s);
            Pick(s,GrowthMeetWeek.Runway,GrowthMeetWeek.Jog);
            Assert.True(p.jogged);Assert.False(p.metRunner);
            Pick(s,GrowthMeetWeek.Runway,GrowthMeetWeek.Greet,false);GrowthMeetWeek.Advance(s);
            Assert.That(SummerStory.Interact(s,GrowthSchoolAfternoon.Bell).speaker,Is.EqualTo("同学来约"));
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.AskChoice,false);
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.Show,false);
            Assert.True(p.privateInviteHeard);Assert.False(p.privateInviteAgreed);Assert.That(p.response,Is.Null.Or.Empty);
            Pick(s,GrowthSchoolAfternoon.Bell,GrowthSchoolAfternoon.AskChoice,false);
            Pick(s,GrowthSchoolAfternoon.Bell,"commit_"+GrowthSchoolAfternoon.AskChoice,false);
            Assert.IsTrue(GrowthMeetWeek.Data(Reload(s)).privateInviteAgreed);
            var skipped=Fresh();GrowthMeetWeek.Advance(skipped);
            Assert.That(SummerStory.Interact(skipped,GrowthSchoolAfternoon.Bell).speaker,Is.EqualTo("公开合练通知"));
            Assert.False(GrowthMeetWeek.Data(skipped).privateInviteHeard);
        }
        [Test] public void EmptyOrLateTuesdayDoesNotSetMeetingAndFridayWatchIsNotASecondChance()
        {
            var s=Fresh();var p=GrowthMeetWeek.Data(s);p.jogged=true;p.minute=19*60+1;
            Assert.That(SummerStory.Interact(s,GrowthMeetWeek.Runway).choices,Does.Not.Contain(GrowthMeetWeek.Greet));
            Thu(s);Pick(s,GrowthMeetWeek.Board,GrowthMeetWeek.Runner);Pick(s,GrowthMeetWeek.Board,"commit_"+GrowthMeetWeek.Runner,false);
            GrowthMeetWeek.Advance(s);Pick(s,GrowthMeetWeek.Stand,GrowthMeetWeek.Watch);
            Assert.True(p.sawRace);Assert.That(SummerStory.Interact(s,GrowthRelay.Zone).choices,Does.Not.Contain(GrowthRelay.Take));
            Assert.False(s.summerChallenge.relayReceived);
        }
        [Test] public void ThursdayClosedIsNotLateRegistrationOrACreditForTraining(){
            var s=Fresh();Thu(s);var p=GrowthMeetWeek.Data(s);p.trained=true;
            Assert.That(s.summerChallenge.relayRole,Is.Null.Or.Empty);
            Pick(s,GrowthMeetWeek.Board,GrowthMeetWeek.Runner);
            Pick(s,GrowthMeetWeek.Board,"meetReturn",false);
            Assert.That(p.weekRegistration,Is.Null.Or.Empty);
            p.minute=GrowthMeetWeek.RegistrationEnds;
            Assert.That(SummerStory.Interact(s,GrowthMeetWeek.Board).choices,Does.Not.Contain(GrowthMeetWeek.Runner));
            GrowthMeetWeek.Advance(s);
            Assert.That(SummerStory.Interact(s,GrowthRelay.Table).choices,Does.Not.Contain(GrowthRelay.Runner));
        }
        [Test] public void FridayCanBeMissedAndReadingResultIsNotSeeingIt(){
            var s=Fresh();Thu(s);Pick(s,GrowthMeetWeek.Board,GrowthMeetWeek.Runner);
            Pick(s,GrowthMeetWeek.Board,"commit_"+GrowthMeetWeek.Runner,false);
            GrowthMeetWeek.Advance(s);GrowthMeetWeek.Advance(s);s=Reload(s);var p=GrowthMeetWeek.Data(s);
            Assert.True(p.raceConcluded);Assert.False(p.sawRace||p.readRaceResult||s.summerChallenge.relayReceived);
            Assert.That(string.Join(" ",GrowthMeetWeek.Facts(s)),Does.Contain("替补"));
            Pick(s,GrowthMeetWeek.Board,GrowthMeetWeek.ReadResult);
            Assert.True(p.readRaceResult);Assert.False(p.sawRace||s.summerChallenge.relayObservedFinish||s.summerChallenge.relayWroteResult);
            s.summerChallenge.growthSeason=GrowthOrdinary.Winter;
            Assert.That(SummerStory.JournalEntries(s).Find(x=>x.TaskId=="growth_relay_week_notes")?.Description,Does.Contain("读过散场后"));
        }
    }
}
