using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>A two-turn real battle, with a loan copy of the selected study group. No persistent deck writes.</summary>
    public static class CampusWeekPractice
    {
        public const string Id="campus_week_wednesday_review";
        public const int FirstGoal=6, SecondGoal=10, QuestionCount=2, QuickGoal=14;
        public const string ShelfTag="week_practice_shelf_loan";
        public const string SolvedWithClip="campus_week_v2_practice_solved_with_clip";
        // Disable for a quick-only build. An already-open engine keeps its frozen rule and can still settle.
        public static bool SplitEnabled { get; set; } = true;
        public const string Done="campus_week_v2_practice_done";
        public const string Passed="campus_week_v2_practice_passed";
        public const string Peer="campus_week_v2_practice_peer";
        public const string Board="campus_week_v2_practice_board";
        public static bool IsMatch(GameSessionState s,ChallengeData challenge) =>
            CampusWeekV2.IsActive(s) && challenge!=null && !challenge.isBoss && challenge.challengeId==Id;
        // The desk, the offer and the settlement must describe the same person (or empty seat).
        public static bool BoardOnly(GameSessionState s) =>
            s==null || !s.HasStoryFlag(CampusWeekSocial.Met) || CampusWeekSocial.Unrepaired(s);
        public static bool Available(GameSessionState s) => CampusWeekV2.IsFreeBlock(s)
            && CampusWeekV2.Day(s)==3 && CampusWeekV2.Moment(s)==TimePeriod.Afternoon && !s.HasStoryFlag(Done);
        static bool ValidLoan(GameSessionState s,IList<CardData> cards,out string why)
        {
            var ids=cards?.Select(c=>c==null?null:c.cardId).ToArray();
            if(!CampusWeekDeck.Validate(s,ids,out why))return false;
            var equipped=CampusWeekDeck.LearningCards(s);
            if(equipped.Count==CampusWeekDeck.Size && ids.Except(equipped.Select(c=>c.cardId)).Count()<=1)return true;
            why="复习角只能从当前学习组临时换一张牌。";return false;
        }

        public static bool CanEnter(GameSessionState s,ChallengeData challenge) =>
            Available(s) && !s.BattleFlow.BlocksSave && IsMatch(s,challenge)
            && challenge.hideFlags==HideFlags.HideAndDontSave && (!challenge.splitPractice || SplitEnabled)
            && ValidLoan(s,challenge.loanDeck,out _);

        public static ChallengeData Create(GameSessionState s,IList<CardData> cards,bool split=false)
        {
            if(!Available(s) || s.BattleFlow.BlocksSave) throw new InvalidOperationException("复习角只在周三放学开放一次。");
            if(!ValidLoan(s,cards,out var why)) throw new InvalidOperationException(why);
            split=split && SplitEnabled;
            var a=ScriptableObject.CreateInstance<ChallengeData>();
            a.hideFlags=HideFlags.HideAndDontSave;
            a.challengeId=Id; a.splitPractice=split; a.isBoss=false; a.useMathExamRules=false;
            a.displayName=split?"复习角 · 分两步讲":"复习角 · 速答两题";
            a.description=split?"第一题做到 6，可以夹一张牌带到第二题。第二题从 0 做到 10。两题都完成才加数学。":
                "两回合，每回合两点行动，抽三张；累计推进十四就完成。只使用卡的推进与抽牌。";
            a.battleRulesVersion=BattleRulesVersion.Unified; a.unifiedHandLimit=6;
            a.maxTurns=2; a.startingEnergy=2; a.startingHandSize=3; a.targetProgress=split?QuestionCount:QuickGoal;
            a.intentMode=BattleIntentMode.ByTurn;
            // A quiet turn has no damage or exam statuses; no dependence on the Friday exam asset.
            a.fallbackIntent=MakeWait();
            a.intents=new List<ChallengeIntentData>(); a.victoryCardChoice=false;
            a.loanDeck=new List<CardData>();
            try
            {
                foreach(var selected in cards)
                {
                    var owned=CampusWeekDeck.Owned(s,selected.cardId);
                    var source=CampusWeekDeck.EffectiveCard(s,owned);
                    var card=UnityEngine.Object.Instantiate(source);
                    a.loanDeck.Add(card); // Keep ownership even if preparing a later effect fails.
                    card.hideFlags=HideFlags.HideAndDontSave;
                    card.effects=source.effects.Where(e=>e!=null && (e.effectType==CardEffectType.AddChallengeProgress ||
                        e.effectType==CardEffectType.DrawCards)).Select(e=>new CardEffectData{effectType=e.effectType,value=e.value}).ToList();
                    card.ignoresMathExamDistraction=false; card.mathExamProgressBonus=0; card.tags=new List<string>();
                    bool shelfMethod = CampusWeekBookShelf.ApplyToPracticeCopy(s, card);
                    if(card.effects.Count==0) card.targetType=CardTargetType.Self;
                    card.description=card.effects.Count==0?"本场只看推进与抽牌；此牌不会提高进度。":
                        "复习角："+string.Join("，",card.effects.Select(e=>(e.effectType==CardEffectType.DrawCards?"抽牌 ":"推进 ")+e.value))+"。";
                    if(shelfMethod)
                    {
                        card.tags.Add(ShelfTag);
                        card.description += "（书架整理法，仅本次借牌。）";
                    }
                }
                return a;
            }
            catch { Release(a);throw; }
        }
        // Supports the project's serialized intent record without sharing an exam asset with the temporary challenge.
        static ChallengeIntentData MakeWait()
        {
            var type=typeof(ChallengeIntentData);
            var record=typeof(ScriptableObject).IsAssignableFrom(type)
                ? (object)ScriptableObject.CreateInstance(type) : Activator.CreateInstance(type);
            if(record is ScriptableObject so)so.hideFlags=HideFlags.HideAndDontSave;
            var wait=(ChallengeIntentData)record;
            wait.intentId=Id+"_wait";wait.displayName="各自读题";wait.effects=new List<CardEffectData>(); return wait;
        }
        public static void Release(ChallengeData a)
        {
            if(a==null || a.challengeId!=Id || a.hideFlags!=HideFlags.HideAndDontSave)return;
            if(a.loanDeck!=null)foreach(var card in a.loanDeck)if(card!=null)Drop(card);
            if((object)a.fallbackIntent is ScriptableObject so)Drop(so);
            Drop(a);
        }
        static void Drop(UnityEngine.Object o)
        { if(Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

        // Called only on the settlement plan's isolated copy. The normal battle commit applies this once.
        public static bool TrySettle(GameSessionState copy,EngineBattleResult result,out string receipt)
        {
            var final=result?.Final;
            if(final==null || final.Definition.Id!=Id || final.Phase!=BattlePhase.Finished || result.Outcome==BattleOutcome.Faulted)
            {receipt="没有可提交的复习角记录。";return false;}
            if(!final.Definition.IsSplitPractice)return TrySettle(copy,final.Progress,out receipt);
            bool hit=final.SolvedQuestions==QuestionCount;
            if(final.Turn!=2 || hit!=(result.Outcome==BattleOutcome.Victory))
            {receipt="两页题本还没核对完，不扣行动。";return false;}
            // Merely selecting a card, previewing it, or playing a zero-progress card is not solving the next question with it.
            bool used=hit && final.UsedClip && final.ClippedInstanceId!=null &&
                final.Events.Any(e=>e.Kind=="Value" && e.Field=="Progress" && e.Source==final.ClippedInstanceId && e.After>e.Before);
            string scores="第一题 "+final.FirstProgress+"/"+FirstGoal+"，第二题 "+final.SecondProgress+"/"+SecondGoal+"。";
            return Settle(copy,hit,used,scores,out receipt);
        }

        public static bool TrySettle(GameSessionState copy,int progress,out string receipt) =>
            Settle(copy,progress>=QuickGoal,false,null,out receipt);

        static bool Settle(GameSessionState copy,bool hit,bool used,string scores,out string receipt)
        {
            if(!Available(copy)){receipt="本时段已经结束，本次练习不会再次结算。";return false;}
            bool board=BoardOnly(copy);
            int energy=copy.playerState.energy, pressure=copy.playerState.pressure, math=copy.playerState.math;
            int stress=energy<25?4:1;
            if(!CampusWeekV2.TryUseBlock(copy,3,TimePeriod.Afternoon,s=>{
                s.playerState.AddStat(PlayerStatKey.Energy,-10);s.playerState.AddStat(PlayerStatKey.Pressure,stress);
                if(hit){s.playerState.AddStat(PlayerStatKey.Math,1);s.SetStoryFlag(Passed);}
                if(used)s.SetStoryFlag(SolvedWithClip);
                s.SetStoryFlag(Done);s.SetStoryFlag(board?Board:Peer);
            },out receipt))return false;
            string outcome=hit?"两题完成，数学 +"+(copy.playerState.math-math)+"。":
                scores==null?"还差一点，下次先读清要问什么。":"没能两题都完成，数学不变。";
            string note=board?"我在黑板旁给下一位同学留了步骤。":"阿禾把这次的做法记在了纸边。";
            receipt=scores+outcome+" 精力 −"+(energy-copy.playerState.energy)+"，压力 +"+(copy.playerState.pressure-pressure)+
                "。"+note+" 晚间仍可安排一件事。";
            return true;
        }
    }
}
