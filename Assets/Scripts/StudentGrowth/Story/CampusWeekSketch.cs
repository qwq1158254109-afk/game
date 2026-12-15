using System;

namespace StudentGrowth
{
    /// <summary>
    /// Only the panel owns a draft. Its two pencil marks are never put in GameSessionState.
    /// The sole persisted value is the one blank region, and only on a manual hand-in.
    /// </summary>
    public sealed class CampusWeekSketch
    {
        [Flags] public enum Part { None = 0, Tree = 1, Frame = 2, Chair = 4 }
        internal const Part All = Part.Tree | Part.Frame | Part.Chair;
        private const string Prefix = "campus_week_peer_window_blank_";

        private readonly GameSessionState owner;
        private readonly string runId;
        private readonly int day;
        private bool closed;

        public Part Marks { get; private set; }
        public Part Blank => IsRegion(All ^ Marks) ? All ^ Marks : Part.None;

        private CampusWeekSketch(GameSessionState s)
        {
            owner = s;
            runId = s.runId;
            day = CampusWeekV2.Day(s);
        }

        public static CampusWeekSketch Begin(GameSessionState s) =>
            CampusWeekSocial.DueNow(s) && !s.BattleFlow.BlocksSave ? new CampusWeekSketch(s) : null;

        private static bool IsRegion(Part p) => p == Part.Tree || p == Part.Frame || p == Part.Chair;

        public bool Toggle(Part p)
        {
            if (closed || !IsRegion(p) || p == Blank) return false;
            Marks ^= p;
            return true;
        }

        public void Cancel()
        {
            closed = true;
            Marks = Part.None;
        }

        public bool TryFinish(GameSessionState current, bool letAheFinish, out string receipt)
        {
            receipt = "画本已经合上了。";
            if (closed || !ReferenceEquals(current, owner) || current.runId != runId) return false;
            if (!letAheFinish && Blank == Part.None)
            {
                receipt = "还要再选一处，画满两笔再递给阿禾。";
                return false;
            }

            // Seal the draft before the transaction. A resumed game must open a fresh panel.
            closed = true;
            return CampusWeekSocial.TryKeep(current, day, letAheFinish ? Part.None : Blank, out receipt);
        }

        internal static string Flag(Part blank)
        {
            switch (blank)
            {
                case Part.Tree: return Prefix + "tree";
                case Part.Frame: return Prefix + "frame";
                case Part.Chair: return Prefix + "chair";
                default: return null;
            }
        }

        public static Part Result(GameSessionState s)
        {
            if (!CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekSocial.Kept)) return Part.None;
            Part result = Part.None;
            foreach (var flag in s.storyFlags)
            {
                if (flag == null || !flag.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                if (result != Part.None) return Part.None; // conflicting data: do not invent a picture
                if (flag == Flag(Part.Tree)) result = Part.Tree;
                else if (flag == Flag(Part.Frame)) result = Part.Frame;
                else if (flag == Flag(Part.Chair)) result = Part.Chair;
                else return Part.None;
            }
            return result;
        }

        internal static string Label(Part region)
        {
            switch (region)
            {
                case Part.Tree: return "树梢";
                case Part.Frame: return "窗框";
                case Part.Chair: return "椅背";
                default: return "";
            }
        }

        internal static string Reply(Part blank)
        {
            switch (blank)
            {
                case Part.Frame: return "阿禾把画举到窗前：「这样看，窗户像真的开着。」";
                case Part.Chair: return "阿禾在空椅旁点了一下：「明天可以坐这儿看它动。」";
                case Part.Tree: return "阿禾指着树顶：「上面这截，就让风接下去吧。」";
                default: return "你扶住纸角，阿禾添完最后两笔。沿着折痕，他把半张画留给了你。";
            }
        }

        internal static string Memory(Part blank)
        {
            switch (blank)
            {
                case Part.Frame: return "我和阿禾没描窗框，树梢和椅背间透进一格光。";
                case Part.Chair: return "我和阿禾没画椅背，约好明天坐这儿看树影。";
                case Part.Tree: return "我和阿禾画了窗框和椅背，把树梢留给了风。";
                default: return "熟悉的同桌：阿禾记得你守约。共同回忆「留给你的半张画」。";
            }
        }
    }
}
