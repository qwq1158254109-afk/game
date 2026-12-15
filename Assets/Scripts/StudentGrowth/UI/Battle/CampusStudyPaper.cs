using System.Collections.Generic;
using System.Linq;

namespace StudentGrowth
{
    /// <summary>Read-only captions for the study table. Never simulate a play or award a bonus from here.</summary>
    public static class CampusStudyPaper
    {
        public readonly struct BeadState
        {
            public readonly bool Read, Paired, Steady;
            public BeadState(BattleSnapshot state)
            {
                Read = Paired = Steady = false;
                if (state?.Definition.Id != CampusWeekMondayLesson.Id) return;
                // Move to discard alone is not enough: a turn change also discards cards.
                // Look only at positive effects inside a successfully resolved play.
                string active = null;
                bool progress = false, block = false;
                foreach (var e in state.Events)
                {
                    if (e.Kind == "Move" && e.Reason == "PlayStarted")
                    {
                        active = e.Source;
                        progress = block = false;
                    }
                    if (active == null || e.Source != active) continue;
                    if (e.Kind == "Value" && e.After > e.Before)
                    {
                        progress |= e.Field == "Progress";
                        block |= e.Field == "Block";
                    }
                    if (e.Kind != "Move" || e.Reason != "PlayResolved") continue;
                    string id = state.Cards.FirstOrDefault(c => c.InstanceId == active)?.DefinitionId;
                    if (progress && id == CampusWeekDeck.IdPrefix + "read_question") Read = true;
                    if (progress && id == CampusWeekDeck.MathId) Paired = true;
                    if (block && id == CampusWeekDeck.IdPrefix + "breathe") Steady = true;
                    active = null;
                }
            }

            public string Question => "六颗白珠，四颗蓝珠。白珠"
                + (Read ? "<color=#A12F21><b>多几颗</b></color>" : "多几颗") + "？";
            public string Cue => Paired ? "四对排好了。右边还剩几颗白珠？"
                : Steady ? "按住了。把每颗蓝珠放到一颗白珠下面。"
                : Read ? "问的是差多少，不是合起来有多少。"
                : "趁珠子还没滚开，先看看题目问什么。";
        }

        public static string ClipName(BattleSnapshot s) => s.Cards.FirstOrDefault(c =>
            c.InstanceId == s.ClippedInstanceId)?.Definition.Name;

        public static string PageConsequence(BattleSnapshot s)
        {
            if (s.Turn == 2) return "交卷后分别核对两题，不合并进度";
            string name = ClipName(s);
            if (name != null) return $"带上《{name}》 · 再抽 {s.Definition.DrawCount - 1} 张";
            return (s.FirstProgress < CampusWeekPractice.FirstGoal ? "第一题未完成，翻页后不能补" : "不夹牌")
                + $" · 下题抽 {s.Definition.DrawCount} 张";
        }

        public static string PageMessage(BattleSnapshot s)
        {
            if (s.Turn == 1)
                return s.ClippedInstanceId == null ? "已放回手牌。可以重新选一张，也可以直接翻页。"
                    : $"夹好了《{ClipName(s)}》。翻页前可换一张，或解除夹牌。";
            var draw = s.Events.LastOrDefault(e => e.Kind == "Draw" && e.Source == "TurnStart");
            string carry = s.ClippedInstanceId == null ? "没有夹牌" : $"从上页带来《{ClipName(s)}》";
            return carry + (draw == null ? "。" : $"，实际补抽 {draw.After} 张。");
        }

        public static string ShelfTag(CardData card)
        {
            if (card == null || card.tags == null || !card.tags.Contains(CampusWeekPractice.ShelfTag)) return "";
            if (card.cardId == CampusWeekDeck.IdPrefix + "wrong_book") return "书架·配册";
            return card.cardId == CampusWeekDeck.IdPrefix + "read_question" ? "书架·说明" : "";
        }

        // Return only a resolved loan's actual contribution. The last Draw is the appended shelf effect;
        // earlier draws on the same card are its ordinary effect, and the hand limit can reduce either.
        public static string ShelfReceipt(BattleSnapshot s, IReadOnlyDictionary<string, CardData> artwork, int fromEvent = 0)
        {
            if (s.Definition.Id != CampusWeekPractice.Id) return "";
            var events = s.Events;
            for (int i = events.Count - 1; i >= fromEvent; --i)
            {
                var end = events[i];
                if (end.Kind != "Move" || end.Reason != "PlayResolved") continue;
                var card = s.Cards.FirstOrDefault(c => c.InstanceId == end.Source);
                if (card == null || !artwork.TryGetValue(card.DefinitionId, out var art)) continue;
                string tag = ShelfTag(art);
                if (tag.Length == 0) continue;
                int drawn = 0, bonusDraw = -1, progress = 0;
                for (int j = i - 1; j >= fromEvent; --j)
                {
                    var e = events[j];
                    if (e.Source != end.Source) continue;
                    if (e.Kind == "Move" && e.Reason == "PlayStarted") break;
                    if (e.Kind == "Draw")
                    {
                        if (bonusDraw < 0) bonusDraw = e.After;
                        drawn += e.After;
                    }
                    if (e.Kind == "Value" && e.Field == "Progress") progress += e.After - e.Before;
                }
                string receipt = tag + "《" + card.Definition.Name + "》实际推进 " + progress;
                if (bonusDraw >= 0) receipt += $"，共抽 {drawn} 张（书脊签多抽 {bonusDraw} 张）";
                return receipt + "。";
            }
            return "";
        }
    }
}
