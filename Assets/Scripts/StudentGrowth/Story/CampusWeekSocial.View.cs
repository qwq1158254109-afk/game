using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public static partial class CampusWeekSocial
    {
        [Serializable] public sealed class SceneText { public string id,title,body; }
        [Serializable] private sealed class SceneTextList { public SceneText[] rows; }
        static SceneTextList copy;
        public static SceneText ReadScene(string id)
        {
            if(copy==null)
            {
                var source=Resources.Load<TextAsset>("StudentGrowth/Dialogue/Story/week_v2_peer");
                if(source!=null) copy=JsonUtility.FromJson<SceneTextList>(source.text);
            }
            if(copy?.rows!=null)foreach(var row in copy.rows)if(row.id==id)return row;
            throw new InvalidOperationException("首周同桌对白缺失："+id);
        }
        sealed class Pick
        {
            internal string label; internal Action run;
            public Pick(string label,Action run) { this.label=label; this.run=run; }
        }
        static void Open(string title,string body,params Pick[] options) =>
            Present(title,body,null,null,options);

        // Only authored conversations get a speaker. A desk, a warning or a receipt is not an NPC.
        static void Present(string title,string body,string speaker,Sprite portrait,params Pick[] options) =>
            PresentWithListener(title,body,speaker,portrait,null,options);

        static void PresentWithListener(string title,string body,string speaker,Sprite portrait,Sprite listener,params Pick[] options)
        {
            var runtime=GameApplicationRuntime.CurrentRuntimeSessionId;
            var map=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            var host=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var session=host!=null?host.sessionState:null;
            var rows=new List<EventChoiceData>();
            foreach(var p in options) rows.Add(new EventChoiceData{choiceText=p.label});
            MapEventChoiceView.Ensure().Open(title,body,rows,chosen=>{
                if(runtime!=GameApplicationRuntime.CurrentRuntimeSessionId || map!=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle) return;
                if(host==null || session==null || !ReferenceEquals(host.sessionState,session))return;
                int k=rows.IndexOf(chosen);
                if(k<0 || options[k].run==null)return;
                int day=CampusWeekV2.Day(session),flags=session.storyFlags.Count;
                var when=CampusWeekV2.Moment(session);
                options[k].run.Invoke();
                bool moved=day!=CampusWeekV2.Day(session)||when!=CampusWeekV2.Moment(session);
                if(moved || flags!=session.storyFlags.Count)
                {
                    if(moved)host.timeActionController?.NotifyCampusChange(day,when);
                    host.RefreshHud();
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(session);
                }
            },null,"学校 · 左前排课桌",speaker,portrait,listener);
        }
        static void ShowReceipt(string title,string body) =>
            Open(title,body,new Pick("收好",null));
        static void OpenScene(string id,params Pick[] options)
        {
            var copy=ReadScene(id);Present(copy.title,copy.body,"阿禾",null,options);
        }
        public static bool CanHelpAtDesk(GameSessionState s) =>
            At(s,1,TimePeriod.Morning) && !s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && !s.HasStoryFlag(Met);
        internal static bool CanGreet(GameSessionState s) =>
            At(s,1,TimePeriod.Morning) && s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && !s.HasStoryFlag(Met);
        public static bool CanInviteAtDesk(GameSessionState s) =>
            At(s,2,TimePeriod.Morning) && s.HasStoryFlag(Met) && !Answered(s)
            && !s.HasStoryFlag(Kept) && !s.HasStoryFlag(Missed);

        public static bool TryOpenSchoolMoment(GameSessionState s,bool atSchool)
        {
            // The timetable is for class, not an automatic introduction or a forced invitation.
            if (s?.HasStoryFlag(CampusWeekIdentity.SchoolStart)==true) return false;
            return OpenAtSeat(s,atSchool);
        }

        static bool OpenAtSeat(GameSessionState s,bool atSchool)
        {
            if(!atSchool||!Active(s)||CampusWeekV2.Moment(s)!=TimePeriod.Morning)return false;
            if(MapEventChoiceView.Instance!=null&&MapEventChoiceView.Instance.IsOpen)return true;
            switch(CampusWeekV2.Day(s))
            {
                case 1:
                    if(s.HasStoryFlag(Met) || s.HasStoryFlag(CampusWeekIdentity.SchoolStart))return false;
                    var delivery=UnityEngine.Object.FindAnyObjectByType<CampusExerciseDelivery>();
                    if (delivery && delivery.AskBeforeClass(s)) return true;
                    OpenScene("mon",new Pick("指给他看",()=>Meet(s,false)),
                        new Pick("陪他走到讲桌（略过搬运）",()=>Meet(s,true)),
                        new Pick("先上课，不打招呼（精力 −8）",()=>{
                            if(CanHelpAtDesk(s))CampusWeekV2.TryAdvanceBlock(s,out _);
                        }));return true;
                case 2:
                    if(!CanInviteAtDesk(s))return false;
                    OpenScene("tue",new Pick("今天来",()=>AnswerInvite(s,InviteChoice.Today)),
                        new Pick("改到周四",()=>AnswerInvite(s,InviteChoice.ThursdayInstead)),
                        new Pick("这次先不了",()=>AnswerInvite(s,InviteChoice.Decline)));return true;
                case 3:
                    if(!s.HasStoryFlag(Met)||s.HasStoryFlag(WednesdaySeen))return false;
                    string wed=WednesdayPaper(s)?"wed_paper":Unrepaired(s)?"wed_miss":"wed_quiet";
                    OpenBreakWithReading(wed,s,WednesdaySeen,3);return true;
                case 4:
                    if(!s.HasStoryFlag(Met)||s.HasStoryFlag(ThursdaySeen))return false;
                    string thu=s.HasStoryFlag(Kept)?"thu_kept":Unrepaired(s)?"thu_repair":s.HasStoryFlag(Thursday)?"thu_wait":"thu_normal";
                    OpenBreakWithReading(thu,s,ThursdaySeen,4,CampusEncounterRoute.AheFollowup(s));return true;
                default:return false;
            }
        }
        // Bind only in new saves, before FullscreenMapSceneController collects the map's actual interaction array.
        // This adds a reachable anchor on existing furniture; does not paint a new character or alter the scene asset.
        public static void InstallSeat(GameSessionState s,GameObject map)
        {
            if(!Active(s)||map==null||map.scene.name!="SchoolMapScene")return;
            // 到达周三教室的那个窗口就固定结果；再次进出不会换一张纸条。
            if(At(s,3,TimePeriod.Morning) && !s.HasStoryFlag(CampusWeekIdentity.SchoolStart)) WednesdayPaper(s);
            var desk=GameObject.Find("StudentDesk_R01_C01");
            if(desk==null||desk.scene!=map.scene)return;
            if(desk.GetComponentInChildren<MapInteractionTarget>())return;
            // The controller measures from the player's centre, not feet. A desk-centred
            // target was almost unreachable from the aisle and impossible from the back.
            var t=CampusExerciseDelivery.Target(desk.transform,"左前排 · 阿禾的课桌",.65f,SeatId,1.65f,1);
            // 若现场真实 NpcData 字段已核验并生成了可选实体，沿用原有 NPC 绑定。没头像也可正常交谈。
            t.npc=Resources.Load<NpcData>("StudentGrowth/Dialogue/Story/week_v2_ahe");
            t.promptText=CanGreet(s) ? "按 E：和窗边的同桌打个招呼" : "看看同桌的课桌";
            // Legacy saves retain the stack and its carry target. Neither is built in a school start.
            if (s.HasStoryFlag(CampusWeekIdentity.SchoolStart)) return;
            var podium=GameObject.Find("TeacherPodium");
            var marker=desk.transform.Find("阿禾画本");
            if (podium && podium.scene==map.scene && marker && marker.TryGetComponent(out SpriteRenderer renderer)
                && map.TryGetComponent(out FullscreenMapSceneController host))
                t.gameObject.AddComponent<CampusExerciseDelivery>().Bind(host,t,podium.transform,renderer);
        }
        static void OpenWindow(GameSessionState s,MapInteractionTarget target,int day)
        {
            var host=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var runtime=GameApplicationRuntime.CurrentRuntimeSessionId;
            bool Here() => target!=null && target.isActiveAndEnabled && target.interactionId==SeatId &&
                target.gameObject.scene==scene && scene.name=="SchoolMapScene" &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene()==scene &&
                !SceneTransitionManager.HasActiveTransition && host!=null && host.gameObject.scene==scene &&
                ReferenceEquals(host.sessionState,s) && ReferenceEquals(GameBootstrapper.SharedSession,s) &&
                runtime==GameApplicationRuntime.CurrentRuntimeSessionId;
            if(!Here() || CampusWeekV2.Day(s)!=day)return;
            var draft=CampusWeekSketch.Begin(s);
            if(draft==null) { ShowReceipt("约定","这个放学时段已不能赴约。");return; }

            void Finish(bool quick,Action close)
            {
                if(!Here()) { close?.Invoke();return; }
                int prior=DrawingProgress(s);
                bool first=CampusWeekDeck.Owned(s,CampusWeekDeck.IdPrefix+"sketch")==null;
                bool ok=draft.TryFinish(s,quick,out string message);
                close?.Invoke();
                if(!ok) { ShowReceipt("约定",message);return; }
                // A deferred response arrives after Open() returned. The direct fallback is still
                // inside its original callback, which sends the clock notification and save itself.
                if(close!=null)
                {
                    host.timeActionController?.NotifyCampusChange(day,TimePeriod.Afternoon);
                    host.RefreshHud();
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
                }
                ShowReceipt("两支铅笔",CampusWeekSketch.Reply(CampusWeekSketch.Result(s))+
                    "\n绘画 +"+(DrawingProgress(s)-prior)+"；记下守约。收藏《共同留白》"+(first?"与《一笔一画》":"")+"。");
                CampusWeekSketchArt.AttachMemory(MapEventChoiceView.Instance,s);
            }
#if CAMPUS_WEEK_CLASSIC_SKETCH
            Finish(true,null);
#else
            string cost=s.playerState.energy<25?"精力 −8，压力不变":"精力 −8，压力 −3";
            if(!CampusWeekSketchView.Open(draft,cost,Finish))
                host.promptView?.ShowMessage("画本没能摊开。稍后再试，放学时间仍在。");
#endif
        }

        public static bool TryOpenSeat(GameSessionState s,MapInteractionTarget target)
        {
            if(!Active(s)||target==null||target.gameObject.scene.name!="SchoolMapScene")return false;
            if (target.interactionId == CampusExerciseDelivery.PodiumId)
            {
                var delivery = UnityEngine.Object.FindAnyObjectByType<CampusExerciseDelivery>();
                return delivery && delivery.TryHandle(s,target);
            }
            if(target.interactionId!=SeatId)return false;
            if (target.TryGetComponent(out CampusExerciseDelivery books) && books.TryHandle(s,target))return true;
            if (CanGreet(s))
            {
                var map=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
                if (!map || !map.playerController || map.gameObject.scene != target.gameObject.scene ||
                    !ReferenceEquals(map.sessionState,s) || !ReferenceEquals(s,GameBootstrapper.SharedSession) ||
                    SceneTransitionManager.HasActiveTransition || GameplayInputGate.IsBlocked || s.BattleFlow.BlocksSave ||
                    !target.CanSelect(map.playerController.transform.position,map.playerController.FacingDirection)) return true;
                if (Meet(s,false))
                {
                    map.RefreshHud();
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
                    // The closed sketchbook belongs to this greeting only. A missing sprite keeps the text-only flow.
                    var greeting = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/AheSchoolGreeting");
                    var playerPortrait = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/XiaomanDialogue");
                    PresentWithListener("窗边的同桌","「你也坐这儿？我叫阿禾。」\n她合上画本，给你腾出半张桌子。",
                        "阿禾",greeting,playerPortrait,new Pick("收好",null));
                }
                return true;
            }
            if(OpenAtSeat(s,true))return true;
            int d=CampusWeekV2.Day(s);var time=CampusWeekV2.Moment(s);
            bool inAfternoon=time==TimePeriod.Afternoon;
            bool boardOnly=d==3 && inAfternoon && CampusWeekPractice.BoardOnly(s);
            bool available=s.HasStoryFlag(Met)&&!boardOnly&&(time==TimePeriod.Morning || (inAfternoon&&d>=2&&d<=4));
            var opts=new List<Pick>();
            string details=available?JournalLine(s):!s.HasStoryFlag(Met)?"蓝色的画本合在桌角，名字写在封底。"
                :CampusWeekSketch.Result(s)!=CampusWeekSketch.Part.None?"阿禾已经离开了座位，折好的画纸还压在本子上。"
                :"阿禾已经离开了座位，画本合在桌角。";
            if(available && d==4 && inAfternoon && !s.HasStoryFlag(ThursdaySeen))
            {
                string echo=CampusEncounterRoute.AheFollowup(s);
                if(echo.Length>0)opts.Add(new Pick("听阿禾说说昨天",()=>
                    OpenBreakWithReading("thu_normal",s,ThursdaySeen,4,echo)));
            }
            if(DueNow(s))details="两支铅笔一左一右，画本摊在桌角。阿禾把靠你的那支推了过来。";
            if(s.HasStoryFlag(Kept))
                opts.Add(new Pick("翻开我们那半张画",()=>CampusWeekSketchView.Revisit(s,available)));
            if(CampusEncounterRoute.PeerDue(s))
            {
                details="有人说阿禾没还书。她捏着一张还书条，想开口。";
                opts.Insert(0,new Pick(CampusEncounterRoute.PeerLabel+"（用这次放学，退出不扣）",
                    ()=>CampusEncounterRoute.OpenPeer(s,target)));
            }
            else if(!CampusEncounterRoute.Pilot(s) && d==3 && inAfternoon && s.HasStoryFlag(Met))
            {
                if(s.HasStoryFlag(CampusWeekPractice.Peer) || s.HasStoryFlag(CampusWeekPractice.Board))
                    details+="\n今天的两道题已经做过了。";
                else details+=boardOnly?"\n黑板边标着「复习角」：校园日程里可选择「试两道题」，不必等阿禾。"
                    :"\n阿禾拍了拍旁边的空椅子：「交图前，试两道题？」打开校园日程，选「复习角：试两道题」。不做也没有关系。";
            }
            bool spring=s.HasStoryFlag(CampusWeekIdentity.SchoolStart);
            if(inAfternoon)details+=spring
                ? (CampusWeekLife.SketchedToday(s)?"\n今天的速写已经画好了。":"\n速写不推进时间。")
                    +(DueNow(s)?"一起画完树影就到晚间，精力 −8。":"")
                : "\n放学只有一次行动。"+(s.playerState.energy<25?"现在很累：绘画 +1，精力 −8，压力不变。":"绘画：精力 −8，压力 −3。");
            if(DueNow(s))opts.Add(new Pick("坐下，一起画完树影",()=>OpenWindow(s,target,d)));
            if(At(s,4,TimePeriod.Afternoon)&&Unrepaired(s))
                opts.Add(new Pick("说说上次没来的事",()=>{
                    bool ok=TryRepair(s,out string msg);
                    ShowReceipt(ok?ReadScene("repair").title:"约定",ok?ReadScene("repair").body+"\n消耗放学时段、精力 −4；保留过去的记录。":msg);
                }));
            if(inAfternoon && spring && !CampusWeekLife.SketchedToday(s))
                opts.Add(new Pick(CampusWeekLife.SketchChoice(s,"SchoolMapScene"),()=>{
                    CampusWeekLife.TrySketch(s,d,"SchoolMapScene",out string msg);
                    ShowReceipt("画角",msg);
                }));
            if(inAfternoon && !spring)opts.Add(new Pick("自己画一页",()=>{
                Action draw=()=>{
                    int prev=DrawingProgress(s);bool first=DrawingCount(s)==0;
                    bool ok=CampusWeekV2.TryUseBlock(s,d,time,ApplyDrawing,out string msg);
                    ShowReceipt("画角",ok?ReadScene("draw").body+"\n绘画 +"+(DrawingProgress(s)-prev)+(first?"，收藏《一笔一画》。":"。"):msg);
                };
                string warning=ConflictWarning(s);
                if(warning.Length>0)Open("要把这个时段用在别处吗？",warning,new Pick("还是自己画",draw),new Pick("回到课桌",()=>TryOpenSeat(s,target)));
                else draw();
            }));
            if(available)opts.Add(new Pick("送出背包里的书签",()=>{
                CampusWeekEconomy.TryGiftBookmark(s,CampusWeekV2.Day(s)==d&&CampusWeekV2.Moment(s)==time,Unrepaired(s),out string msg);
                ShowReceipt("书签",msg);
            }));
            var reading=ReadingButton(s); if(reading!=null) opts.Add(reading);
            opts.Add(new Pick("离开课桌",null));
            Open("阿禾的课桌",details,opts.ToArray());
            CampusWeekSketchArt.AttachMemory(MapEventChoiceView.Instance,s);
            return true;
        }
    }
}
