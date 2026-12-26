using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // One player-started executor for the live representative week. The rows and their
    // exact cursors stay in GrowthWeekPlan; the coroutine is never resurrected by a save.
    internal static class GrowthWeekRunner
    {
        internal const string Draft="growthWeekDraft", Preview="growthWeekAutoPreview", Begin="growthWeekAutoBegin",
            Cancel="growthWeekAutoCancel", Resume="growthWeekAutoResume", StopUse="growthWeekAutoStop";
        internal static bool InDraft(GameSessionState s)=>GrowthRelay.InAutumn(s) &&
            GrowthMeetWeek.Data(s)?.started==false && GrowthWeekTable.Data(s)?.draft==true;

        internal static void Start(GameSessionState s)
        {
            var t=GrowthWeekTable.Data(s);
            if(t==null||!GrowthWeekTable.TableDay(s)||t.archived||t.autoRunning)return;
            t.autoRunning=true;t.autoStop=null;t.autoBegan=true;
            GrowthSchoolAfternoon.Touch(GrowthMeetWeek.Data(s));
            SceneTransitionManager.Instance.StartCoroutine(Loop(s,t,GameApplicationRuntime.CurrentRuntimeSessionId));
        }

        internal static void Interrupt(GameSessionState s,string reason)
        {
            var t=GrowthWeekTable.Data(s);
            if(t?.autoRunning!=true)return;
            t.autoRunning=false;t.autoStop=reason;
            GrowthSchoolAfternoon.Touch(GrowthMeetWeek.Data(s));
        }

        internal static string HoldPoint(GameSessionState s)
        {
            var p=GrowthMeetWeek.Data(s);var t=GrowthWeekTable.Data(s);
            if(p==null||t==null||GrowthWeekTable.Regular(s)) return null;
            if(p.weekDay==GrowthMeetWeek.Wednesday&&!p.closed)
            {
                if(string.IsNullOrEmpty(p.response))
                    return GrowthWeekTable.Raining(s)?"周三下雨。到校门读通知，再自己决定怎样改表。":
                        p.metRunner?"周三有同学等你回话。亲自看校门告示，请不要让日程代答。":
                            "周三有公开合练。校门有通知，先由你决定自习、合练或探索。";
                if(p.response=="free")return "周三交给你探索；在手账明确结束这段后，才继续到下一时段。";
                if((p.response=="ask"||p.response=="move")&&!p.trained&&!p.observed&&p.minute<GrowthSchoolAfternoon.TrainingEnd)
                    return "还有合练时窗。可亲自到操场，或明确结束这段；日程不会代你去。";
            }
            if(p.weekDay==GrowthMeetWeek.Thursday&&GrowthMeetWeek.OpenRegistration(p)&&string.IsNullOrEmpty(p.weekRegistration))
                return "周四 12:00 收报名。去校门公告亲自决定，手账不代填名字。";
            if(p.weekDay==GrowthMeetWeek.Friday&&!p.raceConcluded)
                return "周五运动会。现在交回地图；亲自比赛、记录、去看台，或在手账明确略过。";
            return null;
        }

        static string Here(FullscreenMapSceneController map)
        {
            string n=map.gameObject.scene.name;
            return n==CampusSchoolWalk.Library?"library":n==CampusSchoolWalk.Field?"field":
                n=="HomeStudyRoomScene"?"study":n.StartsWith("Home",StringComparison.Ordinal)?"home":
                CampusSchoolWalk.IsSchoolRoom(n)?"campus":"street";
        }

        internal static GrowthWeekSlot FindNext(GrowthWeekPlan t,int day,int minute)
        {
            for(int band=0;band<=2;band++)
            {
                if(!GrowthWeekTable.ValidSlot(day,band)||minute>=GrowthWeekTable.EndsAt(day,band))continue;
                var x=GrowthWeekTable.Slot(t,day,band);
                if(x!=null&&x.rows!=null&&x.cursor<x.rows.Count)return x;
            }
            return null;
        }

        static IEnumerator Loop(GameSessionState s,GrowthWeekPlan t,string sessionId)
        {
            bool Current()=>ReferenceEquals(s,GameBootstrapper.SharedSession)&&
                ReferenceEquals(t,GrowthWeekTable.Data(s))&&GameApplicationRuntime.CurrentRuntimeSessionId==sessionId&&
                GrowthWeekTable.TableDay(s)&&t.autoRunning;
            void Pause(string message,FullscreenMapSceneController map=null)
            {
                if(!Current())return;
                Interrupt(s,message);
                if(map)map.RefreshHud();
                GameToastView.Show(message);
                SummerRoute.Checkpoint(s);
            }
            // Leave the pressed dialogue without treating its consumed key frame as an interrupt.
            yield return null;
            while(Current())
            {
                while(Current() && SceneTransitionManager.HasActiveTransition) yield return null;
                if(!Current())yield break;
                var app=GameApplicationRuntime.Instance;
                if(app.SaveService.CommitUncertain){Pause("存档暂未确认，日程留在原处。");yield break;}
                while(Current()&&(app.SaveService.IsBusy||app.Backend.IsBusy))yield return null;
                if(!Current())yield break;
                if(PauseMenuRuntime.BlocksGameplayNavigation||GameplayInputGate.IsHeldByOthers(null)||s.BattleFlow.BlocksSave)
                {
                    Pause("已暂停照表执行；稍后从七天手账继续。");yield break;
                }
                var map=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
                if(!map||!map.player||map.gameObject.scene!=SceneManager.GetActiveScene())
                {Pause("地图没准备好，安排未变。");yield break;}
                if(map.playerController && map.playerController.IsMoving)
                {Pause("你已接管走路；用七天手账继续安排。",map);yield break;}
                var p=GrowthMeetWeek.Data(s);
                var stop=HoldPoint(s);
                if(stop!=null){Pause(stop,map);yield break;}

                if(!GrowthWeekTable.Regular(s)&&p.weekDay==GrowthMeetWeek.Wednesday&&!p.closed)
                {
                    // The player has already responded in the real Wednesday interaction.
                    // Its old plan remains the only source of Wednesday afternoon rows/results.
                    if(p.cursor>=p.plan.Count)
                    {
                        p.closed=true;GrowthSchoolAfternoon.Touch(p);
                    }
                    else
                    {
                        string from=Here(map);
                        if(from=="study")from="home";
                        if(!GrowthSchoolAfternoon.CanRun(s,from,out string why))
                        {Pause(why+" 改完周三的安排后可继续。",map);yield break;}
                        int done=p.cursor;
                        if(GrowthSchoolAfternoon.NextPlace(p,from)=="library"&&from!="library")
                        {
                            GrowthSchoolAfternoon.QueueLibrary(p,from,false);
                            SceneTransitionManager.Instance.VisitSummer(s,GrowthSchoolAfternoon.AutoLibrary,true);
                            if(!SceneTransitionManager.HasActiveTransition)
                            {p.pendingLibraryCursor=-1;Pause("图书馆暂时到不了，周三的自习没结算。",map);yield break;}
                            while(Current()&&SceneTransitionManager.HasActiveTransition)yield return null;
                            if(!Current())yield break;
                            if(p.cursor==done){p.pendingLibraryCursor=-1;Pause("还没到图书馆，周三的自习没结算。");yield break;}
                        }
                        else
                        {
                            if(!GrowthSchoolAfternoon.RunOne(s,out string note,from)){Pause(note,map);yield break;}
                            map.RefreshHud();GameToastView.ShowStoryArrival(note,map);SummerRoute.Checkpoint(s);
                        }
                        yield return new WaitForSecondsRealtime(.45f);
                        continue;
                    }
                }
                var x=FindNext(t,p.weekDay,p.minute);
                if(x==null)
                {
                    if(!GrowthWeekTable.Regular(s) && p.weekDay>=GrowthMeetWeek.Tuesday && p.weekDay<=GrowthMeetWeek.Friday)
                        GrowthMeetWeek.Advance(s);
                    else GrowthWeekTable.NextOrdinary(s);
                    if(t.archived){Pause("这一周结束了，已保存普通安排，不补报名、赴约或赛果。",map);yield break;}
                    string next=p.weekDay>=6?"home":"school";
                    SceneTransitionManager.Instance.VisitSummer(s,next,true);
                    if(!SceneTransitionManager.HasActiveTransition){Pause("暂时不能前往下一个时段，手账停在新时段开头。",map);yield break;}
                    yield return new WaitForSecondsRealtime(.24f);
                    continue;
                }
                string here=Here(map),activity=x.rows[x.cursor],to=GrowthWeekTable.Place(activity,here);
                if(p.weekDay==GrowthMeetWeek.Tuesday&&!GrowthWeekTable.Regular(s)&&activity=="field"&&!p.metRunner&&!t.autoTuesdayHint)
                {
                    t.autoTuesdayHint=true;
                    Pause("周二的跑道有人练口令。可亲自去看看，或回来继续做普通锻炼。",map);
                    yield break;
                }
                if(activity=="free")
                {
                    p.minute=Mathf.Max(p.minute,GrowthWeekTable.BeginAt(x.day,x.band));
                    x.cursor++;
                    Pause("轮到你自己逛，地图从当前位置继续；没有替你走路或触发任何事件。",map);
                    yield break;
                }
                int minute=Mathf.Max(p.minute,GrowthWeekTable.BeginAt(x.day,x.band));
                if(!GrowthWeekTable.Fits(s,x,new System.Collections.Generic.List<string>{activity},here,minute,out string text))
                {Pause(text+" 没有扣除精力；改完日程可继续。",map);yield break;}
                int cursor=x.cursor;
                if(here!=to)
                {
                    string dest=GrowthWeekTable.Destination(to);
                    if(!Application.CanStreamedLevelBeLoaded(GrowthWeekTable.Scene(dest)))
                    {Pause("当前地点暂时到不了，保留还没完成的安排。",map);yield break;}
                    int before=p.minute;
                    t.pendingDay=x.day;t.pendingBand=x.band;t.pendingCursor=cursor;t.pendingFrom=here;
                    p.minute=minute;
                    SceneTransitionManager.Instance.VisitSummer(s,dest,true);
                    if(!SceneTransitionManager.HasActiveTransition){t.pendingCursor=-1;p.minute=before;Pause("路线不可用，安排没有结算。",map);yield break;}
                    while(Current()&&SceneTransitionManager.HasActiveTransition)yield return null;
                    if(!Current())yield break;
                    if(x.cursor==cursor){t.pendingCursor=-1;p.minute=before;Pause("还没到计划位置，活动没有结算。");yield break;}
                }
                else
                {
                    p.minute=minute;
                    if(!GrowthWeekTable.Run(s,x,here,out text)){Pause(text,map);yield break;}
                    map.RefreshHud();GameToastView.ShowStoryArrival(text,map);SummerRoute.Checkpoint(s);
                }
                yield return new WaitForSecondsRealtime(.45f);
            }
        }
    }
}
