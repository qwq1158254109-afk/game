#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    // Independent acceptance: actual menu, desk and street. Only transient batch input devices
    // and the existing isolated test profile are used. No production scene or artwork edits.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static readonly string[] RefCorners = {"IdentityPanel","PlacePanel","EnergyPanel","BackpackButton","WorldMapButton","TaskCard"};
        static RectTransform RefNode(string id) => Map().hudView.prototypeHud.GetComponentsInChildren<RectTransform>(true).Single(n=>n.name==id);
        static void RefVisibility(bool visible)
        {
            foreach(var id in RefCorners) Assert.AreEqual(visible,RefNode(id).gameObject.activeInHierarchy,id);
            var clue=RefNode("WitnessedNote");
            Assert.AreEqual(visible && !string.IsNullOrEmpty(SummerStory.Glance(State)),clue.gameObject.activeInHierarchy,"witnessed clue visibility");
        }
        static void RefLayout()
        {
            Canvas.ForceUpdateCanvases();
            float w=Screen.width, h=Screen.height;
            var keepClear=new Rect(.26f*w,.25f*h,.46f*w,.50f*h);
            var list=RefCorners.Select(n=>EBounds(RefNode(n))).ToArray();
            for(int i=0;i<list.Length;i++)
            {
                var r=list[i]; var id=RefCorners[i];
                Assert.That(r.width,Is.GreaterThan(20f),id); Assert.That(r.height,Is.GreaterThan(16f),id);
                Assert.IsTrue(r.xMin>=-1 && r.yMin>=-1 && r.xMax<=w+1 && r.yMax<=h+1,id+" off-screen: "+r);
                Assert.IsFalse(r.Overlaps(keepClear),"HUD blocks central play area: "+id);
                Assert.AreEqual(i==0||i==2,r.center.x<w*.5f,id+" horizontal corner");
                Assert.AreEqual(i==0||i==1,r.center.y>h*.5f,id+" vertical corner");
                for(int j=0;j<i;j++) Assert.IsFalse(r.Overlaps(list[j]),id+" overlaps "+RefCorners[j]);
                TestContext.WriteLine($"{id}: x {r.xMin:F1}..{r.xMax:F1}, y {r.yMin:F1}..{r.yMax:F1} in {w}x{h}");
            }
            Assert.Less(list[3].xMax,list[4].xMin+.5f,"left to right: backpack → map");
            Assert.Less(list[4].xMax,list[5].xMin+.5f,"left to right: map → journal");
            var note=RefNode("WitnessedNote");
            if(note.gameObject.activeInHierarchy)
            {
                var r=EBounds(note);
                Assert.That(r.center.x,Is.GreaterThan(w*.5f)); Assert.That(r.yMax,Is.LessThanOrEqualTo(list[1].yMin+1));
                Assert.IsFalse(keepClear.Overlaps(r), "clue invades play area");
                Assert.That(Map().hudView.prototypeHud.taskObjectiveText.text,Is.EqualTo(SummerStory.Glance(State)));
            }
        }
        static string RefTexts(RectTransform panel) => string.Join("|",panel.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text));
        static void RefRealData()
        {
            var hud=Map().hudView.prototypeHud; var user=State.playerState;
            string calendar=RefTexts(RefNode("IdentityPanel"));
            string expected=SummerStory.TimeLabel(State);
            // A split calendar must show the clock and date, not the sample reference values.
            var tokens=expected.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            foreach(var token in tokens) StringAssert.Contains(token,calendar,"calendar mismatch for "+expected);
            Assert.IsNotEmpty(hud.locationText.text);
            StringAssert.Contains(hud.locationText.text,calendar);
            string resources=RefTexts(RefNode("PlacePanel")).Replace(" ","");
            StringAssert.Contains(user.money.ToString(),hud.moneyText.text);
            StringAssert.Contains(user.energy+"/"+user.maxEnergy,resources);
            string name=CampusWeekIdentity.NameOf(State);
            StringAssert.Contains(name,RefTexts(RefNode("EnergyPanel")));
            Assert.IsNotEmpty(hud.faceLabelText.text);
            Assert.IsTrue(hud.portraitImage && hud.portraitImage.isActiveAndEnabled && hud.portraitImage.texture);
            foreach(var dot in hud.dotFills.Where(d=>d)) Assert.IsFalse(dot.gameObject.activeInHierarchy,"no fake daily action count");
            TestContext.WriteLine($"Real calendar: {calendar}; resources: {resources}; student: {RefTexts(RefNode("EnergyPanel"))}; note: {SummerStory.Glance(State)}");
        }
        static void RefDeskHint()
        {
            var f=Map().playerController.facingInteractor;
            Assert.That(f.currentTarget?.interactionId,Is.EqualTo(Desk),"test stands by live desk");
            var prompts=Object.FindObjectsByType<MapInteractionPromptView>().Where(p=>p.isActiveAndEnabled && p.panelRoot && p.panelRoot.activeInHierarchy && p.promptText && p.promptText.isActiveAndEnabled && (p.canvasGroup==null||p.canvasGroup.alpha>.6f)).ToArray();
            Assert.IsNotEmpty(prompts,"desk should have a visible interact cue");
            foreach(var p in prompts)
            {
                Assert.IsNotEmpty(p.promptText.text,"desk cue says what to do");
                var key=p.panelRoot.GetComponentsInChildren<Text>().SingleOrDefault(t=>t.name=="Key" && t.text=="E");
                Assert.IsNotNull(key,"a real visible E keycap appears beside the desk prompt");
                var r=EBounds((RectTransform)p.panelRoot.transform);
                foreach(var id in RefCorners) Assert.IsFalse(r.Overlaps(EBounds(RefNode(id))),"desk cue overlaps "+id);
                TestContext.WriteLine($"Desk live cue '{p.promptText.text}' {r}");
            }
        }

        // The batch GameView is 640x480 regardless of -screen-width. Set the live
        // scene camera's offscreen target FIRST, then allow real camera tracking,
        // text/Canvas geometry and the player prompt to settle at the requested aspect.
        // Do not add a custom editor resolution (would change the user's editor prefs).
        static IEnumerator RefRenderStudy()
        {
            string folder=System.Environment.GetEnvironmentVariable("STUDENTGROWTH_CAMPUS_UI_CAPTURE");
            if(string.IsNullOrWhiteSpace(folder))yield break;
            var camera=Camera.main;Assert.IsNotNull(camera);
            foreach(var dim in new[]{new Vector2Int(1280,720),new Vector2Int(960,540)})
            {
                var camRect=camera.rect;var oldTarget=camera.targetTexture;
                int mask=camera.cullingMask;var last=RenderTexture.active;
                var img=new RenderTexture(dim.x,dim.y,24,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point};
                var roots=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay)
                    .OrderBy(c=>c.sortingOrder).ThenBy(c=>c.renderOrder)
                    .Select(c=>(c,order:c.sortingOrder,world:c.worldCamera,plane:c.planeDistance,scale:c.scaleFactor,scaler:c.GetComponent<CanvasScaler>())).ToArray();
                var active=roots.Select(q=>q.scaler && q.scaler.enabled).ToArray();
                Texture2D pixels=null;
                try
                {
                    camera.targetTexture=img;camera.rect=new Rect(0,0,1,1);int order=28000;
                    foreach(var q in roots)
                    {
                        q.c.renderMode=RenderMode.ScreenSpaceCamera;q.c.worldCamera=camera;
                        q.c.planeDistance=camera.nearClipPlane+.25f;q.c.sortingOrder=order++;
                        if(q.scaler){var reference=q.scaler.referenceResolution;q.scaler.enabled=false;q.c.scaleFactor=Mathf.Min(dim.x/reference.x,dim.y/reference.y);}
                        foreach(var g in q.c.GetComponentsInChildren<Graphic>()){camera.cullingMask |= 1 << g.gameObject.layer;g.SetVerticesDirty();}
                    }
                    Canvas.ForceUpdateCanvases();
                    yield return null; yield return null;yield return null;
                    Canvas.ForceUpdateCanvases();camera.Render();
                    RenderTexture.active=img;pixels=new Texture2D(dim.x,dim.y,TextureFormat.RGB24,false);
                    pixels.ReadPixels(new Rect(0,0,dim.x,dim.y),0,0,false);pixels.Apply(false,false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"Summer-HUD-Reference-01-Study-"+dim.x+"x"+dim.y+".png"),pixels.EncodeToPNG());
                    // The loaded scene, actual E prompt and player are still the same.
                    var hint=Object.FindObjectsByType<MapInteractionPromptView>().First(v=>v.canvasGroup && v.canvasGroup.alpha>.6f && v.panelRoot.activeInHierarchy);
                    RectTransform rt=(RectTransform)hint.panelRoot.transform;var corners=new Vector3[4];rt.GetWorldCorners(corners);
                    var low=camera.WorldToViewportPoint(corners[0]);var high=camera.WorldToViewportPoint(corners[2]);
                    TestContext.WriteLine($"Settled {dim.x}x{dim.y} prompt viewport bounds ({low.x:F3},{low.y:F3})..({high.x:F3},{high.y:F3})");
                    Assert.IsTrue(low.x>=.005f&&low.y>=.005f&&high.x<.995f&&high.y<.995f,"E keycap clipped at native capture size");
                }
                finally
                {
                    for(int i=0;i<roots.Length;i++){var q=roots[i];q.c.renderMode=RenderMode.ScreenSpaceOverlay;q.c.worldCamera=q.world;q.c.planeDistance=q.plane;q.c.sortingOrder=q.order;q.c.scaleFactor=q.scale;if(q.scaler)q.scaler.enabled=active[i];}
                    camera.targetTexture=oldTarget;camera.cullingMask=mask;camera.rect=camRect;
                    RenderTexture.active=last;img.Release();Object.Destroy(img);if(pixels)Object.Destroy(pixels);
                    Canvas.ForceUpdateCanvases();
                }
                yield return null;
            }
        }
        [UnityTest] public IEnumerator RefHud_WeatherReflectsTheLiveForecast()
        {
            yield return ExplorationTitle();yield return Click("Cancel");
            yield return Until(()=>!GameplayInputGate.IsBlocked,"release desk");
            var t=State.summerStory;int was=t.day,clock=t.clockDay,mins=t.minuteOfDay;string sky=t.sundaySky;
            try
            {
                t.day=t.clockDay=5;t.minuteOfDay=13*60;
                foreach(var pair in new[]{("storm","大雨"),("wind","大风")})
                {
                    t.sundaySky=pair.Item1;
                    yield return Until(()=>RefTexts(RefNode("IdentityPanel")).Contains(pair.Item2),"actual Sunday forecast "+pair.Item2);
                    Assert.AreEqual(pair.Item2,SummerStory.SkyLabel(t));
                    TestContext.WriteLine("Weather from live fixture: "+RefTexts(RefNode("IdentityPanel")));
                }
            }
            finally{t.day=was;t.clockDay=clock;t.minuteOfDay=mins;t.sundaySky=sky;}
        }

        static IEnumerator RefVisit(Keyboard keyboard)
        {
            var actor=Map().playerController; var pos=actor.transform.position;
            var money=State.playerState.money; var energy=State.playerState.energy;
            foreach(var id in new[]{"BackpackButton","WorldMapButton","TaskCard"})
            {
                yield return EMouseClick(RefNode(id).GetComponent<Button>());
                yield return Until(()=>GameplayInputGate.IsBlocked,"native pointer opened "+id);
                if(id=="BackpackButton") Assert.IsTrue(InventoryPanelView.Ensure().IsOpen);
                else if(id=="WorldMapButton") Assert.IsNotNull(TravelCanvas());
                else Assert.IsTrue(Object.FindAnyObjectByType<MapTaskBoardView>().panelRoot.activeInHierarchy);
                yield return Press(id=="WorldMapButton"?"WorldMapClose":"Close");
                yield return Until(()=>!GameplayInputGate.IsBlocked,"return from "+id);
                yield return null; RefVisibility(true);
            }
            yield return TapExploration(keyboard,Key.B);
            yield return Until(()=>InventoryPanelView.Ensure().IsOpen,"keyboard B opens satchel");
            yield return TapExploration(keyboard,Key.B);
            yield return Until(()=>!InventoryPanelView.Ensure().IsOpen&&!GameplayInputGate.IsBlocked,"second B releases input");
            Assert.AreSame(actor,Map().playerController);
            Assert.Less(Vector2.Distance(pos,actor.transform.position),.01f);
            Assert.AreEqual(money,State.playerState.money); Assert.AreEqual(energy,State.playerState.energy);
        }
        [UnityTest] public IEnumerator RefHud_CornersNativeButtonsAndRealDesk()
        {
            yield return ExplorationTitle();
            yield return new WaitForSecondsRealtime(.30f);
            RefVisibility(false);
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.Escape));
            yield return Until(()=>!GameplayInputGate.IsBlocked,"desk cancel");
            yield return new WaitForSecondsRealtime(4.5f);
            RefVisibility(true); RefRealData(); RefLayout(); RefDeskHint();
            yield return RefRenderStudy();
            yield return ExplorationKeyboard(RefVisit);
            yield return WalkTo(Desk); yield return new WaitForSecondsRealtime(.25f);
            RefVisibility(false); yield return Shot("HUD-Reference-02-Event");
            yield return Pick("out"); yield return Arrive(Street);
            yield return new WaitForSecondsRealtime(4.5f);
            RefVisibility(true); RefRealData(); RefLayout();
            yield return Shot("HUD-Reference-03-Street");
        }
        [UnityTest] public IEnumerator RefHud_UpdatesFromLiveSession()
        {
            yield return ExplorationTitle(); yield return Click("Cancel");
            yield return Until(()=>!GameplayInputGate.IsBlocked,"release event");
            var p=State.playerState; int oldMoney=p.money, oldEnergy=p.energy;
            Assert.GreaterOrEqual(oldEnergy,3);
            try
            {
                // Isolated fixture: perturb the real live state, not the view. Do not simulate a sale.
                p.money=oldMoney+3; p.energy=oldEnergy-3;
                yield return Until(()=>Map().hudView.prototypeHud.moneyText.text.Contains((oldMoney+3).ToString()) &&
                    Map().hudView.prototypeHud.energyValueText.text.Replace(" ","").Contains((oldEnergy-3)+"/"+p.maxEnergy),"live values repaint without UI injection");
                RefRealData();
            }
            finally { p.money=oldMoney; p.energy=oldEnergy; }
        }
    }
}
#endif