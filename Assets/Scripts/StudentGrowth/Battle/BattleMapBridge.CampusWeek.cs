using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
namespace StudentGrowth
{
    public sealed partial class BattleMapBridge
    {
        private UnityAction openCampusSchedule;

        private void UpdateCampusSchedule()
        {
            var hud = map?.hudView?.prototypeHud;
            if (hud == null) return;

            var state = map.sessionState;
            bool visible = CampusWeekV2.IsActive(state) && state.HasStoryFlag(CampusWeekV2.Prologue)
                && !state.BattleFlow.BlocksSave;
            openCampusSchedule ??= OpenCampusWeekAction;
            hud.SetCampusScheduleControl(visible, visible && !GameplayInputGate.IsBlocked, openCampusSchedule);
        }

        public void OpenCampusWeekAction()
        {
            var s=map?.sessionState;
            if(!CampusWeekV2.IsActive(s)||!s.HasStoryFlag(CampusWeekV2.Prologue)||s.BattleFlow.BlocksSave||GameplayInputGate.IsBlocked)return;
            string scene=map.gameObject.scene.name;
            bool school=scene=="SchoolMapScene", home=scene.StartsWith("Home",StringComparison.Ordinal);
            int day=CampusWeekV2.Day(s); var phase=CampusWeekV2.Moment(s);
            bool spring=s.HasStoryFlag(CampusWeekIdentity.SchoolStart);
            var labels=new List<EventChoiceData>(); var actions=new List<Action>();
            void Option(string text,Action run) { labels.Add(new EventChoiceData{choiceText=text});actions.Add(run); }
            void Say(string msg){map.promptView?.ShowMessage(msg);}
            void Updated(string msg)
            {
                map.timeActionController?.NotifyCampusChange(day,phase); map.RefreshHud();
                GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s); Say(msg);
            }
            void Advance() { if(CampusWeekV2.TryAdvanceBlock(s,out string msg)) Updated(msg); else Say(msg); }
            void Spend(Action<GameSessionState> apply,string receipt)
            {
                if(CampusWeekV2.TryUseBlock(s,day,phase,apply,out string msg)) Updated(receipt+"　"+msg);else Say(msg);
            }
            var title=CampusWeekV2.Weekday(s)+" · "+CampusWeekV2.PhaseName(s);
            string body="";
            if(map.gameObject.scene.path==CampusYardLink.Yard)
            {
                body="天井可以随便逛，不占放学时间。\n可以从西廊回教室，或从校门离校。";
                Option("合上日程",()=>{});
            }
            else if(CampusWeekV2.IsComplete(s))
            { body=JournalText(s)+"\n"+CampusWeekJournal.Preview(s)+"（下周尚未开放）";Option("合上手账",()=>{}); }
            else if(CampusWeekV2.IsRecapDue(s))
            {
                if(!home){Say("回到家中，在校园日程写下本周最后一页。");return;}
                body=JournalText(s)+"\n妈妈："+CampusWeekJournal.MotherRecapLine(s);
                for(int i=0;i<CampusWeekV2.Intentions.Length;i++) {int choice=i;Option(CampusWeekV2.Intentions[i],()=>{
                    if(CampusWeekV2.TryFinishWeek(s,choice,out string msg)) Updated(msg); else Say(msg);});}
            }
            else if(phase==TimePeriod.Morning)
            {
                if(!school)
                {
                    Say(CampusSchoolWalk.IsAnnex(s,scene) ? CampusSchoolWalk.WayToClass(scene)+"，在教室打开日程。"
                        : day==5?(CampusEncounterRoute.Pilot(s)?"到教室参加小组展示。":"带上书包去学校，教室里有周五小测。"):"先沿上学路线到学校，在教室打开校园日程。");
                    return;
                }
                if(CampusWeekV2.IsExamDue(s)){StartBoss();return;}
                if(CampusWeekSocial.TryOpenSchoolMoment(s,true))return;
                bool showcase=CampusEncounterRoute.Pilot(s);
                if(showcase)
                    body=day==1?"张老师把一卷画纸放在窗台上。「周五，咱们把窗外的春天搬进教室。」\n"+
                        (spring?"放学后，在哪儿看到喜欢的景色，就翻开日程画下来。":"下课后，还能挑一件自己想做的事。")
                        :day==2?"风一吹，窗边的画纸翻了个面。原来画画的人把名字写在了背后。"
                        :day==3?"小组把画摊在桌上。两张小画都画着同一棵树，一张开了花，一张刚冒芽。"
                        :"明早就要展示了。主画卷在讲台旁，两张小画的名签还散在桌上。";
                else body=day==1?"张老师把六颗白珠、四颗蓝珠摆成两排：刚才问「一共」，这次问「多几颗」。要不要现在出牌试一题？不占放学行动。"
                    :day==2?"铃声响了。算式抄完后，课桌边的那张窗景还留着一块空白。放学的时间只够安排一件事。"
                    :day==3?"老师让大家留一行空白写自己的步骤。下午想试一试，可以回教室的复习角；不去也照常过周五。"
                    :"张老师在黑板右上角写了周五的小测时间。放学可以再问她一次题，晚上记得整理书包。";
                body+="\n固定课程精力 −8，不占放学行动。";
                if(!showcase && day==1 && !s.HasStoryFlag(CampusWeekMondayLesson.Done))
                    Option("上课并试一道题",()=>{ Advance(); StartCampusMondayLesson(s); });
                Option("上课并到放学",Advance);
            }
            else if(phase==TimePeriod.Night)
            {
                if(!home){Say("天黑了，回家就可以休息。");return;}
                body="书包放在门边。入夜恢复精力 22、压力 −3。";
                Option("睡觉，迎接明天",Advance);
            }
            else
            {
                string conflict=CampusWeekSocial.ConflictWarning(s);
                body=!spring ? "这个时段只能安排一件事。走路、读手账和取消选择都不耗时。"
                    : phase==TimePeriod.Afternoon
                        ? "走走看看、打招呼都不赶时间。选一件正式活动，或结束本时段，才会到晚间。"
                        : "吃饭聊天后仍能安排一件事。画画、练习或休息会进入夜晚。";
                if(spring && phase==TimePeriod.Afternoon && CampusWeekLife.SketchSubject(scene)!=null)
                {
                    if(CampusWeekLife.SketchedToday(s))body+="\n今天的速写画好了，放学时间还在。";
                    else
                    {
                        body+="\n随手速写每天一次，换个地方可以换风景。";
                        Option(CampusWeekLife.SketchChoice(s,scene),()=>{
                            if(CampusWeekLife.TrySketch(s,day,scene,out string note)) Updated(note);
                            else Say(note);
                        });
                    }
                }
                if(day==5 && phase==TimePeriod.Afternoon && home)
                    body+=spring?"\n想早点收尾，就在卧室休息，或结束本时段后写周记。"
                        :"\n放学后可以去书房画一页，或到卧室床边休息。也可直接结束放学，回家写周记。";
                if(!string.IsNullOrEmpty(conflict))body+="\n"+conflict;
                if(school && phase==TimePeriod.Afternoon && (day==1||day==4) && !s.HasStoryFlag("campus_week_v2_found_teacher"))
                    body+="\n想请教张老师，可到讲桌旁按互动键。";
                if(school && day==5 && !s.HasStoryFlag("campus_week_v2_found_board"))
                    body+=CampusEncounterRoute.Showcased(s)?"\n黑板边还有同学留的便签，走近按 E 看看。":"\n想到黑板前复盘，可以走近后按互动键。";
                if(scene=="HomeStudyRoomScene" && !s.HasStoryFlag("campus_week_v2_found_desk"))
                    body+=spring?"\n走到书桌按 E，晚间可以安排自习。":"\n走到书桌按互动键，第一次坐下来再安排习题。";
                bool tired=s.playerState.energy<25;
                if(school && phase==TimePeriod.Afternoon && (day==1||day==4) && s.HasStoryFlag("campus_week_v2_found_teacher") && !s.HasStoryFlag("campus_week_v2_teacher"))
                {
                    string receipt=tired?"精力 −10，压力 +2，数学 +1。":"精力 −10，压力 −1，数学 +2。";
                    Option((spring?"和张老师复盘分组记录（到晚间）：":CampusEncounterRoute.Pilot(s)?"和张老师聊聊分组记录：":"在讲桌答疑：")+receipt,()=>Spend(v=>{
                        v.playerState.AddStat(PlayerStatKey.Energy,-10);v.playerState.AddStat(PlayerStatKey.Pressure,tired?2:-1);
                        v.playerState.AddStat(PlayerStatKey.Math,tired?1:2);v.SetStoryFlag("campus_week_v2_teacher");CampusWeekDeck.LearnReview(v);
                    },receipt+" 记住了《课后复盘》。"));
                }
                if(scene=="HomeStudyRoomScene" && (phase==TimePeriod.Evening || (!spring && phase==TimePeriod.Afternoon)))
                    Option("自己画一页（精力 −8，压力 −3；疲劳时绘画成长减半、额外压力 +3）",
                        ()=>Spend(CampusWeekSocial.ApplyDrawing,"在纸上留下一页自己的画。"));
                if(scene=="HomeStudyRoomScene" && s.HasStoryFlag("campus_week_v2_found_desk") && phase==TimePeriod.Evening && day<5)
                {
                    void Desk(bool book)
                    {
                        int cost=Math.Max(0,14-CampusWeekEconomy.DeskEnergyDiscount(s,day));
                        int done=0;
                        for(int i=1;i<=4;i++) if(s.HasStoryFlag("campus_week_v2_desk_d"+i))done++;
                        int growth=done>=2?1:book?3:2, stress=tired?5:2;
                        if(tired) growth=Math.Max(1,growth/2);
                        string receipt="精力 −"+cost+"，压力 +"+stress+"，数学 +"+growth+"。";
                        Option((book?"用练习册分题练习：":"做书桌习题：")+receipt,()=>Spend(v=>{
                            bool newBook=book&&!v.HasStoryFlag("campus_week_v2_workbook_used");
                            if(book)v.SetStoryFlag("campus_week_v2_workbook_used");
                            v.SetStoryFlag("campus_week_v2_desk_d"+day);
                            v.playerState.AddStat(PlayerStatKey.Energy,-cost);v.playerState.AddStat(PlayerStatKey.Pressure,stress);
                            v.playerState.AddStat(PlayerStatKey.Math,growth);v.SetStoryFlag(PrimarySameNumbers.DeskTried);
                            CampusWeekDeck.PracticeMath(v,newBook?2:1);CampusWeekEconomy.MarkDeskUsed(v,day);
                        },CampusEncounterRoute.Pilot(s)?receipt:receipt+" 开考时将多抽一张牌。"));
                    }
                    Desk(false);if(CampusWeekEconomy.OwnsWorkbook(s))Desk(true);
                    if(CampusWeekPocketNote.CanWrite(s))
                        Option("留一页给明天：精力 −"+CampusWeekPocketNote.WritingCost(s,day)+"，数学 +1，做一张自写提示条。",()=>{
                            if(CampusWeekPocketNote.TryWrite(s,day,out string result)) Updated(result); else Say(result);
                        });
                }
                if(day==5 && school && phase==TimePeriod.Afternoon && s.HasStoryFlag(CampusWeekV2.QuizSettled)
                    && s.HasStoryFlag("campus_week_v2_found_board") && !s.HasStoryFlag("campus_week_deck_aftermath_done"))
                {
                    if(CampusEncounterRoute.Pilot(s))
                    {
                        if(s.HasStoryFlag(CampusWeekV2.UngradedQuiz) && s.HasStoryFlag(CampusEncounterRoute.Quiz+"settled"))
                        {
                            // Read the note freely. Recording a full review is still the Friday plan.
                            if(spring) body+="\n"+CampusEncounterRoute.BoardNote(s)+"\n只看不耗时，留下整理才算复盘。";
                            Option(spring?"在黑板前看笔记并整理（到晚间）":"在黑板前看笔记（用这次放学）",()=>Spend(v=>{
                                if(!v.HasStoryFlag(CampusWeekV2.UngradedQuiz) || v.HasStoryFlag(CampusWeekDeck.AftermathDone))
                                    throw new InvalidOperationException("笔记已经看过。");
                                v.SetStoryFlag(CampusWeekDeck.AftermathDone);
                                v.SetStoryFlag(CampusEncounterRoute.Quiz+"read_notes");
                            },CampusEncounterRoute.BoardNote(s)));
                        }
                    }
                    else
                    {
                    bool pass=CampusWeekV2.QuizScore(s)>=45;
                    void Review(string label,string id)=>Option(label,()=>Spend(v=>CampusWeekDeck.ClaimAftermath(v,pass,id),
                        "在黑板前，把今天用过的办法记进了手账。"));
                    Review(pass?"黑板复盘：帮助同学":"黑板复盘：错题重做",pass?"teach":"correct");
                    Review("黑板复盘：借阅笔记","notes");
                    }
                }
                if(school && !CampusEncounterRoute.Pilot(s) && CampusWeekMondayLesson.Available(s))
                    Option("放学前补试一道题",()=>StartCampusMondayLesson(s));
                if(!CampusEncounterRoute.Pilot(s))CampusWeekPracticeView.AddOption(s,scene,Option,Updated);
                else if(school && CampusEncounterRoute.PeerDue(s))body+="\n可以到左前排的课桌旁看看，也可以直接离开。";
                Option(spring && CampusWeekSocial.DueNow(s) ? "结束本时段（会错过阿禾的约定）" : "结束本时段",Advance);
            }
            MapEventChoiceView.Ensure().Open(title,body,labels,pick=>{
                int index=labels.IndexOf(pick);
                if(index<0||map==null||map.sessionState!=s||CampusWeekV2.Day(s)!=day||CampusWeekV2.Moment(s)!=phase||s.BattleFlow.BlocksSave)return;
                actions[index]();
            },()=>{},scene);
            if(CampusWeekV2.IsRecapDue(s)||CampusWeekV2.IsComplete(s))
                CampusWeekSketchArt.AttachMemory(MapEventChoiceView.Instance,s);
        }


        private void StartCampusMondayLesson(GameSessionState s)
        {
            if(map==null || map.sessionState!=s || map.gameObject.scene.name!="SchoolMapScene" ||
                !CampusWeekMondayLesson.Available(s) || s.BattleFlow.BlocksSave) return;
            ChallengeData challenge=null;
            try
            {
                challenge=CampusWeekMondayLesson.Create(s);
                bool opened=s.BattleFlow.Start(Guid.NewGuid().ToString("N"),challenge,null,map.stageController,
                    map.timeActionController,map.challengeController,BattleReturnContext.Capture(),
                    (uint)UnityEngine.Random.Range(1,int.MaxValue),out string error);
                if(opened || s.BattleFlow.BlocksSave) CampusWeekMondayLessonLease.HoldUntilExit(s,challenge);
                else CampusWeekMondayLesson.Release(challenge);
                challenge=null;
                if(!opened)map.promptView?.ShowMessage(error);
            }
            catch(Exception ex)
            {
                if(challenge!=null)
                {
                    if(s.BattleFlow.BlocksSave)CampusWeekMondayLessonLease.HoldUntilExit(s,challenge);
                    else CampusWeekMondayLesson.Release(challenge);
                }
                map.promptView?.ShowMessage("这道题没能打开，放学后可以再试。"+ex.Message);
            }
        }

        static string JournalText(GameSessionState s) => CampusWeekJournal.Page(s);
    }
}
