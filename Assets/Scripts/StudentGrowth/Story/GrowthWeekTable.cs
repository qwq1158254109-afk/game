using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    [Serializable] public sealed class GrowthWeekSlot
    {
        public int day, band, cursor;
        public List<string> rows=new List<string>();
    }
    [Serializable] public sealed class GrowthWeekPlan
    {
        public List<GrowthWeekSlot> slots=new List<GrowthWeekSlot>(), previous=new List<GrowthWeekSlot>();
        public int regularCycle, actualHomeStudy, actualLibraryStudy, actualReading, actualRest, actualExercise;
        public bool wednesdayRain, archived;
        public bool draft, autoBegan, autoTuesdayHint;
        public string autoStop;
        [NonSerialized] internal bool autoRunning;
        [NonSerialized] internal int pendingDay, pendingBand, pendingCursor=-1;
        [NonSerialized] internal string pendingFrom;
    }

    internal static class GrowthWeekTable
    {
        internal const int Monday=1, Sunday=7, Morning=0, Afternoon=1, Evening=2;
        internal const string Open="growthWeekTable", MondayStart="growthFullWeekMonday", MondayPreview="growthFullWeekMondayPreview",
            Copy="growthCopyPrevious", CopyNow="growthCopyPreviousNow", AdvancePreview="growthNextOrdinaryPreview",
            Advance="growthNextOrdinary", HomeDest="growth_ordinary_home", LibraryDest="growth_ordinary_library", FieldDest="growth_ordinary_field",
            Desk="growth_week_home_plan", Shelf="growth_week_library_plan", Field="growth_week_field_plan", RainAck="growthWeekRainAcknowledge";
        internal static GrowthWeekPlan Data(GameSessionState s)=>GrowthMeetWeek.Data(s)?.weekTable;
        internal static bool Regular(GameSessionState s)=>GrowthMeetWeek.Active(s)&&(Data(s)?.regularCycle??0)>0;
        internal static bool Raining(GameSessionState s)=>GrowthMeetWeek.Day(s)==GrowthMeetWeek.Wednesday&&Data(s)?.wednesdayRain==true;
        internal static bool TableDay(GameSessionState s)=>GrowthMeetWeek.Active(s)&&Data(s)!=null;
        internal static bool HasPrevious(GrowthWeekPlan t)=>t?.previous!=null && t.previous.Exists(x=>x!=null&&x.rows!=null&&x.rows.Exists(Copyable));
        internal static bool IsTarget(string id)=>id==Desk||id==Shelf||id==Field;
        internal static string DayName(int d)=>new[]{"","周一","周二","周三","周四","周五","周六","周日"}[Mathf.Clamp(d,1,7)];
        internal static string BandName(int b)=>b==Morning?"上午":b==Evening?"晚上":"下午";
        internal static int BeginAt(int day,int band)=>band==Morning?9*60:band==Evening?19*60:day>=6?13*60:16*60;
        internal static int EndsAt(int day,int band)=>band==Morning?12*60:band==Evening?21*60+30:day>=6?18*60:19*60;
        internal static bool ValidSlot(int d,int b)=>d>=1&&d<=7&&b>=0&&b<=2&&(b!=Morning||d>=6);
        internal static string Key(string prefix,int d,int b)=>prefix+(d*3+b);
        internal static bool Parse(string source,string prefix,out int d,out int b){
            d=b=0;if(!source.StartsWith(prefix,StringComparison.Ordinal)||!int.TryParse(source.Substring(prefix.Length),out int i))return false;
            d=i/3;b=i%3;return ValidSlot(d,b);
        }
        internal static GrowthWeekSlot Slot(GrowthWeekPlan t,int d,int b,bool make=false){
            var slot=t.slots.Find(x=>x!=null && x.day==d && x.band==b);
            if(slot==null && make){slot=new GrowthWeekSlot{day=d,band=b};t.slots.Add(slot);}
            return slot;
        }
        internal static bool WednesdayOriginal(GameSessionState s,int day,int band)=>!Regular(s)&&day==3&&band==Afternoon;
        internal static void Capture(GrowthWeekPlan t){
            var snap=new List<GrowthWeekSlot>();
            foreach(var x in t.slots)if(x!=null&&ValidSlot(x.day,x.band)&&x.rows.Count>0)
                snap.Add(new GrowthWeekSlot{day=x.day,band=x.band,rows=new List<string>(x.rows.FindAll(Copyable))});
            t.previous=snap;t.archived=true;
        }
        internal static bool CopyPrevious(GrowthWeekPlan t,int currentDay,int minute=0){
            if(!HasPrevious(t))return false;
            foreach(var x in t.previous){
                if(x.day<currentDay || (x.day==currentDay && minute>=EndsAt(x.day,x.band)) || !ValidSlot(x.day,x.band))continue;
                var y=Slot(t,x.day,x.band,true);
                if(y.cursor==0)y.rows=new List<string>(x.rows.FindAll(Copyable));
            }
            return true;
        }
        static bool Copyable(string id)=>id=="homeStudy"||id=="carryStudy"||id=="read"||id=="rest"||id=="field"||id=="library";

        internal static string ActualActivityLine(GameSessionState s)
        {
            var t=Data(s);var p=GrowthMeetWeek.Data(s);
            bool regular=Regular(s);
            // Wednesday afternoon keeps its real legacy cursor; only the first representative
            // week's headline joins it with the ordinary totals. Never add the history per week.
            int library=t.actualLibraryStudy+(regular?0:p.studyMinutes);
            int reading=t.actualReading+(regular?0:p.readingMinutes);
            int rest=t.actualRest+(regular?0:p.restMinutes);
            return (regular?"普通时段累计（不含代表周周三）：":"已实际做过：")+
                "书房练习 "+t.actualHomeStudy+" 分、图书馆自习 "+library+" 分、看书 "+reading+
                " 分、锻炼 "+t.actualExercise+" 分、歇脚 "+rest+" 分。";
        }
        internal static string Name(string id)=>id=="carryStudy"?"在家继续原自习":id=="homeStudy"?"家里订正":id=="read"?"在家看书":id=="rest"?"就地歇脚":id=="field"?"操场普通锻炼":id=="library"?"图书馆自习":"亲自出去看看";
        static int Minutes(string id)=>id=="carryStudy"?45:id=="homeStudy"?30:id=="read"?35:id=="rest"?20:id=="field"?30:45;
        static int Energy(string id)=>id=="carryStudy"?8:id=="homeStudy"?6:id=="read"?5:id=="rest"?-6:id=="field"?8:8;
        internal static string Place(string id,string from)=>id=="carryStudy"||id=="homeStudy"?"study":id=="read"?(from=="study"?"study":"home"):id=="field"?"field":id=="library"?"library":from;
        static bool AtHome(string place)=>place=="home"||place=="study";
        static int Walk(string from,string to)=>from==to||(AtHome(from)&&AtHome(to))?0:AtHome(from)||AtHome(to)?10:5;
        static int Limit(string id,int d,int b)=>Mathf.Min(EndsAt(d,b),id=="library"?18*60:id=="field"?19*60:24*60);
        internal static bool Fits(GameSessionState s,GrowthWeekSlot x,List<string> rows,string from,int minute,out string report){
            var t=Data(s);var player=s.playerState;int energy=player.energy;var lines=new List<string>();
            foreach(var id in rows){
                if(!Copyable(id)&&id!="free"){report="活动已经不存在。";return false;}
                if(id=="free"){lines.Add("交回地图控制，不自动走路、赴约或发卡。");continue;}
                if(id=="field" && x.day==3 && t.wednesdayRain){report="周三下雨，户外训练取消。";return false;}
                string to=Place(id,from);int start=minute+Walk(from,to), end=start+Minutes(id);
                if(end>Limit(id,x.day,x.band)){report=Name(id)+"排出时段或超出场地开放时间。";return false;}
                if(energy<Energy(id)){report="精力不够完成"+Name(id)+"。";return false;}
                energy=Mathf.Min(player.maxEnergy,energy-Energy(id));minute=end;from=to;
                lines.Add(GrowthSchoolAfternoon.Clock(start)+"–"+GrowthSchoolAfternoon.Clock(end)+" "+Name(id)+" · 精力剩 "+energy);
            }
            report=lines.Count>0?string.Join("\n",lines):"这一格还没排。";return true;
        }
        internal static bool Run(GameSessionState s,GrowthWeekSlot x,string from,out string text){
            var p=GrowthMeetWeek.Data(s);var t=Data(s);text="没有当前可执行的安排。";
            if(!TableDay(s)||p.weekDay!=x.day||p.minute<BeginAt(x.day,x.band)||p.minute>=EndsAt(x.day,x.band)||x.cursor>=x.rows.Count)return false;
            string id=x.rows[x.cursor];
            if(!Fits(s,x,new List<string>{id},from,p.minute,out text))return false;
            if(id=="free"){x.cursor++;GrowthSchoolAfternoon.Touch(p);return true;}
            p.minute+=Walk(from,Place(id,from))+Minutes(id);
            p.lastPlace=Place(id,from);s.playerState.energy=Mathf.Min(s.playerState.maxEnergy,s.playerState.energy-Energy(id));x.cursor++;
            if(id=="carryStudy"||id=="homeStudy")t.actualHomeStudy+=Minutes(id);
            else if(id=="library")t.actualLibraryStudy+=Minutes(id);
            else if(id=="read")t.actualReading+=Minutes(id);else if(id=="rest")t.actualRest+=Minutes(id);else if(id=="field")t.actualExercise+=Minutes(id);
            GrowthSchoolAfternoon.Touch(p);
            return true;
        }
        internal static string Destination(string place)=>AtHome(place)?HomeDest:place=="field"?FieldDest:LibraryDest;
        internal static string Scene(string destination)=>destination==HomeDest?"HomeStudyRoomScene":destination==FieldDest?CampusSchoolWalk.Field:CampusSchoolWalk.Library;
        internal static string Spawn(string destination)=>destination==HomeDest?"spawn_from_living":destination==FieldDest?SchoolFieldLayout.ArrivalId:CampusSchoolWalk.LibraryArrival;
        internal static void Land(FullscreenMapSceneController map,string dest){
            if(!map || !map.player || map.gameObject.scene.name!=Scene(dest) || !TableDay(map.sessionState))return;
            var s=map.sessionState;var t=Data(s);var x=Slot(t,t.pendingDay,t.pendingBand);
            if(x==null||x.cursor!=t.pendingCursor)return;
            string from=t.pendingFrom;t.pendingCursor=-1;
            foreach(var point in UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>()){
                if(point.gameObject.scene!=map.gameObject.scene||point.spawnPointId!=Spawn(dest)||((Vector2)(point.transform.position-map.player.position)).sqrMagnitude>=.25f)continue;
                if(Run(s,x,from,out string text))GameToastView.ShowStoryArrival(text,map);
                break;
            }
        }
        internal static bool LiveTarget(FullscreenMapSceneController map,MapInteractionTarget target)=>
            map && map.player && TableDay(map.sessionState)&&target.gameObject.scene==map.gameObject.scene&&target.TrySelectionDistance(map.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController map){
            if(!TableDay(map.sessionState))return;
            void Spot(string id,string label,Vector2 at){
                if(map.transform.Find(id))return;
                var target=new GameObject(id).AddComponent<MapInteractionTarget>();target.transform.SetParent(map.transform,false);target.transform.position=at;
                target.interactionId=id;target.displayName=label;target.promptText="按 E · "+label;
                target.requireFacing=target.consumeTimeOnInteraction=false;target.unlimitedUses=true;target.interactionRange=1.25f;target.priority=17;
            }
            if(map.gameObject.scene.name==CampusSchoolWalk.Library&&!GrowthSchoolAfternoon.Active(map.sessionState))Spot(Shelf,"阅读桌 · 周表",new Vector2(-7.45f,-2.90f));
            if(map.gameObject.scene.name==CampusSchoolWalk.Field&&GrowthMeetWeek.Day(map.sessionState)!=GrowthMeetWeek.Tuesday&&!GrowthSchoolAfternoon.Active(map.sessionState)&&!GrowthMeetWeek.LiveRace(map.sessionState))
                Spot(Field,"器材室旁 · 周表",SchoolFieldLayout.StorageDoor+Vector2.down*1.45f);
        }
        internal static void NextOrdinary(GameSessionState s){
            var p=GrowthMeetWeek.Data(s);var t=Data(s);
            if(p.weekDay<Sunday){p.weekDay++;p.minute=p.weekDay>=6?9*60:16*60;}
            else{
                if(t.regularCycle==0&&Slot(t,3,Afternoon)==null){var w=Slot(t,3,Afternoon,true);foreach(var item in p.plan)w.rows.Add(item=="study"?"library":item=="read"?"read":"rest");}
                Capture(t);return;
            }
            p.walkedSeconds=0;p.lastPlace=p.weekDay>=6?"home":"campus";
            s.playerState.energy=Mathf.Min(s.playerState.maxEnergy,s.playerState.energy+18);GrowthSchoolAfternoon.Touch(p);
        }
        internal static void Start(GameSessionState s){
            var p=GrowthMeetWeek.Data(s);
            var planned=p.weekTable?.draft==true?p.weekTable:null;
            GrowthMeetWeek.Begin(s);p.weekDay=Monday;p.weekTable=planned??new GrowthWeekPlan();
            p.weekTable.draft=false;
            // Separate deterministic forecast for this week, not the old summer picnic.
            uint seed=0;foreach(char ch in s.runId??"") unchecked{seed=seed*31+ch;}
            p.weekTable.wednesdayRain=seed%4==1;
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthWeekTable(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;
            if(!GrowthRelay.InAutumn(s))return false;
            var p=GrowthMeetWeek.Data(s);
            bool home=s.locationState?.currentLocationId=="location_home", school=s.locationState?.currentLocationId=="location_school";
            bool desk=home&&id==Desk, bed=home&&id==Rest;
            bool board=school&&id==GrowthMeetWeek.Board, shelf=school&&(id==GrowthWeekTable.Shelf||id==GrowthSchoolAfternoon.Library), field=school&&id==GrowthWeekTable.Field;
            if(p==null||!(desk||bed||board||shelf||field||school&&id==GrowthSchoolAfternoon.Bell))return false;
            if(!p.started && desk){
                if(a==GrowthWeekTable.MondayPreview){
                    b=Say("完整周表","周一从放学后开始；工作日课堂固定，周末有三段。还没做的事不会随跳日补发。"+
                        (GrowthRelay.KnownFacts(s.summerChallenge).Count>0?"\n此前操场手记会另外保留，不代填这次报名或成绩。":""),
                        (GrowthWeekRunner.Draft,"先安排七天草稿"),(GrowthWeekTable.MondayStart,"直接从周一开始"),(GrowthSchoolAfternoon.Show,"先回手账"));return true;
                }
                if(a==GrowthWeekTable.MondayStart){GrowthWeekTable.Start(s);b=new SummerStoryBeat{destination="school"};return true;}
                if(a==GrowthWeekRunner.Draft && p.weekTable?.draft!=true)
                {
                    if(p.weekTable==null)p.weekTable=new GrowthWeekPlan();
                    p.weekTable.draft=true;GrowthSchoolAfternoon.Touch(p);
                }
                if(a==GrowthWeekRunner.Preview&&GrowthWeekRunner.InDraft(s))
                {
                    int count=0;foreach(var slot in p.weekTable.slots)if(slot?.rows!=null)count+=slot.rows.Count;
                    b=Say("确认开始本周","七天草稿有 "+count+" 项普通或自由安排，周三另有 "+p.plan.Count+" 项。照表推进只做常规活动；遇邀约、资源冲突、自由探索或正式比赛会交回地图。没在日程中安排的事不会替我完成。",
                        (GrowthWeekRunner.Begin,"确认，开始照表执行"),(GrowthWeekRunner.Cancel,"取消，回七天草稿"));return true;
                }
                if(a==GrowthWeekRunner.Begin&&GrowthWeekRunner.InDraft(s))
                {
                    GrowthWeekTable.Start(s);b=new SummerStoryBeat{destination="school",startWeekAuto=true};return true;
                }
            }
            bool draft=desk&&GrowthWeekRunner.InDraft(s);
            if(!GrowthWeekTable.TableDay(s)&&!draft)return false;
            var t=GrowthWeekTable.Data(s);int day=draft?GrowthWeekTable.Monday:p.weekDay;
            bool normal=!draft&&(GrowthWeekTable.Regular(s)||day==1||day>=6);
            bool tablePage=a=="growthWeeklyMain"||a==GrowthWeekTable.Open||a==GrowthWeekRunner.Draft||a==GrowthWeekRunner.Cancel;
            if(a==GrowthWeekRunner.Resume&&!draft&&!t.archived)
            {
                string hold=GrowthWeekRunner.HoldPoint(s);
                b=hold==null?new SummerStoryBeat{startWeekAuto=true}:
                    Say("先由你决定",hold,(GrowthWeekTable.Open,"返回七天日程"),("later","回地图亲自做"));
                return true;
            }
            if(a==""&&draft)tablePage=true;
            if(a=="" && !draft && (desk||shelf&&id==GrowthWeekTable.Shelf||field||normal&&(board||bed))){
                if(bed&&t.archived)return false; // archived week returns to the original season calendar at the bed
                b=Say("运动会周手账",GrowthMeetWeek.Label(s),
                    (GrowthWeekTable.Open,"打开七天日程表"),(normal||day==6?(GrowthWeekTable.AdvancePreview,day==7?"预览这一周的结束":"预览下一天"):default),
                    (t.archived?("growthWeeklyNew","开下一张普通周表"):default),
                    (board&&p.raceConcluded&&!p.readRaceResult?(GrowthMeetWeek.ReadResult,"读散场后的赛果公告"):default),("later","先合上"));return true;
            }
            if(a=="later"||a=="quietExit")return false;
            if(a=="growthWeeklyNew"&&t.archived){
                b=Say("新的普通周","这周的日常表已归档。下一周不会重播运动会、合照或任何旧约。",
                    ("growthWeeklyNewConfirm","开一张新周表"),(GrowthWeekTable.Open,"先回旧表"));return true;
            }
            if(a=="growthWeeklyNewConfirm"&&t.archived){
                t.archived=false;t.regularCycle++;t.slots=new List<GrowthWeekSlot>();t.wednesdayRain=t.regularCycle%2==1;p.weekDay=1;p.minute=16*60;
                t.autoBegan=t.autoTuesdayHint=t.autoRunning=false;t.autoStop=null;
                p.lastPlace="campus";p.walkedSeconds=0;GrowthSchoolAfternoon.Touch(p);b=new SummerStoryBeat{destination="school"};return true;
            }
            if(a==GrowthWeekTable.AdvancePreview && normal){
                string remaining=string.Join("、",t.slots.FindAll(x=>x.day==day&&x.cursor<x.rows.Count).ConvertAll(x=>GrowthWeekTable.BandName(x.band)));
                b=Say("先看看会错过什么",day==7?"周日过完就保存一份普通安排副本，下一周才可复制。":
                    "未做安排"+(string.IsNullOrEmpty(remaining)?"没有。":"在"+remaining+"。跳过不会替我完成。"),
                    (GrowthWeekTable.Advance,"确认推进日程"),(GrowthWeekTable.Open,"先不推进"));return true;
            }
            if(a==GrowthWeekTable.Advance && normal){
                GrowthWeekTable.NextOrdinary(s);
                if(t.archived){GrowthSchoolAfternoon.Touch(p);b=Say("周末手账","这周普通安排已记为上周快照。拿到的经历和纪念物放在原来的页上。");}
                else b=new SummerStoryBeat{destination=p.weekDay>=6?"home":"school"};
                return true;
            }
            if(a==GrowthWeekTable.Copy){
                if(!GrowthWeekTable.HasPrevious(t))b=Say("沿用上周","这是第一周，没有上周安排可复制。",(GrowthWeekTable.Open,"返回手账"));
                else b=Say("沿用上周","只复制还未执行时段的普通安排；不会复制走过的时间、完成度、赴约或奖励。",
                    (GrowthWeekTable.CopyNow,"确认复制上周计划"),(GrowthWeekTable.Open,"取消"));return true;
            }
            if(a==GrowthWeekTable.CopyNow){if(GrowthWeekTable.CopyPrevious(t,day,p.minute))GrowthSchoolAfternoon.Touch(p);tablePage=true;}
            int selectedDay=0,band=-1;
            if(a.StartsWith("gTableDay",StringComparison.Ordinal)&&int.TryParse(a.Substring(9),out int d)&&d>=1&&d<=7){
                selectedDay=d;
                var slots=new List<(string,string)>();
                for(int n=0;n<=2;n++)if(GrowthWeekTable.ValidSlot(d,n))slots.Add((GrowthWeekTable.Key("gTableSlot",d,n),GrowthWeekTable.BandName(n)));
                slots.Add((GrowthWeekTable.Open,"返回七天"));b=Say(GrowthWeekTable.DayName(d),"工作日课堂固定；只能编辑生活时段。",slots.ToArray());return true;
            }
            // Slot-specific operation keys are the currently offered choice IDs; inspect owns no side effects.
            string op="";
            foreach(string option in new[]{"gTableSlot","gTableAdd","gTableMore","gTableRun","gTableWait","gTableWaitYes","gTableDrop","gTableRotate","gRowhomeStudy","gRowread","gRowrest","gRowfield","gRowlibrary","gRowfree"})
                if(GrowthWeekTable.Parse(a,option,out selectedDay,out band)){op=option;break;}
            if(op!=""){
                int dayKey=selectedDay,bandKey=band;
                string Key(string prefix)=>GrowthWeekTable.Key(prefix,dayKey,bandKey);
                string here=desk?"study":home?"home":shelf?"library":field?"field":"campus";
                if(GrowthWeekTable.WednesdayOriginal(s,dayKey,bandKey)){
                    b=Say("周三下午",draft?"这格连到剧情当天原手账。可以预排自习、读书和歇脚，合练报名要到当天自己决定。":
                        "这格沿用原手账的计划和游标，不复制一份。周三到校门告示或阅读桌编辑。",
                        (draft?(GrowthSchoolAfternoon.Edit,"编辑周三的常规安排"):default),("gTableDay"+dayKey,"回当天选择"));return true;
                }
                var slot=GrowthWeekTable.Slot(t,dayKey,bandKey,true);
                var rows=new List<string>(slot.rows);
                bool edit=(draft||dayKey>day||(dayKey==day&&p.minute<GrowthWeekTable.EndsAt(dayKey,bandKey)))&&!t.archived, same=!draft&&dayKey==day&&!t.archived;
                if((op=="gTableAdd"||op=="gTableMore")&&edit){
                    if(op=="gTableAdd")
                        b=Say("添加活动","先看家里的基本安排。移动和探索在下一栏。",
                            (Key("gRowhomeStudy"),"＋家里订正"),(Key("gRowread"),"＋在家看书"),(Key("gRowrest"),"＋就地歇脚"),
                            (Key("gTableMore"),"看外出安排"),(Key("gTableSlot"),"返回时段"));
                    else b=Say("外出安排","只排这段，可以保留地图的控制权。",
                        (Key("gRowfield"),"＋操场普通锻炼"),(Key("gRowlibrary"),"＋图书馆自习"),(Key("gRowfree"),"＋自己出去看看"),
                        (Key("gTableAdd"),"返回基本安排"),(Key("gTableSlot"),"返回时段"));
                    return true;
                }
                if(edit&&op.StartsWith("gRow",StringComparison.Ordinal))rows.Add(op.Substring(4));
                else if(edit&&op=="gTableDrop"&&rows.Count>slot.cursor)rows.RemoveAt(rows.Count-1);
                else if(edit&&op=="gTableRotate"&&rows.Count-slot.cursor>1){string row=rows[slot.cursor];rows.RemoveAt(slot.cursor);rows.Add(row);}
                if(edit&&(op.StartsWith("gRow",StringComparison.Ordinal)||op=="gTableDrop"||op=="gTableRotate")){
                    var remaining=rows.GetRange(slot.cursor,rows.Count-slot.cursor);
                    if(op=="gTableDrop"||GrowthWeekTable.Fits(s,slot,remaining,here,Mathf.Max(same?p.minute:0,GrowthWeekTable.BeginAt(dayKey,bandKey)),out _)){
                        slot.rows=rows;GrowthSchoolAfternoon.Touch(p);
                    }else{GrowthWeekTable.Fits(s,slot,remaining,here,Mathf.Max(same?p.minute:0,GrowthWeekTable.BeginAt(dayKey,bandKey)),out var reason);b=Say("暂时排不下",reason,(Key("gTableSlot"),"返回时段"));return true;}
                }
                if(same&&op=="gTableWait"){
                    int until=GrowthWeekTable.BeginAt(dayKey,bandKey);
                    string missed=p.privateInviteAgreed&&!p.trained&&bandKey==2?" 等到晚上会错过今天的合练。":"";
                    if(!GrowthWeekTable.Regular(s)&&day==GrowthMeetWeek.Thursday&&p.minute<GrowthMeetWeek.RegistrationEnds&&until>=GrowthMeetWeek.RegistrationEnds)
                        missed+=" 这会越过 12:00 报名截止。没报的岗位不会替我写。";
                    if(!GrowthWeekTable.Regular(s)&&day==GrowthMeetWeek.Friday&&!p.raceConcluded&&until>=GrowthMeetWeek.RaceEnds)
                        missed+=" 这会略过运动会；没有亲自到场的记录不补，散场后可查公告。";
                    b=Say("预览等到该时段","只推进钟点，未办安排不替我完成。"+missed,
                        (Key("gTableWaitYes"),"确认等到 "+GrowthSchoolAfternoon.Clock(GrowthWeekTable.BeginAt(dayKey,bandKey))),(Key("gTableSlot"),"现在不等"));return true;
                }
                if(same&&op=="gTableWaitYes"&&p.minute<GrowthWeekTable.BeginAt(dayKey,bandKey)){
                    p.minute=GrowthWeekTable.BeginAt(dayKey,bandKey);
                    if(day==3&&bandKey==2)p.closed=true;
                    if(day==GrowthMeetWeek.Friday&&p.minute>=GrowthMeetWeek.RaceEnds)GrowthMeetWeek.Conclude(p);
                    GrowthSchoolAfternoon.Touch(p);
                }
                if(same&&op=="gTableRun"&&slot.cursor<slot.rows.Count&&p.minute>=GrowthWeekTable.BeginAt(dayKey,bandKey)&&p.minute<GrowthWeekTable.EndsAt(dayKey,bandKey)){
                    var activity=slot.rows[slot.cursor];string to=GrowthWeekTable.Place(activity,here);
                    if(GrowthWeekTable.Fits(s,slot,new List<string>{activity},here,p.minute,out string text)&&to!=here&&activity!="free"){
                        string dest=GrowthWeekTable.Destination(to);
                        if(!Application.CanStreamedLevelBeLoaded(GrowthWeekTable.Scene(dest))){b=Say("暂时到不了","保留尚未执行的安排。",(Key("gTableSlot"),"回去看看"));return true;}
                        t.pendingDay=dayKey;t.pendingBand=bandKey;t.pendingCursor=slot.cursor;t.pendingFrom=here;
                        b=new SummerStoryBeat{destination=dest};return true;
                    }
                    if(GrowthWeekTable.Run(s,slot,here,out text)){
                        b=activity=="free"?new SummerStoryBeat{closeDialogue=true}:Say("实际做完",text,(Key("gTableSlot"),"继续这格"),("later","回到地图"));return true;
                    }
                    b=Say("还没结算",text,(Key("gTableSlot"),"返回时段"));return true;
                }
                GrowthWeekTable.Fits(s,slot,rows.GetRange(slot.cursor,rows.Count-slot.cursor),here,Mathf.Max(same?p.minute:0,GrowthWeekTable.BeginAt(dayKey,bandKey)),out var preview);
                b=Say(GrowthWeekTable.DayName(dayKey)+GrowthWeekTable.BandName(bandKey),"已完成 "+slot.cursor+" / "+rows.Count+"\n"+preview,
                    (edit?(Key("gTableAdd"),"添加一项"):default),(edit&&rows.Count>slot.cursor?(Key("gTableDrop"),"删最后一项"):default),
                    (edit&&rows.Count>slot.cursor+1?(Key("gTableRotate"),"剩余首项放到最后"):default),
                    (same&&p.minute<GrowthWeekTable.BeginAt(dayKey,bandKey)?(Key("gTableWait"),"预览等到这段"):default),
                    (same&&p.minute>=GrowthWeekTable.BeginAt(dayKey,bandKey)&&p.minute<GrowthWeekTable.EndsAt(dayKey,bandKey)&&slot.cursor<rows.Count?(Key("gTableRun"),"执行下一项"):default),
                    ("gTableDay"+dayKey,"返回当天"));return true;
            }
            if(a=="gWeeklyFirst"||a=="gWeeklyLast"){
                var days=new List<(string,string)>();
                for(int k=a=="gWeeklyFirst"?1:5;k<=(a=="gWeeklyFirst"?4:7);k++)days.Add(("gTableDay"+k,GrowthWeekTable.DayName(k)));
                days.Add((GrowthWeekTable.Open,"回七天手账"));
                b=Say("选一天","工作日校内课表固定；这里只排生活。",days.ToArray());return true;
            }
            if(tablePage){
                var menu=new List<(string,string)>{("gWeeklyFirst","周一至周四"),("gWeeklyLast","周五和周末"),
                    (GrowthWeekTable.Copy,GrowthWeekTable.HasPrevious(t)?"沿用上周普通安排":"暂无上周可复制"),
                    (draft?(GrowthWeekRunner.Preview,"预览并开始本周"):!t.archived?(GrowthWeekRunner.Resume,t.autoBegan?"继续照表执行":"照表连续执行"):default),
                    ("later","合上手账")};
                string what=draft?"还没开始本周。先排未来七天，改表不走钟、不扣精力。":GrowthMeetWeek.Label(s)+"。一格可排多项，改表不扣精力。"+
                    (t.autoBegan?"\n"+(t.autoStop??"已暂停，可以从真实游标继续。"):"")+
                    "\n"+GrowthWeekTable.ActualActivityLine(s);
                b=Say(draft?"七天草稿":"七天手账",what,menu.ToArray());return true;
            }
            return false;
        }
    }
}
