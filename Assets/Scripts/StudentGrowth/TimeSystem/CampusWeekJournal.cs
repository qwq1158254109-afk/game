using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // Re-reading the journal is a projection of settled choices, never an action or reward.
    public static class CampusWeekJournal
    {
        public static string Pocket(GameSessionState s)
        {
            if(!CampusWeekV2.IsActive(s) || s.playerState==null)return "";
            var rows=new List<string>();
            int total=0;
            // V2 originally persisted exactly these successful sales at fixed prices.
            // Use that tariff only if the specific original sale exists but predates paid receipts.
            void Purchased(string id,string label,int originalPrice)
            {
                int count=0;
                for(int day=1;day<=(id==CampusWeekEconomy.Snack?5:1);day++)
                {
                    string key=CampusWeekEconomy.SaleKey(id,day);
                    if(!s.HasStoryFlag(key))continue;
                    int paid=originalPrice;
                    string prefix=key+"_paid_";
                    foreach(var flag in s.storyFlags)
                        if(flag!=null && flag.StartsWith(prefix,StringComparison.Ordinal)
                            && int.TryParse(flag.Substring(prefix.Length),out int amount) && amount>=0)
                        { paid=amount;break; }
                    count++;total+=paid;
                }
                if(count>0)rows.Add(label+(count>1?"×"+count:""));
            }
            Purchased(CampusWeekEconomy.Workbook,"练习册",9);
            Purchased(CampusWeekEconomy.Snack,"小点心",4);
            Purchased(CampusWeekEconomy.Bookmark,"书签",5);
            Purchased(CampusWeekEconomy.PencilCase,"文具收纳袋",6);
            string ledger=rows.Count==0?"没有用品支出记录":"用品支出 "+total+" 元："+string.Join("、",rows);
            return ledger+"；余额 "+s.playerState.money+" 元。";
        }

        static string LifeMemories(GameSessionState s)
        {
            if(!CampusWeekV2.IsActive(s))return "";
            var parts=new List<string>();
            int drawings=CampusWeekSocial.DrawingCount(s);
            // A kept appointment is already described by the social journal and is one drawing.
            int alone=drawings-(s.HasStoryFlag(CampusWeekSocial.Kept)?1:0);
            if(alone>0)parts.Add("自己画了 "+alone+" 次画");
            if(s.HasStoryFlag(CampusWeekLife.DinnerEcho))parts.Add("在饭桌上摆过筷子，给妈妈讲两道题的问法");
            else if(s.HasStoryFlag(CampusWeekLife.FamilyDinner))parts.Add("和妈妈在饭桌上聊过天");
            string plan=CampusWeekFridayPlan.Memory(s);
            if(plan.Length==0 && s.HasStoryFlag(CampusWeekLife.FridayRest))parts.Add(CampusEncounterRoute.Showcased(s)?"周五展示后先歇了会儿":"周五考完先歇了会儿");
            return parts.Count==0?"":"\n"+string.Join("，",parts)+"。";
        }

        public static string OptionalMemories(GameSessionState s)
        {
            string memory=LifeMemories(s);
            string plan=CampusWeekFridayPlan.Memory(s);
            return plan.Length==0 ? memory : memory+"\n"+plan;
        }

        /// <summary>Build the same read-only page on Friday and when reopening a completed save.</summary>
        public static string Page(GameSessionState s)
        {
            if(!CampusWeekV2.IsRecapDue(s) && !CampusWeekV2.IsComplete(s)) return "";
            var lines=new List<string>();
            bool peer=s.HasStoryFlag(CampusWeekSocial.Kept) || s.HasStoryFlag(CampusWeekSocial.Missed)
                || s.HasStoryFlag(CampusWeekSocial.Declined);
            string when=s.HasStoryFlag(CampusWeekSocial.Thursday)?"周四":s.HasStoryFlag(CampusWeekSocial.Tuesday)?"周二":"";
            if(peer)
                lines.Add((when.Length==0?"":when+"放学的约定：")+CampusWeekSocial.PeerMemory(s));
            string plan=CampusWeekFridayPlan.Memory(s);
            if(plan.Length>0)lines.Add(plan);
            if(s.HasStoryFlag(CampusWeekPractice.SolvedWithClip))
                lines.Add("周三，我把一张牌夹到下一题，真的用它解出了第二题。");
            if(s.HasStoryFlag(CampusWeekBookShelf.Paired))lines.Add("我给书架上的两本书配好了封套。");
            else if(s.HasStoryFlag(CampusWeekBookShelf.Explained))lines.Add("书架上留着我写的分册说明。");
            if(s.HasStoryFlag(CampusWeekLibraryFoldout.Measured))lines.Add("我在图书馆摊开折页，数过两条路的格子。");
            else if(s.HasStoryFlag(CampusWeekLibraryFoldout.Sketched))lines.Add("我把旧街的转角描在了折页上。");
            string optional=LifeMemories(s).Trim();
            if(optional.Length>0)lines.Add(optional);
            if(s.HasStoryFlag(CampusWeekSocial.Met))
            {
                string detail=peer?CampusWeekSocial.OtherMemories(s):CampusWeekSocial.JournalLine(s);
                if(!string.IsNullOrWhiteSpace(detail))lines.Add(detail.Trim());
            }
            if(s.HasStoryFlag(PrimarySameNumbers.DeskTried))lines.Add(CampusEncounterRoute.Pilot(s)?"在书桌圈过题目。":"在书桌圈过题目，开考时多看了一张牌。");
            if(s.HasStoryFlag("campus_week_v2_teacher"))lines.Add(CampusEncounterRoute.Showcased(s)?"我和张老师聊过小组记录。":"张老师陪我读过「多几颗」。");
            if(CampusEncounterRoute.Pilot(s))
            {
                string peerLine=CampusEncounterRoute.Memory(s,CampusEncounterRoute.Peer);
                string quizLine=CampusEncounterRoute.Memory(s,CampusEncounterRoute.Quiz);
                if(peerLine.Length>0)lines.Insert(0,peerLine);
                if(quizLine.Length>0)lines.Insert(Math.Min(1,lines.Count),quizLine);
                if(s.HasStoryFlag(CampusEncounterRoute.AheHelp))lines.Add("展示开始前，阿禾帮我抄好了两张小画的名字。");
                if(s.HasStoryFlag(CampusEncounterRoute.Quiz+"read_notes"))lines.Add(CampusEncounterRoute.Showcased(s)?"我读了黑板边的便签。":"交卷后，我在黑板前看了笔记。");
                lines.Add(Pocket(s));
                return string.Join("\n",lines);
            }
            int score=CampusWeekV2.QuizScore(s);
            if(lines.Count==0 && s.HasStoryFlag(CampusWeekV2.QuizSettled))lines.Add("周五，我交了第一张数学小测卷。");
            if(score>=0)
                lines.Insert(Math.Min(1,lines.Count),CampusWeekIdentity.NameOf(s)+"的第一周：数学小测 "+
                    score+"/75（"+CampusWeekV2.GradeLabel(score)+"）。");
            lines.Add(Pocket(s));
            return string.Join("\n",lines);
        }

        public static string MotherRecapLine(GameSessionState s)
        {
            if(!CampusWeekV2.IsRecapDue(s))return "";
            bool talked=s.HasStoryFlag(CampusWeekLife.FamilyDinner);
            bool tension=s.playerState.pressure>=60;
            if(talked) return tension?"晚饭聊过的事可以慢慢来。先歇口气，再想下周。"
                :"那天听你讲学校的事，我还记着。下周你想把哪件事安排进去？";
            return tension?"先把书包放下。今天不必全讲完，只写一个想留给下周的念头。"
                :"这一周你自己安排了不少事。下周你还想给哪件事留个空？";
        }

        public static string Preview(GameSessionState s)
        {
            if(!CampusWeekV2.IsComplete(s))return "";
            int i=CampusWeekV2.IntentionIndex(s);
            string next;
            switch(i)
            {
                case 0:
                    if(CampusEncounterRoute.Pilot(s))
                    {
                        if(CampusEncounterRoute.Showcased(s)){ next=s.HasStoryFlag(CampusEncounterRoute.Quiz+"second")?"下次也要给每张画留个署名。":"先把画和名字夹在一起。"; break; }
                        next=s.HasStoryFlag(CampusEncounterRoute.Quiz+"second")?"接着草稿，把那题做完。":"下次先记下第一步。";
                        break;
                    }
                    next=CampusWeekV2.QuizScore(s)>=45?"找一道数字一样、问法不同的题试试。":"挑小测里没想通的一道，先圈出问的是什么。";break;
                case 1: next=CampusWeekSocial.DrawingCount(s)>0?"给墙报空一角，接着画。":"留一页空纸，试试想画的东西。";break;
                case 2: next=CampusWeekSocial.Unrepaired(s)?"先把上次没赴约的事说清楚。":
                    s.HasStoryFlag(CampusWeekSocial.Met)?"问问阿禾，下次放学想一起做什么。":"先跟新同桌打个招呼。";break;
                case 3: next="先不排满，看看哪件事值得留一格。";break;
                default:return "下周意向尚无记录。";
            }
            return "下周意向："+CampusWeekV2.Intentions[i]+"。"+next;
        }
    }
}
