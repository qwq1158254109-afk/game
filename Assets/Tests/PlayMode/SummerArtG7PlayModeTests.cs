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
    // Independent G7 probes. Genuine menu, scene and UI; only the explicitly named
    // supply/learned-method fixtures below are seeded, in the disposable batch profile.
    public sealed partial class SummerJourneyPlayModeTests
    {
        static string G7Compact(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        static IEnumerator G7ClosePanel() => ExplorationKeyboard(k => TapExploration(k,Key.Escape));
        static Button G7MaybeButton(string name) => Object.FindObjectsByType<Button>().SingleOrDefault(b => b && b.isActiveAndEnabled && b.gameObject.activeInHierarchy && b.name == name);

        [UnityTest] public IEnumerator G7Art_PaperPlaneAcquiredInspectedAndRemembered()
        {
            yield return ExplorationTitle();
            Assert.IsFalse(SummerPossessions.Held(State).Any(x=>x.Key=="summer_plane"));
            Assert.IsNull(FourToast());
            yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked,"cancel without a gain");
            for (int i=0;i<14;i++) {yield return null; Assert.IsNull(FourToast(),"cancel is not acquisition");}
            var avatar=Map().playerController; float y=avatar.transform.position.y;
            var glint=Object.FindObjectsByType<SpriteRenderer>().Single(r=>r.name=="FoldGlint");
            RefDeskHint();Assert.IsFalse(glint.enabled,"near E takes over");
            IEnumerator WalkOff(Keyboard keys)
            {
                InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.S));
                yield return Until(()=>avatar.transform.position.y<y-.6f && !avatar.facingInteractor.currentTarget,"walk away from desk until its E target is absent");
                InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
            }
            IEnumerator Approach(Keyboard keys)
            {
                InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W));
                yield return Until(()=>avatar.facingInteractor.currentTarget?.interactionId==Desk,"walk back toward real desk target");
                InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
            }
            yield return ExplorationKeyboard(WalkOff);
            yield return Until(()=>glint.enabled,"recognizable real plane ridge flashes when no interaction owns the cue");
            Assert.IsNull(avatar.facingInteractor.currentTarget);
            yield return CampusWeekPresentationCapturePlayModeTests.Record("Summer-G7-Plane-Glint",.01f);
            yield return ExplorationKeyboard(Approach);
            yield return Until(()=>avatar.facingInteractor.currentTarget?.interactionId==Desk,"desk E after return");
            RefDeskHint(); Assert.IsFalse(glint.enabled,"not both cue modes together");
            yield return WalkTo(Desk); yield return Pick("read","keep");
            if (GameplayInputGate.IsBlocked) yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked && FourToast()!=null,"real plane gained");
            Assert.AreEqual(1,Object.FindObjectsByType<RectTransform>().Count(x=>x.name=="EarnedItemNotice" && x.gameObject.activeInHierarchy));
            var held=SummerPossessions.Held(State).Single(x=>x.Key=="summer_plane");
            Assert.AreEqual(1,held.Count); StringAssert.Contains(held.Label, FourText(FourToast()));
            yield return Until(()=>FourToast()==null,"paper slip departed");
            yield return FourMouse("BackpackButton"); var bag=InventoryPanelView.Ensure();
            yield return Until(()=>bag.IsOpen,"opened actual inventory"); yield return FourSelectBagItem(held.Label);
            var quantity=bag.GetComponentsInChildren<Text>().Single(t=>t.name=="Quantity" && t.isActiveAndEnabled);
            StringAssert.Contains("×1",G7Compact(quantity.text));
            var icon=bag.GetComponentsInChildren<Image>().Single(x=>x.name=="DetailIcon" && x.isActiveAndEnabled);
            Assert.NotNull(icon.sprite,"Story detail must have artwork"); Assert.IsNull(FourToast(),"inspection does not issue an award");
            yield return Shot("G7-Paper-InBag"); yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked,"bag released");
            yield return ExplorationRestore();
            Assert.AreEqual(1,SummerPossessions.Held(State).Single(x=>x.Key=="summer_plane").Count);
            for (int i=0;i<20;i++) { yield return null;Assert.IsNull(FourToast(),"load does not issue an award");}
        }

        [UnityTest] public IEnumerator G7Art_DrinkCancelClampedPreviewAndFullState()
        {
            yield return FourOpen(); var cat=MvpSampleDataFactory.CreateDefaultShopItems();
            var drink=cat.Single(c=>c.itemId=="item_energy_drink"); var p=State.playerState;
            int cap=p.maxEnergy; Assert.Greater(cap,4);p.energy=cap-4;
            State.itemInventory.AddItem(drink);State.itemInventory.AddItem(drink);InventoryModel.NotifyChanged();
            int count=InventoryModel.CountOf(State,drink);var bag=InventoryPanelView.Ensure();
            yield return FourMouse("BackpackButton");yield return Until(()=>bag.IsOpen,"bag open");
            yield return FourMouse("FilterConsumable"); yield return FourSelectBagItem(drink.displayName);
            Assert.AreEqual(count,InventoryModel.CountOf(State,drink));Assert.AreEqual(cap-4,p.energy);
            var preview=FourText(bag.transform);
            StringAssert.Contains($"饮用后：精力{cap-4}→{cap}/{cap}",G7Compact(preview));
            StringAssert.Contains("本次恢复4",G7Compact(preview));
            StringAssert.Contains("饮用会消耗1罐",G7Compact(preview));
            var slip=bag.GetComponentsInChildren<Image>().Single(i=>i.name=="DrinkPreviewSlip" && i.isActiveAndEnabled);
            Assert.That(slip.color.a,Is.EqualTo(1f).Within(.001f),"opaque patch prevents ruled lines crossing the live warning");
            var printed=slip.GetComponentInChildren<Text>();
            Assert.AreEqual("DrinkPreview",printed.name);Assert.GreaterOrEqual(printed.fontSize,20);
            TestContext.WriteLine("Clamped drink preview: "+preview);
            yield return Shot("G7-Drink-Clamp");yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked,"close without using");
            Assert.AreEqual(count,InventoryModel.CountOf(State,drink)); Assert.AreEqual(cap-4,p.energy);
            yield return FourMouse("BackpackButton"); yield return Until(()=>bag.IsOpen,"reopened bag");yield return FourSelectBagItem(drink.displayName);
            yield return FourMouse("Use");
            Assert.AreEqual(count-1,InventoryModel.CountOf(State,drink));Assert.AreEqual(cap,p.energy);
            yield return FourSelectBagItem(drink.displayName);
            preview=FourText(bag.transform);
            StringAssert.Contains($"饮用后：精力{cap}→{cap}/{cap}",G7Compact(preview));
            StringAssert.Contains("精力已满",preview);StringAssert.Contains("饮用会消耗1罐",G7Compact(preview));
            TestContext.WriteLine("Full drink preview: "+preview);yield return Shot("G7-Drink-Full");
            yield return FourMouse("Use");
            Assert.AreEqual(count-2,InventoryModel.CountOf(State,drink),"current rules consume one can even at max; must match preview");
            Assert.AreEqual(cap,p.energy);
            yield return G7ClosePanel();
            yield return Until(()=>!GameplayInputGate.IsBlocked,"bag released");
        }


        [UnityTest] public IEnumerator G7Art_OldStreetSchoolInkAndModalReturn()
        {
            yield return FourOpen(); yield return WalkTo(Desk); yield return Pick("out"); yield return Arrive(Street);
            Assert.IsFalse(SummerPossessions.Held(State).Any(x=>x.Key=="summer_plane"),"Leaving without reading is an actual no-acquisition branch.");
            Assert.IsNull(FourToast(),"No award toast for heading straight out.");
            var player=Map().playerController; Vector2 foot=player.transform.position; string run=State.runId;
            int money=State.playerState.money, energy=State.playerState.energy, minute=State.summerStory.minuteOfDay;
            yield return FourMouse("WorldMapButton"); yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"old street map ready");
            var map=TravelCanvas();
            var nodes=map.nodes.Where(n=>n && n.gameObject.activeInHierarchy).ToArray();
            CollectionAssert.AreEquivalent(new[]{"location_home","location_school","location_shop","location_park"},nodes.Select(n=>n.locationId));
            var street=nodes.Single(n=>n.locationId=="location_park");
            var school=nodes.Single(n=>n.locationId=="location_school");
            var shop=nodes.Single(n=>n.locationId=="location_shop");
            yield return EMouseClick(street.hitArea); Assert.AreSame(street,map.SelectedNode);
            Assert.IsTrue(map.IsCurrentLocation(street.locationId),"real current marker");
            Assert.IsFalse(map.locationInfoView.confirmButton.IsInteractable(),"front end cannot travel again to current old street");
            yield return EMouseClick(shop.hitArea); Assert.AreEqual(shop.locationId,map.SelectedNode.locationId);
            yield return Shot("G7-Map-Shop");
            yield return EMouseClick(school.hitArea); yield return null;
            Assert.AreEqual(school.locationId,map.SelectedNode.locationId); Assert.IsTrue(school.CanConfirm);
            var ink=map.GetComponentsInChildren<RectTransform>().Single(n=>n.name=="RouteInk");
            var marks=ink.Cast<RectTransform>().Where(n=>n.name=="RouteDash").ToArray();
            Assert.Greater(marks.Length,5,"real red route should render");
            float sum=0f;
            for(int i=0;i<marks.Length;i++)
            {
                if(i>0) Assert.LessOrEqual(marks[i].anchoredPosition.x,marks[i-1].anchoredPosition.x+.1f,"not beyond the target then back, dash "+i);
                Assert.That(marks[i].anchoredPosition.x,Is.InRange(594f-.2f,1030f+.2f),"red route stays between the two entrances");
                sum+=marks[i].sizeDelta.x;
            }
            TestContext.WriteLine($"Old Street -> school: {marks.Length} live red markings, starts x {marks.First().anchoredPosition.x:F0}, ends x {marks.Last().anchoredPosition.x:F0}, {sum:F0} non-gap pixels.");
            StringAssert.Contains("前往校门",map.locationInfoView.confirmButtonText.text);
            yield return Shot("G7-Map-Sch");
            yield return FourMouse("WorldMapClose"); yield return Until(()=>!GameplayInputGate.IsBlocked && TravelCanvas()==null,"button returns to old street");
            Assert.That(Vector2.Distance(player.transform.position,foot),Is.LessThan(.01f));
            Assert.AreEqual(run,State.runId); Assert.AreEqual(money,State.playerState.money); Assert.AreEqual(energy,State.playerState.energy);
            Assert.That(State.summerStory.minuteOfDay,Is.InRange(minute,minute+1),"map preview not an action");
            yield return FourMouse("WorldMapButton"); yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"reopen original map");
            map=TravelCanvas();yield return EMouseClick(map.nodes.Single(n=>n.locationId=="location_school").hitArea);
            yield return EMouseClick(map.locationInfoView.confirmButton);yield return Arrive("SchoolFrontGateRoom");
            Assert.AreEqual(run,State.runId);
            Assert.AreEqual("location_school",State.locationState.currentLocationId);
            var arrival=Object.FindObjectsByType<PlayerSpawnPoint>().Single(v=>v.gameObject.scene==Map().gameObject.scene && v.Matches("gate_from_world"));
            Assert.That(Vector2.Distance(Map().playerController.transform.position,arrival.transform.position),Is.LessThan(.09f));
            yield return Shot("G7-World-Gate");
        }
        static IEnumerator G7AlbumFace(string id)
        {
            string name=SummerChallengeRules.Find(id).Name;
            string code="SummerAlbumKnown_"+id;
            for (int i=0; i<4 && !G7MaybeButton(code); i++) {
                var n=G7MaybeButton("SummerAlbumNext");var prev=G7MaybeButton("SummerAlbumPrev");
                if(n && n.IsInteractable()) yield return EMouseClick(n);
                else if(prev && prev.IsInteractable()) yield return EMouseClick(prev);
                else break;
                yield return null;
            }
            Assert.NotNull(G7MaybeButton(code),"Missing learned sleeve: "+id);
            yield return FourMouse(code); yield return null;
            var face=GameObject.Find("InspectCard");Assert.NotNull(face);
            StringAssert.Contains(name,FourText(face.transform));
            var slot=FourButton("SummerCard_"+State.summerChallenge.equipped.IndexOf(id));
            StringAssert.Contains(name,FourText(slot.transform));StringAssert.Contains(name,FourText(FourButton(code).transform));
            Canvas.ForceUpdateCanvases();
            foreach(var host in new[]{face.transform,slot.transform,FourButton(code).transform})
            {
                var namePrint=host.GetComponentsInChildren<Text>().Single(t=>t.name=="Name" && t.isActiveAndEnabled);
                TestContext.WriteLine($"{id} {host.name}: title mesh {namePrint.cachedTextGenerator.vertexCount} vertices at {namePrint.fontSize} in {namePrint.rectTransform.rect.height:F0}px");
                Assert.Greater(namePrint.cachedTextGenerator.vertexCount,4,"not only string data: the card title has actual glyphs in "+host.name);
            }
            var arts=new[]{face.GetComponentInChildren<RawImage>(),slot.GetComponentInChildren<RawImage>(),FourButton(code).GetComponentInChildren<RawImage>()};
            foreach(var art in arts)
            {
                Assert.NotNull(art,id+" has real artwork in all three frames");
                Assert.NotNull(art.texture);
                Assert.AreEqual(new Rect(0,0,1,1), art.uvRect, id+" should not crop");
                Assert.AreEqual(new Vector2Int(96,128),new Vector2Int(art.texture.width,art.texture.height));
                Assert.That(art.rectTransform.rect.width/art.rectTransform.rect.height, Is.EqualTo(.75f).Within(.014f),"maintain the drawn proportions");
            }
            Assert.That(arts[0].rectTransform.rect.width,Is.GreaterThan(arts[1].rectTransform.rect.width));
            Assert.That(arts[0].rectTransform.rect.width,Is.GreaterThan(arts[2].rectTransform.rect.width));
            yield return Shot("G7-Album-"+id);
        }
        [UnityTest] public IEnumerator G7Art_TwoLearnedFacesAndCancelReplacement()
        {
            yield return FourOpen();
            if(!SummerChallenge.Knows(State,"trial"))Assert.IsTrue(SummerChallenge.Learn(State,"trial","G7: 明确播种的隔离测试经历"));
            var source=State.summerChallenge.equipped.ToArray();
            yield return FourMouse("BackpackButton");yield return FourMouse("TabCard");
            yield return Until(()=>GameObject.Find("SummerChallenge")!=null,"actual six-slot folio");
            yield return G7AlbumFace("feature");yield return G7AlbumFace("reverse");
            for(int i=0;i<4 && !G7MaybeButton("SummerSpare_trial");i++){
                var prev=G7MaybeButton("SummerAlbumPrev"); if(!prev || !prev.IsInteractable()) break;
                yield return EMouseClick(prev);yield return null;
            }
            yield return FourMouse("SummerCard_5");yield return FourMouse("SummerSpare_trial");
            CollectionAssert.AreEqual(source,State.summerChallenge.equipped);
            var view=Object.FindAnyObjectByType<SummerChallengeView>();
            TestContext.WriteLine("Pending over old slot: "+FourText(view.transform));
            Assert.IsTrue(FourButton("SummerEquip").IsInteractable(),"candidate may be applied");
            var compare=view.GetComponentsInChildren<Text>().Single(t=>t.name=="ReplacementPreview" && t.isActiveAndEnabled);
            Assert.AreEqual(SummerChallengeRules.Find(source[5]).Name+" → "+SummerChallengeRules.Find("trial").Name,compare.text);
            Canvas.ForceUpdateCanvases();
            Assert.Greater(compare.cachedTextGenerator.vertexCount,4,"the displayed pending name comparison has real glyph vertices");
            yield return Shot("G7-Album-Pending");yield return G7ClosePanel();
            yield return Until(()=>G7MaybeButton("SummerEquip") is Button b && !b.IsInteractable(),"first Escape cancels preview only");
            Assert.IsTrue(GameplayInputGate.IsBlocked,"the album stays open after cancelling candidate");
            Assert.IsFalse(view.GetComponentsInChildren<Text>().Any(t=>t.name=="ReplacementPreview" && t.isActiveAndEnabled),"no pending text after cancel");
            StringAssert.Contains(SummerChallengeRules.Find(source[5]).Name, FourText(GameObject.Find("InspectCard").transform));
            CollectionAssert.AreEqual(source,State.summerChallenge.equipped,"escape cannot apply a pending replacement");
            yield return G7ClosePanel();yield return Until(()=>!GameplayInputGate.IsBlocked && !GameObject.Find("SummerChallenge"),"second Escape closes the album");
            CollectionAssert.AreEqual(source,State.summerChallenge.equipped,"close preserves equipment");
        }
    }
}
#endif