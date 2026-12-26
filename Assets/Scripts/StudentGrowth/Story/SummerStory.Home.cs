using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        internal static bool HasPlane(GameSessionState s) =>
            s.HasStoryFlag(SummerHomeOpening.Read) && !s.summerStory.gaveBackPlane && !s.summerStory.buriedPlane
            && !s.summerStory.pendingPlane && !s.summerStory.deliveredPlane;

        static SummerStoryBeat Leave(GameSessionState s, bool read)
        {
            var t = s.summerStory;
            AdoptPreviousHomeReturn(t);
            if (t.day == 1 && !s.HasStoryFlag(SummerHomeOpening.Read) && !s.HasStoryFlag(SummerHomeOpening.PassedBy))
            {
                t.planeLeftAtHome = !read;
                s.SetStoryFlag(read ? SummerHomeOpening.Read : SummerHomeOpening.PassedBy);
            }
            t.wentOut = t.inStreet = true;
            t.outsideDay = t.day;
            return Go(t, "park");
        }

        // A player can come back through the existing world map, not only the footpath.
        // Record only *arrived* locations; opening or cancelling travel changes no promises.
        internal static string Arrived(SummerStoryState t, string location, bool carryingOriginal = false)
        {
            if (t == null || t.day < 1 || t.day > 7) return null;
            AdoptPreviousHomeReturn(t);
            if (location == "location_home")
            {
                OnReturn(t);
                string greeting = t.homeReturn?.day == t.day ? t.pendingDoorGreeting : null;
                t.pendingDoorGreeting = null; // Do not replay on load, moving rooms or reopening a door.
                return greeting;
            }
            if (location != "location_park" && location != "location_shop" && location != CampusSchoolWalk.SchoolId) return null;
            t.pendingDoorGreeting = null;
            t.wentOut = t.inStreet = true;
            t.outsideDay = t.day;
            if (location == "location_park" && !t.outdoor)
            {
                t.streetSeen = true;
                if (t.day == 1 && !t.sawNeighborAtDoor)
                {
                    t.sawNeighborAtDoor = true;
                    if (t.windowWaitUntil > 0) return t.minuteOfDay <= t.windowWaitUntil
                        ? "隔壁女孩从树底下探出头：「这儿！我给你留着这块阴凉呢。」"
                        : "树底下只剩一圈斑斑点点的影子。她说过只等一刻钟。";
                    if (t.windowStayed) return "隔壁女孩看我一眼：「咦，你也出来了？」";
                    if (!t.spokeNeighbor && !t.gaveBackPlane) return t.planeLeftAtHome ?
                        "隔壁女孩还在找楼上的窗：「你出来啦？我那架飞机飞你家了。」" :
                        carryingOriginal ? "隔壁女孩看见我手里的机翼：「在你这儿啊！我还盯着窗呢。」" : "隔壁女孩朝我点点头，抬手挡了一下树缝里的太阳。";
                }
            }
            return null;
        }

        static void OnReturn(SummerStoryState t)
        {
            if (!t.inStreet || t.outsideDay != t.day) return;
            t.inStreet = false;
            var visit = t.homeReturn;
            if (visit == null || visit.day != t.day)
                visit = t.homeReturn = new SummerStoryState.DailyHomeReturn
                {
                    day = t.day, openingDebt = t.lateReturns, previouslyKept = t.keptPromise
                };

            var oldResult = visit.result;
            int agreed = HomeDeadline(t);
            bool overdue = t.minuteOfDay > agreed;
            t.shelteredLate = overdue && HasShelterExcuse(t, agreed);
            t.lateHome = overdue && !t.shelteredLate;
            bool kept = !overdue && t.reportedDay == t.day;
            visit.result = t.lateHome ? SummerStoryState.HomeResult.Late :
                t.shelteredLate ? SummerStoryState.HomeResult.Sheltered :
                kept ? SummerStoryState.HomeResult.Kept : SummerStoryState.HomeResult.OnTime;

            // Show the reaction now, but replace (never add to) today's evaluation.
            // Shelter excuses the delay; it doesn't erase an unrelated earlier late day.
            t.lateReturns = Math.Max(0, visit.openingDebt +
                (t.lateHome ? 1 : kept && !visit.legacyCreditAlreadyIncluded ? -1 : 0));
            t.keptPromise = visit.previouslyKept || kept;
            if (visit.result != oldResult) t.pendingDoorGreeting = HomeVoice(t);
        }

        static SummerStoryBeat AtHome(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            bool first = t.day == 1 && !s.HasStoryFlag(SummerHomeOpening.Read) && !s.HasStoryFlag(SummerHomeOpening.PassedBy);
            if (id == Door)
            {
                if (first && c == "") return Say("院门口", "从客厅往回看，那架飞机还在拖鞋边。楼下响了两声车铃。",
                    ("out", "直接出门，飞机留在家"), ("readOut", "回书桌捡起那架飞机"), ("later", "先不出门"));
                if (c == "readOut")
                {
                    s.SetStoryFlag(SummerHomeOpening.Read);
                    t.planeLeftAtHome = false;
                    return Say(Child, "我把翘起来的机翼压好，夹在手边。", ("out", "带上飞机出门"), ("later", "先留下"));
                }
                return Leave(s, false);
            }
            bool planeAvailable = t.day == 1 && !s.HasStoryFlag(SummerHomeOpening.Read) && (first || t.planeLeftAtHome);
            if (c == "read" && planeAvailable)
            {
                s.SetStoryFlag(SummerHomeOpening.Read);
                t.planeLeftAtHome = false;
                if (t.wentOut) return Say(Child, "它还卡在拖鞋边，还是刚才那架。我捡起来，把机翼掸干净。", ("keep", "夹进作文本"), ("out", "带着它出门"));
                return Say("纸飞机", "我把它从拖鞋上拿起来。窗框外，有只手正在挥。",
                    ("neighbor", "朝窗下说：「差点就进我鞋里了。」"), ("toss", "站远点，我把飞机扔给你"),
                    ("keep", "不出声，夹进作文本"), ("followBell", "带上飞机，循着车铃出门"));
            }
            if (c == "sayLine")
                return Say(Neighbor, "才一行？那你念给我听。", ("sayOpening", "「今年暑假，我过得非常开心。」"), ("later", "先不念了"));
            if (c == "sayOpening")
            {
                t.essayHeardDownstairs = true;
                return Say(Neighbor, "今天才第一天。", ("askDate", "「那你写了多少？」"), ("later", "我把本子合上"));
            }
            if (c == "askDate")
                return Say(Neighbor, "我写到七月。几号来着？", ("inviteWindow", "把本子转过去给她看"), ("later", "先做点别的"));
            if (c == "inviteWindow")
            {
                t.windowInvited = true;
                return WindowInvitation(t);
            }
            if (c == "promiseWindow")
            {
                t.windowWaitUntil = t.minuteOfDay + 15;
                return Say(Neighbor, "我在树底下等一刻钟，再不下来我就先走啦。", ("out", "现在出门"), ("later", "先把桌上的东西收好"));
            }
            if (c.StartsWith("air", StringComparison.Ordinal)) return Airport(s, c);
            if (c.StartsWith("rain", StringComparison.Ordinal)) return RainHome(s, c);
            if (c.StartsWith("end", StringComparison.Ordinal)) return LastDays(s, c);
            if (c == "family" || id == Family && c == "" || c.StartsWith("fam", StringComparison.Ordinal))
                return FamilyTable(s, id, c);
            if (c == "note")
            {
                t.wroteWish = true;
                return Say(Child, "我在纸角写下：「让飞机停在小凳上。」刚写完，那个『凳』字又被风吹跑了。");
            }
            if (c == "pin")
            {
                t.pinnedPage = true;
                return Say(Child, "橡皮刚好压住页角。风扇摆了两回，白纸终于不跑了。");
            }
            if (c == "keep") return Say(Child, "我把纸条夹在那一行下面。风扇这回倒没把它吹跑。");
            if (c == "neighbor")
            {
                if (t.windowInvited) return WindowInvitation(t);
                if (t.essayHeardDownstairs) return Say(Neighbor, "你那句我听见了。你现在下来吗？", ("inviteWindow", "问她去哪儿"), ("later", "先收好本子"));
                t.spokeNeighbor = t.windowTalked = true;
                return Say(Neighbor, "那算进了！你在干吗？", ("sayLine", "「写作文。已经写了一行。」"),
                    HasPlane(s) ? ("toss", "让她站远点，把飞机扔回去") : default, ("later", "先离开窗边"));
            }
            if (c == "stay")
            {
                t.windowStayed = true;
                return Say(Neighbor, HasPlane(s) ? "那架能借你。别把机头坐扁了啊。" : "低头看看，别给我踩扁了。");
            }
            if (c == "toss")
            {
                t.gaveBackPlane = true;
                return Say(Neighbor, "她让开晾衣绳，低头捡起飞机，把机翼夹好。「这趟可差远了。」",
                    ("air", "我也折一架，看能不能停在小凳上"), ("out", "先下楼看看"), ("later", "再趴会儿窗台"));
            }
            if (c == "readBook")
            {
                t.readingDay = t.day;
                t.stayedToRead = true;
                return Say("连环画", "小孩把影子折起来，藏到口袋里。翻到下一页，夹在中间的半张车票掉了出来。",
                    ("bookMark", "用车票夹住这一页"), ("later", "只记住这幅画"));
            }
            if (c == "bookMark")
            {
                t.madeBookmark = true;
                return Say(Child, "票上盖了半个红印，刚好露在书外面。明天一眼就能找着。");
            }
            if (c == "bookContinue")
            {
                t.readOn = true;
                t.readingDay = t.day;
                return Say("连环画", (t.madeBookmark ? "我捏住半张车票，一翻就翻到了。" : "我从头翻了好一会儿，才找到那只口袋。") +
                    "原来是折了一张黑纸。对着台灯一打开，墙上一对长耳朵。", ("bookFold", "拿一张旧报纸，也折两只耳朵"), ("later", "把书放回去"));
            }
            if (c == "bookFold")
            {
                t.triedFold = true;
                return Say(Child, "我把报纸揉窄了些。妈妈路过灯前，脑袋上忽然长出一对兔耳朵。");
            }
            if (c == "window")
                return Say("窗台", t.wentOut ? "院子里只剩几双拖鞋。" : "一阵车铃从小卖部那头响起来，隔壁女孩正往这边张望。",
                    t.day == 1 && !t.wentOut && !t.windowStayed && !t.gaveBackPlane && t.windowWaitUntil == 0 ? ("neighbor", "跟窗下的女孩说句话") : default,
                    ("followBell", "跟着铃声，去街上看看"), !t.pinnedPage ? ("pin", "用橡皮压住纸角") : !t.wroteWish ? ("note", "记下想做的事") : default, ("later", "还是坐回书桌旁"));
            if (c == "other")
                return Say("书桌旁", t.pinnedPage ? "橡皮还压在作文纸角上。" : "扇叶嗡嗡地转。客厅里传来电视的片尾曲。",
                    ("family", "去桌边找爸妈"),
                    t.day == 1 && !t.wentOut && !t.windowStayed && !t.gaveBackPlane && t.windowWaitUntil == 0 ? ("neighbor", "到窗边跟她说句话") :
                        first ? ("window", "哪儿来的车铃声？") : ("out", "出门逛逛"),
                    !t.stayedToRead ? ("readBook", "窝在凉席上读连环画") :
                        t.readingDay < t.day && !t.readOn ? ("bookContinue", "接着读那本《影子》") :
                        !t.pinnedPage ? ("pin", "用橡皮压一压纸角") : !t.wroteWish ? ("note", "记一件想做的事") : default,
                    ("next", "先去卧室"));
            if (!first && planeAvailable && c == "") return Say("书桌旁", "她的纸飞机还卡在拖鞋边，我出门时没带走。", ("read", "捡起原来那架"), ("other", "做别的"), ("out", "出门"), ("next", "先去卧室"));
            if (first) return Say("《难忘的暑假》", "「今年暑假，我过得非常开心。」\n一松手，风扇又把本子翻回了封面。纸飞机擦过桌腿。窗外，车铃响了两声。",
                ("read", "捡起并展开纸飞机"), ("air", t.airport ? "接着试飞" : "拿废纸另折一架"), ("other", "看看屋里还有什么"), ("out", "不拆了，循着车铃出门"));
            if (t.day == 7) return Say("开学前", "第一页那句「非常开心」，写的时候还不知道后来会怎样。",
                ("endEssay", "翻一翻作文本"), ("endPost", "看看留在家里的东西"), ("air", "再看一眼机场"), ("out", "最后出去走一圈"));
            if (t.day == 6) return Say(ForecastWet(t) ? "雨后" : "周末过后", (ForecastWet(t) ? "窗台上的水印干成一个圈。" : "窗边晒着刚洗过的白球鞋。") +
                (string.IsNullOrEmpty(t.letter) ? "抽屉里有张空白信纸。" : LetterStatus(t)),
                ("endLetter", string.IsNullOrEmpty(t.letter) ? "给十年后的自己写信" : "看看那封信"),
                t.visitedGate || t.witnessedBurial ? ("out", "去街上走走") :
                   ("endKnock", "看看院门外是谁"),
                ("air", t.airport || t.flights?.Count > 0 ? "看看昨天留下的东西" : "拿张废纸折飞机"), ("next", "先去卧室"));
            if (t.day == 5) return RainHome(s, "rain");
            if (t.day == 4) return Say("周六", t.invited ? "明天午饭的事，还可以改主意。" : "有人敲了两下窗玻璃。",
                ("rainInvite", t.invited ? "再看看要带什么" : "看看谁来了"), ("family", "跟爸爸妈妈说说话"),
                ("out", "去老街"), ("next", "先去卧室"));
            return Say("书桌", t.day <= 2 || Due(t) ? Hint(s) :
                t.day == 3 && !string.IsNullOrEmpty(t.dusk) ? "灯亮了，满屋都是饭香。" : "风扇转开，窗外的车铃听得格外清楚。",
                ("air", t.airport ? "看看机场和落点" : "折一架，搭个机场"),
                ("other", "屋里还有什么？"), ("out", "去老街"), ("next", "先去卧室"));
        }

        static SummerStoryBeat WindowInvitation(SummerStoryState t) => Say(Neighbor,
            "看不清！我去买冰棍，你来不来？",
            ("promiseWindow", "「你先到树底下，我这就来。」"), ("stay", "「我今天想待在家。」"), ("later", "先不答应，也不拒绝"));

        static SummerStoryBeat FamilyTable(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            switch (c)
            {
                case "famRepairNews":
                    t.heardWheelRepair = true;
                    return Say("爸爸", "昨天你走以后，我把后轮那块黑胶挪开了。这回推车不响了。", ("later", "「下回我去听听。」"));
                case "famTell":
                    t.reportedDay = t.day;
                    return Say("妈妈", HomeDebtBeforeToday(t) >= 2 ? "「这两回饭都凉透啦。今天七点以前回来，想出去玩明天再去。」" :
                        "「去老街啊？那最晚八点。要是雨大，就在檐下等，别往坡上跑。」");
                case "famShed":
                    t.ridePlanDay = t.day;
                    return Say("爸爸", t.wheelFixed ? "「四点以前，车棚见。等会儿我扶着你。」" :
                        "「四点前到楼下铁皮车棚，我去拿扳手。」", ("out", "下楼去"), ("later", "换双鞋再去"));
                case "famDad":
                    if (t.day == 1)
                        return Say("爸爸", "他扶着旧车。后轮一转就蹭一声。「明天上午先去车棚看看？它还不能上街。」",
                            ("famEarly", "「行，你可得叫我。」"), ("later", "「我还没想好。」"));
                    if (t.day == 2 && t.earlyRide && !t.warnedEarly && !t.waitedForDad && !t.visitedMorningShed && t.minuteOfDay < 720)
                    {
                        t.warnedEarly = true;
                        if (t.minuteOfDay < 570)
                        {
                            t.fatherWarnedInPerson = true;
                            return Say("爸爸", "我得去顶个班，今天上午咱不骑了。你别自己跑到棚里等。", ("famReoffer", "问他哪天有空"), ("later", "「知道啦。」"));
                        }
                        return Say("妈妈", "你爸刚来电话，今天上午得顶班。他特意让我跟你说，别去棚里等。", ("later", "「听见了。」"));
                    }
                    if (t.waitedForDad)
                    {
                        t.checkedAtHome = true;
                        return Say("爸爸", "你等到楼上都炒菜了？我光顾着出门，没跟你说上。对不起。", ("famReoffer", "「下次你来叫我。」"), ("famDecline", "「我现在不想骑。」"));
                    }
                    return Say("爸爸", t.fatherWarnedInPerson ? "早上鞋后跟都踩扁了。你看，现在还扁着呢。" :
                        t.warnedEarly ? "你妈把话带到了吧？下次我先把班表摊开，不让你跑空。" :
                        t.visitedMorningShed ? "你看见车锁着就回来啦？还好，没坐那儿等。后来上哪儿玩了？" :
                        t.earlyRide ? "你今早去棚里了吗？单位临时喊我顶班，我没去成。" :
                        "帮我听一耳朵。这个轮子，是往前推响，还是往后推响？",
                        ("famReoffer", "问问下次什么时候能看车"), ("later", "先吃饭"));
                case "famReoffer":
                    return Say("爸爸", "他用手指顺着班表往下找。「这礼拜天下午我不值班。要不在楼下车棚见？」",
                        ("famRide", "「那咱俩周日下午见。」"), ("famDecline", "「先别画，我还没定。」"));
                case "famDecline":
                    t.declinedNewRide = true;
                    return Say("爸爸", "成。爸爸把铅笔插回茶缸：「你闻闻，晚饭烧什么了？」");
                case "famEarly":
                    t.earlyRide = true;
                    return Say("爸爸", "他在日历上画了个圈。「这回可不许赖床。」");
                case "famRide":
                    t.ridePromise = true;
                    return Say("爸爸", t.joinedPlan ? "「我排晚了。要是赶不上，来跟我说一声。」" :
                        t.warnedEarly ? "他在电话里念了一遍日子。我把车轮圈到下个星期日。" : "他又查了一遍班表，在周日旁边画了个车轮。");
                case "famStrip":
                    t.stripTried = true;
                    return Say("妈妈", (t.pinnedPage ? "她抽走橡皮，作文本啪地合上了。「你先把橡皮放下！」\n" : "") +
                        (t.stripSolved ? "她把两截纸又错开半寸。「那这回呢？」" : t.stripCircled ? "「就从你上回圈的这里开始吧。」" :
                        "两段纸头尾搭住，铺成一条跑道。沿每段各走一次，中间那截手指又走了一遍。"),
                        ("famHand", "妈妈，只帮我按住尺"), s.summerChallenge?.strips?.closed != true ? ("famCards", "把两段摊开，试一局") : default, ("famCircle", "圈住卡住的地方，先收好"));
                case "famHand":
                    return Say("妈妈", "她按住尺，空出一只手，把橡皮放到纸角。「你来，我不动。」",
                        ("famAlign", "拆开，给搭住的两头做记号"), ("famCircle", "先留下一个圈"));
                case "famAlign":
                    t.momHeld = t.stripSolved = true;
                    bool learned = SummerChallenge.Learn(s, "split", "妈妈按住尺子。我把两条跑道拆开又对齐，重合的部分只走一遍。");
                    return Say(Child, "我沿着刻痕合上纸条，手指从这一头一直划到最远那一头，没往回走。妈妈的手真的一下也没动。" +
                        (learned ? "\n我记住了：先拆开，再对齐。" : ""));
                case "famCards": return Play(t, id, "strips");
                case "famCircle":
                    t.stripCircled = true;
                    return Say(Child, "我在搭接的地方画了个小圈，下次就从这儿开始。");
            }
            bool canAskShed = RepairWindow(t) && !t.rideLearned && t.ridePlanDay != t.day && t.repairDay != t.day;
            bool canAskDad = t.day <= 4 && !t.wheelFixed && !t.ridePromise && !t.declinedNewRide && !(t.day == 1 && t.earlyRide);
            string homeVoice = HomeVoice(t);
            return Say("饭桌旁", homeVoice ?? (t.day == 1 ? "妈妈对电话那头说：「不急，你再说一遍。」转过身，她就伸手去拿我的橡皮。" : "妈妈把一摞本子往旁边挪了挪。"),
                ("famStrip", t.stripSolved ? "把纸条换个摆法" : "把纸条搭成跑道"), canAskShed ? ("famShed", t.wheelFixed ? "今天能学骑车吗？" :
                    t.day == 4 || !(t.ridePromise || t.dadAtShed || t.earlyRide) ? "趁今天有空，先看看旧车？" : "上回没修成，今天再约？") :
                    canAskDad ? ("famDad", "问问骑车的事") : default,
                t.repairByDadDay > 0 && t.repairByDadDay < t.day && t.wheelFixed && !t.fixedWheelTogether && !t.watchedWheelRepair && !t.heardWheelRepair ? ("famRepairNews", "「爸，你后来修好了吗？」") : default,
                t.day == 4 ? ("rainInvite", "听听窗外谁在喊") :
                    t.day <= 6 && t.reportedDay != t.day && t.minuteOfDay < 1140 ? ("famTell", "告诉妈妈想去老街，问几点回") : default,
                ("next", "先去卧室"));
        }

        // Any intervention is explicit; moving the box changes success, never the measured flight.
        static SummerStoryBeat Airport(GameSessionState s, string c)
        {
            var t = s.summerStory;
            var list = t.flights ?? (t.flights = new List<SummerStoryState.Flight>());
            var last = list.Count > 0 ? list[list.Count - 1] : null;
            if (list.Count >= 10000 && (c == "airFly" || c == "airWing" || c == "airWind" || c == "airRepeat"))
                return Say(Child, "满满一本飞行记录，已经写到最后一页了。", ("airLog", "翻翻落点"));
            if (t.airport && t.day > t.airportDay) t.airportNextDay = true;
            string prop = (t.airport ? t.airportBox : t.day == 5 && t.rain == "home") ? "饼干盒" : "小凳";
            switch (c)
            {
                case "airRecall":
                    t.recallDay = t.day;
                    return Say("旧记号", "上回那架飞机停在第 " + last.landing + " 道缝。原来那条折痕没散，等风扇再转到一样的角度……",
                        ("airRepeat", "照上回那样飞"), ("airMove", "把机场挪到那个点，再飞"), ("later", "先不动它"));
                case "airNear": case "airFar":
                    if (t.pilot == 0) t.pilot = 1;
                    t.airport = true;
                    t.airportBox = prop == "饼干盒";
                    t.airportDay = t.day;
                    t.target = c == "airNear" ? 3 : 5;
                    t.movedAirport = false;
                    return Say(Child, prop + "倒扣在第" + t.target + "条缝上。飞机用的是自己的废纸，正好够折一架。", ("airFly", "对齐起跑线，飞一下"));
                case "airFly": case "airWing": case "airWind": case "airRepeat":
                    if (c == "airWing") t.wing = 1 - t.wing;
                    int wind = last?.wind ?? 0;
                    if (c == "airWind") wind = 1 - wind;
                    int landing = wind == 1 ? 6 : t.wing == 1 ? 3 : 4;
                    list.Add(new SummerStoryState.Flight { number = list.Count + 1, day = t.day, plane = t.pilot, wing = t.wing,
                        wind = wind, landing = landing, floor = true });
                    if (c == "airRepeat" && t.recallDay == t.day && last != null && last.day < t.day &&
                        last.plane == t.pilot && last.wing == t.wing && last.wind == wind && last.landing == landing)
                        t.flightReturnDay = t.day;
                    bool steady = landing == t.target;
                    if (steady && t.movedAirport) t.landedAfterMove = true;
                    return Say(Child, "第 " + list.Count + " 趟，机头停在第 " + landing + " 条地板缝。" +
                        (steady ? "它停在机场上，稳稳当当。" : landing > t.target ? "飞过头了！" : "差一点儿。") +
                        (last?.floor == true && last.landing == landing ? "我在上回那个数下面，另写了个「" + list.Count + "」。" : "我在地上点了个记号。"),
                        ("airAgain", "从同一条地板缝再试"), ("airLog", "看看记号"), ("air", "摆弄机场"),
                        !steady && landing == 6 && !t.foundEraser ? ("airFind", "趴下去找飞远的飞机") : default);
                case "airFind":
                    t.foundEraser = true;
                    t.pilot++;
                    t.wing = 0;
                    return Say(Child, "我趴下去摸了半天。飞机没摸到，倒把去年丢的半块橡皮摸出来了。", ("air", "照旧样再折一架"));
                case "airAgain":
                    return Say(Child, "飞机鼻尖对齐同一条起跑线。风扇又慢慢摆了回来。",
                        ("airWing", t.wing == 0 ? "只压低左翼再飞" : "只把左翼压回原样再飞"),
                        ("airFly", "什么也不动，再飞一回"), ("airWind", last?.wind == 1 ? "等风扇转回来再飞" : "等风扇转开再飞"));
                case "airMove":
                    t.target = last.landing;
                    t.movedAirport = true;
                    return Say(Child, "飞机先别改。我把机场搬到第 " + t.target + " 条缝上。", ("airRepeat", "还是照刚才那样飞"));
                case "airLog":
                    var kept = list.FindAll(f => f.floor || f.paper);
                    string note = kept.Count == 0 ? "没留下能读的记号。" : "能找到 " + kept.Count + " 趟记录。";
                    if (kept.Count > 0)
                    {
                        var mark = kept[kept.Count - 1];
                        note += "第 " + mark.number + " 趟，停在第 " + mark.landing + " 道缝。";
                        if (mark.pairedMarks && mark.floor) note += "两张纸条还夹着这一个落点。";
                        if (mark.paper && !mark.floor) note += "地板擦干净了，纸上还记着呢。";
                    }
                    return Say("地板缝旁", note, kept.Count >= 2 ? ("airCompare", "比最后两趟") :
                        kept.Count == 1 && kept[0].floor && !kept[0].pairedMarks ? ("airMark", "用两张纸条夹住落点") : default,
                        kept.Count > 0 ? ("airCopy", "把记号描在纸上") : default, ("airClear", "擦去地上粉笔点，收机场"),
                        t.airport ? ("airAgain", "再飞一回") : ("air", "重新摆机场"));
                case "airMark":
                    var single = list.FindLast(f => f.floor);
                    if (single == null) return Say(Child, "地上的记号已经擦掉了。");
                    single.pairedMarks = true;
                    return Say(Child, "一张压住这边，一张压住那边。中间写个「" + single.number + "」。我只飞了一趟呀。",
                        ("airLog", "看看这两张纸条"), ("airAgain", "从刚才那儿再飞一次"));
                case "airCopy":
                    foreach (var f in list) if (f.floor) f.paper = true;
                    return Say(Child, "我把每趟的记号照顺序抄在纸上，夹进了书里。", ("airLog", "回头再看"), ("airClear", "收起机场，擦掉地上的点"));
                case "airClear":
                    t.airport = false;
                    foreach (var f in list) f.floor = f.pairedMarks = false;
                    return Say(Child, list.Exists(f => f.paper) ? "地上干干净净，书里还有抄下来的记号。" : "地上的点都擦干净了。");
                case "airCompare":
                    var records = list.FindAll(f => f.floor || f.paper);
                    if (records.Count < 2) return Say(Child, "只有一趟，得再飞一次。");
                    var a = records[records.Count - 2];
                    var b = records[records.Count - 1];
                    bool same = a.plane == b.plane && a.wind == b.wind;
                    string compared = "第" + a.number + "趟和第" + b.number + "趟" +
                        (a.landing == b.landing ? "一样远，两个记号叠在了一起。" : "差了" + Math.Abs(a.landing - b.landing) + "道缝。");
                    if (same && a.wing != b.wing)
                    {
                        SummerChallenge.Learn(s, "trial", "我只改了左翼，从同一条缝再飞。两次落在第 " + a.landing + " 和 " + b.landing + " 条缝。");
                        compared += a.landing == b.landing ? "只动了左边的折痕，居然一点没变。" : "只改左边这道折痕，飞机就换了地方。";
                    }
                    else compared += same ? "我没有动机翼。" : a.plane != b.plane ? "换了一架飞机，不能只怪机翼。" : "风向变了，不能只怪机翼。";
                    return Say(Child, compared, t.airport ? ("airAgain", "照折痕再试") : default, ("airLog", "收拾记录"));
            }
            if (!t.airport)
                return Say("窗边", (t.wroteWish ? "纸角上还写着那个小凳。 " : "") + "拿地板缝当起跑线。" + prop + "放哪儿好？",
                    ("airNear", "靠近凉席，第三道缝"), ("airFar", "靠书桌那头，第五道缝"),
                    list.Count > 0 ? ("airLog", "翻一翻以前的记录") : default);
            return Say("我的机场", (t.day > t.airportDay ? "还在上回放的地方。" : "") + prop + "还在第 " + t.target + " 条缝。",
                (last == null ? "airFly" : "airAgain", "放飞"), last != null && (last.floor || last.paper) && last.landing != t.target ?
                ("airMove", "把机场搬到上次的落点") : ("airFar", "把机场放到靠书桌的那头"), ("airLog", "看看地上和书里的记号"),
                last != null && last.day < t.day && last.plane == t.pilot && (last.floor || last.paper) ?
                    ("airRecall", "沿旧记号复飞，看看还准不准") : default);
        }
    }
}
