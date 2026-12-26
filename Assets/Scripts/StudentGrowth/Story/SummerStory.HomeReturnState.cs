using System;

namespace StudentGrowth
{
    public sealed partial class SummerStoryState
    {
        // One journal entry for the day, overwritten when the child actually comes home again.
        // Null in older saves; a load or a room-to-room door is not itself a new return.
        public DailyHomeReturn homeReturn;
        [NonSerialized] internal string pendingDoorGreeting;

        [Serializable]
        public sealed class DailyHomeReturn
        {
            public int day, openingDebt;
            public bool previouslyKept, legacyCreditAlreadyIncluded;
            public HomeResult result;
        }

        public enum HomeResult { None, OnTime, Kept, Late, Sheltered }
    }

    public static partial class SummerStory
    {
        // In an old save the combination below proves a return already happened today.
        // An outdoor save alone cannot tell us if/when the child was home earlier;
        // never replay guessed old trips or manufacture lost trust from an unknown credit.
        static void AdoptPreviousHomeReturn(SummerStoryState t)
        {
            if (t.homeReturn?.day > 0 || t.inStreet || t.outsideDay != t.day || t.day < 1) return;
            bool oldCredit = !t.lateHome && t.reportedDay == t.day && t.keptPromise;
            t.homeReturn = new SummerStoryState.DailyHomeReturn
            {
                day = t.day,
                openingDebt = Math.Max(0, t.lateReturns - (t.lateHome ? 1 : 0)),
                previouslyKept = t.keptPromise,
                legacyCreditAlreadyIncluded = oldCredit,
                result = t.lateHome ? SummerStoryState.HomeResult.Late :
                    t.shelteredLate ? SummerStoryState.HomeResult.Sheltered :
                    oldCredit ? SummerStoryState.HomeResult.Kept : SummerStoryState.HomeResult.OnTime
            };
        }

        static int HomeDebtBeforeToday(SummerStoryState t) =>
            t.homeReturn != null && t.homeReturn.day == t.day ? t.homeReturn.openingDebt : t.lateReturns;

        static int HomeDeadline(SummerStoryState t) =>
            t.reportedDay == t.day && HomeDebtBeforeToday(t) < 2 ? 20 * 60 : 19 * 60;

        static string HomeVoice(SummerStoryState t)
        {
            if (t.homeReturn?.day != t.day) return null;
            switch (t.homeReturn.result)
            {
                case SummerStoryState.HomeResult.Late:
                    return t.lateReturns > 1 ? "妈妈指了指钟：「饭又热了一回。下次要晚，先捎个话。」" :
                        "锅盖还热着。妈妈看了眼门口：「下次要晚回来，先告诉我。」";
                case SummerStoryState.HomeResult.Sheltered:
                    return "妈妈递来干毛巾：「躲过雨再回来就对了。饭还给你温着呢。」";
                case SummerStoryState.HomeResult.Kept:
                    return "妈妈听见我换鞋，把挂钟指给我看：「这回说到做到。」";
                case SummerStoryState.HomeResult.OnTime:
                    return "我把鞋摆到门边。屋里传来妈妈的声音：「回来啦。」";
                default: return null;
            }
        }
    }
}
