using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        bool TryOpenLibraryFoldout(MapInteractionTarget target)
        {
            bool shelf=target.interactionId==CampusWeekLibraryFoldout.ShelfId;
            if(!shelf && target.interactionId!=CampusWeekLibraryFoldout.TableId)return false;
            var s=ResolveSessionState();
            if(!CampusWeekV2.IsActive(s)||target.gameObject.scene.name!="LibraryMapScene")return false;
            var map=Array.Find(FindObjectsByType<FullscreenMapSceneController>(FindObjectsSortMode.None),
                m=>m.gameObject.scene==target.gameObject.scene && ReferenceEquals(m.sessionState,s));
            if(map==null || !s.HasStoryFlag(CampusWeekV2.Prologue))return false;
            int day=CampusWeekV2.Day(s);
            var phase=CampusWeekV2.Moment(s);
            var run=GameApplicationRuntime.CurrentRuntimeSessionId;
            bool StillHere()=>this!=null && target!=null && map!=null && map.gameObject.scene==target.gameObject.scene
                && ReferenceEquals(s,map.sessionState) && run==GameApplicationRuntime.CurrentRuntimeSessionId
                && ReferenceEquals(s,ResolveSessionState()) && day==CampusWeekV2.Day(s) && phase==CampusWeekV2.Moment(s) && !s.BattleFlow.BlocksSave;
            void Page(string title,string body,params (string label,Action next)[] actions)
            {
                var options=new List<EventChoiceData>();
                foreach(var action in actions)options.Add(new EventChoiceData{choiceText=action.label});
                var view=MapEventChoiceView.Ensure();
                view.Open(title,body,options,pick=>{
                    int n=options.IndexOf(pick);if(n>=0&&StillHere())actions[n].next?.Invoke();
                },()=>{},"图书馆");
                CampusWeekMapProps.Illustrate(view,s,true);
            }
            void Read(CampusWeekLibraryFoldout.Reading reading, bool leaveAppointment=false)
            {
                if(!leaveAppointment && CampusWeekSocial.DueNow(s))
                {
                    Page("这个下午，留给谁？", CampusWeekMapProps.AppointmentNotice(s),
                        ("先去找阿禾",()=>{}),("今天读折页",()=>Read(reading,true)));
                    return;
                }
                if(!CampusWeekLibraryFoldout.TryRead(s,day,reading,out string receipt,leaveAppointment)){GameToastView.Show(receipt);return;}
                map.timeActionController?.NotifyCampusChange(day,phase);
                map.RefreshHud();
                GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
                Page("我在地图上留了一笔",receipt,("合上折页",()=>{}));
            }
            void OpenMap()
            {
                CampusWeekLibraryFoldout.Open(s);
                string text="从校门到池塘，图上有两条格子路；转角晾衣绳的影子一直落进水里。你想把什么留在这张图上？";
                if(CampusWeekLibraryFoldout.CanRead(s,day))
                {
                    text+="\n细读占用"+CampusWeekV2.Weekday(s)+"放学，两种读法本周选一。只翻看不耗时。";
                    Page("摊开的小街",text,("数一数两条路（数学练习 · 精力 −8）",()=>Read(CampusWeekLibraryFoldout.Reading.Measure)),
                        (CampusWeekLibraryFoldout.SketchLabel,()=>Read(CampusWeekLibraryFoldout.Reading.Sketch)),("先夹在这页（不耗行动）",()=>{}));
                }
                else Page("摊开的小街",text+"\n周一至周四放学可以细读。",("合上折页",()=>{}));
            }
            string note=CampusWeekLibraryFoldout.Note(s);
            if(!string.IsNullOrEmpty(note))Page("小街折页 · 页边",note,("合上折页",()=>{}));
            else if(!CampusWeekLibraryFoldout.Browsing(s))GameToastView.Show("首周已经结束。");
            else if(shelf&&!s.HasStoryFlag(CampusWeekLibraryFoldout.Opened))Page("流动书架","一张街景从书页里伸出来。纸折了三折，角上有铅笔写的小字：「欢迎下一位读者添一笔。」",
                    ("展开《小街折页》（不耗行动）",OpenMap),("轻轻放回去",()=>{}));
            else OpenMap(); // the desk already has the reading copy open: do not send the player back to the shelf
            return true;
        }
    }
}
