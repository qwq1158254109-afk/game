using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>One optional Monday practice with three already owned cards. Not an exam or a free action.</summary>
    public static class CampusWeekMondayLesson
    {
        public const string Id = "campus_week_monday_beads";
        public const string Done = "campus_week_v2_monday_beads_done";
        public const string Direct = "campus_week_v2_monday_beads_direct";
        public const string Steady = "campus_week_v2_monday_beads_steady";
        public const string Partial = "campus_week_v2_monday_beads_partial";
        internal const int Focus = 5;
        static readonly string[] CardIds =
        {
            CampusWeekDeck.IdPrefix + "read_question",
            CampusWeekDeck.MathId,
            CampusWeekDeck.IdPrefix + "breathe"
        };

        public static bool IsMatch(GameSessionState session, ChallengeData challenge) =>
            CampusWeekV2.IsActive(session) && challenge != null && !challenge.isBoss && challenge.challengeId == Id;

        public static bool Available(GameSessionState session) => CampusWeekV2.IsFreeBlock(session)
            && CampusWeekV2.Day(session) == 1 && CampusWeekV2.Moment(session) == TimePeriod.Afternoon
            && !session.HasStoryFlag(Done) && CardIds.All(id => CampusWeekDeck.Owned(session,id) != null);

        public static ChallengeData Create(GameSessionState session)
        {
            if (!Available(session)) throw new InvalidOperationException("摆珠子练习只在周一上完课后开放一次。");
            var challenge = ScriptableObject.CreateInstance<ChallengeData>();
            challenge.hideFlags = HideFlags.HideAndDontSave;
            challenge.challengeId = Id;
            challenge.displayName = "摆珠子：多几颗";
            challenge.description = "六颗白珠，四颗蓝珠，白珠多几颗？可以趁珠子滚开前写下答案，也可以先按住珠子再写。";
            challenge.battleRulesVersion = BattleRulesVersion.Unified;
            challenge.unifiedHandLimit = CardIds.Length;
            challenge.startingHandSize = CardIds.Length;
            challenge.startingEnergy = 2;
            challenge.maxTurns = 2;
            challenge.targetProgress = 17;
            challenge.intentMode = BattleIntentMode.ByTurn;
            challenge.intents.Add(new ChallengeIntentData {
                intentId = Id + "_slide",
                displayName = "珠子要滚开了",
                triggerTurn = 1,
                effects = new List<CardEffectData> {
                    new CardEffectData { effectType = CardEffectType.DamageBattleHp, value = Focus }
                }
            });
            challenge.fallbackIntent = new ChallengeIntentData { intentId = Id + "_settled", displayName = "把答案写进练习本" };
            challenge.loanDeck = CardIds.Select(id => CampusWeekDeck.Owned(session,id)).ToList();
            return challenge;
        }

        public static void Release(ChallengeData challenge)
        {
            if (challenge == null || challenge.challengeId != Id || challenge.hideFlags != HideFlags.HideAndDontSave) return;
            // The loan references existing owned card assets; only the temporary challenge belongs to the lesson.
            if (Application.isPlaying) UnityEngine.Object.Destroy(challenge);
            else UnityEngine.Object.DestroyImmediate(challenge);
        }

        internal static bool TrySettle(GameSessionState session,EngineBattleResult result,out string receipt)
        {
            receipt = "周一摆珠子练习已经结束，不会再结算。";
            if (!Available(session) || result == null || result.Final.Definition.Id != Id || result.Outcome == BattleOutcome.Faulted)
                return false;
            string path = result.Outcome != BattleOutcome.Victory ? Partial : result.Final.Turn == 1 ? Direct : Steady;
            session.SetStoryFlag(Done);
            session.SetStoryFlag(path);
            receipt = path == Direct ? "你先看清问的是「多几颗」，赶在珠子滚开前就写下了两颗。"
                : path == Steady ? "你先按住珠子，再把两排一一对齐，找出了多出来的两颗。"
                : "珠子散开了。张老师把没写完的这一步留在本上，下回还可以接着想。";
            return true;
        }
    }
}
