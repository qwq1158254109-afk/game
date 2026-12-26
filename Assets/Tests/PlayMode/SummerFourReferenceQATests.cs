#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static Button FourButton(string id) => Object.FindObjectsByType<Button>().Single(x=>x.isActiveAndEnabled && x.gameObject.activeInHierarchy && x.name==id);
        static IEnumerator FourMouse(string id) => EMouseClick(FourButton(id));
        static string FourText(Transform parent) => string.Join("|",parent.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text));
        static RectTransform FourToast() => Object.FindObjectsByType<RectTransform>().FirstOrDefault(x=>x.name=="EarnedItemNotice" && x.gameObject.activeInHierarchy);
        static IEnumerator FourOpen()
        {
            yield return ExplorationTitle(); yield return Click("Cancel");
            yield return Until(()=>!GameplayInputGate.IsBlocked,"unblocked study");
            yield return new WaitForSecondsRealtime(.45f);
        }
        static IEnumerator FourSelectBagItem(string caption)
        {
            for(int i=0;i<15;i++){
                var b=FourButton("Slot"+i);if(!b.IsInteractable())continue;
                yield return EMouseClick(b);yield return null;
                var texts=InventoryPanelView.Ensure().GetComponentsInChildren<Text>().Where(t=>t.name=="Name" && t.isActiveAndEnabled);
                if(texts.Any(t=>t.text==caption))yield break;
            }
            Assert.Fail("No actual selectable item detail for "+caption);
        }
        [UnityTest] public IEnumerator FourRef_MapActualNodesAndTravel()
        {
            yield return FourOpen();
            var p=Map().playerController; var feet=p.transform.position; int money=State.playerState.money;
            yield return FourMouse("WorldMapButton");yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"map shown via mouse");
            MatchWorldMapNodes(); var v=TravelCanvas();
            yield return EMouseClick(v.nodes.Single(n=>n && n.locationId=="location_shop").hitArea);
            Assert.AreEqual("location_shop",v.SelectedNode.locationId);Assert.IsFalse(v.SelectedNode.CanConfirm,"first departure still gated");
            yield return Shot("FourRef-01-MapHome");
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.Escape));
            yield return Until(()=>TravelCanvas()==null&&!GameplayInputGate.IsBlocked,"escape returns to study");
            Assert.That(Vector2.Distance(p.transform.position,feet),Is.LessThan(.01f));Assert.AreEqual(money,State.playerState.money);
            yield return WalkTo(Desk);yield return Pick("out");yield return Arrive(Street);
            yield return new WaitForSecondsRealtime(.45f);yield return FourMouse("WorldMapButton");
            yield return Until(()=>TravelCanvas()?.SelectedNode!=null,"street map");
            v=TravelCanvas();MatchWorldMapNodes();yield return EMouseClick(v.nodes.Single(n=>n && n.locationId=="location_school").hitArea);
            Assert.IsTrue(v.SelectedNode.CanConfirm);Assert.AreEqual("location_school",v.SelectedNode.locationId);
            yield return Shot("FourRef-02-MapStreet");yield return EMouseClick(v.locationInfoView.confirmButton);yield return Arrive("SchoolFrontGateRoom");
            Assert.AreEqual(money,State.playerState.money);
        }
        [UnityTest] public IEnumerator FourRef_BagFiltersUseAndDeckPersistence()
        {
            yield return FourOpen();var bag=InventoryPanelView.Ensure();
            // Real catalog items, but explicit isolated fixture NOT a claim that the opening awards these supplies.
            var catalog=MvpSampleDataFactory.CreateDefaultShopItems();var drink=catalog.Single(c=>c.itemId=="item_energy_drink");
            var book=catalog.Single(c=>c.itemId=="item_wrong_book");var p=State.playerState;
            p.energy=Math.Max(0,p.maxEnergy-20);int was=p.energy;
            State.itemInventory.AddItem(drink);State.itemInventory.AddItem(drink);State.itemInventory.AddItem(book);
            int count=InventoryModel.CountOf(State,drink);InventoryModel.NotifyChanged();
            if(!SummerChallenge.Knows(State,"trial")) Assert.IsTrue(SummerChallenge.Learn(State,"trial","QA: 已学试飞"));
            yield return FourMouse("BackpackButton"); yield return Until(()=>bag.IsOpen,"bag open");yield return new WaitForSecondsRealtime(.25f);
            var layout=Enumerable.Range(0,15).Select(i=>EBounds((RectTransform)FourButton("Slot"+i).transform)).ToArray();
            Assert.AreEqual(5,layout.Select(r=>Mathf.RoundToInt(r.center.x)).Distinct().Count(),"five visible columns");
            Assert.AreEqual(3,layout.Select(r=>Mathf.RoundToInt(r.center.y)).Distinct().Count(),"three visible rows");
            yield return FourMouse("FilterConsumable");yield return FourSelectBagItem(drink.displayName);
            StringAssert.Contains(drink.displayName,FourText(bag.transform));
            yield return Shot("FourRef-03-Bag");yield return FourMouse("Use");
            Assert.AreEqual(count-1,InventoryModel.CountOf(State,drink));Assert.AreEqual(Math.Min(was+15,p.maxEnergy),p.energy);
            yield return FourMouse("FilterPassive");yield return FourSelectBagItem(book.displayName);StringAssert.Contains(book.displayName,FourText(bag.transform));
            yield return FourMouse("FilterAll");
            yield return FourMouse("TabCard");yield return Until(()=>!bag.IsOpen && GameObject.Find("SummerChallenge"),"actual deck replaces bag");
            var st=State.summerChallenge;var before=st.equipped.ToArray();Assert.AreEqual(6,before.Length);
            var deckView=Object.FindAnyObjectByType<SummerChallengeView>();var countLabel=deckView.GetComponentsInChildren<Text>().Single(t=>t.name=="CollectionCount");
            var known=SummerChallengeRules.Methods.Count(m=>SummerChallenge.Knows(State,m.Id));StringAssert.Contains(known+"/"+SummerChallengeRules.Methods.Count,countLabel.text.Replace(" ",""));
            var unknown=deckView.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("SummerUnknown_")).ToArray();
            Assert.Greater(unknown.Length,0,"unknown catalog cards in the seeded save");Assert.IsTrue(unknown.All(b=>!b.IsInteractable()),"unknown cards cannot be equipped");
            var page1=deckView.GetComponentsInChildren<Text>().Single(t=>t.name=="PageCount").text;
            yield return Shot("FourRef-04-Album");yield return FourMouse("SummerAlbumNext");
            Assert.AreNotEqual(page1,deckView.GetComponentsInChildren<Text>().Single(t=>t.name=="PageCount").text);
            yield return Shot("FourRef-05-AlbumNext");
            yield return FourMouse("SummerAlbumPrev");yield return FourMouse("SummerCard_5");
            yield return FourMouse("SummerSpare_trial");yield return FourMouse("SummerEquip");
            Assert.AreEqual("trial",st.equipped[5]);CollectionAssert.AreEqual(before.Take(5).ToArray(),st.equipped.Take(5).ToArray());
            yield return FourMouse("SummerLeave");yield return Until(()=>!GameplayInputGate.IsBlocked,"album released");
            yield return FourMouse("BackpackButton");yield return FourMouse("TabCard");yield return null;
            StringAssert.Contains(SummerChallengeRules.Find("trial").Name,FourText(FourButton("SummerCard_5").transform));
            yield return ExplorationKeyboard(k=>TapExploration(k,Key.Escape));yield return Until(()=>!GameplayInputGate.IsBlocked,"escape album");
        }
        [UnityTest] public IEnumerator FourRef_ToastRealStoryNoRestoreDuplicate()
        {
            yield return ExplorationTitle();Assert.IsNull(FourToast(),"no new game award");
            yield return Pick("read","keep");
            if(GameplayInputGate.IsBlocked) yield return ExplorationKeyboard(k=>TapExploration(k,Key.Escape));
            yield return Until(()=>!GameplayInputGate.IsBlocked && FourToast()!=null,"real kept paper plane toast");
            var r=FourToast();var words=FourText(r);StringAssert.Contains("获得",words);StringAssert.Contains("纸飞机",words);StringAssert.Contains("1",words);
            Assert.IsFalse(r.GetComponent<CanvasGroup>().blocksRaycasts,"gain must not intercept map controls");var rect=EBounds(r);Assert.Greater(rect.center.x,Screen.width*.5f);Assert.Less(rect.center.y,Screen.height*.5f);
            foreach(var id in new[]{"BackpackButton","WorldMapButton","TaskCard"})Assert.IsFalse(rect.Overlaps(EBounds(RefNode(id))),"toast overlaps "+id);
            yield return CampusWeekPresentationCapturePlayModeTests.Record("Summer-FourRef-06-Toast",.02f);
            yield return Until(()=>FourToast()==null,"toast expires");
            yield return ExplorationRestore();
            for(int i=0;i<25;i++){yield return null;Assert.IsNull(FourToast(),"restoration is not a new award");}
        }
    }
}
#endif