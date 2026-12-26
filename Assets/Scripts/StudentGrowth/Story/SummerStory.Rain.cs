using System;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        static SummerStoryBeat Invite(SummerStoryState t, bool classmate)
        {
            t.invited = true;
            // A host must have offered a table; hearing about the picnic alone is not an invitation indoors.
            t.indoorsOffered = t.indoorsOffered || !classmate;
            if (classmate) return Say(Artist, "你看，他们从这一格吃到下一格。咱们明天中午在长廊吃带来的饭，你也能来看看。",
                ("later", "收好画本，先不答应"));
            t.hostKnowsChild = true;
            return Say(classmate ? Artist : Neighbor, classmate ?
                "他摊开漫画。「你们看，他们吃了整整一页！」他在页脚抄了个时间。明天中午，长廊边。" :
                "一盒能放这儿，再来一盒……你膝盖往哪儿摆？明天中午再借！我们在长廊吃，要是下大雨，我家桌子也能腾。",
                !t.bringCloth ? ("rainCloth", "我只管送桌布") : default,
                !t.joinedPlan ? ("rainJoin", "明天给我留个座") : default,
                !t.prepared ? ("rainPrep", "问她早上要不要帮忙") : default, ("later", "先不定"));
        }

        static string RainWarning(SummerStoryState t, string plan)
        {
            string text = plan == "skip" ? "今天剩下的时间就过去了。" :
                plan == "picnic" && InterruptedLunch(t) ? "留到吃完要占一个下午。" : "要留出一段时间。";
            if (t.invited && !t.picnicPostponed && !t.sentWord && !LunchClosed(t) && plan != "picnic")
                text += t.joinedPlan ? t.sundaySky == "storm" ?
                    t.stormHostAgreed ? "她家那边可能还给我留着位置。" : "还没告诉她下雨我来不来。" :
                    "长廊还给我留了座。" : "赶不上野餐了。";
            if (t.bringCloth && !t.delivered && !t.picnicPostponed && !LunchClosed(t) && plan != "picnic") text += "桌布还没送。";
            if (t.ridePromise && !t.dadSentWord && !LunchClosed(t) && plan != "bike") text += "赶不上和爸爸一起试车了。";
            return text;
        }

        static SummerStoryBeat RainHome(GameSessionState s, string c)
        {
            var t = s.summerStory;
            switch (c)
            {
                case "rainInvite": return Invite(t, false);
                case "rainCloth":
                    t.bringCloth = t.clothAtHome = true;
                    return Say(Neighbor, t.joinedPlan ? "「好，明天收你的桌布。那把椅子还是给你留着。」" :
                        "「我就在廊头接。」她递来一根绳子。桌布还在我家。", ("rainInvite", "再说说明天的事"));
                case "rainJoin":
                    t.joinedPlan = true;
                    return Say(Neighbor, "「我给你留靠窗的地方。要是不来了，记得跟我说一声。」", ("rainInvite", "再说说要带什么"));
                case "rainPrep":
                    t.prepared = true;
                    return Say(Neighbor, "「那我明早来敲窗。切好的面包老是散，你帮我托一下。」", ("rainInvite", "还有谁带东西？"));
                case "rainPack":
                    t.bagged = true;
                    SummerChallenge.Learn(s, "team", "她把星星装袋，我捏紧袋口。空出的手刚好接住另一片面包。");
                    return Say(Neighbor, "星形模子卡在面包里。我托着底，她把星星推进小袋。我一封口，她正好接住快要散的另一片。\n" +
                        (OldPicnic(t) ? "出发前，背包里可以换上「分工合作」。" : "她冲我挤挤眼：「下回还这么分工！」"),
                        ("rain", "收起小袋，看看接下来去哪儿"));
                case "rainCover":
                    t.covered = true;
                    return Say(Child, "我把家里的旧袋子叠好，放在最顺手的口袋。", ("rain", "再看看"));
                case "rainOffer":
                    return Say("窗边", "把整个下午留给自己？" + RainWarning(t, "home"),
                        ("rainStay", "就留在家里"), ("later", "我还有时间"));
                case "rainStay":
                    t.rain = "home";
                    return Say(Child, IsWet(t) ? "窗台湿透了。风扇转向门口，落在地上的废纸往前挪了一点。" :
                        "风扇转到门口，落在地上的废纸跟着往前挪了一点。",
                        ("air", "拿饼干盒当机场"), IsWet(t) ? ("rainRead", "躺在凉席上听雨") : ("rainShade", "靠窗翻几页书"));
                case "rainRead":
                    t.listeningToRain = true;
                    return Say(Child, "水管先咕噜一声，才哗地响起来。我把书盖在脸上，听了好久。", ("next", "先去卧室"));
                case "rainShade":
                    t.readInShade = true;
                    return Say(Child, "刚读完半本，树影已经从左边那页爬到了右边。", ("next", "先去卧室"));
                case "rainTakeCloth":
                    t.carriedPicnicCloth = true;
                    t.clothAtHome = false;
                    return Say(Child, "我把桌布一圈圈卷紧，把绳头在圈里绕了一下。拿起来，刚好不拖地。", ("out", "带着它出门"), ("later", "先留在屋里"));
                case "rainPrepMore":
                    return Say("周日 · 午饭前", t.prepared && !t.bagged ? "隔壁女孩一只手托饭盒，一只手跟袋口较劲。" : "我把手里能带的东西放在桌面上。",
                        t.prepared && !t.bagged ? ("rainPack", "我来封口，你来装袋") : default,
                        ForecastWet(t) && t.sundaySky != "storm" && !t.covered ? ("rainCover", "找个旧袋子备用") : default, ("out", "出门"));
            }
            if (t.rain == "home") return Say("窗边", IsWet(t) ? "别人那边怎么样，隔着雨也听不清。" : "窗外的树影已经挪到了墙角。",
                ("air", t.airport ? "挪一挪机场" : "摆个机场"),
                IsWet(t) ? ("rainRead", "听雨") : ("rainShade", "翻几页书"), ("next", "先去卧室"));
            if (!string.IsNullOrEmpty(t.rain)) return Say("窗边", IsWet(t) ? "雨丝斜斜地，落在窗台上。" : "楼下有人把车推了回来。",
                ("out", t.rain == "bike" && !t.wheelGame ? "回车棚接着试" : "去看看外面"), ("next", "先去卧室"));
            string outside = t.sundaySky == "clear" ? "窗沿烫得按不住手。麻雀全挤进了树荫。" :
                t.sundaySky == "wind" ? "楼下晾的一件大衬衫，两个袖子一齐往天上举。" :
                IsWet(t) ? "雨点敲着铁皮窗沿。" : t.minuteOfDay >= RainClears ? "水珠从窗沿上慢慢往下滴。" :
                t.sundaySky == "storm" ? "收音机说午后有大雨。楼下已经有人往回收衣服了。" : "云压得很低，楼下有人往回收衣服。";
            return Say("周日", outside + (CanPrepare(t) && t.prepared && !t.bagged ? "她敲了两下窗，手上全是面包屑。" : ""),
                t.bringCloth && !t.carriedPicnicCloth && !t.delivered ? ("rainTakeCloth", "把家里的桌布卷好带上") : CanPrepare(t) ? ("rainPrepMore", "先准备一下") : default,
                ("out", "到街上去"), !LunchClosed(t) ? ("rainOffer", "想待在家里") : default, ("next", "先去卧室"));
        }

        // One position per person and day. The scene uses these same queries to place the sprites.
        internal static bool AthleteAtShelter(SummerStoryState t) =>
            PicnicVisible(t) && (string.IsNullOrEmpty(t.rain) ? t.fieldTested || t.metBoy && t.joinedPlan : t.athleteAtMeal) ||
            t != null && t.day >= 6 && t.sawLatch && !t.heardApology && NeighborAtShelter(t);

        internal static bool ComicAtShelter(SummerStoryState t) =>
            PicnicVisible(t);

        internal static bool PhotographerAtView(SummerStoryState t) =>
            t != null && t.day >= 2 && t.day <= 7 && t.minuteOfDay < 18 * 60 && t.guideDay == t.day && t.borrowedDay == t.day;

        internal static bool PhotographerAtShelter(SummerStoryState t) =>
            t != null && !PhotographerAtView(t) &&
            (PicnicVisible(t) && (string.IsNullOrEmpty(t.rain) ? t.cameraPromised : t.cameraAtMeal)
             || t.day >= 6 && t.day <= 7 && t.photoTaken && t.photoDeveloped && !t.photoGiven && !t.photoReturned);

        internal static bool NeighborAtPark(SummerStoryState t) =>
            t != null && t.day == 6 && !t.witnessedBurial &&
            (t.visitedGate || t.neighborReachedGate || t.volunteeredGate || t.letterWhere == "neighbor" || t.pendingPlane || t.invitedToHill && !t.sawLatch);

        internal static bool NeighborAtShelter(SummerStoryState t) =>
            t != null && (t.day == 4 || PicnicVisible(t) ||
             t.day == 6 && t.sawLatch && !NeighborAtPark(t) && !t.witnessedBurial ||
             t.day == 7 && (t.sawLatch || t.seatWaited || t.sentWord || t.leftEarly || t.delivered || t.picnicPostponed));

        static SummerStoryBeat RainPlace(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            if (c == "waitRoofHome") return WaitAndWalkHome(s, id);
            if (id == Shelter && c == "readPicnicTrace" && PicnicLeftTraces(t)) return ReadPicnicTrace(t);
            if (id == Shelter && c == "watchPicnic" && GroupAtPicnic(t)) return WatchPicnic(t);
            if (id == Shelter && c == "askPicnic" && GroupAtPicnic(t) &&
                PicnicClock(t) <= LastLunch && string.IsNullOrEmpty(t.rain))
            {
                // "Join us now" is not a promise made on Saturday.
                t.noticedSundayTable = true;
                t.nearPaper = false;
                var offer = SeatOffer(t);
                if (t.sundaySky != "storm" && PicnicClock(t) >= Noon) offer.text = "她往里挪了挪饭盒：「来都来了，一起吃点？」" + offer.text;
                return offer;
            }

            bool ballEncounter=id==Shelter&&c==""&&StreetBallPilot.AtRainArcade(s);
            var beat = RainPlaceContent(s, id, c);
            if (c != "" || beat.destination != "" || beat.challengeId != "") return beat;
            if(ballEncounter&&!beat.closeDialogue)AddBallArcadeGreeting(s,beat);
            if (id == Shelter && !t.attendedMeal && !t.picnicPostponed)
            {
                if (!t.leftEarly && GroupAtPicnic(t) && string.IsNullOrEmpty(t.rain))
                {
                    t.noticedSundayTable = true;
                    AddBenchOption(beat, "watchPicnic", "站在廊柱旁看一会儿");
                }
                else if (PicnicLeftTraces(t))
                    AddBenchOption(beat, "readPicnicTrace", t.readSundayTrace ? "再看看凳缝里的纸" : "蹲下看看凳缝里的纸角");
            }
            if (CanWaitUnderRoof(t, id))
                AddBenchOption(beat, "waitRoofHome", "在檐下等雨小些，直接回家（最多一刻钟）");
            return beat;
        }

        static SummerStoryBeat RainPlaceContent(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            if (id == Bike) return BikeShed(s, c);
            if (id == Shelter && t.day == 5 && c == "waitNoon")
            {
                PassTime(s, Noon);
                return RainPlaceContent(s, id, "");
            }
            if (id == Shelter && t.day == 5 && c == "takeString" && t.delivered)
            {
                t.keptClothString = true;
                t.stringLeftBehind = false;
                return Say(Neighbor, "她松开手。我把绳子绕在手腕上，桌布留给她。");
            }
            if (id == Shelter && t.day == 5 && c == "leaveString" && t.delivered)
            {
                t.stringLeftBehind = true;
                return Say(Neighbor, "她把绳子盘成个小圈，塞在衣兜里。「那你先别找它啊。」");
            }

            t.shelterSeen = true;
            if (id == Shelter && t.day == 5 && t.sundaySky == "storm")
            {
                if (c == "askHost") return StormInvitation(t);
                if (c == "enterStorm") return EnterStormRoom(t);
                if (c == "leaveStorm" && t.stormRoomVisited) return LeaveStormRoom(t);
                if (t.stormRoomVisited && (c == "indoorHand" || c == "indoorKeepString" || c == "indoorLeaveString" ||
                    c == "indoorWait" || c == "indoor" || c == "pose" || c == "rabbit"))
                    return StormRoomAction(s, c);
                if (c == "" && t.stormRoomVisited && !t.picnicPostponed &&
                    (string.IsNullOrEmpty(t.rain) || t.indoorMeal))
                    return Say("长廊", "饭盒已经挪进屋里，长凳空着。",
                        CanEnterStormRoom(t) ? ("enterStorm", "到她家门口") : default,
                        t.indoorMeal ? default : ("later", "先走开"));
            }
            if (t.day == 4)
            {
                if (c == "") return Say("长廊", "隔壁女孩正踩着长凳比划桌子的宽度。", ("rainInvite", "「你忙什么呢？」"));
                return RainHome(s, c);
            }
            if (t.day >= 6 && PhotographerAtShelter(t) && c != "askLunch" && c != "listen" && c != "towelAnswer")
            {
                if (c == "giveBackPrint" && t.sawClassPicture)
                {
                    t.photoReturned = true;
                    return Say(Photographer, "她把纸边抹平，小心地放回信封。「那我先去街上啦。」");
                }
                if (c == "keepPrint" && t.sawClassPicture)
                {
                    t.photoGiven = true;
                    return Say(Photographer, "「多洗了一张，给你。」我拿指头捏住白边，夹进书里。");
                }
                if (c == "print")
                {
                    t.sawClassPicture = true;
                    string count = t.photoPeople == 4 ? "四" : t.photoPeople == 5 ? "五" : t.photoPeople == 3 ? "三" : t.photoPeople.ToString();
                    return Say(Photographer, "照片里挤着" + count + "个人。" +
                        (t.inPhoto ? "她说，快门响的时候，我还攥着她的袖子。" : "长凳那头有个空位，照片里没有我。"),
                        ("keepPrint", "接过她递来的那一张"), ("giveBackPrint", "看完，还给她"), ("later", "等一会儿再拿"));
                }
                return Say(Photographer, t.sawClassPicture ? "「这张还给你留着呢。」" :
                    t.leftEarly ? "「那天你先走了。等雨小了我们才拍的，你看。」" : "「洗出来啦。这一回总算挤进去了！」",
                    ("print", "看看合照"), NeighborAtShelter(t) ? ("askLunch", "问问隔壁女孩那天的午饭") : default);
            }
            if (t.day >= 6 && NeighborAtShelter(t))
            {
                if (!t.sawLatch)
                    return Say(Neighbor, t.picnicPostponed ? "「幸好咱们说好改天。你看，凳子底下现在还有水呢。」" :
                        t.leftEarly ? "「那天你走得好快。喊你拿袋子，你都没听见。」" :
                        t.sentWord ? "「你说过不留座，我就把凳子让给别人了。」" :
                        t.seatWaited ? t.stormRoomVisited ? "「我看你进了屋，后来找你时就不在了。下回走时跟我说一声呀。」" :
                            "「我从头等到收桌。下次不来，敲两下窗也行呀。」" :
                        t.stringLeftBehind ? "你的绳圈在我兜里。桌布晾在我家门口啦。" : t.delivered ? "你送来的桌布晾起来了。" : "你看那块板，坐下去会咯吱响。");
                if (c == "towelAnswer" && t.heardApology) return Say(Neighbor, "明天还你行不行？她用毛巾抹了抹盒扣。");
                if (c == "listen")
                {
                    t.heardApology = true;
                    return Say(Player, "我家这条不掉毛。你袋子擦过没有？他把一块叠得不齐的干毛巾递过去。", ("towelAnswer", "看看她怎么接"));
                }
                return Say(Neighbor, t.heardApology ? "她拿纸比画着下一块面包的大小。" :
                    t.spokeUp || t.showedStar ? "「你那天看见没？我那个扣子，后来自己又开了。」" : "「下回，吃的自己带啊。」",
                    !t.heardApology ? ("listen", "看看他手里拿的是什么") : default);
            }
            if (t.day != 5) return Say("长廊", PicnicLeftTraces(t) ?
                "长凳上没人。一角叠过的纸夹在两块木板中间。" : "檐子够宽。要是下起雨，躲在里面也淋不着。");
            if (t.picnicPostponed) return Say("长廊", "我们说好了改天再吃。长凳空出来了。");
            if (t.leftEarly) return Say("长廊", GroupAtPicnic(t) ?
                "那头还听得到说话声。我已经告过别，不再去凳子上占位置。" : "我已经离了席，赶不上剩下那顿了。");
            if (c == "" && string.IsNullOrEmpty(t.rain) && GroupAtPicnic(t) &&
                (!t.invited || PicnicClock(t) > LastLunch)) return MeetPicnic(t);
            if ((string.IsNullOrEmpty(t.rain) && (LunchClosed(t) || !t.invited && !GroupAtPicnic(t)) &&
                 c != "sit" && c != "indoor") || (!string.IsNullOrEmpty(t.rain) && t.rain != "picnic"))
                return Say("长廊", PicnicLeftTraces(t) ? "饭盒已经收走了。凳板的夹缝里露着一角叠过的纸。" :
                    IsWet(t) ? "雨水从空长凳的缝里漏下来。" : "长凳上空着，连麻雀也没来。");
            if (t.indoorMeal) return IndoorTable(t, c);
            if (t.attendedMeal && !PicnicVisible(t) && c == "") return Say("长廊", "长凳上只剩下几粒面包屑。");
            if (c == "lookLatch" && t.sawLatch) return Say(Neighbor, "先别扔，我看看里面。你手上都是渣。", ("help", "拿干纸垫一下"), t.bagged ? ("star", "「早上封的那袋我来拆。」") : default, ("later", "在她旁边坐会儿"));
            if (t.attendedMeal && c != "help" && c != "star" && c != "timer" && c != "outsideFrame")
                return AfterLunch(t);
            switch (c)
            {
                case "hand":
                    if (t.sundaySky == "storm") return StormPorch(t);
                    if (!t.bringCloth || !t.carriedPicnicCloth || t.delivered) return Say(Neighbor, "你两手空着呀。是先过来看看吗？");
                    t.delivered = true;
                    t.carriedPicnicCloth = false;
                    return Say(Neighbor, "就放这儿，谢谢。绳子你拿走不？",
                        ("takeString", "接回绳圈"), ("leaveString", "「你连布一起收吧。」"), ("later", "只送桌布，先走"));
                case "word":
                    t.sentWord = true;
                    return Say(Neighbor, "「那我就不留位子了。你要去车棚的话趁现在！」");
                case "seat":
                    t.nearPaper = false;
                    return SeatOffer(t);
                case "pinPage":
                    t.paperPinned = true;
                    return SeatOffer(t);
                case "nearPaper":
                    t.nearPaper = true;
                    return Say(Artist, "他挪了挪画本。「你坐这儿，别让麻雀把面包叼走。」" + RainWarning(t, "picnic"),
                        ("sit", "坐在画本旁边吃"), ("seat", "再想想"));
                case "askHost":
                    t.indoorsOffered = true;
                    return Say(Neighbor, "「我家有地方！我刚把大桌子腾出来了。」" + RainWarning(t, "picnic"),
                        PicnicClock(t) < Noon ? ("waitNoon", "等到正午再吃（12:00）") : ("indoor", "跟她进屋"), ("postpone", "还是约个别的日子"), ("later", "先不定"));
                case "postpone":
                    t.picnicPostponed = true;
                    return Say(Neighbor, "好，饭留到改天。她把饭盒收进袋子，朝檐下的人招了招手。") ;
                case "indoor":
                    if (t.sundaySky == "storm") return StormPorch(t);
                    t.rain = "picnic";
                    t.indoorMeal = t.attendedMeal = true;
                    t.sentWord = false;
                    return IndoorTable(t, "");
                case "sit":
                    t.rain = "picnic";
                    t.sandwichesMade = true; // The host brought her handmade sandwiches to this table.
                    t.athleteAtMeal = t.fieldTested || t.metBoy && t.joinedPlan;
                    t.cameraAtMeal = t.cameraPromised && !PhotographerAtView(t);
                    t.sentWord = false;
                    if (!ForecastWet(t))
                    {
                        t.satByComic = t.nearPaper;
                        if (t.satByComic) t.metComic = true;
                        return DryLunch(t);
                    }
                    t.teamReady = t.bagged && (OldPicnic(t) ? SummerChallenge.Equipped(s, "team") : SummerChallenge.Knows(s, "team"));
                    if (t.covered)
                    {
                        t.attendedMeal = true;
                        t.movedBook = t.movedParcel = true;
                        return AfterLunch(t, "躲进屋檐，旧袋子一套，纸包严严实实。我腾出手，把漫画也抱进了怀里。");
                    }
                    break;
                case "together": return OldPicnic(t) ? Play(t, Shelter, "rain_team") : WetMethods(s, c);
                case "bothEnds": case "seeFlow": case "callHer": return WetMethods(s, c);
                case "saveLunch": return AtBench(t, "rain_package");
                case "saveBook": return AtBench(t, "rain_comic");
                case "early":
                    LeaveMeal(t);
                    return Say(Child, "我先走了。雨打得紧，走出两步，他们后来说什么就听不清了。");
                case "timer":
                case "outsideFrame":
                    if (t.cameraAtMeal && !t.photoTaken)
                    {
                        TakePicture(t, c == "timer");
                        return Say(Photographer, (t.inPhoto ? "我给她让出半个位置。" : "我站到相机后面，朝他们挥手。") +
                            "她拧了定时器，跑回来，鞋底在地上打了个滑。咔嚓。「别急，过几天才洗得出来。」");
                    }
                    return AfterLunch(t);
                case "star":
                    t.showedStar = true;
                    return AfterLunch(t, "我把早上封好的星星拿给她。她捏了捏袋角：「这个别拆，我想拿回家给我妈看。」");
                case "help":
                    t.spokeUp = true;
                    return AfterLunch(t, "他洗了手，蹲下来。「我说扔的是泡烂那几块。」他试着从两边一起扣，她把饭盒往回挪了一点，又停住了。");
                case "stay":
                    t.attendedMeal = true;
                    if (t.sandwichesMade && t.wetLunch && t.athleteAtMeal)
                    {
                        t.dismissedLunch = true;
                        t.sawLatch = true;
                        return Say(Player, "都成糊糊了，扔了算了。隔壁女孩把湿纸包端回自己面前。", ("lookLatch", "看看她手上的饭盒"), ("later", "不插话"));
                    }
                    return AfterLunch(t, t.wetComic ? "他小心地分开粘住的两页。她把一块没湿的面包递过去。" :
                        t.wetLunch ? "湿掉的几块收起来，不再分吃了。" : "「你拿这头，我拿那头。」所有东西都搬到了干燥的檐下。");
            }
            if (t.rain == "picnic")
            {
                if (t.movedBook || t.movedParcel) return AfterBench(t);
                return WetBench(s);
            }
            if (t.sundaySky == "storm") return StormPorch(t);
            return Say(Neighbor, t.delivered ? "「桌布铺好啦。」" : t.bringCloth && !t.carriedPicnicCloth ? "布还在家？没事，先过来看看也行。" : t.joinedPlan ? "我给你挪出一截凳子。不挨着那块翘起的木板。" : "她把饭盒摆在长凳上，漫画男孩连吃饭都带着画本。" +
                (t.fieldTested || t.joinedPlan && t.metBoy ? "抱球的男孩正往这儿跑。" : ""),
                t.bringCloth && t.carriedPicnicCloth && !t.delivered ? ("hand", "把桌布递给她") : default,
                t.joinedPlan && !t.sentWord ? ("word", "告诉她我今天不留下") : default, ("seat", "问问什么时辰开饭"), ("later", "先走开一会儿"));
        }

        static bool CanEnterStormRoom(SummerStoryState t) =>
            t.day == 5 && t.sundaySky == "storm" && t.stormHostAgreed && !t.picnicPostponed &&
            string.IsNullOrEmpty(t.rain) && PicnicClock(t) < SundayFinish;

        static SummerStoryBeat StormPorch(SummerStoryState t)
        {
            if (!GroupAtPicnic(t) && !CanEnterStormRoom(t))
                return Say("长廊", "长凳已经收空。雨从凳缝漏了下去。");
            return Say(Neighbor, t.stormHostAgreed ?
                "她把饭盒往怀里收了收：「从廊头那扇门进来。我家桌子空着。」" :
                "她抱着饭盒退到檐下：「先别摆桌。咱们商量一下往哪儿搬。」",
                CanEnterStormRoom(t) ? ("enterStorm", "跟她进屋") : ("askHost", "问她家里能放下吗"),
                PicnicClock(t) < Noon ? ("waitNoon", "在檐下等到正午（12:00）") : default,
                ("postpone", "提议换个日子"), ("later", "先离开"));
        }

        static SummerStoryBeat StormInvitation(SummerStoryState t)
        {
            // Yesterday's tentative offer is not permission to enter a closed or empty home today.
            if (!GroupAtPicnic(t) || !string.IsNullOrEmpty(t.rain)) return StormPorch(t);
            t.stormHostAgreed = true;
            return Say(Neighbor, "「我家桌子空。我先把饭盒端过去，你愿意就跟我来，不方便就改天。」",
                ("enterStorm", "跟她进屋"), PicnicClock(t) < Noon ? ("waitNoon", "在檐下等到正午（12:00）") : default,
                ("postpone", "还是约个别的日子"), ("later", "先不定"));
        }

        static SummerStoryBeat EnterStormRoom(SummerStoryState t)
        {
            if (!CanEnterStormRoom(t)) return StormPorch(t);
            t.stormRoomVisited = true;
            return StormRoom(t, "她推开门。我跟着饭盒进了屋。门关上，雨声一下子低了。");
        }

        static SummerStoryBeat StormRoom(SummerStoryState t, string line)
        {
            bool hasCloth = t.bringCloth && t.carriedPicnicCloth && !t.delivered;
            int time = PicnicClock(t);
            var beat = Say(Neighbor, line,
                hasCloth ? ("indoorHand", "把带来的桌布交给她") : default,
                time >= Noon && time <= LastLunch ? ("indoor", "留下来吃这顿午饭") : default,
                time < Noon ? ("indoorWait", "在屋里等到正午（12:00）") : default,
                ("leaveStorm", t.delivered ? "只送桌布，跟她告别" : "不留座，先出去"));
            beat.showNeighborKitchen = true;
            return beat;
        }

        static SummerStoryBeat LeaveStormRoom(SummerStoryState t)
        {
            if (t.joinedPlan && !t.attendedMeal) t.sentWord = true;
            return Say("长廊", t.attendedMeal ? "我跟她道过别，退回檐下。" : t.delivered ?
                "「我只送桌布，不留座啦。」她把布往桌心挪了挪。我退回檐下，门在身后合上。" :
                "「不用给我留位置。」她点点头。我退回檐下，门在身后合上。",
                ("later", "回长廊"));
        }

        static SummerStoryBeat StormRoomAction(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (c == "indoorWait")
            {
                PassTime(s, Noon);
                return StormRoom(t, "钟走到十二点。她摸了摸饭盒盖，还是温的。");
            }
            if (c == "indoorHand")
            {
                if (!t.bringCloth || !t.carriedPicnicCloth || t.delivered) return StormRoom(t, "她把空着的桌面擦了一遍。");
                t.delivered = true;
                t.carriedPicnicCloth = false;
                var receipt = Say(Neighbor, "「正好，我先铺好，省得弄湿桌面。」她接过桌布，手里还捏着绕布的绳圈。",
                    ("indoorKeepString", "拿回绳圈"), ("indoorLeaveString", "绳圈也留给她"), ("leaveStorm", "只送桌布，跟她告别"));
                receipt.showNeighborKitchen = true;
                return receipt;
            }
            if (c == "indoorKeepString" || c == "indoorLeaveString")
            {
                t.keptClothString = c == "indoorKeepString";
                t.stringLeftBehind = !t.keptClothString;
                return StormRoom(t, t.keptClothString ? "我把绳圈绕回手腕。她把桌布抹平，饭盒还没打开。" :
                    "她把绳圈收进衣兜。桌布铺好了，饭盒还没打开。");
            }
            if (c == "indoor")
            {
                t.rain = "picnic";
                t.indoorMeal = t.attendedMeal = true;
                t.sentWord = false;
            }
            var meal = IndoorTable(t, c == "indoor" ? "" : c);
            meal.showNeighborKitchen = true;
            AddBenchOption(meal, "leaveStorm", "跟她告别，回长廊");
            return meal;
        }

        internal static bool UnfinishedMeal(SummerStoryState t) => t.day == 5 && t.rain == "picnic" &&
            !t.leftEarly && !t.attendedMeal;

        static void LeaveMeal(SummerStoryState t)
        {
            if (!UnfinishedMeal(t)) return;
            t.leftEarly = true;
            t.mealEndMinute = 0;
        }

        static SummerStoryBeat IndoorTable(SummerStoryState t, string c)
        {
            if (c == "pose")
            {
                t.indoorPose = true;
                return Say(Artist, "我学他把脸埋到桌面上。他举着铅笔看了看：「你没有鼻子吗？」等笑够了再出来，长廊的水已经干了一半。");
            }
            if (c == "rabbit")
            {
                t.shadowRabbit = true;
                return Say(Neighbor, "我竖起两根手指。她把手往灯前凑了凑，兔子耳朵一下子长到天花板上。再回到檐下，雨已经小了。");
            }
            if (t.indoorPose || t.shadowRabbit) return Say(Neighbor, t.indoorPose ?
                "他画里多了个趴在桌上笑的人。面包一片也没湿。" : "她把兔子留在墙上，我掰给它一小块面包。");
            return Say(Neighbor, (t.stormRoomVisited ? "她把饭盒垫稳，掀开盖子。" : "穿过长廊就是她家。") + (t.delivered ? "桌布卷起一角。" : "她找来报纸铺桌。") +
                (t.metComic ? "有人拿漫画来压，他一把抽走：「用你自己的！这本我借的！」" : "她把台灯挪了挪，手指的影子跳到墙上去了。"),
                t.metComic ? ("pose", "学漫画里的人，趴到桌上") : default, ("rabbit", "用手比一只兔子"));
        }

        static void TakePicture(SummerStoryState t, bool join)
        {
            // The girl sets a timer, so she is in the frame. A guest list is not evidence of a photograph.
            t.photoTaken = true;
            t.inPhoto = join;
            t.photoPeople = 3 + (t.athleteAtMeal ? 1 : 0) + (join ? 1 : 0);
        }

        static SummerStoryBeat AfterLunch(SummerStoryState t, string line = "")
        {
            if (string.IsNullOrEmpty(line)) line = t.sawLatch && !t.spokeUp ? "她把饭盒收进书包。" :
                t.photoTaken ? "她把相机收好，胶卷得等几天才洗得出来。" : "她折好最后一张纸，把碎屑拢进袋里。";
            if (!t.cameraAtMeal || t.photoTaken) return Say(Neighbor, line);
            return Say(Photographer, line + (ForecastWet(t) ? "雨小了。" : "她举起相机。") + "「你也挤过来呀！」",
                ("timer", "给她留个位置，等定时器响"), ("outsideFrame", "我不拍，帮你们看着相机"), ("later", "先歇会儿"));
        }

        static SummerStoryBeat AtBench(SummerStoryState t, string result)
        {
            t.movedBook = result == "rain_both" || result == "rain_comic";
            t.movedParcel = result == "rain_both" || result == "rain_package";
            t.wetLunch = t.movedBook && !t.movedParcel;
            t.wetComic = !t.movedBook && t.movedParcel;
            if (t.wetComic || t.wetLunch) t.learnedRainCare = true;
            return AfterBench(t);
        }

        static SummerStoryBeat AfterBench(SummerStoryState t) => Say("长凳", t.wetLunch ?
            "漫画躲过水，纸包的一角却泡透了。" + (t.bagged ? "星星那小包封着口，还是干的。" : "") :
            t.wetComic ? "我把纸包举起来，漫画下沿湿了一排。" : "她点了头。一人托起一端，纸包和漫画都没湿。",
            ("early", "帮到这里，提前走"), ("stay", "坐下来吃"));

        static SummerStoryBeat BikeShed(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (t.day == 2 && t.earlyRide && !t.warnedEarly && !t.waitedForDad)
            {
                if (c == "waitDad")
                {
                    t.waitedForDad = true;
                    return Say(Child, "我数了三回棚顶的铆钉。阳光从前轮爬到了车铃上，还是没见着爸爸。");
                }
                if (t.minuteOfDay < 720) t.visitedMorningShed = true;
                // A prepaid morning wait may finish at noon. Only gate a fresh invitation.
                if (t.minuteOfDay >= 720)
                    return Say("车棚", "约的是上午。车还锁着，隔壁饭菜的香味都飘来了。", ("goHome", "回家问一句"), ("later", "出去逛逛"));
                return Say("车棚", "约的就是今天上午。车已经在里面了。", ("waitDad", "坐在棚边等爸爸"), ("goHome", "先回家问一句"));
            }
            if (t.day == 2 && t.warnedEarly) return Say("车棚", t.fatherWarnedInPerson ? "爸爸出门前就说了今天不来。锁还扣着。" : "妈妈带的话赶在前面。车棚里没人，我按了一下铃。");
            if (t.day == 2 && t.waitedForDad) return Say("车棚", "我数过的那排铆钉进了阴影，还是没有人来。");
            if (c == "rideLesson") return LearnRide(t);
            if (!OldPicnic(t) && (t.day == 4 || t.day == 6 || t.day == 7 && t.wheelFixed ||
                                 t.day == 5 && t.wheelFixed && t.rain != "bike"))
                return RepairVisit(s, c);
            if (t.day != 5) return Say("车棚", "车铃上挂了两滴水。手指一点，叮。");
            if (c == "shedLeave") LeaveMeal(t);
            if (UnfinishedMeal(t)) return Say("车棚门口", "饭还没吃完。要走，也赶不上整个下午了。",
                ("shedLeave", "只看一眼爸爸收车，先离席"), ("later", "回长廊接着帮忙"));
            if (!string.IsNullOrEmpty(t.rain) && t.rain != "bike") return Say("车棚", t.ridePromise && !t.dadSentWord ? "只赶上收车。爸爸把轮子扶正了。" : "车子已经靠在棚里。");
            if (string.IsNullOrEmpty(t.rain) && LunchClosed(t) && c != "startWheel") return Say("车棚", "扳手已经收进箱子，车子也上了锁。");
            if (t.wheelGame && t.wheelAtTop) return Say("爸爸", "「还想再转？饭都要凉了。」", Lesson(t));
            switch (c)
            {
                case "dadWord":
                    t.dadSentWord = true;
                    return Say("爸爸", "「行，知道了。我先把气打好。天气晴了，咱俩再骑。」");
                case "startWheel":
                    t.rain = "bike";
                    t.dadAtShed = true;
                    t.dadSentWord = false;
                    break;
                case "check":
                    t.wheelFixed = t.fixedWheelTogether = true;
                    SummerChallenge.Learn(s, "split", "我先按住铃再转轮。吱呀声还在，原来是轮圈擦着了。");
                    return Say("爸爸", "铃不响了。车轮每转一圈，还吱呀一声。爸爸顺着我指的地方调好轮圈。" + (IsWet(t) ? "外面雨下得正响。等路干了再来学骑车。" : "我俩蹲在轮子两边。"), ("wheel", "比比谁能把气门嘴停在正上面"), Lesson(t));
                case "wheel":
                    t.wheelSpun = true;
                    var spin = Say("车轮", "手掌轻轻一拨。等气门嘴到了最上面，就按住。",
                        ("wheelTop", "气门嘴停在正上方"), ("wheelMiss", "偏了一点"));
                    spin.spinWheel = true;
                    return spin;
                case "wheelTop":
                case "wheelMiss":
                    t.wheelGame = true;
                    t.wheelAtTop = c == "wheelTop";
                    return Say(Child, (t.waitedForDad ? "「你先别走。」" : "") +
                        (t.wheelAtTop ? "气门嘴正好指着十二点。爸爸弯下腰，跟我一起仰头看。" + (t.rideLearned ? "" : "我们一步也没骑出去。") :
                         "没在十二点停住。爸爸一弯腰，把脑袋也歪到了气门嘴那一边。「这不就正了吗？」"),
                        !t.wheelAtTop ? ("wheel", "再拨半圈，跟他比一回") : default, !t.wheelAtTop ? ("later", "就这么歪着吧") : default, Lesson(t));
            }
            if (t.rain == "bike") return t.wheelFixed ? Say("爸爸", t.wheelGame ? "他把凳子让出来。「要不要再来？」" : "「那咱们比这个？」", ("wheel", "把气门嘴停在十二点"), Lesson(t)) :
                Say("车棚里", "铁皮顶下，铃声混着一阵吱呀声。爸爸把耳朵凑到车轮旁边。「一处一处听。」", ("check", "先按住铃，再转轮子"));
            return Say("爸爸", (t.ridePromise && !t.dadSentWord ? "「说好了的。我等着呢。」" : "爸爸刚推出车来，碰巧还有空。") + "一起试车？" + RainWarning(t, "bike"),
                ("startWheel", "和爸爸一起修车"), t.ridePromise && !t.dadSentWord ? ("dadWord", "先告诉爸爸今天不跟他骑了") : default,
                ("later", "先等等"));
        }
    }
}
