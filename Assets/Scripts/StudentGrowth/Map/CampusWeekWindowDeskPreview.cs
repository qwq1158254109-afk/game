#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth
{
    /// <summary>Editor-only V0.4 comparison, never installed on a scene asset or saved in a slot.
    /// It only changes optional comparisons, never the school interaction itself.</summary>
    [DisallowMultipleComponent]
    public sealed class CampusWeekWindowDeskPreview : MonoBehaviour
    {
        public enum Variant { Original, Paper, Result, StillResult, Live }
        const string Key = "StudentGrowth.WindowDesk.Comparison.V05";
        const string Path = "Tools/Student Growth/Dev/窗边有人/";
        const string A = Path + "A · 原版";
        const string B = Path + "B · 静态纸面";
        const string C = Path + "C · 交稿留痕";
        const string Still = Path + "C · 交稿留痕（无动画）";
        const string Normal = Path + "正常游玩（默认）";
        public static Variant Selection => (Variant)SessionState.GetInt(Key, (int)Variant.Live);
        [MenuItem(Normal)] static void Live() => Select(Variant.Live);
        [MenuItem(A)] static void Original() => Select(Variant.Original);
        [MenuItem(B)] static void Paper() => Select(Variant.Paper);
        [MenuItem(C)] static void Result() => Select(Variant.Result);
        [MenuItem(Still)] static void StillResult() => Select(Variant.StillResult);

        [MenuItem(Normal, true), MenuItem(A, true), MenuItem(B, true), MenuItem(C, true), MenuItem(Still, true)]
        static bool Validate()
        {
            var current = Selection;
            Menu.SetChecked(Normal, current == Variant.Live);
            Menu.SetChecked(A, current == Variant.Original);
            Menu.SetChecked(B, current == Variant.Paper);
            Menu.SetChecked(C, current == Variant.Result);
            Menu.SetChecked(Still, current == Variant.StillResult);
            return true;
        }

        public static void Select(Variant variant)
        {
            SessionState.SetInt(Key, (int)variant);
            if (Application.isPlaying) FindAnyObjectByType<CampusWeekWindowDesk>()?.Render(true);
        }

        public Part Marks => GetComponent<CampusWeekWindowDesk>().Marks;
        public bool Visible => GetComponent<CampusWeekWindowDesk>().Visible;
        public static Part SubmittedMarks(GameSessionState state) => CampusWeekWindowDesk.SubmittedMarks(state);
    }
}
#endif
