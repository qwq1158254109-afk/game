using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    internal static class GrowthOrdinary
    {
        internal const string Winter = "S02", Spring = "S03";
        internal const string WinterPreview = "growthWinterPreview", SpringPreview = "growthSpringPreview",
            WinterConfirm = "growthWinterConfirm", SpringConfirm = "growthSpringConfirm";
        internal const string Phone = "growth_winter_phone", Classmate = "growth_spring_classmate", Practice = "growth_spring_practice";
        internal const string Answer = "growthAnswerPhone", Agree = "growthAgreeInSpring", StockUp = "growthPrepareNewYear",
            Compare = "growthCompareRelay", Letter = "growthWriteClassBook", Greet = "growthGreetNeighbor",
            Given = "growthMarkConditions", Goal = "growthUnderlineAim";
        internal const string Note = "给翻到这一页的人：风把这一页翻了三次。第三次，我总算用铅笔压住了它。";
        internal static bool InWinter(GameSessionState s) => GrowthRelay.NewRun(s) && s.summerChallenge.growthSeason == Winter;
        internal static bool InSpring(GameSessionState s) => GrowthRelay.NewRun(s) && s.summerChallenge.growthSeason == Spring;
        internal static bool Started(GameSessionState s) => GrowthRelay.InAutumn(s) || InWinter(s) || InSpring(s) || GrowthFarewell.Active(s) || GrowthJunior.Active(s);
        internal static string Date(GameSessionState s) => GrowthJunior.Active(s) ? "2009 · 初一秋" : GrowthFarewell.Active(s) ? "2009 · 小学毕业夏" : InSpring(s) ? "2009 · 六年级春" : InWinter(s) ? "2008 学年 · 六年级冬" : "2008 · 六年级秋";
        internal static string Heading(GameSessionState s) => GrowthJunior.Active(s) ? "第一趟上学路" : GrowthFarewell.Active(s) ? "楼下的纸箱" : InSpring(s) ? "同学录先传给谁" : InWinter(s) ? "电话归谁用" : "接力棒递给谁";
        internal static bool HasC08(SummerChallengeState d) => d != null && d.growthExperienceVersion == 1 && d.springWorkChoice == "split";
        internal static string C08Source(SummerChallengeState d) => HasC08(d) ?
            "六年级春 · 图书馆\n我在练习纸上分别标出已经知道的条件和要弄清的问题，不再把两件事混着做。" : null;
        internal static int Stock(SummerChallengeState d) => d.growthSeason == GrowthJunior.Season ? d.juniorStock : d.growthSeason == GrowthFarewell.Season ? d.farewellStock : d.growthSeason == Spring ? d.springStock : d.growthSeason == Winter ? d.winterStock : d.relayMeetStock;
        internal static void MarkStock(SummerChallengeState d, int bit)
        {
            if (d.growthSeason == GrowthJunior.Season) d.juniorStock |= bit;
            else if (d.growthSeason == GrowthFarewell.Season) d.farewellStock |= bit;
            else if (d.growthSeason == Spring) d.springStock |= bit;
            else if (d.growthSeason == Winter) d.winterStock |= bit;
            else d.relayMeetStock |= bit;
        }
        internal static int ProgressStamp(SummerChallengeState d) =>
            (d.growthSeason == GrowthFarewell.Season ? 3 : d.growthSeason == Spring ? 2 : d.growthSeason == Winter ? 1 : 0) << 7 |
            GrowthFarewell.ProgressStamp(d) | GrowthJunior.ProgressStamp(d) |
            (!string.IsNullOrEmpty(d.winterHomeChoice) ? 1 << 9 : 0) | (d.winterCalled ? 1 << 10 : 0) |
            (d.winterPact ? 1 << 11 : 0) | (d.winterScoreChecked ? 1 << 12 : 0) |
            (!string.IsNullOrEmpty(d.springWorkChoice) ? 1 << 13 : 0) | (d.springGreeted ? 1 << 14 : 0);
        internal static string Glance(GameSessionState s) {
            var d=s.summerChallenge;
            if (GrowthJunior.Active(s)) return GrowthJunior.ShortHint(d);
            if (GrowthFarewell.Active(s)) return GrowthFarewell.ShortHint(d);
            if (InWinter(s)) return string.IsNullOrEmpty(d.winterHomeChoice) ? "客厅电话 / 和家里备年货" : "卧室日历 · 可进入春季";
            if (InSpring(s)) return string.IsNullOrEmpty(d.springWorkChoice) ? "教室同学录 / 图书馆练习" : "手记 · 春季有了新记录";
            return GrowthRelay.ShortHint(d);
        }
        internal static string Hint(GameSessionState s) {
            var d=s.summerChallenge;
            if (GrowthJunior.Active(s)) return GrowthJunior.Hint(d);
            if (GrowthFarewell.Active(s)) return GrowthFarewell.Hint(d);
            if (InWinter(s))
                return "可以去客厅接电话，或和家里备年货；也能回卧室翻日历，直接过完寒假。" +
                    (GrowthRelay.HasScoreSheet(d) && !d.winterScoreChecked ? "自己的赛果条在书房，想核对就去翻。" : "");
            if (InSpring(s)) {
                if (!string.IsNullOrEmpty(d.springWorkChoice)) return "春天亲手做过的事已经写进手记。回卧室翻日历，可以进入毕业暑假。";
                return "去学校：教学楼一楼左门进教室写同学录，或在校门走左翼，到图书馆阅读桌拆一页练习。" +
                    (d.winterPact && !d.springGreeted ? "寒假电话里约过的女孩在教室等我打招呼。" : "") + " 不想再安排活动，可回卧室翻日历。";
            }
            return GrowthRelay.Hint(d)+" 想结束这一季，回卧室翻床头日历。";
        }
        internal static List<string> KnownWinter(SummerChallengeState d) {
            var n=new List<string>();
            if(d.winterCalled) n.Add("我接了隔壁女孩的电话。");
            if(d.winterPact) n.Add("我俩说定，开学在教室碰头。");
            if(d.winterHomeChoice=="family") n.Add("我跟妈妈挑了橘子，又和爸爸把装年货的袋子提回家。");
            if(d.winterScoreChecked) n.Add("我翻出自己写的名次条，和运动会公告抄件核对过。");
            return n;
        }
        internal static List<string> KnownSpring(SummerChallengeState d) {
            var n=new List<string>();
            if(d.springGreeted) n.Add(d.winterPact ? "我按电话里的约定，在教室和她碰头。" : "我在教室和隔壁女孩打了招呼。");
            if(!string.IsNullOrEmpty(d.springNote)) n.Add("我亲手写的同学录：「"+d.springNote+"」");
            if(HasC08(d)) n.Add("我把练习分成了已知条件和要弄清的问题。");
            return n;
        }

        internal static bool IsSpecific(string id) => id==Phone || id==Classmate || id==Practice;
        static string SceneOf(string id) => id==Phone ? "HomeLivingRoomScene" : id==Classmate ? CampusSchoolWalk.Classroom : id==Practice ? CampusSchoolWalk.Library : "";
        internal static bool LiveTarget(FullscreenMapSceneController map, MapInteractionTarget t) =>
            map && map.player && t.gameObject.scene==map.gameObject.scene && map.gameObject.scene.name==SceneOf(t.interactionId)
                && t.TrySelectionDistance(map.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController map) {
            if (!Started(map.sessionState)) return;
            string scene=map.gameObject.scene.name;
            void Spot(string id,string name,Vector2 at){
                if(map.transform.Find(id)) return;
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();
                t.transform.SetParent(map.transform,false);t.transform.position=at;
                t.interactionId=id;t.displayName=name;t.promptText="按 E · "+name;
                t.requireFacing=t.consumeTimeOnInteraction=false;t.unlimitedUses=true;
                t.priority=18;t.interactionRange=1.2f;
            }
            if(InWinter(map.sessionState) && scene==SceneOf(Phone)) Spot(Phone,"客厅边桌 · 电话",new Vector2(5.20f,3.14f));
            if(InSpring(map.sessionState) && scene==SceneOf(Classmate)) Spot(Classmate,"靠窗课桌 · 同学录",new Vector2(-5.72f,-.80f));
            if(InSpring(map.sessionState) && scene==SceneOf(Practice)) Spot(Practice,"阅读桌 · 练习纸",new Vector2(-7.45f,-2.9f));
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthOrdinary(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;
            if(!GrowthOrdinary.Started(s)) return false;
            var d=s.summerChallenge;
            bool home=s.locationState?.currentLocationId=="location_home", school=s.locationState?.currentLocationId=="location_school";
            if(a=="quietExit" || a=="later"){b=new SummerStoryBeat{closeDialogue=true};return true;}
            if(id==Rest && home){
                if(GrowthRelay.InAutumn(s)){
                    if(a=="") b=Say("床边","窗外的桂花开了。床头日历的下一页是寒假。",
                        (GrowthOrdinary.WinterPreview,"看看六年级寒假怎样安排"),("later","先不翻"));
                    else if(a==GrowthOrdinary.WinterPreview) b=Say("床头日历","秋天不会重过。没跑的接力、没亲笔记的赛果，都不会替我补上。",
                        (GrowthOrdinary.WinterConfirm,"收起秋天，进入寒假"),("later","留在秋天"));
                    else if(a==GrowthOrdinary.WinterConfirm){
                        d.growthSeason=GrowthOrdinary.Winter;
                        b=Say("床头日历","学校放寒假了。客厅电话响了两声，门边还放着爸妈准备装年货的布袋。");
                    }
                    return b!=null;
                }
                if(GrowthOrdinary.InWinter(s)){
                    if(a=="") b=Say("床边","寒假不一定要把每件事都做完。要现在翻到开学那页吗？",
                        (GrowthOrdinary.SpringPreview,"预览开学 · 结束寒假"),("later","再过一会儿寒假"));
                    else if(a==GrowthOrdinary.SpringPreview) b=Say("床头日历","没做的事就留空。翻过去不会替我接电话、和人约定，或和家里置办年货。",
                        (GrowthOrdinary.SpringConfirm,"快进到六年级春"),("later","先不快进"));
                    else if(a==GrowthOrdinary.SpringConfirm){
                        d.growthSeason=GrowthOrdinary.Spring;
                        b=Say("床头日历","新学期的通知压在床头：同学录在教室传；图书馆的阅读桌放了一叠练习纸。"+
                            (d.winterPact ? "我还记得电话里说好要在教室见她。" : ""));
                    }
                    return b!=null;
                }
                if(a=="") b=Say("床边","已经开学了。要出门就去客厅，或者直接打开地图。");
                return b!=null;
            }
            if(GrowthRelay.InAutumn(s)) return false;

            if(GrowthOrdinary.InWinter(s) && home) {
                if(id==GrowthOrdinary.Phone){
                    if(a==GrowthOrdinary.Answer && string.IsNullOrEmpty(d.winterHomeChoice)){
                        d.winterCalled=true;d.winterHomeChoice="phone";
                        b=Say("隔壁女孩","「喂，是你呀！等开学我们在教室见？我想把同学录拿给你看看。」",
                            (GrowthOrdinary.Agree,"说定了，开学在教室见"),("later","先说声再见，不约时间"));
                    } else if(a==GrowthOrdinary.Agree && d.winterCalled && !d.winterPact){
                        d.winterPact=true;b=Say("隔壁女孩","「那就在教室碰头。我先记着，免得抱着本子满学校找你。」");
                    } else if(a=="") b=string.IsNullOrEmpty(d.winterHomeChoice) ?
                        Say("边桌电话","听筒旁压着一张电话号码。铃声还没停。",(GrowthOrdinary.Answer,"拿起电话"),("later","先不接")) :
                        Say("边桌电话",d.winterCalled ? "这通电话已经打完了。" : "帮爸妈收好年货后，回客厅时电话已经不响了。");
                } else if(id==Family){
                    if(a==GrowthOrdinary.StockUp && string.IsNullOrEmpty(d.winterHomeChoice)){
                        d.winterHomeChoice="family";b=Say("妈妈","「软的橘子今天就吃，硬点的留到过年。」我拎着装满的布袋，爸爸过来接住了另一边。");
                    } else if(a=="") b=string.IsNullOrEmpty(d.winterHomeChoice) ?
                        Say("妈妈","「要不要来搭把手？我挑花生，你和爸爸把橘子装进去。」",(GrowthOrdinary.StockUp,"到布袋边和爸妈一起备年货"),("later","我先去别处")) :
                        Say("妈妈","「不用两头都应下。你自己的寒假，也要留一点时间。」");
                } else if(id==Desk && GrowthRelay.HasScoreSheet(d)){
                    if(a==GrowthOrdinary.Compare && !d.winterScoreChecked){
                        d.winterScoreChecked=true;b=Say("赛果条","我把亲手写的名次条和公告抄件摊在一起。红队在前，蓝队在后，两张纸对得上。");
                    } else if(a=="") b=d.winterScoreChecked ? Say("书桌","我核对过自己的名次条。") :
                        Say("书桌",d.relayWroteResult?"秋天拿回来的名次条夹在书里，底下还有运动会公告的抄件。":
                            "此前亲手写的名次条夹在书里；它不是后来这次运动会的名次。底下是以前公告的抄件。",
                            (GrowthOrdinary.Compare,"把两份赛果摊开核对"),("later","先放着"));
                }
            } else if(GrowthOrdinary.InSpring(s) && school) {
                bool available=string.IsNullOrEmpty(d.springWorkChoice);
                if(id==GrowthOrdinary.Classmate){
                    if(a==GrowthOrdinary.Greet && !d.springGreeted){
                        d.springGreeted=true;b=Say("隔壁女孩",d.winterPact?"「你没忘呀。我把同学录放这儿，写不写都行。」":"「今天才碰到你。我们正在传同学录，要看看吗？」");
                    } else if(a==GrowthOrdinary.Letter && available){
                        d.springWorkChoice="letter";d.springNote=GrowthOrdinary.Note;
                        b=Say("同学录","我把本子挪到窗边，亲手写下一行：「"+d.springNote+"」写完才把本子递出去。");
                    } else if(a=="") b=Say("靠窗课桌",d.winterPact && !d.springGreeted?"她把本子放到桌角，往门口看了一眼。":"一本同学录传到了靠窗的课桌，下一页还空着。",
                        (d.springGreeted ? default : (GrowthOrdinary.Greet,"跟隔壁女孩打声招呼")),
                        (available ? (GrowthOrdinary.Letter,"翻开空白页，亲笔写一句") : default),("later","先不写"));
                } else if(id==GrowthOrdinary.Practice){
                    if(a==GrowthOrdinary.Given && available) b=Say("练习纸","我把纸上已写明的数据用括线框起。还有一句一直没圈，它说的是这题要我弄清什么。",
                        (GrowthOrdinary.Goal,"另划一道线，把要解决的问题单独标出"),("later","把纸先放回去"));
                    else if(a==GrowthOrdinary.Goal && available){
                        d.springWorkChoice="split";b=Say("练习纸","一边是已经知道的，一边是要找的。我一眼就能看出从哪里下手。今天先记住这个办法，不用当场算出答案。");
                    } else if(a=="") b=available ? Say("阅读桌","练习纸上写着：「18 本练习册，每 6 本叠一摞，能叠几摞？」不用算。先把已知的和要找的分开。",
                        (GrowthOrdinary.Given,"拿起笔，把已知的条件框起来"),("later","先不动笔")) :
                        Say("阅读桌",GrowthOrdinary.HasC08(d)?"我已经把条件和目标分开标在这页纸上。":"写完同学录，这页留给后来的人。");
                }
            }
            if(b==null) b=new SummerStoryBeat{closeDialogue=true};
            return true;
        }
    }
}
