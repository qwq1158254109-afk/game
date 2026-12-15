using UnityEngine;
using UnityEngine.UI;
using static StudentGrowth.PrototypeUiKit;

namespace StudentGrowth
{
    /// <summary>Local drawings and captions on the existing BattleTarget paper and result sheet.</summary>
    internal static class CampusStudyDesk
    {
        public static void Question(RectTransform target, CampusStudyPaper.BeadState state)
        {
            var question = Label(target, "Intent", 40, 23, 740, 46, state.Question, 29, Deep, TextAnchor.MiddleLeft);
            question.supportRichText = true;
            Label(target, "IntentTitle", 40, 240, 740, 44, state.Cue, 24, WoodDark, TextAnchor.MiddleLeft);
        }

        public static void Beads(RectTransform parent, BattleSnapshot snapshot,
            CampusStudyPaper.BeadState previous, bool receipt)
        {
            var state = new CampusStudyPaper.BeadState(snapshot);
            var row = NewRect(parent, "Beads");
            row.sizeDelta = new Vector2(730, 136);
            row.anchoredPosition = new Vector2(0, receipt ? -65 : 0);
            Label(row, "WhiteCount", 0, 13, 138, 44, "白珠  6", 24, Ink, TextAnchor.MiddleLeft);
            Label(row, "BlueCount", 0, 79, 138, 44, "蓝珠  4", 24, Ink, TextAnchor.MiddleLeft);

            for (int i = 0; i < 6; ++i)
            {
                float x = -180 + i * 76;
                bool edge = i == 5;
                Vector2 White(CampusStudyPaper.BeadState s) => new Vector2(
                    x + (s.Paired && i >= 4 ? 46 : edge && !s.Steady ? 18 : 0), 33);
                CampusBeadGraphic.Place(row, "White_" + (i + 1), false, White(state), 48,
                    White(previous), i * .035f, edge && !receipt && !state.Paired && !state.Steady);
                if (i >= 4) continue;
                Vector2 Blue(CampusStudyPaper.BeadState s) => new Vector2(x + (s.Paired ? 0 : 41), -33);
                CampusBeadGraphic.Place(row, "Blue_" + (i + 1), true, Blue(state), 48,
                    Blue(previous), i * .045f);
                if (state.Paired) Solid(row, "Matched_" + (i + 1), 363 + x, 60, 4, 16, Tan);
            }
            if (state.Paired)
            {
                // Underline only the unmatched pair. Never draw extra blue beads to fill this gap.
                Solid(row, "ExtraPair", 498, 69, 136, 4, Red);
                Label(row, "Difference", 482, 81, 168, 42, "多 2 颗", 25, Red, TextAnchor.MiddleCenter);
            }
            else if (state.Steady)
            {
                Solid(row, "Stopper", 599, 7, 7, 57, WoodDark);
                Label(row, "Held", 468, 78, 178, 43, "按住了", 23, WoodDark, TextAnchor.MiddleCenter);
            }
        }

        public static void Questions(RectTransform target, BattleSnapshot s)
        {
            bool first = s.Turn == 1;
            Label(target, "IntentTitle", 40, 17, 740, 42,
                first ? "先讲第一题 · 多出的进度不带到下页" : "现在讲第二题 · 从零开始算", 25, Deep, TextAnchor.MiddleLeft);
            Row("第一题", "First", s.FirstProgress, CampusWeekPractice.FirstGoal, first, 75);
            Row("第二题", "Second", s.SecondProgress, CampusWeekPractice.SecondGoal, !first, 139);
            string cue = !first ? "两题都完成，数学才会提高。"
                : s.CanClip ? "第一题够了。可以夹一张余牌，也可以直接翻页。"
                : "先用牌推进第一题。达标后可以夹一张留给第二题。";
            Label(target, "Intent", 40, 213, 740, 76, cue, 24, WoodDark, TextAnchor.MiddleLeft);

            void Row(string name, string key, int value, int goal, bool current, int y)
            {
                string caption = value >= goal ? "完成" : current ? "还差 " + (goal - value) :
                    first ? "下一页" : "未完成";
                Label(target, key + "Score", 40, y, 258, 42, $"{name}   {value} / {goal}", 26,
                    current ? Ink : WoodDark, TextAnchor.MiddleLeft);
                Solid(target, key + "Track", 287, y + 13, 320, 16, Gold);
                if (value > 0) Solid(target, key + "Fill", 287, y + 13,
                    320 * Mathf.Clamp01(value / (float)goal), 16, value >= goal ? WoodDark : Red);
                Label(target, key + "State", 616, y, 155, 42, caption, 23, WoodDark, TextAnchor.MiddleRight);
            }
        }

        public static void CardArt(RectTransform card, string id)
        {
            var art = NewRect(card, "Artwork");
            art.sizeDelta = new Vector2(148, 64);
            art.anchoredPosition = new Vector2(0, 49);
            if (id == CampusWeekDeck.IdPrefix + "read_question")
            {
                Label(art, "QuestionWord", 0, 4, 148, 45, "多几颗？", 26, Ink, TextAnchor.MiddleCenter);
                Solid(art, "Underline", 24, 46, 87, 4, Red);
            }
            else if (id == CampusWeekDeck.MathId)
            {
                for (int i = 0; i < 3; ++i)
                {
                    CampusBeadGraphic.Place(art, "ExampleWhite", false, new Vector2(i * 35 - 35, 15), 24);
                    CampusBeadGraphic.Place(art, "ExampleBlue", true, new Vector2(i * 35 - 35, -15), 24);
                }
            }
            else
            {
                CampusBeadGraphic.Place(art, "RollingBead", false, new Vector2(11, 0), 36);
                Solid(art, "Stopper", 109, 8, 6, 48, WoodDark);
                Solid(art, "Trail", 16, 24, 35, 4, Tan);
                Solid(art, "TrailShort", 31, 35, 22, 4, Tan);
            }
        }
    }
}
