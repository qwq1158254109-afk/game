using System.Collections.Generic;

namespace StudentGrowth
{
    // The pencil note is optional. Opening the book never starts a timer or grants a reward.
    // Resolve the outcome from the actual Friday action, not the saved intention.
    public static class CampusWeekFridayPlan
    {
        public const string Id = "campus_week_v2_friday_note";
        public const string PeerId = "campus_week_v2_peer_note";
        private const string BoardFlag = Id + "_board", RestFlag = Id + "_rest";
        public enum Choice { None, Board, Rest }
        public static Choice Written(GameSessionState s) =>
            s?.HasStoryFlag(BoardFlag) == true ? Choice.Board :
            s?.HasStoryFlag(RestFlag) == true ? Choice.Rest : Choice.None;
        static bool Ready(GameSessionState s) => CampusWeekV2.IsActive(s) && s.HasStoryFlag(CampusWeekV2.Prologue);
        public static bool CanWrite(GameSessionState s) => Ready(s) && !CampusWeekV2.IsComplete(s)
            && CampusWeekV2.Day(s)==4 && !s.BattleFlow.BlocksSave;
        public static bool TryWrite(GameSessionState s, Choice c)
        {
            if (!CanWrite(s) || (c!=Choice.None && c!=Choice.Board && c!=Choice.Rest) || Written(s)==c) return false;
            s.ClearStoryFlag(BoardFlag); s.ClearStoryFlag(RestFlag);
            if (c!=Choice.None) s.SetStoryFlag(c==Choice.Board ? BoardFlag : RestFlag);
            return true;
        }
        static bool FridayEnded(GameSessionState s) => Ready(s) && s.HasStoryFlag(CampusWeekV2.QuizSettled)
            && (CampusWeekV2.IsRecapDue(s) || CampusWeekV2.IsComplete(s));
        static Choice Actual(GameSessionState s) {
            if (s.HasStoryFlag(CampusWeekLife.FridayRest)) return Choice.Rest;
            if (CampusEncounterRoute.Pilot(s))
                return s.HasStoryFlag(CampusWeekV2.UngradedQuiz) && s.HasStoryFlag(CampusEncounterRoute.Quiz+"settled")
                    && s.HasStoryFlag(CampusEncounterRoute.Quiz+"read_notes") && s.HasStoryFlag(CampusWeekDeck.AftermathDone)
                    ? Choice.Board : Choice.None;
            if (s.HasStoryFlag(CampusWeekDeck.AftermathDone)
                && (s.HasStoryFlag("campus_week_deck_aftermath_notes") || s.HasStoryFlag("campus_week_deck_aftermath_teach")
                    || s.HasStoryFlag("campus_week_deck_aftermath_correct"))) return Choice.Board;
            return Choice.None;
        }
        static string Name(Choice c) => c==Choice.Board ? "去黑板复盘" : "回家先歇一会儿";
        public static string Memory(GameSessionState s)
        {
            if (!FridayEnded(s) || Written(s)==Choice.None) return "";
            var plan=Written(s); var done=Actual(s);
            if(done==plan) return "周四写下要"+Name(plan)+"，周五照做了。";
            if(done!=Choice.None) return "周四本来想"+Name(plan)+(CampusEncounterRoute.Showcased(s)?"，展示后还是选了":"，交卷后还是选了")+Name(done)+"。";
            return "周四给自己留过一行："+Name(plan)+"。周五放学，那行字没照着做。";
        }
        public const string DiscoveriesId="campus_week_v2_discovery_page";
        // List only witnessed outcomes. Merely inspecting an object never reveals its other branch.
        static void AddDiscoveryPage(GameSessionState s,List<TaskBoardEntry> entries)
        {
            var page=new TaskBoardEntry {TaskId=DiscoveriesId, Category=TaskBoardCategory.Growth,Title="我记住的小事",
                OptionalNote=true, Status=TaskBoardStatus.Noted, SourceText="我的发现 · 校园第一周",
                Description="翻到这页，记下的是我亲手做过的小事。", ReasonText="不必集齐，没发生的事不占一行。"};
            void Add(string label,string result) => page.Requirements.Add(new TaskBoardRequirement { Label=label,Display=result,Met=true });
            if(s.HasStoryFlag(CampusWeekLibraryFoldout.Measured)) Add("图书馆的旧街图","数格量了两条路");
            else if(s.HasStoryFlag(CampusWeekLibraryFoldout.Sketched)) Add("图书馆的旧街图","画下了街口的转角");
            if(s.HasStoryFlag(CampusWeekBookShelf.Paired)) Add("教室里的书架","给书封配上册次");
            else if(s.HasStoryFlag(CampusWeekBookShelf.Explained)) Add("教室里的书架","留了分册说明");
            if(s.HasStoryFlag(CampusWeekPocketNote.ReadBeforeClass)) Add("书包里的便签","在课前读过一句话");
            else if(s.HasStoryFlag(CampusWeekPocketNote.WroteAfterClass)) Add("书包里的便签","放学记下了自己的办法");
            if(page.Requirements.Count==0) return;
            page.ProgressText="记下 "+page.Requirements.Count+" 件事";entries.Add(page);
        }
        public static void AddEntries(GameSessionState s,List<TaskBoardEntry> entries)
        {
            if (!Ready(s)) return;
            AddDiscoveryPage(s,entries);
            bool promised=s.HasStoryFlag(CampusWeekSocial.Tuesday)||s.HasStoryFlag(CampusWeekSocial.Thursday);
            bool declined=s.HasStoryFlag(CampusWeekSocial.Declined);
            if (s.HasStoryFlag(CampusWeekSocial.Met) && (promised || declined)) {
                string when=s.HasStoryFlag(CampusWeekSocial.Thursday) ? "周四" : "周二";
                bool kept=s.HasStoryFlag(CampusWeekSocial.Kept), missed=s.HasStoryFlag(CampusWeekSocial.Missed),
                     repaired=s.HasStoryFlag(CampusWeekSocial.Repaired);
                entries.Add(new TaskBoardEntry {
                    TaskId=PeerId, Category=TaskBoardCategory.Growth, Title="阿禾的画纸",
                    Description=declined ? "你婉拒了这次约画，照常做自己的安排。" : when+"放学，教室左前排课桌。阿禾给你留了半张画纸。",
                    Status=kept?TaskBoardStatus.Complete:declined||missed?TaskBoardStatus.Noted:TaskBoardStatus.InProgress,
                    OptionalNote=true, Progress=kept?1:0, MaxProgress=1,
                    ProgressText=declined?"这次没有约定":kept?"一起画完了":repaired?"失约后已说开":missed?"没赶上约定":when+"放学见",
                    SourceText="人物约定 · 阿禾", ReasonText=CampusWeekSocial.Unrepaired(s) && CampusWeekV2.Day(s)<=4
                        ?"周四放学还有机会和阿禾说说那天的事。":"这页只记你们实际作过的约定。"
                });
            }
            Choice intended=Written(s);
            if (intended==Choice.None && !CanWrite(s)) return;
            string memory=Memory(s);
            entries.Add(new TaskBoardEntry {
                TaskId=Id, Category=TaskBoardCategory.Growth, Title=CampusEncounterRoute.Pilot(s) && (!s.HasStoryFlag(CampusWeekV2.QuizSettled) || CampusEncounterRoute.Showcased(s))?"展示以后，留一行":"考完以后，留一行",
                Description="周五放学还有一段自己的时间。现在可以写下打算，也可以把这一行留白。",
                Status=memory!=""&&Actual(s)==intended ? TaskBoardStatus.Complete : TaskBoardStatus.Noted,
                OptionalNote=true, Progress=memory!=""&&Actual(s)==intended?1:0, MaxProgress=1,
                ProgressText=memory!="" ? (Actual(s)==intended?"照原计划做了":"换了安排") : intended==Choice.None?"还没有写":"打算："+Name(intended),
                SourceText="个人计划 · 周四可改写，不花行动", ReasonText=memory!="" ? memory : "这不是作业。周五可以临时改主意。",
            });
            if (!CanWrite(s)) entries[entries.Count-1].Description =
                memory!="" ? memory : "你在周四记下了："+Name(intended)+"。到时再决定，不必照着做。";
        }
    }
}
