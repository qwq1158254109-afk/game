using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    // One independent sixth-grade autumn slice: neither the old day counter nor legacy cards imply these facts.
    internal static class GrowthRelay
    {
        internal const string Season = "S01", Runner = "runner", Recorder = "recorder";
        internal const string Table = "growth_relay_table", Zone = "growth_relay_exchange", Line = "growth_relay_finish";
        internal const string Preview = "growthSeasonPreview", Advance = "growthSeasonConfirm", Take = "growthTakeBaton",
            Finish = "growthCrossFinish", Observe = "growthObserveFinish", Write = "growthWriteResult";
        internal static bool NewRun(GameSessionState s) => SummerHomeOpening.IsActive(s) && s.summerChallenge?.growthExperienceVersion == 1;
        internal static bool InAutumn(GameSessionState s) => NewRun(s) && s.summerChallenge.growthSeason == Season;
        internal static bool AutumnStreetStop(string id) => id==SummerWorldLayout.OutsideCounter || id==SummerWorldLayout.SchoolWalk || id=="summer_home" || id=="summer_counter";
        internal static bool IsFieldTarget(string id) => id == Table || id == Zone || id == Line;
        internal static int CheckpointStamp(GameSessionState s)
        {
            if (!GrowthOrdinary.Started(s)) return 0;
            var d = s.summerChallenge;
            return GrowthOrdinary.ProgressStamp(d) | 1 | (d.relayRole==Runner?2:d.relayRole==Recorder?4:0) | (d.relayReceived?8:0) |
                (d.relayRanFinish?16:0) | (d.relayObservedFinish?32:0) | (d.relayWroteResult?64:0);
        }
        internal static string ShortHint(SummerChallengeState d) => d.relayRole == Runner ? (d.relayRanFinish ? "手记 · 我跑完了" : d.relayReceived ? "去北直道终点" : "去交棒区") :
            d.relayRole == Recorder ? (d.relayWroteResult ? "手记 · 名次已记录" : d.relayObservedFinish ? "回看台记名次" : "去终点看冲线") : "操场西北看台 · 接力报名";
        internal static string Hint(SummerChallengeState d)
        {
            if (d.relayRole == Runner) return d.relayRanFinish ? "最后一棒跑完了。经过的事记在运动会手记里。" :
                d.relayReceived ? "棒在我手里。沿北直道向右，跑到标着 1 至 4 的白色终点线。" : "去操场北直道左段，找错开排列的白色交棒线。";
            if (d.relayRole == Recorder) return d.relayWroteResult ? "名次条已抄好，可以回看运动会手记。" :
                d.relayObservedFinish ? "回西北看台的登记桌，把自己看到的冲线次序写下来。" : "去北直道右段的白色终点线，看清两队冲线的顺序。";
            return "从地图选学校。进教学楼，从一楼右门到操场；西北看台的登记桌在计分牌左边。";
        }
        internal static bool HasScoreSheet(SummerChallengeState d)=>d.relayWroteResult||d.growthAfternoon?.priorRelayScore==true;
        internal static List<string> KnownFacts(SummerChallengeState d)
        {
            var notes = new List<string>();
            if (d.relayRole == Runner) notes.Add("我报了最后一棒。");
            else if (d.relayRole == Recorder) notes.Add("我领了记名次的夹板。");
            if (d.relayReceived) notes.Add(d.growthAfternoon?.relayBattleOutcome==GrowthRelayBattle.Safe?
                "我和前一棒在交棒线交接，把棒接进了手里。":"前一棒喊了声「接」，我回手握住了棒。");
            if (d.relayRanFinish) notes.Add("我带着棒越过了终点线。");
            if (d.relayObservedFinish) notes.Add("我在终点看到：红布条先到，蓝布条随后。");
            if (d.relayWroteResult) notes.Add("我的名次条：红队在前，蓝队在后。");
            return notes;
        }
        internal static void InstallField(FullscreenMapSceneController map)
        {
            if (!InAutumn(map.sessionState) || map.gameObject.scene.name != CampusSchoolWalk.Field || map.transform.Find(Table)) return;
            // Keep the existing interactions at their corresponding painted landmarks.
            void Spot(string id, string label, Vector2 at) {
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();
                t.transform.SetParent(map.transform,false);
                t.transform.position=at;
                t.interactionId=id; t.displayName=label; t.promptText="按 E · "+label;
                t.requireFacing=t.consumeTimeOnInteraction=false; t.unlimitedUses=true;
                t.priority=18; t.interactionRange=1.28f;
            }
            Spot(Table,"看台登记桌",SchoolFieldLayout.RelayDesk);
            Spot(Zone,"接力交棒区",SchoolFieldLayout.RelayExchange);
            Spot(Line,"北直道终点线",SchoolFieldLayout.RelayFinish);
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthRelay(GameSessionState s, string id, string action, out SummerStoryBeat b)
        {
            b = null;
            if (!GrowthRelay.NewRun(s)) return false;
            var d = s.summerChallenge; var t = s.summerStory;
            if (!GrowthRelay.InAutumn(s))
            {
                if(id!=Rest || s.locationState?.currentLocationId!="location_home") return false;
                if(action=="") {
                    b = t.day>=8 ? Say("床边","暑假的最后一页还留在床头。",("calendar","看日历 / 季末安排"),("later","先不翻")) : RestOffer(t);
                    int i=Array.IndexOf(b.choices,"calendar"); if(i>=0) b.options[i]="看日历 / 季末安排";
                } else if(action=="calendar")
                    b=Say("日历",ReadCalendar(t).text, (GrowthRelay.Preview,"看看开学怎样安排"),("quietExit","合上日历，留在今天"));
                else if(action==GrowthRelay.Preview)
                    b=Say("床头日历","下一页是六年级秋。暑假没做的事会留白，不会替我赴约、买东西或学会认路。翻过去后，不能再回到这个暑假。", (GrowthRelay.Advance,"收起暑假，进入六年级秋"),("quietExit","暂时留在暑假"));
                else if(action==GrowthRelay.Advance) {
                    d.growthSeason=GrowthRelay.Season;
                    b=Say("床头日历","九月开学了。新课本的书角还很直，漫画里的纸书签却已经软了。床头日历翻到一个普通上学日；运动会那一页也还在。");
                } else return false;
                return true;
            }
            if (action=="later" || action=="quietExit") { b=new SummerStoryBeat {closeDialogue=true}; return true; }
            if (GrowthRelay.IsFieldTarget(id) && s.locationState?.currentLocationId=="location_school")
            {
                if (id==GrowthRelay.Table) {
                    if(action==GrowthRelay.Runner && string.IsNullOrEmpty(d.relayRole)) { d.relayRole=GrowthRelay.Runner; b=Say("体育委员","「你压轴。」他把红布条系在我袖口，朝左边几条错开的白线指了指。"); }
                    else if(action==GrowthRelay.Recorder && string.IsNullOrEmpty(d.relayRole)) { d.relayRole=GrowthRelay.Recorder; b=Say("体育委员","我接过夹板。名次那一栏空着。「别看谁举手，只看谁先过线。」"); }
                    else if(action==GrowthRelay.Write && d.relayRole==GrowthRelay.Recorder && d.relayObservedFinish && !d.relayWroteResult) { d.relayWroteResult=true; b=Say("名次条","铅笔在纸上沙沙响：红队，蓝队。我把次序写在两条空线上，留下这页手记。"); }
                    else if(string.IsNullOrEmpty(d.relayRole)) b=Say("登记桌","名单末尾空着一格。桌上的夹板也还没人领。", (GrowthRelay.Runner,"系上红布条，跑最后一棒"),(GrowthRelay.Recorder,"领夹板，在终点记名次"),("later","先看看场地"));
                    else if(d.relayRole==GrowthRelay.Recorder && d.relayObservedFinish && !d.relayWroteResult) b=Say("登记桌","夹板上还空着两行。我刚刚看清了哪队先过线。", (GrowthRelay.Write,"按刚才的次序填写"),("later","暂时不写"));
                } else if(id==GrowthRelay.Zone) {
                    if(action==GrowthRelay.Take && d.relayRole==GrowthRelay.Runner && !d.relayReceived) { d.relayReceived=true; b=Say("交棒区","一声「接！」我把手向后摊开，掌心忽然一沉。前一棒松开手，前面只剩北直道上的白线。"); }
                    else if(d.relayRole==GrowthRelay.Runner && !d.relayReceived) b=Say("交棒区","身后是伙伴越来越近的脚步，我站到了白线里面。",(GrowthRelay.Take,"回手接棒，再往终点跑"),("later","等一下"));
                    else b=Say("交棒区",d.relayReceived?"棒已经在我手上，这里不用再接一次。":"几条起跑印前后错开。交棒的人会从弯道过来。");
                } else if(id==GrowthRelay.Line) {
                    if(action==GrowthRelay.Finish && d.relayRole==GrowthRelay.Runner && d.relayReceived && !d.relayRanFinish) { d.relayRanFinish=true; b=Say("终点线","我握着棒冲过白线才慢下来，回头看，交棒的伙伴还朝我挥着手。"); }
                    else if(action==GrowthRelay.Observe && d.relayRole==GrowthRelay.Recorder && !d.relayObservedFinish) { d.relayObservedFinish=true; b=Say("终点线","红布条先掠过白线，蓝布条紧跟着才到。我用拇指压住夹板，先记住这个顺序。"); }
                    else if(d.relayRole==GrowthRelay.Runner && d.relayReceived && !d.relayRanFinish) b=Say("终点线","北直道到了头，脚下就是那道漆白的横线。",(GrowthRelay.Finish,"握着棒越过白线"),("later","先停一下"));
                    else if(d.relayRole==GrowthRelay.Recorder && !d.relayObservedFinish) b=Say("终点线","两队拐出弯道，红蓝布条一前一后。要站在这里才能看清。",(GrowthRelay.Observe,"留在终点，看谁先过线"),("later","先走开"));
                }
                if(b==null) b=Say("运动会",GrowthRelay.Hint(d));
            } else if(id==Rest) b=Say("床边","窗外的桂花开了。"+GrowthRelay.Hint(d));
            else if(id==Desk) b=Say("书桌","桌角压着秋季运动会的通知：接力队员和终点记录员，都在操场西北看台登记。");
            else if(id==Family) b=Say("妈妈","「不一定非得上场，想看看也行。」妈妈把干净的运动鞋搁在门口。");
            else b=new SummerStoryBeat{closeDialogue=true}; // Summer-only activities never replay as autumn events.
            return true;
        }
    }
}
