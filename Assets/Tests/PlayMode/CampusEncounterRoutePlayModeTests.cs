#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Learned and Skipped use the normal school entry, shelf, timetable and card UI.
    // Only the legacy compatibility test removes flags, from a detached batch save fixture.
    public sealed partial class CampusEncounterRoutePlayModeTests
    {
        GameApplicationRuntime app;
        bool? previousSlots;
        InputSettings original,batch;
        Keyboard keyboard;
        string run;
        bool learned;
        static GameSessionState S=>Map().sessionState;
        static RpgPlayerController P=>Map().playerController;
        static CampusEncounterView Fight=>Object.FindAnyObjectByType<CampusEncounterView>();
        static Button Active(string name)=>Object.FindObjectsByType<Button>().FirstOrDefault(b=>b.name==name&&b.isActiveAndEnabled);
        static string Card(string id)=>"Encounter_Card_campus_"+id;
        static bool Offered(string id)=>Active(Card(id))!=null;
        static bool Usable(string id)=>Active(Card(id))?.GetComponentsInChildren<Text>().Any(t=>t.text=="可打出")==true;
        static string Label(string id)=>GameObject.Find("Encounter_"+id)?.GetComponent<Text>()?.text;
        IEnumerator Quiet()
        {
            yield return Until(()=>!GameplayInputGate.IsBlocked && !app.SaveService.IsBusy && !app.Backend.IsBusy &&
                !SceneTransitionManager.HasActiveTransition && Map()?.playerController?.canMove==true,"quiet "+SceneManager.GetActiveScene().name);
            yield return new WaitForSecondsRealtime(.18f);
        }
        static IEnumerator Capture(string title)
        {
            var camera=Map().cameraController.targetCamera;
            camera.aspect=16f/9f;
            try
            {
                yield return null;yield return null;
                yield return CampusWeekPresentationCapturePlayModeTests.Record(title,.24f);
            }
            finally{if(camera!=null)camera.ResetAspect();}
        }
        IEnumerator Tap(string title)
        {
            yield return Quiet();
            var target=Map().facingInteractor.currentTarget;
            string key=target?.interactionId;
            TestContext.WriteLine("E "+title+" at "+P.transform.position+" -> "+key+" ("+target?.interactionPoint?.actionId+")");
            Assert.True(target!=null&&(key==title||target.interactionPoint?.actionId==title),"wrong target "+key+" at "+P.transform.position+" expected "+title);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;yield return null;
        }
        IEnumerator Walk(Key key,float until)
        {
            var player=Map().playerController;
            bool horizontal=key==Key.A||key==Key.D;
            float sign=key==Key.A||key==Key.S?-1:1;
            float Pos()=>horizontal ? player.transform.position.x : player.transform.position.y;
            float deadline=Time.realtimeSinceStartup+9;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            yield return null;
            TestContext.WriteLine("key="+key+" held="+keyboard[key].isPressed+" current="+(Keyboard.current==keyboard)+
                " enabled="+keyboard.enabled+" sim="+player.body.simulated+" canMove="+player.canMove+
                " moving="+player.IsMoving+" gate="+GameplayInputGate.IsBlocked+" scale="+Time.timeScale);
            while ((until-Pos())*sign>.055f && Time.realtimeSinceStartup<deadline) yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            TestContext.WriteLine(key+" -> "+player.transform.position+" target="+Map().facingInteractor.currentTarget?.interactionId);
            Assert.That(Pos(),Is.EqualTo(until).Within(.28f),"Walk "+key+" from aisle; player="+player.transform.position);
        }
        IEnumerator Save(int slot)
        {
            yield return new WaitForSecondsRealtime(.15f);
            yield return Until(()=>!app.SaveService.IsBusy && !GameplayInputGate.IsBlocked && !app.Backend.IsBusy,"save stable");
            SaveOperationResult r=null;
            yield return app.SaveService.SaveAsync(new SaveSlotId(slot),v=>r=v);
            Assert.True(r?.Success??false,"slot save "+slot+" "+r?.ErrorCode);
        }
        LoadedGameState read;
        IEnumerator Load(int slot)
        {
            yield return Until(()=>!app.SaveService.IsBusy,"load stable");
            LoadOperationResult result=null;
            yield return app.SaveService.LoadAsync(new SaveSlotId(slot),a=>result=a);
            Assert.True(result?.Success??false,result?.ErrorCode);
            read=result.State;
        }
        IEnumerator Reload(int slot)
        {
            yield return Load(slot);
            var before=app.Lifetime.RuntimeSessionId;
            GameFlowRestoreResult status=null;
            yield return app.FlowService.RestoreLoadedGameAsync(read,r=>status=r);
            Assert.True(status?.Success??false,"reload "+slot+" "+status?.ErrorCode);
            yield return Quiet();
            Assert.AreNotEqual(before,app.Lifetime.RuntimeSessionId);
            Assert.AreEqual(run,app.Lifetime.RunId);
            Assert.AreEqual(run,S.runId);
            Assert.True(CampusEncounterRoute.Pilot(S));
            Assert.AreEqual(learned,CampusWeekMethods.KnowsCompare(S));
            TestContext.WriteLine("reload "+slot+" day "+CampusWeekV2.Day(S)+" "+CampusWeekV2.Moment(S)+" compare="+learned);
        }

        IEnumerator KeyStroke(Key key,float hold=0f)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            if(hold>0)yield return new WaitForSecondsRealtime(hold);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;yield return null;
        }

        IEnumerator WipeWindow()
        {
            var flags=S.storyFlags.ToArray();
            int budget=CampusWeekV2.FreeLeft(S),ap=S.timeActionState.currentActionPoints,energy=S.playerState.energy;
            yield return Walk(Key.W,1.25f);yield return Walk(Key.A,-9.3f);
            yield return Tap("school_misted_window");
            yield return Until(()=>GameObject.Find("WindowMist")!=null,"window opened");
            var mist=GameObject.Find("WindowMist").GetComponent<RawImage>().texture as Texture2D;
            Assert.NotNull(mist);
            Color32[] fresh=mist.GetPixels32();
            Assert.True(fresh.All(c=>c.a>0),"restart from a misted pane");
            yield return KeyStroke(Key.RightArrow,.28f);
            Assert.True(mist.GetPixels32().Any(c=>c.a==0),"a visible opening");
            yield return Capture("00a-window-wiped");
            yield return KeyStroke(Key.Z);
            CollectionAssert.AreEqual(fresh,mist.GetPixels32(),"undo the stroke");
            yield return KeyStroke(Key.LeftArrow,.28f);
            Assert.True(mist.GetPixels32().Any(c=>c.a==0),"a new mark after undo");
            yield return KeyStroke(Key.E);
            yield return Quiet();
            Assert.IsNull(GameObject.Find("WindowMist"));
            Assert.True(S.storyFlags.Any(f=>f.StartsWith("campus_window_v1:",StringComparison.Ordinal)));
            CollectionAssert.AreEquivalent(flags,S.storyFlags.Where(f=>!f.StartsWith("campus_window_v1:",StringComparison.Ordinal)));
            Assert.AreEqual(budget,CampusWeekV2.FreeLeft(S));
            Assert.AreEqual(ap,S.timeActionState.currentActionPoints);
            Assert.AreEqual(energy,S.playerState.energy);
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(S));
            Assert.False(CampusWeekMethods.KnowsCompare(S));
            yield return Walk(Key.D,-2.30f);yield return Walk(Key.S,-4.20f);
        }
        IEnumerator NewGame(bool observeArrival=false)
        {
            if(!Application.isBatchMode)Assert.Ignore("Only isolated test slots.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath,LoadSceneMode.Single);
            app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true &&
                !app.Lifetime.IsActive && !app.Backend.IsBusy && !app.SaveService.IsBusy &&
                app.Coordinator.State==PauseMenuState.Title,"ready school title");
            previousSlots=app.UsesCampusSlots;
            yield return Click("CampusWeekEntry");
            yield return Until(()=>Object.FindObjectsByType<InputField>().Any(f=>f.name=="CampusWeekPlayerName"),"campus name");
            Assert.IsNull(Active("CampusWeekPilotToggle"),"no opt-in needed");
            yield return Press("CampusWeekStart");
            Assert.False(app.Lifetime.IsActive,"empty name did not create a run");
            Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName").text="林知夏";
            Active("CampusWeekStart").Select();yield return null;
            yield return CampusWeekPresentationCapturePlayModeTests.Record("00-setup");
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().name=="SchoolMapScene" && Map()?.sessionState!=null &&
                !app.Backend.IsBusy && app.Lifetime.IsActive && app.Lifetime.RunId==Map().sessionState.runId,"named school run");
            run=app.Lifetime.RunId;
            Assert.True(CampusEncounterRoute.Pilot(S));
            Assert.True(S.HasStoryFlag(CampusWeekIdentity.SchoolStart));
            Assert.True(S.HasStoryFlag(CampusWeekIdentity.PrologueComplete));
            Assert.False(CampusWeekIdentity.BlocksDone(S));
            Assert.False(CampusWeekMethods.KnowsCompare(S));
            Assert.AreEqual("林知夏",CampusWeekIdentity.NameOf(S));
            original=InputSystem.settings;
            batch=Object.Instantiate(original);batch.hideFlags=HideFlags.HideAndDontSave;
            batch.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batch.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            batch.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings=batch;keyboard=InputSystem.AddDevice<Keyboard>("WeekRouteKeyboard");
            if(!keyboard.enabled)InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
            yield return Until(()=>Map().GetComponent<CampusSchoolArrival>()!=null &&
                app.Coordinator.State==PauseMenuState.Gameplay && !SceneTransitionManager.HasActiveTransition,
                "school arrival has control");
            Assert.True(GameplayInputGate.IsBlocked);
            if(learned)
            {
                yield return CampusWeekPresentationCapturePlayModeTests.Record("00-arrival",.3f);
                yield return KeyStroke(Key.Escape);
                Assert.AreEqual(PauseMenuState.Gameplay,app.Coordinator.State,"skip does not open pause");
                Assert.False(GameplayInputGate.IsBlocked,"skip returns control without waiting for the full shot");
            }
            else if(observeArrival)
            {
                float start=Time.realtimeSinceStartup;
                IEnumerator Frame(float at,string name)
                {
                    while(Time.realtimeSinceStartup-start<at)yield return null;
                    yield return CampusWeekPresentationCapturePlayModeTests.Record("00-arrival-"+name,0f);
                }
                yield return Frame(1.7f,"01-door");
                yield return Frame(2.9f,"02-window");
                yield return Frame(5.5f,"03-pupil");
            }
            yield return Quiet();
            Assert.AreEqual(1,CampusWeekV2.Day(S));
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(S));
            Assert.False(S.HasStoryFlag(CampusWeekSocial.Met));
            Assert.False(S.HasStoryFlag(CampusWeekIdentity.AskedMother));
            Assert.False(S.HasStoryFlag(CampusWeekIdentity.TriedAlone));
            Assert.AreEqual(-2.296875f,P.transform.position.x,.12f,"school arrival X");
            Assert.AreEqual(-4.203125f,P.transform.position.y,.12f,"school arrival Y");
            Assert.Greater(P.FacingDirection.y,.8f,"faces into the classroom");
            Assert.AreEqual(8f,Map().cameraController.targetCamera.orthographicSize,.03f,"restore the school camera");
            Assert.False(Object.FindObjectsByType<CampusExerciseDelivery>().Any(d=>d.Carrying));
            Assert.False(S.HasStoryFlag(CampusWeekSocial.Accompanied));
            CollectionAssert.AreEquivalent(new[]{"card_week_read_question","card_week_breathe"},
                S.deckState.masterDeck.Select(c=>c.cardId).ToArray(),"only the two starting cards");
            if(observeArrival)yield return CampusWeekPresentationCapturePlayModeTests.Record("00-arrival-04-ready",0f);
            if(learned)yield return WipeWindow();
        }
        IEnumerator Reach(int day)
        {
            if(SceneManager.GetActiveScene().name!="SchoolMapScene")
                yield return Travel("location_school","SchoolMapScene");
            yield return Quiet();
            Assert.AreEqual(day,CampusWeekV2.Day(S));
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(S));
            if(day==5)yield break;
            // Class is available without introducing the seatmate or accepting a task.
            yield return Advance(S,day,TimePeriod.Afternoon);
            yield return Quiet();
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(S));
        }
        IEnumerator FinishDay(int day)
        {
            if(CampusWeekV2.Moment(S)==TimePeriod.Afternoon)yield return Advance(S,day,TimePeriod.Evening);
            yield return Travel("location_home","HomeLivingRoomScene");
            yield return Advance(S,day,TimePeriod.Night);
            yield return Advance(S,day+1,TimePeriod.Morning);
        }
        IEnumerator Open(bool peer,bool boss=false)
        {
            yield return Quiet();
            if(peer)
            {
                yield return Tap(CampusWeekSocial.SeatId);
                yield return SelectStory(CampusEncounterRoute.PeerLabel);
            }
            else if(boss)yield return Press("StageBossEntry");
            else yield return Click("CampusWeekSchedule");
            yield return Until(()=>Fight!=null&&Offered("first")&&Offered("second"),"new "+(peer?"peer":boss?"boss":"schedule"));
            yield return null;
            Assert.True(GameplayInputGate.IsBlocked);
            Assert.False(S.BattleFlow.BlocksSave);
            Assert.AreEqual(learned,Offered("compare"));
            if(!peer)
            {
                Assert.AreEqual("小组展示", Label("Title"));
                Assert.AreEqual(learned,Usable("check"),"only the route with a resolved misunderstanding starts with Ahe's notes");
            }
            Assert.AreEqual(1,Object.FindObjectsByType<CampusEncounterView>().Length);
            TestContext.WriteLine("opened: "+(peer?"seat":boss?"boss":"schedule")+" compare="+learned+" intent="+Label("Intent"));
        }
        IEnumerator Return()
        {
            yield return Press("Encounter_Return",submit:true,repeat:true);
            yield return Until(()=>Fight==null,"release encounter");
            yield return Quiet();
        }
        IEnumerator Withdraw(bool peer)
        {
            string key=peer?CampusEncounterRoute.Peer:CampusEncounterRoute.Quiz;
            int budget=CampusWeekV2.FreeLeft(S),ap=S.timeActionState.currentActionPoints;
            var now=CampusWeekV2.Moment(S);
            var flags=S.storyFlags.ToArray();
            yield return Press(Card(learned?"compare":"look"));
            yield return Press("Encounter_Exit");yield return Press("Encounter_Stay");
            Assert.NotNull(Fight);
            yield return Press("Encounter_Exit");yield return Press("Encounter_Withdraw");
            yield return Return();
            Assert.False(S.HasStoryFlag(key+"settled"));
            CollectionAssert.AreEquivalent(flags,S.storyFlags);
            Assert.AreEqual(now,CampusWeekV2.Moment(S));Assert.AreEqual(budget,CampusWeekV2.FreeLeft(S));Assert.AreEqual(ap,S.timeActionState.currentActionPoints);
            TestContext.WriteLine("withdrew unchanged: "+key+" AP="+ap+" left="+budget);
        }
        IEnumerator Resolve(bool peer)
        {
            string where=peer?"peer":"quiz";
            yield return Capture(where+"-01-open");
            if(learned)
            {
                yield return Press(Card("compare"));yield return Press(Card("first"));yield return Press("Encounter_End");
                TestContext.WriteLine(where+" same prefix: "+Label("Intent")+" second="+Usable("second"));
                yield return Capture(where+"-02-prefix");
                Assert.AreEqual(!peer,Usable("second"),"peer must call her back; quiz can directly write");
                if(peer)yield return Press(Card("hold"));
                yield return Press(Card("second"));
            }
            else
            {
                yield return Press(Card("second"));yield return Press(Card("hold"));yield return Press("Encounter_End");
                yield return Press(Card("look"));yield return Press(Card("check"));
                Assert.False(Usable("first"),"after the two-step check one energy is short");
                yield return Capture(where+"-02-short");
                yield return Press("Encounter_End");
            }
            yield return Until(()=>Active("Encounter_Return")!=null,"receipt "+where);
            yield return Capture(where+"-03-result");
            yield return Return();
            Facts(peer,learned,true,learned);
        }
        static void Facts(bool peer,bool first,bool second,bool used)
        {
            var key=peer?CampusEncounterRoute.Peer:CampusEncounterRoute.Quiz;
            Assert.True(S.HasStoryFlag(key+"settled"),"missing settlement "+key);
            Assert.AreEqual(first,S.HasStoryFlag(key+"first"));
            Assert.AreEqual(second,S.HasStoryFlag(key+"second"));
            Assert.AreEqual(!first,S.HasStoryFlag(key+"lost_first"));
            Assert.AreEqual(!second,S.HasStoryFlag(key+"lost_second"));
            Assert.AreEqual(used,S.HasStoryFlag(key+"used_compare"));
            Assert.AreEqual(peer?TimePeriod.Evening:TimePeriod.Afternoon,CampusWeekV2.Moment(S));
            Assert.AreEqual(peer?4:1,CampusWeekV2.FreeLeft(S));
            if(!peer)
            {
                Assert.AreEqual(-1,CampusWeekV2.QuizScore(S));
                Assert.True(S.HasStoryFlag(CampusWeekV2.UngradedQuiz));
                Assert.False(S.HasStoryFlag("primary_two_numbers_quiz_settled"));
                Assert.False(S.storyFlags.Any(f=>f.StartsWith("campus_week_v2_score_")||f.StartsWith("campus_week_deck_aftermath_")));
            }
            TestContext.WriteLine("settled "+key+" held="+first+"/"+second+" used="+used+" remaining="+CampusWeekV2.FreeLeft(S));
        }
        IEnumerator GreetAtDesk()
        {
            yield return Walk(Key.W,-.65f);yield return Walk(Key.A,-3.2f);
            yield return Tap(CampusWeekSocial.SeatId);yield return ReadStory();yield return Quiet();
            Assert.True(S.HasStoryFlag(CampusWeekSocial.Met),"meet via the classroom desk");
            // The shelf aisle is behind the desks. Do not try to walk through the centre desk.
            yield return Walk(Key.D,-2.30f);yield return Walk(Key.S,-4.20f);
        }

        IEnumerator FromCorridorToDesk()
        {
            // Returning through the school gate now spawns at the north-east classroom door.
            yield return Walk(Key.S,1.45f);yield return Walk(Key.A,-2.30f);
            yield return Walk(Key.S,-.65f);yield return Walk(Key.A,-3.2f);
        }

        IEnumerator Run(bool useShelf)
        {
            // A batch can run all three paths in one save directory. Never overwrite another run.
            // Skipped reuses its own first slot only after the last read of that checkpoint.
            int beforePeer=useShelf?1:5,afterPeer=useShelf?2:6,beforeQuiz=useShelf?3:7,afterQuiz=useShelf?4:5;
            learned=useShelf;
            yield return NewGame();
            yield return GreetAtDesk();
            yield return Reach(1);
            if(learned)
            {
                yield return Walk(Key.D,7.90f);yield return Walk(Key.S,-5.20f);
                yield return Tap(CampusWeekBookShelf.PointId);
                yield return SelectStory("按书脊给封套配册");
                yield return Capture("00-shelf");
                yield return CampusWeekClassroomPlayModeTests.MatchShelfBooks();
                yield return Capture("00b-shelf-receipt");
                yield return ReadStory();yield return Quiet();
                Assert.AreEqual(TimePeriod.Evening,CampusWeekV2.Moment(S));
            }
            Assert.AreEqual(learned,CampusWeekMethods.KnowsCompare(S));
            yield return FinishDay(1);yield return Reach(2);yield return FinishDay(2);yield return Reach(3);
            yield return Save(beforePeer);yield return Reload(beforePeer);
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(S));
            yield return FromCorridorToDesk();
            yield return Capture("01-peer-seat");
            yield return Open(true);yield return Withdraw(true);
            yield return Open(true);yield return Resolve(true);
            yield return Save(afterPeer);yield return Reload(afterPeer);
            Facts(true,learned,true,learned);
            yield return FinishDay(3);yield return Reach(4);
            var desk=GameObject.Find("StudentDesk_R01_C02/周三借阅单");
            Assert.NotNull(desk);
            Assert.AreEqual(learned,desk.GetComponent<SpriteRenderer>().enabled);
            Assert.True(desk.transform.GetChild(0).GetComponent<SpriteRenderer>().enabled);
            yield return Capture("02-thursday-desk");
            int beforeTalk=CampusWeekV2.FreeLeft(S);
            yield return FromCorridorToDesk();yield return Tap(CampusWeekSocial.SeatId);
            yield return SelectStory("听阿禾说说昨天");
            yield return Until(()=>MapEventChoiceView.Instance?.IsOpen==true &&
                MapEventChoiceView.Instance.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("昨天的还书条")),"Thursday follow-up");
            var words=MapEventChoiceView.Instance.GetComponentsInChildren<Text>().Single(t=>t.name=="Body").text;
            StringAssert.Contains(learned?"你让他们停下来":"还有人问我还没还书",words);
            Assert.AreEqual(learned,words.Contains("明早我先把名字抄好"));
            TestContext.WriteLine("Thursday: "+words);
            yield return SelectStory("回到座位");yield return Quiet();
            Assert.True(S.HasStoryFlag(CampusWeekSocial.ThursdaySeen));
            Assert.AreEqual(beforeTalk,CampusWeekV2.FreeLeft(S));
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(S));
            var journal=Map().taskBoardView;
            Map().hudView.prototypeHud.taskButton.onClick.Invoke();yield return null;
            var entry=journal.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Task_") &&
                b.GetComponentsInChildren<Text>().Any(t=>t.text=="展示以后，留一行"));
            entry.onClick.Invoke();yield return null;
            var pencil=journal.GetComponentsInChildren<Button>().Single(b=>b.name=="PlanBoard"&&b.IsInteractable());
            int budget=CampusWeekV2.FreeLeft(S);
            pencil.onClick.Invoke();yield return null;
            Assert.AreEqual(CampusWeekFridayPlan.Choice.Board,CampusWeekFridayPlan.Written(S));
            Assert.AreEqual(budget,CampusWeekV2.FreeLeft(S));
            journal.Hide();yield return null;
            yield return FinishDay(4);yield return Reach(5);
            Assert.IsNull(GameObject.Find("StudentDesk_R01_C02/周三借阅单"));
            yield return Capture("03-exam-entry");
            Assert.True(CampusWeekV2.IsExamDue(S));
            yield return Save(beforeQuiz);
            int stress=S.playerState.pressure,confidence=S.playerState.confidence,energy=S.playerState.energy;
            yield return Open(false,learned);yield return Withdraw(false);
            Assert.AreEqual(energy,S.playerState.energy);
            Assert.True(CampusWeekV2.IsExamDue(S));
            yield return Open(false,!learned);yield return Resolve(false);
            Assert.AreEqual(stress,S.playerState.pressure);
            Assert.AreEqual(confidence,S.playerState.confidence);
            Assert.AreEqual(Math.Max(0,energy-8),S.playerState.energy);
            yield return Save(afterQuiz);yield return Reload(afterQuiz);
            Facts(false,learned,true,learned);
            Assert.False(CampusWeekV2.IsExamDue(S));
            Assert.IsNull(Active("StageBossEntry"));
            if(!learned)
            {
                yield return Reload(beforeQuiz);yield return Open(false);
                yield return Press(Card("first"));yield return Press(Card("look"));yield return Press("Encounter_End");
                yield return Press(Card("check"));yield return Press(Card("second"));yield return Capture("quiz-04-basic-win");
                yield return Return();Facts(false,true,true,false);
                yield return Reload(beforeQuiz);yield return Open(false,true);
                yield return Press("Encounter_End");yield return new WaitForSecondsRealtime(.48f);yield return Press("Encounter_End");
                yield return Capture("quiz-05-missed");yield return Return();Facts(false,false,false,false);
            }
            if(learned)
            {
                yield return Walk(Key.A,-2.30f);yield return Walk(Key.W,2.70f);
                yield return Tap("school_blackboard_study");
                yield return SelectStory("在黑板前看笔记");yield return ReadStory();yield return Quiet();
                Assert.AreEqual(TimePeriod.Evening,CampusWeekV2.Moment(S));
                Assert.True(S.HasStoryFlag(CampusWeekDeck.AftermathDone));
                Assert.True(S.HasStoryFlag(CampusEncounterRoute.Quiz+"read_notes"));
                Assert.False(S.storyFlags.Any(f=>f.StartsWith("campus_week_deck_aftermath_")&&f!=CampusWeekDeck.AftermathDone));
                yield return Travel("location_home","HomeLivingRoomScene");
                StringAssert.Contains("周五照做了",CampusWeekFridayPlan.Memory(S));
            }
            else
            {
                yield return Travel("location_home","HomeLivingRoomScene");yield return Room("HomeBedroomScene");yield return Quiet();
                yield return Walk(Key.D,-5.70f);
                yield return Tap("activity_home_rest_early_sleep");yield return SelectStory("展示后休息一会儿");
                yield return Until(()=>CampusWeekV2.IsRecapDue(S),"Friday rest");
                Assert.False(S.HasStoryFlag(CampusEncounterRoute.Quiz+"read_notes"));
                StringAssert.Contains("展示后还是选了回家先歇一会儿",CampusWeekFridayPlan.Memory(S));
            }
            Assert.True(CampusWeekV2.IsRecapDue(S));
            string page=CampusWeekJournal.Page(S);
            StringAssert.DoesNotContain("/75",page);
            StringAssert.DoesNotContain("多看了一张牌",page);
            StringAssert.Contains("周五小组展示",page);
            StringAssert.DoesNotContain("小测",page);
            StringAssert.Contains(learned?"我纠正了传话":"我听完了阿禾的话",page);
            StringAssert.Contains(learned?"主画挂上了":"名签也留在了桌上",page);
            Assert.AreEqual(learned,S.HasStoryFlag(CampusEncounterRoute.AheHelp));
            yield return Click("CampusWeekSchedule");
            yield return Capture("journal-01-result");
            yield return SelectStory(CampusWeekV2.Intentions[0]);yield return ReadStory();
            Assert.True(CampusWeekV2.IsComplete(S));
            Assert.AreEqual(-1,CampusWeekV2.QuizScore(S));
            TestContext.WriteLine("final journal accessible, no numeric score; committed facts "+page);
        }
        [UnityTest] public IEnumerator DefaultPreservesOlderRun()
        {
            learned=false;
            yield return NewGame(observeArrival:true);
            yield return Save(8);yield return Load(8);
            Assert.AreNotSame(S,read.Session);
            Assert.AreNotSame(S.storyFlags,read.Session.storyFlags);
            read.Session.ClearStoryFlag(CampusEncounterRoute.Version);
            read.Session.ClearStoryFlag(CampusWeekIdentity.SchoolStart);
            Assert.True(CampusEncounterRoute.Pilot(S),"the live session was not edited");
            Assert.False(CampusEncounterRoute.Pilot(read.Session));
            GameFlowRestoreResult status=null;
            yield return app.FlowService.RestoreLoadedGameAsync(read,r=>status=r);
            Assert.True(status?.Success??false,"legacy restore "+status?.ErrorCode);
            yield return Quiet();
            Assert.False(CampusEncounterRoute.Pilot(S));
            yield return Save(9);
            yield return app.ReturnToMenuAsync();
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true &&
                !app.Lifetime.IsActive && !app.Backend.IsBusy && !app.SaveService.IsBusy &&
                app.Coordinator.State==PauseMenuState.Title,"ready title");
            yield return Click("CampusWeekEntry");
            Assert.IsNull(Active("CampusWeekPilotToggle"));
            yield return Press("CampusWeekArchives");
            yield return Press("CampusWeekContinue");
            yield return Until(()=>Map()?.sessionState?.runId==run && !app.Backend.IsBusy && app.Lifetime.IsActive,"continue old game");
            yield return Quiet();
            Assert.False(CampusEncounterRoute.Pilot(S),"continue cannot promote a legacy save");
            Assert.False(S.storyFlags.Any(f=>f.StartsWith(CampusEncounterRoute.Version)));
            Assert.False(S.HasStoryFlag(CampusWeekIdentity.SchoolStart));
            yield return app.ReturnToMenuAsync();
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true &&
                !app.Lifetime.IsActive && !app.Backend.IsBusy && !app.SaveService.IsBusy &&
                app.Coordinator.State==PauseMenuState.Title,"ready after legacy resume");
            yield return Click("CampusWeekEntry");
            Assert.IsNull(Active("CampusWeekPilotToggle"));
        }
        // Reuse the live title route, map resolver, HUD and peer event. Opt in only for a visual pass.
        [UnityTest] public IEnumerator CampusUiWalkthrough()
        {
            if(!Application.isBatchMode || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE")))
                Assert.Ignore("Explicit campus UI capture only.");
            learned=false;
            yield return NewGame();
            yield return Until(()=>!GameObject.Find("SaveFeedbackPanel"),"arrival toast finished");
            var board=Map().taskBoardView;
            var hud=Map().hudView.prototypeHud;
            int energy=S.playerState.energy, left=CampusWeekV2.FreeLeft(S);
            AssertHit(hud.taskButton);
            StringAssert.Contains("春",hud.dateText.text);
            StringAssert.Contains("准备上课",hud.taskObjectiveText.text);
            StringAssert.Contains("日程",hud.taskRemainingText.text);
            yield return Capture("01-school-HUD");
            yield return Press(hud.taskButton.name);
            yield return Until(()=>board.panelRoot.activeInHierarchy,"open task journal");
            yield return Capture("02-task-journal");
            yield return Press(board.closeButton.name);
            yield return Quiet();
            Assert.False(board.panelRoot.activeInHierarchy);
            yield return Press("CampusWeekSchedule");
            yield return Until(()=>MapEventChoiceView.Instance?.IsOpen==true && Active("Choice0")!=null,"normal class choices");
            Assert.IsNull(Active("Choice1"),"normal class has no worksheet choice");
            Assert.IsTrue(Active("Choice0").GetComponentsInChildren<Text>().Any(t=>t.text.Contains("上课并到放学")));
            yield return Capture("03-schedule");
            yield return Press("Cancel");
            yield return Quiet();
            Assert.False(S.HasStoryFlag(CampusWeekSocial.Met));
            keyboard.MakeCurrent();
            yield return Walk(Key.W,-.65f);yield return Walk(Key.A,-3.20f);
            yield return null;
            var seat=Map().facingInteractor.currentTarget;
            Assert.AreEqual(CampusWeekSocial.SeatId,seat?.interactionId);
            var hint=seat.transform.Find("CampusInteractionHint");
            Assert.True(hint!=null && hint.gameObject.activeInHierarchy && hint.GetComponent<SpriteRenderer>().sprite!=null,"active seat hint");
            yield return Capture("04-peer-prompt");
            Assert.True(Map().promptView.panelRoot.activeInHierarchy);
            Assert.False(Map().promptView.canvasGroup.blocksRaycasts);
            yield return Tap(CampusWeekSocial.SeatId);
            yield return Until(()=>MapEventChoiceView.Instance?.IsOpen==true && Active("Choice0")!=null,"optional greeting");
            Assert.True(S.HasStoryFlag(CampusWeekSocial.Met));
            Assert.True(GameplayInputGate.IsBlocked);
            yield return null;
            Assert.True(!hint || !hint.gameObject.activeInHierarchy,"dialogue hides a nearby hint");
            yield return Capture("05-peer-greeting");
            yield return Press("Choice0");
            yield return Capture("06-peer-selected");
            yield return Press("Confirm");
            yield return Quiet();
            Assert.False(MapEventChoiceView.Instance.IsOpen);
            Assert.AreEqual(1,CampusWeekV2.Day(S));
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(S));
            Assert.AreEqual(energy,S.playerState.energy);
            Assert.AreEqual(left,CampusWeekV2.FreeLeft(S));
            yield return Walk(Key.D,-2.30f);
            yield return Capture("07-return-HUD");
        }
        [UnityTest] public IEnumerator MotherArtInExistingHome()
        {
            if (!Application.isBatchMode || string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE")))
                Assert.Ignore("Explicit visual capture only.");
            learned=false;
            yield return NewGame();
            yield return Reach(1);
            yield return Advance(S,1,TimePeriod.Evening);
            yield return Travel("location_home","HomeLivingRoomScene");
            yield return Quiet();
            var target=Object.FindObjectsByType<MapInteractionTarget>()
                .Single(t=>t.interactionId=="activity_home_family_dinner");
            var renderer=target.GetComponentsInChildren<SpriteRenderer>()
                .Single(sr=>sr.gameObject.name=="Visual");
            Assert.AreEqual("MotherIdle64",renderer.sprite.name);
            Assert.AreEqual(32f,renderer.sprite.pixelsPerUnit);
            Assert.AreEqual(64f,renderer.sprite.rect.width);
            Assert.That(renderer.sprite.pivot.y,Is.EqualTo(31f).Within(.001f));
            Assert.AreEqual(Vector3.one * 1.25f,renderer.transform.localScale);
            var toast=Map().locationToastView;
            yield return Until(()=>!GameObject.Find("SaveFeedbackPanel") &&
                (toast==null || !toast.isActiveAndEnabled ||
                 toast.canvasGroup==null || toast.canvasGroup.alpha<.01f),"home visual settled");
            yield return Capture("01-mother-world");
            int left=CampusWeekV2.FreeLeft(S), energy=S.playerState.energy;
            yield return Interact("activity_home_family_dinner");
            yield return Until(()=>MapEventChoiceView.Instance?.IsOpen==true,"existing dinner options");
            var portrait=GameObject.Find("SpeakerPortrait")?.GetComponent<Image>();
            Assert.IsNotNull(portrait);
            Assert.AreEqual("MotherDialogue",portrait.sprite.name);
            yield return Capture("02-mother-portrait");
            yield return Press("Cancel");
            yield return Quiet();
            Assert.AreEqual(left,CampusWeekV2.FreeLeft(S));
            Assert.AreEqual(energy,S.playerState.energy);
        }
        // One opt-in capture; the clock advances only through the timetable. No injected state.
        [UnityTest] public IEnumerator CampusMapCircuit()
        {
            var circuit=Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_MAP_CIRCUIT");
            bool edges=circuit=="edges";
            bool clubOnly=circuit=="club-only";
            bool homeOnly=circuit=="home-only";
            if(!Application.isBatchMode || (!edges && !clubOnly && !homeOnly && circuit!="1") ||
               string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE")))
                Assert.Ignore("Explicit in-project map capture only.");
            learned=false;
            yield return NewGame();
            var student=P;
            var week=S;
            var visited=week.locationState.visitedLocationIds.Contains("location_club");
            var unlocked=week.locationState.unlockedLocationIds.Contains("location_club");
            const string school="SchoolMapScene", hall="SchoolCorridorRoom", club="ClubRoomMapScene",
                field="SchoolFieldRoom", home="HomeLivingRoomScene", hub="StageHubMapScene";

            void Landing(string scene,string spawn)
            {
                Assert.AreEqual(scene,SceneManager.GetActiveScene().name);
                Assert.AreSame(student,P);Assert.AreSame(week,S);
                Assert.AreEqual(1,Object.FindObjectsByType<RpgPlayerController>().Length);
                Assert.AreSame(P,PlayerManager.Instance.CurrentPlayer);
                Assert.AreEqual(scene.StartsWith("Home",StringComparison.Ordinal)?"location_home":"location_school",S.locationState.currentLocationId);
                var marker=Object.FindObjectsByType<PlayerSpawnPoint>().Single(t=>t.gameObject.scene==SceneManager.GetActiveScene() && t.Matches(spawn));
                Assert.Less(Vector2.Distance(marker.transform.position,P.transform.position),.09f,scene+"/"+spawn);
                var shape=P.bodyCollider;
                if(P.YardFloor!=null)Assert.True(P.YardFloor.SafeLanding(P.transform.position),spawn);
                else foreach(var c in Physics2D.OverlapBoxAll(shape.bounds.center,shape.bounds.size,0f))
                    if(c!=null && !c.isTrigger && c.attachedRigidbody!=P.body && !c.transform.IsChildOf(P.transform))
                        Assert.GreaterOrEqual(shape.Distance(c).distance,-.005f,spawn+" overlaps "+c.name);
                if(scene.StartsWith("Home",StringComparison.Ordinal))
                {
                    Assert.AreEqual(8f,Map().cameraController.targetCamera.orthographicSize,.03f,scene+" camera");
                    Assert.AreEqual((Vector2)P.transform.position,HomeLanding.Resolve(Map(),P,P.transform.position),
                        scene+" must preserve valid old save positions");
                    var shade=GameObject.Find("FloorShade").GetComponent<SpriteRenderer>();
                    Assert.AreEqual(64f,shade.sprite.pixelsPerUnit);
                    Assert.AreEqual(new Vector2(1792f,1024f),shade.sprite.rect.size);
                    Assert.IsTrue(shade.GetComponent<HomeRoomDressing>().enabled);
                }
                TestContext.WriteLine("[Map] "+scene+"/"+spawn+" "+P.transform.position+" day="+CampusWeekV2.Day(S)+" "+CampusWeekV2.Moment(S));
            }
            IEnumerator Picture(string label)
            {
                var toast=Map().locationToastView;
                yield return Until(()=>!GameObject.Find("SaveFeedbackPanel") &&
                    (toast==null || !toast.isActiveAndEnabled || toast.canvasGroup==null || toast.canvasGroup.alpha<.01f),"settled "+label);
                yield return Capture(label+"-HUD");
            }
            // A short second pass for the two solid rail sections and the field boundary.
            IEnumerator SouthEdge(string label,float limit,float railTopY)
            {
                yield return Walk(Key.S,limit+.10f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S));
                yield return new WaitForSeconds(.32f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Quiet();
                float y=P.transform.position.y;
                TestContext.WriteLine("[Map] "+label+" center="+P.transform.position+" collider bottom="+P.bodyCollider.bounds.min.y);
                Assert.That(y,Is.EqualTo(limit).Within(.10f),label);
                Assert.Greater(y-1.25f,railTopY,label+" sprite crossed painted railing");
                yield return Picture(label);
            }
            IEnumerator Door(string id,string scene,string spawn)
            {
                int ap=S.timeActionState.currentActionPoints,energy=S.playerState.energy,free=CampusWeekV2.FreeLeft(S);
                var moment=CampusWeekV2.Moment(S);
                yield return Tap(id);
                yield return Until(()=>SceneManager.GetActiveScene().name==scene && Map()?.playerController==student &&
                    !FadeController.Instance.canvasGroup.blocksRaycasts,"door "+id+" to "+scene);
                yield return Quiet();
                Landing(scene,spawn);
                Assert.AreEqual(moment,CampusWeekV2.Moment(S));
                Assert.AreEqual(energy,S.playerState.energy);Assert.AreEqual(ap,S.timeActionState.currentActionPoints);
                Assert.AreEqual(free,CampusWeekV2.FreeLeft(S));
            }
            IEnumerator ViaHub(string exit,string location,string scene,string spawn)
            {
                yield return Tap(exit);
                yield return Until(()=>SceneManager.GetActiveScene().name==hub &&
                    Object.FindAnyObjectByType<StageHubMapSceneController>()?.locationSceneRouter!=null,"hub via "+exit);
                var router=Object.FindAnyObjectByType<StageHubMapSceneController>().locationSceneRouter;
                var denied=router.EnterLocationScene("location_club");
                Assert.False(denied.success||denied.didLoadUnityScene);
                Assert.AreEqual(StageMapLocationStatus.Locked,denied.status,denied.message);
                Assert.AreEqual(visited,week.locationState.visitedLocationIds.Contains("location_club"));
                Assert.AreEqual(unlocked,week.locationState.unlockedLocationIds.Contains("location_club"));
                TestContext.WriteLine("[Map] "+exit+" -> hub; formal club: "+denied.status+"; next="+location);
                var destination=router.EnterLocationScene(location);
                Assert.True(destination.success && destination.didLoadUnityScene,destination.message);
                yield return Until(()=>SceneManager.GetActiveScene().name==scene && Map()?.playerController==student,"route "+location);
                yield return Quiet();
                Landing(scene,spawn);
            }

            Landing(school,"school_entry");
            yield return Picture("01-classroom");
            if(edges)
            {
                var board=Map().taskBoardView;
                yield return Press(Map().hudView.prototypeHud.taskButton.name);
                yield return Until(()=>board.panelRoot.activeInHierarchy,"open task journal");
                yield return Capture("01a-task-journal");
                yield return Press(board.closeButton.name);
                yield return Quiet();
                Assert.False(board.panelRoot.activeInHierarchy);
                Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(S));
                keyboard.MakeCurrent();
            }
            if(circuit=="1")yield return GreetAtDesk();
            yield return Reach(1);
            if(homeOnly)
            {
                yield return Travel("location_home",home);yield return Quiet();
                Landing(home,"spawn_entry");
            }
            else
            {
                yield return Walk(Key.W,1.45f);yield return Walk(Key.D,2.3f);yield return Walk(Key.D,8.5f);
                yield return Walk(Key.W,2.55f);yield return Door("school_to_corridor",hall,"corridor_from_school");
                if(edges)
                {
                    yield return SouthEdge("02a-west-rail",-3.39f,-4.6875f);
                    yield return Walk(Key.W,1f);
                }
                else
                {
                    yield return Walk(Key.W,2.45f);yield return Door("corridor_to_school",school,"school_from_corridor");
                    yield return Walk(Key.W,2.55f);yield return Door("school_to_corridor",hall,"corridor_from_school");
                }
                yield return Walk(Key.D,0f);yield return Picture("02-corridor");
                if(!clubOnly)
                {
                    yield return Walk(Key.D,9.45f);yield return Door("corridor_to_field",field,"field_from_corridor");
                    yield return Walk(Key.S,-1f);yield return Picture("03-field");
                    if(edges)yield return SouthEdge("03a-field-rail",P.movementMin.y,-17.081f);
                    yield return Walk(Key.W,SchoolFieldLayout.ReturnDoor.y-.65f);yield return Door("field_to_corridor",hall,"corridor_from_field");
                    yield return Walk(Key.A,6f);
                }
                else yield return Walk(Key.D,6f);
                if(edges)
                {
                    yield return SouthEdge("03b-east-rail",-3.39f,-4.6875f);
                    yield return Walk(Key.W,0f);
                }
                else
                {
                    yield return Walk(Key.W,2.5f);
                    yield return Door("corridor_to_club",club,"club_from_corridor");
                    Assert.False(Object.FindObjectsByType<MapInteractionTarget>().Any(t=>t.isActiveAndEnabled &&
                        (t.interactionId=="club_exit" || t.interactionId=="club_relax" || t.interactionId=="club_planning" ||
                         t.interactionId?.StartsWith("club_meeting",StringComparison.Ordinal)==true)),"visitor saw a formal club action");
                    yield return Picture("04-club");
                    // Walk all four sides of the same table without using the club actions.
                    yield return Walk(Key.W,1.54f);
                    yield return Walk(Key.D,3.8f);
                    yield return Picture("04a-club-north");
                    yield return Walk(Key.S,-4.25f);
                    yield return Walk(Key.A,-4.16f);
                    yield return Walk(Key.W,-3.08f);
                    yield return Walk(Key.A,-5.5f);
                    yield return Door("club_to_corridor",hall,"corridor_from_club");
                    if(clubOnly)yield break;
                    yield return Walk(Key.S,0f);
                }
                yield return Walk(Key.A,0f);
                yield return Walk(Key.S,-4.35f);
                yield return Door("corridor_to_gate","SchoolFrontGateRoom","gate_from_corridor");
                yield return Walk(Key.S,-3.6f);
                yield return ViaHub("gate_to_world","location_home",home,"spawn_entry");
            }
            // A clear coordinate is unchanged. A blocked old coordinate is rehomed
            // near the same object without moving this live session or writing a save.
            var table=GameObject.Find("CoffeeTableObjectVisual").GetComponent<BoxCollider2D>();
            Vector2 blocked=(Vector2)table.bounds.center-((Vector2)P.bodyCollider.bounds.center-(Vector2)P.transform.position);
            Vector2 recovered=HomeLanding.Resolve(Map(),P,blocked);
            Assert.That(Vector2.Distance(recovered,blocked),Is.InRange(.01f,2f),"obstructed legacy save");
            Assert.AreEqual(recovered,HomeLanding.Resolve(Map(),P,recovered),"recovery must be stable");
            TestContext.WriteLine("[Home] save collision "+blocked+" -> "+recovered);
            var referenceDoor = GameObject.Find("DoorToKitchen").transform.Find("DoorVisual").GetComponent<SpriteRenderer>();
            var southDoor = GameObject.Find("ExitDoorObject").transform.Find("DoorVisual").GetComponent<SpriteRenderer>();
            Assert.AreSame(referenceDoor.sprite, southDoor.sprite, "Keep north and south art");
            var westDoor = GameObject.Find("DoorToStudy").transform.Find("DoorVisual").GetComponent<SpriteRenderer>();
            var eastDoor = GameObject.Find("DoorToBedroom").transform.Find("DoorVisual").GetComponent<SpriteRenderer>();
            Assert.AreNotSame(referenceDoor.sprite, westDoor.sprite, "West needs side-wall projection");
            Assert.AreSame(westDoor.sprite, eastDoor.sprite, "East mirrors the west projection");
            Assert.False(westDoor.flipX);
            Assert.True(eastDoor.flipX);
            Assert.That(westDoor.sprite.pixelsPerUnit, Is.EqualTo(64));
            foreach (var sideDoor in new[] { westDoor, eastDoor })
            {
                var motion = sideDoor.GetComponent<MapDoorAnimator>();
                Assert.AreEqual(4, motion.openFrames.Length);
                Assert.AreEqual(3, motion.closeFrames.Length);
                Assert.AreSame(sideDoor.sprite, motion.openFrames[0]);
                Assert.AreSame(sideDoor.sprite, motion.closeFrames[2]);
                foreach (var frame in motion.openFrames) Assert.That(frame.pixelsPerUnit, Is.EqualTo(64));
            }
            yield return Advance(S,1,TimePeriod.Evening);yield return Quiet();yield return Picture("05-living");
            yield return Walk(Key.A,-9.7f);yield return Walk(Key.W,0f);
            yield return Door("room_door_DoorToStudy","HomeStudyRoomScene","spawn_from_living");
            yield return Walk(Key.A,2f);yield return Picture("06-study");yield return Walk(Key.D,9.7f);
            yield return Door("room_door_DoorToLiving",home,"spawn_from_study");
            yield return Walk(Key.D,-5f);yield return Walk(Key.W,3.2f);
            yield return Door("room_door_DoorToKitchen","HomeKitchenScene","spawn_from_living");
            yield return Picture("07-kitchen");yield return Walk(Key.S,-3.28f);
            yield return Door("room_door_DoorToLiving",home,"spawn_from_kitchen");
            if(edges)yield break;
            yield return Walk(Key.S,-1.6f);yield return Walk(Key.D,0f);yield return Walk(Key.D,9.7f);yield return Walk(Key.W,0f);
            yield return Door("room_door_DoorToBedroom","HomeBedroomScene","spawn_from_living");
            yield return Walk(Key.D,-5.5f);yield return Picture("08-bedroom");yield return Walk(Key.A,-9.7f);
            yield return Door("room_door_DoorToLiving",home,"spawn_from_bedroom");
            yield return FinishDay(1);yield return Quiet();
            yield return Walk(Key.S,-1.6f);yield return Walk(Key.A,0f);yield return Walk(Key.S,-3.3f);
            yield return ViaHub("exit_home","location_school","SchoolFrontGateRoom","gate_from_world");
            if(homeOnly)
            {
                var schoolArt = GameObject.Find("SchoolArtRoot").GetComponent<SpriteRenderer>().sprite;
                Assert.That(schoolArt.pixelsPerUnit,Is.EqualTo(64));
                Assert.That(schoolArt.rect.size,Is.EqualTo(new Vector2(1536f,1024f)));
                yield return Picture("09-front-gate");
                yield break;
            }
            yield return Walk(Key.W,3.1f);yield return Door("gate_to_building",hall,"corridor_from_gate");
            yield return Walk(Key.W,1f);yield return Walk(Key.A,-7f);
            yield return Walk(Key.W,2.5f);yield return Door("corridor_to_school",school,"school_from_corridor");
            // Existing weekday helpers route through the hub, with no clock fixture.
            yield return Reach(2);yield return FinishDay(2);yield return Reach(3);
            Assert.True(CampusYardLink.CanVisit(S));
            yield return Walk(Key.D,7.55f);yield return Walk(Key.W,-.08f);
            yield return Door("school_to_yard","SchoolYardRoom","yard_from_class");yield return Picture("09-yard");
            yield return Walk(Key.S,4.53f);yield return Door("yard_back",school,"school_from_yard");
            Assert.AreEqual(3,CampusWeekV2.Day(S));Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(S));
            Assert.True(CampusEncounterRoute.Pilot(S));
            yield return Walk(Key.W,1.45f);yield return Walk(Key.A,-3.2f);yield return Walk(Key.S,-.65f);
            yield return Open(true);yield return Withdraw(true);
        }
        [UnityTest] public IEnumerator UpperFloorWalk()
        {
            learned=false;
            yield return NewGame();
            yield return Reach(1);
            const string hall=CampusSchoolWalk.Corridor, upper=CampusSchoolWalk.Upper;
            int ap=S.timeActionState.currentActionPoints, energy=S.playerState.energy, free=CampusWeekV2.FreeLeft(S);
            var moment=CampusWeekV2.Moment(S);
            float StudentCanvas720()
            {
                var cam = Map().cameraController.targetCamera;
                var r = P.spriteRenderer;
                float spriteWorldHeight = r.sprite.rect.height / r.sprite.pixelsPerUnit * r.transform.lossyScale.y;
                var at = P.transform.position;
                return (cam.WorldToViewportPoint(at + Vector3.up * spriteWorldHeight).y -
                    cam.WorldToViewportPoint(at).y) * 720f;
            }
            float classroomCanvas720 = StudentCanvas720();
            Assert.That(Map().cameraController.targetCamera.orthographicSize, Is.EqualTo(8f).Within(.001f));
            void Unchanged(string scene)
            {
                Assert.AreEqual(scene,SceneManager.GetActiveScene().name);
                var lens = Map().cameraController.targetCamera;
                Assert.That(lens.orthographicSize, Is.EqualTo(8f).Within(.001f), scene + " camera scale");
                Assert.That(StudentCanvas720(), Is.EqualTo(classroomCanvas720).Within(.02f), scene + " character size");
                var shell = GameObject.Find("SchoolArtRoot").GetComponent<SpriteRenderer>();
                Assert.That(shell.sprite.pixelsPerUnit, Is.EqualTo(64f));
                Assert.That(shell.bounds.size.x, Is.EqualTo(24f).Within(.001f));
                Assert.That(shell.bounds.size.y, Is.EqualTo(16f).Within(.001f));
                TestContext.WriteLine("Campus scale " + scene + ": " + StudentCanvas720() + " px at 720p, PPU " + shell.sprite.pixelsPerUnit);
                Assert.AreEqual("location_school",S.locationState.currentLocationId);
                Assert.AreEqual(1,CampusWeekV2.Day(S));
                Assert.AreEqual(moment,CampusWeekV2.Moment(S));
                Assert.AreEqual(ap,S.timeActionState.currentActionPoints);
                Assert.AreEqual(energy,S.playerState.energy);
                Assert.AreEqual(free,CampusWeekV2.FreeLeft(S));
            }
            IEnumerator WalkThrough(Key key,string scene,float landingY)
            {
                var student=P;
                var state=S;
                Assert.IsNull(Map().facingInteractor.currentTarget);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                yield return Until(()=>SceneTransitionManager.HasActiveTransition,"stepping onto "+scene);
                float sole=student.bodyCollider.bounds.min.y;
                TestContext.WriteLine("Stair "+key+" at sole "+sole+" -> "+scene);
                if (key==Key.W) Assert.GreaterOrEqual(sole,2.9375f-.01f);
                else Assert.LessOrEqual(sole,-5.125f+.01f);
                yield return Until(()=>SceneManager.GetActiveScene().name==scene && Map()?.playerController==student &&
                    !FadeController.Instance.canvasGroup.blocksRaycasts,"walk to "+scene);
                Assert.That(P.transform.position.y,Is.EqualTo(landingY).Within(.20f));
                // Hold the same direction across the fade, then idle. Neither can reverse the trip.
                yield return new WaitForSecondsRealtime(.30f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Quiet();
                Assert.AreSame(student,P);
                Assert.AreSame(state,S);
                Assert.False(SceneTransitionManager.HasActiveTransition);
                Unchanged(scene);
            }
            IEnumerator Picture(string name)
            {
                var toast=Map().locationToastView;
                yield return Until(()=>!GameObject.Find("SaveFeedbackPanel") &&
                    (toast==null || !toast.isActiveAndEnabled || toast.canvasGroup==null || toast.canvasGroup.alpha<.01f),"settled "+name);
                yield return Capture(name);
            }
            yield return Picture("00-classroom-scale");
            yield return Walk(Key.W,1.45f); yield return Walk(Key.D,2.3f); yield return Walk(Key.D,8.5f);
            yield return Walk(Key.W,2.55f); yield return Tap("school_to_corridor");
            yield return Until(()=>SceneManager.GetActiveScene().name==hall && Map()?.playerController!=null,"arrive on 1F");
            yield return Quiet();
            yield return Walk(Key.D,0f);
            Unchanged(hall);
            yield return Picture("01-one");
            // Walk straight across the former stair footprint, then into the wall
            // beside it. Neither should change floor; only the actual opening does.
            yield return Walk(Key.W,2.7f);
            yield return Walk(Key.A,-2.75f);
            yield return Walk(Key.W,3.15f);
            yield return KeyStroke(Key.W,.38f);
            Assert.That(P.transform.position.y,Is.EqualTo(3.22f).Within(.09f),"1F north wall");
            Unchanged(hall);
            yield return Walk(Key.S,2.7f);
            yield return Walk(Key.D,0f);
            yield return Walk(Key.W,3.60f);
            Unchanged(hall);
            yield return Picture("01b-on-approach");
            yield return WalkThrough(Key.W,upper,-2.5f);
            yield return Walk(Key.W,.55f);
            yield return Picture("02-two");
            yield return Walk(Key.D,3f);
            yield return Walk(Key.S,-3.35f);
            yield return KeyStroke(Key.S,.4f);
            Assert.Greater(P.bodyCollider.bounds.min.y,-4.70f,"2F south rail");
            Unchanged(upper);
            yield return Walk(Key.W,1.0f);
            var saved=P.transform.position;
            yield return Save(1);
            yield return Walk(Key.D,4.5f);
            yield return Reload(1);
            Unchanged(upper);
            Assert.Less(Vector2.Distance(saved,P.transform.position),.10f,"2F restore position");
            TestContext.WriteLine("2F save restored "+P.transform.position);
            keyboard.MakeCurrent();
            yield return Walk(Key.A,0f);
            yield return WalkThrough(Key.S,hall,1.95f);
            yield return Picture("03-back");
            yield return Walk(Key.S,1f);
            yield return Walk(Key.D,9.45f);
            yield return Tap("corridor_to_field");
            yield return Until(()=>SceneManager.GetActiveScene().name==CampusSchoolWalk.Field && Map()?.playerController!=null,"retained field door");
            yield return Quiet();
            Unchanged(CampusSchoolWalk.Field);
            yield return Picture("04-field-scale");
            TestContext.WriteLine("School loop OK. AP="+ap+", energy="+energy+", free="+free+", moment="+moment);
        }
        [UnityTest] public IEnumerator Learned()=>Run(true);
        [UnityTest] public IEnumerator Skipped()=>Run(false);
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            if(original!=null)InputSystem.settings=original;
            if(batch!=null)Object.Destroy(batch);
            if(app==null || !previousSlots.HasValue || !app.SaveDirectory.Contains("PauseBatchTests"))yield break;
            yield return Until(()=>!app.SaveService.IsBusy,"stop only after checkpoint");
            if(app.Lifetime.IsActive)yield return app.ReturnToMenuAsync();
            // A previous suite can leave either repository selected. Restore the borrowed
            // selection at the title, so another title test does not inherit our campus tab.
            yield return Until(()=>!app.Lifetime.IsActive&&!app.Backend.IsBusy&&!app.SaveService.IsBusy&&
                app.Coordinator.State==PauseMenuState.Title,"restore original title context");
            Assert.True(app.SelectCampusSlots(previousSlots.Value));
            Assert.AreEqual(previousSlots.Value,app.UsesCampusSlots);
        }
    }
}
#endif
