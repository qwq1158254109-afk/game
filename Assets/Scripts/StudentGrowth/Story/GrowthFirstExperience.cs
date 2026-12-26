namespace StudentGrowth
{
    // The lived provenance gates the distinct B01 equipment card; the legacy six-card activity deck is unchanged.
    internal static class GrowthFirstExperience
    {
        internal const string CardId = "C07", MethodId = "feature", OldStreet = "P00/old-street";
        internal const string Look = "growthReadShopSign", Confirm = "growthRecogniseTurn";

        internal static bool HasC07(SummerChallengeState cards) => cards != null &&
            cards.growthExperienceVersion == 1 && (cards.c07FirstSource == OldStreet || cards.c07FirstSource == GrowthJunior.FirstRouteSource);

        internal static bool CanSurvey(GameSessionState state) => SummerHomeOpening.IsActive(state) &&
            state.summerChallenge?.growthExperienceVersion == 1 && !GrowthOrdinary.Started(state) && string.IsNullOrEmpty(state.summerChallenge.c07FirstSource) &&
            state.summerStory != null && state.summerStory.day == 1 && !state.summerStory.outdoor &&
            state.locationState?.currentLocationId == "location_park";

        internal static bool RecordOldStreet(GameSessionState state)
        {
            if (!CanSurvey(state) || !state.summerChallenge.noticedStoreSign) return false;
            state.summerChallenge.c07FirstSource = OldStreet;
            return true;
        }

        internal static string SourceText(SummerChallengeState cards) => !HasC07(cards) ? string.Empty :
            cards.c07FirstSource == OldStreet ? "五年级暑假 · 老街\n我先看了小卖部的招牌，又在墙角认出蓝砖，记住了回去的拐弯。" :
            "初一秋 · 新学校\n我先认清一楼的楼层标志，再看门边的班牌，沿着这些线索自己找到了教室。";
    }
}
