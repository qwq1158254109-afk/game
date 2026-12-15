using System.Linq;

namespace StudentGrowth
{
    // Scope: only the classroom quiz's second-round word problem. One response per encounter.
    internal static class ClassroomQuizTactics
    {
        internal const string ReviewTag = "quiz_review", EventKind = "QuizApproach";
        internal const string HurryEffectSource = "classroom_quiz_hurry_bonus";
        internal const int HurryProgress = 4, HurryPressure = 2;
        internal enum Answer { None, Read, Hurry }

        internal static Answer Response(BattleCardDefinition card)
        {
            if (card.ReviewsExamWork || card.IgnoresDistraction || card.Effects.Any(e => e.Kind == BattleEffectKind.Block && e.Amount > 0))
                return Answer.Read;
            return card.IsStudy && card.Effects.Any(e => e.Kind == BattleEffectKind.Progress && e.Amount > 0)
                ? Answer.Hurry : Answer.None;
        }

        internal static string Cue(BattleSnapshot s)
        {
            if (!s.Definition.IsClassroomQuiz) return "";
            if (s.Turn == 1) return "基础计算：先拿稳会做的分，下一轮会遇到应用题。";
            if (s.Turn != 2) return "交卷前检查：这轮结束就交卷。";
            var choice = s.Events.FirstOrDefault(e => e.Kind == EventKind);
            if (choice != null) return choice.Field == Answer.Read.ToString()
                ? "已理清题意：本轮后续学习牌不再分心。" : "已抢答：本轮其余普通学习牌仍受分心影响。";
            return s.Statuses.Any(x => x.Kind == BattleStatusKind.Distraction && x.IsActive(s.Turn))
                ? "应用题：先出错题、复盘或格挡牌，可在出牌后解除分心。\n先出其他学习推进牌：抢答额外 +" + HurryProgress + " 进度，压力 +" + HurryPressure + "。本轮只选一次。"
                : "应用题：你现在没有分心，可以正常作答。";
        }
    }
}
