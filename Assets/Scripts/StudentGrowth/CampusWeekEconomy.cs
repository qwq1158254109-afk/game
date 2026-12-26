using UnityEngine;

namespace StudentGrowth
{
    // One real transaction: validate first, settle together, never advance time.
    public static class CampusWeekEconomy
    {
        public const string Workbook="week_workbook", Snack="week_snack", Bookmark="week_bookmark", PencilCase="week_pencil_case";
        public const string PencilCaseEnabled="campus_week_pencil_case_enabled", GiftAccepted="campus_week_bookmark_gifted";
        public const string CapsuleClosed="本周扭蛋机停用。卡牌来自你实际参与的事情，不会扣钱。";
        public static bool IsWeek(GameSessionState s) => s != null && s.HasStoryFlag("campus_week_v2");
        public static ItemData Load(string id) => Resources.Load<CampusSupplyData>("StudentGrowth/CampusSupplies/" + id);
        public static bool IsSupply(string id) => id==Workbook || id==Snack || id==Bookmark || id==PencilCase;
        public static bool IsOpen(GameSessionState s) => IsWeek(s) && CampusWeekV2.IsFreeBlock(s) && CampusWeekV2.Moment(s)==TimePeriod.Afternoon;
        // This is the original successful sale key, including the day for a snack.
        internal static string SaleKey(string id,int day) => "campus_week_sold_"+id+(id==Snack ? "_d"+day : "");
        private static string Sold(GameSessionState s,string id) => SaleKey(id,CampusWeekV2.Day(s));
        private static ItemData Owned(GameSessionState s,string id) => s?.itemInventory?.ownedItems?.Find(i=>i!=null && i.itemId==id);
        public static bool OwnsWorkbook(GameSessionState s) => IsWeek(s) && Owned(s,Workbook)!=null;
        public static string BlockReason(GameSessionState s, ItemData item, bool library)
        {
            if (!IsWeek(s) || s.playerState==null || s.itemInventory?.ownedItems==null) return "当前存档不可交易";
            if (item==null || !IsSupply(item.itemId) || item!=Load(item.itemId)) return "本周货架没有这件商品";
            if ((item.itemId==Workbook)!=library) return library?"这里仅提供练习册":"请去图书馆购买";
            if (!IsOpen(s)) return "放学后营业";
            if (s.HasStoryFlag(Sold(s,item.itemId))) return item.itemId==Snack?"今天已买过":"本周已买过";
            if (s.playerState.money<item.price) return "余额不足";
            if (item.itemId==Snack && s.playerState.energy>=s.playerState.maxEnergy) return "精力已满，不必购买";
            return null;
        }
        public static ShopPurchaseResult Buy(GameSessionState s, ItemData item, bool library)
        {
            int balance=s?.playerState?.money??0;
            var r=new ShopPurchaseResult {item=item,price=item!=null?item.price:0,moneyBefore=balance,moneyAfter=balance};
            string blocked=BlockReason(s,item,library);
            if (blocked!=null) { r.message=blocked; return r; }
            int energy=s.playerState.energy;
            s.playerState.AddStat(PlayerStatKey.Money,-item.price);
            s.SetStoryFlag(Sold(s,item.itemId));
            if(item.itemId==Snack) {
                s.playerState.AddStat(PlayerStatKey.Energy,10);
                r.message="吃掉小点心：精力 +"+(s.playerState.energy-energy);
            } else {
                s.itemInventory.AddItem(item);
                GameToastView.ShowItem(item, s);
                r.message=item.displayName+"已放进背包。"+item.description;
            }
            r.moneyAfter=s.playerState.money; r.success=true;
            s.SetStoryFlag(Sold(s,item.itemId)+"_paid_"+(r.moneyBefore-r.moneyAfter));
            r.message+=" ｜ 支付 ¥"+item.price+"，余 ¥"+r.moneyAfter;
            return r;
        }
        public static bool TryEnablePencilCase(GameSessionState s,out string text)
        {
            if (!IsWeek(s)||Owned(s,PencilCase)==null) {text="背包里没有文具收纳袋。";return false;}
            if (s.HasStoryFlag(PencilCaseEnabled)) {text="收纳袋已经启用。";return false;}
            s.SetStoryFlag(PencilCaseEnabled); text="已整理文具。每天第一次书桌练习少耗 2 精力。";return true;
        }
        private static string DeskFlag(int day) => "campus_week_desk_used_d"+day;
        public static int DeskEnergyDiscount(GameSessionState s,int day) =>
            IsWeek(s)&&Owned(s,PencilCase)!=null&&s.HasStoryFlag(PencilCaseEnabled)&&!s.HasStoryFlag(DeskFlag(day))?2:0;
        public static void MarkDeskUsed(GameSessionState s,int day){if(IsWeek(s))s.SetStoryFlag(DeskFlag(day));}
        public static bool TryGiftBookmark(GameSessionState s,bool peerAvailable,bool unresolvedPromise,out string text)
        {
            var item=Owned(s,Bookmark);
            if(!IsWeek(s)||item==null){text="背包里没有书签。";return false;}
            if(!peerAvailable){text="阿禾现在没空，书签还在背包里。";return false;}
            if(unresolvedPromise){text="阿禾轻轻摇头。先把上回没来的事情说清楚吧。书签留在背包。";return false;}
            if(s.HasStoryFlag(GiftAccepted)){text="这周已经送过书签了。";return false;}
            s.itemInventory.RemoveItem(item); s.SetStoryFlag(GiftAccepted);
            text="阿禾把书签夹进读到的那一页：「刚好，我总忘记折到哪儿。」阿禾记住了你的心意。";return true;
        }
    }
}
