namespace StudentGrowth
{
    public static partial class SummerStory
    {
        // The old bike can be fixed before the picnic, or brought back on a later day.
        // A failed appointment is history, not a lock on the remaining summer.
        internal static bool RepairWindow(SummerStoryState t) =>
            !OldPicnic(t) && (t.day == 4 || t.day == 6) && t.minuteOfDay <= 16 * 60;

        public static bool DryStreet(SummerStoryState t) =>
            t != null && t.day >= 4 && t.day <= 7 && t.minuteOfDay >= 8 * 60 &&
            t.minuteOfDay < 18 * 60 && (t.day != 5 || t.sundaySky == "clear");

        public static bool CanRideStreet(SummerStoryState t, float x, float y) =>
            DryStreet(t) && t.wheelFixed && t.rideLearned && !t.outdoor &&
            x >= 300 && x <= 675 && y >= 286 && y <= 311;

        static (string, string) Lesson(SummerStoryState t) =>
            !t.rideLearned && t.wheelFixed && DryStreet(t) ?
            ("rideLesson", "让爸爸扶住后座，我来踩") : default;

        static SummerStoryBeat LearnRide(SummerStoryState t)
        {
            if (!DryStreet(t) || !t.wheelFixed) return Say("爸爸", "「等道儿干了再骑。」");
            t.rideLearned = true;
            return Say("爸爸", "我不告诉你什么时候松的。你刚才都骑过那道门了！再来一趟？");
        }

        static SummerStoryBeat RepairVisit(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (c == "wipeOil") return Say("爸爸", "拿这面。另一面刚擦了链子。他把抹布搭到我手边，自己先扶稳车把。");
            if (c == "watchRepair")
            {
                t.wheelFixed = t.watchedWheelRepair = true;
                if (t.day == 4 && t.ridePromise) t.dadSentWord = true;
                return Say("爸爸", "他慢慢转了一圈，用手指把一块黑胶往外拨了拨。我抱着膝盖看着。再转的时候，棚里只剩链条在响。", Lesson(t));
            }
            if (c == "leaveRepairToDad")
            {
                t.repairByDadDay = t.day;
                return Say("爸爸", "行，你去玩。扳手给我留着就成。");
            }
            if (t.repairByDadDay == t.day && !t.wheelFixed)
                return Say("车棚", "他还在棚里。工具摊在地上，修好没有还看不出来。", ("watchRepair", "留下来看看"), ("later", "不打扰他"));
            if (t.wheelFixed)
                return Say("车棚", t.rideLearned ? "车轮一点也不蹭了。爸爸叮嘱我：「拐弯先下来。」" :
                    DryStreet(t) ? "爸爸拍了拍后座。「这回道儿干了，敢不敢试？」" :
                    "「车修好了。等天亮、路干了，我扶你一段。」", Lesson(t));
            if (c == "adjustWheel")
            {
                t.repairDay = t.day;
                // A Saturday repair replaces Sunday's trial, not a second invitation.
                if (t.day == 4 && t.ridePromise) t.dadSentWord = true;
            }
            if (t.repairDay == t.day)
            {
                if (c == "check")
                {
                    t.wheelFixed = t.fixedWheelTogether = true;
                    SummerChallenge.Learn(s, "split", "铃按住了，响声还在。再转一圈，原来轮圈擦着刹车皮。");
                    return Say("爸爸", "铃不响了。可每转一圈，刹车皮就擦过轮圈一下。我指给爸爸看。他松开螺帽，往外挪了一点。再转，安静了。",
                        Lesson(t), ("later", "我还想再听听这只铃"));
                }
                return Say("爸爸", "他倒架着车。车铃和后轮一齐响。「你听，是哪儿在蹭？」",
                    ("check", "先按住铃，再转一圈后轮"), ("watchRepair", "蹲在旁边，看爸爸自己调"), ("wipeOil", "「我手上都是油，先去洗一下。」"));
            }
            if (!RepairWindow(t)) return Say("车棚", "工具箱上了锁，轮子靠着墙。");
            return Say("爸爸", t.ridePlanDay == t.day ? "「我把扳手带来啦。扶着，看我倒过来。」" :
                t.day == 4 || !(t.earlyRide || t.ridePromise || t.dadAtShed) ? "爸爸刚下班，工具箱还没收。「今天正好有空。要不现在就找找哪儿在蹭？」" :
                "「上回咱俩没修成。今天窗外晾的衣裳都干透了，正好试试。」",
                ("adjustWheel", "我来扶车，一起找响声"), ("watchRepair", "坐在车棚里看爸爸修"), ("leaveRepairToDad", "「你先修，我想出去玩。」"), ("later", "我还没想好"));
        }
    }
}
