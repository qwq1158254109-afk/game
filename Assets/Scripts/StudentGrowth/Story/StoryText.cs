using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 对话正文里的占位符（2026-11-16，剧情 P2）。让「成绩预警」这类文案能报出玩家当前的真实数字，
    /// 而不是把数字写死在资产里。没有占位符的文本原样返回。
    ///
    ///   {avg}           当前语数英三科均值
    ///   {promise_line}  小学约定达标线
    ///   {promise_gap}   距达标线还差多少（已达标为 0）
    ///   {good_school_line} 好初中线
    ///   {zhongkao_line} 中考线
    /// </summary>
    public static class StoryText
    {
        public static string Format(string text, GameSessionState state)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
            {
                return text;
            }

            int average = state == null ? 0 : EndingController.GetSubjectAverage(state.playerState);
            return text
                .Replace("{avg}", average.ToString())
                .Replace("{promise_line}", StoryThresholds.PromiseLine.ToString())
                .Replace("{promise_gap}", Mathf.Max(0, StoryThresholds.PromiseLine - average).ToString())
                .Replace("{junior_school}", state != null && state.HasStoryFlag(StoryFlags.SchoolQualityGood)
                    ? "第一志愿的初中" : "调剂录取的初中")
                .Replace("{good_school_line}", StoryThresholds.GoodSchoolLine.ToString())
                .Replace("{zhongkao_line}", StoryThresholds.ZhongkaoLine.ToString())
                .Replace("{player_name}", CampusWeekIdentity.NameOf(state));
        }
    }
}
