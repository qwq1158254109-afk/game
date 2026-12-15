using System;
using System.Linq;
using UnityEngine;

namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        private bool TryOpenCampusBookShelf(GameSessionState s, MapInteractionTarget target)
        {
            if (target.interactionId != CampusWeekBookShelf.PointId || target.gameObject.scene.name != "SchoolMapScene") return false;
            var map = FindObjectsByType<FullscreenMapSceneController>(FindObjectsSortMode.None)
                .FirstOrDefault(m => m.gameObject.scene == target.gameObject.scene);
            if (map == null || !ReferenceEquals(map.sessionState, s)) return false;
            var runtime = GameApplicationRuntime.CurrentRuntimeSessionId;
            int day = CampusWeekV2.Day(s);
            var period = CampusWeekV2.Moment(s);
            bool Here() => this != null && target != null && map != null && map.gameObject.scene == target.gameObject.scene
                && ReferenceEquals(s, ResolveSessionState()) && ReferenceEquals(s,map.sessionState)
                && day == CampusWeekV2.Day(s) && period == CampusWeekV2.Moment(s)
                && runtime == GameApplicationRuntime.CurrentRuntimeSessionId && !s.BattleFlow.BlocksSave;
            void Box(string title, string body, string[] labels, Action<int> chosen)
            {
                var options = labels.Select(x => new EventChoiceData { choiceText = x }).ToArray();
                map.promptView?.Hide();
                var view = MapEventChoiceView.Ensure();
                view.Open(title, body, options, picked =>
                {
                    int i = Array.IndexOf(options, picked);
                    if (i >= 0 && Here()) chosen?.Invoke(i);
                }, () => {}, "教室右后角 · 书架");
                CampusWeekMapProps.Illustrate(view, s, false);
            }
            if (CampusWeekBookShelf.Finished(s))
            {
                string note = s.HasStoryFlag(CampusWeekBookShelf.Paired) ? "再没有把上下册挤进同一个格子了。" : "册签背面多了一行小字：『看见了，谢谢。』";
                Box("书架上的两本书", CampusWeekBookShelf.MethodNote(s) +
                    (s.HasStoryFlag(CampusWeekMethods.PilotFact) && CampusWeekMethods.KnowsCompare(s)
                        ? "\n《对照》：名字一样的时候，把两条记录放在一起比。" : "") +
                    (day >= 3 ? "\n" + note : ""), new[] { "放回原处" }, null);
                return true;
            }
            if (!CampusWeekBookShelf.Available(s))
            {
                Box("书架上的两本书", day <= 2 ? "封套上一个「上」，书脊上一个「下」。周一、周二放学后有空可以整理，不影响上课。"
                    : "那两本练习册已经借走了。空格里压着一张借阅单。", new[] { "放回原处" }, null);
                return true;
            }
            void Finish(bool ok, string result, bool compared)
            {
                if (ok)
                {
                    map.timeActionController?.NotifyCampusChange(day, TimePeriod.Afternoon);
                    map.RefreshHud();
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
                }
                bool learned = ok && compared && s.HasStoryFlag(CampusWeekMethods.PilotFact);
                Box(learned ? "记住了一个办法" : "合上硬纸套", result, new[] { "收好" }, null);
            }
            void Decide(Action<bool> file)
            {
                if (!Here()) return;
                if (!CampusWeekSocial.DueNow(s)) { file(false); return; }
                Box("这个下午，留给谁？", CampusWeekMapProps.AppointmentNotice(s),
                    new[] { "先去找阿禾", "今天整理书架" }, n => { if (n == 1) file(true); });
            }
            void Pair()
            {
                var draft = CampusWeekBookShelf.BeginPairing(s);
                if (draft == null) return;
                string cost = CampusWeekSocial.DueNow(s) ? "阿禾在等你，归架前可再决定。"
                    : "试放不耗时，归架用掉" + CampusWeekV2.Weekday(s) + "放学。";
                CampusBookPairView.Open(draft, cost, () => Decide(leave =>
                {
                    bool ok = draft.Submit(s, leave, out string result);
                    Finish(ok, result, true);
                }));
            }
            void Explain(string feedback)
            {
                const CampusWeekBookShelf.Method method = CampusWeekBookShelf.Method.WriteLabel;
                string body = (feedback.Length == 0 ? "" : feedback + "\n")
                    + "你想让下一个班一眼认对这两本同名练习册。在硬纸套里写哪句话？";
                Box("写给下一个班", body + "\n试错和放回都不耗时。整理好会用掉" + CampusWeekV2.Weekday(s) + "放学。",
                    new[] { "先看书脊上的册次，再看封套", "哪只套子厚，就把它当下册", "今天先不整理" }, i =>
                {
                    if (i == 2) return;
                    if (i == 1)
                    {
                        CampusWeekBookShelf.TryFile(s, day, method, false, out string hint);
                        Explain(hint);
                        return;
                    }
                    Decide(leave =>
                    {
                        bool ok = CampusWeekBookShelf.TryFile(s, day, method, true, out string result, leave);
                        Finish(ok, result, false);
                    });
                });
            }
            Box("书架 · 装错的封套",
                "红封面、同书名，可是露出的书脊和封套写的册次对不上。是把它们重新配好，还是给下一班留下辨认方法？\n"
                + "先看看不耗时。真正整理好，会占用今天放学。",
                new[] { "按书脊给封套配册", "给下一班留一句说明", "先离开" },
                i => { if (i == 0) Pair(); else if (i == 1) Explain(""); });
            return true;
        }
    }
}
