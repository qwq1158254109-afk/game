using UnityEngine;

namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        private bool TryBeginCampusCommerce(MapInteractionTarget target)
        {
            var s=ResolveSessionState();
            if(!CampusWeekEconomy.IsWeek(s) || target==null) return false;
            bool library=target.interactionId=="library_librarian";
            string notice=null;
            if(target.interactionId=="shop_capsule_gacha") notice=CampusWeekEconomy.CapsuleClosed;
            else if(!library && target.interactionId!="action_shop_browse_goods") return false;
            else if(!CampusWeekEconomy.IsOpen(s)) notice=library?"管理员放学后在柜台。":"小卖部放学后营业。";
            if(notice==null)
            {
                CreateShopUiIfNeeded();
                if(shopView!=null)
                {
                    shopView.theme=theme;
                    shopView.Configure(s,FindAnyObjectByType<FullscreenMapHudView>(),library);
                    shopView.SetCloseCallback(null);
                    shopView.Show();
                    // Configure after Show: a pre-bound callback changes the modal's input handoff.
                    if (target.npc && shopView.panelRoot && shopView.panelRoot.activeInHierarchy)
                    {
                        int day = CampusWeekV2.Day(s);
                        var session = GameApplicationRuntime.CurrentRuntimeSessionId;
                        int Sold(string id) => s.HasStoryFlag(CampusWeekEconomy.SaleKey(id, day)) ? 1 : 0;
                        int CountSales() => library ? Sold(CampusWeekEconomy.Workbook) :
                            Sold(CampusWeekEconomy.Snack) + Sold(CampusWeekEconomy.Bookmark) + Sold(CampusWeekEconomy.PencilCase);
                        int previous = CountSales();
                        shopView.SetCloseCallback(() =>
                        {
                            if (this && target && session == GameApplicationRuntime.CurrentRuntimeSessionId
                                && ReferenceEquals(s, ResolveSessionState()) && CampusWeekV2.Day(s) == day
                                && CountSales() > previous)
                                NpcReaction.Show(target, NpcReaction.Face.Thanks);
                        });
                    }
                    return true;
                }
                notice="货架暂时打不开，没有扣钱。";
            }
            promptHoldUntil=Time.unscaledTime+3f;
            ShowPrompt(notice);
            return true;
        }
    }
}
