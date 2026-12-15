using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    /// <summary>Only the setup chooser is special. Playing cards and ending turns use the existing BattleView.</summary>
    public static class CampusWeekPracticeView
    {

        public static void AddOption(GameSessionState s,string scene,Action<string,Action> option,Action<string> updated)
        {
            if(scene!="SchoolMapScene" || !CampusWeekPractice.Available(s)) return;
            option("复习角：试两道题",()=>{
                var map=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
                if(map==null || map.sessionState!=s || map.gameObject.scene.name!="SchoolMapScene")return;
                Offer(s,map);
            });
        }

        struct Choice { public string label; public Action run; public Choice(string l,Action a){label=l;run=a;} }
        static void Offer(GameSessionState s,FullscreenMapSceneController map)
        {
            var runtime=GameApplicationRuntime.CurrentRuntimeSessionId;
            int scene=map.gameObject.scene.handle;
            bool Current()=> map!=null && map.sessionState==s && GameBootstrapper.SharedSession==s &&
                GameApplicationRuntime.CurrentRuntimeSessionId==runtime && SceneManager.GetActiveScene().handle==scene &&
                CampusWeekPractice.Available(s) && !s.BattleFlow.BlocksSave;
            string title=CampusWeekPractice.BoardOnly(s)?"黑板旁的复习角":"复习角 · 阿禾的两道题";
            void Modal(string body,params Choice[] options)
            {
                if(!Current()) return;
                var rows=options.Select(x=>new EventChoiceData{choiceText=x.label}).ToList();
                MapEventChoiceView.Ensure().Open(title,body,rows,picked=>{
                    int ix=rows.IndexOf(picked); if(ix>=0 && Current())options[ix].run?.Invoke();
                },null,"教室 · 周三放学");
            }
            void Start(List<CardData> cards,bool split)
            {
                ChallengeData live=null;
                try
                {
                    if(!Current())return;
                    if(split && !CampusWeekPractice.SplitEnabled){Intro();return;}
                    live=CampusWeekPractice.Create(s,cards,split);
                    bool ok=s.BattleFlow.Start(Guid.NewGuid().ToString("N"),live,null,map.stageController,
                        map.timeActionController,map.challengeController,BattleReturnContext.Capture(),(uint)UnityEngine.Random.Range(1,int.MaxValue),out string error);
                    if(ok || s.BattleFlow.BlocksSave) CampusWeekPracticeLease.HoldUntilExit(s,live);
                    else CampusWeekPractice.Release(live);
                    live=null; if(!ok)map.promptView?.ShowMessage(error);
                }
                catch(Exception ex)
                {
                    if(live!=null) { if(s.BattleFlow.BlocksSave) CampusWeekPracticeLease.HoldUntilExit(s,live); else CampusWeekPractice.Release(live); }
                    map.promptView?.ShowMessage("未能开启复习角："+ex.Message);
                }
            }
            var baseGroup=CampusWeekDeck.LearningCards(s);
            var optionsToSwap=new List<List<CardData>>();
            var captions=new List<string>();
            foreach(var incoming in s.deckState.masterDeck.Where(CampusWeekDeck.Eligible))
            {
                if(baseGroup.Any(c=>c.cardId==incoming.cardId))continue;
                foreach(var outgoing in baseGroup)
                    if(CampusWeekDeck.TryPreviewSwap(s,outgoing.cardId,incoming.cardId,out var proposed,out _))
                    {optionsToSwap.Add(proposed);captions.Add("《"+outgoing.displayName+"》 → 《"+incoming.displayName+"》");}
            }
            void ChooseMode(List<CardData> cards,string group,bool borrowed,params Choice[] other)
            {
                string invitation=CampusWeekPractice.BoardOnly(s)?"黑板边留着两道题。把步骤写给下一位同学吧。":"阿禾递来题本：「只写答案，还是把步骤也讲给我听？」";
                string rules="速答：两回合累计 "+CampusWeekPractice.QuickGoal+"。";
                string quick=borrowed?"速答两题 · 用这一组开始":"速答两题 · 用当前套牌开始";
                var choices=new List<Choice>{new Choice(quick,()=>Start(cards,false))};
                if(CampusWeekPractice.SplitEnabled)
                {
                    rules+="讲题：第一题到 "+CampusWeekPractice.FirstGoal+" 可夹一张，第二题从 0 做到 "+CampusWeekPractice.SecondGoal+"。";
                    choices.Add(new Choice(borrowed?"分两步讲 · 用这一组":"分两步讲 · 用当前套牌",()=>Start(cards,true)));
                }
                choices.AddRange(other);
                choices.Add(new Choice("今天先不了",null));
                string cost="占一次放学，精力 −10、压力 +"+(s.playerState.energy<25?4:1)+"；两题完成，数学 +1。";
                Modal(invitation+"\n"+rules+"\n每回合 2 点行动，起手 3 张。取消不耗时。\n"+cost+"\n"+group,choices.ToArray());
            }
            void Candidate(int n)
            {
                ChooseMode(optionsToSwap[n],"仅本场："+captions[n]+"　"+(n+1)+"/"+captions.Count,
                    true,new Choice("下一种替换",()=>Candidate((n+1)%captions.Count)),
                    new Choice("返回，不换",Intro));
            }
            void Intro()
            {
                string group="当前学习组："+string.Join("、",baseGroup.Select(c=>c.displayName))+"。";
                ChooseMode(baseGroup,group,false,optionsToSwap.Count>0
                    ?new[]{new Choice("看看临时替换",()=>Candidate(0))}:Array.Empty<Choice>());
            }
            Intro();
        }
    }
}
