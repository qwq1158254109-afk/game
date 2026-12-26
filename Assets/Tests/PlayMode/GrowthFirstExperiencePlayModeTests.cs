#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        // Use the retail new-game entry and map/E. This helper places the player at a
        // real reachable hotspot before pressing E; it is not a human walking-speed test.
        [UnityTest] public IEnumerator GrowthFirstExperienceCounterToStreetToAlbum()
        {
            yield return NarrativeG7StartAtDesk();
            yield return NarrativeG7Pick("out");
            yield return Arrive(Street);
            yield return ExploreQaE("summer_counter_outside");
            yield return Until(() => Map().shopView?.panelRoot?.activeInHierarchy == true, "real street counter");
            var shop = Map().shopView;
            Assert.That(shop.stockItems.Select(i=>i.displayName), Is.EqualTo(new[] { "冰棍", "橘子汽水", "山楂片" }));
            int money = State.playerState.money;
            yield return Press("ShopItem_1");
            Assert.That(State.playerState.money, Is.EqualTo(money));
            Assert.That(shop.feedbackText.text, Does.Contain("橘子汽水"));
            yield return Press("CloseButton");
            yield return Until(()=>!GameplayInputGate.IsBlocked, "cancel preview");
            Assert.That(State.playerState.money, Is.EqualTo(money));
            yield return ExploreQaE("summer_counter_outside");
            yield return Press("ShopItem_2"); yield return Press("Checkout");
            Assert.That(State.playerState.money, Is.EqualTo(money - 1));
            Assert.IsFalse(GrowthFirstExperience.HasC07(State.summerChallenge));
            yield return Press("CloseButton");
            yield return ExploreQaE("summer_shop");
            yield return NarrativeG7Pick(GrowthFirstExperience.Look);
            yield return NarrativeG7Close();
            Assert.IsFalse(GrowthFirstExperience.HasC07(State.summerChallenge));
            yield return ExploreQaE("summer_brick");
            yield return NarrativeG7Pick(GrowthFirstExperience.Confirm);
            yield return NarrativeG7Close();
            yield return FourMouse("BackpackButton");
            yield return Until(() => InventoryPanelView.Ensure().IsOpen, "HUD bag opened");
            yield return FourMouse("TabCard");
            yield return FourMouse("SummerExperience");
            var panel = UnityEngine.Object.FindAnyObjectByType<SummerChallengeView>();
            var source = panel.GetComponentsInChildren<Text>().Single(t => t.name == "Source" && t.isActiveAndEnabled);
            StringAssert.Contains("小卖部的招牌", source.text);
            StringAssert.Contains("蓝砖", source.text);
            yield return FourMouse("SummerBackFromExperience");
            yield return FourMouse("SummerLeave");
        }
    }
}
#endif
