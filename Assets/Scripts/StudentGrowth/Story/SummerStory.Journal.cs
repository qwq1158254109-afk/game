using System.Collections.Generic;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        // Pencilled wishes are personal, never prerequisites or cancellations.
        internal static readonly IReadOnlyList<string> WishNotes =
            System.Array.AsReadOnly(new[] { "让飞机停在凳上", "翻两页闲书", "问问家里的旧车" });

        public static void ToggleJournalWish(GameSessionState s, int wish = 0)
        {
            if (!SummerHomeOpening.IsActive(s) || s.summerStory == null || wish < 0 || wish >= WishNotes.Count) return;
            s.summerStory.journalStruckWishes ^= 1 << wish;
        }

        public static string ExplorationJournal(GameSessionState s)
        {
            var leaves = new List<string>();
            foreach (var entry in JournalEntries(s))
                leaves.Add(entry.Title + "\n" + entry.Description);
            return string.Join("\n", leaves);
        }

        // Text preview and the playable booklet read the same evidence, never a future schedule.
        internal static List<TaskBoardEntry> JournalEntries(GameSessionState s)
        {
            var result = new List<TaskBoardEntry>(4);
            var t = s?.summerStory;
            if (t == null) return result;

            void Page(string id, TaskBoardCategory section, string title, string label, List<string> notes,
                string blank, string foot, string hint)
            {
                result.Add(new TaskBoardEntry {
                    TaskId = id, Category = section, Title = title, Status = TaskBoardStatus.Noted,
                    OptionalNote = true, Description = notes.Count == 0 ? blank : string.Join("\n", notes),
                    ProgressText = label, SourceText = foot, ReasonText = hint
                });
            }

            if (GrowthOrdinary.Started(s))
            {
                var card = s.summerChallenge;
                var notes = GrowthRelay.KnownFacts(card);
                bool representative=GrowthMeetWeek.Data(s)?.fullWeek==true;
                bool nowRacing=representative ? GrowthMeetWeek.LiveRace(s) : GrowthRelay.InAutumn(s);
                Page("growth_relay_notes", TaskBoardCategory.Stage, "运动会手记", "我的记录", notes,
                    nowRacing ? "运动会开始了。这页还没写。" : representative && !GrowthMeetWeek.Data(s).raceConcluded ?
                        "比赛还没开始，先看手账的当前时段。" : "运动会已经结束，我没留下正式比赛经历。",
                    "六年级秋 · 操场", nowRacing ? (representative?GrowthMeetWeek.Hint(s):GrowthRelay.Hint(card)) : "这里只留下我亲自做过的事。");
                var earlier=GrowthMeetWeek.Data(s)?.priorRelayNotes;
                if(earlier?.Count>0)
                    Page("growth_relay_prior_notes", TaskBoardCategory.Stage, "此前操场手记", "旧事归档", earlier,
                        "", "六年级秋 · 此前操场", "这些是开代表周前实际做过的事，不计入周五正式比赛。");
                if(representative)
                    Page("growth_relay_week_notes", TaskBoardCategory.Stage, "运动会这一周", "只记自己的选择",
                        GrowthMeetWeek.Facts(s), "看过的公告不算报名或参赛。", "六年级秋 · 代表周", GrowthMeetWeek.Active(s) ? GrowthMeetWeek.Hint(s) : "本周已归档。");
                if (GrowthSchoolAfternoon.Data(s)?.started == true)
                    Page("growth_wed_notes", TaskBoardCategory.Stage, "运动会周 · 周三手账", "只记实际进展",
                        GrowthSchoolAfternoon.Facts(GrowthSchoolAfternoon.Data(s)), "还没有做过任何安排。", "六年级秋 · 周三",
                        GrowthSchoolAfternoon.Active(s) ? GrowthSchoolAfternoon.Guidance(s) : "这段已经结束，未完成事项不补记。");
                if (GrowthOrdinary.InWinter(s) || GrowthOrdinary.InSpring(s) || GrowthFarewell.Active(s) || GrowthJunior.Active(s))
                    Page("growth_winter_notes", TaskBoardCategory.Stage, "寒假这一页", "我的记录", GrowthOrdinary.KnownWinter(card),
                        "这一页没写；寒假已经发生的事不等于我参加过。", "六年级 · 冬", GrowthOrdinary.InWinter(s) ? GrowthOrdinary.Hint(s) : "");
                if (GrowthOrdinary.InSpring(s) || GrowthFarewell.Active(s) || GrowthJunior.Active(s))
                    Page("growth_spring_notes", TaskBoardCategory.Stage, "开学后的字迹", "我的记录", GrowthOrdinary.KnownSpring(card),
                        "这一页还没写。", "六年级 · 春", GrowthOrdinary.InSpring(s) ? GrowthOrdinary.Hint(s) : "");
                if (GrowthFarewell.Active(s) || GrowthJunior.Active(s))
                    Page("growth_farewell_notes", TaskBoardCategory.Stage, "楼下的纸箱", "我的记录", GrowthFarewell.Facts(card),
                        "这一页还没有自己的记录。", "小学毕业 · 2009 夏", GrowthFarewell.Active(s) ? GrowthFarewell.Hint(card) : "");
                if (GrowthJunior.Active(s))
                    Page("growth_junior_notes", TaskBoardCategory.Stage, "第一趟上学路", "我的记录", GrowthJunior.Facts(card),
                        "上学路还没留下记录。", "初一 · 2009 秋", GrowthJunior.Hint(card));
                if (GrowthFirstExperience.HasC07(card)) Page("growth_route_notes", TaskBoardCategory.Stage, "初次认路", "我的经历", new List<string>{GrowthFirstExperience.SourceText(card)}, "", "只记第一次学会的地方", "");
                return result;
            }
            Page("summer_today", TaskBoardCategory.Stage, "日常心愿", "随时能改", WishPage(t), "",
                "点一下心愿，划掉它。再点一下，写回来。",
                t.day < 7 ? "日历只记日子。想睡了，就去床边；临时不赴约，也可以先给人捎句话。" :
                    t.day == 7 ? "开学前，书桌上还有那页作文。留白也行。" : "这本暑假手账，留着以后翻。");
            Page("summer_explore", TaskBoardCategory.Stage, "探索记录", "听来的，走过的", RoadPage(s),
                "纸上只画了一扇窗。往哪儿走，等我想好了再说。",
                "问来的路先记在一边。等我走过，再添上自己的记号。",
                t.lotSeen && t.comicWantsRoute && !t.comicWent && t.meetDay == 0
                    ? "他想去树下。能一起走，也能问他从哪头来。" : "同一个地方，隔几天再看，也许就不一样了。");
            Page("summer_people", TaskBoardCategory.Growth, "人物记录", "关于他们的小事", PeoplePage(t),
                "这一页还空着。想记谁，就从一句话开始。",
                "这里记的是上回碰见时的样子。", "他们也有自己的安排。");
            Page("summer_memory", TaskBoardCategory.Growth, "成长日记", "我想记住的事", MemoryPage(s),
                "「今年暑假，我过得非常开心。」\n再往下写什么，我还没想好。",
                "夹在书里的东西和我亲眼看见的事，分开记。",
                "学会的办法留在背包里。平时用得上，不用先装进六格。");
            return result;
        }

        static List<string> WishPage(SummerStoryState t)
        {
            var lines = new List<string>();
            var ideas = new List<string>();
            for (int i = 0; i < WishNotes.Count; i++)
                if ((t.journalStruckWishes & (1 << i)) == 0) ideas.Add(WishNotes[i]);
            lines.Add(ideas.Count == 0 ? "想做的事，等我想好了再添。" : "想试试 · " + string.Join("、", ideas));

            if (t.meetDay >= t.day && t.meetDay > 0 && !t.meetDone && !string.IsNullOrEmpty(t.meetPlan))
                lines.Add((t.meetDay == t.day ? "今天" : "下次") + " · 跟画漫画的同学" + Where(t) + "。");
            if (t.guideDay == t.day && t.guideDay > 0 && !t.foundTogether && t.minuteOfDay < 1080)
                lines.Add("今天 · 说好了，去西边的观景台对旧照。");
            if (t.day <= 2 && t.earlyRide && !t.warnedEarly && !t.waitedForDad)
                lines.Add(t.day == 2 && t.minuteOfDay >= 720 ? "日历上，爸爸圈的是今天早上。" :
                    "约好了 · " + (t.day == 1 ? "明早" : "今天早上") + "跟爸爸去车棚。");
            if (t.day <= 3 && t.waitPromise && !t.relayedChange && string.IsNullOrEmpty(t.dusk))
                lines.Add("约好了 · 围板竖起来那天，靠墙的巷口归我。");
            if (t.day <= 4 && t.ridePromise && !t.dadSentWord)
                lines.Add("周日下午 · 和爸爸在车棚碰头。");
            if (t.day == 4 && t.invited)
            {
                if (t.prepared) lines.Add("明早 · 帮忙装面包。");
                if (t.bringCloth) lines.Add("明天 · 我负责送桌布。");
                if (t.joinedPlan && !t.sentWord) lines.Add("约好了 · 明天中午去长廊吃饭。");
                else if (!t.sentWord) lines.Add("有人邀我去野餐，还没说好留下吃。");
            }
            if (t.day == 5)
            {
                var plan = SundayHint(t);
                if (!string.IsNullOrEmpty(plan)) lines.Add(plan);
            }
            if (t.answer == "yes") lines.Add("说好互相等 · " + Appointment);
            else if (t.notedDate) lines.Add("只记了日子，没约好 · " + Appointment);
            return lines;
        }

        static List<string> RoadPage(GameSessionState s)
        {
            var t = s.summerStory;
            var lines = new List<string>();
            if (t.heardDetour) lines.Add("听说 · 小卖部大爷说，冰棍车改走后巷。");
            if (t.waitedTogether) lines.Add("亲眼看见 · 冰棍车拐过来了。");
            if (t.lotSeen) lines.Add("走过 · 矮墙那边有块空地，两棵树挨得很近。");
            else if (t.heardTrees || t.fieldOffer) lines.Add("听说 · 有块长着两棵树的空地。");
            if (t.movedGoalSeen && !t.goalTurned) lines.Add("看见 · 树下的鞋印换了方向。谁试过了？");
            if (t.shelterSeen) lines.Add("走过 · 长廊有宽宽的屋檐。");
            if (t.oldPhotoSeen) lines.Add("旧照上 · 屋檐和山脊各缺了一块。");
            if (t.sketchedEave && t.sketchedRidge) lines.Add("描纸 · 山尖和屋瓦画在两张纸上，可以分开挪。");
            else if (HasNewPhotoLayerIdea(s)) lines.Add("新想法 · 山尖那张还夹着。要是把屋檐单独描在另一张纸上呢？");
            else if (t.sketchedRidge) lines.Add("描纸 · 我描下了山脊上像缺牙的那一角。");
            if (t.observedRoof) lines.Add("看见 · 老水塔左边有条坡道。");
            if (t.viewpointSeen) lines.Add("走过 · 西边的旧观景台能望见远山。");
            if (t.visitedGate) lines.Add("走过 · 坡顶小公园门口。");
            if (t.knowsStone && t.witnessedBurial) lines.Add("亲眼看见 · 盒子埋在三道横纹的界石旁。");
            else if (t.knowsStone && t.stoneByDrawing) lines.Add("她画的图 · 进园再拐，三道横纹的界石旁。");
            if (t.foundEraser) lines.Add("捡到 · 去年丢的半块橡皮。");
            if (t.heardNightEcho) lines.Add("听见 · 夜里的门洞会还回来一声。");
            if (t.buttonReturned) lines.Add("物归原主 · 铜扣按回蓝布上，画本夹子不再张着嘴了。");
            else if (t.collectedButton) lines.Add("捡到 · 短墙边的一枚铜扣，背面还粘着点蓝布。");
            else if (t.noticedButton) lines.Add("看见 · 短墙边，叶子底下有一点铜色。");
            if (HasPlane(s)) lines.Add("收着 · 最早飞到窗边的那架纸飞机。");
            return lines;
        }

        static List<string> PeoplePage(SummerStoryState t)
        {
            var lines = new List<string>();
            if (t.spokeNeighbor || t.gaveBackPlane || t.invitedToHill || t.bagged)
                lines.Add("隔壁女孩 · " + (t.bagged ? "她把星星推进小袋，我来捏紧袋口。" :
                    t.gaveBackPlane ? "我把那架纸飞机还给她了。" :
                    t.essayHeardDownstairs ? "我把作文开头念给她听了。" : t.spokeNeighbor ? "我们隔着窗说过话。" : t.knewReunionDate ? "她提起了十年后的园门。" : "她要往坡上走。"));
            if (t.metGirl)
                lines.Add("举相机的女孩 · " + (t.foundTogether ? "我们一起对上了屋檐和山尖。" :
                    t.waitedTogether ? "车没晃，倒是她晃了一下。" :
                    t.relayedChange ? "我已告诉她，这回没法守巷口。" :
                    t.waitedInVain ? "约好守巷口，那天我没去。" :
                    t.declinedWatch ? "我说这回不去等车。" :
                    t.toldGirl ? "我跟她说了车改道的事。" : "她总把相机带在身边。"));
            if (t.metBoy)
                lines.Add("抱球的男孩 · " + (t.drewLine ? "树下那道边线是我画的。" :
                    t.fieldTested ? "我们在空地试过球门。" : t.kicked ? "在旧球场，他守门，我来踢。" :
                    t.returnedByHand ? "我把球递回给他。" : t.ballRetrieved ? "他绕了好大一圈才拿到球。" :
                    t.stoppedBall ? "我帮他拦过球。" : "他想找地方踢球。"));
            if (t.metComic)
                lines.Add("画漫画的同学 · " + (t.meetDone ? "照着说好的办法，我们碰上了。" :
                    t.comicWent ? "我跟他一起走到了树下。" : t.heardSketchResult ? (t.sketchReversed ? "他说，照我那根箭头走到奶奶家了。" : "他说他沿箭头找到了两棵树。") : t.paperGiven ? "图已经交到他手里。" : t.comicWantsRoute ? "他想自己认一认去空地的路。" : "碰见他时，他手里有本漫画。"));
            if (t.stripTried) lines.Add(t.momHeld ? "妈妈 · 那回我来讲，她只帮忙按住尺子。" : "妈妈 · 跟我一起摆了两段纸条。");
            if (t.waitedForDad || t.warnedEarly || t.fixedWheelTogether || t.watchedWheelRepair || t.heardWheelRepair || t.ridePromise)
                lines.Add("爸爸 · " + (t.fixedWheelTogether ? "我们按住铃，再转后轮，找到了哪儿在蹭。" : t.watchedWheelRepair ? "我看见爸爸把刹车皮调开了。" : t.heardWheelRepair ? "爸爸说后轮修好了。" : t.fatherWarnedInPerson ? "出门前，他亲口说要去顶班。" : t.warnedEarly ? "妈妈把他要加班的话带到了。" :
                    t.waitedForDad ? "我去车棚等过他，那天没等到。" : "他看过班表，才圈好日子。"));
            return lines;
        }

        static List<string> MemoryPage(GameSessionState s)
        {
            var t = s.summerStory;
            var lines = new List<string>();
            if (t.triedFold) lines.Add("灯下 · 我把旧报纸折了折，妈妈就长出了兔耳朵。");
            else if (t.readOn) lines.Add("读书 · 原来藏进口袋的影子，是一张折起来的黑纸。");
            else if (t.stayedToRead) lines.Add("读书 · 影子怎么能塞进口袋里呢？");
            if (t.madeBookmark) lines.Add("书签 · 半张车票，红印子刚好露在书外。");
            if (t.flightReturnDay > 0) lines.Add("又飞了一回 · 还是那条地板缝！");
            if (t.landedAfterMove) lines.Add("试飞 · 飞机不拐弯，我把机场搬过去了。");
            if (t.flights?.Exists(f => f != null && f.paper) == true)
                lines.Add("纸上 · 我把飞过的落点抄下来了。");
            if (SummerChallengeRules.Knows(s.summerChallenge, "trial"))
                lines.Add("反复试验 · 风一样，只动左翼，再比两次落点。");
            if (t.stripSolved) lines.Add("纸条 · 两截搭住的地方，手指只走一遍。");
            if (t.usedLine) lines.Add("球场 · 他还认得我画的线。这回他挪开了鞋，算我进了。");
            else if (t.calledLine) lines.Add("球场 · 开踢前先说好，压白线也算。");
            if (t.gotShot) lines.Add("快门响了 · " + (t.receivedTruckPrint ? "她多洗了一张车照给我。背后还有一行小字。" :
                t.sawPrint ? "我看过车照。冰棍车没歪，后面的屋子歪了。" : "等冰棍车那回，我帮她稳住了相机。"));
            if (t.retakeSeen) lines.Add("再拍的那张 · 水塔边多了一根电线。");
            if (t.wheelGame) lines.Add(t.wheelAtTop ? "车棚 · 气门嘴停在了十二点。" : "车棚 · 我和爸爸比过谁停得准。");
            if (t.day >= 5)
            {
                var record = SundayRecord(t);
                if (!string.IsNullOrEmpty(record)) lines.Add(record);
                if (t.learnedRainCare) lines.Add("下回下雨 · 水顺着木纹跑，纸要往高处垫。");
                else if (t.benchUsedFeature && t.benchUsedTeam && t.movedBook && t.movedParcel)
                    lines.Add("长凳 · 找准水往哪儿流，再一人一头抬起来。");
            }
            if (t.sawClassPicture)
                lines.Add((t.inPhoto ? "合照里有我。" : "看过合照，照片里没有我。") +
                    (t.photoGiven ? "她分了我一张，夹在书里。" : "照片在她手里。"));
            if (!string.IsNullOrEmpty(t.letterWhere)) lines.Add(LetterStatus(t));
            if (t.heardPlane) lines.Add("她说，飞机放进去了。");
            if (t.answer == "no") lines.Add("我跟她说，那一天先别等我。");
            else if (t.answer == "later") lines.Add("要不要互相等，我还没想好。");
            if (t.day == 8) lines.Add(string.IsNullOrEmpty(t.essay) ? "开学前 · 作文那页，我留白了。" : "最后写下 · " + t.essay);
            return lines;
        }
    }

    public sealed partial class SummerStoryState
    {
        public int journalStruckWishes;
    }
}
