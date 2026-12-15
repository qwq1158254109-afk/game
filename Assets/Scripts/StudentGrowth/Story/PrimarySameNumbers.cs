namespace StudentGrowth
{
    /// <summary>The same-numbers script is opt-in for a new primary run. Existing saves keep their script.</summary>
    internal static class PrimarySameNumbers
    {
        internal const string Version = "primary_story_two_numbers_v1";
        internal const string DemoPacing = "primary_demo_four_actions_v1";
        internal const int DemoActionBudget = 4;
        internal const string DeskTried = "primary_two_numbers_desk_tried";
        internal const string QuizSettled = "primary_two_numbers_quiz_settled";
        internal const string QuizPassed = "primary_two_numbers_quiz_passed";
        internal const string QuizPartial = "primary_two_numbers_quiz_partial";
        internal const string OpeningDialogue = "StudentGrowth/Dialogue/Story/story_p1_same_numbers_opening";
        internal const string TeacherHelpDialogue = "StudentGrowth/Dialogue/Story/story_p1_same_numbers_teacher_help";

        internal static bool IsActive(GameSessionState state) => state?.HasStoryFlag(Version) == true;

        internal static bool IsFirstChapter(StageData stage) =>
            stage?.stageId == MvpSampleDataFactory.PrimaryPaintingStageId;

        internal static void RecordDeskAttempt(GameSessionState state, ActivityData activity)
        {
            if (IsActive(state) && IsFirstChapter(state.stageState.currentStage)
                && activity?.activityId == "activity_home_desk_challenge")
            {
                state.SetStoryFlag(DeskTried);
            }
        }

        internal const string DeskQuizDrawSource = "primary_quiz_desk_preparation";

        internal static BattleEffect GetQuizOpeningEffect(GameSessionState state, ChallengeData challenge)
        {
            if (!IsActive(state) || !IsFirstChapter(state.stageState?.currentStage)
                || challenge?.challengeId != "boss_p1_class_quiz" || !challenge.isBoss || !challenge.useMathExamRules
                || state.HasStoryFlag(QuizSettled) || !state.HasStoryFlag(DeskTried))
            {
                return null;
            }

            // This is one opening draw, not a permanent card or an extra draw every turn.
            return new BattleEffect(BattleEffectKind.Draw, 1, sourceId: DeskQuizDrawSource);
        }

        internal static void RecordQuizOutcome(GameSessionState state, ChallengeData challenge, bool passed)
        {
            if (IsActive(state) && challenge.challengeId == "boss_p1_class_quiz")
            {
                state.SetStoryFlag(QuizSettled);
                state.SetStoryFlag(passed ? QuizPassed : QuizPartial);
            }
        }

        internal static bool SuppressesOldEvent(string eventId)
        {
            switch (eventId)
            {
                case "ev_p1_painting_incident":
                case "ev_p1_after_promise":
                case "ev_p1_after_secret":
                case "ev_p1_grade_warning":
                case "ev_painting_caught":
                case "ev_painting_reconcile":
                case "ev_painting_after_reconcile":
                case "ev_primary_dinner":
                case "ev_p2_exam_start":
                case "ev_j1_banned_result":
                case "ev_j1_permit_result":
                case "ev_j1_secret_caught_result":
                case "ev_j1_secret_reconciled_result":
                case "ev_j1_secret_result":
                    return true;
                default:
                    return false;
            }
        }
    }
}
