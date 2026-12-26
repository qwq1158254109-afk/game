using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    // The first real stretch of the representative week. Legacy Wednesday-only saves
    // have fullWeek=false, so restoring them neither replays Tuesday nor migrates results.
    internal static class GrowthMeetWeek
    {
        internal const int Tuesday=2, Wednesday=3, Thursday=4, Friday=5, Weekend=6;
        internal const int RegistrationEnds=12*60, RaceStarts=9*60, RaceEnds=10*60+30;
        internal const string Board="growth_meetweek_board", Runway="growth_meetweek_tue_track", Stand="growth_meetweek_fri_stand";
        internal const string PreviewStart="growthMeetWeekPreview", Start="growthMeetWeekStart", PreviewNext="growthMeetWeekPreviewNext",
            Next="growthMeetWeekNext", Jog="growthMeetWeekJog", Greet="growthMeetWeekGreet", Runner="growthMeetWeekRunner",
            Recorder="growthMeetWeekRecorder", NoRegister="growthMeetWeekNoRegister", Watch="growthMeetWeekWatch",
            ReadResult="growthMeetWeekResult", Confirm="growthMeetWeekConfirm";
        internal static GrowthAfternoonState Data(GameSessionState s)=>GrowthSchoolAfternoon.Data(s);
        internal static bool Active(GameSessionState s)=>GrowthRelay.InAutumn(s)&&Data(s)?.fullWeek==true;
        internal static int Day(GameSessionState s)=>Active(s)?Data(s).weekDay:0;
        internal static bool IsTarget(string id)=>id==Board||id==Runway||id==Stand;
        internal static bool TrainingIsPrivate(GrowthAfternoonState p)=>p.fullWeek && p.metRunner && p.minute<=GrowthSchoolAfternoon.TrainingMinute;
        internal static bool OpenRegistration(GrowthAfternoonState p)=>p.fullWeek&&p.weekDay==Thursday&&p.minute<RegistrationEnds;
        internal static bool LiveRace(GameSessionState s)=>Active(s)&&!GrowthWeekTable.Regular(s)&&Data(s).weekDay==Friday&&!Data(s).raceConcluded&&Data(s).minute>=RaceStarts&&Data(s).minute<RaceEnds;
        internal static bool UseOriginalTrack(GameSessionState s)=>Active(s)?LiveRace(s):!GrowthSchoolAfternoon.Active(s);
        internal static bool CanWatch(GameSessionState s)=>LiveRace(s)&&!Data(s).sawRace&&!s.summerChallenge.relayReceived&&!s.summerChallenge.relayObservedFinish;
        internal static bool CanReadResult(GameSessionState s)=>Active(s)&&Data(s).raceConcluded;
        internal static string Label(GameSessionState s){
            var p=Data(s);string day=GrowthWeekTable.DayName(p.weekDay);
            return "六年级秋 · "+day+" "+GrowthSchoolAfternoon.Clock(p.minute);
        }
        internal static string Hint(GameSessionState s){
            var p=Data(s);
            if(GrowthWeekTable.Regular(s)||p.weekDay==GrowthWeekTable.Monday||p.weekDay>=Weekend)return "在周表安排普通活动。真实参加和世界事件各自记录。";
            if(p.weekDay==Tuesday)return "校门进楼，走廊右侧到操场。跑步和打招呼都由自己决定；校门公告或卧室可预览周三。";
            if(p.weekDay==Wednesday)return p.closed?"已结束周三放学后。到校门公告、阅读桌或卧室翻到周四午间。":GrowthSchoolAfternoon.Guidance(s);
            if(p.weekDay==Thursday)return p.minute<RegistrationEnds?"校门公告可以报名最后一棒或记录员。12:00截止，不报也能过周五。":"报名已经收表。到校门公告或卧室预览周五。";
            if(p.weekDay==Friday && p.sawRace && !p.raceConcluded) return "已经在看台看过这场，不能补登成参赛。可以翻到周末。";
            if(p.weekDay==Friday)return p.raceConcluded?"运动会已经散场；到校门公告读结果，或进入周末。":"操场运动会已经开始。跑者去交棒区，记录员去终点；也能站在看台看，不去照常结束。";
            return "运动会结束了。校门仍可读公告；亲手做的事在手记。卧室可继续到寒假。";
        }
        internal static List<string> Facts(GameSessionState s)
        {
            var p=Data(s);var d=s.summerChallenge;var notes=new List<string>();
            if(p.jogged)notes.Add("周二我在操场慢跑过。");
            if(p.metRunner)notes.Add("周二跑完，我跟练交棒的同学打了招呼。");
            if(p.privateInviteHeard)notes.Add("周三，他单独来问我愿不愿意练最后一棒。");
            if(p.privateInviteAgreed)notes.Add(p.trained?"我说定去合练，也亲自试了交棒。":p.minute>=GrowthSchoolAfternoon.TrainingEnd || p.weekDay>Wednesday?"我说定去合练，但没有练成完整交接。":"我说定会去合练。");
            if(p.weekRegistration=="runner")notes.Add("周四我报了最后一棒。");
            else if(p.weekRegistration=="recorder")notes.Add("周四我报了记录员。");
            else if(p.weekRegistration=="none")notes.Add("周四我明确选择了不报名。");
            if(p.sawRace)notes.Add("周五我在看台亲眼看见红队先过线。");
            if(p.readRaceResult)notes.Add("我读过散场后贴出的赛果；红队在前，蓝队在后。");
            if(p.relayBattleOutcome==GrowthRelayBattle.Dropped)
                notes.Add("我亲自试了正式交棒，但没接稳。没有补记跑完全程。");
            if(p.relayBattleOutcome==GrowthRelayBattle.Withdrew)
                notes.Add("我去了交棒区，但把这一棒让给替补，不是接棒失手。");
            if(p.raceConcluded && p.weekRegistration=="runner" && !d.relayReceived)notes.Add("我没有接到正式最后一棒，替补顶上了。");
            if(p.raceConcluded && p.weekRegistration=="recorder" && !d.relayObservedFinish)notes.Add("我的记录位置有人代了班，没有我亲手写的名次条。");
            return notes;
        }

        internal static void Begin(GameSessionState s)
        {
            var p=Data(s);
            if(!p.fullWeek)
            {
                // The short autumn sample could already be played after merely opening the desk.
                // Archive those real facts; never give them to the upcoming formal Friday.
                var d=s.summerChallenge;
                var prior=GrowthRelay.KnownFacts(d);
                if(prior.Count>0)
                {
                    p.priorRelayNotes=prior;
                    p.priorRelayScore=d.relayWroteResult;
                    d.relayRole=null;d.relayReceived=d.relayRanFinish=d.relayObservedFinish=d.relayWroteResult=false;
                }
            }
            if(p.weekTable==null)p.weekTable=new GrowthWeekPlan();p.fullWeek=true;p.started=true;p.closed=false;p.weekDay=Tuesday;p.minute=GrowthSchoolAfternoon.BellMinute;
            p.walkedSeconds=0;p.lastPlace="campus";GrowthSchoolAfternoon.Touch(p);
        }
        internal static void Advance(GameSessionState s)
        {
            if(!Active(s))return;
            var p=Data(s);
            if(p.weekDay==Tuesday){p.weekDay=Wednesday;p.minute=GrowthSchoolAfternoon.BellMinute;p.closed=false;}
            else if(p.weekDay==Wednesday&&p.closed){p.weekDay=Thursday;p.minute=11*60+40;}
            else if(p.weekDay==Thursday){p.weekDay=Friday;p.minute=RaceStarts;}
            else if(p.weekDay==Friday){p.weekDay=Weekend;p.minute=9*60;Conclude(p);}
            else return;
            p.walkedSeconds=0;p.lastPlace=p.weekDay==Weekend?"home":"campus";
            s.playerState.energy=Mathf.Min(s.playerState.maxEnergy,s.playerState.energy+18);
            GrowthSchoolAfternoon.Touch(p);
        }
        internal static void Conclude(GrowthAfternoonState p){if(!p.raceConcluded){p.raceConcluded=true;GrowthSchoolAfternoon.Touch(p);}}
        internal static bool Tick(GameSessionState s,float seconds)
        {
            if(!Active(s)||(Day(s)==Wednesday&&!GrowthWeekTable.Regular(s))||!(seconds>0)||float.IsInfinity(seconds))return false;
            var p=Data(s);
            if(p.minute>=24*60-1)return false;
            p.walkedSeconds+=seconds;int m=(int)(p.walkedSeconds/1.25f);
            if(m<=0)return false;p.walkedSeconds-=m*1.25f;
            p.minute=Mathf.Min(24*60-1,p.minute+m);
            if(p.weekDay==Friday&&p.minute>=RaceEnds)Conclude(p);
            return true;
        }

        static string SceneOf(string id)=>id==Board?CampusFrontGate.SceneName:CampusSchoolWalk.Field;
        internal static bool LiveTarget(FullscreenMapSceneController m,MapInteractionTarget t)=>m && m.player && Active(m.sessionState) &&
            m.gameObject.scene.name==SceneOf(t.interactionId) && t.gameObject.scene==m.gameObject.scene &&
            t.TrySelectionDistance(m.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController map)
        {
            if(!Active(map.sessionState))return;
            int day=Day(map.sessionState);string scene=map.gameObject.scene.name;
            void Spot(string id,string name,Vector2 at){
                if(map.transform.Find(id))return;
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();
                t.transform.SetParent(map.transform,false);t.transform.position=at;
                t.interactionId=id;t.displayName=name;t.promptText="按 E · "+name;t.priority=20;
                t.requireFacing=t.consumeTimeOnInteraction=false;t.unlimitedUses=true;t.interactionRange=1.25f;
            }
            if(scene==CampusFrontGate.SceneName && (day!=Wednesday||GrowthWeekTable.Regular(map.sessionState)))Spot(Board,"校门 · 运动会公告",new Vector2(5.52f,1.80f));
            if(scene==CampusSchoolWalk.Field && day==Tuesday && !GrowthWeekTable.Regular(map.sessionState))Spot(Runway,"跑道 · 慢跑与交棒练习",SchoolFieldLayout.RelayExchange);
            if(scene==CampusSchoolWalk.Field && day==Friday && !GrowthWeekTable.Regular(map.sessionState))Spot(Stand,"北侧看台 · 观赛",SchoolFieldLayout.Stand(192f,150f));
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthMeetWeek(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;
            if(!GrowthRelay.InAutumn(s))return false;
            var p=GrowthMeetWeek.Data(s);
            if(p==null)return false;
            bool home=s.locationState?.currentLocationId=="location_home",school=s.locationState?.currentLocationId=="location_school";
            if(!p.started&&id==Desk&&home){
                if(a==GrowthMeetWeek.PreviewStart){
                    b=Say("运动会周手账","从周二放学后 16:00 开始。周三有合练，周四 12:00 停止报名，周五上午比赛；不强制参加。"+
                        (GrowthRelay.KnownFacts(s.summerChallenge).Count>0?"\n此前操场手记会另外保留，不代填这次报名或成绩。":""),
                        (GrowthMeetWeek.Start,"确认，从周二开始"),(GrowthSchoolAfternoon.Show,"回手账"));return true;
                }
                if(a==GrowthMeetWeek.Start){GrowthMeetWeek.Begin(s);b=new SummerStoryBeat{destination="school"};return true;}
            }
            if(!GrowthMeetWeek.Active(s))return false;
            if(GrowthWeekTable.Regular(s) && (id==GrowthMeetWeek.Runway||id==GrowthMeetWeek.Stand)){
                b=new SummerStoryBeat{closeDialogue=true};return true;
            }
            int day=p.weekDay;
            if(day==GrowthMeetWeek.Wednesday&&!p.closed)return false;
            bool dayBook=(home&&(id==Rest||id==Desk)) || school&&id==GrowthMeetWeek.Board ||
                day==GrowthMeetWeek.Wednesday&&school&&(id==GrowthSchoolAfternoon.Bell||id==GrowthSchoolAfternoon.Library);
            if(dayBook){
                if(home&&id==Rest&&(p.weekTable?.archived==true||day==GrowthMeetWeek.Weekend&&p.weekTable==null))return false; // original move to winter
                if(a=="later"||a=="quietExit"){b=new SummerStoryBeat{closeDialogue=true};return true;}
                if(a==GrowthMeetWeek.PreviewNext && day<GrowthMeetWeek.Weekend){
                    string body=day==GrowthMeetWeek.Tuesday?"略过未做的活动，下一次在周三 16:00 操作。没打招呼就没认识同学。":
                        day==GrowthMeetWeek.Wednesday?"下一次在周四 11:40 操作，12:00截止。合练不替我报名。":
                        day==GrowthMeetWeek.Thursday?"下一次是周五上午。没有亲自确认的岗位一律不代填。":
                        "翻到周末。没亲自到场也会照常散场；没接棒、没冲线、没观察、没写的不补。";
                    b=Say("下一个时段",body,(GrowthMeetWeek.Next,"确认，翻到下一时段"),("later","先留在现在"));return true;
                }
                if(a==GrowthMeetWeek.Next && day<GrowthMeetWeek.Weekend){
                    GrowthMeetWeek.Advance(s);b=new SummerStoryBeat{destination=p.weekDay==GrowthMeetWeek.Weekend?"home":"school"};return true;
                }
                if(!GrowthWeekTable.Regular(s)&&day==GrowthMeetWeek.Thursday && id==GrowthMeetWeek.Board && GrowthMeetWeek.OpenRegistration(p) && string.IsNullOrEmpty(p.weekRegistration)){
                    if(a==GrowthMeetWeek.Runner||a==GrowthMeetWeek.Recorder||a==GrowthMeetWeek.NoRegister){
                        string what=a==GrowthMeetWeek.Runner?"跑最后一棒":a==GrowthMeetWeek.Recorder?"在终点当记录员":"不报名";
                        b=Say("确认报名","打算"+what+"。报名不等于比赛已参加；没到场会由替补接手。",
                            ("commit_"+a,"确认"+what),("meetReturn","取消，回公告"));return true;
                    }
                    if(a.StartsWith("commit_",StringComparison.Ordinal)){
                        if(a=="commit_"+GrowthMeetWeek.Runner)p.weekRegistration="runner";
                        else if(a=="commit_"+GrowthMeetWeek.Recorder)p.weekRegistration="recorder";
                        else if(a=="commit_"+GrowthMeetWeek.NoRegister)p.weekRegistration="none";
                        else return false;
                        if(p.weekRegistration!="none")s.summerChallenge.relayRole=p.weekRegistration;
                        GrowthSchoolAfternoon.Touch(p);b=Say("报名簿",p.weekRegistration=="none"?"我没有把名字写进两个岗位。":"名字已经写上。周五还得亲自到操场。");return true;
                    }
                    if(a==""||a=="meetReturn"){
                        b=Say("报名簿","现在 "+GrowthSchoolAfternoon.Clock(p.minute)+"。周四 12:00 收表，想选一个岗位吗？",
                            (GrowthMeetWeek.Runner,"报名跑最后一棒"),(GrowthMeetWeek.Recorder,"报名做记录员"),(GrowthMeetWeek.NoRegister,"不参加报名"),
                            (GrowthMeetWeek.PreviewNext,"预览周五 · 可以跳过"),(GrowthWeekTable.Open,"看七天日程"));return true;
                    }
                }
                if(id==GrowthMeetWeek.Board&&a==GrowthMeetWeek.ReadResult&&GrowthMeetWeek.CanReadResult(s)&&!p.readRaceResult){
                    p.readRaceResult=true;GrowthSchoolAfternoon.Touch(p);b=Say("赛果公告","红队在前、蓝队随后。我只是读到公告，不等于我亲眼看过或写了名次条。");return true;
                }
                if(a==""||a=="meetReturn"){
                    string text=day==GrowthMeetWeek.Thursday&&!string.IsNullOrEmpty(p.weekRegistration)?"我的报名决定已写下，周五还得亲自到场。":GrowthMeetWeek.Hint(s);
                    b=Say("运动会周手账",text,
                        (day<GrowthMeetWeek.Weekend?(GrowthMeetWeek.PreviewNext,"预览下一时段"):default),(GrowthWeekTable.Open,"看七天日程"),
                        (id==GrowthMeetWeek.Board&&GrowthMeetWeek.CanReadResult(s)&&!p.readRaceResult?(GrowthMeetWeek.ReadResult,"读散场后的赛果公告"):default),("later","先不翻"));return true;
                }
            }
            if(school && day==GrowthMeetWeek.Tuesday && id==GrowthMeetWeek.Runway){
                if(a==GrowthMeetWeek.Jog && !p.jogged && p.minute+25<=GrowthSchoolAfternoon.SlotEnd && s.playerState.energy>=6){
                    p.jogged=true;p.minute+=25;s.playerState.energy-=6;GrowthSchoolAfternoon.Touch(p);
                    b=Say("跑道","我跑了一小段，旁边两个人正在试什么时候喊「接」。停下来打招呼，还是先走？",
                        (GrowthMeetWeek.Greet,"跑完后主动打招呼"),("later","不打扰，先走"));return true;
                }
                if(a==GrowthMeetWeek.Greet&&p.jogged&&!p.metRunner&&p.minute<=GrowthSchoolAfternoon.SlotEnd){
                    p.metRunner=true;GrowthSchoolAfternoon.Touch(p);b=Say("同学","「我在练最后一棒的口令。明天想找个人一起试。」我们这才算打过招呼。");return true;
                }
                if(a==""){
                    b=Say("跑道",p.minute>GrowthSchoolAfternoon.SlotEnd?"操场下课的这段时间结束了，同学已经回去了。":p.metRunner?"刚打完招呼，他还在练口令。":"有人在练口令。可以先在跑道上慢跑 25 分钟，要 6 点精力。",
                        (!p.jogged&&p.minute+25<=GrowthSchoolAfternoon.SlotEnd&&s.playerState.energy>=6?(GrowthMeetWeek.Jog,"亲自在跑道慢跑"):default),
                        (p.jogged&&!p.metRunner&&p.minute<=GrowthSchoolAfternoon.SlotEnd?(GrowthMeetWeek.Greet,"走到同学旁边打招呼"):default),("later","先走开"));return true;
                }
            }
            if(school && day==GrowthMeetWeek.Friday && id==GrowthMeetWeek.Stand){
                if(a==GrowthMeetWeek.Watch && GrowthMeetWeek.CanWatch(s) && p.minute+5<GrowthMeetWeek.RaceEnds){
                    p.sawRace=true;p.minute+=5;GrowthSchoolAfternoon.Touch(p);b=Say("看台","我亲眼看到红布条先过线，蓝队紧跟着。站在看台看，没有替代记录员在终点的工作。");return true;
                }
                if(a==""){b=Say("看台",p.raceConcluded?"运动会已经散场，校门会贴出赛果。":"这里能看见两队冲线；旁观不会得到亲笔赛果。",
                    (GrowthMeetWeek.CanWatch(s)&&p.minute+5<GrowthMeetWeek.RaceEnds?(GrowthMeetWeek.Watch,"改作旁观（本场不再补跑或记录）"):default),
                    (GrowthMeetWeek.PreviewNext,"预览进入周末"),("later","继续看地图"));return true;}
                if(a==GrowthMeetWeek.PreviewNext){b=Say("下一时段","过了比赛这天，没有亲自参与的事不补。一会儿就到周末。",
                    (GrowthMeetWeek.Next,"确认，进入周末"),("later","仍留在周五"));return true;}
                if(a==GrowthMeetWeek.Next){GrowthMeetWeek.Advance(s);b=new SummerStoryBeat{destination="home"};return true;}
            }
            if(GrowthRelay.IsFieldTarget(id)){
                if(!GrowthMeetWeek.LiveRace(s) || p.sawRace || (id==GrowthRelay.Table && string.IsNullOrEmpty(s.summerChallenge.relayRole))){
                    b=a=="later"?new SummerStoryBeat{closeDialogue=true}:Say("运动会",p.raceConcluded?"运动会散场了，校门有公告。":p.sawRace?"我已经在看台看完了这一场，不能回头补赛。":"周四报名已截止；现在不能临时挑最后一棒或记录员。可以去看台看。",("later","回操场"));return true;
                }
            }
            if(TryFormalRelay(s,id,a,out b)) return true;
            if(GrowthMeetWeek.IsTarget(id)&&a=="later"){b=new SummerStoryBeat{closeDialogue=true};return true;}
            return false;
        }
    }
}
