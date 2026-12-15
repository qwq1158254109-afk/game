using System;

namespace StudentGrowth
{
    /// <summary>Calendar policy for explicitly versioned saves. TimeActionState remains the single clock.</summary>
    public static class CampusWeekV2
    {
        public const string Version = "campus_week_v2";
        public const string Prologue = "campus_week_v2_prologue_complete";
        public const string QuizSettled = "campus_week_v2_quiz_settled";
        public const string CompleteFlag = "campus_week_v2_complete";
        private const string ScoreKey = "campus_week_v2_score_";
        public static readonly string[] Intentions = {"继续练习", "给兴趣留一格", "再约同桌", "先观察"};
        public static bool IsActive(GameSessionState s) => s?.HasStoryFlag(Version) == true;
        public static bool IsComplete(GameSessionState s) => IsActive(s) && s.HasStoryFlag(CompleteFlag);
        public static int Day(GameSessionState s) => Math.Max(1, Math.Min(5, s?.timeActionState?.currentDay ?? 1));
        public static TimePeriod Moment(GameSessionState s) => s?.timeActionState?.currentPeriod ?? TimePeriod.Morning;
        static readonly string[] Weekdays={"周一","周二","周三","周四","周五"};
        public static string Weekday(GameSessionState s) => Weekdays[Day(s)-1];
        // This route spans one March school week. The existing day/phase clock is
        // authoritative; a save need not track another date or use the device's season.
        public static string TermWeekday(GameSessionState s) =>
            IsActive(s) && s.HasStoryFlag(CampusWeekIdentity.SchoolStart)
                ? "春·" + Weekday(s) : Weekday(s);
        public static bool IsExamDue(GameSessionState s) => IsActive(s) && s.HasStoryFlag(Prologue)
            && Day(s)==5 && Moment(s)==TimePeriod.Morning && !s.HasStoryFlag(QuizSettled);
        public static bool IsFreeBlock(GameSessionState s) => IsActive(s) && s.HasStoryFlag(Prologue) && !IsComplete(s)
            && (Moment(s)==TimePeriod.Afternoon || (Day(s)<5 && Moment(s)==TimePeriod.Evening));
        public static bool IsRecapDue(GameSessionState s) => IsActive(s) && Day(s)==5 && s.HasStoryFlag(QuizSettled)
            && Moment(s)==TimePeriod.Evening && !IsComplete(s);
        public static string GradeLabel(int score) => score>=75?"满分":score>=60?"优秀":score>=45?"达标":"尚未达标";
        public static int QuizScore(GameSessionState s)
        {
            if (s?.storyFlags==null) return -1;
            foreach (var flag in s.storyFlags)
                if (flag!=null && flag.StartsWith(ScoreKey,StringComparison.Ordinal)
                    && int.TryParse(flag.Substring(ScoreKey.Length),out int score)) return score;
            return -1;
        }
        internal static int IntentionIndex(GameSessionState s)
        {
            for(int i=0;i<Intentions.Length;i++) if(s?.HasStoryFlag("campus_week_v2_intent_"+i)==true) return i;
            return -1;
        }
        public static string Intention(GameSessionState s)
        {
            int i=IntentionIndex(s);
            return i<0?"尚未填写":Intentions[i];
        }
        public static string PhaseName(GameSessionState s)
        {
            if(IsComplete(s)) return "第一周已完成";
            if(IsRecapDue(s)) return "回家写周记";
            switch(Moment(s))
            {
                case TimePeriod.Morning:return Day(s)==5?(CampusEncounterRoute.Pilot(s)?CampusEncounterRoute.ShowcaseLabel:"数学小测"):"上午课与课间";
                case TimePeriod.Afternoon:return "放学";
                case TimePeriod.Evening:return "晚间";
                default:return "入夜";
            }
        }
        public static int FreeLeft(GameSessionState s)
        {
            if(!IsActive(s)||IsComplete(s))return 0;
            int day=Day(s), later=day==5?0:(4-day)*2+1;
            switch(Moment(s))
            {
                case TimePeriod.Morning:
                case TimePeriod.Afternoon:return later+(day==5?1:2);
                case TimePeriod.Evening:return later+(day==5?0:1);
                default:return later;
            }
        }

        static void Sync(GameSessionState s)
        {
            s.timeActionState.currentActionPoints=Moment(s)==TimePeriod.Night?0:1;
            s.stageState.remainingTime=FreeLeft(s);
            s.stageState.bossUnlocked=IsExamDue(s);
        }
        internal static void ChargeClass(GameSessionState s)
        {
            string key=Version+"_class_"+Day(s);
            if(!s.HasStoryFlag(key))
            {
                s.playerState.AddStat(PlayerStatKey.Energy,-8);
                s.SetStoryFlag(key);
            }
        }
        // The callback is invoked only for a valid, current token. A stale modal cannot spend twice.
        public static bool TryUseBlock(GameSessionState s,int expectedDay, TimePeriod expected, Action<GameSessionState> apply,out string message)
            => TryActivity(s,expectedDay,expected,null,apply,out message);

        // A dated receipt is evidence of a particular *optional* activity, not another AP pool.
        // A full commitment still takes the original route, including missed promises and recap.
        internal static bool TryActivity(GameSessionState s,int expectedDay,TimePeriod expected,
            string quickReceipt,Action<GameSessionState> apply,out string message)
        {
            message="这个时段已经结束。";
            if(!IsFreeBlock(s)||Day(s)!=expectedDay||Moment(s)!=expected||s.BattleFlow.BlocksSave) return false;
            if(quickReceipt!=null)
            {
                if(!s.HasStoryFlag(CampusWeekIdentity.SchoolStart) || s.timeActionState.currentActionPoints<=0 ||
                   string.IsNullOrEmpty(quickReceipt) || apply==null || (expectedDay==5 && !s.HasStoryFlag(QuizSettled)))
                    return false;
                if(s.HasStoryFlag(quickReceipt)) { message="今天已经做过了。"; return false; }
            }
            // Reward, appointment outcome and clock are one transaction (including missing content exceptions).
            var before=new BattleCheckpoint(s);
            try
            {
                if(quickReceipt!=null)
                {
                    s.SetStoryFlag(quickReceipt);
                    apply(s);
                    message="还可以继续安排"+PhaseName(s)+"的时间。";
                    return true;
                }
                apply?.Invoke(s);
                CampusWeekSocial.OnLeavingBlock(s,expectedDay,expected);
                s.timeActionState.currentPeriod=expected==TimePeriod.Afternoon?TimePeriod.Evening:TimePeriod.Night;
                Sync(s);
            }
            catch (Exception ex)
            {
                before.Restore(s); message="活动未完成，没有扣除行动。"+ex.Message; return false;
            }
            message=Weekday(s)+" · "+PhaseName(s);
            return true;
        }
        public static bool TryAdvanceBlock(GameSessionState s,out string message)
        {
            message="这个节点不能跳过。";
            if(!IsActive(s)||!s.HasStoryFlag(Prologue)||IsComplete(s)||s.BattleFlow.BlocksSave)return false;
            int day=Day(s);
            var phase=Moment(s);
            if(IsFreeBlock(s))return TryUseBlock(s,day,phase,null,out message);
            if(phase==TimePeriod.Morning && day<5)
            {
                CampusWeekSocial.OnLeavingBlock(s,day,phase);
                ChargeClass(s); if(day==1) CampusWeekDeck.EnterSchool(s); s.timeActionState.currentPeriod=TimePeriod.Afternoon;
                message=s.HasStoryFlag(CampusWeekIdentity.SchoolStart)
                    ? "下课了，精力 −8。日程里能随手画一笔，不耽误赴约。"
                    : "下课了，精力 −8。现在可以安排放学后的一件事。";
            }
            else if(phase==TimePeriod.Night && day<5)
            {
                CampusWeekSocial.OnLeavingBlock(s,day,phase);
                s.playerState.AddStat(PlayerStatKey.Energy,22); s.playerState.AddStat(PlayerStatKey.Pressure,-3);
                s.timeActionState.currentDay=day+1; s.timeActionState.currentPeriod=TimePeriod.Morning;
                message="睡了一晚，精力 +22，压力 −3。"+Weekday(s)+"早，该上学了。";
            }
            else return false;
            Sync(s);return true;
        }
        // The caller verifies the active map/session/id and owns one BattleCheckpoint around
        // this transition and the encounter-specific facts. This is attendance, never a grade.
        public const string UngradedQuiz = CampusWeekMethods.PilotFact+"_quiz_ungraded";
        internal static bool SettleUngradedQuiz(GameSessionState s,CampusEncounterState result)
        {
            if(s?.playerState==null || s.timeActionState==null || s.stageState==null ||
               !s.HasStoryFlag(CampusWeekMethods.PilotFact) || !IsExamDue(s) || IsComplete(s) ||
               s.timeActionState.currentDay!=5 || s.BattleFlow.BlocksSave || s.HasStoryFlag(UngradedQuiz) ||
               s.HasStoryFlag(CampusWeekMethods.PilotFact+"_quiz_settled") ||
               s.storyFlags.Exists(f=>f!=null && f.StartsWith(ScoreKey,StringComparison.Ordinal)) ||
               result==null || result.Kind!=CampusEncounterKind.Quiz || !result.CanSettle ||
               (result.UsedCompare && !CampusWeekMethods.KnowsCompare(s))) return false;
            ChargeClass(s);
            s.SetStoryFlag(UngradedQuiz);
            s.SetStoryFlag(QuizSettled);
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Sync(s);
            return true;
        }

        internal static bool SettleQuiz(GameSessionState s,int score)
        {
            if(!IsExamDue(s)||s.HasStoryFlag(CampusWeekMethods.PilotFact))return false;
            ChargeClass(s); score=Math.Max(0,Math.Min(75,score));
            s.SetStoryFlag(ScoreKey+score);s.SetStoryFlag(QuizSettled);
            if(score<45)s.playerState.AddStat(PlayerStatKey.Pressure,5);
            else if(score>=60)s.playerState.AddStat(PlayerStatKey.Confidence,score==75?3:2);
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;Sync(s);
            return true;
        }
        public static bool TryFinishWeek(GameSessionState s,int intent,out string message)
        {
            message="不能重复结算周记。";
            if(!IsRecapDue(s)||s.BattleFlow.BlocksSave||intent<0||intent>=Intentions.Length)return false;
            s.SetStoryFlag("campus_week_v2_intent_"+intent);s.SetStoryFlag(CompleteFlag);
            s.timeActionState.currentPeriod=TimePeriod.Night; Sync(s);
            message="周记写好了。"+CampusWeekJournal.Preview(s);return true;
        }
    }
}
