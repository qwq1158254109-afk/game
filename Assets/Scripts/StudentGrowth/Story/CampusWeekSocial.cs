using System;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>约定限定时间地点；礼貌拒绝、失约及其修复分别留在存档。</summary>
    public static partial class CampusWeekSocial
    {
        public const string PeerId = "npc_week_ahe", SeatId="week_v2_ahe_desk";
        const string P = "campus_week_peer_";
        public const string Met=P+"met", Accompanied=P+"accompanied", Tuesday=P+"tuesday",
            Thursday=P+"thursday", Declined=P+"declined", Kept=P+"kept", Missed=P+"missed",
            Repaired=P+"repaired", WednesdayHit=P+"paper_hit", WednesdayMiss=P+"paper_miss",
            WednesdaySeen=P+"wed_seen", ThursdaySeen=P+"thu_seen";
        public enum InviteChoice { Today, ThursdayInstead, Decline }
        static bool Active(GameSessionState s) => CampusWeekV2.IsActive(s) && s.HasStoryFlag("campus_week_v2_prologue_complete") && !CampusWeekV2.IsComplete(s);
        static bool At(GameSessionState s,int day,TimePeriod period) =>
            Active(s) && CampusWeekV2.Day(s)==day && CampusWeekV2.Moment(s)==period;
        public static bool Unrepaired(GameSessionState s) => s!=null && s.HasStoryFlag(Missed) && !s.HasStoryFlag(Repaired);
        /// <summary>有界的周内事件既是回忆，也是本 NPC 关系的唯一数据源；无须给旧存档目录增加陌生键。</summary>
        public static int Relationship(GameSessionState s)
        {
            if (s==null || !s.HasStoryFlag(Met)) return 0;
            return 1+(s.HasStoryFlag(Kept)?2:0)-(s.HasStoryFlag(Missed)?1:0)+(s.HasStoryFlag(Repaired)?1:0);
        }
        static bool Answered(GameSessionState s) => s.HasStoryFlag(Tuesday)||s.HasStoryFlag(Thursday)||s.HasStoryFlag(Declined);
        static bool Promised(GameSessionState s,int day) =>
            (day==2 && s.HasStoryFlag(Tuesday)) || (day==4 && s.HasStoryFlag(Thursday));
        public static bool DueNow(GameSessionState s) =>
            Active(s) && CampusWeekV2.Moment(s)==TimePeriod.Afternoon && Promised(s,CampusWeekV2.Day(s))
            && s.timeActionState.currentActionPoints>0 && !s.HasStoryFlag(Declined)
            && !s.HasStoryFlag(Kept) && !s.HasStoryFlag(Missed);
        public static string ConflictWarning(GameSessionState s) => DueNow(s)
            ? "阿禾正在教室左前排课桌等你一起画树。现在把放学时段用在别处，就会错过约定。" : "";
        public static void OnLeavingBlock(GameSessionState s,int day,TimePeriod moment)
        {
            if (!Active(s) || moment!=TimePeriod.Afternoon || !Promised(s,day) ||
                s.HasStoryFlag(Kept) || s.HasStoryFlag(Missed)) return;
            s.SetStoryFlag(Missed);
        }
        public static bool Meet(GameSessionState s,bool accompany)
        {
            if(!At(s,1,TimePeriod.Morning) || s.HasStoryFlag(Met)) return false;
            s.SetStoryFlag(Met);
            if(accompany && !s.HasStoryFlag(CampusWeekIdentity.SchoolStart)) s.SetStoryFlag(Accompanied);
            return true;
        }
        public static bool AnswerInvite(GameSessionState s,InviteChoice choice)
        {
            if(!At(s,2,TimePeriod.Morning)||!s.HasStoryFlag(Met)||Answered(s)) return false;
            switch(choice)
            {
                case InviteChoice.Today: s.SetStoryFlag(Tuesday); return true;
                case InviteChoice.ThursdayInstead: s.SetStoryFlag(Thursday); return true;
                case InviteChoice.Decline: s.SetStoryFlag(Declined); return true;
                default: return false;
            }
        }
        // 同一局即使从进教室前读档，窗口也不重抽；不动全局随机数状态。
        public static int PaperRoll(string runId)
        {
            uint h=2166136261;
            foreach(char c in (runId ?? "") + ":wed-window-v2") h=unchecked((h^c)*16777619u);
            return (int)(h%100);
        }
        public static bool WednesdayPaper(GameSessionState s)
        {
            if(!At(s,3,TimePeriod.Morning) || s.HasStoryFlag(CampusWeekIdentity.SchoolStart)) return false;
            if(s.HasStoryFlag(WednesdayHit))return true;
            if(s.HasStoryFlag(WednesdayMiss))return false;
            bool eligible=s.HasStoryFlag(Met)&&!Unrepaired(s)&&
                (s.HasStoryFlag(Accompanied)||s.HasStoryFlag(CampusWeekIdentity.AskedMother));
            bool hit=eligible && PaperRoll(s.runId)<30;
            s.SetStoryFlag(hit?WednesdayHit:WednesdayMiss);
            return hit;
        }
        static int Counter(GameSessionState s,string series)
        {
            int i=0; while(i<30 && s.HasStoryFlag(P+series+(i+1)))i++; return i;
        }
        public static int DrawingProgress(GameSessionState s) => s==null ? 0 : Counter(s,"draw_pt_");
        public static int DrawingCount(GameSessionState s) => s==null ? 0 : Counter(s,"draw_use_");
        /// <summary>由已通过地点与时段验证的原子行动事务调用；这里不自行走钟。</summary>
        public static void ApplyDrawing(GameSessionState s)
        {
            if(!Active(s))return;
            int n=DrawingCount(s), current=DrawingProgress(s);
            bool tired=s.playerState.energy<25;
            int growth=n<2&&!tired?2:1;
            s.SetStoryFlag(P+"draw_use_"+(n+1));
            for(int j=1;j<=growth;j++)s.SetStoryFlag(P+"draw_pt_"+(current+j));
            s.playerState.AddStat(PlayerStatKey.Energy,-8);
            s.playerState.AddStat(PlayerStatKey.Pressure,-3+(tired?3:0));
            CampusWeekDeck.AcquireSketch(s);
        }
        public static bool TryKeep(GameSessionState s,out string receipt) =>
            TryKeep(s,CampusWeekV2.Day(s),CampusWeekSketch.Part.None,out receipt);

        internal static bool TryKeep(GameSessionState s,int expectedDay,CampusWeekSketch.Part blank,out string receipt)
        {
            receipt="现在没有待赴的画画约定。";
            if(!DueNow(s) || CampusWeekV2.Day(s)!=expectedDay)return false;
            string flag=CampusWeekSketch.Flag(blank);
            if(flag==null && blank!=CampusWeekSketch.Part.None)return false;
            return CampusWeekV2.TryUseBlock(s,expectedDay,TimePeriod.Afternoon,st=>{
                ApplyDrawing(st);
                st.SetStoryFlag(Kept);
                if(flag!=null)st.SetStoryFlag(flag);
                CampusWeekDeck.AcquireSharedSketch(st);
                if(CampusWeekDeck.Owned(st,CampusWeekDeck.IdPrefix+"sketch")==null ||
                    CampusWeekDeck.Owned(st,CampusWeekDeck.IdPrefix+"shared_sketch")==null)
                    throw new InvalidOperationException("画画的收藏卡暂时找不到。");
            },out receipt);
        }
        public static bool TryRepair(GameSessionState s,out string receipt)
        {
            receipt="现在没有需要谈清的约定。";
            if(!At(s,4,TimePeriod.Afternoon)||!Unrepaired(s))return false;
            return CampusWeekV2.TryUseBlock(s,4,TimePeriod.Afternoon,st=>{
                st.SetStoryFlag(Repaired);
                st.playerState.AddStat(PlayerStatKey.Energy,-4);
            },out receipt);
        }
        public static string JournalLine(GameSessionState s) => PeerMemory(s)+OtherMemories(s);
        internal static string PeerMemory(GameSessionState s)
        {
            if(s==null||(!s.HasStoryFlag(Met)&&!s.HasStoryFlag(Kept)))return "新同桌：还没互相认识。";
            string line;
            if(s.HasStoryFlag(Repaired))line="重新说上话：那天没赴约，但周四说清了。阿禾答应下周再带画纸来。";
            else if(Unrepaired(s))line="有点疏远：没赶上约定。阿禾还想弄清那天的事。";
            else if(s.HasStoryFlag(Kept))line=CampusWeekSketch.Memory(CampusWeekSketch.Result(s));
            else if(s.HasStoryFlag(Declined))line="初识：这次没有约画画，见面仍会打招呼。";
            else if(s.HasStoryFlag(Tuesday)||s.HasStoryFlag(Thursday))line="已约好："+(s.HasStoryFlag(Thursday)?"周四（已改约）":"周二")+"放学，教室左前排课桌。";
            else if(s.HasStoryFlag(CampusWeekIdentity.SchoolStart))line="初识：阿禾合上画本，给我腾了半张桌子。";
            else line=s.HasStoryFlag(Accompanied)?"初识：你陪阿禾把练习本送到了讲桌旁。":"初识：你给阿禾指过讲桌的位置。";
            return line;
        }
        internal static string OtherMemories(GameSessionState s)
        {
            if(s==null||!s.HasStoryFlag(Met))return "";
            string line="";
            if(s.HasStoryFlag(WednesdayHit))line+=" 阿禾记得你把问题写清楚的那张纸条。";
            if(s.HasStoryFlag("campus_week_bookmark_gifted"))line+=" 阿禾把你送的书签夹在了画本里。";
            return line+ReadingMemory(s);
        }
    }
}
