using System;
using System.Linq;

namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        private bool TryBeginCampusLife(MapInteractionTarget target)
        {
            var state = ResolveSessionState();
            if (target == null || !CampusWeekV2.IsActive(state) || !state.HasStoryFlag(CampusWeekV2.Prologue))
                return false;

            int day = CampusWeekV2.Day(state);
            var period = CampusWeekV2.Moment(state);
            string title;
            (CampusWeekLifeAction action, string caption)[] options;
            string actionId = target.interactionPoint?.actionId;
            string interactionId = target.interactionId;
            bool IsLifeId(string id) => id == "park_pond_walk" || id == "park_right_bench_rest"
                || id == "park_left_bench_rest" || id == "activity_home_family_dinner"
                || id == "activity_home_rest_early_sleep";
            switch (IsLifeId(actionId) ? actionId : interactionId)
            {
                case "park_pond_walk":
                case "park_right_bench_rest":
                case "park_left_bench_rest":
                    title = "公园池边";
                    bool tired = state.playerState.energy < 25;
                    options = new[]
                    {
                        (CampusWeekLifeAction.Walk, "慢慢走一圈（精力 +4 / 压力 −6）"),
                        (CampusWeekLifeAction.Jog, tired ? "有点累，仍去慢跑（精力 −10 / 体育 +1）"
                            : "慢跑（精力 −10 / 压力 −3 / 体育成长）")
                    };
                    break;
                case "activity_home_family_dinner":
                    title = "晚饭桌";
                    options = new[] { (CampusWeekLifeAction.Dinner, "跟妈妈聊聊今天（压力 −4）") };
                    break;
                case "activity_home_rest_early_sleep":
                    if (period == TimePeriod.Night) return false;
                    title = "卧室";
                    options = new[] { (CampusWeekLifeAction.Rest, day == 5
                        ? (CampusEncounterRoute.Showcased(state)?"展示后休息一会儿（精力 +18 / 压力 −6）":"考后休息一会儿（精力 +18 / 压力 −6）") : "早点休息（精力 +18 / 压力 −6）") };
                    break;
                default: return false;
            }

            if (!CampusWeekV2.IsFreeBlock(state) || !CampusWeekLife.Available(day, period, options[0].action))
            {
                string hint;
                switch (options[0].action)
                {
                    case CampusWeekLifeAction.Dinner: hint = "周一到周四的晚上可以一起吃饭。"; break;
                    case CampusWeekLifeAction.Rest: hint = day == 5
                        ? "周五放学可以休息；用完放学行动就该写周记了。" : "晚上再来床边，可以早点休息。"; break;
                    default: hint = "放学后再来，可以沿池边走走或慢跑。"; break;
                }
                ShowPrompt(title + "：" + hint);
                return true;
            }

            bool spring = state.HasStoryFlag(CampusWeekIdentity.SchoolStart);
            string cost = "完成后用掉本时段的 1 次自由行动。";
            if (spring && options[0].action == CampusWeekLifeAction.Walk)
            {
                if (CampusWeekLife.WalkedToday(state))
                {
                    options = options.Where(o => o.action != CampusWeekLifeAction.Walk).ToArray();
                    cost = "今天已经散过步。慢跑会直接进入晚间。";
                }
                else cost = "散步不推进时间，每天一次。慢跑会直接进入晚间。";
                if (CampusWeekSocial.DueNow(state)) cost += "慢跑会错过阿禾的约定。";
            }
            else if (spring && options[0].action == CampusWeekLifeAction.Dinner)
            {
                if (CampusWeekLife.AteToday(state))
                {
                    ShowPrompt("今天已经吃过晚饭了。还可以去书房，或在卧室休息。");
                    return true;
                }
                cost = "吃过晚饭再去书房也来得及。聊天不推进时间。";
            }
            else if (spring) cost = day == 5 ? "休息后就可以写周记了。" : "休息后进入夜晚。";
            var portrait = options[0].action == CampusWeekLifeAction.Dinner ? target.npc?.portrait : null;
            var choices = options.Select(option => new EventChoiceData { choiceText = option.caption }).ToArray();
            var runtime = GameApplicationRuntime.CurrentRuntimeSessionId;
            string warning = spring ? "" : CampusWeekSocial.ConflictWarning(state);
            MapEventChoiceView.Ensure().Open(title, cost
                + (string.IsNullOrEmpty(warning) ? "" : "\n" + warning), choices, picked =>
            {
                if (this == null || runtime != GameApplicationRuntime.CurrentRuntimeSessionId
                    || !ReferenceEquals(state, ResolveSessionState())) return;
                int index = Array.IndexOf(choices, picked);
                if (index < 0) return;
                bool applied = CampusWeekLife.TryApply(state, day, period, options[index].action, out string result, out string conversation);
                if (applied)
                {
                    var map = FindAnyObjectByType<FullscreenMapSceneController>();
                    if (map != null && ReferenceEquals(state, map.sessionState))
                    {
                        map.timeActionController?.NotifyCampusChange(day, period);
                        map.RefreshHud();
                    }
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(state);
                }
                // A dinner with an extra line gets its reaction when the dialogue closes, not behind it.
                void AfterDinner()
                {
                    if (applied && options[index].action == CampusWeekLifeAction.Dinner && this != null
                        && runtime == GameApplicationRuntime.CurrentRuntimeSessionId && ReferenceEquals(state, ResolveSessionState()))
                        NpcReaction.Show(target, NpcReaction.Face.Content);
                }
                if (string.IsNullOrEmpty(conversation))
                {
                    AfterDinner();
                    GameToastView.Show(result);
                    return;
                }
                var read = new EventChoiceData { choiceText = "收好" };
                MapEventChoiceView.Ensure().Open("饭桌 · 先听你说", conversation + "\n" + result,
                    new[] { read }, _ => AfterDinner(), AfterDinner, "家 · 晚饭桌", speaker: portrait != null ? "妈妈" : null, portrait: portrait);
            }, () => { }, title, speaker: portrait != null ? "妈妈" : null, portrait: portrait);
            return true;
        }
    }
}
