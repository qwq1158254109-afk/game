using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Opt-in visual evidence for the actual game route. It never captures real save slots.
    public sealed class CampusWeekPresentationCapturePlayModeTests
    {
        [UnityTest]
        public IEnumerator CaptureTitleToFirstWorksheet()
        {
            string requested=Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE");
            if(string.IsNullOrWhiteSpace(requested) || !Application.isBatchMode
                || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("Requires explicit capture output, isolated batch saves and a real graphics device.");

            string logs=Path.GetFullPath("Logs");
            string output=Path.GetFullPath(requested);
            StringAssert.StartsWith(logs+Path.DirectorySeparatorChar, output);
            Assert.That(Path.GetFileName(output),Does.StartWith("CampusUiVisual-"));
            Directory.CreateDirectory(output);

            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath,LoadSceneMode.Single);
            var app=GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests",app.SaveDirectory);
            yield return Until(()=>Object.FindAnyObjectByType<MainMenuController>()?.IsReady==true,"main menu");
            yield return Capture(output,"01-menu");
            yield return Click("CampusWeekEntry");
            yield return Capture(output,"02-name");
            Object.FindObjectsByType<InputField>().Single(f=>f.name=="CampusWeekPlayerName").text="林知夏";
            yield return Click("CampusWeekStart");
            yield return Until(()=>SceneManager.GetActiveScene().name=="HomeBedroomScene"&&Map()?.sessionState!=null,"childhood");
            var state=Map().sessionState;
            Assert.That(app.UsesCampusSlots,Is.True);
            yield return ReadStory();
            yield return Room("HomeLivingRoomScene");
            yield return Interact("activity_home_family_dinner");
            yield return Until(()=>Object.FindObjectsByType<DialogueView>().Any(v=>v.panelRoot!=null&&v.panelRoot.activeInHierarchy)
                || MapEventChoiceView.Instance?.IsOpen==true,"the blocks table opens real dialogue");
            yield return Capture(output,"03-blocks-conversation");
            yield return SelectStory("叫妈妈来看");
            yield return ReadStory();
            yield return Room("HomeBedroomScene");
            yield return Interact("activity_home_rest_early_sleep");
            yield return ReadStory();
            yield return Until(()=>state.HasStoryFlag(CampusWeekIdentity.PrologueComplete),"Monday");
            yield return Until(()=>Object.FindAnyObjectByType<LocationToastView>()==null,"bedroom toast fades");
            yield return Capture(output,"04-bedroom-HUD");
            yield return InspectPose(output,"04b-turn",null,Vector2.zero,Vector2.right);
            var door=Object.FindObjectsByType<RoomDoor>().First(x=>x.targetSceneName=="HomeLivingRoomScene");
            yield return InspectPose(output,"04c-door",door.transform,Vector2.up*.45f,Vector2.down);
            yield return Travel("location_school","SchoolMapScene");
            yield return Until(()=>Object.FindAnyObjectByType<LocationToastView>()==null,"school toast fades");
            yield return Capture(output,"05-school-HUD");
            var shelf=GameObject.Find("OpenShelf");
            Assert.That(shelf,Is.Not.Null);
            var shelfPoint=(Vector2)shelf.transform.position;
            yield return InspectPose(output,"05c-near-shelf",shelf.transform,new Vector2(7.8f,-5.3f)-shelfPoint,Vector2.right);
            yield return InspectPose(output,"05d-behind-shelf",shelf.transform,new Vector2(shelfPoint.x,-3.25f)-shelfPoint,Vector2.down);
            yield return new WaitForSecondsRealtime(.3f);
            Map().hudView.prototypeHud.taskButton.onClick.Invoke();
            yield return Until(()=>Map().taskBoardView.panelRoot.activeInHierarchy,"opened hand journal");
            yield return Capture(output,"05b-journal");
            Map().taskBoardView.Hide();
            yield return null;

            yield return Click("CampusWeekSchedule");
            yield return Capture(output,"06-first-choice");
            yield return SelectStory("陪他走到讲桌");
            yield return ReadStory();
            yield return Click("CampusWeekSchedule");
            yield return Capture(output,"07-classroom-choices");
            yield return SelectStory("上课并试一道题");
            yield return Until(()=>state.BattleFlow.Phase==BattleFlowPhase.Active,"Monday worksheet");
            yield return null; // The first Refresh can still have a destroyed, inactive sibling for one frame.
            var board=Object.FindAnyObjectByType<BattleView>().transform.Find("BattleContent");
            Assert.That(board,Is.Not.Null);
            yield return Until(()=>board.Find("Header/BattleSaveNotice")?.gameObject.activeInHierarchy==true,
                "real map checkpoint is visible alongside Monday's three cards");
            var notice=board.Find("Header/BattleSaveNotice").GetComponent<Text>();
            StringAssert.Contains("自动存档已完成",notice.text);
            Assert.That(GameObject.Find("SaveFeedbackPanel"),Is.Null);
            var cards=board.GetComponentsInChildren<BattleCardView>();
            Assert.That(cards.Length,Is.EqualTo(3));
            foreach(var card in cards)
            {
                AssertHit(card.GetComponent<Button>());
                StringAssert.Contains("费用",card.transform.Find("Cost").GetComponent<Text>().text);
            }
            AssertHit(board.Find("EndTurn").GetComponent<Button>());
            yield return Capture(output,"08-worksheet");
            Assert.That(notice.gameObject.activeInHierarchy,Is.True,"Capture must show real save notice.");

            var engine=Map().challengeController.SandboxEngine;
            foreach(string cardId in new[]{"card_week_read_question","card_week_math_practice"})
            {
                var card=engine.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==cardId);
                yield return Press("Card_"+card.InstanceId);
                if(cardId=="card_week_read_question")
                {
                    Assert.That(engine.Snapshot().Progress,Is.EqualTo(7));
                    yield return Record("08b-question-read",.45f);
                }
            }
            yield return Until(()=>state.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"worksheet receipt");
            Assert.That(state.BattleFlow.Result.FinalProgress,Is.EqualTo(17));
            yield return Record("09-receipt",.55f);
            // Test the failure presentation with a synthetic response only. No real disk
            // error is caused and no other user's saves or permissions are touched.
            const string code="SAVE_CAMPUS_AUTOMATIC_OTHER_RUN";
            var show=typeof(GameApplicationRuntime).GetMethod("PresentAutoSaveResult",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            Assert.That(show,Is.Not.Null);
            show.Invoke(app,new object[]{new SaveOperationResult(false,code)});
            var error=Object.FindAnyObjectByType<BattleView>().GetComponentsInChildren<Text>()
                .Single(x=>x.name=="BattleSaveNotice");
            Assert.That(error.text,Is.EqualTo(app.TextService.Notice(code)));
            yield return Record("09b-synthetic-save-conflict");
            yield return Press("BattleSaveRetry");
            Assert.That(app.Coordinator.State,Is.Not.EqualTo(PauseMenuState.Save),"Opening save inside combat is unsafe.");
            yield return Press("Return");
            yield return Until(()=>app.Coordinator.State==PauseMenuState.Save,"queued save page after leaving combat");
        }

        // Other PlayMode routes opt in to the same capture path. No scene mutation,
        // extra waits, file access, or GPU dependency in an ordinary test run.
        internal static IEnumerator Record(string name,float seconds=.28f)
        {
            string requested=Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE");
            if(string.IsNullOrWhiteSpace(requested) || !Application.isBatchMode ||
                SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) yield break;
            var output=Path.GetFullPath(requested);
            StringAssert.StartsWith(Path.GetFullPath("Logs")+Path.DirectorySeparatorChar,output);
            StringAssert.StartsWith("CampusUiVisual-",Path.GetFileName(output));
            StringAssert.Contains("PauseBatchTests",GameApplicationRuntime.Instance.SaveDirectory);
            Directory.CreateDirectory(output);
            yield return new WaitForSecondsRealtime(seconds);
            CaptureWithCamera(output,name,1280,720);
            CaptureWithCamera(output,name,960,540);
        }

        private static IEnumerator InspectPose(string output,string frame,Transform landmark,Vector2 offset,Vector2 facing)
        {
            // A controlled pose for comparing occlusion, not a claim of walking reachability.
            var player=Map().playerController;
            var previous=(Vector2)player.transform.position;
            var direction=player.FacingDirection;
            try
            {
                if(landmark!=null) player.TeleportTo((Vector2)landmark.position+offset);
                player.SetFacingDirection(facing);
                yield return new WaitForSecondsRealtime(.30f);
                if(frame=="05c-near-shelf")
                {
                    var target=landmark.GetComponent<MapInteractionTarget>();
                    var pos=(Vector2)player.transform.position;
                    var selected=player.facingInteractor.RefreshCurrentTarget(pos);
                    var far=new Vector2(7.53f,-5.30f);
                    Assert.That(target.CanSelect(far,Vector2.right),Is.False,"Do not collect the shelf from the aisle.");
                    Assert.That(selected,Is.EqualTo(target),"Shelf should be usable from the free space on its left.");
                    Debug.Log($"[Campus QA] Shelf approach={pos} distance={Vector2.Distance(pos,landmark.position):F3} "+
                        $"range={target.interactionRange} inRange={target.CanSelect(pos,player.FacingDirection)} selected={selected?.interactionId}");
                }
                yield return Capture(output,frame+"-HUD");
            }
            finally
            {
                player.TeleportTo(previous);
                player.SetFacingDirection(direction);
            }
        }

        private static void VerifyBeads(Texture2D pixels,Camera camera,string name)
        {
            // The card artwork also carries seven miniatures. Count only the ten problem
            // counters, and inspect the rendered pixels rather than just the GameObjects.
            var beads=Object.FindObjectsByType<CampusBeadGraphic>().Where(b=>b.transform.parent.name=="Beads").ToArray();
            Assert.That(beads.Count(b=>b.name.StartsWith("White_",StringComparison.Ordinal)),Is.EqualTo(6));
            Assert.That(beads.Count(b=>b.name.StartsWith("Blue_",StringComparison.Ordinal)),Is.EqualTo(4));
            foreach(var bead in beads)
            {
                Assert.That(bead.GetComponent<CanvasRenderer>(),Is.Not.Null,bead.name);
                var rect=bead.rectTransform;
                var lo=camera.WorldToScreenPoint(rect.TransformPoint(rect.rect.min));
                var hi=camera.WorldToScreenPoint(rect.TransformPoint(rect.rect.max));
                var blue=bead.name.StartsWith("Blue_",StringComparison.Ordinal);
                int count=0;
                for(int y=Mathf.CeilToInt(lo.y);y<hi.y;y++)
                    for(int x=Mathf.CeilToInt(lo.x);x<hi.x;x++)
                    {
                        var c=pixels.GetPixel(x,y);
                        if(blue ? c.b>c.r+.13f && c.b>c.g+.04f : c.r>.91f && c.g>.9f && c.b>.84f) count++;
                    }
                Assert.That(count,Is.GreaterThan((hi.x-lo.x)*(hi.y-lo.y)*.12f),
                    $"{name}: {bead.name} not visible at {lo}..{hi} ({count} pixels)");
            }
            Debug.Log($"[Campus QA] {name} {pixels.width}x{pixels.height}: rendered 6 white + 4 blue counters.");
        }

        private static void VerifyWorldFrame(Texture2D pixels,string name,Camera camera)
        {
            var player=Map().playerController;
            var sprite=player.spriteRenderer.sprite;
            Assert.That(sprite,Is.Not.Null);
            var centre=camera.WorldToViewportPoint(player.spriteRenderer.bounds.center);
            Assert.That(centre.z,Is.GreaterThan(0f));
            Assert.That(centre.x,Is.InRange(0f,1f));
            Assert.That(centre.y,Is.InRange(0f,1f));
            // Detect the old “HUD only on solid colour” failure in the central play area.
            var colours=new System.Collections.Generic.HashSet<Color32>();
            for(int x=pixels.width/5;x<4*pixels.width/5;x+=9)
                for(int y=pixels.height/4;y<3*pixels.height/4;y+=9)
                    colours.Add(pixels.GetPixel(x,y));
            Assert.That(colours.Count,Is.GreaterThan(16),"World sprites missing under HUD: "+name);
            Debug.Log($"[Campus QA] {name} {pixels.width}x{pixels.height}: sprite={sprite.name} rect={sprite.rect} "+
                $"pivot={sprite.pivot} ppu={sprite.pixelsPerUnit} scale={player.transform.lossyScale} "+
                $"feet={player.transform.position} view={centre} sampledColors={colours.Count}");
        }

        private static IEnumerator Capture(string destination,string name)
        {
            yield return new WaitForSecondsRealtime(.24f);
            CaptureWithCamera(destination,name,1280,720);
            CaptureWithCamera(destination,name,960,540);
        }

        // The batch Editor has a graphics device but does not present the Game View to ScreenCapture.
        // Render the actual scene and its active HUD/overlay hierarchy instead of recreating a mock.
        private static void CaptureWithCamera(string destination,string name,int width,int height)
        {
            // A second URP base camera clears the color buffer even with ClearFlags.Depth.
            // Render the live world and the overlays in the same camera pass instead.
            var liveCamera=Camera.main;
            if (name.Contains("-HUD")) Assert.That(liveCamera,Is.Not.Null,"Missing world camera in "+name);
            var camera=liveCamera;
            if(camera==null)
            {
                camera=new GameObject("PresentationCaptureCamera").AddComponent<Camera>();
                camera.enabled=false;
                camera.orthographic=true;
                camera.transform.position=new Vector3(0,0,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.15f,.11f,.07f);
            }
            var previousMask=camera.cullingMask;
            var previousRect=camera.rect;

            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            target.filterMode=FilterMode.Point;
            var previousActive=RenderTexture.active;
            var previousTarget=camera.targetTexture;
            var overlays=Object.FindObjectsByType<Canvas>()
                .Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay)
                .OrderBy(c=>c.sortingOrder).ThenBy(c=>c.renderOrder)
                .Select(c=>(canvas:c, order:c.sortingOrder, world:c.worldCamera, plane:c.planeDistance,
                    scale:c.scaleFactor, scaler:c.GetComponent<CanvasScaler>())).ToArray();

            var enabledScalers=overlays.Select(x=>x.scaler!=null&&x.scaler.enabled).ToArray();
            Texture2D pixels=null;
            try
            {
                camera.targetTexture=target;
                camera.rect=new Rect(0,0,1,1);
                foreach(var root in overlays)
                    foreach(var graphic in root.canvas.GetComponentsInChildren<Graphic>())
                        camera.cullingMask|=1<<graphic.gameObject.layer;
                // Keep all former overlays in front of ground, furniture and actors while
                // preserving the same ordering among themselves.
                int front=28000;
                foreach(var c in overlays)
                {
                    c.canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    c.canvas.worldCamera=camera;
                    c.canvas.planeDistance=camera.nearClipPlane+.25f;
                    c.canvas.sortingOrder=front++;
                    if(c.scaler!=null)
                    {
                        // PreWillRenderCanvases would otherwise overwrite the requested capture size.
                        c.scaler.enabled=false;
                        var reference=c.scaler.referenceResolution;
                        c.canvas.scaleFactor=Mathf.Min(width/reference.x,height/reference.y);
                    }
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=target;
                pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0,false);
                pixels.Apply(false,false);
                if(name.EndsWith("-HUD",StringComparison.Ordinal)) VerifyWorldFrame(pixels,name,camera);
                string file=Path.Combine(destination,name+"-"+width+"x"+height+".png");
                File.WriteAllBytes(file,pixels.EncodeToPNG());
                Assert.That(new FileInfo(file).Length,Is.GreaterThan(512),"Screenshot missing: "+name);
                if(name=="08-worksheet" || name=="08b-question-read" || name=="09-receipt")
                    VerifyBeads(pixels,camera,name);
            }
            finally
            {
                for(int i=0;i<overlays.Length;i++)
                {
                    var c=overlays[i];
                    c.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                    c.canvas.worldCamera=c.world;
                    c.canvas.planeDistance=c.plane;
                    c.canvas.sortingOrder=c.order;
                    c.canvas.scaleFactor=c.scale;
                    if(c.scaler!=null)c.scaler.enabled=enabledScalers[i];
                }
                camera.targetTexture=previousTarget;
                camera.cullingMask=previousMask;
                camera.rect=previousRect;
                RenderTexture.active=previousActive;
                target.Release();
                Object.Destroy(target);
                if(pixels!=null)Object.Destroy(pixels);
                if(liveCamera==null)Object.Destroy(camera.gameObject);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
