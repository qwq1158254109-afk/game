namespace StudentGrowth
{
    // A single tangible page made at the desk, not a store item or a combat card.
    public static class CampusWeekPocketNote
    {
        public const string ItemId = "week_pocket_note";
        public const string Written = "campus_week_pocket_note_written";
        public const string ReadBeforeClass = "campus_week_pocket_note_read_before_class";
        public const string WroteAfterClass = "campus_week_pocket_note_wrote_after_class";
        private const string WrittenDay = "campus_week_pocket_note_written_day_";

        static bool Live(GameSessionState s) => CampusWeekV2.IsActive(s) && s.HasStoryFlag(CampusWeekV2.Prologue)
            && !CampusWeekV2.IsComplete(s) && !s.BattleFlow.BlocksSave && s.playerState != null;

        public static bool CanWrite(GameSessionState s) => Live(s) && CampusWeekV2.Day(s) < 5
            && CampusWeekV2.Moment(s) == TimePeriod.Evening && s.HasStoryFlag("campus_week_v2_found_desk")
            && CampusWeekEconomy.OwnsWorkbook(s) && !s.HasStoryFlag(Written);

        public static int WritingCost(GameSessionState s, int day) => 8 - CampusWeekEconomy.DeskEnergyDiscount(s, day);

        public static bool TryWrite(GameSessionState s, int day, out string result)
        {
            if (!CanWrite(s) || day != CampusWeekV2.Day(s)) { result = "今天不能再写这张提示条。"; return false; }
            var note = CampusWeekEconomy.Load(ItemId);
            if (note == null) { result = "没找到提示条，没有消耗行动。"; return false; }
            int cost = WritingCost(s, day);
            int beforeEnergy = s.playerState.energy, beforeMath = s.playerState.math;
            bool success = CampusWeekV2.TryUseBlock(s, day, TimePeriod.Evening, v =>
            {
                v.playerState.AddStat(PlayerStatKey.Energy, -cost);
                v.playerState.AddStat(PlayerStatKey.Math, 1);
                CampusWeekEconomy.MarkDeskUsed(v, day);
                v.itemInventory.AddItem(note);
                v.SetStoryFlag(Written);
                v.SetStoryFlag(WrittenDay + day);
            }, out result);
            if (!success) return false;
            GameToastView.ShowItem(note, s);
            result = "「先看问的是一共，还是多几个。」你折起纸条，背面留白，装进书包。精力 −"
                + (beforeEnergy - s.playerState.energy) + "，数学 +" + (s.playerState.math - beforeMath)
                + "。明天起，在背包中使用。";
            return true;
        }

        public static string UseBlock(GameSessionState s)
        {
            if (!Live(s) || !s.HasStoryFlag(Written)) return "当前不能使用";
            if (s.HasStoryFlag(ReadBeforeClass) || s.HasStoryFlag(WroteAfterClass)) return "已经用过";
            int today = CampusWeekV2.Day(s);
            bool priorDay = false;
            for (int d = 1; d < today; d++) priorDay |= s.HasStoryFlag(WrittenDay + d);
            if (!priorDay) return "明天起可以用";
            switch (CampusWeekV2.Moment(s))
            {
                case TimePeriod.Morning: return s.playerState.pressure > 0 ? null : "压力已是 0";
                case TimePeriod.Afternoon: return s.playerState.confidence < 100 ? null : "自信已满";
                default: return "早晨或放学可用";
            }
        }

        public static bool TryUse(GameSessionState s, ItemData item, out string text)
        {
            if (item == null || item.itemId != ItemId || item != CampusWeekEconomy.Load(ItemId)
                || InventoryModel.CountOf(s, item) < 1) { text = "书包里没有自写提示条。"; return false; }
            var blocked = UseBlock(s);
            if (blocked != null) { text = blocked + "，提示条留在书包。"; return false; }
            if (!s.itemInventory.RemoveItem(item)) { text = "没有可用的提示条。"; return false; }
            if (CampusWeekV2.Moment(s) == TimePeriod.Morning)
            {
                int before = s.playerState.pressure;
                s.playerState.AddStat(PlayerStatKey.Pressure, -4);
                s.SetStoryFlag(ReadBeforeClass);
                text = "你读了一遍先前写下的问法，收起纸条。压力 −" + (before - s.playerState.pressure) + "，不占行动。";
            }
            else
            {
                int before = s.playerState.confidence;
                s.playerState.AddStat(PlayerStatKey.Confidence, 2);
                s.SetStoryFlag(WroteAfterClass);
                text = "你在背面记下今天自己做对的一步。自信 +" + (s.playerState.confidence - before) + "，不占行动。";
            }
            return true;
        }
    }
}
