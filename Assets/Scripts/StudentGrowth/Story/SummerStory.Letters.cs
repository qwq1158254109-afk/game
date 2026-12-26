using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        const string Appointment = "十年后，七月第一个星期日傍晚，望城坡坡顶的小公园门口。";
        const string OpeningLine = "今年暑假，我过得非常开心。";

        static SummerStoryBeat AtHill(GameSessionState s, string id, string c)
        {
            var t = s.summerStory;
            if (id == View)
            {
                if (t.minuteOfDay >= 1080 && t.guideDay == t.day && !t.foundTogether)
                    return Say("旧观景台", "她得赶在晚饭前把旧照还回去。下回等她再借到，白天来吧。");
                bool again = t.viewpointSeen;
                t.viewpointSeen = true;
                if (c == "align" || c == "matchSketch")
                {
                    t.gotAngle = true;
                    bool traced = c == "matchSketch" && t.sketchedRidge;
                    if (traced) t.sketchUsed = true;
                    if (PhotographerAtView(t))
                    {
                        t.foundTogether = true;
                        return Say(Photographer, traced ? t.sketchedEave ?
                            "我先不动山那层，把屋瓦那层往左推。她跟着退了一步。「停！两道线都合上了！」她在镜头旁夹好两张纸。" :
                            "我把缺牙的地方对准远山。她踮起脚，把屋檐也框进镜头里。" :
                            "她攥着旧照，我托住翘起来的纸角。「往左……对！两个豁口都对上了！」",
                            ("againShot", "按住照片一角，给她腾手按快门"), ("later", "把位置指给她就好"));
                    }
                    return Say("旧观景台", "山脊对上了。往左挪两步，屋檐的豁口也对上了。她家的原片不在我手里，只能凭记得的轮廓比。");
                }
                if (c == "againShot")
                {
                    t.retakeDay = t.day;
                    t.negativeAligned = t.sketchUsed && t.sketchedEave;
                    return Say(Photographer, "「三、二……」刚数到二，快门就响了。她把老照片收进夹子。「这个得还给我妈。」");
                }
                if (PhotographerAtView(t) && !t.foundTogether)
                    return Say(Photographer, "她先跑上来了。「两个山尖中间，像不像缺了一颗牙？」她把旧照举到眼前。",
                        ("align", "先对远山，再挪到屋檐对上"),
                        t.sketchedRidge ? ("matchSketch", t.sketchedEave ? "分开两张描纸，一层层对齐" : "举起描下来的那段山脊") : default);
                if (t.foundTogether) return Say("旧观景台", "山尖和屋檐之间，还是那道熟悉的缝。");
                return Say("旧观景台", t.gotAngle ? "上次站的那一级台阶还在。等她自己把照片借来，我就带她上来。" :
                    again ? "小卖部的屋顶只剩下巴掌大，山脊上缺了一小块。" :
                    "从这里看，旧球场边的墙窄得像画在纸上的一条线。",
                    t.oldPhotoSeen && !t.gotAngle ? ("align", t.observedRoof ? "照记住的轮廓挪两步" : "试着对准两处豁口") : default);
            }

            if (id == Gate)
            {
                if (t.day != 6 || t.witnessedBurial)
                    return Say("坡顶小公园门口", "水塔在身后。沿西边的小路下去，就是旧观景台。");
                if (c.StartsWith("end", StringComparison.Ordinal))
                    return t.visitedGate ? LastDays(s, c, true) : Say("园门边", "她还没到。");
                if (!NeighborAtPark(t) && c != "gateWait")
                    return Say("园门边", "门槛上只有我一个人。她还没到。",
                        ("gateWait", "等她跟上来"), ("later", "先去别处看看"));
                if (c == "gateWait") t.neighborReachedGate = true;
                t.visitedGate = t.invitedToHill = t.knewReunionDate = true;
                return Say(Neighbor, string.IsNullOrEmpty(t.answer) && !t.notedDate ?
                    "我说的是" + Appointment + "到时候要不要等你？" : "她拿鞋尖轻轻碰了碰门槛。「那天就站这儿。别跑里面找我呀。」",
                    string.IsNullOrEmpty(t.answer) ? ("endAsk", "叫住她，说说那一天") : default,
                    !t.notedDate && t.answer != "yes" ? ("endNote", "把日子抄下来") : default,
                    t.letterWhere == "mine" ? ("endGive", "把原信当面托给她") : default,
                    ("later", "松开手，自己走走"));
            }

            // The park entrance and the burial site are separate physical targets.
            if (t.witnessedBurial) return Say("三纹界石", "浅土上多了几枚小小的鞋印。");
            if (t.day != 6 || !t.visitedGate)
                return Say("石头边", t.day == 6 ? "顺着石阶往下走，能回到南边园门口。" :
                    t.knowsStone ? "三道横纹，和她比画的位置对上了。" : "风把落叶扫到了石头的一边。");
            if (c == "bury" || c == "buryPlane" || c == "buryLetter" || c == "buryBoth")
            {
                t.witnessedBurial = t.knowsStone = true;
                if (c == "buryPlane" || c == "buryBoth" || t.pendingPlane)
                {
                    t.buriedPlane = true;
                    t.pendingPlane = false;
                }
                if (c == "buryLetter" || c == "buryBoth" || t.letterWhere == "neighbor") t.letterWhere = "buried";
                return Say(Neighbor, (t.buriedPlane ? "机翼轻轻压平，正好卡在铁盒里。" : "") +
                    (t.letterWhere == "buried" ? "信封贴着盒底。" : "") +
                    "三道横纹，一道比一道短。我们把盒子埋在界石旁的浅土里。她拍了拍手上的土。「好了。」");
            }
            if (c == "takeBack") return TakeBack(t);
            if (c == "takeLetterOnly") return TakeBack(t, false);
            bool mine = t.letterWhere == "mine", plane = HasPlane(s);
            return Say(Neighbor, "她把铁盒盖塞到我手里。「撑一会儿！」" +
                (t.letterWhere == "neighbor" || t.pendingPlane ? "之前托她带的东西，正搁在盒盖上。" : "浅土边的石头刻着三条横纹。"),
                mine ? ("buryLetter", "把信放进去") : default,
                plane ? ("buryPlane", "把开场的纸飞机放进去") : default,
                mine && plane ? ("buryBoth", "飞机和信，一起放好") :
                    t.letterWhere == "neighbor" || t.pendingPlane ? ("takeBack", t.letterWhere == "neighbor" && t.pendingPlane ? "信和飞机我都拿回来" : "拿回托她带的原件") : default,
                t.letterWhere == "neighbor" && t.pendingPlane ? ("takeLetterOnly", "只拿回信，飞机照带") : default,
                ("bury", t.letterWhere == "neighbor" || t.pendingPlane ? "托她带的照放，我帮她拿盖子" : "只帮她拿着盖子"));
        }

        static SummerStoryBeat TakeBack(SummerStoryState t, bool takePlane = true)
        {
            if (t.letterWhere == "neighbor") t.letterWhere = "mine";
            if (takePlane) t.pendingPlane = false;
            t.carrierAccepted = t.pendingPlane;
            return Say(Neighbor, t.pendingPlane ? "这封你拿好，飞机我还夹着呢。" : "拿好了。她把原先托她带的东西放回我手里。");
        }

        internal static bool NeighborAtCourtyard(SummerStoryState t) =>
            t != null && t.day == 6 && !t.outdoor && t.inStreet && t.outsideDay == t.day &&
            !t.visitedGate && !t.neighborReachedGate && !t.witnessedBurial && t.minuteOfDay < 18 * 60;

        static SummerStoryBeat AtLetterRoad(GameSessionState s, string c)
        {
            var t = s.summerStory;
            if (!NeighborAtCourtyard(t) || s.locationState?.currentLocationId != "location_park")
                return Say("院门外", "门外空着，铁盒声已经听不见了。", ("goHome", "先回家"), ("later", "去别处走走"));
            if (c == "")
                return Say("院门外", "隔壁女孩用胳膊夹着铁盒，从我家门口过。盒盖轻轻一响，她抬手摁住。",
                    ("endGreet", "叫住她，问问铁盒"), ("goHome", "先回家"), ("later", "不叫她，往前走"));
            return LastDays(s, c == "endGreet" ? "endKnock" : c, true);
        }

        static SummerStoryBeat LastDays(GameSessionState s, string c, bool faceToFace = false)
        {
            var t = s.summerStory;
            if (t.day == 6 && !faceToFace)
            {
                if (c == "endKnock")
                    return Say(Child, t.minuteOfDay < 18 * 60 && !t.neighborReachedGate ?
                        "我从窗边往下看。隔壁女孩夹着铁盒，朝院门走过去。隔一层窗，听不清盒子里是什么。" :
                        "我从窗边往下看。院门已经空了。",
                        ("out", t.letterWhere == "mine" ? "带着原信出门" : "出门去院门外"), ("later", "先不下去"));
                if (c == "endNote" || c == "endMore" || c == "endEscort" || c == "endTakeBack" ||
                    c == "endGive" || c == "endAsk" || c == "endGiveBoth" || c == "endPlane" ||
                    c == "endClarify" || c == "endYes" || c == "endNo" || c == "endHold")
                    return Say(Child, "隔着窗说不清。想交信，得带上原件，到外面碰见她再递过去。",
                        ("out", "出门到院门外"), ("later", "先收起来"));
            }
            if (c == "endLetter")
            {
                if (!string.IsNullOrEmpty(t.letter))
                    return Say("抽屉边", (t.letterWhere == "mine" || t.letterWhere == "drawer" ? t.letter + "\n" : "") + LetterStatus(t),
                        t.letterWhere == "mine" && !t.witnessedBurial && !t.visitedGate ? ("endKnock", "去窗边看看") : default,
                        t.letterWhere == "mine" ? ("endSave", "收回抽屉") : t.letterWhere == "drawer" ? ("endRecover", "拿出原来那封信") : default,
                        ("out", "出门到街上去"));
                return Say("写给十年后的我", "信纸很长。我写下第一句。",
                    ("endWork", "等我长大，想当个画画的人。"), ("endLife", "那时我还能随便下楼玩吗？"),
                    ("endMaybe", "我还不知道。"), ("later", "先不写"));
            }
            if (c == "endWork" || c == "endLife" || c == "endMaybe")
            {
                t.letter = c == "endWork" ? "等我长大，想当个画画的人。" : c == "endLife" ? "那时我还能随便下楼玩吗？" : "我还不知道。";
                t.letterWhere = "mine";
                return Say(Child, "我把信折了一下，又折了一下。", ("endSave", "先留在抽屉里"),
                    !t.visitedGate && !t.witnessedBurial ? ("endKnock", "听听窗外谁在喊") : default, ("out", "带着信出门"));
            }
            if (c == "endRecover")
            {
                t.letterWhere = "mine";
                return Say(Child, "沿着那两道折痕展开，字还是原来那些。\n" + t.letter,
                    !t.visitedGate && !t.witnessedBurial ? ("endKnock", "带信去窗边") : default,
                    ("out", "带着信出门"), ("endSave", "再收起来"));
            }
            if (c == "endSave")
            {
                t.letterWhere = "drawer";
                return Say(Child, "我把信压在抽屉里。写了信，也可以不给别人。");
            }
            if (c == "endTakeBack") return TakeBack(t);
            if (c == "endEscort")
            {
                t.volunteeredGate = true;
                return Say(Neighbor, "「行，过了园门你就回去。」她把响个不停的铁盒夹到另一边，「走公共步道就到了。」",
                    string.IsNullOrEmpty(t.answer) ? ("endAsk", "问她十年后的日子") : default, ("later", "沿街走去坡脚"));
            }
            if (c == "endKnock" || c == "endNote" || c == "endMore")
            {
                bool firstMeeting = !t.invitedToHill;
                t.invitedToHill = true;
                if (c == "endNote") t.notedDate = t.knewReunionDate = true;
                if (t.visitedGate) return Say(Neighbor, c == "endNote" ? "她念慢一点，我把日子记在纸角。谁来，还没说好。" : "她指了指门里，示意我跟上去。",
                    string.IsNullOrEmpty(t.answer) ? ("endAsk", "说说那一天") : default);
                bool giving = t.letterWhere == "mine";
                bool carrying = t.letterWhere == "neighbor" || t.pendingPlane;
                bool plane = HasPlane(s);
                if (c == "endMore")
                    return Say(Neighbor, "「我正要上坡。你托我带什么？趁我还没走，想拿回来也行。」",
                        plane ? ("endPlane", "托她带上开场的纸飞机") : default,
                        plane && giving ? ("endGiveBoth", "把信和纸飞机都交给她") : default,
                        carrying ? ("endTakeBack", "把托她带的先拿回来") : default,
                        ("later", "不托了，自己走上坡"));
                string line = c == "endNote" ? "慢一点是吧？" + Appointment + "我把日子抄在纸边，还没说要等谁。" :
                    carrying ? "她按住铁盒盖。「东西在我这儿。你今天走到哪儿？」" :
                    firstMeeting ? "我去望城坡，藏个盒子给长大了的我。我姐说十八岁就算大人。咱俩才八岁，差……十年。今天你陪不陪？" :
                    "盒盖又响了一声。「今天我是一定要上坡的。你走到哪儿？」";
                return Say(Neighbor, line,
                    giving ? ("endGive", "替我把信带上坡吧") : default,
                    string.IsNullOrEmpty(t.answer) ? ("endAsk", "我想跟她说说那一天") : default,
                    !t.volunteeredGate ? ("endEscort", "「今天我就送你到园门。」") : !t.notedDate && t.knewReunionDate && t.answer != "yes" ? ("endNote", "只把日子抄下来") : default,
                    plane || carrying ? ("endMore", "再看看要带什么，或自己去") : ("later", "先各自走走"));
            }
            if (c == "endGive" || c == "endAsk" || c == "endGiveBoth" || c == "endPlane" || c == "endClarify")
            {
                bool giveLetter = c == "endGive" || c == "endGiveBoth";
                bool givePlane = c == "endPlane" || c == "endGiveBoth";
                if (giveLetter && t.letterWhere != "mine" || givePlane && !HasPlane(s))
                    return Say(Child, "原件不在我手里，没递出去什么。");
                if (giveLetter) t.letterWhere = "neighbor";
                if (givePlane) t.pendingPlane = true;
                if (giveLetter || givePlane) t.carrierAccepted = true;
                t.knewReunionDate = true;
                if (!string.IsNullOrEmpty(t.answer)) return Say(Neighbor, "「行，我带上去。」她抱紧铁盒，朝门口走了。");
                string invitation = c == "endClarify" ? "信我拿着呢。我说的是园门，到时候你来不来？" :
                    (c == "endGive" || c == "endGiveBoth" ? "她收下信，又回过头。「我问你另一件事：" + Appointment + "要不要等你？」" :
                        Appointment + "我到那儿要等你吗？");
                return Say(Neighbor, invitation,
                    ("endYes", "「来。先到的人等一下。」"), ("endNo", "「那天不用等我。」"),
                    c != "endClarify" && t.letterWhere == "neighbor" ? ("endClarify", "「我不是把信给你了？」") : ("endNote", "「把日子说慢点，我记下来。」"),
                    ("endHold", "「我现在不知道。」"));
            }
            if (c == "endYes" || c == "endNo" || c == "endHold")
            {
                t.answer = c == "endYes" ? "yes" : c == "endNo" ? "no" : "later";
                return Say(Neighbor, t.answer == "yes" ? "那我在门口等，不走进去。里面有两条岔路。" : t.answer == "later" ? "好。等你想说的时候再说。" :
                    t.letterWhere == "neighbor" ? "好，那我到了就进去。信照带。" : "好，那我到了就进去。");
            }
            if (c == "endPost")
            {
                bool news = t.letterWhere == "delivered" && !t.learnedDelivery || t.deliveredPlane && !t.heardPlane;
                if (news && t.letterWhere == "delivered") t.learnedDelivery = true;
                if (news && t.deliveredPlane) t.heardPlane = true;
                return Say(news ? Neighbor : "抽屉", news ? "「放进去啦！」她把手伸到窗里，指甲缝里还有点土。" : LetterStatus(t),
                    t.invitedToHill && !t.knowsStone ? ("endFindHer", "到窗边等她，问问盒子") : default, ("endEssay", "翻到作文那一页"));
            }
            if (c == "endFindHer") return Say(Neighbor, "她从楼下探出头。「我知道那块石头，你要我画给你看吗？」", ("endStone", "看她画园门和转弯的地方"), ("later", "不用了"));
            if (c == "endStone")
            {
                t.knowsStone = t.stoneByDrawing = true;
                return Say(Neighbor, "她给我画了个箭头：「进园再拐一下，记住这三道横纹。盒子在那块界石旁边。」");
            }
            if (c == "endEssay")
                return Say("《难忘的暑假》", t.wroteEssayDraft ? (string.IsNullOrEmpty(t.essay) ? "刚划掉的那句还留着浅浅的铅笔印。" : "刚写下的是：「" + t.essay + "」") : "「" + OpeningLine + "」\n我拔起风扇的摇头钮，本子没再翻。下面还是一大片空白。",
                    ("endKeep", "就留最开始那一句"), ("endPage0", "换一句，写我知道的事"), ("endEmpty", "划掉，留白"), t.wroteEssayDraft ? ("endConfirm", "合上作文本，结束第一幕") : default);
            var lines = Pages(t);
            if (c.StartsWith("endPage", StringComparison.Ordinal))
            {
                int page = int.Parse(c.Substring(7));
                var items = new List<(string,string)>();
                for (int i = page; i < lines.Count && i < page + 3; i++) items.Add(("endWrite" + i, lines[i]));
                if (lines.Count > 3) items.Add(("endPage" + (page + 3 < lines.Count ? page + 3 : 0), "再翻一页"));
                return Say("选一句留下", "没人给这篇作文打分。", items.ToArray());
            }
            if (c == "endEmpty" || c == "endKeep" || c.StartsWith("endWrite", StringComparison.Ordinal))
            {
                t.essay = c == "endEmpty" ? "" : c == "endKeep" ? OpeningLine : lines[int.Parse(c.Substring(8))];
                t.wroteEssayDraft = true;
                return Say("作文本", string.IsNullOrEmpty(t.essay) ? "这一页留白。铅笔还在我手边。" : t.essay,
                    ("endConfirm", "合上作文本，结束第一幕"), ("endEssay", "再看看，先不收书包"), ("later", "把本子摊在桌上"));
            }
            if (c == "endConfirm" && t.day == 7 && t.wroteEssayDraft)
            {
                t.day = 8;
                return Say("妈妈", "「明早要穿的鞋，放门边啊。」", ("endCurtain", "收好鞋和作文本"));
            }
            return Say(Child, "先合上抽屉。");
        }

        static string LetterStatus(SummerStoryState t)
        {
            switch (t.letterWhere)
            {
                case "mine": return "信还在我手里。";
                case "drawer": return "写好的那封信，就在抽屉里。";
                case "neighbor": return "我把信交给她了。";
                case "delivered": return t.learnedDelivery ? "她捎了话，信已经放进去了。" : "信交给了她，还没等到回话。";
                case "buried": return "我亲眼看着信放进了盒子。";
                default: return "风扇吹起了桌上的纸。";
            }
        }

        static List<string> Pages(SummerStoryState t)
        {
            var lines = new List<string>();
            if (t.landedAfterMove) lines.Add("我把机场搬到飞机下面，它总算停好了。就是小凳不能再给人坐。");
            else if (t.movedAirport) lines.Add("我挪过小凳。飞机有没有停稳，还得下回再试。");
            if (t.foundEraser) lines.Add("我没有找到飞机。找到了去年丢的半块橡皮。");
            if (t.momHeld) lines.Add("妈妈只按住一头，是我把搭在一块的地方对齐了。");
            if (t.drewLine) lines.Add("那条线画到他鞋边，这回他先挪开了脚。");
            if (t.waitedTogether) lines.Add("冰棍车停得好好的，差点倒的是照相的人。");
            if (t.rodeStreet) lines.Add(t.cycledWithCloth ? "我把桌布捆在车后座上。风一吹，布角像一面小旗。" :
                "骑过那面白墙的时候，我才发现，原来我能一个人骑这么远。");
            if (t.wheelGame) lines.Add(t.waitedForDad && !t.rideLearned ? "星期天爸爸终于陪我骑车了。我们一步也没骑出去。" : "我和爸爸比谁能把气门嘴停在最上面。");
            if (t.sawLatch) lines.Add("我们坐在屋檐底下。饭盒一直不听话。");
            if (t.leftEarly && t.movedParcel) lines.Add("我把纸包抱到檐下。后来雨就追着我回家了。");
            if (t.photoGiven) lines.Add(t.inPhoto ? "她给我一张照片，我们几个人全挤在里面。" : "她给了我一张照片。我没在镜头里。");
            else if (t.sawClassPicture) lines.Add(t.inPhoto ? "我在她拿给我看的照片里找到了自己。" : "我看了她带来的照片。那张还在她手里。");
            if (t.indoorPose) lines.Add("他把午饭画进了漫画。我的鼻子就在桌子底下。");
            if (t.shadowRabbit) lines.Add("那天下雨，我们在墙上养了一只耳朵特别长的兔子。");
            if (t.listeningToRain) lines.Add("我把书盖在脸上，听见水管先咕噜一声，雨才哗地落下来。");
            if (t.sawPrint) lines.Add(t.handedSelfShotPrint ? "那天我不在。她给我的照片上，冰棍车没歪，后面的屋子倒歪了。" : "照片里冰棍车没歪，屋子倒歪了。");
            if (t.printOverlay) lines.Add("把描纸盖在新照片上，旧球场的墙比原先高了一截。");
            else if (t.foundTogether) lines.Add(t.sketchUsed ? "我们站在台阶上，把山的那颗缺牙对齐了。" :
                "我帮她托着旧照片的一角。房顶缺的那块，终于和山对上了。");
            if (t.witnessedBurial) lines.Add("我帮她拿盒盖，埋好以后，土掉进了指甲缝。");
            else if (t.visitedGate) lines.Add("那天，我们在公园的门槛上分开。");
            if (t.learnedDelivery || t.heardPlane) lines.Add("她说「放进去啦」，手指甲里还有点泥。");
            if (t.answer == "yes") lines.Add("我跟她说好了，谁先到，谁就等一会儿。");
            if (t.heardNightEcho) lines.Add("我在夜里的矮墙外拍了一下手，巷尾把那一声还给了我。");
            if (t.meetDone && t.clapAnswered) lines.Add("我拍两下，他偏回三下。他说，多一下才不是回声。");
            AddWeatherPages(t, lines);
            if (t.flightReturnDay > 0) lines.Add("第二天，我的飞机又停在了同一道地板缝上。");
            else if (t.flights?.Count > 0 && !t.landedAfterMove) lines.Add("我用地板缝量过飞机飞了多远。");
            if (t.triedFold) lines.Add("我让妈妈长了两只兔耳朵。只用了一张旧报纸。");
            else if (t.stayedToRead) lines.Add(t.madeBookmark && t.readOn ? "我的书签是半张旧车票。我捏住它，一下就翻到了画口袋的那页。" : t.readOn ? "书里那片影子，是用一张黑纸折的。" : "连环画里有人把影子藏在了口袋里。");
            if (t.returnedByHand && !t.kicked) lines.Add("那天我没下场。我把球从墙缝里递给了他。");
            if (t.usedLine) lines.Add("他还认得那条我画的线。这回我们先把鞋挪开。");
            if (t.buttonReturned) lines.Add("漫画夹子有了扣子，再也不用两只手捏着它了。");
            if (t.waitedForDad && !t.wheelGame) lines.Add("等了好久，车棚里只有我一个人的车铃声。");
            lines.Add("放假的时候，我以为暑假特别长。");
            return lines;
        }

        static SummerStoryBeat FinalCurtain() => Say(Child,
            "我低头去找拖鞋，又想起来她说的是上学那双。我把鞋挪到门边，作文本收进书包。\n「知道啦。」\n第一幕完。");

        static SummerStoryBeat End(SummerStoryState t) => Say(Child,
            (string.IsNullOrEmpty(t.essay) ? "这一页，我把它留白了。" : t.essay) + "\n我把本子收进书包。明早要穿上学那双鞋，不是拖鞋。\n第一幕完。");
    }
}
