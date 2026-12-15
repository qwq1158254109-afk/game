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
    // The only test-only object is an inactive environment mount. No door, room, invented
    // player, session injection, production save, or fake camera is used to enter the school.
    public sealed class CampusYardRigPlayModeTests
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
        Transform mount;
        IDisposable view;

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
            Assert.True(Map().interactionTargets.All(t=>t==null || !t.TryGetComponent<RoomDoor>(out _) ||
                (t.interactionId=="school_to_yard" && CampusYardLink.CanVisit(s))),"only an available school detour");
        }

        [UnityTest]
        public IEnumerator WednesdayRoomCanBorrowWithoutHijackingTheSchool()
        {
            if(!Application.isBatchMode)Assert.Ignore("Batch-only saves.");
            yield return ReachWednesday();
            var map=Map();var person=map.playerController;var camera=map.cameraController.targetCamera;
            Assert.AreSame(PlayerManager.Instance.CurrentPlayer,person);
            Assert.AreEqual(1,Count<RpgPlayerController>());
            Assert.AreEqual(1,Count<AudioListener>());
            var s=map.sessionState;var session=app.Lifetime.RuntimeSessionId;
            var cachedBounds=(person.useMovementBounds,person.movementMin,person.movementMax);
            var startPose=person.transform.position;var size=person.transform.lossyScale;
            var camLink=map.cameraController.followTarget;
            var camSize=camera.orthographicSize;var camFrame=camera.pixelRect;
            var originalAnimation=person.animator.runtimeAnimatorController;
            float shoe=(person.spriteRenderer.sprite.pivot.y-1)*size.y/person.spriteRenderer.sprite.pixelsPerUnit;
            original=InputSystem.settings;
            batch=Object.Instantiate(original);batch.hideFlags=HideFlags.HideAndDontSave;
            batch.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            batch.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            batch.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings=batch;keys=InputSystem.AddDevice<Keyboard>("CourtBindingKeyboard");
            if(!keys.enabled)InputSystem.EnableDevice(keys);keys.MakeCurrent();
            // The environment belongs to Assembly-CSharp. This assembly cannot legally
            // depend on it; reflection here keeps the runtime dependency one-way.
            var worldType=Type.GetType("AfterRain.CourtWorld, Assembly-CSharp",true);
            var stateType=Type.GetType("AfterRain.RainState, Assembly-CSharp",true);
            var state=Activator.CreateInstance(stateType);
            var bind=worldType.GetMethod("BindSchool");var draw=worldType.GetMethod("Draw");
            var feet=stateType.GetField("Feet");var face=stateType.GetField("Face");
            var expected=new Vector2(90,276);
            Vector2 Root(Vector2 p)=>(Vector2)worldType.GetMethod("RootForFeet").Invoke(view,new object[]{p});
            Vector2 Foot(Vector2 p)=>(Vector2)worldType.GetMethod("FeetForRoot").Invoke(view,new object[]{p});
            mount=new GameObject("YardBindingOnly").transform;
            mount.gameObject.SetActive(false);
            mount.position=startPose-new Vector3(expected.x/16,(360-expected.y)/16+shoe,0);
            var signature=Counts();
            int sprites=Count<SpriteRenderer>();
            var beforeOrder=person.spriteRenderer.sortingOrder;
            TestContext.WriteLine("School: "+signature+"; start="+startPose+"; shoe="+shoe+"; zoom="+camSize);
            for(int cycle=1;cycle<=2;cycle++)
            {
                view=(IDisposable)bind.Invoke(null,new object[]{mount,person,camera});
                draw.Invoke(view,new object[]{state,false});
                Assert.AreEqual(signature,Counts(),"borrowed representation may not spawn controllers or cameras");
                Assert.AreEqual(1,mount.childCount);
                Assert.IsEmpty(mount.GetComponentsInChildren<MonoBehaviour>(true),"no input, gameplay or listener component");
                Assert.AreEqual(beforeOrder,person.spriteRenderer.sortingOrder);
                Assert.AreEqual(startPose,person.transform.position);
                Assert.AreEqual(size,person.transform.lossyScale);
                Assert.Less(Vector2.Distance((Vector2)feet.GetValue(state),expected),.001f);
                Assert.Less(Vector2.Distance(Root(expected),startPose),.0001f);
                foreach(var probe in new[]{new Vector2(90,308),new Vector2(554,100),new Vector2(314,216),new Vector2(426.125f,284.75f)})
                    Assert.Less(Vector2.Distance(Foot(Root(probe)),probe),.001f,"translated sole/root conversion");
                var layers=mount.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.Greater(layers.Length,20);
                var heel=layers.Single(a=>a.name=="脚印");
                Assert.Less(Vector3.Distance(heel.transform.position,startPose-Vector3.up*shoe),.001f);
                Assert.Less(layers.Single(a=>a.name=="场地 · 放学后").sortingOrder,beforeOrder);
                Assert.Greater(layers.Single(a=>a.name=="前景 · 垂枝").sortingOrder,beforeOrder);
                if(cycle==2)
                {
                    InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));
                    yield return Until(()=>person.transform.position.y>startPose.y+.09f,"real keyboard moves school player");
                    var now=person.transform.position;var animator=person.animator.GetFloat("MoveY");
                    draw.Invoke(view,new object[]{state,true});
                    Assert.AreEqual(now,person.transform.position,"not teleported by the environment");
                    Assert.AreEqual(animator,person.animator.GetFloat("MoveY"),"not driven by trial animator");
                    Assert.True((bool)stateType.GetField("Moving").GetValue(state));
                    Assert.AreEqual(Vector2.down,(Vector2)face.GetValue(state),"up in world means smaller map y");
                    var newFoot=(Vector2)feet.GetValue(state);
                    Assert.Less(newFoot.y,expected.y);
                    Assert.Less(Vector2.Distance(Root(newFoot),now),.001f);
                    InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
                }
                view.Dispose();view.Dispose();view=null;
                yield return null;yield return null;
                Assert.AreEqual(0,mount.childCount,"no environment nodes left");
                Assert.AreEqual(sprites,Count<SpriteRenderer>());
                Assert.AreEqual(signature,Counts());
                Assert.AreSame(person,PlayerManager.Instance.CurrentPlayer);
                Assert.AreSame(camera,map.cameraController.targetCamera);
                Assert.AreEqual(camFrame,camera.pixelRect);
                Assert.AreEqual(camSize,camera.orthographicSize);
                Assert.AreSame(camLink,map.cameraController.followTarget);
                Assert.AreEqual(cachedBounds,(person.useMovementBounds,person.movementMin,person.movementMax));
                Assert.AreSame(originalAnimation,person.animator.runtimeAnimatorController);
                Assert.AreSame(s,Map().sessionState);
                Assert.AreEqual(5,CampusWeekV2.FreeLeft(s));
                Assert.AreEqual(1,s.timeActionState.currentActionPoints);
                Assert.AreEqual(session,app.Lifetime.RuntimeSessionId);
                TestContext.WriteLine("Mount/dispose "+cycle+" "+Counts()+"; slots="+CampusWeekV2.FreeLeft(s));
            }
            Object.Destroy(mount.gameObject);
            // Follow the original exit interaction, not a room-loading test hook.
            yield return Interact("school_exit");
            yield return Until(()=>SceneManager.GetActiveScene().name=="StageHubMapScene" &&
                Object.FindAnyObjectByType<StageHubMapSceneController>()?.locationSceneRouter!=null,"original school exit");
            Assert.AreEqual(session,app.Lifetime.RuntimeSessionId);
            Assert.AreEqual(5,CampusWeekV2.FreeLeft(s));
            Assert.AreEqual(1,s.timeActionState.currentActionPoints);
            Assert.False(s.HasStoryFlag(CampusWeekPractice.Done));
            TestContext.WriteLine("Original exit reached StageHubMapScene, same run; slots=5; practice unspent.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            view?.Dispose();view=null;
            if(mount!=null)Object.Destroy(mount.gameObject);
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
