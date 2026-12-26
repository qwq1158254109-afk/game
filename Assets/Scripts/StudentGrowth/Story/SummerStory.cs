using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // One route through ordinary scene targets for both solo play and shared plans.
    public static partial class SummerStory
    {
        const string Desk = "desk", Door = "exit_home", Family = "family", Rest = "rest";
        const string Home = "summer_home", Shop = "summer_shop", Counter = "summer_counter";
        internal const string LetterRoad = "summer_neighbor_gate";
        const string Girl = "summer_girl", Ball = "summer_ball", Lot = "summer_lot", Comic = "summer_comic";
        const string Brick = "summer_brick", Wall = "summer_clap", Gap = "summer_gap";
        const string Shelter = "summer_picnic", Bike = "summer_shed";
        const string Gate = "summer_park_gate", Stone = "summer_stone", View = "summer_view";
        const string Child = "我", Neighbor = "隔壁女孩", Artist = "画漫画的同学";
        const string Photographer = "举相机的女孩", Player = "抱球的男孩";
        static readonly string[] Dates = { "", "放假第一天", "第二天", "几天后", "周六", "周日", "周末过后", "开学前", "第一幕完" };

        public static int Chapter(GameSessionState s)
        {
            int day = s?.summerStory?.day ?? 1;
            return day < 2 ? 1 : day < 5 ? 2 : day == 5 ? 3 : 4;
        }

        public static string TimeLabel(GameSessionState s)
        {
            if (AutumnDayLife.Active(s)) return AutumnDayLife.Date(AutumnDayLife.D(s));
            var t = s?.summerStory;
            if (GrowthMeetWeek.Active(s)) return GrowthMeetWeek.Label(s);
            if (GrowthSchoolAfternoon.Active(s)) return GrowthSchoolAfternoon.Label(s);
            if (GrowthOrdinary.Started(s)) return GrowthOrdinary.Date(s);
            if (t == null) return "盛夏";
            if (t.day >= 8) return Dates[8];
            int minute = t.minuteOfDay <= 0 || t.clockDay > 0 && t.day != t.clockDay ? StartTime(t) : t.minuteOfDay;
            string day = t.day == 5 ? "周日·" + SkyLabel(t) : Dates[Math.Max(1, t.day)];
            return day + " " + Clock(minute);
        }

        static bool Due(SummerStoryState t) => !t.meetDone && t.meetDay == t.day && !string.IsNullOrEmpty(t.meetPlan);
        static string Where(SummerStoryState t) => t.meetPlan == "blue" ? "蓝砖旁见" :
            t.meetPlan == "pickup" ? "在小卖部门口接人" : t.clapAnswered ? "去墙的缺口碰头" : "到墙边拍两下手";

        // Only a short, witnessed clue belongs beside the clock. The journal can
        // supply context; an empty glance is preferable to inventing a new errand.
        public static string Glance(GameSessionState s)
        {
            if (AutumnDayLife.Active(s)) return "";
            if (GrowthMeetWeek.Active(s)) return GrowthMeetWeek.Label(s);
            if (GrowthSchoolAfternoon.Active(s)) return "周三手账 · " + GrowthSchoolAfternoon.Clock(GrowthSchoolAfternoon.Data(s).minute);
            if (GrowthOrdinary.Started(s)) return GrowthOrdinary.Glance(s);
            var t = s?.summerStory;
            if (t == null) return "";
            if (Due(t)) return "今天，" + Where(t);
            if (t.ridePlanDay == t.day && !t.rideLearned && RepairWindow(t)) return "下午四点前，车棚见";
            if (t.day <= 2) return OpeningClue(s).brief;
            if (t.day == 3 && !string.IsNullOrEmpty(t.dusk)) return "天黑了，街灯亮了";
            if (PhotographerAtView(t) && !t.foundTogether) return "约在西边的观景台";
            if (t.day == 3 && t.waitPromise && !t.relayedChange) return "说好了，一人守一个巷口";
            if (t.day == 3 && t.fieldOffer) return "两棵树能当球门吗？";
            if (t.day == 4 && t.joinedPlan) return "明天在长廊野餐";
            if (t.day == 5) return SundayGlance(t);
            if (t.day == 7) return "那篇暑假作文还在桌上";
            return "";
        }

        static (string brief, string detail) OpeningClue(GameSessionState s)
        {
            var t = s.summerStory;
            bool shop = s.locationState?.currentLocationId == "location_shop";
            bool street = s.locationState?.currentLocationId == "location_park" && !t.outdoor;
            bool school = s.locationState?.currentLocationId == CampusSchoolWalk.SchoolId;
            bool home = !shop && !street && !school && !t.outdoor;
            if (PhotographerAtView(t) && !t.foundTogether) return ("约在西边的观景台", "她借来了旧照片。去西边的观景台，看看山脊和屋檐。");
            if (t.meetDay > t.day) return ("下次，" + Where(t), "和画漫画的同学说好了，下次" + Where(t) + "。");
            if (t.day == 2 && t.earlyRide && !t.warnedEarly && !t.waitedForDad && t.minuteOfDay < 720)
                return ("今早约了爸爸看车", "日历上那个圈是爸爸画的。说好上午去车棚看看后轮。");
            if (t.day == 2 && t.waitedForDad && !t.checkedAtHome)
                return ("爸爸怎么没来？", home ? "车棚白等了一趟。饭桌那头能问问爸爸。" : "车棚白等了一趟。回家问问爸爸。");
            if (t.waitPromise && !t.relayedChange)
                return ("等围板立起来再去看车", "她指了指两个巷口。说好了，围板立起来那天，一人守一头。");
            if (t.lotSeen && t.comicWantsRoute && !t.comicWent && t.meetDay == 0)
                return (t.day == 1 && !t.hadMap ? "明天给他指指路" : "他还没找到那两棵树",
                    t.day == 1 && !t.hadMap ? "画漫画的同学把纸角折了起来，说明天再来问路。" :
                    "店外画漫画的同学想去那两棵树底下。我能画给他看，也能和他一块走。");
            if (t.metGirl && !t.toldGirl)
            {
                if (t.heardDetour) return ("车改道了，她还不知道", "等车的女孩在店外。大爷说车改道了，我还没告诉她。");
                return ("那辆冰棍车去哪儿了？", "她等的是车厢上画着冰棍的那辆车。小卖部大爷会不会知道？");
            }
            if (t.disputed && !t.settledLine) return ("压线那一球算不算？", "上回他把新线踩没了。这回，得先跟旧球场那小子说好按哪条线算。");
            if (t.day == 2 && t.kicked) return ("旧球场还能再踢一局", "旧球场那一脚还没踢过瘾。今天试试看往边上踢？");
            if (t.day == 2 && t.stoppedBall) return ("上回只替他挡了一球", "替他把球踢回去了。我自己还没朝旧球场的球门踢过呢。");
            if (t.lotSeen && t.metComic && !t.comicWent && t.meetDay == 0)
                return ("那两棵树能画进漫画吗？", "画漫画的同学在店外。那两棵树画上去，会不会把整张纸都占满？");
            if (t.toldGirl && !t.relayedChange)
                return ("", "我只告诉她车改道了。后头有两个巷口，她会挑哪一头？");
            if (home && t.airport)
                return ("", "小凳还在第" + t.target + "道地板缝上。这回，飞机能落在凳子上吗？");
            if (home && t.flights?.Exists(f => f != null && f.paper) == true)
                return ("", "地上的点擦掉了，书里还夹着上次抄下来的落点。");
            if (t.heardDetour)
                return ("", "小卖部大爷说，送冰棍的车改走后巷了。倒是门前的车铃还和往常一样响。");
            if (school) return ("", "教学楼一楼是教室和社团。图书馆的门在校门左边。");
            if (shop) return ("", "冰柜嗡嗡地响。大爷正往后门搬空箱子。");
            if (t.outdoor) return ("", "坡上的风比街上大。顺原路下去就是老街。");
            if (street) return ("", "店门口响起一串车铃。穿过树荫，也能往巷子里拐。");
            if (t.day == 1 && t.windowWaitUntil > 0 && !t.sawNeighborAtDoor && t.minuteOfDay <= t.windowWaitUntil) return ("树下有人等我一刻钟", "这是我刚答应的，不是非做不可。她只等到 " + Clock(t.windowWaitUntil) + "。");
            if (t.day == 1 && t.planeLeftAtHome && home && !s.HasStoryFlag(SummerHomeOpening.Read)) return ("原来那架飞机还在家", "拖鞋边那架没有拿走。我也可以不捡，出去玩。");
            if (t.day == 1 && !s.HasStoryFlag(SummerHomeOpening.Read) && !s.HasStoryFlag(SummerHomeOpening.PassedBy))
                return ("书房窗边有架纸飞机", "《难忘的暑假》只写了一行。窗台上的纸飞机是谁扔的？");
            if (t.day == 1 && HasPlane(s) && !t.spokeNeighbor && !t.wentOut)
                return ("", "纸条夹在作文本里。现在朝院墙那头喊，她还听得见吗？");
            return ("", "风扇一转，窗外的车铃就响了。今天想出去转转，还是自己折架飞机？");
        }

        public static string Hint(GameSessionState s)
        {
            if (AutumnDayLife.Active(s)) return "";
            var t = s?.summerStory;
            if (t == null) return "";
            if (GrowthMeetWeek.Active(s)) return GrowthMeetWeek.Hint(s);
            if (GrowthSchoolAfternoon.Active(s)) return GrowthSchoolAfternoon.Guidance(s);
            if (GrowthOrdinary.Started(s)) return GrowthOrdinary.Hint(s);
            if (Due(t)) return "和画漫画的同学约好：" + Where(t);
            if (t.day <= 2) return OpeningClue(s).detail;
            if (t.day == 8) return "这页留在书桌上，随时能翻开";
            if (t.day == 7) return "回书桌，翻到《难忘的暑假》";
            if (t.day == 6) {
                if (t.outdoor && t.visitedGate && !t.witnessedBurial) return "从园门再往里拐，她正拿着铁盒。也能就送到门口";
                if (PhotographerAtView(t) && !t.foundTogether) return "她带着旧照，在西边的观景台等我";
                if (t.witnessedBurial) return "回到书桌，想想这段暑假有什么想写的";
                return t.invitedToHill ? "公共步道上去是园门。信也能托她带或留在家" : "窗外有人经过。信也可以只写给自己";
            }
            if (t.day == 5) return SundayHint(t);
            if (PhotographerAtView(t) && !t.foundTogether) return "带她去西边的旧观景台对一对屋檐";
            if (t.day == 4) return t.invited ? "明天野餐。回家看看要不要帮忙" : "有人在窗外喊。想见谁，也能去老街找";
            if (t.day == 3 && !string.IsNullOrEmpty(t.dusk)) return "街上已经亮灯。还能沿熟路走走，也能回家歇脚";
            if (t.day == 3 && t.waitPromise && !t.relayedChange) return "说好了一人一头。她在店外给我留了一个巷口";
            if (t.day == 3 && t.waitOffer && t.fieldOffer) return "后巷等车、空地试球门，天黑前只够一件";
            if (t.meetDay > t.day) return "下次和同学" + Where(t) + "。回家歇脚";
            if (t.fieldOffer) return "抱球的男孩想试试两棵树之间能不能当球门";
            if (t.lotSeen && !t.comicWent && t.metComic && t.meetDay == 0) return "店外画漫画的同学还没见过那两棵树";
            if (t.metGirl && t.heardDetour && !t.toldGirl) return "车改道了，我还没告诉店外的女孩";
            return t.knewClosedField ? "旧球场立起了围板。街上还有哪儿能玩呢？" : "还可以出门看看，也能在家摆弄自己的东西。";
        }

        public static string Journal(GameSessionState s) => ExplorationJournal(s);

        static SummerStoryBeat Say(string who, string line, params (string key, string label)[] options)
        {
            var b = new SummerStoryBeat { speaker = who, text = line };
            if (options.Length == 0) return b;
            var labels = new List<string>(4);
            var keys = new List<string>(4);
            foreach (var o in options)
            {
                if (string.IsNullOrEmpty(o.key)) continue;
                labels.Add(o.label);
                keys.Add(o.key);
            }
            b.options = labels.ToArray();
            b.choices = keys.ToArray();
            return b;
        }

        static SummerStoryBeat Go(SummerStoryState t, string destination)
        {
            t.outdoor = destination == "park_hill" || destination == "park_bike" || destination == "park_picnic";
            if (t.outdoor) t.outdoorEntry = destination;
            return new SummerStoryBeat { destination = destination };
        }
        static SummerStoryBeat Play(SummerStoryState t, string id, string kind)
        {
            t.pendingChallenge = kind;
            t.pendingId = id;
            return new SummerStoryBeat { challengeId = kind };
        }

        public static SummerStoryBeat Interact(GameSessionState s, string id, string choice = "")
        {
            if (!SummerHomeOpening.IsActive(s)) return new SummerStoryBeat();
            var t = s.summerStory ?? (s.summerStory = new SummerStoryState());
            if (t.day < 1) t.day = 1;
            if (t.day >= 8 && !GrowthOrdinary.Started(s) && !(id == Rest && GrowthRelay.NewRun(s)))
            {
                bool curtain = id == Desk && choice == "endCurtain" && t.openId == Desk &&
                    t.available != null && Array.IndexOf(t.available, "endCurtain") >= 0;
                t.openId = null;
                t.available = null;
                return curtain ? FinalCurtain() : End(t);
            }
            SyncClock(s);
            choice = choice ?? "";
            bool resolving = !string.IsNullOrEmpty(t.pendingChallenge);
            if (resolving && (choice == "" || t.pendingId != id))
                return new SummerStoryBeat { challengeId = t.pendingChallenge };
            if (!resolving && choice != "" && (t.openId != id || t.available == null || Array.IndexOf(t.available, choice) < 0))
                return Say(Child, "等一下，我再看看。");
            t.openId = null;
            t.available = null;
            SummerStoryBeat b;
            if (resolving)
            {
                string kind = t.pendingChallenge;
                t.pendingId = t.pendingChallenge = "";
                b = Result(s, kind, choice);
            }
            else if (TryAutumnDay(s,id,choice,out b) || TryGrowthWeekTable(s, id, choice, out b) || TryGrowthMeetWeek(s, id, choice, out b) || TryGrowthAfternoon(s, id, choice, out b) || TryGrowthJunior(s, id, choice, out b) || TryGrowthFarewell(s, id, choice, out b) || TryGrowthOrdinary(s, id, choice, out b) || TryGrowthRelay(s, id, choice, out b)) { }
            else if (id != Rest && choice == "nap")
                b = Say(Child, "困了就去卧室，床边能打个盹。", ("next", "去卧室"), ("later", "先不去"));
            else if ((b = PayOrPause(s, id, ref choice)) != null) { /* recovery or confirmation */ }
            else if (choice == "calendar") b = ReadCalendar(t);
            else if (choice == "next") b = ToBedroom(s);
            else if (id == Rest && choice == "") b = RestOffer(t);
            else if (id == Rest && choice == "quickRest") b = Say("床边", "现在还不睡。", Nap(t), Snack(t), ("later", "起身"));
            else if (choice == "quietExit") b = new SummerStoryBeat { closeDialogue = true };
            else if (id == Rest && choice == "advance") b = Advance(s);
            else if (choice == "goHome")
            {
                LeaveMeal(t);
                OnReturn(t);
                b = Go(t, "study");
            }
            else if (choice == "out" || choice == "followBell")
            {
                if (choice == "followBell") t.wentByBell = true;
                b = Leave(s, false);
            }
            else if (id == Ball && choice == "later" && StreetBallPilot.Offered(s)) b = StepAsideForBall(t);
            else if (choice == "later") b = new SummerStoryBeat { closeDialogue = true };
            else if (choice.StartsWith("rain", StringComparison.Ordinal)) b = RainHome(s, choice);
            else if (id == Desk || id == Door || id == Family) b = AtHome(s, id, choice);
            else if (id == LetterRoad) b = AtLetterRoad(s, choice);
            else if (id == Home) b = UnfinishedMeal(t) ?
                Say("回家的路", "现在回家就要先离席，不能再把这个下午重过一遍。",
                    ("goHome", "先离席，回书房"), ("next", "先离席，回家去卧室"), ("later", "回长廊接着帮忙")) :
                Say("回家的路", "风吹得窗台上的纸直打转。", ("goHome", "回书房"), ("next", "回家去卧室"));
            // Pre-park saves resume a rain card at the old street trigger. Its existing
            // follow-up choices still apply to the bench; a fresh tap opens the park.
            else if (id == "summer_shelter" && t.day == 5 && choice != "") b = RainPlace(s, Shelter, choice);
            else if (id == Shelter || id == Bike) b = RainPlace(s, id, choice);
            else if (SlopeClosed(t) && (id == "summer_hill" || id == Gate || id == Stone || id == View))
                b = Say("望城坡", t.outdoor ? "台阶上都是急水。我能沿原路下去，车棚和长廊还通着。" :
                    "泥水顺着陡阶直冲下来。今天不上这段坡了；沿街往车棚或长廊走都行。");
            else if (id == "summer_hill" || id == "summer_shelter" || id == "summer_bike")
            {
                t.wentOut = true;
                if (id == "summer_shelter") t.shelterSeen = true;
                b = Go(t, id == "summer_hill" ? "park_hill" : id == "summer_bike" ? "park_bike" : "park_picnic");
            }
            else if (id == "summer_lane")
            {
                if (UnfinishedMeal(t) && choice != "leaveBench")
                    b = Say("廊外", IsWet(t) ? "雨还没停。现在回街上，就只能赶上收摊了。" : "现在回街上，回来就只能赶上收摊了。",
                        ("leaveBench", "先离席，回老街"), ("later", "回去接着帮忙"));
                else { LeaveMeal(t); b = Go(t, "park_lane"); }
            }
            else if (id == Gate || id == Stone || id == View) b = AtHill(s, id, choice);
            else b = Street(s, id, choice);

            if (!GrowthOrdinary.Started(s)) Annotate(s, id, b);
            OfferDaily(s,id,choice,b);
            t.openId = id;
            t.available = b.choices;
            b.refreshWorld = true;
            return b;
        }

        static SummerStoryBeat Result(GameSessionState s, string kind, string result)
        {
            var t = s.summerStory;
            if (result == "cancel") return Say(Child, "先把东西放在手边。");
            if (kind == "strips")
            {
                if (result == "strips_done")
                {
                    t.stripSolved = true;
                    return Say(Child, "我沿着外边走了一遍。搭住的地方，手指只过去了一次。");
                }
                t.stripCircled = true;
                return Say(Child, "我把停下的地方圈了起来。下回，就从这儿接着讲。");
            }
            if (kind == "rain_team" && UnfinishedMeal(t))
            {
                var board = s.summerChallenge?.rain;
                if (board != null && board.closed && board.resolved && board.scenario == kind
                    && result == "rain_" + board.rainSaved && (board.rainSaved == "package" ||
                        board.rainSaved == "comic" || board.rainSaved == "both" && t.teamReady && board.used.Contains("team")))
                    return AtBench(t, result);
                return Say(Child, "没来得及喊她，我还能先伸手挪一件。");
            }
            if (kind.StartsWith("map", StringComparison.Ordinal) && t.comicWantsRoute && t.hadMap && !t.comicWent && t.meetDay == 0)
            {
                var board = s.summerChallenge?.map;
                if (board != null && board.closed && board.scenario == kind)
                {
                    if (result == "pickup" && board.meeting == "pickup") return Agree(t, "pickup");
                    if (board.given && board.resolved && (result == "map_blue" || result == "map_clap") && result == "map_" + board.meeting)
                        return Agree(t, board.meeting);
                }
                return Say(Artist, board?.resolved == true ? "图在你手里，我等你递给我再走。" : "先别把纸给我，你还可以改。", ("pick", "下次去店口接你"), ("later", "先把草图装好"));
            }
            return Say(Child, "先收好，回头再说。");
        }

        // A shortcut can take Xiaoman to the bedroom door, but will never open the
        // sleep confirmation or spend her day. Only the real bedside target can do that.
        static SummerStoryBeat ToBedroom(GameSessionState s)
        {
            var t = s.summerStory;
            LeaveMeal(t);
            OnReturn(t);
            return Go(t, "bedroom");
        }

        static string RestDestination(SummerStoryState t) => t.day == 1 ? "进入第二天" : t.day == 4 ? "进入周日" :
            t.day == 7 ? "开学前" : Dates[t.day + 1] + "继续";

        static SummerStoryBeat ReadCalendar(SummerStoryState t)
        {
            var notes = new List<string> { "现在是" + Dates[t.day] + "。" };
            if (t.earlyRide && t.day <= 2) notes.Add("爸爸圈的是放假第二天上午。");
            if (!string.IsNullOrEmpty(t.meetPlan) && t.meetDay >= t.day && t.meetDay < Dates.Length - 1 && !t.meetDone) notes.Add(Dates[t.meetDay] + "和画漫画的同学" + Where(t) + "。");
            if (t.ridePlanDay == t.day) notes.Add("今天四点前，车棚。");
            if (t.ridePromise && !t.dadSentWord && t.day <= 5) notes.Add("周日下午约爸爸去车棚。");
            if (t.joinedPlan && !t.sentWord && !t.picnicPostponed && t.day <= 5) notes.Add("周日中午，长廊给我留了座。");
            if (t.notedDate) notes.Add(Appointment);
            return Say("日历", string.Join("\n", notes), ("quietExit", "合上日历"));
        }

        static SummerStoryBeat RestOffer(SummerStoryState t)
        {
            if (t.day == 7) return Say("床边", "明天就开学了。作文本还在书桌上。", ("goHome", "去书房看看作文本"), ("calendar", "只看日历"), ("later", "先不睡"));
            string note = Due(t) ? "今天说好和同学" + Where(t) + "。还没碰头。\n" : "";
            if (t.day == 1)
            {
                string memory = t.meetDay == 2 ? "明天和画漫画的同学" + Where(t) + "。" :
                    t.earlyRide ? "爸爸用红笔圈了明早，旁边添了一辆自行车。" :
                    t.waitPromise && !t.relayedChange ? "说好了，围板立起来那天，陪她一人守一个巷口。" :
                    t.comicWantsRoute && !t.comicWent ? "他把纸折了个角。明天我再去给他指那两棵树。" :
                    t.toldGirl ? "她在两根手指上来回比划。车从后巷过，可巷口有两个。" :
                    t.metGirl ? "那个举着相机的女孩，还在等车吗？" :
                    t.disputed && !t.settledLine ? "鞋底还沾着白灰。今天压线那一球，到底算谁的？" :
                    t.kicked || t.stoppedBall ? "鞋里进了沙子，走一步硌一下。我还想再踢一脚。" :
                    t.heardDetour ? "楼下叮铃响了一声。大爷说送冰棍的车绕后头去啦。" :
                    t.airport ? "今天摆好的小凳，明天还留在原地吗？" :
                    t.stayedToRead ? "书里那个把影子折起来的人，还没把它打开。" :
                    t.gaveBackPlane ? "我还记得她从晾衣绳边捡起飞机的样子。" :
                    "电视里的片尾曲，我还没学会最后一句。";
                return Say("床边", memory + "\n现在睡觉，就到放假第二天了。", ("advance", "睡觉（进入第二天）"), ("later", "先不睡"), ("calendar", "只看日历"), ("quickRest", "歇脚或吃点东西"));
            }
            if (t.day == 2 && t.earlyRide && !t.waitedForDad && !t.warnedEarly && !t.visitedMorningShed && t.minuteOfDay < 720) note += "爸爸圈过今天上午，车棚还没去。\n";
            if (t.day == 3 && string.IsNullOrEmpty(t.dusk))
            {
                if (t.waitPromise && !t.relayedChange && t.minuteOfDay < LastKickoff) note += "说好了替她守一个巷口，现在走就赶不上了。";
                if (t.fieldOffer && t.minuteOfDay < LastKickoff) note += "树下那场试球也赶不上了。";
            }
            if (t.day == 4 && t.joinedPlan && !t.sentWord) note += "明天中午，长廊给我留了座。";
            if (t.day == 4 && t.prepared) note += "明早说好帮她装面包。";
            if (t.ridePlanDay == t.day && RepairWindow(t) && t.repairDay != t.day && t.repairByDadDay != t.day && !t.watchedWheelRepair && !t.rideLearned) note += "四点前约了爸爸。现在结束今天，就赶不上车棚了。";
            if (t.day == 5 && string.IsNullOrEmpty(t.rain)) note += RainWarning(t, "skip");
            if (UnfinishedMeal(t)) note += "现在走就先离席，赶不上剩下那顿饭了。";
            if (t.day == 6 && t.letterWhere == "mine") note += "还没交出去的信会留在抽屉。";
            string label = "睡觉（" + RestDestination(t) + "）";
            return Say("床边", (note.Length == 0 ? "" : note.Trim() + "\n") + "现在结束「" + Dates[t.day] + "」，接下来是「" + Dates[t.day + 1] + "」。",
                ("advance", label), ("later", "先不睡，继续过今天"), ("calendar", "只看日历"), ("quickRest", "歇脚或吃点东西"));
        }

        static SummerStoryBeat Advance(GameSessionState s)
        {
            var t = s.summerStory;
            if (t.day >= 7) return End(t);
            if (t.day == 1 && !s.HasStoryFlag(SummerHomeOpening.Read)) s.SetStoryFlag(SummerHomeOpening.PassedBy);
            if (t.repairByDadDay == t.day && !t.wheelFixed) t.wheelFixed = true; // The wheel can change while the child is elsewhere. Do not grant a memory.
            if (t.sketchGivenDay == t.day) t.sketchFollowedDay = t.day; // His walk is not something the player saw.
            if (Due(t) && t.clapAnswered) t.comicWaited = true;
            if (t.day == 3)
            {
                if (string.IsNullOrEmpty(t.dusk)) t.dusk = "skip";
                if (t.toldGirl && !t.waitedTogether && (!t.waitPromise || t.relayedChange) && !t.waitedInVain) t.girlShotAlone = true;
                if (t.waitPromise && !t.relayedChange && !t.waitedTogether) t.waitedInVain = true;
            }
            if (t.day == 2) t.waitOffer = t.waitPromise;
            if (Due(t) && !t.meetDone) t.comicWaited = true;
            if (t.day == 5)
            {
                if (string.IsNullOrEmpty(t.rain)) t.rain = "skip";
                LeaveMeal(t);
                if (t.rain == "picnic" && t.cameraAtMeal && t.leftEarly && !t.photoTaken) TakePicture(t, false);
                SettleSunday(t);
                if (t.photoTaken) t.photoDeveloped = true;
                if (t.gotShot || t.girlShotAlone) t.truckPrintReady = true;
            }
            if (t.day == 6)
            {
                if (t.letterWhere == "mine") t.letterWhere = "drawer";
                // R3 stored a real accepted hand-off as letterWhere=neighbor + a received
                // invitation + the written letter; it had no carrierAccepted field.
                bool earlierHandOff = t.invitedToHill && t.letterWhere == "neighbor" && !string.IsNullOrEmpty(t.letter);
                if ((t.carrierAccepted || earlierHandOff) && t.letterWhere == "neighbor")
                    t.letterWhere = "delivered";
                if (t.carrierAccepted && t.pendingPlane) { t.deliveredPlane = true; t.pendingPlane = false; }
            }
            OnReturn(t);
            Sleep(s);
            return Go(t, SummerHomeOpening.WakeDestination);
        }
    }
}
