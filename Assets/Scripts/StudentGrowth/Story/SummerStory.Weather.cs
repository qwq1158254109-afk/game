using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    public sealed partial class SummerStoryState
    {
        // Empty is a pre-1.4 save, including any unfinished six-slot rain_team board.
        // The older "rain" string still describes an afternoon commitment, NOT the weather.
        public string sundaySky = "";
        public bool picnicPostponed, seatWaited, paperPinned, pageBlown, satByComic, readInShade;
        public bool benchUsedFeature, benchUsedTeam, learnedRainCare;
        [NonSerialized] internal bool nearPaper;
    }

    public static partial class SummerStory
    {
        const int Noon = 12 * 60, RainClears = 17 * 60;

        // Roll once at new-game creation, never on entering a scene, changing plans or loading.
        public static void RollForecast(SummerStoryState t)
        {
            if (t == null || !string.IsNullOrEmpty(t.sundaySky)) return;
            switch (Guid.NewGuid().ToByteArray()[0] % 4)
            {
                case 0: t.sundaySky = "clear"; break;
                case 1: t.sundaySky = "wind"; break;
                case 2: t.sundaySky = "storm"; break;
                default: t.sundaySky = "shower"; break;
            }
        }

        static bool OldPicnic(SummerStoryState t) => string.IsNullOrEmpty(t.sundaySky);
        public static bool ForecastWet(SummerStoryState t) =>
            t != null && (OldPicnic(t) || t.sundaySky == "shower" || t.sundaySky == "storm");

        public static bool IsWet(SummerStoryState t)
        {
            if (t == null || t.day != 5 || !ForecastWet(t)) return false;
            if (OldPicnic(t)) return !string.IsNullOrEmpty(t.rain) && t.rain != "skip";
            return t.minuteOfDay >= Noon && t.minuteOfDay < RainClears;
        }

        // New forecasts only: don't invent a severe-weather closure in a legacy save.
        public static bool SlopeClosed(SummerStoryState t) => t != null &&
            t.sundaySky == "storm" && IsWet(t);
        public static bool StoreClosed(SummerStoryState t)
        {
            if (t == null || t.day < 1 || t.day > 7) return true;
            int minute = t.minuteOfDay > 0 ? t.minuteOfDay : StartTime(t);
            return minute < 8 * 60 || minute >= 20 * 60;
        }
        public static bool ButtonExposed(SummerStoryState t) => t != null && t.day <= 7 &&
            !t.collectedButton && !t.buttonReturned &&
            (OldPicnic(t) ? !string.IsNullOrEmpty(t.rain) && t.rain != "skip" : ForecastWet(t)) &&
            (t.day == 5 && t.minuteOfDay >= RainClears || t.day > 5);
        internal const string ShutterNote = "已经打烊啦。门边的小木牌写着：早上八点开门，晚上八点收摊。";

        public static string SkyLabel(SummerStoryState t)
        {
            if (t == null || t.day != 5) return "";
            if (t.sundaySky == "wind") return "大风";
            if (t.sundaySky == "clear") return "晴";
            if (IsWet(t)) return t.sundaySky == "storm" ? "大雨" : "阵雨";
            if (t.minuteOfDay >= RainClears) return "雨歇";
            return t.sundaySky == "storm" ? "午后大雨" : "午后有雨";
        }

        static bool BeforeLunch(SummerStoryState t) => OldPicnic(t) || t.minuteOfDay < Noon;
        static bool LunchClosed(SummerStoryState t) => !OldPicnic(t) && t.minuteOfDay > LastLunch;

        // The people and props share the world's timetable, not the child's invitation flag.
        // A committed participant still gets the existing conversation/photo finish.
        internal static bool PicnicVisible(SummerStoryState t) =>
            GroupAtPicnic(t) || t != null && t.day == 5 && t.rain == "picnic" &&
            !t.picnicPostponed && !t.indoorMeal && !t.leftEarly &&
            (!t.attendedMeal || t.minuteOfDay < RainClears || t.cameraAtMeal && !t.photoTaken);

        static bool CanPrepare(SummerStoryState t) =>
            t.invited && !t.picnicPostponed && BeforeLunch(t) &&
            (t.prepared && !t.bagged || ForecastWet(t) && t.sundaySky != "storm" && !t.covered);

        public static string SundayGlance(SummerStoryState t)
        {
            if (t == null || t.day != 5) return "";
            if (UnfinishedMeal(t)) return "长凳两头还在进水";
            if (t.indoorMeal && !t.shadowRabbit && !t.indoorPose) return "隔壁的台灯亮着";
            if (t.rain == "bike" && !t.wheelFixed) return "车轮转起来有点响";
            if (!string.IsNullOrEmpty(t.rain) || LunchClosed(t)) return "";
            if (t.prepared && !t.bagged && CanPrepare(t)) return "说好午前帮她装袋";
            if (!t.picnicPostponed && t.bringCloth && !t.delivered)
                return t.sundaySky == "storm" ? t.stormHostAgreed ? "她说桌布可以送进屋" : "桌布还没送，先问她在哪儿接" : "桌布还没送到长廊";
            if (!t.picnicPostponed && t.joinedPlan && !t.sentWord)
                return t.sundaySky == "storm" ? "和她商量换个地方吃饭" : "长廊给我留着座";
            return t.ridePromise && !t.dadSentWord ? "和爸爸约在车棚" : "";
        }

        public static string SundayHint(SummerStoryState t)
        {
            if (t == null || t.day != 5) return "";
            if (UnfinishedMeal(t)) return t.movedBook || t.movedParcel ? "刚把东西挪到干处。要留下吃饭吗？" : "大家都进了长廊。长凳两头在进水";
            if (t.indoorMeal && !t.stormRoomVisited && !t.indoorPose && !t.shadowRabbit) return "长廊旁的屋里，可以拿手指变个影子";
            if (t.rain == "bike" && !t.wheelGame) return t.wheelFixed ? "气门嘴能停在十二点吗？" : "车棚里，轮子每转一圈就响一声";
            if (t.rain == "home") return IsWet(t) ? "在书桌边试飞，或听窗外的雨" : "书桌边还有一架飞机，也可以歇一会儿";
            if (t.leftEarly) return "我先离了席。回去也赶不上那顿饭了";
            if (t.cameraAtMeal && !t.photoTaken) return "她在长廊摆好了相机。要入镜吗？";
            if (!string.IsNullOrEmpty(t.rain)) return "下午的事告一段落。还想去哪里走走？";
            if (CanEnterStormRoom(t)) return t.carriedPicnicCloth ? "她同意在屋里接桌布，不用留下吃饭" : "她说可以进屋。也可以不留座";
            if (LunchClosed(t)) return t.invited && !t.picnicPostponed ? "已经过了入席的时候。今天还有自己的时间" : "还可以在附近转一圈";
            if (t.invited && !t.picnicPostponed && !t.sentWord)
            {
                if (t.sundaySky == "storm") return "长廊碰头，和她商量进屋或改天。下午两点前";
                if (t.bringCloth && !t.delivered) return "桌布交到长廊就能走，不用留下吃饭";
                if (t.sundaySky == "wind" && BeforeLunch(t) && !t.paperPinned) return "午前能去长廊帮忙压住纸，吃不吃饭另说";
                return t.ridePromise && !t.dadSentWord ? "两点过后就不再入席，到四点才收桌。要陪爸爸试车，记得跟她说一声" : "两点过后就不再入席，到四点才收桌。要走也能先跟她说一声";
            }
            if (t.ridePromise && !t.dadSentWord) return "下午两点前，和爸爸约在车棚。改变主意也能告诉他";
            return t.picnicPostponed ? "和她商量好了，改天再吃。今天可以另作打算" : "想去街上走走，或在家过个下午？";
        }

        public static void SettleSunday(SummerStoryState t)
        {
            if (t == null || t.day != 5) return;
            t.groupPicnicHeld = !t.picnicPostponed;
            t.seatWaited = t.invited && t.joinedPlan && !t.sentWord && !t.picnicPostponed &&
                !t.leftEarly && !t.attendedMeal;
        }

        public static string SundayRecord(SummerStoryState t)
        {
            if (t == null || t.day < 5) return "";
            string own = PersonalSundayRecord(t), observed = WitnessRecord(t);
            return own.Length == 0 ? observed : observed.Length == 0 ? own : own + "\n" + observed;
        }

        static string PersonalSundayRecord(SummerStoryState t)
        {
            if (t.picnicPostponed) return "跟她约好改天吃，没有冒雨开席。";
            if (t.leftEarly) return "到过长廊，没等饭吃完就先走了。";
            if (t.seatWaited) return t.stormRoomVisited ? "我到过她家，没坐下，也没跟她说一声。" : "答应了留座，我没去，也没告诉她。";
            if (t.indoorMeal) return t.shadowRabbit ? "饭桌旁，墙上的兔子耳朵特别长。" : "大伙把饭桌挪进屋里，面包没湿。";
            if (t.attendedMeal)
            {
                if (t.sawLatch) return "他说扔了算了，她的饭盒怎么也扣不上。";
                if (t.wetLunch) return "护住了漫画，纸包还是进了水。";
                if (t.wetComic) return "护住了饭盒，漫画粘了两页。";
                if (t.pageBlown) return "那张画被风卷到柱子边，捡回来多了一个折角。";
                if (t.paperPinned) return "我早到一步，把画压在了饭盒底下。";
                if (t.satByComic) return "坐在画漫画的同学旁边，他给我看了下一格。";
                return ForecastWet(t) ? "饭盒和漫画都保住了。" : "长廊里吃过一顿午饭，连面包屑也分给了麻雀。";
            }
            if (t.sentWord) return t.delivered ? "桌布送到了，也说过不用留座。" : "当面说过不留座。";
            if (t.delivered) return "只送了桌布，没留下吃饭。";
            if (t.dadAtShed) return t.fixedWheelTogether ? "和爸爸找到了刮轮子的那一处。" : t.watchedWheelRepair ? "我在旁边看爸爸把刹车皮调开。" : "和爸爸一起去了车棚。";
            if (t.readInShade) return "窗边读了半本书。";
            return "";
        }

        public static void AddWeatherPages(SummerStoryState t, List<string> lines)
        {
            if (t == null || t.day < 5 || lines == null) return;
            if (t.picnicPostponed) lines.Add("雷一响，我们就商量好了，饭留到改天再吃。");
            if (t.readInShade) lines.Add("一片树影从书的左边爬到了右边。我才看完半本。");
            if (t.attendedMeal && !ForecastWet(t)) lines.Add(SundayRecord(t));
            if (t.attendedMeal && t.wetComic) lines.Add("我把面包举得很高。他的漫画有两页贴在一起，得一点一点揭。");
            if (t.attendedMeal && t.benchUsedFeature && t.benchUsedTeam) lines.Add("水顺着木纹往下跑，我俩一人一头，赶在它前面。");
            if (t.delivered && !t.attendedMeal && !t.leftEarly && !t.picnicPostponed) lines.Add("我送去了桌布。后来他们吃了什么，我就不知道了。");
        }

        static SummerStoryBeat SeatOffer(SummerStoryState t)
        {
            if (PicnicClock(t) < Noon && !OldPicnic(t) && t.sundaySky != "storm")
                return Say(Neighbor, "还没到正午呢。饭盒先别开，当心落灰。",
                    ("waitNoon", "等到正午（12:00）"), t.sundaySky == "wind" && !t.paperPinned ? ("pinPage", "用饭盒压住画纸") : default, ("later", "先做自己的事"));
            if (t.sundaySky == "storm") return StormPorch(t);
            if (!ForecastWet(t))
            {
                bool wind = t.sundaySky == "wind";
                return Say(Neighbor, (wind ? t.paperPinned ? "饭盒压住纸角，风再大也掀不动。" :
                    BeforeLunch(t) ? "一阵风把画纸掀起来。饭盒还没打开，正好压一压。" : "风卷着画纸贴在柱子上。" :
                    "「我给你匀半块凳子。坐这儿能见着麻雀。」") + RainWarning(t, "picnic"),
                    ("sit", "坐在她旁边，分面包"), t.metComic ? ("nearPaper", "挪到画本那头，看看下一格") :
                    ("nearPaper", "问问画漫画的同学，能挨着坐吗"),
                    wind && BeforeLunch(t) && !t.paperPinned ? ("pinPage", "先用饭盒压住画纸") : default, ("later", "先不定"));
            }
            return Say(Neighbor, "「留下一起吃吗？」" + RainWarning(t, "picnic") +
                (!t.delivered ? "她把报纸摊在长凳上。" : "") +
                (PhotographerAtShelter(t) ? "她们在试定时器。" : ""),
                ("sit", InterruptedLunch(t) ? "先过去帮忙" : "留下吃面包"), t.indoorsOffered ? ("indoor", "去她家腾好的桌边吃") : default,
                ("later", "不急着开席"));
        }

        static SummerStoryBeat DryLunch(SummerStoryState t)
        {
            t.attendedMeal = true;
            t.pageBlown = t.sundaySky == "wind" && !t.paperPinned;
            string first = t.pageBlown ? "他从柱子旁捡回画纸，折起的角恰好是一顶帽子。" :
                t.paperPinned ? "「饭盒压得住，吃空了就不行啦。」他赶紧拿鞋尖抵住纸角。" : "";
            return AfterLunch(t, first + (t.satByComic ? "我凑到他旁边。下一格里，麻雀叼着比头还大的面包。" :
                "她掰开面包，大的一半塞进我手里。凳子底下的麻雀也分到了几粒屑。"));
        }

        // A preview does not spend a card. At commitment we check the learned collection,
        // not the six-slot formal deck. Used methods survive leaving the menu or saving.
        static SummerStoryBeat WetMethods(GameSessionState s, string c)
        {
            var t = s.summerStory;
            bool look = !t.benchUsedFeature && SummerChallenge.Knows(s, "feature");
            bool team = t.teamReady && !t.benchUsedTeam && SummerChallenge.Knows(s, "team");
            if (c == "together")
                return Say("长凳两头", "木纹里全是水。看清它往哪走，才能叫人帮对地方。" +
                    (team ? "她刚空出手，正等我喊她。" : ""),
                    look ? ("seeFlow", "抓住特征 · 看水顺哪条缝流") : default,
                    team ? ("callHer", "分工合作 · 请她去长凳另一头") : default,
                    look && team ? ("bothEnds", "看清水路，再一人护一头") : default, ("later", "先不出手"));
            bool useLook = c == "seeFlow" || c == "bothEnds";
            bool useTeam = c == "callHer" || c == "bothEnds";
            string[] methods = useLook && useTeam ? new[] { "feature", "team" } : useLook ? new[] { "feature" } : new[] { "team" };
            if (!UnfinishedMeal(t) || t.movedBook || t.movedParcel || useLook && !look || useTeam && !team ||
                !CommitExploration(s, "sunday_bench", methods)) return Say(Child, "这一步已经做过了。");
            t.benchUsedFeature |= useLook;
            t.benchUsedTeam |= useTeam;
            if (t.benchUsedFeature && t.benchUsedTeam) return AtBench(t, "rain_both");
            return WetBench(s);
        }

        static SummerStoryBeat WetBench(GameSessionState s)
        {
            var t = s.summerStory;
            string flow = t.benchUsedFeature ? "水沿两道木纹分叉，一路往书脊去，一路直奔纸包底下。" :
                t.benchUsedTeam ? "她绕到了另一头。「指给我看，水往哪边淌？」" :
                "水沿长凳往两头淌，这头是他的漫画，那头是她早上做的三明治。";
            bool more = OldPicnic(t) ? t.teamReady && SummerChallenge.Equipped(s, "team") :
                !t.benchUsedFeature && SummerChallenge.Knows(s, "feature") ||
                !t.benchUsedTeam && t.teamReady && SummerChallenge.Knows(s, "team");
            return Say("长廊下", "都躲进檐下了。" + (t.athleteAtMeal ? "抱球的男孩也跑来了。" : "") +
                (t.cameraAtMeal ? "她把相机藏进怀里。" : "") + flow,
                ("saveLunch", "先抱走纸包"), ("saveBook", "先挪开漫画"),
                more ? ("together", OldPicnic(t) ? "问她能不能一起护住两头" : "看看能用的办法") : default, ("early", "现在离席"));
        }
    }
}
