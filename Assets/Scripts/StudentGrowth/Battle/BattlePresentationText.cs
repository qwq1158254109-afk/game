using System.Collections.Generic;
using System.Linq;

namespace StudentGrowth
{
    // Display formatting stays outside rules; both views consume the compiled effect sequence.
    public static class BattlePresentationText
    {
        public static string ActualChanges(IEnumerable<BattleEvent> changes)
        {
            var parts=new List<string>();
            foreach(var e in changes)
            {
                // The quiz receipt already includes the actual (capped) changes of its own bonus.
                if(e.Source==ClassroomQuizTactics.HurryEffectSource)continue;
                if(e.Kind=="Status"||e.Kind==ClassroomQuizTactics.EventKind||e.Kind==GrowthRelayBattle.Tactic){parts.Add(e.Reason);continue;}
                if(e.Kind=="Draw"){parts.Add("抽牌 "+e.After);continue;}
                if((e.Kind!="Value"&&e.Kind!="LegacyStat")||e.After==e.Before)continue;
                // Energy payment is not a card effect; the cost has its own label.
                if(e.Kind=="Value"&&e.Field=="Energy"&&e.After<e.Before)continue;
                string field=e.Field=="Progress"?"进度":e.Field=="Block"?"格挡":e.Field=="Hp"?"耐力":e.Field=="Energy"?
                    (e.Kind=="LegacyStat"?"长期体力":"行动能量"):e.Field=="MaxEnergy"?"体力上限":e.Field=="Pressure"?"压力":e.Field;
                parts.Add(field+" "+Signed(e.After-e.Before));
            }
            return parts.Count==0?"本次无数值变化":string.Join("；",parts);
        }

        // V2 Friday grading is already settled. The receipt only connects it to recorded play.
        public static string CampusWeekQuizReceipt(EngineBattleResult result, BattleSettlementPlan plan)
        {
            var final = result.Final;
            string submission = result.Reason switch
            {
                BattleEndReason.TargetReached => "到达满分，自动交卷",
                BattleEndReason.HpDepleted => "专注耗尽，保留已得分",
                BattleEndReason.TurnLimit => "完成最后检查，交卷",
                _ => "交卷"
            };

            var approach = final.Events.FirstOrDefault(e => e.Kind == ClassroomQuizTactics.EventKind);
            string tactic = final.Turn < 2 ? "尚未进入应用题。" : "未触发理题或抢答。";
            if (approach != null)
            {
                var first = final.Cards.FirstOrDefault(c => c.InstanceId == approach.Source);
                string played = first == null ? "" : $"先出《{first.Definition.Name}》：";
                if (approach.Field == ClassroomQuizTactics.Answer.Read.ToString())
                {
                    tactic = played + "理清题意，后续普通学习牌恢复原分。";
                }
                else if (approach.Field == ClassroomQuizTactics.Answer.Hurry.ToString())
                {
                    var extra = final.Events.FirstOrDefault(e => e.Kind == "LegacyStat" && e.Field == "Pressure"
                        && e.Source == ClassroomQuizTactics.HurryEffectSource);
                    int pressure = extra == null ? 0 : extra.After - extra.Before;
                    tactic = played + $"抢答额外得分 {Signed(approach.After - approach.Before)}、压力 {Signed(pressure)}；普通学习牌仍受分心影响。";
                }
            }

            var preparation = new List<string>();
            var desk = final.Events.FirstOrDefault(e => e.Kind == "Draw" && e.Source == PrimarySameNumbers.DeskQuizDrawSource);
            if (desk != null && desk.After > 0) preparation.Add($"书桌练习让起手多抽 {desk.After} 张");
            var review = final.Cards.FirstOrDefault(c => c.DefinitionId == CampusWeekDeck.IdPrefix + "after_class");
            if (review != null)
            {
                bool used = final.Events.Any(e => e.Kind == "Move" && e.Source == review.InstanceId && e.Reason == "PlayStarted");
                preparation.Add(used ? "用到了答疑学来的《课后复盘》" : "带了《课后复盘》，本场未打出");
            }

            string Delta(PlayerStatKey key)
            {
                int change = plan.StatChanges.FirstOrDefault(s => s.Stat == key).Delta;
                return MapInteractionPromptFormatter.FormatStatName(key) + (change == 0 ? "不变" : " " + Signed(change));
            }
            return $"得分 {final.Progress} / {final.Definition.Target} · 第 {final.Turn} 回合：{submission}\n"
                + "应用题：" + tactic + "\n"
                + "备考：" + (preparation.Count == 0 ? "本场没有额外起手或复盘牌。" : string.Join("；", preparation) + "。") + "\n"
                + "生活结算：" + Delta(PlayerStatKey.Pressure) + " · " + Delta(PlayerStatKey.Confidence) + "\n"
                + "放学后可到教室黑板复盘，也可以安排别的活动。";
        }
        public static string Effects(IEnumerable<BattleEffect> effects)=>string.Join("；",effects.Select(Effect));
        private static string Effect(BattleEffect e)
        {
            switch(e.Kind)
            {
                case BattleEffectKind.Progress:return "进度 "+Signed(e.Amount);
                case BattleEffectKind.Block:return "格挡 +"+e.Amount;
                case BattleEffectKind.Draw:return "抽牌 "+e.Amount;
                case BattleEffectKind.Energy:return "行动能量 +"+e.Amount;
                case BattleEffectKind.Damage:return "耐力伤害 "+e.Amount;
                case BattleEffectKind.Focus:return "专注 +"+e.Amount+"（本场）";
                case BattleEffectKind.Distraction:return "分心：学习推进 ×"+Percent(e.Amount)+"，"+e.DurationTurns+" 回合";
                case BattleEffectKind.WeakDefense:return "脆弱防线：卡牌格挡 ×"+Percent(e.Amount)+"，"+e.DurationTurns+" 回合";
                case BattleEffectKind.LegacyStat:return MapInteractionPromptFormatter.FormatStatName(e.Stat)+" "+Signed(e.Amount);
                default:return "不支持";
            }
        }
        private static string Signed(int value)=>value>=0?"+"+value:value.ToString();
        private static string Percent(int points)=>(points/100m).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static string StatusName(BattleStatusKind kind)=>kind==BattleStatusKind.Focus?"专注":kind==BattleStatusKind.Distraction?"分心":"脆弱防线";
        public static string Status(BattleStatus status,int turn)
        {
            if(status.IsPersistent)return "专注 +"+status.Intensity+" · 本场";
            return StatusName(status.Kind)+" ×"+Percent(status.Intensity)+" · "+status.RemainingTurns(turn)+" 回合"
                +(turn<status.ActiveFromPlayerTurn?"（下回合起）":"");
        }
        public static string StatusDetail(BattleStatus status,int turn)
            =>Status(status,turn)+"\n"+(status.IsPersistent?"每个学习卡推进效果先加专注，再应用分心倍率，最后向下取整。战斗结束移除。"
                :(status.Kind==BattleStatusKind.Distraction?"只修正学习卡的非负推进效果。":"只修正卡牌获得的格挡。")
                +"同名取较强削弱，并延长至较晚到期回合。\n有效玩家回合："+status.ActiveFromPlayerTurn+"—"+status.ExpiresAfterPlayerTurn+"；末尾移除。");
        public static string Failure(BattleFailure failure)
        {
            switch(failure)
            {
                case BattleFailure.None:return "";
                case BattleFailure.InsufficientEnergy:return "行动能量不足";
                case BattleFailure.InvalidTarget:return "请拖到正确目标";
                case BattleFailure.StaleInput:return "手牌状态已更新，请重新操作";
                case BattleFailure.AlreadyHandled:return "该操作已经处理";
                case BattleFailure.WrongSession:
                case BattleFailure.WrongBattle:return "战斗会话已失效";
                case BattleFailure.ExecutionFault:return "规则执行异常，已停止战斗";
                case BattleFailure.CardNotInHand:return "这张牌已不在手牌中";
                default:return "当前无法操作："+failure;
            }
        }
    }
}
