using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    [Serializable] public sealed class AutumnAssignment
    {
        public int day, copy, maths, english;
        public bool explained, hasEnglish;
        internal int Left => 30-copy-maths+(hasEnglish?10-english:0);
    }

    // Belongs to this run. Previews, stale dialogue callbacks and restoring a save never award effort.
    [Serializable] public sealed class AutumnDailyRecord
    {
        public bool open, inBag=true;
        public int day=1, minute=410, revision, sketches, bookmark, practiceMinutes, kicks, steady, lastDistance;
        public int studySpent, completedLunchBreak, lastBallResult;
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling=Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<AutumnAssignment> books=new List<AutumnAssignment>();
    }

    internal static class AutumnDayLife
    {
        internal const string Enter="dailyOpen", ClassDesk="daily_classdesk", Gate="daily_gate", Wall="daily_wall",
            ClassroomDest="daily_classroom", FieldDest="daily_field", ReturnHome="daily_south_home";
        internal const int Recess=580, Lunch=730, Bell=960;
        internal static AutumnDailyRecord D(GameSessionState s)=>s?.summerChallenge?.dailyLife;
        internal static bool Active(GameSessionState s)=>GrowthRelay.InAutumn(s)&&D(s)?.open==true;
        internal static bool Offer(GameSessionState s)=>GrowthRelay.InAutumn(s)&&
            (GrowthMeetWeek.Data(s)?.started!=true||GrowthWeekTable.Data(s)?.archived==true);
        internal static void Touch(AutumnDailyRecord d){unchecked{d.revision++;}}
        internal static int Period(AutumnDailyRecord d)=>d.minute<Recess?0:d.minute<Lunch?1:d.minute<Bell?2:3;
        internal static string Clock(int m)=>GrowthSchoolAfternoon.Clock(m);
        internal static string Date(AutumnDailyRecord d)=>"六年级秋 · "+GrowthWeekTable.DayName(1+(d.day-1)%5)+" "+Clock(d.minute);
        internal static int Ceiling(AutumnDailyRecord d)=>Period(d)==1?590:Period(d)==2?770:1290;
        internal static bool Enough(AutumnDailyRecord d,int minutes)=>d.minute+minutes<=Ceiling(d);
        internal static AutumnAssignment Today(AutumnDailyRecord d){
            var q=d.books.Find(x=>x.day==d.day);
            if(q==null){q=new AutumnAssignment{day=d.day};d.books.Add(q);}
            return q;
        }
        internal static void TakeOver(AutumnDailyRecord d,int when){
            if(when<=d.minute || when!=Recess&&when!=Lunch&&when!=Bell)return;
            d.minute=when;var today=Today(d);if(when==Bell)today.hasEnglish=true;Touch(d);
        }
        internal static int Left(AutumnDailyRecord d){int n=0;foreach(var q in d.books)n+=q.Left;return n;}
        internal static AutumnAssignment Unfinished(AutumnDailyRecord d,int subject)=>
            d.books.Find(q=>subject==0?q.copy<10:subject==1?q.maths<20:q.hasEnglish&&q.english<10);
        internal static int NextWork(AutumnDailyRecord d,int subject){
            var q=Unfinished(d,subject);if(q==null)return 0;
            int left=subject==0?10-q.copy:subject==1?20-q.maths:10-q.english;
            return Mathf.Min(5,Mathf.Min(left,Ceiling(d)-d.minute));
        }
        internal static int Work(GameSessionState s,int subject){
            var d=D(s);int n=NextWork(d,subject);
            int effort=(d.studySpent+n)/10-d.studySpent/10;if(n<=0||s.playerState.energy<effort)return 0;
            var q=Unfinished(d,subject);if(subject==0)q.copy+=n;else if(subject==1)q.maths+=n;else q.english+=n;
            s.playerState.energy-=effort;d.studySpent+=n;d.minute+=n;Touch(d);return n;
        }
        internal static bool Sketch(AutumnDailyRecord d){
            if(d.sketches>=3||!Enough(d,3))return false;d.sketches++;d.minute+=3;Touch(d);return true;
        }
        internal static string Pages(AutumnDailyRecord d)=>new[]{"草稿本角上空着，拇指刚好能拨到。","第一张画着一个蹲下的小人。","蹲下，起跳。再拨一下，落地的那张还空着。","拇指从纸边放开：蹲下，起跳，落地。"}[Mathf.Clamp(d.sketches,0,3)];
        internal static string Panel(AutumnDailyRecord d)=>new[]{"封面里的纸片刚夹在扉页。","纸书签停在猫躲进雨棚的那一格。","书签夹在小猫踩出一串湿脚印的那页。","最后一格里，猫睡在晒暖的窗台上。"}[Mathf.Clamp(d.bookmark,0,3)];
        internal static bool Read(AutumnDailyRecord d,bool atHome,bool reread){
            if(!atHome&&!d.inBag||!Enough(d,5)||reread&&d.bookmark==0||!reread&&d.bookmark>=3)return false;
            d.minute+=5;if(!reread)d.bookmark++;Touch(d);return true;
        }
        internal static int PracticeCost(AutumnDailyRecord d,int n)=>(d.practiceMinutes+n)/5-d.practiceMinutes/5;
        internal static bool Practice(GameSessionState s,int n,bool hand,int distance=0){
            var d=D(s);int cost=PracticeCost(d,n);
            if(!Active(s)||Period(d)!=3||n<=0||d.minute+n>1110||s.playerState.energy<cost)return false;
            s.playerState.energy-=cost;d.minute+=n;d.practiceMinutes+=n;
            if(hand){d.kicks++;d.lastDistance=distance;}Touch(d);return true;
        }
        internal static int Judge(float t,float window)=>t<1-window?-1:t>1+window?1:0;
        internal static void Sleep(GameSessionState s){
            var d=D(s);int slept=1440+410-d.minute;d.day++;d.minute=410;
            s.playerState.energy=Mathf.Clamp(s.playerState.energy+Mathf.Clamp(slept/22,0,32),0,s.playerState.maxEnergy);
            d.books.RemoveAll(q=>q.Left==0);Touch(d);
        }
    }
}
