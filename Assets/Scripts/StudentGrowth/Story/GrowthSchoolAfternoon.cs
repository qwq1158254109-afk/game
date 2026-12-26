using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    [Serializable]
    public sealed class GrowthAfternoonState
    {
        public int revision, minute = 16*60, cursor;
        public bool fullWeek, jogged, metRunner, privateInviteHeard, privateInviteAgreed, raceConcluded, sawRace, readRaceResult;
        public int weekDay; public GrowthWeekPlan weekTable;
        public string weekRegistration;
        public bool relayUsesFeature;
        public string relayBattleOutcome;
        public List<string> priorRelayNotes;
        public bool priorRelayScore;
        public float walkedSeconds;
        public bool started, closed, asked, trained, observed;
        public int eveningStudyMinutes;
        [NonSerialized] internal int pendingLibraryCursor=-1;
        [NonSerialized] internal string pendingLibraryFrom;
        [NonSerialized] internal bool pendingLibraryAll;
        public int studyMinutes, readingMinutes, restMinutes;
        public string response, lastPlace = "campus", lastNotice;
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<string> plan = new List<string>{ "study" };
    }

    // First retail checkpoint for the approved representative week: Wednesday,
    // after ordinary classes have ended. Draft values are visible on the planner.
    internal static class GrowthSchoolAfternoon
    {
        internal const string Bell="growth_wed_bell", Teacher="growth_wed_teacher", Track="growth_wed_track", Library="growth_wed_library";
        internal const string AutoLibrary="growth_wed_visit_library", Open="growthWedOpen", Edit="growthWedEdit",
            Study="growthWedAddStudy", Read="growthWedAddRead", Rest="growthWedAddRest", Reorder="growthWedOrder",
            RemoveLast="growthWedRemoveLast", Rotate="growthWedRotate", Show="growthWedShow", StartPreview="growthWedStartPreview", Start="growthWedStart",
            StudyChoice="growthWedStay", AskChoice="growthWedAsk", MoveChoice="growthWedMove", FreeChoice="growthWedFree",
            Continue="growthWedContinue", All="growthWedRunRest", Step="growthWedStep", Wait="growthWedWait",
            AskTeacher="growthWedAskTeacher", Train="growthWedTrain", Watch="growthWedWatch", FinishPreview="growthWedFinishPreview", Finish="growthWedFinish";
        internal const int BellMinute=16*60, TrainingMinute=16*60+40, TrainingEnd=17*60+10, LibraryClose=18*60, SlotEnd=19*60;
        const float SecondsPerMinute=1.25f;

        internal static GrowthAfternoonState Data(GameSessionState s)=>s?.summerChallenge?.growthAfternoon;
        internal static bool Offered(GameSessionState s)=>GrowthRelay.InAutumn(s) && (Data(s)!=null || string.IsNullOrEmpty(s.summerChallenge.relayRole));
        internal static bool Active(GameSessionState s)=>GrowthRelay.InAutumn(s) && Data(s)?.started==true && !Data(s).closed &&
            (!Data(s).fullWeek || Data(s).weekDay==GrowthMeetWeek.Wednesday);
        internal static int Revision(GameSessionState s)=>Data(s)?.revision??0;
        internal static void Touch(GrowthAfternoonState p){unchecked{p.revision++;}}
        internal static string Clock(int m)=>(m/60).ToString("00")+":"+(m%60).ToString("00");
        internal static string Label(GameSessionState s)=>"六年级秋 · 周三 "+Clock(Data(s).minute);
        internal static string Guidance(GameSessionState s){
            var p=Data(s);
            if(string.IsNullOrEmpty(p.response))return "校门告示旁有合练通知，也可以改周三的安排。";
            if(p.response=="ask"&&!p.asked&&p.minute<TrainingMinute)return "想先问一道题，就进教室去老师桌前；合练 16:40 分组。";
            if((p.response=="ask"||p.response=="move")&&!p.trained&&!p.observed)return "去操场的交棒位置；过 16:40 只可旁观。";
            if(p.response=="free")return "自己走、自己看。到校门告示、图书馆阅读桌或家里书桌可继续。";
            return "可到校门告示、图书馆阅读桌或家里书桌，查看并执行余下日程。";
        }
        internal static List<string> Facts(GrowthAfternoonState p)
        {
            var n=new List<string>();
            if(p==null || !p.started)return n;
            if(p.studyMinutes>0)n.Add("我完成了 "+p.studyMinutes+" 分钟常规自习。");
            if(p.readingMinutes>0)n.Add("我读了 "+p.readingMinutes+" 分钟自己的书。");
            if(p.restMinutes>0)n.Add("我安排歇脚 "+p.restMinutes+" 分钟。");
            if(p.asked)n.Add("我在老师桌前问过一道题。");
            if(p.trained)n.Add("我在 16:40 分组时亲自练了交棒，没有报上正式接力。");
            if(p.observed)n.Add("我到场看过合练，没有补记交棒。");
            return n;
        }

        internal static string Name(string id)=>id=="study"?"图书馆自习":id=="read"?"读自己的书":"歇脚";
        static string Place(string id,string from)=>id=="rest"?from:"library";
        static int Duration(string id)=>id=="study"?45:id=="read"?35:20;
        static int Cost(string id)=>id=="study"?8:id=="read"?5:-6;
        internal static bool Valid(string id)=>id=="study"||id=="read"||id=="rest";
        internal static string Detail(string id)=>Name(id)+" "+Duration(id)+" 分 · "+(Cost(id)>0?"精力−"+Cost(id):"恢复精力 "+(-Cost(id)))+" · 不花钱";
        internal static int Travel(string from,string to)=>from==to?0:from=="home"||to=="home"?10:5;
        internal static bool Predict(GrowthAfternoonState p,IEnumerable<string> list, int energy,int max,out string issue,out string planLines,string actualPlace=null)
        {
            int m=p.started?p.minute:BellMinute;string where=p.started?actualPlace??p.lastPlace:"campus";
            var lines=new List<string>();issue=null;
            foreach(string id in list){
                if(!Valid(id)){issue="这个活动不在周三安排里。";break;}
                string dest=Place(id,where);int travel=Travel(where,dest), from=m+travel, end=from+Duration(id), cost=Cost(id);
                if(end>(id!="rest"?LibraryClose:SlotEnd)){issue=id!="rest"?"排到图书馆关门以后了。":"这件事会超过放学后时段。";break;}
                if(energy<cost){issue=Name(id)+"时精力不够。先歇脚、删掉一项或留给晚上。";break;}
                energy=Mathf.Min(max,energy-cost);m=end;where=dest;
                lines.Add(Clock(from)+"–"+Clock(end)+" "+Name(id)+(travel>0?"（走 "+travel+" 分）":"")+" · "+(cost>=0?"精力−"+cost:"精力+"+(-cost))+" · 余 "+energy+" · ¥0");
            }
            planLines=string.Join("\n",lines);return issue==null;
        }
        internal static string NextPlace(GrowthAfternoonState p,string from)=>p.cursor<p.plan.Count?Place(p.plan[p.cursor],from):from;
        internal static bool RunOne(GameSessionState s,out string result,string actualPlace=null)
        {
            var p=Data(s);result="";
            if(!Active(s) || string.IsNullOrEmpty(p.response) || p.cursor>=p.plan.Count){result="这一段没有待执行的安排。";return false;}
            if((p.response=="ask"||p.response=="move") && !p.trained && !p.observed && p.minute<=TrainingMinute){
                result="合练还没结束。可以亲自去、继续自由行动，或改计划，不会自动替你赴约。";return false;
            }
            string id=p.plan[p.cursor];var actor=s.playerState;
            string from=actualPlace??p.lastPlace, to=Place(id,from);
            if(!Predict(p,new[]{id},actor.energy,actor.maxEnergy,out var issue,out var desc,from)){result=issue;return false;}
            p.minute+=Travel(from,to)+Duration(id);p.lastPlace=to;
            actor.energy=Mathf.Min(actor.maxEnergy,actor.energy-Cost(id));
            if(id=="study")p.studyMinutes+=Duration(id);else if(id=="read")p.readingMinutes+=Duration(id);else p.restMinutes+=Duration(id);
            p.cursor++;p.lastNotice=result=desc;Touch(p);return true;
        }
        internal static bool CanRun(GameSessionState s,string from,out string message)
        {
            var p=Data(s);
            if(!Active(s) || string.IsNullOrEmpty(p.response) || p.cursor>=p.plan.Count){message="这一段没有待执行的安排。";return false;}
            if((p.response=="ask"||p.response=="move") && !p.trained && !p.observed && p.minute<=TrainingMinute){
                message="合练还没结束。可先亲自去、自由行动，或改计划；不会自动代替赴约。";return false;
            }
            return Predict(p,new[]{p.plan[p.cursor]},s.playerState.energy,s.playerState.maxEnergy,out message,out _,from);
        }
        internal static void QueueLibrary(GrowthAfternoonState p,string from,bool all)
        {
            // Retain only an in-memory request. If the transfer is blocked, nothing is completed or serialized.
            p.pendingLibraryCursor=p.cursor;p.pendingLibraryFrom=from;p.pendingLibraryAll=all;
        }
        internal static void CompleteLibraryArrival(FullscreenMapSceneController map)
        {
            if(!map || !map.player || map.gameObject.scene.name!=CampusSchoolWalk.Library || !Active(map.sessionState))return;
            var p=Data(map.sessionState);
            if(p.pendingLibraryCursor<0 || p.pendingLibraryCursor!=p.cursor)return;
            string from=p.pendingLibraryFrom;bool all=p.pendingLibraryAll;
            p.pendingLibraryCursor=-1;p.pendingLibraryFrom=null;p.pendingLibraryAll=false;
            bool landed=false;
            foreach(var anchor in UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>())
                if(anchor.gameObject.scene==map.gameObject.scene && anchor.spawnPointId==CampusSchoolWalk.LibraryArrival &&
                    ((Vector2)(anchor.transform.position-map.player.position)).sqrMagnitude<.25f){landed=true;break;}
            if(!landed)return;
            if(!RunOne(map.sessionState,out _,from))return;
            while(all && p.cursor<p.plan.Count && NextPlace(p,"library")=="library" && RunOne(map.sessionState,out _,"library")) { }
            GameToastView.ShowStoryArrival(p.lastNotice,map);
        }
        internal static bool Tick(GameSessionState s,float seconds)
        {
            if(!Active(s)||!(seconds>0)||float.IsInfinity(seconds))return false;
            var p=Data(s);if(p.minute>=SlotEnd)return false;
            p.walkedSeconds+=seconds;
            int m=(int)(p.walkedSeconds/SecondsPerMinute);
            if(m<=0)return false;
            p.walkedSeconds-=m*SecondsPerMinute;p.minute=Mathf.Min(SlotEnd,p.minute+m);return true;
        }
        internal static bool IsTarget(string id)=>id==Bell||id==Teacher||id==Track||id==Library;
        static string SceneFor(string id)=>id==Bell?CampusFrontGate.SceneName:id==Teacher?CampusSchoolWalk.Classroom:id==Track?CampusSchoolWalk.Field:CampusSchoolWalk.Library;
        static bool ClosedWednesdayBook(GameSessionState s,string id)=>GrowthMeetWeek.Active(s)&&GrowthMeetWeek.Day(s)==GrowthMeetWeek.Wednesday&&
            Data(s).closed&&(id==Bell||id==Library);
        internal static bool LiveTarget(FullscreenMapSceneController m,MapInteractionTarget t)=>
            m && m.player && (Active(m.sessionState)||ClosedWednesdayBook(m.sessionState,t.interactionId)) && m.gameObject.scene.name==SceneFor(t.interactionId) &&
            t.gameObject.scene==m.gameObject.scene && t.TrySelectionDistance(m.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController map)
        {
            if(!Active(map.sessionState)&&!ClosedWednesdayBook(map.sessionState,Bell))return;
            string scene=map.gameObject.scene.name;
            void Spot(string id,string name,Vector2 at){
                if(map.transform.Find(id))return;
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();
                t.transform.SetParent(map.transform,false);t.transform.position=at;
                t.interactionId=id;t.displayName=name;t.promptText="按 E · "+name;
                t.requireFacing=t.consumeTimeOnInteraction=false;t.unlimitedUses=true;t.priority=18;t.interactionRange=1.25f;
            }
            if(scene==SceneFor(Bell))Spot(Bell,"放学告示 · 周三手账",new Vector2(5.52f,1.80f));
            if(Active(map.sessionState)&&scene==SceneFor(Teacher))Spot(Teacher,"教师桌 · 问一道题",new Vector2(3f,3f));
            if(Active(map.sessionState)&&scene==SceneFor(Track))Spot(Track,"北直道 · 公开合练",SchoolFieldLayout.RelayExchange);
            if(scene==SceneFor(Library))Spot(Library,"阅读桌 · 继续手账",new Vector2(-7.45f,-2.90f));
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthAfternoon(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;
            if(!GrowthSchoolAfternoon.Offered(s))return false;
            bool home=s.locationState?.currentLocationId=="location_home", school=s.locationState?.currentLocationId=="location_school";
            bool desk=home&&id==Desk, bell=school&&id==GrowthSchoolAfternoon.Bell, library=school&&id==GrowthSchoolAfternoon.Library;
            var p=GrowthSchoolAfternoon.Data(s);
            if(p?.closed==true)return false;
            if(GrowthSchoolAfternoon.Active(s)&&home&&id==Rest){
                if(a=="")b=Say("床头日历","周三还有没处理的安排。睡过去前可以看看会错过什么。",
                    (GrowthSchoolAfternoon.FinishPreview,"预览结束周三"),("later","继续过今天"));
                else if(a==GrowthSchoolAfternoon.FinishPreview)b=FinishWednesday();
                else if(a==GrowthSchoolAfternoon.Finish){p.closed=true;GrowthSchoolAfternoon.Touch(p);b=Say("床头日历","这段结束，没去和没做的事都不补。运动会和正式报名没有替我决定。");}
                else if(a=="later"||a=="quietExit")b=new SummerStoryBeat{closeDialogue=true};
                return b!=null;
            }
            if(p==null && desk){
                if(a=="") {b=Say("书桌","下面压着运动会周的手账。先试着排一段周三放学后的时间。",
                    (GrowthSchoolAfternoon.Open,"打开运动会周手账"),("later","先不排"));return true;}
                if(a!=GrowthSchoolAfternoon.Open)return false;
                p=s.summerChallenge.growthAfternoon=new GrowthAfternoonState();
            }
            if(p==null) return false;
            if(GrowthSchoolAfternoon.Active(s)&&school&&id==GrowthSchoolAfternoon.Teacher)
            {
                if(a==GrowthSchoolAfternoon.AskTeacher && !p.asked && p.minute+15<=GrowthSchoolAfternoon.LibraryClose && s.playerState.energy>=4){
                    p.asked=true;p.minute+=15;p.lastPlace="campus";s.playerState.energy-=4;GrowthSchoolAfternoon.Touch(p);
                    b=Say("老师","「你先指出哪一行让你卡住了。」我把卡住的地方给老师看，老师让我开始前先把问题读完整。问完用了十五分钟。");
                } else if(a==""){
                    bool can=!p.asked&&p.minute+15<=GrowthSchoolAfternoon.LibraryClose&&s.playerState.energy>=4;
                    b=Say("教师桌",p.asked?"那道题已经问过了。":can?"老师还在桌前。问一道题约十五分钟，消耗四点精力。":"这个时间或精力不够再问完整一道题了。",
                        (can?(GrowthSchoolAfternoon.AskTeacher,"把卡住的一道题指给老师看"):default),("later","先离开"));
                }
                return b!=null;
            }
            if(GrowthSchoolAfternoon.Active(s)&&school&&id==GrowthSchoolAfternoon.Track)
            {
                if(GrowthWeekTable.Raining(s)){b=a=="later"?new SummerStoryBeat{closeDialogue=true}:Say("跑道","地上全是水，今天的室外合练已取消。",("later","回走廊"));return true;}
                if(a==GrowthSchoolAfternoon.Wait && p.minute<GrowthSchoolAfternoon.TrainingMinute && !p.trained && !p.observed){
                    p.minute=GrowthSchoolAfternoon.TrainingMinute;p.lastPlace="campus";GrowthSchoolAfternoon.Touch(p);a="";
                }
                if(a==GrowthSchoolAfternoon.Train && !p.trained && !p.observed && p.minute==GrowthSchoolAfternoon.TrainingMinute && s.playerState.energy>=10){
                    p.minute+=30;p.trained=true;p.lastPlace="campus";s.playerState.energy-=10;GrowthSchoolAfternoon.Touch(p);
                    b=Say("操场","我站进练习队。等同伴的手伸过白线，我才喊「接」，掌心碰到练习棒。这里只练口令，没有代我报名正式比赛，也没有正式赛果。");
                } else if(a==GrowthSchoolAfternoon.Watch && p.minute>=GrowthSchoolAfternoon.TrainingMinute && !p.trained && !p.observed && p.minute+5<=GrowthSchoolAfternoon.TrainingEnd){
                    p.minute+=5;p.observed=true;p.lastPlace="campus";GrowthSchoolAfternoon.Touch(p);
                    b=Say("操场","我在跑道外看了五分钟。看到了别人交棒的样子，不算我亲自练过。");
                } else if(a==""){
                    bool pending=!p.trained&&!p.observed;
                    string msg=!pending?"我已经在场边留下一段记录。":p.minute<GrowthSchoolAfternoon.TrainingMinute?"公开合练 16:40 分组。现在 "+GrowthSchoolAfternoon.Clock(p.minute)+"，可以等一等。" :
                        p.minute==GrowthSchoolAfternoon.TrainingMinute?"队伍正分组。亲自试交棒需 30 分钟、10 点精力。": p.minute+5<=GrowthSchoolAfternoon.TrainingEnd ? "已经分好组。来晚了，可以在外面看，不能补完整交接。" : "最后一轮已经收尾。这里只剩收回去的器材，不能补旁观记录。";
                    b=Say("操场",msg,(pending&&p.minute<GrowthSchoolAfternoon.TrainingMinute?(GrowthSchoolAfternoon.Wait,"留在这里等到 16:40"):default),
                        (pending&&p.minute==GrowthSchoolAfternoon.TrainingMinute&&s.playerState.energy>=10?(GrowthSchoolAfternoon.Train,"实际参加交棒合练"):default),
                        (pending&&p.minute>=GrowthSchoolAfternoon.TrainingMinute&&p.minute+5<=GrowthSchoolAfternoon.TrainingEnd?(GrowthSchoolAfternoon.Watch,"站在外面看五分钟"):default),("later","继续自己逛"));
                }
                return b!=null;
            }
            if(!desk && !bell && !library)return false;

            if(a=="later"||a=="quietExit"){b=new SummerStoryBeat{closeDialogue=true};return true;}
            if((a==""||a==GrowthSchoolAfternoon.Open||a==GrowthSchoolAfternoon.Show||a==GrowthSchoolAfternoon.Continue) && p.started && string.IsNullOrEmpty(p.response)){
                if(GrowthWeekTable.Raining(s)){
                    b=Say("雨天通知","雨把跑道打湿，今天的合练取消，没人需要赴那个约。可以保留自习或亲自去逛。",
                        (GrowthWeekTable.RainAck,"知道了，保留原计划"), (GrowthSchoolAfternoon.FreeChoice,"改为自己探索"));return true;
                }
                bool privateInvite=bell&&GrowthMeetWeek.TrainingIsPrivate(p);
                if (privateInvite && !p.privateInviteHeard) { p.privateInviteHeard=true;GrowthSchoolAfternoon.Touch(p); }
                b=Say(privateInvite?"同学来约":"公开合练通知",
                    (privateInvite?"「昨天在跑道见过。16:40 想不想来一起练最后一棒？」":"16:40 操场分组。不是跟谁约好了，没报也可以自己去。")+
                    "现在是 "+GrowthSchoolAfternoon.Clock(p.minute)+"；原计划可保留或改动。",
                    (GrowthSchoolAfternoon.StudyChoice,"保留图书馆安排，不答应合练"),(GrowthSchoolAfternoon.AskChoice,"先问老师一道题，再去操场"),
                    (GrowthSchoolAfternoon.MoveChoice,"先合练，晚上在家学习"),(GrowthSchoolAfternoon.FreeChoice,"不定安排，亲自去逛"));return true;
            }
            if(a==GrowthWeekTable.RainAck&&GrowthWeekTable.Raining(s)){p.response="study";GrowthSchoolAfternoon.Touch(p);b=new SummerStoryBeat{closeDialogue=true};return true;}
            if(a==GrowthSchoolAfternoon.StudyChoice||a==GrowthSchoolAfternoon.AskChoice||a==GrowthSchoolAfternoon.MoveChoice||a==GrowthSchoolAfternoon.FreeChoice){
                // The pending rewrite is encoded in the offered choice, not in the save. Cancelling cannot leave promises.
                string preview=a==GrowthSchoolAfternoon.StudyChoice?"原计划不挪。人在校门，图书馆路程约五分钟。":
                    a==GrowthSchoolAfternoon.AskChoice?"教室问一道题 15 分钟，教室到操场约 5 分钟；接力队 16:40 分组。图书馆计划还在纸上，不会替你学或赴约。":
                    a==GrowthSchoolAfternoon.MoveChoice?"没做的图书馆自习从下午移走，只写到晚上的家中书桌。去操场仍由自己决定。":"留下目前已完成的事，未完成安排存着。地图马上交还控制。";
                b=Say("确认安排",preview,("commit_"+a,"确认这个改法"),("growthWedShow","取消，回通知"));return true;
            }
            if(a.StartsWith("commit_",StringComparison.Ordinal) && p.started && string.IsNullOrEmpty(p.response)){
                if(a=="commit_"+GrowthSchoolAfternoon.StudyChoice)p.response="study";
                else if(a=="commit_"+GrowthSchoolAfternoon.AskChoice)p.response="ask";
                else if(a=="commit_"+GrowthSchoolAfternoon.MoveChoice){
                    p.response="move";
                    for(int i=p.plan.Count-1;i>=p.cursor;i--)if(p.plan[i]=="study"){p.eveningStudyMinutes+=45;p.plan.RemoveAt(i);
                        if(p.weekTable!=null)GrowthWeekTable.Slot(p.weekTable,3,GrowthWeekTable.Evening,true).rows.Add("carryStudy");}
                }else if(a=="commit_"+GrowthSchoolAfternoon.FreeChoice)p.response="free";
                else return false;
                if(bell&&p.privateInviteHeard&&GrowthMeetWeek.TrainingIsPrivate(p)&&(p.response=="ask"||p.response=="move"))p.privateInviteAgreed=true;
                GrowthSchoolAfternoon.Touch(p);
                b=new SummerStoryBeat{closeDialogue=true};return true;
            }
            if(a==GrowthSchoolAfternoon.StartPreview && !p.started){
                b=Say("开始放学后","这次从周三 16:00 开始。上课和放学自动略过，进校门确认临时通知；还没完成的事不会先结算。",
                    (GrowthSchoolAfternoon.Start,"确认开始周三放学后"),(GrowthSchoolAfternoon.Show,"回手账"));return true;
            }
            if(a==GrowthSchoolAfternoon.Start && !p.started){
                p.started=true;p.minute=GrowthSchoolAfternoon.BellMinute;p.lastPlace="campus";GrowthSchoolAfternoon.Touch(p);
                b=new SummerStoryBeat{destination="school"};return true;
            }
            if(a==GrowthSchoolAfternoon.Edit){
                b=Say("放学后安排","完成过的项不动。加了新安排也不会当场做。",
                    (GrowthSchoolAfternoon.Study,"加自习 · 45 分"),(GrowthSchoolAfternoon.Read,"加看书 · 35 分"),
                    (GrowthSchoolAfternoon.Rest,"加歇脚 · 20 分"),(GrowthSchoolAfternoon.Reorder,"调整余项／返回"),
                    (GrowthWeekRunner.InDraft(s)?(GrowthWeekRunner.Draft,"返回七天草稿"):default));return true;
            }
            if(a==GrowthSchoolAfternoon.Reorder){
                b=Say("调整余项","滚动调整只影响还没执行的项。",
                    (p.plan.Count>p.cursor?(GrowthSchoolAfternoon.RemoveLast,"删掉最后一项："+GrowthSchoolAfternoon.Name(p.plan[p.plan.Count-1])):default),
                    (p.plan.Count-p.cursor>1?(GrowthSchoolAfternoon.Rotate,"剩余首项挪到最后"):default),(GrowthSchoolAfternoon.Show,"返回周三手账"));return true;
            }
            if(a==GrowthSchoolAfternoon.Study||a==GrowthSchoolAfternoon.Read||a==GrowthSchoolAfternoon.Rest||a==GrowthSchoolAfternoon.RemoveLast||a==GrowthSchoolAfternoon.Rotate){
                var list=new List<string>(p.plan);
                if(a==GrowthSchoolAfternoon.RemoveLast&&list.Count>p.cursor)list.RemoveAt(list.Count-1);
                if(a==GrowthSchoolAfternoon.Rotate&&list.Count-p.cursor>1){string old=list[p.cursor];list.RemoveAt(p.cursor);list.Add(old);}
                if(a==GrowthSchoolAfternoon.Study)list.Add("study");
                if(a==GrowthSchoolAfternoon.Read)list.Add("read");
                if(a==GrowthSchoolAfternoon.Rest)list.Add("rest");
                // Check the entire unfinished segment when adding/reordering; deleting always helps.
                if(a==GrowthSchoolAfternoon.RemoveLast||GrowthSchoolAfternoon.Predict(p,list.GetRange(p.cursor,list.Count-p.cursor),s.playerState.energy,s.playerState.maxEnergy,out var _,out var _)){
                    p.plan=list;GrowthSchoolAfternoon.Touch(p);
                }else{
                    GrowthSchoolAfternoon.Predict(p,list.GetRange(p.cursor,list.Count-p.cursor),s.playerState.energy,s.playerState.maxEnergy,out var issue,out _);
                    b=Say("排不下",issue,(GrowthSchoolAfternoon.Edit,"返回修改"),(GrowthSchoolAfternoon.Show,"回手账"));return true;
                }
            }
            string actualHere=desk?"home":library?"library":"campus";
            if((a==GrowthSchoolAfternoon.Step||a==GrowthSchoolAfternoon.All) && p.started){
                var lines=new List<string>();
                do {
                    if(!GrowthSchoolAfternoon.CanRun(s,actualHere,out string issue)){lines.Add(issue);break;}
                    if(GrowthSchoolAfternoon.NextPlace(p,actualHere)=="library" && !library){
                        if(!Application.CanStreamedLevelBeLoaded(CampusSchoolWalk.Library)){lines.Add("图书馆暂时进不去，保留这一项。");break;}
                        GrowthSchoolAfternoon.QueueLibrary(p,actualHere,a==GrowthSchoolAfternoon.All);
                        b=new SummerStoryBeat{destination=GrowthSchoolAfternoon.AutoLibrary};return true;
                    }
                    if(!GrowthSchoolAfternoon.RunOne(s,out string line,actualHere)){lines.Add(line);break;}
                    lines.Add(line);
                } while(a==GrowthSchoolAfternoon.All && p.cursor<p.plan.Count);
                b=Say("实际完成",string.Join("\n",lines),(GrowthSchoolAfternoon.Show,"继续看手账"),("later","回地图"));return true;
            }
            if(a==GrowthSchoolAfternoon.FinishPreview && p.started){b=FinishWednesday();return true;}
            if(a==GrowthSchoolAfternoon.Finish && p.started){
                p.closed=true;GrowthSchoolAfternoon.Touch(p);
                b=Say("周三手账","已做活动留在本页。没到场的合练、正式报名、比赛、卡牌和赛果都不会补记。");return true;
            }
            var left=p.plan.GetRange(p.cursor,p.plan.Count-p.cursor);
            GrowthSchoolAfternoon.Predict(p,left,s.playerState.energy,s.playerState.maxEnergy,out var problem,out var rows,actualHere);
            string summary="运动会周 · 周三放学后\n"+(p.started?GrowthSchoolAfternoon.Label(s)+"，已完成 "+p.cursor+" 项。":"首周没有上周安排可复制。")+
                (rows.Length==0?"\n没有可预览的余项。":"\n"+rows)+(problem==null?"":"\n"+problem)+
                (p.eveningStudyMinutes>0?"\n晚上：在家补学习已改排 "+p.eveningStudyMinutes+" 分钟，进七天手账查看实际完成。":"")+
                (p.lastNotice==null?"":"\n最近完成："+p.lastNotice);
            if(!p.started)b=Say("运动会周手账",summary,(GrowthSchoolAfternoon.Edit,"修改周三安排"),
                (GrowthWeekTable.MondayPreview,"完整一周 · 从周一开始"),(GrowthMeetWeek.PreviewStart,"从周二放学开始这周"),(GrowthSchoolAfternoon.StartPreview,"仅试玩周三放学后"),("later","暂时合上"));
            else b=Say("周三手账",summary,(left.Count>0?(GrowthSchoolAfternoon.Step,"照表做下一项"):default),
                (left.Count>1&&p.weekTable==null?(GrowthSchoolAfternoon.All,"执行余项，遇变化暂停"):default),(GrowthSchoolAfternoon.Edit,"修改余下安排"),
                (GrowthSchoolAfternoon.FinishPreview,"预览结束今天"),(p.weekTable!=null?(GrowthWeekTable.Open,"查看七天日程"):default),("later","合上，亲自去逛"));
            return true;
        }

        static SummerStoryBeat FinishWednesday()=>Say("结束周三放学后","已做的事照常保留。没到过场地不会算参加，没执行的日程也不发收益。",
            (GrowthSchoolAfternoon.Finish,"确认结束这段"),("later","再留一会儿"));
    }
}
