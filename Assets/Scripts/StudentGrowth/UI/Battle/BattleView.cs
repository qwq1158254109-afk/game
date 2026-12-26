using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    // A snapshot-only view. Costs, effects, terminal decisions and rewards belong to the controller/session.
    public sealed class BattleView : MonoBehaviour
    {
        private ChallengeController controller;
        private BattleSessionFlow flow;
        private BattleUIConfig config;
        private Canvas canvas;
        private RectTransform content,target;
        private readonly Dictionary<string,CardData> artwork=new Dictionary<string,CardData>();
        private readonly Color ink=new Color(.22f,.14f,.08f);
        private CampusStudyNavigation navigation;
        private CampusStudyPaper.BeadState lastBeads;
        private string message;
        public static BattleView Open(ChallengeController controller,BattleSessionFlow flow,IEnumerable<CardData> cards)
        {
            var go=new GameObject("BattleView",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var view=go.AddComponent<BattleView>();view.controller=controller;view.flow=flow;
            view.canvas=go.GetComponent<Canvas>();view.canvas.renderMode=RenderMode.ScreenSpaceOverlay;view.canvas.sortingOrder=180;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            go.AddComponent<SettingsCanvasFitView>();
            view.config=Resources.Load<BattleUIConfig>(BattleUIConfig.ResourcePath)??BattleUIConfig.CreateRuntimeDefault();
            foreach(var card in cards)view.artwork[card.cardId]=card;
            try{view.Refresh();return view;}catch{Destroy(go);throw;}
        }
        public void Refresh()
        {
            if(controller==null||controller.SandboxEngine==null)
            {
                if(content!=null && flow.BlocksSave)
                    foreach(var label in content.GetComponentsInChildren<Text>())if(label.name=="ResultDetail")label.text=flow.Failure;
                return;
            }
            navigation=null;
            if(content!=null){content.gameObject.SetActive(false);Destroy(content.gameObject);}
            var engine=controller.SandboxEngine;var state=engine.Snapshot();
            bool campusQuiz=state.Definition.IsClassroomQuiz && CampusWeekV2.IsActive(controller.sessionState);
            bool monday=state.Definition.Id==CampusWeekMondayLesson.Id;
            bool review=state.Definition.Id==CampusWeekPractice.Id;
            bool split=state.Definition.IsSplitPractice;
            bool relay=state.Definition.Id==GrowthRelayBattle.Id;
            bool campusStudy=monday||review||campusQuiz;
            bool hasNav=campusStudy||relay;
            content=Rect("BattleContent",transform,new Vector2(0,0),new Vector2(1920,1080));
            var backdrop=content.gameObject.AddComponent<Image>();backdrop.color=PrototypeUiKit.Deep;
            var header=Panel("Header",content,new Vector2(0,438),new Vector2(1770,140),"hud_notice_plate");
            var heading=Label("Title",header,state.Definition.Name,new Vector2(-541,17),new Vector2(600,58),38,PrototypeUiKit.Paper);
            heading.alignment=TextAnchor.MiddleLeft;
            Label("Turns",header,"回合 "+state.Turn+" / "+state.Definition.MaxTurns,
                new Vector2(-544,-38),new Vector2(344,32),22,PrototypeUiKit.PaperHi).alignment=TextAnchor.MiddleLeft;
            string scoreName=relay?"交棒把握":campusQuiz?"得分":"完成度";
            string score=scoreName+" "+state.Progress+" / "+state.Definition.Target;
            if (split) score=$"已完成 {state.SolvedQuestions} / {CampusWeekPractice.QuestionCount} 题";
            if (campusQuiz)
                Label("GradeMarkers",header,"达标 "+BattleSettlementPlan.MathExamPassMark(state.Definition.Target)
                    +"  ·  优秀 "+BattleSettlementPlan.MathExamExcellentMark(state.Definition.Target),
                    new Vector2(150,-35),new Vector2(440,30),20,PrototypeUiKit.PaperHi);
            Label("BattleProgress",header,score,new Vector2(151,16),new Vector2(440,54),34,PrototypeUiKit.Paper);
            Label("ActionSupply",header,"行动点 "+state.Energy,new Vector2(615,14),new Vector2(360,52),34,PrototypeUiKit.Paper);

            GameApplicationRuntime.BindBattleNotice(header);
            if(engine.Result!=null || flow.Phase==BattleFlowPhase.RecoveryRequired)
            {
                BuildResult(campusQuiz,engine.Result);
                var back=content.Find("BattleResult/Return")?.GetComponent<Button>();
                if(hasNav && back!=null)
                    navigation=new CampusStudyNavigation(content,back,new List<BattleCardView>(),new List<Button>(),null);
                return;
            }

            var player=Panel("Player",content,new Vector2(-559,154),new Vector2(610,308),"hud_tooltip_panel");
            var portraitSprite=GameArtAssetCatalog.TryGetPortraitSprite("player_pink");
            if(portraitSprite!=null)
            {
                var portrait=Rect("PlayerPortrait",player,new Vector2(-185,18),new Vector2(153,153)).gameObject.AddComponent<Image>();
                portrait.sprite=portraitSprite;portrait.preserveAspect=true;portrait.raycastTarget=false;
            }
            bool studyMatch=campusStudy || state.Definition.IsClassroomQuiz;
            string endurance=studyMatch?"专注":"耐力";
            string secondary=studyMatch?"压力 "+state.LegacyStats[PlayerStatKey.Pressure]
                :"长期精力 "+state.LegacyStats[PlayerStatKey.Energy]+" / "+state.LegacyStats[PlayerStatKey.MaxEnergy];
            Label("PlayerStats",player,endurance+" "+state.Hp+" / "+state.MaxHp,
                new Vector2(94,72),new Vector2(345,58),34,PrototypeUiKit.Deep).alignment=TextAnchor.MiddleLeft;
            Label("PlayerGuard",player,relay?"赛场手牌 · 不扣生活精力":"格挡 "+state.Block+"    ·    "+secondary,
                new Vector2(94,12),new Vector2(345,45),23,PrototypeUiKit.WoodDark).alignment=TextAnchor.MiddleLeft;

            target=Panel("BattleTarget",content,new Vector2(459,154),new Vector2(820,308),"hud_tooltip_panel");
            var predicted=engine.GetIntentPreview();
            bool finalTurn=state.Turn>=state.Definition.MaxTurns;
            int loss=Mathf.Max(0,state.Hp-predicted.Hp);
            if(monday)
            {
                var beads=new CampusStudyPaper.BeadState(state);
                CampusStudyDesk.Question(target,beads);
                CampusStudyDesk.Beads(target,state,lastBeads,false);
                lastBeads=beads;
            }
            else if(split) CampusStudyDesk.Questions(target,state);
            else if(relay)
            {
                Label("IntentTitle",target,"北直道 · 交棒线",new Vector2(0,102),new Vector2(730,44),26,PrototypeUiKit.WoodDark)
                    .alignment=TextAnchor.MiddleLeft;
                BuildRelayCue(target,state,false);
            }
            else
            {
                Label("IntentTitle",target,studyMatch?"这一回合":"本回合读题",new Vector2(0,102),new Vector2(730,44),26,PrototypeUiKit.WoodDark)
                    .alignment=TextAnchor.MiddleLeft;
                string intent=finalTurn?"这是最后一回合。可以继续出手中的牌，再提交当前结果。"
                    :(state.Intent?.Name??"等待")+(state.Intent==null?"":"\n"+BattlePresentationText.Effects(state.Intent.Effects));
                string quizCue=ClassroomQuizTactics.Cue(state);
                if(quizCue.Length>0) intent=quizCue;
                if(review) intent=$"两题速答：累计推进到 {state.Definition.Target} 即完成。\n"
                    +(finalTurn?"最后一次机会，交卷后回到教室。":"进度带到下回合，手里的牌会换掉。");
                var intentText=Label("Intent",target,intent,new Vector2(0,-4),new Vector2(730,146),24,PrototypeUiKit.Deep);
                intentText.alignment=TextAnchor.UpperLeft;
                intentText.horizontalOverflow=HorizontalWrapMode.Wrap;
            }

            string instruction=message??"点卡出牌，或把卡拖到题面；每张卡先看费用和本次效果。";
            if(campusStudy && message==null)
                instruction=monday?"读题再算，可以这回合写完；先稳住呼吸，下回合还能数。"
                    :"点击或拖动出牌。键盘左右选牌，上下切换操作，回车确认。";
            if(relay && message==null)instruction="先看队友的手有没有伸过线。点击卡牌，或用方向键和回车；出牌不走钟。";
            Label("Message",content,instruction,new Vector2(0,hasNav?-39:-61),new Vector2(1690,54),23,PrototypeUiKit.Paper)
                .alignment=TextAnchor.MiddleLeft;
            var preview=hasNav?Label("StudyPreview",content,"",new Vector2(0,-87),new Vector2(1690,42),22,PrototypeUiKit.Gold):null;
            if(preview!=null) preview.alignment=TextAnchor.MiddleLeft;
            string endEffect=finalTurn
                ? (campusQuiz?"按当前分数交卷":"按当前进度结算")
                : "结束后预计失去 "+loss+" 点"+endurance+(predicted.Hp<=0?"，并结束本场":"");
            if(monday && !finalTurn)
                endEffect=predicted.Hp<=0?$"专注将减 {loss}，珠子滚开，练习结束":"珠子稳住了，下回合接着数";
            if(review) endEffect=split?CampusStudyPaper.PageConsequence(state)
                :finalTurn?"按当前进度交卷":"进度保留，换一手牌";
            if(relay)endEffect="没有接稳便结束，本场由替补接手。";
            int row=state.CanClip?-147:-177;
            Label("TurnConsequence",content,endEffect,new Vector2(143,row),new Vector2(748,60),23,
                predicted.Hp<=0&&!finalTurn?PrototypeUiKit.Gold:PrototypeUiKit.PaperHi).alignment=TextAnchor.MiddleRight;
            string action=relay?"让替补接手":finalTurn?(studyMatch?"交卷":"结算"):split?"翻到第二题":"结束回合";
            var end=Button("EndTurn",action,content,new Vector2(715,row),new Vector2(300,state.CanClip?64:75),
                ()=>Handle(controller.EndEngineTurn(Request(state)),origin:state),26);
            Label("Piles",content,"抽牌 "+state.InPile(BattlePile.Draw).Count+"   ·   弃牌 "+state.InPile(BattlePile.Discard).Count
                +"   ·   消耗 "+state.InPile(BattlePile.Exhaust).Count,new Vector2(-613,row),new Vector2(500,55),21,
                PrototypeUiKit.PaperHi).alignment=TextAnchor.MiddleLeft;

            var hand=Rect("BattleHand",content,new Vector2(0,-375),new Vector2(1660,300));
            var drag=Rect("DragLayer",content,Vector2.zero,new Vector2(1920,1080));
            var tooltipRoot=Panel("Tooltip",content,Vector2.zero,new Vector2(380,250),"hud_tooltip_panel");
            var tooltipTitle=Label("TooltipTitle",tooltipRoot,"",new Vector2(0,86),new Vector2(335,44),23,PrototypeUiKit.Deep);
            var tooltipBody=Label("TooltipBody",tooltipRoot,"",new Vector2(0,-30),new Vector2(335,161),19,PrototypeUiKit.Deep);
            var tooltip=tooltipRoot.gameObject.AddComponent<BattleTooltipView>();tooltip.Initialize(tooltipRoot,tooltipTitle,tooltipBody,canvas,config);
            BuildStatuses(player,state,tooltip);
            // On the campus table, put previews in the reserved reading line instead of covering buttons.
            var layout=hand.gameObject.AddComponent<HandLayoutController>();layout.Initialize(hand,drag,canvas,config,hasNav?null:tooltip);
            layout.UseStudyTableLayout();
            layout.TryPlayDraggedCard=Play;
            var cards=new List<BattleCardView>();
            foreach(var card in state.InPile(BattlePile.Hand))
                cards.Add(CreateCard(hand,layout,artwork.TryGetValue(card.DefinitionId,out var art)?art:null,engine.GetCardPreview(card.InstanceId)));
            layout.RefreshLayout(true);
            if(!hasNav) return;
            var clips=new List<Button>();
            if(state.CanClip)
            {
                foreach(var card in cards)
                {
                    string id=card.InstanceId;
                    bool chosen=id==state.ClippedInstanceId;
                    string label=chosen?"解除夹牌":state.ClippedInstanceId==null?"夹到下页":"改夹这张";
                    var clip=Button("Clip_"+id,label,content,new Vector2(card.RectTransform.anchoredPosition.x,-214),
                        new Vector2(194,49),()=>Handle(controller.SelectPracticeClip(Request(state,chosen?null:id)),origin:state),21);
                    clips.Add(clip);
                }
            }
            navigation=new CampusStudyNavigation(content,end,cards,clips,preview);
        }

        private void LateUpdate()
        {
            if(navigation!=null && flow.IsCurrent && flow.BlocksSave && !GameApplicationRuntime.BlocksGameplayNavigation
                && !GameplayInputGate.IsHeldByOthers(flow)) navigation.RefreshFocus();
        }

        private void BuildResult(bool campusQuiz, EngineBattleResult engineResult)
        {
            var result = flow.Result;
            bool applied = result?.Consumption == BattleResultConsumption.Applied;
            var final = engineResult?.Final;
            bool monday = applied && final?.Definition.Id == CampusWeekMondayLesson.Id;
            bool review = applied && final?.Definition.Id == CampusWeekPractice.Id;
            var panel = Panel("BattleResult", content, new Vector2(0,-37), new Vector2(1440,monday?652:530), "hud_tooltip_panel");
            bool relay=final?.Definition.Id==GrowthRelayBattle.Id;
            bool fridayReceipt = applied && campusQuiz && engineResult != null && result.Plan != null;
            string title = applied
                ? StageProgression.ChallengeName(result.Challenge) + " · "
                    + (fridayReceipt ? CampusWeekV2.GradeLabel(result.FinalProgress) : ResultLabel(result))
                : "战斗恢复";
            if(applied && relay) title=result.Success?"正式接棒 · 棒在手里":"正式接棒 · 替补接手";
            if(review && final.Definition.IsSplitPractice)
                title = final.Definition.Name + $" · 完成 {final.SolvedQuestions} / {CampusWeekPractice.QuestionCount} 题";
            Label("ResultTitle", panel, title, new Vector2(0,monday?261:186), new Vector2(1250,60), 39, PrototypeUiKit.Ink)
                .alignment=TextAnchor.MiddleLeft;

            ChallengeData followUp = applied ? flow.FollowUpChallenge : null;
            string detail = fridayReceipt ? BattlePresentationText.CampusWeekQuizReceipt(engineResult,result.Plan)
                : applied && relay ? string.Join("\n",result.Plan.Rewards)+"\n结算本场 5 分钟。"
                : applied ? BuildReceipt(result,followUp) : flow.Failure ?? "正在结算……";
            if(monday)
            {
                CampusStudyDesk.Beads(panel,final,lastBeads,true);
                lastBeads=new CampusStudyPaper.BeadState(final);
                detail=lastBeads.Question+"\n"+detail;
            }
            if(review && result.Plan!=null)
            {
                // The actual settlement already names both scores and net life changes.
                detail=string.Join("\n",result.Plan.Rewards);
                string kept=CampusStudyPaper.ClipName(final);
                if(kept!=null) detail+=$"\n《{kept}》夹到第二页，"+(final.UsedClip?"已打出。":"没有打出。");
                string shelf=CampusStudyPaper.ShelfReceipt(final,artwork);
                if(shelf.Length>0) detail+="\n"+shelf;
                if(flow.Phase==BattleFlowPhase.RecoveryRequired) detail+="\n"+flow.Failure;
            }
            if (applied && relay) BuildRelayCue(panel,final,true);
            var receipt=Label("ResultDetail",panel,detail,new Vector2(applied&&relay?-190:0,monday?114:20),
                new Vector2(applied&&relay?870:1250,monday?186:236),25,PrototypeUiKit.Deep);
            if(monday) receipt.supportRichText=true;
            receipt.alignment=TextAnchor.UpperLeft;
            receipt.horizontalOverflow=HorizontalWrapMode.Wrap;
            if (applied)
            {
                bool offerChoice = result.Success && result.Challenge != null && result.Challenge.victoryCardChoice && !cardChoiceDone;
                if (offerChoice)
                {
                    Button("CardChoice", "选一张卡加入牌组", panel, new Vector2(0,-179), new Vector2(420,74),
                        () => OpenCardChoice(result.Challenge));
                }
                else
                {
                    string label = relay ? "回操场" : fridayReceipt ? "回教室 · 放学" :
                        followUp == null ? "返回地图" : "参加" + StageProgression.ChallengeName(followUp);
                    if (flow.Phase == BattleFlowPhase.RecoveryRequired)
                    {
                        label = "重试返回";
                    }

                    Button("Return", label, panel, new Vector2(0,monday?-234:-179), new Vector2(360,74), () =>
                    {
                        if (this != null && isActiveAndEnabled && flow.Result == result && !flow.TryReturn())
                        {
                            Refresh();
                        }
                    }, 22);
                }
            }
            else
            {
                Button("RetrySettlement","重试结算",panel,new Vector2(-210,-179),new Vector2(300,74),()=>{flow.RetrySettlement();Refresh();});
                Button("ExitFault","放弃未提交结果并返回",panel,new Vector2(200,-179),new Vector2(370,74),()=>{flow.ExitFault();Refresh();});
            }
        }

        private static string ResultLabel(BattleResultRecord result)
        {
            return result.Plan?.ExamGrade switch
            {
                MathExamGrade.Outstanding => "极好",
                MathExamGrade.Excellent => "优秀",
                MathExamGrade.Good => "良好",
                MathExamGrade.Partial => "部分完成",
                _ => result.Success ? "挑战完成" : "本次未通过"
            };
        }

        private string BuildReceipt(BattleResultRecord result, ChallengeData followUp)
        {
            var lines = new List<string>
            {
                "完成度 " + result.FinalProgress + " / " + result.TargetProgress + "    " + result.TurnsUsed + " 回合"
            };
            BattleSettlementPlan plan = result.Plan;
            if (plan != null)
            {
                if (plan.StatChanges.Count > 0)
                {
                    lines.Add(string.Join("  ·  ", plan.StatChanges.Select(change =>
                        MapInteractionPromptFormatter.FormatStatName(change.Stat) + " "
                        + MapInteractionPromptFormatter.SignedValue(change.Delta))));
                }

                if (plan.Rewards.Count > 0)
                {
                    lines.Add(string.Join("  ·  ", plan.Rewards));
                }

                switch (plan.ExamGrade)
                {
                    case MathExamGrade.Outstanding: lines.Add("张老师：这次题都做完了。哪一道你最有把握？"); break;
                    case MathExamGrade.Excellent: lines.Add("张老师：这几道做得挺稳。再看看你圈出来的这题。"); break;
                    case MathExamGrade.Good: lines.Add("张老师：先挑一道没做完的，想想题目问的是什么。"); break;
                    case MathExamGrade.Partial: lines.Add("张老师：把你卡住的那一步留下来，下回拿给我看。"); break;
                }

                if (plan.EndingReached)
                {
                    lines.Add("回到地图后查看成长结局");
                }
                else if (plan.NextStage != null)
                {
                    lines.Add("下一阶段 · " + plan.NextStage.displayName);
                }
                else if (followUp != null)
                {
                    lines.Add("接下来参加" + StageProgression.ChallengeName(followUp));
                }
                else if (flow.AwaitsStoryBeforeChallenge)
                {
                    lines.Add("回到地图继续剧情");
                }
                else if (result.Challenge != null && result.Challenge.isBoss && !result.Success && !CampusWeekV2.IsActive(GameBootstrapper.SharedSession))
                {
                    lines.Add("回到地图后可重新挑战");
                }
            }

            if (flow.Phase == BattleFlowPhase.RecoveryRequired && !string.IsNullOrEmpty(flow.Failure))
            {
                lines.Add(flow.Failure);
            }

            return string.Join("\n", lines);
        }
        private bool cardChoiceDone;
        private void OpenCardChoice(ChallengeData challenge)
        {
            var session=controller?.sessionState;
            int count=Mathf.Max(1,challenge!=null?challenge.victoryCardChoiceCount:3);
            List<CardData> offer=CardChoiceService.BuildOffer(session?.deckState,count);
            if(offer.Count==0){cardChoiceDone=true;Refresh();return;}
            CardChoiceView.Open(offer,
                picked=>{CardChoiceService.Commit(session,picked);cardChoiceDone=true;Refresh();},
                ()=>{cardChoiceDone=true;Refresh();});
        }
        private static bool TrySplitPracticeArt(RectTransform rect, BattleCardPreview binding)
        {
            if (binding.State.Definition.Id != CampusWeekPractice.Id || !binding.State.Definition.IsSplitPractice)
                return false;
            // The clip label owns the illustration slot on both pages.
            if (CampusWeekClipPreview.Held(binding)) return true;
            string id = binding.Card.DefinitionId;
            const string prefix = CampusWeekDeck.IdPrefix;
            if (id == CampusWeekDeck.MathId || id == prefix + "breathe")
            {
                CampusStudyDesk.CardArt(rect,id);
                return true;
            }

            // Use already loaded project-sized symbols, never a full card screenshot scaled into 23px.
            string key;
            switch (id)
            {
                case prefix + "class_focus": key = "item_lucky_pen"; break;
                case prefix + "wrong_book": key = "item_wrong_book"; break;
                case prefix + "after_class": key = "item_alarm_clock"; break;
                case prefix + "read_question":
                case prefix + "two_steps": key = "item_parent_note"; break;
                default: return false;
            }
            if (!GameArtAssetCatalog.TryGetItemIconPath(key, out var path)) return false;
            var icon = GameArtAssetCatalog.LoadSprite(path);
            if (icon == null) return false;
            bool pair = id == prefix + "two_steps";
            var art = Rect("PracticeIcon",rect,new Vector2(0,49),new Vector2(92,64));
            for (int i=0;i<(pair ? 2 : 1);i++)
            {
                var pos = !pair ? Vector2.zero : i==0 ? new Vector2(-16,-6) : new Vector2(16,6);
                var image = Rect("Page"+i,art,pos,Vector2.one * (pair ? 52 : 64)).gameObject.AddComponent<Image>();
                image.sprite=icon;
                image.preserveAspect=true;
                image.raycastTarget=false;
            }
            return true;
        }

        private BattleCardView CreateCard(RectTransform parent,HandLayoutController layout,CardData art,BattleCardPreview binding)
        {
            var rect=PaperCard("Card_"+binding.Card.InstanceId,parent,Vector2.zero,new Vector2(208,248));
            var background=rect.GetComponent<Image>();var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=background;
            BattleUiStyler.ApplyCardButton(button,background,config);
            var sprite=config.GetCardArtwork(art);
            if(binding.State.Definition.Id==CampusWeekMondayLesson.Id) CampusStudyDesk.CardArt(rect,binding.Card.DefinitionId);
            else if(!TrySplitPracticeArt(rect,binding) && sprite!=null){var image=Rect("Artwork",rect,new Vector2(12,49),new Vector2(110,69)).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;}
            var name=Label("Name",rect,binding.Card.Definition.Name,new Vector2(0,-7),new Vector2(184,41),24,PrototypeUiKit.Deep);
            name.alignment=TextAnchor.MiddleLeft;
            string shown=binding.State.Definition.Id==GrowthRelayBattle.Id?GrowthRelayBattle.CardText(binding):binding.Summary;
            var effect=Label("Effects",rect,shown,new Vector2(0,-67),new Vector2(184,64),19,PrototypeUiKit.Deep);
            effect.alignment=TextAnchor.UpperLeft;
            effect.horizontalOverflow=HorizontalWrapMode.Wrap;
            var cost=Label("Cost",rect,"费用 "+binding.Cost,new Vector2(-45,97),new Vector2(96,31),20,PrototypeUiKit.WoodDark);
            cost.alignment=TextAnchor.MiddleLeft;
            string keywords=(binding.Card.Definition.Exhaust?"消耗 ":"")+(binding.Card.Definition.Retain?"保留 ":"")+(binding.Card.Definition.Ethereal?"虚无":"");
            bool carried=CampusWeekClipPreview.Held(binding);
            bool clipped=carried && binding.State.Turn==1;
            string shelf=binding.State.Definition.Id==CampusWeekPractice.Id?CampusStudyPaper.ShelfTag(art):"";
            if(shelf.Length>0) Label("ShelfTag",rect,shelf,new Vector2(39,97),new Vector2(116,31),18,PrototypeUiKit.Red);
            else if(keywords.Length>0)Label("Keywords",rect,keywords,new Vector2(48,97),new Vector2(84,31),14,PrototypeUiKit.Red);
            if(carried)
            {
                var tag=Label("ClipMark",rect,clipped?"已夹好":"上页带来",new Vector2(0,49),new Vector2(176,44),22,PrototypeUiKit.PaperHi);
                var backing=PrototypeUiKit.Solid(rect,"ClipPaper",20,54,168,42,PrototypeUiKit.WoodDark);
                backing.transform.SetSiblingIndex(tag.transform.GetSiblingIndex());
            }
            if (carried) CampusWeekClipPreview.Attach(rect,binding);
            if(!binding.Playable)Label("CardUnavailable",rect,clipped?"先解除夹牌":"不可出牌",new Vector2(0,-111),new Vector2(184,20),16,PrototypeUiKit.Red)
                .alignment=TextAnchor.MiddleLeft;
            var view=rect.gameObject.AddComponent<BattleCardView>();view.Initialize(art,button,background,cost,shown,binding.Playable,config);view.BindInstance(binding);
            cost.fontSize=20;
            if(carried) rect.GetComponent<CanvasGroup>().alpha=1f;
            button.onClick.AddListener(()=>Play(view,null));layout.RegisterCard(view);
            return view;
        }
        private bool Play(BattleCardView view,PointerEventData pointer)
        {
            var binding=view.InstancePreview;if(binding?.Card==null)return false;
            string id=binding.Card.Definition.Target==CardTargetType.SingleEnemy
                ?(pointer==null||RectTransformUtility.RectangleContainsScreenPoint(target,pointer.position,pointer.pressEventCamera)?"challenge:"+binding.State.Definition.Id:null)
                :binding.Card.Definition.Target==CardTargetType.Self?BattleEngine.SelfTargetId:null;
            var receipt=controller.PlayEngineCard(Request(binding.State,binding.Card.InstanceId,id));Handle(receipt,binding.State.Events.Count);return receipt.Accepted;
        }
        private void Handle(BattleActionReceipt receipt,int priorEventCount=-1,BattleSnapshot origin=null)
        {
            var response=receipt.Accepted && priorEventCount>=0
                ? receipt.State.Events.Skip(priorEventCount).FirstOrDefault(e=>e.Kind==ClassroomQuizTactics.EventKind||e.Kind==GrowthRelayBattle.Tactic) : null;
            var s=receipt.State;
            if(!receipt.Accepted) message=receipt.Failure==BattleFailure.WrongPhase && s?.CanClip==true
                ?"这张已夹好，想出牌请先解除夹牌。":BattlePresentationText.Failure(receipt.Failure);
            else if(response!=null) message=response.Reason;
            else if(priorEventCount<0) message=s.Definition.IsSplitPractice?CampusStudyPaper.PageMessage(s):"回合已结算。";
            else if(!CampusWeekV2.IsActive(controller.sessionState))
                message="出牌完成 · 当前进度 "+s.Progress+" · 余 "+s.Energy+" 点行动。";
            else
            {
                string shelf=CampusStudyPaper.ShelfReceipt(s,artwork,priorEventCount);
                string effect=BattlePresentationText.ActualChanges(s.Events.Skip(priorEventCount));
                message=shelf.Length>0?shelf:effect+"    ·    余 "+s.Energy+" 点行动。";
            }
            flow.ProcessResult();Refresh();
            if (origin!=null && origin.Definition.IsSplitPractice && receipt.Accepted &&
                receipt.Failure==BattleFailure.None && flow.IsCurrent)
                CampusWeekClipPreview.Confirm(content,origin,s);
        }
        private void BuildStatuses(RectTransform player,BattleSnapshot state,BattleTooltipView tooltip)
        {
            if(state.Statuses.Count==0)
            {
                if (state.Definition.Id==CampusWeekPractice.Id && state.Definition.IsSplitPractice)
                {
                    CampusWeekClipPreview.PageRail(player,state);
                    return;
                }
                string hint=state.Definition.Id==CampusWeekMondayLesson.Id?"左右选牌 · 上下切换 · 回车确认":"没有临时影响";
                Label("NoStatuses",player,hint,new Vector2(0,-109),new Vector2(540,34),20,ink).alignment=TextAnchor.MiddleLeft;
                return;
            }
            for(int i=0;i<state.Statuses.Count;i++)
            {
                var status=state.Statuses[i];
                var row=Rect("Status_"+status.Kind,player,new Vector2(0,-55-i*27),new Vector2(560,30));
                var hit=row.gameObject.AddComponent<Image>();hit.color=Color.clear;
                var icon=Rect("Icon",row,new Vector2(-232,0),new Vector2(30,30)).gameObject.AddComponent<Image>();
                string key=status.Kind==BattleStatusKind.Focus?"icon_status_focus":status.Kind==BattleStatusKind.Distraction?"icon_status_distraction":"icon_status_weak_defense";
                icon.sprite=config.GetArtwork(key);icon.preserveAspect=true;icon.raycastTarget=false;
                Label("StatusText",row,BattlePresentationText.Status(status,state.Turn),new Vector2(20,0),new Vector2(470,32),21,ink);
                row.gameObject.AddComponent<BattleTooltipTarget>().Initialize(tooltip,BattlePresentationText.StatusName(status.Kind),BattlePresentationText.StatusDetail(status,state.Turn));
            }
        }
        void BuildRelayCue(RectTransform panel, BattleSnapshot state, bool settled)
        {
            var zone = PrototypeUiKit.Place(panel,"RelayCue",settled?930:50,settled?140:88,settled?420:720,144);
            var diagram = PrototypeUiKit.Place(zone,"BatonDiagram",settled?40:0,0,316,96);
            var pose = GrowthRelayReadability.Read(state,settled);
            GrowthRelayReadability.ShowSprite(diagram,pose);
            var label = Label("RelayCueState",zone,GrowthRelayReadability.Head(pose),
                settled?new Vector2(-10,-42):new Vector2(194,34),
                new Vector2(settled?368:330,38),settled?24:28,PrototypeUiKit.Ink);
            label.alignment = settled?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            if (!settled)
            {
                var detail = Label("RelayCueDetail",zone,GrowthRelayReadability.Detail(state,pose),
                    new Vector2(194,-16),new Vector2(330,60),23,PrototypeUiKit.Deep);
                detail.alignment = TextAnchor.UpperLeft;
                detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        private static BattleRequest Request(BattleSnapshot state,string card=null,string target=null)
            =>new BattleRequest(state.RuntimeSessionId,state.BattleId,state.Revision,Guid.NewGuid().ToString("N"),card,target);
        private static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;}
        private RectTransform Panel(string name,Transform parent,Vector2 position,Vector2 size,string key)
        {
            // 原型版式：顶栏木纹、其余信息面板纸面，全部 9 色平涂 + 1px 硬边。
            var rect=Rect(name,parent,position,size);var image=rect.gameObject.AddComponent<Image>();
            if(name=="Header"||key==null)PrototypeUiKit.ApplyWood(image);else PrototypeUiKit.ApplyPaper(image);
            return rect;
        }
        private RectTransform PaperCard(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var rect=Rect(name,parent,position,size);var image=rect.gameObject.AddComponent<Image>();
            PrototypeUiKit.ApplyPaper(image);return rect;
        }
        private Text Label(string name,Transform parent,string value,Vector2 position,Vector2 size,int fontSize,Color color)
        {var label=Rect(name,parent,position,size).gameObject.AddComponent<Text>();label.text=value;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            GameUiStyle.ApplyTextFromFontSpec(label,null,fontSize,FontStyle.Normal);label.GetComponent<PixelText>().applyOnAwake=false;
            label.fontSize=fontSize;label.color=color;return label;}
        private Button Button(string name,string label,Transform parent,Vector2 position,Vector2 size,Action action,int fontSize=18)
        {var rect=Panel(name,parent,position,size,null);var background=rect.GetComponent<Image>();
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=background;button.transition=Selectable.Transition.None;
            var text=Label("Label",rect,label,Vector2.zero,size-Vector2.one*12,fontSize,PrototypeUiKit.Paper);
            var pixel=rect.gameObject.AddComponent<PixelButton>();pixel.applyOnAwake=false;pixel.solidBackground=true;
            pixel.solidNormal=PrototypeUiKit.Wood;pixel.solidHover=PrototypeUiKit.Tan;pixel.solidDisabled=PrototypeUiKit.WoodDark;
            pixel.background=background;pixel.labelText=text;pixel.ApplyStyle();text.fontSize=fontSize;text.color=PrototypeUiKit.Paper;
            string battle=controller.SandboxEngine.Snapshot().BattleId;
            button.onClick.AddListener(()=>{if(flow.IsCurrent&&flow.Result?.BattleId==battle)action();});return button;}
    }
}
