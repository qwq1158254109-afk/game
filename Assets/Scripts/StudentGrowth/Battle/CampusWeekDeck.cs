using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>V2: masterDeck is the collection. The six equipped stable IDs are separate from ownership.</summary>
    public static class CampusWeekDeck
    {
        public const string CardRoot = "StudentGrowth/Battle/CampusWeek/";
        public const string IdPrefix = "card_week_";
        public const string MathId = IdPrefix + "math_practice";
        public const string AftermathDone = "campus_week_deck_aftermath_done";
        const string InitFlag = "campus_week_deck_initialized";
        const string SlotPrefix = "campus_week_deck_slot_";
        const string PracticePrefix = "campus_week_deck_practice_";
        public const int Size = 6;
        static readonly string[] DefaultIds = { IdPrefix+"read_question", IdPrefix+"breathe", IdPrefix+"class_focus",
            MathId, IdPrefix+"wrong_book", IdPrefix+"two_steps" };
        static readonly HashSet<string> StudyIds = new HashSet<string>(DefaultIds, StringComparer.Ordinal)
            { IdPrefix+"after_class", IdPrefix+"correct", IdPrefix+"teach", IdPrefix+"notes" };

        public static bool IsActive(GameSessionState state) => state?.HasStoryFlag("campus_week_v2") == true;
        public static bool Eligible(CardData card) => card != null && card.cardId != null && StudyIds.Contains(card.cardId);
        public static bool CanEdit(GameSessionState state) => IsActive(state) && !state.BattleFlow.BlocksSave
            && (CampusWeekV2.IsFreeBlock(state) || CampusWeekV2.IsExamDue(state));

        public static void InitializeChildhood(GameSessionState state)
        {
            if (!IsActive(state) || state.HasStoryFlag(InitFlag)) return;
            state.deckState.masterDeck.Clear(); // only a newly-created V2 session enters here
            state.itemInventory.ownedItems.Clear(); // no legacy starter items in the V2 timetable
            state.SetStoryFlag(InitFlag);
        }

        public static CardData Find(string id) => string.IsNullOrEmpty(id) ? null : Resources.Load<CardData>(CardRoot + id);
        public static bool Acquire(GameSessionState state, CardData card)
        {
            if (!IsActive(state) || card == null || string.IsNullOrWhiteSpace(card.cardId)) return false;
            if (Owned(state,card.cardId) != null) return false;
            state.deckState.AddCardToMasterDeck(card);
            return true;
        }

        public static CardData Owned(GameSessionState state, string id) =>
            state?.deckState?.masterDeck?.Find(c => c != null && c.cardId == id);
        public static bool LearnBlocks(GameSessionState s) => Acquire(s, Find(DefaultIds[0]));
        public static bool LearnBreathing(GameSessionState s) => Acquire(s, Find(DefaultIds[1]));
        public static bool LearnReview(GameSessionState s) => Acquire(s, Find(IdPrefix+"after_class"));
        public static bool AcquireSketch(GameSessionState s) => Acquire(s, Find(IdPrefix+"sketch"));
        public static bool AcquireSharedSketch(GameSessionState s) => Acquire(s, Find(IdPrefix+"shared_sketch"));
        public static void EnterSchool(GameSessionState s)
        {
            if (!IsActive(s)) return;
            foreach (string id in DefaultIds) Acquire(s, Find(id));
            if (ReadSlots(s).Count != Size && Validate(s,DefaultIds,out _)) WriteSlots(s,DefaultIds);
        }

        public static int PracticeCount(GameSessionState s)
        {
            if (!IsActive(s) || s.storyFlags == null) return 0;
            string flag = s.storyFlags.Find(f => f != null && f.StartsWith(PracticePrefix, StringComparison.Ordinal));
            return flag != null && int.TryParse(flag.Substring(PracticePrefix.Length),out int n) ? Mathf.Clamp(n,0,99) : 0;
        }
        public static void PracticeMath(GameSessionState s, int amount=1)
        {
            if (!IsActive(s) || Owned(s,MathId)==null || amount<=0) return;
            int prior=PracticeCount(s);
            s.ClearStoryFlag(PracticePrefix+prior);
            s.SetStoryFlag(PracticePrefix+Math.Min(99,prior+Math.Min(99,amount)));
        }
        public static bool ClaimAftermath(GameSessionState s,bool passed,string choice)
        {
            if (!IsActive(s) || s.HasStoryFlag(AftermathDone) || !s.HasStoryFlag(CampusWeekV2.QuizSettled)) return false;
            // Ungraded events have a separate review action, never the old result-card grant.
            if (s.HasStoryFlag(CampusWeekMethods.PilotFact) || s.HasStoryFlag(CampusWeekV2.UngradedQuiz)) return false;
            if (choice!="skip")
            {
                if (choice!="notes" && !(choice=="teach" && passed) && !(choice=="correct" && !passed)) return false;
                var card=Find(IdPrefix+choice);
                if (card==null) return false;
                Acquire(s,card);
            }
            s.SetStoryFlag(AftermathDone);
            s.SetStoryFlag("campus_week_deck_aftermath_"+choice);
            return true;
        }

        static List<string> ReadSlots(GameSessionState s)
        {
            var ids = new List<string>(Size);
            if (s?.storyFlags == null) return ids;
            for (int i=0;i<Size;i++)
            {
                string prefix = SlotPrefix + i + ":";
                string entry = s.storyFlags.Find(f => f != null && f.StartsWith(prefix,StringComparison.Ordinal));
                if (entry == null) break;
                ids.Add(entry.Substring(prefix.Length));
            }
            return ids;
        }
        static void WriteSlots(GameSessionState s,IEnumerable<string> ids)
        {
            foreach (string flag in s.storyFlags.Where(f => f!=null && f.StartsWith(SlotPrefix,StringComparison.Ordinal)).ToArray()) s.ClearStoryFlag(flag);
            int index=0;
            foreach (string id in ids) s.SetStoryFlag(SlotPrefix+(index++)+":"+id);
        }
        public static bool Validate(GameSessionState s,IEnumerable<string> candidates,out string reason)
        {
            var ids=candidates?.ToArray();
            reason="学习套牌需要六张不同的已收藏卡。";
            if (!IsActive(s) || ids==null || ids.Length!=Size || ids.Distinct(StringComparer.Ordinal).Count()!=Size) return false;
            int progress=0, defense=0;
            foreach (string id in ids)
            {
                var card=Owned(s,id);
                if (!Eligible(card)) { reason="只能选择已收藏的学习或通用卡；兴趣与纪念卡不加入学习套牌。"; return false; }
                if (card.effects.Any(e => e!=null && e.effectType==CardEffectType.AddChallengeProgress && e.value>0)) progress++;
                if (card.ignoresMathExamDistraction || (card.tags!=null && card.tags.Contains("quiz_review")) ||
                    card.effects.Any(e=> e!=null && e.effectType==CardEffectType.GainBlock && e.value>0)) defense++;
            }
            if (progress<4) { reason="至少保留四张能推进解题的卡。"; return false; }
            if (defense<2) { reason="至少保留两张能复盘或格挡的卡。"; return false; }
            reason=null; return true;
        }

        static List<string> EffectiveIds(GameSessionState s)
        {
            var ids=ReadSlots(s);
            if (Validate(s,ids,out _)) return ids;
            return Validate(s,DefaultIds,out _) ? new List<string>(DefaultIds) : new List<string>();
        }
        public static bool IsEquipped(GameSessionState s,string id) => EffectiveIds(s).Contains(id);

        // The actual owned Math asset is never modified. The one shared fluent snapshot has the SAME stable ID.
        static CardData fluentSnapshot;
        public static CardData EffectiveCard(GameSessionState s,CardData card)
        {
            if (card==null || card.cardId!=MathId || PracticeCount(s)<3) return card;
            if (fluentSnapshot==null)
            {
                fluentSnapshot=UnityEngine.Object.Instantiate(card);
                fluentSnapshot.hideFlags=HideFlags.HideAndDontSave;
                fluentSnapshot.effects = new List<CardEffectData>{new CardEffectData{effectType=CardEffectType.AddChallengeProgress,value=11}};
                fluentSnapshot.description="熟练版：推进 11。来自周一课堂，在书桌实际练习后提升。";
            }
            return fluentSnapshot;
        }
        public static List<CardData> LearningCards(GameSessionState s) =>
            EffectiveIds(s).Select(id=>EffectiveCard(s,Owned(s,id))).ToList();

        public static bool TryPreviewSwap(GameSessionState s,string outgoingId,string incomingId,out List<CardData> cards,out string reason)
        {
            cards=null;
            var ids=EffectiveIds(s);
            int ix=ids.IndexOf(outgoingId);
            if (ix<0 || ids.Contains(incomingId)) { reason="请选套牌内的一张换出，再选收藏中未带的一张。"; return false; }
            ids[ix]=incomingId;
            if (!Validate(s,ids,out reason)) return false;
            cards=ids.Select(id=>EffectiveCard(s,Owned(s,id))).ToList(); return true;
        }
        public static bool TrySwap(GameSessionState s,string outgoingId,string incomingId,out string reason)
        {
            if (!CanEdit(s)) { reason="放学、晚间或周五上课前才能调整套牌。"; return false; }
            if (!TryPreviewSwap(s,outgoingId,incomingId,out var cards,out reason)) return false;
            WriteSlots(s,cards.Select(c=>c.cardId));
            return true;
        }
        public static List<CardData> DeckForBattle(GameSessionState s,ChallengeData challenge)
        {
            if (IsActive(s) && challenge!=null && challenge.isBoss && challenge.challengeId=="boss_p1_class_quiz")
            {
                var cards=LearningCards(s);
                if (cards.Count!=Size) throw new InvalidOperationException("还没有完整学习套牌。请先完成周一的课堂活动。");
                return cards;
            }
            return new List<CardData>(challenge?.loanDeck!=null && challenge.loanDeck.Count>0 ? challenge.loanDeck : s.deckState.masterDeck);
        }
    }
}
