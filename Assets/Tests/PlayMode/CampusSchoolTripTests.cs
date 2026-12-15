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
    // Isolated Campus Week: menu -> in-session room -> restored room -> school or hub.
    public sealed class CampusSchoolTripTests
    {
        static int Count<T>() where T: Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length;
        static string Counts() => $"rpg={Count<RpgPlayerController>()} camera={Count<Camera>()} " +
            $"listeners={Count<AudioListener>()} animator={Count<Animator>()} " +
            $"target={Count<MapInteractionTarget>()} input={InputSystem.devices.Count}";
        GameApplicationRuntime app;
        bool? previousSlots;
        InputSettings original,batch;
        Keyboard keys;

        IEnumerator ReachWednesday()
        {
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath,LoadSceneMode.Single);
            app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true &&
                !app.Lifetime.IsActive && !app.Backend.IsBusy && !app.SaveService.IsBusy &&
                app.Coordinator.State==PauseMenuState.Title,"ready school title");
            previousSlots=app.UsesCampusSlots;
            yield return Click("CampusWeekEntry");
            yield return Until(()=>Object.FindObjectsByType<InputField>().Any(f=>f.name=="CampusWeekPlayerName"),"campus name");
            Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName").text="林知夏";
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().name=="HomeBedroomScene" && Map()?.sessionState!=null &&
                !app.Backend.IsBusy && app.Lifetime.IsActive && app.Lifetime.RunId==Map().sessionState.runId,"named school run");
            var s=Map().sessionState;
            yield return ReadStory();
            yield return Room("HomeLivingRoomScene");
            yield return Interact("activity_home_family_dinner");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room("HomeBedroomScene");
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            for(int day=1;day<=3;day++)
            {
                yield return Travel("location_school","SchoolMapScene");
                yield return Click("CampusWeekSchedule");
                yield return SelectStory(day==1?"指给他看":day==2?"改到周四":"回到座位");
                yield return ReadStory();
                if(CampusWeekV2.Moment(s)==TimePeriod.Morning)yield return Advance(s,day,TimePeriod.Afternoon);
                Assert.AreEqual(day,CampusWeekV2.Day(s));
                if(day==3)break;
                Assert.False(Door("school_to_yard")?.isActiveAndEnabled??false,"closed on days 1+2");
                yield return Advance(s,day,TimePeriod.Evening);
                yield return Travel("location_home","HomeLivingRoomScene");
                yield return Advance(s,day,TimePeriod.Night);
                yield return Advance(s,day+1,TimePeriod.Morning);
            }
            yield return Until(()=>!GameplayInputGate.IsBlocked&&!app.SaveService.IsBusy &&
                !app.Backend.IsBusy&&Map()?.playerController?.canMove==true,"Wednesday free to walk");
            Assert.AreSame(s,Map().sessionState);
            Assert.True(CampusWeekPractice.Available(s));
            Assert.AreEqual(1,s.timeActionState.currentActionPoints);
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(s));
            Assert.AreEqual("location_school",s.locationState.currentLocationId);
            yield return Until(()=>Door("school_to_yard")!=null && Door("school_to_yard").enabled,"arm optional door at school");
        }

        static MapInteractionTarget Door(string id)=>Map()?.interactionTargets?.SingleOrDefault(t=>t!=null&&t.interactionId==id);
        static RpgPlayerController P=>Map().playerController;
        static Vector2 Root(float x,float y)=>new Vector2(x/16,(360-y)/16+1.2109375f);
        static Vector2 Feet=>new Vector2(P.transform.position.x*16,360-(P.transform.position.y-1.2109375f)*16);
        string run;
        void Verify(string id)
        {
            var s=Map().sessionState;
            Assert.AreEqual(run,s.runId);
            Assert.AreEqual(run,app.Lifetime.RunId);
            Assert.AreEqual(1,Count<RpgPlayerController>());
            Assert.AreEqual(1,Count<Camera>());
            Assert.AreEqual(1,Count<AudioListener>());
            Assert.AreSame(P,PlayerManager.Instance.CurrentPlayer);
            Assert.AreSame(P.transform,Map().cameraController.followTarget);
            Assert.True(P.canMove);
            Assert.AreEqual("location_school",s.locationState.currentLocationId);
            Assert.AreEqual(3,CampusWeekV2.Day(s));
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(s));
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(1,s.timeActionState.currentActionPoints);
            Assert.False(s.HasStoryFlag(CampusWeekPractice.Done));
            TestContext.WriteLine(id+" scene="+SceneManager.GetActiveScene().name+" "+Counts()+" root="+P.transform.position+" feet="+Feet+" left=5 ap=1 flags="+string.Join(",",s.storyFlags.Where(a=>a.StartsWith(CampusYardLink.Prefix))));
        }
        // The batch GameView can be 4:3; set the real 16:9 player aspect before the
        // map follows its target. Merely cropping to a 16:9 RenderTexture after the
        // clamp would incorrectly reveal 120 px of black outside the playfield.
        static IEnumerator Capture(string title)
        {
            var rig=Map().cameraController;
            var camera=rig.targetCamera;
            camera.aspect=16f/9f;
            try
            {
                yield return null;yield return null;
                if(P.YardFloor!=null)
                {
                    var a=camera.ViewportToWorldPoint(Vector3.zero);
                    var b=camera.ViewportToWorldPoint(Vector3.one);
                    Assert.That(a.x,Is.GreaterThanOrEqualTo(-.01f),title);
                    Assert.That(a.y,Is.GreaterThanOrEqualTo(-.01f),title);
                    Assert.That(b.x,Is.LessThanOrEqualTo(40.01f),title);
                    Assert.That(b.y,Is.LessThanOrEqualTo(22.51f),title);
                }
                yield return CampusWeekPresentationCapturePlayModeTests.Record(title,.28f);
            }
            finally{if(camera!=null)camera.ResetAspect();}
        }
        void Send(params Key[] pressed){InputSystem.QueueStateEvent(keys,new KeyboardState(pressed));}
        IEnumerator Tap(Key k=Key.E)
        {
            Send(k);yield return null;yield return null;
            Send();yield return null;yield return null;
        }
        IEnumerator Approach(string id)
        {
            yield return Until(()=>!GameplayInputGate.IsBlocked && !app.SaveService.IsBusy && !CampusYardLink.InTransit,"clear "+id);
            // Walk the real gap between the second and third row of desks, or start
            // from the previous visit's door. No teleport, target assignment or facing override.
            if(id=="yard_back")yield return Walk(Key.S,307,true);
            else
            {
                bool exit=id=="school_exit";
                float lane=exit?7.73f:7.57f;
                float y=exit?2.65f:-.08f;
                yield return Walk(Key.D,lane*16,false);
                yield return Walk(P.transform.position.y<y?Key.W:Key.S,360f-(y-1.2109375f)*16,true);
                if(exit)yield return Walk(Key.W,360f-(2.86f-1.2109375f)*16,true);
            }
            yield return null;yield return null;yield return null;
            var root=P.transform.position;
            var current=Map().facingInteractor.currentTarget;
            Assert.AreEqual(id,current?.interactionId,"expected at "+root+" selected="+current?.name+
                " door="+Door(id)?.enabled+" same="+ReferenceEquals(GameBootstrapper.SharedSession,Map().sessionState));
        }
        IEnumerator Cross(bool toYard,bool capture=false)
        {
            string id=toYard?"school_to_yard":"yard_back";
            yield return Approach(id);
            if(capture)yield return Capture(toYard?"01-wet-prints":"08-threshold");
            var p=P;
            var s=Map().sessionState;
            var lifetime=app.Lifetime.RuntimeSessionId;
            Send(Key.E);
            yield return Until(()=>CampusYardLink.InTransit,"begin crossing "+id);
            Assert.Throws<InvalidOperationException>(()=>app.Source.Capture());
            yield return Until(()=>SceneManager.GetActiveScene().path==(toYard?CampusYardLink.Yard:CampusYardLink.School) &&
                Map()!=null && !CampusYardLink.InTransit && !GameplayInputGate.IsBlocked,"finish held crossing "+id);
            yield return new WaitForSecondsRealtime(.13f);Send();yield return null;yield return null;
            Assert.AreSame(s,Map().sessionState);
            Assert.AreSame(p,P);
            Assert.AreEqual(lifetime,app.Lifetime.RuntimeSessionId);
            Assert.Less(Vector2.Distance(P.transform.position,toYard?Root(90,276):new Vector2(6.25f,1.25f)),.04f);
            Assert.AreEqual(toYard?Vector2.up:Vector2.left,P.FacingDirection);
            Assert.AreEqual(toYard,P.YardFloor!=null);
            Assert.AreEqual(8,Map().cameraController.targetCamera.orthographicSize,.01f);
            Verify(id);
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
        IEnumerator Restore(string name)
        {
            var before=app.Lifetime.RuntimeSessionId;
            GameFlowRestoreResult status=null;
            yield return app.FlowService.RestoreLoadedGameAsync(read,r=>status=r);
            Assert.True(status?.Success??false,name+" "+status?.ErrorCode);
            yield return Until(()=>!GameplayInputGate.IsBlocked && !app.Backend.IsBusy && Map()?.playerController?.canMove==true,"restored "+name);
            Assert.AreNotEqual(before,app.Lifetime.RuntimeSessionId);
            yield return null;yield return null;
            Verify(name);
        }
        IEnumerator Walk(Key dir,float axis,bool vertical)
        {
            var start=Feet;bool positive=dir==Key.D || dir==Key.S;
            float now=Time.realtimeSinceStartup;
            Send(Key.LeftShift,dir);
            while(true)
            {
                yield return null;
                var coord=vertical?Feet.y:Feet.x;
                if(positive?coord>=axis:coord<=axis)break;
                Assert.Less(Time.realtimeSinceStartup-now,9,"blocked "+dir+" from "+start+" now "+Feet);
            }
            Send();yield return null;yield return null;
            TestContext.WriteLine("WALK "+dir+" "+start+" -> "+Feet);
        }
        [UnityTest]
        public IEnumerator SchoolDoorRoundTripAndRecovery()
        {
            if(!Application.isBatchMode)Assert.Ignore("Batch saves only.");
            yield return ReachWednesday();
            run=app.Lifetime.RunId;
            original=InputSystem.settings;
            batch=Object.Instantiate(original);batch.hideFlags=HideFlags.HideAndDontSave;
            batch.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batch.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            batch.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings=batch;keys=InputSystem.AddDevice<Keyboard>("SchoolPassageKeyboard");
            if(!keys.enabled)InputSystem.EnableDevice(keys);keys.MakeCurrent();
            Verify("Wednesday");
            yield return Save(1);yield return Load(1);
            string previous=JsonUtility.ToJson(read.Record);
            Assert.False(read.Session.storyFlags.Any(x=>x.StartsWith(CampusYardLink.Prefix)));
            yield return Capture("00-school-arrival");
            yield return Cross(true,true);
            yield return Capture("02-enter");
            yield return Click("CampusWeekSchedule");yield return SelectStory("合上日程");yield return ReadStory();
            Verify("read-only calendar");
            yield return Walk(Key.W,111,true);
            yield return Walk(Key.D,201,false);
            yield return Tap();
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Tapped));
            Assert.False(Map().sessionState.HasStoryFlag(CampusYardLink.Read));
            Assert.False(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            yield return Capture("02b-listen");
            yield return Walk(Key.A,91,false);
            yield return Walk(Key.S,289,true);
            yield return Walk(Key.D,425,false);
            Assert.AreEqual("yard_here",Map().facingInteractor.currentTarget?.interactionId);
            yield return Tap();
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Read));
            Assert.False(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            Assert.True(GameplayInputGate.IsBlocked);
            yield return Capture("03-paper");
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenuState.Gameplay,app.Coordinator.State);
            Assert.False(GameplayInputGate.IsBlocked);
            yield return Save(2);
            yield return Load(2);
            Assert.AreEqual(CampusYardLink.Yard,read.Record.scenePath);
            yield return Restore("read only");
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Tapped));
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Read));
            Assert.False(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            yield return Walk(Key.A,315,false);
            yield return Walk(Key.W,248,true);
            Send(Key.W);yield return new WaitForSecondsRealtime(.36f);Send();yield return null;
            Assert.That(Feet.y,Is.InRange(244.99f,247f),"closed water");
            yield return Capture("04-closed");
            // Synthetic refusal only, inside the disposable QA profile. No disk or
            // commit-uncertain simulation; the following Save(3) is a real disk write.
            var allow=app.SaveService.SaveBlockReason;
            bool refused=false;
            try
            {
                app.SaveService.SaveBlockReason=()=>{
                    string previousBlock=allow?.Invoke();
                    if(!string.IsNullOrEmpty(previousBlock))return previousBlock;
                    refused=true;return "SAVE_WRITE_FAILED";
                };
                yield return Tap();
                yield return Until(()=>refused,"ordinary checkpoint refusal");
                Assert.False(app.SaveService.CommitUncertain);
            }
            finally { app.SaveService.SaveBlockReason=allow; }
            TestContext.WriteLine("Ordinary checkpoint refusal injected. Testing movement and manual save next.");
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Placed));
            yield return new WaitForSecondsRealtime(.8f);
            yield return Walk(Key.W,214,true);
            yield return Save(3);yield return Load(3);yield return Restore("on open crossing");
            Assert.That(Feet.y,Is.InRange(201f,216f));
            yield return Capture("05-open");
            yield return Walk(Key.W,110,true);
            yield return Walk(Key.A,203,false);
            yield return Capture("06-club");
            yield return Tap();
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            yield return Save(4);yield return Load(4);yield return Restore("moved");
            yield return Walk(Key.A,90,false);
            yield return Walk(Key.S,172,true);
            yield return Capture("07-west");
            yield return Cross(false,true);
            yield return Capture("09-back");
            yield return Cross(true);
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            Assert.True(Map().sessionState.HasStoryFlag(CampusYardLink.Placed));
            yield return Load(2);
            read.Record.playerX=Root(315,214).x;read.Record.playerY=Root(315,214).y;
            yield return Restore("blocked water fallback");
            Assert.Less(Vector2.Distance(Feet,new Vector2(90,276)),.2f);
            yield return Load(4);
            read.Session.ClearStoryFlag(CampusYardLink.Read);
            yield return Restore("sent without read");
            Assert.False(Map().sessionState.HasStoryFlag(CampusYardLink.Told));
            yield return Load(4);
            read.Session.locationState.currentLocationId="location_home";
            Assert.AreEqual(string.Empty,CampusYardLink.RestorePath(read),"mismatched location must fail before changing scenes");
            yield return Load(4);
            CampusYardLink.Enabled=false;
            yield return Restore("room disabled");
            Assert.AreEqual(CampusYardLink.School,SceneManager.GetActiveScene().path);
            Assert.Less(Vector2.Distance(P.transform.position,new Vector2(-2.296875f,-4.203125f)),.05f);
            CampusYardLink.Enabled=true;
            yield return Load(1);
            Assert.AreEqual(previous,JsonUtility.ToJson(read.Record),"legacy slot did not change");
            yield return Restore("pre-yard save");
            Assert.False(Map().sessionState.storyFlags.Any(x=>x.StartsWith(CampusYardLink.Prefix)));
            yield return Cross(true);
            yield return Walk(Key.W,111,true);
            yield return Walk(Key.D,554,false);
            yield return Capture("10-exit");
            yield return Tap();
            yield return Until(()=>SceneManager.GetActiveScene().name=="StageHubMapScene"&&!SceneTransitionManager.HasActiveTransition,"yard gate to hub");
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(read.Session));
            Assert.AreEqual(1,read.Session.timeActionState.currentActionPoints);
            Assert.False(read.Session.storyFlags.Any(x=>x.StartsWith(CampusYardLink.Prefix)));
            var route=Object.FindAnyObjectByType<StageHubMapSceneController>().locationSceneRouter.EnterLocationScene("location_home");
            Assert.True(route.success && route.didLoadUnityScene,route.message);
            yield return Until(()=>SceneManager.GetActiveScene().name=="HomeLivingRoomScene" && Map()?.sessionState!=null && !SceneTransitionManager.HasActiveTransition,"through hub to living room");
            Assert.AreEqual(run,app.Lifetime.RunId);
            Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(Map().sessionState));
            yield return Load(1);yield return Restore("old exit");
            yield return Cross(true);
            yield return Cross(false);
            Assert.False(Map().sessionState.storyFlags.Any(x=>x.StartsWith(CampusYardLink.Prefix)));
            yield return Approach("school_exit");
            yield return Capture("11-original-school-exit");
            yield return Tap();
            yield return Until(()=>SceneManager.GetActiveScene().name=="StageHubMapScene"&&!SceneTransitionManager.HasActiveTransition,"school exit to hub");
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(read.Session));
            TestContext.WriteLine("COMPLETE room, return, restored, unspent gate, home, old exit.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            CampusYardLink.Enabled=true;
            if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);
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
