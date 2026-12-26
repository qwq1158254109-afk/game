using System;

namespace StudentGrowth
{
    public static class SummerChallenge
    {
        private static SummerChallengeState Get(GameSessionState state)
        {
            if (!SummerHomeOpening.IsActive(state)) return null;
            return state.summerChallenge ?? (state.summerChallenge = new SummerChallengeState());
        }

        public static bool Learn(GameSessionState state, string cardId, string source = null)
            => SummerChallengeRules.Learn(Get(state), cardId, source);

        public static bool Knows(GameSessionState state, string cardId)
            => SummerChallengeRules.Knows(Get(state), cardId);

        public static bool Equipped(GameSessionState state, string cardId)
            => Knows(state, cardId) && state.summerChallenge.equipped?.Contains(cardId) == true;

        public static void OpenDeck(GameSessionState state, Action done)
        {
            if (!TryDeck(state, null, done)) done?.Invoke();
        }

        internal static bool TryDeck(GameSessionState state, UnityEngine.UI.Button opener, Action done)
        {
            var data = Get(state);
            return data != null && SummerChallengeView.TryShow(data, null, opener, _ => done?.Invoke());
        }

        public static void Open(GameSessionState state, string challengeId, Action<string> done)
        {
            var data = Get(state);
            var table = SummerChallengeRules.Table(data, challengeId);
            if (table == null || table.closed || !SummerChallengeView.TryShow(data, challengeId, null, done))
                done?.Invoke("cancel");
        }
    }
}
