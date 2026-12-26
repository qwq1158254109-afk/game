using System;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        internal const string IcePopId = "summer_ice_pop";
        internal const int IcePopPrice = 1;

        internal const string SodaId = "summer_orange_soda", HawId = "summer_haw_flakes";
        internal static string IcePopBlockReason(GameSessionState state) => CounterBlockReason(state, IcePopId);

        internal static string CounterBlockReason(GameSessionState state, string id)
        {
            if (id != IcePopId && id != SodaId && id != HawId) return "商品缺货";
            var story = state?.summerStory;
            string place = state?.locationState?.currentLocationId;
            // Both the old interior and the street counter use the same dated stock and wallet.
            // The hillside shares a map ID with the street, but never contains a counter.
            bool laterSeason=GrowthOrdinary.Started(state);
            if (!SummerHomeOpening.IsActive(state) || story == null || (!laterSeason && (story.day < 1 || story.day > 7)) ||
                (place != "location_shop" && (place != "location_park" || story.outdoor)) ||
                !string.IsNullOrEmpty(story.pendingId) || !string.IsNullOrEmpty(story.pendingChallenge))
                return "冰柜暂未营业";
            if (!laterSeason && StoreClosed(story)) return ShutterNote;
            int last = id == IcePopId ? story.iceDay : id == SodaId ? story.sodaDay : story.hawDay;
            if (laterSeason ? (GrowthOrdinary.Stock(state.summerChallenge) & FoodBit(id)) != 0 : last == story.day) return "今天卖完了";
            return state.playerState == null || state.playerState.money < (id == SodaId ? 2 : 1) ? "余额不足" : null;
        }

        internal static bool TryBuyIcePop(GameSessionState state, out string message)
        {
            message = IcePopBlockReason(state);
            if (message != null) return false;
            state.playerState.money -= IcePopPrice;
            MarkFood(state, IcePopId);
            int gain = Math.Max(0, Math.Min(8, state.playerState.maxEnergy - state.playerState.energy));
            state.playerState.energy += gain;
            message = "大爷用热抹布把冰棍从霜里松开。\n冰棍当场吃，不放进背包。" + (gain > 0 ? "精力+" + gain : "");
            return true;
        }

        static int FoodBit(string id) => id == IcePopId ? 1 : id == SodaId ? 2 : 4;
        static void MarkFood(GameSessionState s,string id)
        {
            if (GrowthOrdinary.Started(s)) { GrowthOrdinary.MarkStock(s.summerChallenge, FoodBit(id)); return; }
            if (id==IcePopId) s.summerStory.iceDay=s.summerStory.day;
            else if(id==SodaId) s.summerStory.sodaDay=s.summerStory.day;
            else s.summerStory.hawDay=s.summerStory.day;
        }

        internal static bool TryBuyCounterFood(GameSessionState s, string id, out string message)
        {
            if (id == IcePopId) return TryBuyIcePop(s, out message);
            message = CounterBlockReason(s, id);
            if (message != null) return false;
            var p = s.playerState;
            if (id == SodaId)
            {
                int gain = Math.Max(0, Math.Min(12, p.maxEnergy - p.energy));
                p.money -= 2; p.energy += gain; MarkFood(s, SodaId);
                message = "喝完汽水，把空瓶放回柜台。精力+" + gain;
            }
            else
            {
                int gain = Math.Max(0, Math.Min(3, 100 - p.mood));
                p.money -= 1; p.mood += gain; MarkFood(s, HawId);
                message = "山楂片在舌尖慢慢化开。心情+" + gain;
            }
            return true;
        }

        static SummerStoryBeat Street(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            t.wentOut = t.streetSeen = t.inStreet = true;
            t.outsideDay = t.day;
            if (Due(t))
            {
                if (id == Comic) return Say("店边", "画板不在这儿。他跟我说好了：" + Where(t) + "。");
                if (id == Shop && t.meetPlan == "pickup")
                {
                    if (c == "take") return Meet(t);
                    if (c == "") return Say(Artist, "他把一粒石子踢到我脚边。「比比谁能一直踢到那两棵树下？」",
                        ("take", "接上他，一起走"), StoreClosed(t) ? default : ("askElder", "先和大爷说两句"), ("later", "我去旁边看看"));
                }
                if (id == Brick && t.meetPlan == "blue")
                {
                    if (c == "found") return Meet(t);
                    return Say(Artist, "墙角探出半个脑袋。图纸的窄边让他攥得皱巴巴的。", ("found", "走到蓝砖边叫他"));
                }
                if (id == Wall && t.meetPlan == "clap")
                {
                    if (c == "clap")
                    {
                        t.clapAnswered = true;
                        return Say("墙后", "啪，啪。那边先静了一下。啪，啪，啪！多拍了一下。到缺口去找他。");
                    }
                    return t.clapAnswered ? Say("墙后", "他已经回过暗号了。脚步声往缺口去了。") :
                        Say("墙根", "隔着一堵墙看不到人。", ("clap", "照说好的，拍两下手"));
                }
                if (id == Gap && t.meetPlan == "clap" && t.clapAnswered)
                {
                    if (c == "found") return Meet(t);
                    return Say(Artist, "缺口后头，他还在笑。", ("found", "「你怎么多拍一下？」"));
                }
            }

            if (id == Shop || id == Counter)
            {
                if (c == "shopExit") return Go(t, "park_shop");
                if (StoreClosed(t)) return Say("门上的木牌", ShutterNote,
                    id == Counter ? ("shopExit", "回到店门外") : default);
                if (c == GrowthFirstExperience.Look && id == Shop && GrowthFirstExperience.CanSurvey(s))
                {
                    s.summerChallenge.noticedStoreSign = true;
                    return Say(Child, "从店门口回头，街角还在墙后面。我记住招牌的位置，再往蓝砖那头走走看。");
                }
                if (c == "elderRoom")
                {
                    t.shopMadeRoom = true;
                    return Say("小卖部大爷", "成，就这么宽。大爷侧过身，抱着两只空箱从我面前过去。");
                }
                if (c == "askTrees")
                {
                    t.heardTrees = true;
                    return Say("小卖部大爷", "「球滚出来的那个豁口，往上走，两棵树挨着。前头卸货，别走车道。」他用空箱子的棱比了个弯。");
                }
                if (c == "askTruck")
                {
                    t.heardDetour = true;
                    return Say("小卖部大爷", "「今天得绕后巷，前头卸不了货。」大爷把空箱朝后门一推。");
                }
                return Say("小卖部大爷", t.wentByBell && !t.heardDetour ? "叮铃！大爷拿车铃催搬箱子的人让道。冰柜的盖子冒着一层雾。" : t.shopMadeRoom ? "门边空出来了，大爷弯腰把最底下那只空箱摞正。" : "大爷扶住最上面那只空箱：「劳驾，门口给我空一小块。」",
                    id == Counter ? ("shopExit", "回到店门外") :
                        GrowthFirstExperience.CanSurvey(s) && !s.summerChallenge.noticedStoreSign ? (GrowthFirstExperience.Look, "抬头看看店招，再认认路") : default,
                    !t.heardDetour ? ("askTruck", "问问送冰棍的车") : default,
                    !t.heardTrees && !t.lotSeen ? ("askTrees", "问问墙后头能不能走") : default,
                    !t.shopMadeRoom ? ("elderRoom", "让开箱子前的路") : ("later", "先到旁边走走"));
            }
            if (id == Comic) return Drawing(s, c);
            if (id == Girl) return Camera(s, c);
            if (id == Ball) return OldField(s, c);
            if (id == Lot && t.day == 4 && t.meetDone && t.meetDay == 4 && !t.invited && c == "invite") return Invite(t, true);
            if (id == Lot) return NewField(t, c);
            if (id == Wall)
            {
                bool echo = t.minuteOfDay >= 19 * 60 && !t.heardNightEcho;
                if (c == "nightEcho" && echo)
                {
                    t.heardNightEcho = true;
                    return Say("矮墙边", "啪。远处的门洞把那一声轻轻送了回来。我屏住气，才又听见墙根的虫声。");
                }
                if (ButtonExposed(t))
                {
                    t.noticedButton = true;
                    if (c == "pickButton")
                    {
                        t.collectedButton = true;
                        return Say(Child, "一枚小小的黄铜按扣，背面还压着一点蓝布。跟画本夹子的颜色一样。");
                    }
                    return Say("短墙边", "雨水冲掉了墙脚的灰。一小点铜色在窄缝里晃。", ("pickButton", "拨开叶子，捡起来"),
                        echo ? ("nightEcho", "拍一下手，听巷尾的回声") : default, ("later", "让它留在这里"));
                }
                return Say("墙根", t.minuteOfDay >= 1140 ? "灯一盏接一盏地亮。墙里虫子叫一声，墙外也应一声。" :
                    "在这里说话，尾音像是被另一头的人又学了一次。",
                    echo ? ("nightEcho", "拍一下手，听巷尾的回声") : default);
            }
            if (id == Brick && GrowthFirstExperience.CanSurvey(s) && s.summerChallenge.noticedStoreSign)
            {
                if (c == GrowthFirstExperience.Confirm && GrowthFirstExperience.RecordOldStreet(s))
                    return Say(Child, "店招被墙挡住了，但这一块蓝砖不会认错。下次回来，沿它拐过墙就到小卖部。\n《抓住特征》已记进卡册的「我的经历」。");
                return Say("墙角", "绕过来，店招已经看不见了。一排灰砖里只有一块是蓝的。",
                    (GrowthFirstExperience.Confirm, "回身认一遍：沿蓝砖转弯，回去就是小卖部"), ("later", "不特意记，接着逛"));
            }
            if (id == Brick) return Say("墙角", "一地灰砖里，只有这一块蓝得发亮。");
            if (id == Gap)
            {
                t.heardTrees = true;
                return Say("墙的缺口", t.day >= 3 ? "新围板堵了近路。沿外墙往上绕，还能过去那两棵树。" :
                    "从这儿往右是蓝砖，再往上有两棵树。闷响是从围墙那边传来的。");
            }
            return Say("老街", "头顶一片树影晃过去。");
        }

        static SummerStoryBeat Drawing(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (ComicAtShelter(t)) return Say("店边", "矮凳上只有几粒橡皮屑。长廊那头有人在翻画本。");
            bool alreadyMet = t.metComic;
            t.metComic = true;
            if (c == "tryArrow" && t.hadMap)
            {
                bool reverse = t.mapKind != "map_shop";
                t.sketchCorrected = false;
                return Say(Artist, reverse ? "他把纸倒过去，从自己那一头拿手指沿右箭头走。「这样是回店里买冰棍吧？」铅笔印还擦得掉。" :
                    "他从店门的方向拿手指试了一遍，指尖正停在树下。「我要是照这个走呢？」",
                    ("fixArrow", reverse ? "擦掉箭头，按他来的方向重画" : "把试对的箭头描清楚"),
                    ("giveSketch", "原样把这张交给他，他自己认路"), ("later", "先不交，草图留在我手里"));
            }
            if (c == "fixArrow" && t.hadMap)
            {
                t.sketchCorrected = true;
                return Say(Artist, "他顺过来拿手指走了一遍。这回到树底下了。纸还摊在我的膝上。", ("giveFixedSketch", "把改好的图递给他"), ("later", "先把图夹回我的本子"));
            }
            if ((c == "giveSketch" || c == "giveFixedSketch" && t.sketchCorrected) && t.hadMap)
            {
                t.sketchReversed = c == "giveSketch" && t.mapKind != "map_shop";
                t.hadMap = false; t.paperGiven = true; t.sketchGivenDay = t.day;
                return Say(Artist, t.sketchReversed ? "他把那根没擦的箭头折进纸里。「行，我自己拿着走一趟。」" :
                    "他从来的那一头又比了一遍，把只有一个箭头的图装进口袋。「等我回来再画球门。」");
            }
            if (t.sketchGivenDay > 0 && !t.heardSketchResult)
            {
                if (t.sketchFollowedDay == 0) return Say(Artist, "图在我兜里呢。我等会儿就沿它走，不用来接我。");
                if (c == "askSketch")
                {
                    t.heardSketchResult = true;
                    return Say(Artist, t.sketchReversed ? "我都走到我奶奶家了！正好还了碗，球门呢？他把那张箭头反了的纸摊开。" :
                        "那两棵树我找到了。一棵上有个疤，像睁着只眼睛。你看，我画进去了。", ("walk", "咱们这次一起走"), ("later", "让他接着画"));
                }
                return Say(Artist, "他把图铺在膝上。不问，我也不知道他那天走到了哪儿。", ("askSketch", "「照那张图走到了吗？」"), ("later", "不打扰他"));
            }
            if (c == "rumorTrees") return Say(Artist, "你还没去呀？那我先不画。他把球门旁边那一格空着。");
            if (t.collectedButton && !t.buttonReturned)
            {
                if (c == "returnButton")
                {
                    t.buttonReturned = true;
                    return Say(Artist, "他把铜扣按回蓝布上，咔嗒一声。画本夹子不再张着嘴了。「我就说，一路都没翻过它，怎么少了个扣！」");
                }
                return Say(Artist, "他用两只手捏着画本夹子。蓝布上有个小圆坑。", ("returnButton", "把在墙根捡到的按扣递过去"), ("later", "我再想想"));
            }
            if (t.day >= 6 && t.indoorPose)
                return Say(Artist, "纸上挤着一桌人，最靠边那张脸正埋在桌板上。「我没给你画鼻子，省得硌。」");
            if (t.day == 4 && c == "invite") return Invite(t, true);
            if (t.day == 4 && !t.invited && (t.meetDone || t.comicWent) && t.day != t.meetDay)
                return Say(Artist, "他把漫画翻到那两棵树。「你看，他们在树下吃了整整一页。」", ("invite", "「那明天呢？」"));
            if (t.meetDone && t.day == t.meetDay) return Say("店边", "他已经往新空地那边去了。");
            if (t.meetDone) return Say(Artist, t.clapAnswered ? "他悄悄敲了三下画板，抬头冲我笑。" :
                t.paperGiven ? "他把上回那张图翻了过来，背面画着两棵比房子还高的树。" : "「上回那颗石子儿，我捡回来当镇纸了。」");
            if (t.meetDay > t.day)
            {
                if (c == "changePickup")
                {
                    t.meetPlan = "pickup"; t.clapAnswered = false;
                    return Say(Artist, "好，换地方了。蓝砖和墙边都不用守。你来店门口，我就站画报架旁边。");
                }
                return Say(Artist, "咱俩说好了，下回" + Where(t) + "。", t.meetPlan != "pickup" ? ("changePickup", "「原来的地方不算了，我改到店口接你，好不好？」") : default, ("later", "这回就这么约"));
            }
            if (t.comicWaited && !t.lateTalk)
            {
                if (c != "sorry") return Say(Artist, t.meetPlan == "pickup" ? "我在店里把一整期都看完了。你后来去店里了吗？" : "约好那天，我把后面一格都画完了。你后来去过没？", ("sorry", "「没碰上，让你等了。」"), ("later", "先不说这事"));
                t.lateTalk = true;
                return Say(Artist, "「那，今天咱们从这儿一块儿走。你先别跑。」", ("walk", "并肩去看那两棵树"));
            }
            if (c == "walk")
            {
                // Walking together now retires any unshared draft. It is not a future pickup.
                var b = s.summerChallenge?.map;
                if (b != null && b.round > 0 && !b.closed && !b.given)
                {
                    b.crossedBlue |= b.meeting == "blue";
                    b.pending = b.guide = b.meeting = "";
                    b.resolved = false;
                    b.closed = true;
                }
                t.comicWent = true;
                return Say(Artist, "他跟我沿墙走到树下，拿鞋底蹭出一截球门。「画这么大，守门的站哪儿？」");
            }
            if (t.comicWent) return Say(Artist, "这次他一笔就画对了缺口，偏把球门画得比树还高。");
            // Discovering the trees is not a request for a card challenge. First
            // day stays open for a walk; an existing draft in an old save still works.
            if (t.lotSeen && t.day <= 3 && t.meetDay == 0 && !t.hadMap && string.IsNullOrEmpty(t.mapKind) && !t.heardSketchResult)
            {
                if (c == "trees") t.comicWantsRoute = true;
                if (t.day == 1 && t.comicWantsRoute)
                    return Say(Artist, "「左拐？可我从店门这边走啊。」他把纸角一折，「明天你再来，给我指指路呗。」",
                        ("walk", "不等明天了，我带你去"), ("later", "让他先把这格画完"));
                if (t.day == 1 || !alreadyMet || !t.comicWantsRoute)
                    return Say(Artist, "他用铅笔挡着半页漫画。「别偷看，球门还没画呢。你见过不用柱子的球门吗？」",
                        ("trees", "「有两棵树，离得刚刚好。」"), ("walk", "带他去空地看看"), ("later", "等他自己翻页"));
            }
            if (!t.lotSeen || t.day == 4 || t.day == 5 || t.day >= 7 || t.comicWaited || t.meetDay != 0)
                return Say(Artist, "他正把全班画得像被电扇吹出了窗户。两张单人桌各飞各的。\n「想看下一格？等我画完！」",
                    t.day == 4 && !t.invited ? ("invite", "「你在画谁的午饭？」") : t.heardTrees && !t.lotSeen ? ("rumorTrees", "「听说有两棵树能当球门，我还没找到。」") : default,
                    t.lotSeen && t.day != 5 ? ("walk", "带他去看树下的空地") : default, ("later", "等他自己翻页"));
            if (c == "pick")
            {
                if (!SummerChallengeRules.Pickup(s.summerChallenge?.map, string.IsNullOrEmpty(t.mapKind) ? "map" : t.mapKind))
                    return Say(Artist, "先看看我们上回说好在哪里见。");
                return Agree(t, "pickup");
            }
            if (c == "paper")
            {
                t.hadMap = true;
                t.comicWantsRoute = true;
                return Say(Artist, "他撕下一张空白草稿纸递过来。「你把那两棵树画上，我自己来。下回咱们几点碰头？」",
                    ("map", "趁安静，从墙背面来"), ("map_shop", "卸货时，从店门过来"), ("map_gallery", "走长廊，不晒太阳"), ("map_noisy", "从墙背面来，碰上卸货"));
            }
            if (SummerChallengeRules.IsMap(c))
            {
                t.mapKind = c;
                string route = c == "map_gallery" ? "长廊反向来，望不见水塔，也不认得蓝砖。可以拍手。" :
                    c == "map_shop" ? "从小卖部同向来。卸货声压住了回音，两人都认得蓝砖。" :
                    c == "map_noisy" ? "他从墙那头来，店招被挡住了，水塔还露着。卸货太响，只认得蓝砖。" :
                    "他从墙那头来，店招被挡住了，水塔还露着。我们都认得蓝砖，也听得见拍手。";
                return Say(Artist, (SummerChallenge.Knows(s, "trial") ? "还没描黑，我就让他先拿手指从家里走了一遍。\n" : "") + route,
                    ("rehearse", "把图试一遍"), ("tryArrow", "只画一个右箭头，先让他拿手指走"), ("pick", "我去接你"), ("later", "先把纸收好"));
            }
            if (c == "rehearse") return Play(t, Comic, t.mapKind);
            return Say(Artist, t.comicWantsRoute && !t.hadMap ? "他把纸角摊平。「我从店门口走。你说的右边，是我的右边吗？」" :
                "他在纸上画了两棵树。「从我这边走，先过哪堵墙？」",
                !string.IsNullOrEmpty(t.mapKind) ? ("rehearse", "接着试刚才的图") : ("paper", "借张纸，画去空地的路"),
                ("walk", "现在一起走，不用图"), ("pick", "下次在小卖部接你"),
                t.sketchCorrected && t.hadMap ? ("giveFixedSketch", "把改过的单箭头图交给他") : default, ("later", "改天再来"));
        }

        static SummerStoryBeat Agree(SummerStoryState t, string plan)
        {
            t.meetPlan = plan;
            t.meetDay = t.day + 1;
            t.paperGiven = plan != "pickup" || t.sketchGivenDay > 0;
            if (plan != "pickup") t.hadMap = false;
            return Say(Artist, (plan != "pickup" ? "他把图折了三折，塞进口袋。" : "「行，我不自己找了。你来接我。」") +
                "\n「" + Dates[t.meetDay] + "，" + Where(t) + "！」", ("next", "回家去卧室"), ("later", "今天再逛一会儿"));
        }

        static SummerStoryBeat Meet(SummerStoryState t)
        {
            t.meetDone = t.comicWent = true;
            return Say(Artist, t.meetPlan == "clap" ? "「多一下，才知道不是回声啊。」他指了指空地，抢先跑过去。" :
                t.meetPlan == "blue" ? "「喂，我自己认出来的！」他用鞋尖点了点蓝砖，往那两棵树跑去。" :
                "我俩踢着同一块石子，沿墙走到空地。他抢在我前面画下了那两棵树。");
        }

        static bool HasNewPhotoLayerIdea(GameSessionState s)
        {
            var t = s?.summerStory;
            return t != null && t.oldPhotoSeen && t.sketchedRidge && !t.sketchedEave &&
                SummerChallengeRules.Knows(s.summerChallenge, "split") &&
                t.explorationUses?.Contains("photo_outline:split") != true;
        }

        // Her mother's print is only at the storefront during the existing loan windows.
        static bool OldPhotoAtCounter(SummerStoryState t) =>
            (t.day == 2 || t.day >= 4 && t.day <= 7 && t.day != 5) &&
            t.borrowedDay == t.day && t.minuteOfDay < 18 * 60 &&
            !PhotographerAtView(t) && !PhotographerAtShelter(t);

        static SummerStoryBeat Camera(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (PhotographerAtShelter(t)) return Say("店门口", "她抱着相机往长廊那边去了。");
            if (PhotographerAtView(t)) return Say("店门口", "老照片的主人往西边观景台去了。");
            bool knew = t.metGirl;
            t.metGirl = true;
            if (c == "explainMissed")
            {
                t.explainedMissedWait = true;
                return Say(Photographer, "下次不来先告诉我，我就把凳子挪到两条巷子中间。不然我会一直看你那边。", ("later", "「下次我告诉你。」"));
            }
            if (c == "girlRoom")
            {
                t.girlMadeRoom = true;
                return Say(Photographer, "成，就站那儿。你脑袋不挡车道啦。她没按快门，还在往巷口看。");
            }
            if (c == "tell")
            {
                t.toldGirl = t.waitOffer = true;
                return Say(Photographer, "「后头……有两个巷口啊。要不你替我看一头？车来就喊我。」",
                    t.day == 3 ? ("watch", "现在能等到几点？") : ("promise", "说好围板立起来那天见"),
                    ("declineWatch", "我不陪你等，别给我留位置"), ("later", "只是来告诉你一声"));
            }
            if (c == "declineWatch")
            {
                t.declinedWatch = true;
                t.waitOffer = false;
                return Say(Photographer, "「好，那我靠中间站。」她把占着巷口的小凳收回了墙边。");
            }
            if (c == "promise")
            {
                t.declinedWatch = false;
                t.waitPromise = true;
                t.relayedChange = false;
                return Say(Photographer, "「好。那天我给你留靠墙的路口。」");
            }
            if (c == "watch")
            {
                t.waitOffer = true;
                return Say(Photographer, "「一人看一个巷口，要等到天黑。」" + (t.fieldOffer ? "这样就赶不上和他试球门了。" : ""),
                    ("wait", "站定，一起等到天黑"), ("later", "我先看看别处"));
            }
            if (c == "wait")
            {
                t.dusk = "truck";
                t.waitedTogether = true;
                return Say(Photographer, "车头刚拐过来，我一喊，她站起来晃了一下。冰棍车倒是停得稳稳的。", ("shutter", "帮她稳住相机等快门响"), ("later", "先扶她站稳"));
            }
            if (c == "shutter")
            {
                t.gotShot = true;
                return Say(Photographer, "咔嚓。「别挤呀。洗出来才看得见。」");
            }
            if (c == "invitePic")
            {
                t.invited = true;
                return Say(Photographer, "明天中午他们带饭盒到长廊去。你要去，跟隔壁女孩当面说一声呗。", ("later", "先记住这个地方"));
            }
            if (c == "cancelLookout")
            {
                t.relayedChange = true;
                t.waitPromise = t.waitOffer = false;
                return Say(Photographer, "「行，我挪到中间去，两头都看得见。你可别又跑回来！」");
            }
            if (c == "bringCamera")
            {
                t.cameraPromised = true;
                return Say(Photographer, "她从口袋里掏出一截短短的架子。「明天我也来。这个拧上，十秒，够我跑回来了吧？」");
            }
            if (c == "bringAlong")
            {
                t.guideDay = t.day;
                return Say(Photographer, "她把旧照塞进硬纸夹，拉紧相机带。「你先走，我去西边的观景台找你。」");
            }
            if (c == "takeTruckPhoto")
            {
                t.receivedTruckPrint = true;
                if (t.girlShotAlone && !t.gotShot) t.handedSelfShotPrint = true;
                return Say(Photographer, "她把多洗的那张翻过来，背后小小地写着：这次没拍到冰棍那一边。");
            }
            if (c == "retakePrint")
            {
                t.retakeSeen = true;
                return Say(Photographer, "她把冲好的照片举到面前。「那个缺口在这里。你看，水塔边又多了根电线。」",
                    t.negativeAligned && !t.printOverlay ? ("overlayPrint", "把两张描纸盖到新照片上") : default);
            }
            if (c == "overlayPrint" && t.negativeAligned && t.retakeSeen && !t.printOverlay)
            {
                t.printOverlay = true;
                foreach (var m in s.summerChallenge.learned)
                    if (m != null && m.usedOnPhoto && (m.id == "feature" || m.id == "split")) m.matchedOutlines = true;
                return Say(Photographer, "山脊合上了，屋檐也合上了。她用手指挡住新电线。「再看这里。」\n原来描的那道墙头，比新照片里的矮了半截。");
            }
            if (c == "showPrint")
            {
                t.sawPrint = true;
                return Say(Photographer, t.girlShotAlone && !t.gotShot ? "「你说的后巷还真有车！我自己跑过去，差点只拍到车屁股。」照片上车身挺直，屋子倒歪了。她推来一张：「多洗的。」" : "她把洗好的照片拿给我看。冰棍车挺直的，后面的屋子倒歪了。她把另一张推过来。", ("takeTruckPhoto", "接过多洗的那张"), ("later", "只看一眼，还给她"));
            }
            if (c == "photo")
            {
                t.oldPhotoSeen = true;
                t.borrowedDay = t.day;
                return Say(Photographer, "她看了我一会儿，自己举起旧照片。「我妈只借我一天。你看，屋檐跟山脊上各缺一块。」",
                    ("roof", "退两步，看看屋檐"),
                    HasNewPhotoLayerIdea(s) ? ("photoTools", "拿出那张山脊描纸") :
                        !t.sketchedRidge ? ("photoTools", "不拿走原片，想办法记住这里") : default,
                    ("later", "我去坡上看看"));
            }
            if (c == "photoTools" && t.sketchedRidge)
            {
                if (!OldPhotoAtCounter(t) || !HasNewPhotoLayerIdea(s)) return Say(Child, "山脊的缺口还在我的描纸上。");
                return Say(Photographer, "我把描过的山尖压在旧照上。「上回屋檐跑出去了。这次能不能再借一小张纸？」她把纸往我这边推了推。",
                    ("addEave", "不动那张山脊，只在新纸上描屋檐"), ("later", "先把山脊那张收好"));
            }
            if (c == "addEave")
            {
                if (!OldPhotoAtCounter(t) || !HasNewPhotoLayerIdea(s) || !CommitExploration(s, "photo_outline", "split"))
                    return Say(Child, "旧照没摊在眼前，我先把自己的描纸收好。");
                t.sketchedEave = true;
                return Say(Child, "我让山尖那张不动，在新纸上描了缺一角的屋瓦。把两张纸错开一点，屋檐就从山尖旁边滑过去了。她收回原片，我把两张描纸叠好。",
                    t.viewpointSeen && !t.foundTogether ? ("bringAlong", "带上描纸，一起去观景台比一比") : default,
                    ("later", "收好描纸"));
            }
            if (c == "photoTools")
                return Say(Photographer, "「原片得还给我妈，描纸你可以拿走。」她把薄纸压在反面，透过店里的灯看。\n远处的山尖不动，屋檐跟着脚步跑。",
                    ("traceRidge", "抓住特征 · 描下缺口的山脊"),
                    SummerChallenge.Knows(s, "split") ? ("traceRoof", "拆解问题＋抓住特征 · 远近分两张描") : default,
                    ("roof", "不描了，退两步看看"));
            if (c == "traceRoof" || c == "traceRidge")
            {
                bool pair = c == "traceRoof";
                if (t.sketchedRidge || t.borrowedDay != t.day || !t.oldPhotoSeen ||
                    !CommitExploration(s, "photo_outline", pair ? new[] { "split", "feature" } : new[] { "feature" }))
                    return Say(Child, "旧照收起来了。能带走的只有自己描过的线。");
                t.sketchedRidge = true;
                t.sketchedEave = pair;
                t.observedRoof |= pair;
                return Say(Child, pair ? "我在第一张上描山，在另一张上描屋瓦和墙头。捏住上面那张一挪，屋檐就跑起来了。她把原片夹回硬纸里。" :
                    "对着灯，山尖少的一角像掉了颗牙。我沿着那颗牙画了一小段。",
                    t.viewpointSeen && !t.foundTogether ? ("bringAlong", "「我知道那台阶在哪儿，咱们去试试？」") : default,
                    ("later", "把描纸夹起来"));
            }
            if (c == "roof")
            {
                t.observedRoof = true;
                return Say(Child, "往旁边一挪，屋檐移得快，远山却还在那儿。老水塔左边有条坡道。",
                    t.viewpointSeen && !t.foundTogether ? ("bringAlong", "「我去过那个台子。带你去？」") : default);
            }
            if (t.day >= 4)
            {
                if (t.day == 5 && (t.cameraAtMeal || t.cameraPromised))
                    return Say("店门外", "墙边没人，架相机的矮凳也收了。");
                bool borrow = (!t.foundTogether || HasNewPhotoLayerIdea(s)) && knew && t.day != 5 && t.borrowedDay != t.day && t.minuteOfDay < 1080;
                bool guide = !t.foundTogether && t.viewpointSeen && t.borrowedDay == t.day && t.guideDay != t.day && t.minuteOfDay < 1080;
                bool print = t.day >= 6 && (t.gotShot || t.girlShotAlone) && (t.truckPrintReady || t.waitedTogether && t.dusk == "truck") && !t.sawPrint;
                bool retake = t.retakeDay > 0 && t.day > t.retakeDay && !t.retakeSeen;
                return Say(Photographer, t.guideDay == t.day && !t.foundTogether && t.minuteOfDay >= 1080 ? "「天晚了，照片先还给我妈了。下回早点来。」" :
                    t.guideDay == t.day && !t.foundTogether ? "「西边的小路。你在观景台等我就行！」" :
                    t.waitedInVain && !t.explainedMissedWait ? "「天黑了我才走。你后来去哪儿了？」" : t.explainedMissedWait ? "她把凳子往中间挪：「一个人站这儿，两头都看得见。」" : t.waitedTogether ? "「那天我站起来的时候，镜头歪了没有？」" :
                    t.toldGirl ? "「上回说改道的就是你呀。」" : t.foundTogether ? "她对着水塔比出一个方框。" :
                    t.day == 5 && IsWet(t) ? "雨点砸在她的相机套上。她给搭扣又绕了一圈绳。" : "她把一张照片扣在胸前，往后退了两步。",
                    t.waitedInVain && !t.explainedMissedWait ? ("explainMissed", "「那天我没去，也没来得及告诉你。」") : default,
                    print ? ("showPrint", "看看她洗好的车照") : default,
                    retake ? ("retakePrint", "看看在观景台重拍的照片") :
                    t.retakeSeen && t.negativeAligned && !t.printOverlay ? ("overlayPrint", "拿描纸对一对新照片") : default,
                    borrow ? ("photo", t.oldPhotoSeen ? "问她今天有没有再借到旧照" : "等她自己举起旧照片") :
                        guide ? ("bringAlong", "一起去观景台对屋檐") : default,
                    OldPhotoAtCounter(t) && HasNewPhotoLayerIdea(s) ? ("photoTools", "再借原片看一眼，我带了上次的描纸") : default,
                    t.day == 4 && !t.invited ? ("invitePic", "问问明天大家去哪儿") :
                        t.day == 4 && !t.cameraPromised ? ("bringCamera", "「明天来给大家拍张照？」") : default);
            }
            if (t.day == 3 && !string.IsNullOrEmpty(t.dusk))
                return Say(Photographer, t.waitedTogether ? "她揉了揉蹲麻的脚。「我先回去了。」" : "天暗下来，两个巷口都没人了。");
            bool offerPhoto = t.day == 2 && knew && t.toldGirl && !t.foundTogether && t.minuteOfDay < 1080;
            return Say(Photographer, t.day == 2 && t.borrowedDay == t.day && t.minuteOfDay >= 1080 ? "「照片先还给我妈了。下回早点来。」" :
                t.waitPromise && t.day == 3 ? "「说好了的，我给你留的那头还空着呢。」" :
                t.waitPromise ? "「等围板立起来那天，靠墙那个巷口归你。今天还早呢！」" :
                t.relayedChange ? "她往两个巷口中间挪了挪：「这儿也能看见。」" :
                t.toldGirl ? "她认出了我。「是你告诉我车改道的！后面有两个巷口，我还没挑好呢。」" :
                knew ? "她蹲在原来的空地前，用手比了一个方框。「那辆冰棍车怎么还没来？」" :
                "她举着相机，手往后一挡。「借过一下。我在等车厢上画了一根冰棍的那辆车。」",
                t.heardDetour && !t.toldGirl ? ("tell", "告诉她老板说车绕后头了") : default,
                t.day == 3 ? ("watch", t.declinedWatch || t.relayedChange ? "问她还能不能改主意" : "陪她看看巷口") :
                    offerPhoto && t.borrowedDay != t.day ? ("photo", "她手里还有一张旧照片？") :
                    offerPhoto && t.viewpointSeen && t.guideDay != t.day ? ("bringAlong", "带她去西边的观景台") : default,
                OldPhotoAtCounter(t) && HasNewPhotoLayerIdea(s) ? ("photoTools", "把上次描的山脊摊给她看") : default,
                t.waitPromise ? ("cancelLookout", "提前说一声，这回不能陪她等车了") : default,
                t.toldGirl && !t.waitPromise && t.day < 3 ? ("promise", "约好围板立起来那天见") : default,
                !t.girlMadeRoom ? ("girlRoom", "给她让条路") : ("later", "先走了"));
        }

        static SummerStoryBeat OldField(GameSessionState s, string c)
        {
            var t=s.summerStory;
            bool pilot=StreetBallPilot.Active(s);
            if (t.day >= 3)
            {
                if (c == "field")
                {
                    t.metBoy = true;
                    t.fieldOffer = t.lotSeen;
                    return Say(Player, t.lotSeen ? "「你真站过？那我得去试试守不守得住。」" : "「球倒能从围板底下塞进去。那谁给我捡回来？」他把球又抱牢了。外墙边还有一条小路。");
                }
                if (t.day == 3 && t.fieldOffer && string.IsNullOrEmpty(t.dusk))
                {
                    if(pilot)t.knewClosedField=true;
                    return Say("旧球场", "球已经不在围板跟前了。两棵树底下，有人把球举得老高。"+
                        (pilot?"网门封着，要沿外墙往北绕。":""));
                }
                t.knewClosedField = true;
                string gateNote=t.kicked || t.stoppedBall || t.ballRetrieved ? "围板合到旧球门前了。透过缝，我还认得守门那头的半圈白灰。" : "围板上写着「施工，请绕行」。底下露出一道灰印，看不出原来是做什么的。";
                if(pilot)gateNote+="网门过不去了。沿外墙往北绕，两棵树下还有一块空地。";
                return Say("旧球场", gateNote,
                    t.day == 3 && string.IsNullOrEmpty(t.dusk) ? ("field", t.lotSeen ? "说起亲眼见过的两棵树" : "跟抱球的男孩搭话") : default);
            }
            if(pilot && (c=="returnBall"||c=="handBall"||c=="callRound") && !StreetBallPilot.Offered(s))
                return Say("旧球场","墙脚的球已经收走了，不用再递一次。");
            if(pilot && c=="" && t.streetBallSelfCollected && !t.stoppedBall && !t.kicked)
                return Say("旧球场","男孩已经自己把球收走了。要到球场里面，得沿外墙绕过去。",
                    t.minuteOfDay<=StreetBallPilot.UntilMinute?("game","绕过去踢一脚"):default,
                    ("later","先到别处走走"));
            if (c == "returnBall")
                return Say(Player, "球卡在墙脚，稍微一碰就往外滚。「从缺口那边递给我就行！」",
                    ("handBall", "捡起来，隔着缺口递给他"), ("callRound", "叫他从另一头绕过来"), ("later", "先让开"));
            if (c == "handBall" || c == "callRound")
            {
                t.metBoy = t.ballRetrieved = true;
                t.returnedByHand = c == "handBall";
                t.heardTrees = true;
                var received=Say(Player, t.returnedByHand ? "「谢啦。」他从墙那头接住球。「往上有两棵树。下次我可不想钻这个洞了。」" :
                    "他绕了一大圈才跑到，喘了半天。「下回还不如去上头那两棵树底下踢。」");
                if(pilot)received.streetBallResponse=t.returnedByHand?StreetBallResponse.HandOff:StreetBallResponse.OwnPickup;
                return received;
            }
            if (c == "save")
            {
                t.metBoy = t.stoppedBall = true;
                return Say(Player, "「谢了！你挡在这儿，比把缺口补起来还管用。」");
            }
            if (c == "game")
            {
                t.metBoy = true;
                return Say(Player, "他踩着球。地上有一道白线，还有一道鞋底蹭的浅印。「我守门，你来一脚？」",
                    ("rule", "先说好按白线算"), ("shot", "贴着白线踢"), ("center", "朝中间踢"));
            }
            if (c == "shot" || c == "rule" || c == "center")
            {
                t.kicked = true;
                if (c == "rule") t.calledLine = true;
                if (c != "shot") return Say(Player, c == "rule" ? "「压白线，算你的。再来！」" : "他一屁股坐在地上，球稳稳地抱在怀里。「还来吗？」");
                t.disputed = true;
                t.settledLine = false;
                return Say(Player, "没进！他挪开脚，球正卡在白线和鞋底蹭的浅印中间。",
                    ("settle", "我挪开半个鞋尖，重来"), ("ruleOut", "「这球先不算。你把线画清楚。」"), ("later", "不争了，走开"));
            }
            if (c == "ruleOut")
            {
                t.settledLine = t.ruledBallOut = true;
                return Say(Player, "他夹住球，用鞋底蹭掉第二道线。「现在就一条。换你守不守？」", ("game", "再来一局"), ("later", "到这儿就好"));
            }
            if (c == "settle")
            {
                t.settledLine = true;
                return Say(Player, "他重新蹭了一条线，这回把自己的鞋挪开了。");
            }
            if (t.disputed && !t.settledLine)
                return Say(Player, "他先把鞋尖缩了回去。「上回那一球，你还算不算？」",
                    ("settle", "先把线蹭清楚"), ("ruleOut", "「这球不算，把线画清楚。」"), ("later", "这球下回再说"));
            if (t.ballRetrieved && !t.kicked)
                return Say(Player, t.returnedByHand ? "「上次你递给我的球。来，换你踢！」" : "「这次不用我绕了吧？球门在这边。」",
                    ("game", "试着踢一脚"), ("later", "看看就好"));
            if (t.kicked || t.stoppedBall)
                return Say(Player, t.kicked ? "「这回先看清楚线啊！」他把球拨到我脚边。" : "「上回是你帮我挡的吧？这回换我守门！」",
                    ("game", t.kicked ? "再踢一局" : "绕过去踢一脚"), ("later", "在树荫下看一会儿"));
            return Say("旧球场", "近路封了，球还能从缺口滚出来。「喂，帮我踢回来！」",
                ("save", "拦一下，踢回去"), ("returnBall", "不踢，想个别的法子"),
                ("game", "绕过去踢一脚"), ("later", "坐树荫底下看一会儿"));
        }

        static SummerStoryBeat NewField(SummerStoryState t, string c)
        {
            t.lotSeen = true;
            if (c == "useLine")
            {
                t.usedLine = true;
                return Say(Player, "我把球压在白线上。他挪开鞋，笑起来：「照昨天你画的算。这回是你进了！」");
            }
            if (c == "readTracks")
            {
                t.movedGoalSeen = true;
                return Say("树荫里", "靠巷口的两道鞋印浅了，树下有两道新的。我拿自己的鞋比了比。谁挪的？光看鞋印猜不出来。");
            }
            if (c == "field")
            {
                t.metBoy = t.fieldOffer = true;
                return Say(Player, "「天还亮，试到天黑？」" + (t.waitPromise ? "今天就赶不上陪她等车了。" : ""),
                    ("test", "抱球上场，试到天黑"), ("later", "先等等，我再想想"));
            }
            if (c == "test")
            {
                t.dusk = "field";
                t.fieldTested = true;
                return Say(Player, "他轻轻推了一脚，球直往巷口的人堆里溜。他一脚踩住。「那你说，朝哪儿？」",
                    ("turn", "把球门转到两棵树中间"), ("push", "往巷口再推一次"));
            }
            if (c == "push")
            {
                t.uphillTried = true;
                return Say(Player, "往回拉了半步，松开手，球还是往下滚。「还真是个斜坡。」",
                    ("turn", "掉个头，让他站到两棵树中间"));
            }
            if (c == "turn")
            {
                t.goalTurned = true;
                t.carriedLine = t.stoppedBall || t.kicked;
                return Say(Player, "两棵树刚刚好。" +
                    (t.disputed ? "他把球停在边线上。「这回听谁的？」" : t.stoppedBall ? "「这儿还能拦得住吗？」" : ""),
                    t.carriedLine ? ("line", "接过粉笔，画条边线") : default, ("later", "让他拿两只鞋定线"));
            }
            if (c == "line")
            {
                t.drewLine = true;
                return Say(Child, "我从树底下一直画到他脚边。这次他把脚挪得老远。");
            }
            if (t.day == 3 && t.fieldTested && !t.goalTurned)
                return Say(Player, "他踩着球，还没松手。", ("turn", "朝两棵树的方向试试"), !t.uphillTried ? ("push", "往巷口再推一次") : default);
            string text = t.drewLine ? "我画的边线还在，两只大脚印绕开了它。" : t.goalTurned ? "两棵树中间，摆过球鞋的地方只剩两个浅印。" :
                "从两棵树中间，刚好露出远山上的缺口。" +
                (t.metComic ? "店外那个画漫画的同学要是知道，准会把树画到纸外头。" : "阴影里掉了一把细细的树籽。");
            if (t.meetDone && t.day == t.meetDay) text += "同学蹲在树下，把守门的人画得只有球那么大。";
            if (t.day == 4 && !t.fieldTested) text += "树下的鞋印跟巷口的偏了半个方向。";
            if (t.day == 4 && t.drewLine && !t.usedLine) text += "「还照你昨天画的线算吗？」";
            return Say("新空地", text,
                t.day == 4 && t.meetDone && t.meetDay == 4 && !t.invited ? ("invite", "听他说起漫画里的午饭") : default,
                t.day == 3 && string.IsNullOrEmpty(t.dusk) ? ("field", "跟抱球的男孩试试方向") : default,
                t.day == 4 && t.drewLine && !t.usedLine ? ("useLine", "照我的线，再开一局") :
                    t.day == 4 && !t.fieldTested && !t.movedGoalSeen ? ("readTracks", "蹲下来，辨一辨两排鞋印") : default);
        }
    }
}
