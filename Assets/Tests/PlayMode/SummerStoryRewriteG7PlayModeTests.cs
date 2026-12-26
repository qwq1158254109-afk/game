#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Independent narrative acceptance. Tests enter the original title and real event view;
    // venue/boundary fixtures seed the day/weather only. No production saves or story commands.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static string NarrativeG7Text(string name) => MapEventChoiceView.Instance
            .GetComponentsInChildren<Text>(true).Single(t => t.name == name).text;

        static bool NarrativeG7Panel => MapEventChoiceView.Instance != null && MapEventChoiceView.Instance.IsOpen;

        static IEnumerator NarrativeG7Pick(params string[] actions)
        {
            foreach (var action in actions)
            {
                yield return Until(() => NarrativeG7Panel, "story modal before " + action);
                var ids = ExploreQaChoices();
                int index = Array.IndexOf(ids, action);
                Assert.That(index, Is.GreaterThanOrEqualTo(0), $"{action} missing from {string.Join(",",ids)} in [{NarrativeG7Text("Body")}]");
                var button = EButton("Choice" + index);
                string caption = string.Join(" ", button.GetComponentsInChildren<Text>().Select(t=>t.text));
                TestContext.WriteLine($"D{State.summerStory.day} {State.summerStory.minuteOfDay}: {NarrativeG7Text("SpeakerName")} [{NarrativeG7Text("Body")}] => [{caption}]");
                yield return EMouseClick(button);
                Assert.IsTrue(EButton("Confirm").IsInteractable(), "visible row did not become the chosen response");
                yield return EMouseClick(EButton("Confirm"));
                yield return null;
                yield return null;
            }
        }

        static void NarrativeG7Offer(string id, string caption)
        {
            var ids = ExploreQaChoices();
            int i = Array.IndexOf(ids, id);
            Assert.That(i, Is.GreaterThanOrEqualTo(0), string.Join(",",ids));
            StringAssert.Contains(caption, string.Join(" ",EButton("Choice"+i).GetComponentsInChildren<Text>().Select(t=>t.text)));
        }

        static IEnumerator NarrativeG7Close()
        {
            if (NarrativeG7Panel) yield return G7ClosePanel();
            yield return Until(()=>!NarrativeG7Panel && !GameplayInputGate.IsBlocked && !GameApplicationRuntime.Instance.Backend.IsBusy,
                "story closed with control returned");
        }

        static IEnumerator NarrativeG7Bed()
        {
            if (SceneManager.GetActiveScene().name == Study) yield return Room("HomeLivingRoomScene");
            yield return Room("HomeBedroomScene");
            Assert.That(Map().interactionTargets.Single(t => t && t.isActiveAndEnabled &&
                t.interactionId == "activity_home_rest_early_sleep").promptText, Does.Contain("休息"));
            yield return ExploreQaE("activity_home_rest_early_sleep");
        }

        static void NarrativeG7SetBoundary(int day, int minute, string sky)
        {
            var t=State.summerStory;
            t.day=t.clockDay=day; t.minuteOfDay=minute; t.sundaySky=sky;
            SummerStory.SyncClock(State);
            TestContext.WriteLine($"Fixture only: D{day} {minute}, forecast {sky}, no outcomes or invitations injected.");
        }

        static IEnumerator NarrativeG7Street()
        {
            yield return NarrativeG7DeskInRoom();
            yield return NarrativeG7Pick("out");
            yield return Arrive(Street);
        }

        static IEnumerator NarrativeG7AtShed()
        {
            yield return ExploreQaE("summer_bike");
            yield return Until(() => State.summerStory.outdoor && State.summerStory.outdoorEntry == "park_bike" &&
                !SceneTransitionManager.HasActiveTransition && Map().displayName == "望城坡", "real bike district arrival");
            yield return Arrive(Street);
            yield return ExploreQaE("summer_shed");
        }

        static int NarrativeG7Count(string key) => SummerPossessions.Held(State).Count(x => x.Key == key);

        [UnityTest]
        public IEnumerator RewriteG7_OnlyThrowWindowPlaneDoesNotInviteOrDuplicate()
        {
            yield return NarrativeG7StartAtDesk();
            Assert.AreEqual(0, NarrativeG7Count("summer_plane"));
            yield return NarrativeG7Pick("read");
            Assert.AreEqual(1, NarrativeG7Count("summer_plane"));
            yield return NarrativeG7Pick("toss");
            StringAssert.Contains("晾衣绳", NarrativeG7Text("Body"));
            StringAssert.Contains("捡起飞机", NarrativeG7Text("Body"));
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"promiseWindow");
            var t=State.summerStory;
            Assert.IsTrue(t.gaveBackPlane);
            Assert.IsFalse(t.windowInvited || t.essayHeardDownstairs || t.wentOut);
            Assert.AreEqual(0, t.windowWaitUntil);
            Assert.AreEqual(0, NarrativeG7Count("summer_plane"));
            yield return Shot("RewriteG7-01-OnlyThrow");
            yield return NarrativeG7Pick("later");
            Assert.IsFalse(NarrativeG7Panel, "a choice that only closes may not add a generic reply");
            yield return NarrativeG7Close();
            yield return WalkTo(Desk);
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"read");
            Assert.AreEqual(1,t.day);
            Assert.AreEqual(0, NarrativeG7Count("summer_plane"));
        }

        [UnityTest]
        public IEnumerator RewriteG7_AnHeardLineIsNotAnAcceptedInvitation()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("other", "neighbor", "sayLine");
            Assert.AreEqual("隔壁女孩", NarrativeG7Text("SpeakerName"));
            StringAssert.Contains("念", NarrativeG7Text("Body"));
            yield return NarrativeG7Pick("sayOpening", "askDate", "inviteWindow");
            Assert.IsTrue(State.summerStory.essayHeardDownstairs && State.summerStory.windowInvited);
            NarrativeG7Offer("promiseWindow", "树底下");
            yield return NarrativeG7Close();
            Assert.AreEqual(0,State.summerStory.windowWaitUntil);
            Assert.IsFalse(State.summerStory.windowStayed || State.summerStory.wentOut);
            yield return WalkTo(Desk);
            yield return NarrativeG7Pick("other","neighbor");
            int minute=State.summerStory.minuteOfDay;
            yield return NarrativeG7Pick("promiseWindow");
            Assert.AreEqual(minute+15,State.summerStory.windowWaitUntil);
            Assert.IsFalse(State.summerStory.wentOut, "promising to go downstairs is not leaving yet");
            StringAssert.Contains("一刻钟",NarrativeG7Text("Body"));
            yield return Shot("RewriteG7-02-WindowPromise");
        }


        const string NarrativeBedroom = "HomeBedroomScene";
        const string NarrativeBedTarget = "activity_home_rest_early_sleep";


        static IEnumerator NarrativeG7Entry()
        {
            if (!Application.isBatchMode) Assert.Ignore("Batch-only temporary profile.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            StringAssert.Contains("PauseBatchTests",GameApplicationRuntime.Instance.SaveDirectory);
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"new game title");
            yield return Click("CampusWeekEntry");
            yield return Until(() => UnityEngine.Object.FindObjectsByType<InputField>().Any(f=>f.name=="CampusWeekPlayerName"),"summer name entry");
            UnityEngine.Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName").text="小满";
            yield return Click("CampusWeekStart");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedsideSpawn(1);
            Assert.IsFalse(OpeningCutsceneState.Pending, "The traditional spring opening must not intercept summer.");
            Assert.IsNull(State.stageState.currentStage);
            Assert.AreEqual("小满",CampusWeekIdentity.NameOf(State));
        }

        static IEnumerator NarrativeG7LeaveBedForStudy()
        {
            var p = Map().playerController;
            var from = p.transform.position;
            yield return WalkTo("room_door_DoorToLiving",
                (UnityEngine.InputSystem.Key.S, 301), (UnityEngine.InputSystem.Key.A, 79));
            Assert.That(Mathf.Abs(from.x-p.transform.position.x),Is.GreaterThan(3f),
                "A real, unobstructed movement from the bed to the room exit must happen.");
            yield return Arrive("HomeLivingRoomScene");
            yield return WalkTo("room_door_DoorToStudy",(UnityEngine.InputSystem.Key.A,384),(UnityEngine.InputSystem.Key.A,79));
            yield return Arrive(Study);
            yield return NarrativeG7DeskInRoom();
        }

        static IEnumerator NarrativeG7DeskInRoom()
        {
            Assert.AreEqual(Study,SceneManager.GetActiveScene().name);
            var player=Map().playerController;
            if (player.facingInteractor.RefreshCurrentTarget(player.transform.position)?.interactionId==Desk)
                yield return WalkTo(Desk);
            else yield return WalkTo(Desk,(UnityEngine.InputSystem.Key.A,384),(UnityEngine.InputSystem.Key.A,216),(UnityEngine.InputSystem.Key.W,238));
        }

        static IEnumerator NarrativeG7StartAtDesk()
        {
            yield return NarrativeG7Entry();
            yield return NarrativeG7LeaveBedForStudy();
        }

        static IEnumerator NarrativeG7OpenAfterBedside()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Close();
        }

        static void NarrativeG7FeetClear(FullscreenMapSceneController map)
        {
            Physics2D.SyncTransforms();
            var player=map.playerController;
            var bounds=player.bodyCollider.bounds;
            var solid=Physics2D.OverlapBoxAll(bounds.center,(Vector2)bounds.size*.94f,0f)
                .FirstOrDefault(c=>!c.isTrigger && c.gameObject.scene==map.gameObject.scene &&
                    c!=player.bodyCollider && !c.transform.IsChildOf(player.transform) &&
                    (player.body==null || c.attachedRigidbody!=player.body));
            Assert.IsNull(solid,"Bedroom placement overlaps a blocking collider: "+solid?.name);
        }

        static void NarrativeG7BedsideSpawn(int expectedDay)
        {
            Assert.AreEqual(NarrativeBedroom,SceneManager.GetActiveScene().name);
            Assert.AreEqual(expectedDay,State.summerStory.day);
            Assert.IsFalse(NarrativeG7Panel,"Birth/wake must not choose another sleep action by itself.");
            var map=Map();
            var p=map.playerController;
            var feet=p.transform.position;
            var bed=map.interactionTargets.Single(t=>t && t.isActiveAndEnabled && t.interactionId==NarrativeBedTarget);
            var door=UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>().Single(t=>
                t.gameObject.scene==map.gameObject.scene && t.Matches("spawn_from_living"));
            Assert.That(Vector2.Distance(door.transform.position,feet),Is.GreaterThan(2f),"Birth/wake cannot remain at the ordinary home entrance.");
            Vector2 towardsBed=bed.transform.position-feet;
            Assert.That(towardsBed.magnitude,Is.InRange(.65f,1.98f),"Beside the original bed, not on the mattress or at the room exit.");
            Assert.That(Vector2.Dot(p.FacingDirection,towardsBed.normalized),Is.GreaterThan(.78f),"At birth/wake face the bed.");
            Assert.AreSame(bed,p.facingInteractor.RefreshCurrentTarget(feet),"The normal E selector can reach the bed from this spot.");
            NarrativeG7FeetClear(map);
            TestContext.WriteLine($"Bedroom D{expectedDay} bedside: player {feet}, bed {bed.transform.position}, door {door.transform.position}.");
        }

        [UnityTest]
        public IEnumerator RewriteG7_ActualNewGameBeginsAtBedAndCanWalkToStudy()
        {
            yield return NarrativeG7Entry();
            Assert.AreEqual(600,State.summerStory.minuteOfDay);
            yield return Shot("BedroomG7-05-NewGameBesideBed");
            yield return NarrativeG7LeaveBedForStudy();
            Assert.AreEqual(1,State.summerStory.day);
            Assert.IsTrue(NarrativeG7Panel);
            NarrativeG7Offer("read","纸飞机");
            Assert.IsFalse(State.HasStoryFlag(Read)||State.HasStoryFlag(Passed),"Reaching the study does not count as reading.");
            yield return Shot("BedroomG7-06-FirstDeskReachable");
        }

        [UnityTest]
        public IEnumerator RewriteG7_SavedBedroomEntryPositionIsNotMigratedToBed()
        {
            yield return NarrativeG7Entry();
            yield return WalkTo("room_door_DoorToLiving",
                (UnityEngine.InputSystem.Key.S,301),(UnityEngine.InputSystem.Key.A,79));
            yield return Arrive("HomeLivingRoomScene");
            yield return WalkTo("room_door_DoorToBedroom");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedroomEntrance(1);
            var position=Map().playerController.transform.position;
            var run=State.runId;
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>!app.SaveService.IsBusy,"ready to create test-only named save");
            var vacant=app.SaveService.GetSlotSummaries().First(s=>s.IsEmpty && s.IsValid && !s.SlotId.IsAutomatic);
            SaveOperationResult saved=null;
            yield return app.SaveService.SaveAsync(vacant.SlotId,r=>saved=r);
            Assert.IsTrue(saved?.Success==true,saved?.ErrorCode);
            yield return ReleaseIsolatedStorySession();
            yield return Click("DeskTitleContinue");
            yield return Arrive(NarrativeBedroom);
            Assert.AreEqual(run,State.runId);
            NarrativeG7BedroomEntrance(1);
            Assert.That(Vector2.Distance(position,Map().playerController.transform.position),Is.LessThan(.02f));
        }


        static void NarrativeG7BedroomEntrance(int expectedDay)
        {
            Assert.AreEqual(NarrativeBedroom, SceneManager.GetActiveScene().name);
            Assert.AreEqual(expectedDay, State.summerStory.day);
            Assert.IsFalse(NarrativeG7Panel, "The bedroom entrance must not open the bedside panel by itself");
            var map = Map();
            var player = map.playerController;
            var feet = player.transform.position;
            var door = UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>().Single(s =>
                s.gameObject.scene == map.gameObject.scene && s.Matches("spawn_from_living"));
            Assert.That(Vector2.Distance(door.transform.position, feet), Is.LessThan(.10f),
                "The original inside doorway is the only intended entry/wake point.");
            Physics2D.SyncTransforms();
            var bounds = player.bodyCollider.bounds;
            var solid = Physics2D.OverlapBoxAll(bounds.center, (Vector2)bounds.size * .94f, 0f)
                .FirstOrDefault(c => c != player.bodyCollider && !c.isTrigger && c.gameObject.scene == map.gameObject.scene
                    && !c.transform.IsChildOf(player.transform) &&
                    (player.body == null || c.attachedRigidbody != player.body));
            Assert.IsNull(solid, "Bedroom doorway overlaps a blocking collider: " + solid?.name);
            var bed = map.interactionTargets.Single(t => t && t.isActiveAndEnabled && t.interactionId == NarrativeBedTarget);
            Assert.IsFalse(bed.CanSelect(feet, Vector2.zero), "Bedroom entry must still be out of bed range.");
            TestContext.WriteLine($"Bedroom D{expectedDay}: player feet {feet}; scene doorway {door.transform.position}; bed {bed.transform.position}.");
        }

        [UnityTest]
        public IEnumerator RewriteG7_SleepShortcutOnlyTakesToRoomThenNapNeedsActualBedside()
        {
            yield return NarrativeG7StartAtDesk();
            int minute = State.summerStory.minuteOfDay;
            int energy = State.playerState.energy = 7;
            yield return NarrativeG7Pick("other", "readBook");
            NarrativeG7Offer("next", "去卧室打个盹");
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "nap");
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "advance");
            Assert.AreEqual(7, State.playerState.energy, "A failed try at reading did not nap or pay the cost.");
            yield return NarrativeG7Pick("next");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedroomEntrance(1);
            Assert.AreEqual(energy, State.playerState.energy);
            Assert.AreEqual(minute, State.summerStory.minuteOfDay);
            yield return WalkTo(NarrativeBedTarget, (UnityEngine.InputSystem.Key.D, 176));
            NarrativeG7Offer("advance", "睡觉");
            yield return NarrativeG7Pick("quickRest");
            NarrativeG7Offer("nap", "打个盹");
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "advance");
            int beforeNap = State.summerStory.minuteOfDay;
            yield return NarrativeG7Pick("nap");
            Assert.AreEqual(1, State.summerStory.day);
            Assert.AreEqual(1, State.summerStory.restedDay);
            Assert.AreEqual(beforeNap + 45, State.summerStory.minuteOfDay);
            Assert.AreEqual(energy + 18, State.playerState.energy);
            Assert.AreEqual(NarrativeBedroom, SceneManager.GetActiveScene().name);
            yield return Shot("BedroomG7-03-DaytimeBedsideNap");
        }

        [UnityTest]
        public IEnumerator RewriteG7_StreetToBedroomDoesNotSleepAndFinalEssayStaysInStudy()
        {
            yield return NarrativeG7OpenAfterBedside();
            yield return NarrativeG7Street();
            yield return WalkTo("summer_home",(UnityEngine.InputSystem.Key.S,477));
            Assert.That(NarrativeG7Text("SpeakerName"), Is.EqualTo("回家的路"));
            NarrativeG7Offer("next", "回家去卧室");
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "advance");
            int minute = State.summerStory.minuteOfDay, energy = State.playerState.energy;
            yield return NarrativeG7Pick("next");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedroomEntrance(1);
            Assert.AreEqual(minute, State.summerStory.minuteOfDay);
            Assert.AreEqual(energy, State.playerState.energy);
            NarrativeG7SetBoundary(7,905,"clear");
            yield return WalkTo(NarrativeBedTarget, (UnityEngine.InputSystem.Key.D, 176));
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "advance");
            CollectionAssert.DoesNotContain(ExploreQaChoices(), "endEssay");
            NarrativeG7Offer("goHome","书房");
            yield return NarrativeG7Pick("goHome");
            yield return Arrive(Study);
            Assert.AreEqual(7,State.summerStory.day);
            yield return WalkTo(Desk);
            NarrativeG7Offer("endEssay","作文本");
            yield return NarrativeG7Pick("endEssay","endEmpty");
            Assert.AreEqual(7,State.summerStory.day);
            NarrativeG7Offer("endConfirm","结束第一幕");
        }

        static IEnumerator NarrativeG7Sunday(int minute, string forecast, bool invited)
        {
            yield return NarrativeG7OpenAfterBedside();
            NarrativeG7SetBoundary(4,660,forecast);
            if (invited)
            {
                yield return WalkTo(Desk);
                yield return NarrativeG7Pick("rainInvite","rainJoin");
                yield return NarrativeG7Close();
                Assert.IsTrue(State.summerStory.invited && State.summerStory.joinedPlan);
            }
            yield return NarrativeG7Bed();
            yield return NarrativeG7Pick("advance");
            yield return Arrive(NarrativeBedroom);
            Assert.AreEqual(5,State.summerStory.day);
            yield return Room("HomeLivingRoomScene");
            yield return Room(Study);
            NarrativeG7SetBoundary(5,minute,forecast);
            yield return NarrativeG7Street();
            yield return ExploreQaE("summer_shelter");
            yield return Until(() => State.summerStory.outdoor && State.summerStory.outdoorEntry=="park_picnic" &&
                !SceneTransitionManager.HasActiveTransition, "walk into real picnic district");
            yield return Arrive(Street);
            yield return WalkTo("summer_picnic",(UnityEngine.InputSystem.Key.D,614),(UnityEngine.InputSystem.Key.W,396));
        }
        [UnityTest]
        public IEnumerator RewriteG7_ReadCalendarStaysAndRealBedSkipsExplicitly()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("other");
            NarrativeG7Offer("next","去卧室");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"advance");
            int minute=State.summerStory.minuteOfDay;
            int energy=State.playerState.energy;
            yield return NarrativeG7Pick("next");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedroomEntrance(1);
            Assert.AreEqual(minute,State.summerStory.minuteOfDay);
            Assert.AreEqual(energy,State.playerState.energy);
            yield return Shot("BedroomG7-01-DoorwayNoModal");
            yield return WalkTo(NarrativeBedTarget,(UnityEngine.InputSystem.Key.D,176));
            minute=State.summerStory.minuteOfDay;
            Vector3 foot=Map().playerController.transform.position;
            NarrativeG7Offer("advance","睡觉（进入第二天）");
            yield return Shot("BedroomG7-02-ActualBed");
            yield return NarrativeG7Pick("calendar");
            Assert.AreEqual("日历",NarrativeG7Text("SpeakerName"));
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"advance");
            yield return NarrativeG7Pick("quietExit");
            yield return NarrativeG7Close();
            Assert.AreEqual(1,State.summerStory.day);
            Assert.AreEqual(minute,State.summerStory.minuteOfDay);
            Assert.AreEqual(energy,State.playerState.energy);
            Assert.That(Vector3.Distance(foot,Map().playerController.transform.position),Is.LessThan(.02f));
            yield return WalkTo(NarrativeBedTarget); yield return NarrativeG7Pick("later");
            yield return NarrativeG7Close();
            Assert.AreEqual(1,State.summerStory.day);
            Assert.AreEqual(minute,State.summerStory.minuteOfDay);
            Assert.AreEqual(energy,State.playerState.energy);
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            string runId=State.runId;
            SaveSlotSummary Auto()=>app.SaveService.GetSlotSummaries().OfType<SaveSlotSummary>().Single(s=>s.SlotId.IsAutomatic);
            var previously=Auto();
            bool automaticOwned=previously.IsEmpty || (previously.IsValid && previously.RunId==runId);
            yield return WalkTo(NarrativeBedTarget); yield return NarrativeG7Pick("advance");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedsideSpawn(2);
            Assert.AreEqual(540,State.summerStory.minuteOfDay);
            Assert.AreEqual(State.playerState.maxEnergy,State.playerState.energy);
            yield return Shot("BedroomG7-04-WakeInOriginalRoom");
            if (automaticOwned)
            {
                yield return Until(() => !app.SaveService.IsBusy && Auto().IsValid &&
                    Auto().RunId == runId && Auto().Day == 2, "same-run bedroom automatic checkpoint finished writing");
                Assert.AreEqual(GameApplicationRuntime.BedroomPath,Auto().ScenePath,"actual on-disk checkpoint scene");
                TestContext.WriteLine("Verified clean-profile automatic Day 2 bedroom save on disk; titles must load this exact run.");
            }
            else
            {
                // The old-spring compatibility test deliberately occupies slot 0 in a shared
                // test batch. It must remain protected; save this run in a vacant named slot.
                yield return Until(() => !app.SaveService.IsBusy, "no write to the other-run automatic slot");
                Assert.AreEqual(previously.Revision,Auto().Revision);
                var vacant=app.SaveService.GetSlotSummaries().First(s=>s.IsEmpty && s.IsValid && !s.SlotId.IsAutomatic);
                SaveOperationResult save=null;
                yield return app.SaveService.SaveAsync(vacant.SlotId,r=>save=r);
                Assert.IsTrue(save?.Success==true,save?.ErrorCode);
                TestContext.WriteLine("Verified occupied automatic slot remains protected; continued this bedroom run from an explicit named save.");
            }
            var closest=app.TitleLatest(true,out _);
            Assert.AreEqual(runId,closest?.RunId,"Never ask Continue to pick a different fixture's prior run.");
            Assert.AreEqual(2,closest.Day);
            Assert.AreEqual(GameApplicationRuntime.BedroomPath,closest.ScenePath);
            yield return ReleaseIsolatedStorySession();
            yield return Click("DeskTitleContinue");
            yield return Arrive(NarrativeBedroom);
            Assert.AreEqual(runId,State.runId);
            NarrativeG7BedsideSpawn(2);
            yield return WalkTo(NarrativeBedTarget);
            NarrativeG7Offer("advance","几天后继续");
            yield return NarrativeG7Pick("advance");
            yield return Arrive(NarrativeBedroom);
            NarrativeG7BedsideSpawn(3);
        }

        [UnityTest]
        public IEnumerator RewriteG7_LetShopkeeperPassAndVoidOneShot()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("out"); yield return Arrive(Street);
            int money=State.playerState.money;
            yield return ExploreQaE("summer_shop");
            NarrativeG7Offer("elderRoom","让开");
            yield return NarrativeG7Pick("elderRoom");
            StringAssert.Contains("箱",NarrativeG7Text("Body"));
            Assert.IsTrue(State.summerStory.shopMadeRoom);
            Assert.IsFalse(State.summerStory.heardDetour, "making room does not take the conversation branch that hears the route");
            Assert.AreEqual(money,State.playerState.money);
            yield return NarrativeG7Close();
            yield return ExploreQaE("summer_ball");
            yield return NarrativeG7Pick("game","shot");
            NarrativeG7Offer("ruleOut","这球先不算");
            yield return NarrativeG7Pick("ruleOut");
            StringAssert.Contains("第二道线",NarrativeG7Text("Body"));
            Assert.IsTrue(State.summerStory.ruledBallOut && State.summerStory.settledLine);
            yield return NarrativeG7Pick("later");
            yield return NarrativeG7Close();
            yield return ExploreQaE("summer_ball");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"ruleOut");
        }

        [UnityTest]
        public IEnumerator RewriteG7_WipingOilAndWatchingDoNotClaimRepairLearning()
        {
            yield return NarrativeG7OpenAfterBedside(); NarrativeG7SetBoundary(4, 620, "clear");
            yield return NarrativeG7Street();
            yield return NarrativeG7AtShed();
            yield return NarrativeG7Pick("adjustWheel");
            NarrativeG7Offer("wipeOil","去洗一下");
            yield return NarrativeG7Pick("wipeOil");
            Assert.AreEqual("爸爸",NarrativeG7Text("SpeakerName"));
            StringAssert.Contains("抹布",NarrativeG7Text("Body"));
            Assert.IsFalse(State.summerStory.wheelFixed || State.summerStory.fixedWheelTogether || SummerChallenge.Knows(State,"split"));
            yield return Shot("RewriteG7-04-OilyHands");
            yield return NarrativeG7Close();
            yield return ExploreQaE("summer_shed");
            CollectionAssert.Contains(ExploreQaChoices(),"check","repair work not silently finished");
            yield return NarrativeG7Pick("watchRepair");
            Assert.IsTrue(State.summerStory.wheelFixed && State.summerStory.watchedWheelRepair);
            Assert.IsFalse(State.summerStory.fixedWheelTogether || State.summerStory.heardWheelRepair || SummerChallenge.Knows(State,"split"));
        }

        static IEnumerator NarrativeG7MorningRide()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("other","family","famDad","famEarly");
            Assert.IsTrue(State.summerStory.earlyRide);
            yield return NarrativeG7Close();
            yield return NarrativeG7Bed(); yield return NarrativeG7Pick("advance");
            yield return Arrive(NarrativeBedroom); Assert.AreEqual(2,State.summerStory.day);
        }
        [UnityTest]
        public IEnumerator RewriteG7_DadHearsBriefLookAndActualLongWaitDifferently()
        {
            yield return NarrativeG7MorningRide();
            yield return NarrativeG7Street(); yield return NarrativeG7AtShed();
            Assert.IsTrue(State.summerStory.visitedMorningShed);
            Assert.IsFalse(State.summerStory.waitedForDad);
            yield return NarrativeG7Pick("goHome"); yield return Arrive(Study);
            yield return WalkTo(Desk); yield return NarrativeG7Pick("other","family","famDad");
            StringAssert.Contains("看见车锁着",NarrativeG7Text("Body"));
            StringAssert.DoesNotContain("对不起",NarrativeG7Text("Body"));
            yield return NarrativeG7Close(); yield return ReleaseIsolatedStorySession();
            yield return NarrativeG7MorningRide();
            yield return NarrativeG7Street(); yield return NarrativeG7AtShed();
            yield return NarrativeG7Pick("waitDad");
            Assert.IsTrue(State.summerStory.waitedForDad);
            Assert.That(State.summerStory.minuteOfDay,Is.GreaterThanOrEqualTo(720));
            yield return NarrativeG7Close(); yield return ExploreQaE("summer_lane");
            yield return Until(()=>!State.summerStory.outdoor && !SceneTransitionManager.HasActiveTransition, "leave bike district");
            yield return Arrive(Street);
            yield return ExploreQaE("summer_home"); yield return NarrativeG7Pick("goHome"); yield return Arrive(Study);
            yield return WalkTo(Desk); yield return NarrativeG7Pick("other","family","famDad");
            StringAssert.Contains("对不起",NarrativeG7Text("Body"));
            yield return Shot("RewriteG7-05-DadActualWait");
            yield return NarrativeG7Pick("famDecline"); yield return NarrativeG7Close();
            Assert.IsFalse(State.summerStory.ridePromise);
            yield return WalkTo(Desk); yield return NarrativeG7Pick("other","family");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"famDad","a refusal should not automatically reopen a new deal");
        }

        [UnityTest]
        public IEnumerator RewriteG7_ClearNoInviteWaitsThenJoinsWithoutFalseMemory()
        {
            yield return NarrativeG7Sunday(670,"clear",false);
            yield return NarrativeG7Pick("askPicnic");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"sit");
            NarrativeG7Offer("waitNoon","12:00");
            yield return NarrativeG7Pick("waitNoon");
            Assert.GreaterOrEqual(State.summerStory.minuteOfDay,720);
            Assert.IsFalse(State.summerStory.attendedMeal || State.summerStory.invited || State.summerStory.joinedPlan);
            yield return NarrativeG7Pick("askPicnic","sit");
            Assert.IsTrue(State.summerStory.attendedMeal);
            Assert.IsTrue(State.summerStory.sandwichesMade, "the host made food; that is a world fact");
            Assert.IsFalse(State.summerStory.invited || State.summerStory.joinedPlan || State.summerStory.prepared ||
                State.summerStory.bagged || State.summerStory.showedStar || State.summerStory.teamReady ||
                State.summerStory.delivered || State.summerStory.inPhoto, "the child must not inherit preparation or a prior promise");
        }

        [UnityTest]
        public IEnumerator RewriteG7_StormNoInviteGoesInsideOnlyAfterAskingHost()
        {
            yield return NarrativeG7Sunday(725,"storm",false);
            StringAssert.Contains("没摆桌",NarrativeG7Text("Body"));
            yield return NarrativeG7Pick("askPicnic");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"sit");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"indoor");
            CollectionAssert.Contains(ExploreQaChoices(),"postpone");
            yield return NarrativeG7Pick("askHost");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"sit");
            Assert.IsFalse(State.summerStory.attendedMeal);
            yield return NarrativeG7Pick("enterStorm");
            Assert.IsFalse(State.summerStory.attendedMeal, "entering the house is not attending a meal");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"indoorHand","empty hands cannot present a cloth delivery");
            yield return NarrativeG7Pick("indoor");
            Assert.IsTrue(State.summerStory.indoorMeal && State.summerStory.attendedMeal);
            Assert.IsFalse(State.summerStory.invited || State.summerStory.joinedPlan || State.summerStory.delivered ||
                State.summerStory.photoTaken || State.summerStory.sandwichesMade);
            yield return Shot("RewriteG7-06-StormNoOutdoorSeat");
        }

        [UnityTest]
        public IEnumerator RewriteG7_StormDeliverClothInsideAndLeaveBeforeSitting()
        {
            yield return NarrativeG7OpenAfterBedside(); NarrativeG7SetBoundary(4,660,"storm");
            yield return WalkTo(Desk); yield return NarrativeG7Pick("rainInvite","rainCloth");
            Assert.IsTrue(State.summerStory.bringCloth);
            yield return NarrativeG7Close(); yield return NarrativeG7Bed(); yield return NarrativeG7Pick("advance");
            yield return Arrive(NarrativeBedroom); yield return Room("HomeLivingRoomScene"); yield return Room(Study);
            Assert.AreEqual(5,State.summerStory.day);
            yield return NarrativeG7DeskInRoom(); yield return NarrativeG7Pick("rainTakeCloth");
            Assert.IsTrue(State.summerStory.carriedPicnicCloth);
            yield return NarrativeG7Pick("out"); yield return Arrive(Street);
            yield return ExploreQaE("summer_shelter");
            yield return Until(()=>State.summerStory.outdoor && State.summerStory.outdoorEntry=="park_picnic" &&
                !SceneTransitionManager.HasActiveTransition,"walk into real picnic district");
            yield return Arrive(Street);
            yield return WalkTo("summer_picnic",(UnityEngine.InputSystem.Key.D,614),(UnityEngine.InputSystem.Key.W,396));
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"hand","do not deliver on the outdoor bench in forecast storm");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"indoorHand");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"sit","forecast storm routes directly to the host, not a seat");
            yield return NarrativeG7Pick("askHost","enterStorm");
            Assert.IsFalse(State.summerStory.attendedMeal || State.summerStory.delivered);
            yield return NarrativeG7Pick("indoorHand");
            Assert.IsTrue(State.summerStory.delivered);
            Assert.IsFalse(State.summerStory.carriedPicnicCloth || State.summerStory.attendedMeal || State.summerStory.inPhoto);
            yield return Shot("RewriteG7-09-StormOnlyCloth");
            yield return NarrativeG7Pick("leaveStorm");
            yield return NarrativeG7Close();
            Assert.IsTrue(State.summerStory.delivered);
            Assert.IsFalse(State.summerStory.attendedMeal || State.summerStory.leftEarly || State.summerStory.sandwichesMade ||
                State.summerStory.photoTaken || State.summerStory.inPhoto);
        }

        [UnityTest]
        public IEnumerator RewriteG7_ActuallyLeavingWetMealAtNoonDoesNotExcuseNightReturn()
        {
            // This preserves the old ExploreG7 assertion, with a valid lunch start after the new noon gate.
            yield return NarrativeG7Sunday(720,"shower",true);
            yield return NarrativeG7Pick("seat","sit");
            var t=State.summerStory;
            Assert.AreEqual("picnic",t.rain);
            Assert.IsFalse(t.attendedMeal || t.leftEarly);
            yield return NarrativeG7Close();
            yield return ExploreQaE("summer_lane"); yield return NarrativeG7Pick("leaveBench");
            yield return Until(()=>!t.outdoor && !SceneTransitionManager.HasActiveTransition,"left wet meal physically");
            yield return Arrive(Street);
            Assert.IsTrue(t.leftEarly); Assert.IsFalse(t.attendedMeal);
            yield return ExploreQaBack(21*60+30);
            Assert.IsTrue(t.lateHome); Assert.IsFalse(t.shelteredLate); Assert.AreEqual(1,t.lateReturns);
        }

        static IEnumerator NarrativeG7LetterDay()
        {
            yield return NarrativeG7OpenAfterBedside(); NarrativeG7SetBoundary(6,850,"clear");
            yield return WalkTo(Desk);
            yield return NarrativeG7Pick("endLetter","endMaybe","endKnock");
            Assert.AreEqual("mine",State.summerStory.letterWhere);
            Assert.AreEqual(1,NarrativeG7Count("summer_letter"));
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"endGive","opening the study window cannot deliver the letter");
            CollectionAssert.DoesNotContain(ExploreQaChoices(),"endAsk","the girl has not made the ten-year offer from the yard");
            Assert.IsFalse(State.summerStory.knewReunionDate || State.summerStory.carrierAccepted);
            yield return NarrativeG7Pick("out"); yield return Arrive(Street);
            yield return WalkTo("summer_home",(UnityEngine.InputSystem.Key.S,477));
            Assert.AreEqual("location_park",State.locationState.currentLocationId);
            Assert.AreEqual("院门外",NarrativeG7Text("SpeakerName"));
            yield return NarrativeG7Pick("endGreet");
            CollectionAssert.Contains(ExploreQaChoices(),"endGive");
            CollectionAssert.Contains(ExploreQaChoices(),"endAsk");
        }

        [UnityTest]
        public IEnumerator RewriteG7_StillHoldingLetterCanPromiseAndOnlyEntrustingCanDecline()
        {
            yield return NarrativeG7LetterDay();
            yield return NarrativeG7Pick("endAsk");
            StringAssert.DoesNotContain("收下信",NarrativeG7Text("Body"));
            NarrativeG7Offer("endYes","先到");
            yield return NarrativeG7Pick("endYes");
            Assert.AreEqual("yes",State.summerStory.answer);
            Assert.AreEqual("mine",State.summerStory.letterWhere);
            Assert.IsFalse(State.summerStory.carrierAccepted || State.summerStory.visitedGate || State.summerStory.knowsStone);
            yield return NarrativeG7Close(); yield return ReleaseIsolatedStorySession();
            yield return NarrativeG7LetterDay();
            yield return NarrativeG7Pick("endGive","endClarify","endNo");
            Assert.AreEqual("no",State.summerStory.answer);
            Assert.AreEqual("neighbor",State.summerStory.letterWhere);
            StringAssert.Contains("信照带",NarrativeG7Text("Body"));
            Assert.AreEqual(0,NarrativeG7Count("summer_letter"));
            Assert.IsFalse(State.summerStory.witnessedBurial || State.summerStory.knowsStone || State.summerStory.learnedDelivery);
            yield return Shot("RewriteG7-07-EntrustWithoutPromise");
        }

        static Text NarrativeG7ArrivalToast()
        {
            var toast = GameToastView.Instance;
            if (toast == null) return null;
            return toast.GetComponentsInChildren<Text>(true)
                .FirstOrDefault(t=>t.name=="Text" && t.text.Contains("飞机飞你家"));
        }
        [UnityTest]
        public IEnumerator RewriteG7_ArrivalToastDoesNotCoverEventOrCarryToNewSave()
        {
            yield return NarrativeG7StartAtDesk();
            var previousRun=GameApplicationRuntime.CurrentRuntimeSessionId;
            yield return NarrativeG7Pick("out"); yield return Arrive(Street);
            yield return Until(()=>NarrativeG7ArrivalToast() != null && NarrativeG7ArrivalToast().gameObject.activeInHierarchy,"previous run's actual street greeting");
            var oldRow=NarrativeG7ArrivalToast();
            yield return WalkTo("summer_home",(UnityEngine.InputSystem.Key.S,477));
            Assert.IsTrue(NarrativeG7Panel);
            Assert.IsFalse(oldRow != null && oldRow.gameObject.activeInHierarchy, "a story arrival toast must not cover an open event");
            yield return NarrativeG7Close();
            yield return ReleaseIsolatedStorySession();
            Assert.IsFalse(oldRow != null && oldRow.gameObject.activeInHierarchy,"title cannot keep a previous run's arrival toast");
            yield return NarrativeG7StartAtDesk();
            Assert.AreNotEqual(previousRun,GameApplicationRuntime.CurrentRuntimeSessionId);
            Assert.IsNull(NarrativeG7ArrivalToast(),"old row should have been removed, not hidden for a later leak");
            yield return NarrativeG7Pick("read","toss");
            yield return Shot("RewriteG7-10-FreshWindowNoOldToast");
        }

        [UnityTest]
        public IEnumerator RewriteG7_EvenBlankEssayOnlyFinishesAfterExplicitConfirmation()
        {
            yield return NarrativeG7OpenAfterBedside(); NarrativeG7SetBoundary(7,905,"clear");
            yield return WalkTo(Desk); yield return NarrativeG7Pick("endEssay","endEmpty");
            Assert.AreEqual(7,State.summerStory.day);
            NarrativeG7Offer("endConfirm","结束第一幕");
            yield return NarrativeG7Close();
            Assert.AreEqual(7,State.summerStory.day);
            yield return WalkTo(Desk);
            yield return NarrativeG7Pick("endEssay","endConfirm");
            Assert.AreEqual(8,State.summerStory.day); Assert.IsEmpty(State.summerStory.essay);
            Assert.AreEqual("妈妈",NarrativeG7Text("SpeakerName"));
            StringAssert.Contains("鞋",NarrativeG7Text("Body"));
            StringAssert.DoesNotContain("我把",NarrativeG7Text("Body"));
            StringAssert.DoesNotContain("第一幕完",NarrativeG7Text("Body"));
            yield return Shot("RewriteG7-08a-MotherOnly");
            yield return NarrativeG7Pick("endCurtain");
            Assert.AreEqual(CampusWeekIdentity.NameOf(State),NarrativeG7Text("SpeakerName"));
            StringAssert.Contains("知道啦",NarrativeG7Text("Body"));
            StringAssert.Contains("第一幕完",NarrativeG7Text("Body"));
            yield return Shot("RewriteG7-08b-ChildCurtain");
        }
    }
}
#endif