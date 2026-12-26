#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        [UnityTest] public IEnumerator GrowthRelayCueRealWaitingReadyAndHandoff()
        {
            yield return RelayRegisterToField(false);
            yield return NarrativeG7Close();
            yield return Until(()=>Map().GetComponentInChildren<GrowthRelayFieldCue>()!=null,"race-day ground flag");
            var flag=Map().GetComponentInChildren<GrowthRelayFieldCue>();
            Assert.True(flag.GetComponent<SpriteRenderer>().enabled);
            var groundArt=Resources.Load<Sprite>(GrowthRelayReadability.SpriteRoot + "Flag");
            Assert.NotNull(groundArt);
            Assert.AreSame(groundArt,flag.GetComponent<SpriteRenderer>().sprite,"real static sprite asset");
            Assert.That(groundArt.texture.filterMode,Is.EqualTo(FilterMode.Point));
            Assert.AreEqual(32f,groundArt.pixelsPerUnit);
            Assert.IsNull(flag.GetComponent<Collider2D>());
            Assert.IsNull(flag.GetComponent<MapInteractionTarget>());
            var zone=Map().transform.Find(GrowthRelay.Zone);
            Assert.That(zone.position.y, Is.LessThan(flag.transform.position.y));
            var renderer=flag.GetComponent<SpriteRenderer>();
            RelayCueCapture("01-field-baseline",false,renderer); RelayCueCapture("02-field-flag",false);
            yield return ExploreQaE(GrowthRelay.Zone);
            yield return NarrativeG7Pick(GrowthRelayBattle.Start);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"actual B01");
            AssertCue("棒还在队友身侧","Waiting",false);
            RelayCueCapture("03-waiting",true);
            yield return RelayPlay(GrowthRelayBattle.Cadence);
            AssertCue("队友的手伸过白线","Ready",false);
            RelayCueCapture("04-ready",true);
            yield return RelayPlay(GrowthRelayBattle.Signal);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"true handoff result");
            AssertCue("小满接住了棒","Handoff",true);
            Assert.True(State.summerChallenge.relayReceived);
            Assert.False(State.summerChallenge.relayRanFinish);
            RelayCueCapture("05-handoff",true);
            yield return FourMouse("Return");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Idle&&Map().playerController.canMove,"field returned");
        }

        [UnityTest] public IEnumerator GrowthRelayCueRealRushedAndRecovery()
        {
            yield return RelayRegisterToField(true);
            yield return NarrativeG7Pick(GrowthRelayBattle.Deck,GrowthRelayBattle.Equip,GrowthRelayBattle.Start);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"real learned-card entry");
            yield return RelayPlay(GrowthRelayBattle.Signal);
            var cue=AssertCue("喊早了，棒没交过来","Early",false);
            StringAssert.Contains("抓住特征",cue.Find("RelayCueDetail").GetComponent<Text>().text);
            RelayCueCapture("06-early",true);
            yield return RelayPlay(GrowthRelayBattle.Landmark);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"true learned-card recovery");
            AssertCue("小满接住了棒","Handoff",true);
            Assert.False(State.summerChallenge.relayRanFinish);
            RelayCueCapture("07-recovery",true);
            yield return FourMouse("Return");
        }

        static Transform AssertCue(string expected,string asset,bool settled)
        {
            var battle=Object.FindAnyObjectByType<BattleView>();
            Assert.IsNotNull(battle);
            var path=settled?"BattleContent/BattleResult/RelayCue":"BattleContent/BattleTarget/RelayCue";
            var root=battle.transform.Find(path);
            if(!root || !root.gameObject.activeInHierarchy)
                root=battle.GetComponentsInChildren<RectTransform>(false).Single(t=>t.name=="RelayCue");
            var label=root.Find("RelayCueState").GetComponent<Text>();
            Assert.AreEqual(expected,label.text);
            var artwork=root.Find("BatonDiagram").GetComponent<Image>();
            var imported=Resources.Load<Sprite>(GrowthRelayReadability.SpriteRoot + asset);
            Assert.NotNull(imported);
            Assert.AreSame(imported,artwork.sprite,"display loads the authentic Piskel sprite");
            Assert.That(imported.rect.size,Is.EqualTo(new Vector2(80,24)));
            Assert.That(imported.texture.filterMode,Is.EqualTo(FilterMode.Point));
            Assert.That(root.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget));
            return root;
        }

        static void RelayCueCapture(string name,bool stripNumbers,SpriteRenderer omit=null)
        {
            string value=System.Environment.GetEnvironmentVariable("STUDENTGROWTH_RELAY_CUE_CAPTURE");
            if(string.IsNullOrWhiteSpace(value)||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            string outDir=Path.GetFullPath(value), logs=Path.GetFullPath("Logs")+Path.DirectorySeparatorChar;
            Assert.That(outDir,Does.StartWith(logs));Directory.CreateDirectory(outDir);
            var camera=Camera.main;Assert.IsNotNull(camera);
            var oldTarget=camera.targetTexture;var oldRect=camera.rect;var oldActive=RenderTexture.active;int oldMask=camera.cullingMask;
            const int w=1280,h=720;
            var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point};
            var overlays=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay)
                .OrderBy(c=>c.sortingOrder).ThenBy(c=>c.renderOrder).Select(c=>(c,order:c.sortingOrder,
                    world:c.worldCamera,plane:c.planeDistance,scale:c.scaleFactor,scaler:c.GetComponent<CanvasScaler>())).ToArray();
            var enabled=overlays.Select(x=>x.scaler&&x.scaler.enabled).ToArray();
            var texts=stripNumbers?Object.FindAnyObjectByType<BattleView>().GetComponentsInChildren<Text>(false)
                .Where(t=>t.name=="BattleProgress"||t.name=="ActionSupply"||t.name=="Effects"||t.name=="StudyPreview")
                .Select(t=>(t,text:t.text)).ToArray():System.Array.Empty<(Text t,string text)>();
            Texture2D img=null;
            bool omitEnabled=omit&&omit.enabled;
            try
            {
                if(omit)omit.enabled=false;
                camera.targetTexture=rt;camera.rect=new Rect(0,0,1,1);
                int z=28000;
                foreach(var a in overlays)
                {
                    a.c.renderMode=RenderMode.ScreenSpaceCamera;a.c.worldCamera=camera;
                    a.c.planeDistance=camera.nearClipPlane+.25f;a.c.sortingOrder=z++;
                    if(a.scaler){a.scaler.enabled=false;a.c.scaleFactor=Mathf.Min(w/a.scaler.referenceResolution.x,h/a.scaler.referenceResolution.y);}
                    foreach(var g in a.c.GetComponentsInChildren<Graphic>()) camera.cullingMask|=1<<g.gameObject.layer;
                }
                foreach(var x in texts)
                {
                    int separator=x.text.IndexOf(" · 推进 ",System.StringComparison.Ordinal);
                    x.t.text=x.t.name=="Effects"?(separator<0?x.text:x.text.Substring(0,separator)):"";
                }
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
                img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);
                img.Apply();byte[] bytes=img.EncodeToPNG();Assert.That(bytes.Length,Is.GreaterThan(2048));
                File.WriteAllBytes(Path.Combine(outDir,name+".png"),bytes);
            }
            finally
            {
                foreach(var x in texts)if(x.t)x.t.text=x.text;
                for(int i=0;i<overlays.Length;i++)
                {
                    var a=overlays[i];a.c.renderMode=RenderMode.ScreenSpaceOverlay;a.c.worldCamera=a.world;
                    a.c.planeDistance=a.plane;a.c.sortingOrder=a.order;a.c.scaleFactor=a.scale;if(a.scaler)a.scaler.enabled=enabled[i];
                }
                if(omit)omit.enabled=omitEnabled;
                camera.targetTexture=oldTarget;camera.cullingMask=oldMask;camera.rect=oldRect;RenderTexture.active=oldActive;
                rt.Release();Object.Destroy(rt);if(img)Object.Destroy(img);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
#endif
