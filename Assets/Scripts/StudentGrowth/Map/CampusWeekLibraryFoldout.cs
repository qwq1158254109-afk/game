using UnityEngine;

namespace StudentGrowth
{
    /// <summary>The library's fold-out street map. Finding and browsing cost nothing;
    /// completing one interpretation spends exactly one afternoon in the existing calendar.</summary>
    public static class CampusWeekLibraryFoldout
    {
        public const string ShelfId = "week_library_foldout_shelf", TableId = "week_library_foldout_table";
        const string Prefix = "campus_week_v2_foldout_";
        public const string Opened = Prefix+"opened", Measured = Prefix+"measured", Sketched = Prefix+"sketched";
        public enum Reading { Measure, Sketch }
        static bool Active(GameSessionState s) => CampusWeekV2.IsActive(s) && s.HasStoryFlag(CampusWeekV2.Prologue);
        static bool Finished(GameSessionState s) => s.HasStoryFlag(Measured) || s.HasStoryFlag(Sketched);
        public static bool Browsing(GameSessionState s) => Active(s) && !s.BattleFlow.BlocksSave && !CampusWeekV2.IsComplete(s);
        public static bool CanRead(GameSessionState s,int day) => Browsing(s) && day==CampusWeekV2.Day(s) && day<=4
            && CampusWeekV2.Moment(s)==TimePeriod.Afternoon && CampusWeekV2.IsFreeBlock(s) && !Finished(s);
        public static string SketchLabel => "描下转角的街景（绘画练习 · 精力 −8）";
        public static void Open(GameSessionState s) { if(Browsing(s))s.SetStoryFlag(Opened); }

        public static bool TryRead(GameSessionState s,int day, Reading reading, out string msg, bool leaveAppointment=false)
        {
            msg="折页还没打开，或今天的阅读时段已经过去。";
            if(!CanRead(s,day) || !s.HasStoryFlag(Opened) || (reading!=Reading.Measure && reading!=Reading.Sketch))return false;
            if(CampusWeekSocial.DueNow(s)!=leaveAppointment)
            { msg="约定有变化，先看看阿禾还在不在等你。";return false; }
            bool measure=reading==Reading.Measure, tired=s.playerState.energy<25;
            if(measure && CampusWeekDeck.Owned(s,CampusWeekDeck.MathId)==null) { msg="先去学校领到学习牌，再来试这张图。";return false; }
            int beforeGrowth=measure?s.playerState.math:CampusWeekSocial.DrawingProgress(s);
            int beforePressure=s.playerState.pressure, beforeEffort=s.playerState.energy;
            int beforePractice=CampusWeekDeck.PracticeCount(s);
            if(!CampusWeekV2.TryUseBlock(s,day,TimePeriod.Afternoon,v=>{
                if(measure)
                {
                    v.playerState.AddStat(PlayerStatKey.Energy,-8);
                    v.playerState.AddStat(PlayerStatKey.Math,tired?1:2);
                    CampusWeekDeck.PracticeMath(v);
                }
                else CampusWeekSocial.ApplyDrawing(v);
                v.SetStoryFlag(measure?Measured:Sketched);
                v.SetStoryFlag(Prefix+"day_"+day);
            },out msg))return false;
            int growth=(measure?s.playerState.math:CampusWeekSocial.DrawingProgress(s))-beforeGrowth;
            msg=measure?"沿着格线一点点数：贴墙那条要走七格，穿过小桥只要五格。你在岔口标了一个小箭头。"
                :"你先画下晾衣绳，再画它在水里的倒影。原来桥洞不是第二扇窗。你在桥边画了一道波纹。";
            msg+="\n"+(measure?"数学 +"+growth+"，《数学练习》熟练 +"+(CampusWeekDeck.PracticeCount(s)-beforePractice):"绘画练习 +"+growth+"，压力 "+Signed(s.playerState.pressure-beforePressure))
                +"，精力 "+Signed(s.playerState.energy-beforeEffort)+"。明天起，路过可以翻看后来的读者留言。";
            return true;
        }
        static string Signed(int n) => n>0?"+"+n:n.ToString();
        public static string Note(GameSessionState s)
        {
            if(!Active(s)||!Finished(s))return "";
            bool later=false;
            for(int i=1;i<CampusWeekV2.Day(s);i++)if(s.HasStoryFlag(Prefix+"day_"+i))later=true;
            if(!later)return s.HasStoryFlag(Measured)?"你画的小箭头还在岔口。":"你画的波纹还在桥边。";
            return s.HasStoryFlag(Measured)?"箭头旁边多了一行圆圆的小字：「我也数了，是少走两格，不是少拐两次。谢谢！」"
                :"有人顺着你的波纹添了两个圈：「今天站在桥上，我真的看见晾衣绳在水里动。」";
        }

        // Match the project's existing V2 seat installation: only attach to real scene props, before map target collection.
        public static void Install(GameSessionState s,GameObject map)
        {
            if(!Active(s)||map==null||map.scene.name!="LibraryMapScene")return;
            InstallOn("MobileBookshelf",ShelfId,"流动书架 · 小街折页",1.9f);
            InstallOn("ReadingTable_BottomLeft",TableId,"阅读桌 · 小街折页",1.9f);
            CampusWeekMapProps.InstallLibrary(map,s);
            void InstallOn(string name,string id,string label,float range)
            {
                var obj=GameObject.Find(name);
                if(obj==null||obj.scene!=map.scene||obj.GetComponent<SpriteRenderer>()==null||obj.GetComponent<MapInteractionTarget>()!=null)return;
                var t=obj.AddComponent<MapInteractionTarget>();
                t.interactionId=id;t.displayName=label;t.promptText="按 E："+label;t.consumeTimeOnInteraction=false;
                t.requireFacing=false;t.unlimitedUses=true;t.interactionRange=range;t.priority=2;
            }
        }
    }
}
