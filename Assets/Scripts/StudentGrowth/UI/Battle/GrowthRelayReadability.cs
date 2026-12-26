using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    // Presentation only: the exact BattleSnapshot used by card preview owns every state change.
    internal static class GrowthRelayReadability
    {
        internal enum Pose { Waiting, Ready, Early, Handoff, Missed, Substitute }
        internal static Pose Read(BattleSnapshot s, bool settled = false)
        {
            var last = s.Events.LastOrDefault(e => e.Kind == GrowthRelayBattle.Tactic &&
                (e.Field == "recover" || e.Field == "signal"));
            if (settled)
            {
                if (last == null) return Pose.Substitute;
                return s.Progress >= s.Definition.Target && (last.Field == "recover" || last.After == GrowthRelayBattle.ReadySignal)
                    ? Pose.Handoff : Pose.Missed;
            }
            if (GrowthRelayBattle.Rushed(s.Events)) return Pose.Early;
            return GrowthRelayBattle.HasPrepared(s.Definition, s.Events) ? Pose.Ready : Pose.Waiting;
        }

        internal static string Head(Pose p) => p switch
        {
            Pose.Waiting => "棒还在队友身侧",
            Pose.Ready => "队友的手伸过白线",
            Pose.Early => "喊早了，棒没交过来",
            Pose.Handoff => "小满接住了棒",
            Pose.Missed => "没接稳，替补上场",
            _ => "这棒交给了替补"
        };

        internal static string Detail(BattleSnapshot s, Pose p) => p switch
        {
            Pose.Waiting => "两人还差半步。用「先对步点」，然后喊「接」。",
            Pose.Ready => "两人步点对上了。这时喊「接」，棒能送到手里。",
            Pose.Early => s.Energy > 0 && s.InPile(BattlePile.Hand).Any(c => c.DefinitionId == GrowthRelayBattle.Landmark && c.Cost <= s.Energy)
                ? "看清脚下的交棒线，还能用「抓住特征」补接。"
                : "队友还差半步。这次没把棒接过来。",
            Pose.Handoff => "棒已经换手。回到操场后，还要自己跑过终点。",
            Pose.Missed => "没接到这一棒，不记成完赛或观赛。",
            _ => "没有尝试交棒，不记成失手或完赛。"
        };

        internal const string SpriteRoot = "StudentGrowth/Art/RelayExchange/";

        internal static string SpriteName(Pose p) => p switch
        {
            Pose.Waiting => "Waiting",
            Pose.Ready => "Ready",
            Pose.Early => "Early",
            Pose.Handoff => "Handoff",
            _ => "Substitute"
        };

        // Piskel exports are the visual source. Gameplay code only selects the matching static image.
        internal static void ShowSprite(RectTransform strip, Pose pose)
        {
            var reference = Resources.Load<Sprite>(SpriteRoot + SpriteName(pose));
            if (!reference) return; // The adjacent state label remains available if an asset is missing.
            var image = strip.gameObject.AddComponent<Image>();
            image.sprite = reference;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }
}
