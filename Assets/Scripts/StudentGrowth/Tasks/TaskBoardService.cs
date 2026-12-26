using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public enum TaskBoardCategory
    {
        Stage,
        Growth
    }

    public enum TaskBoardStatus
    {
        InProgress,
        Locked,
        Complete,
        Noted
    }

    /// <summary>
    /// 任务详情里的一条“达成条件”。全部来自阶段状态、玩家属性或结局资产。
    /// Display 非空时直接显示（如“已解锁”），否则显示 Current / Target。
    /// </summary>
    public sealed class TaskBoardRequirement
    {
        public string Label;
        public int Current;
        public int Target;
        public ComparisonType Comparison = ComparisonType.GreaterOrEqual;
        public bool Met;
        public string Display;
    }

    public sealed class TaskBoardEntry
    {
        public string TaskId;
        public TaskBoardCategory Category;
        public string Title;
        public string Description;
        public TaskBoardStatus Status;
        public bool OptionalNote;
        public int Progress;
        public int MaxProgress;
        public string ProgressText;
        public string SourceText;
        public string ReasonText;
        public readonly List<TaskBoardRequirement> Requirements = new List<TaskBoardRequirement>();
    }

    public readonly struct StageTaskProgress
    {
        public StageData Stage { get; }
        public string Name { get; }
        public int ActionsUsed { get; }
        public int ActionsRemaining { get; }
        public StageChallengeStatus ChallengeStatus { get; }
        public string NextStep { get; }

        public StageTaskProgress(StageData stage, string name, int actionsUsed, int actionsRemaining,
            StageChallengeStatus challengeStatus, string nextStep)
        {
            Stage = stage;
            Name = name;
            ActionsUsed = actionsUsed;
            ActionsRemaining = actionsRemaining;
            ChallengeStatus = challengeStatus;
            NextStep = nextStep;
        }
    }

    /// <summary>
    /// 只读目标板数据源（2026-11-05）。
    /// 工程没有 TaskData / 任务存档 / 领取逻辑，这里只把现有阶段与结局资产
    /// 翻译成可显示的目标条目，不做任何状态写入。
    /// </summary>
    public static class TaskBoardService
    {
        public static StageTaskProgress DescribeStage(GameSessionState state)
        {
            if (SummerHomeOpening.IsActive(state))
                return new StageTaskProgress(null, SummerRoute.Chapter(state), 0, 0, StageChallengeStatus.Unavailable, SummerStory.Hint(state));
            StageData stage = state?.stageState?.currentStage;
            if (stage == null)
            {
                return new StageTaskProgress(null, "尚未进入阶段", 0, 0,
                    StageChallengeStatus.Unavailable, "先选择阶段");
            }

            string name = DisplayName(stage.displayName, stage.stageId, "当前阶段");
            int remaining = Mathf.Max(0, state.stageState.remainingTime);
            int used = StoryEventDirector.GetStageActionsUsed(state);
            StageChallengeStatus challengeStatus = StageProgression.GetChallengeStatus(state);
            return new StageTaskProgress(stage, name, used, remaining, challengeStatus,
                DescribeNextStep(state, stage, challengeStatus, used, remaining));
        }

        private static string DescribeNextStep(GameSessionState state, StageData stage,
            StageChallengeStatus challengeStatus, int used, int remaining)
        {
            if(CampusWeekV2.IsActive(state)) return CampusWeekV2.Weekday(state)+" · "+CampusWeekV2.PhaseName(state);
            switch (challengeStatus)
            {
                case StageChallengeStatus.Complete: return "阶段已完成";
                case StageChallengeStatus.PendingStory: return "先完成当前剧情";
                case StageChallengeStatus.Ready: return "参加" + StageProgression.ChallengeName(stage.bossChallenge);
            }

            if (state.endingReached)
            {
                return "查看成长结局";
            }

            if (stage.stageId == MvpSampleDataFactory.PrimaryPaintingStageId)
            {
                if (PrimarySameNumbers.IsActive(state))
                {
                    return used == 0
                        ? "可选：请教或独练 · 剩 " + remaining + " 次"
                        : "课堂小测前还可行动 " + remaining + " 次";
                }

                const string incidentId = "ev_p1_painting_incident";
                if (!state.HasStoryFlag(StoryEventDirector.SeenFlag(incidentId)))
                {
                    StoryEventData incident = StoryEventDirector.FindById(incidentId);
                    if (incident != null && EventConditionResolver.AreConditionsMet(incident.conditions, state))
                    {
                        int beforeIncident = incident.minStageActionsUsed - used;
                        return beforeIncident > 0 ? "再完成 " + beforeIncident + " 次活动" : "绘画风波即将开始";
                    }
                }

                if (state.HasStoryFlag(StoryFlags.PaintingCaught))
                {
                    return "和妈妈聊聊，缓和亲子关系";
                }

                return "到书房看书桌 · 剩 " + remaining + " 次";
            }

            return stage.stageId == MvpSampleDataFactory.PrimaryExamStageId
                ? "小升初备考 · 剩 " + remaining + " 次" : "剩余 " + remaining + " 次行动";
        }

        internal static bool SchoolStart(GameSessionState s) => CampusWeekV2.IsActive(s)
            && s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && s.HasStoryFlag(CampusWeekV2.Prologue)
            && !CampusWeekV2.IsComplete(s);

        // One observation belongs to the current place and time. The HUD shows its short line,
        // the calendar supplies the context. No targets, discoveries, scores or clocks are written.
        internal static (string title,string detail,string nearby) CampusLead(GameSessionState s,string scene)
        {
            bool school=scene=="SchoolMapScene";
            bool home=scene.StartsWith("Home",System.StringComparison.Ordinal);
            var period=CampusWeekV2.Moment(s);
            int day=CampusWeekV2.Day(s);
            if (scene == CampusFrontGate.SceneName)
            {
                var next = CampusNext(s,scene);
                return (next.goal,next.action,"沿石砖直走进教学楼；往下过校门，回阶段地图。");
            }
            if (CampusSchoolWalk.IsAnnex(s,scene))
            {
                if (scene==CampusSchoolWalk.Upper)
                {
                    var next=CampusNext(s,scene);
                    return (next.goal,next.action,"窗边的纸鹤朝着操场。沿南侧台阶走下去就到一楼，不用按键交互。");
                }
                bool hall=scene==CampusSchoolWalk.Corridor, field=scene==CampusSchoolWalk.Field;
                string nearby=hall?"左门回教室，右上门进社团。往上到二楼，往下去校门，最右边通操场。"
                    :field?"北侧楼梯回走廊；右上器材室能借球，左上看台能看记录。":"可以绕长桌走一圈，左下门返回走廊。参观不算参加社团。";
                if (period==TimePeriod.Morning)
                    return (hall?"左门回教室":field?"上楼回教室":"左下门回走廊",
                        CampusWeekV2.IsExamDue(s)?"小组展示在教室里。走回去就能参加。":"还没打铃。回到教室再打开日程，就能上课。",nearby);
                if (CampusWeekSocial.DueNow(s))
                    return ("和阿禾的约定","阿禾还在教室左前排。现在回去，还来得及一起画画。",nearby);
                if (CampusWeekV2.IsRecapDue(s) || period==TimePeriod.Night || period==TimePeriod.Evening)
                    return (hall?"下方是校门":field?"上楼回走廊":"左下门回走廊",
                        CampusWeekV2.IsRecapDue(s)?"回家后，可以在日程里写下这周的最后一行。":"从走廊下方去校门，往下出校后再选「家里」。",nearby);
                return (hall?"楼上还有一层":field?"沿跑道走走":"社团开放参观",
                    hall?"向上走楼梯到二楼，向右走到尽头是操场。":"逛一圈再回去，今天放学的时间还在。",nearby);
            }
            if (scene=="SchoolYardRoom")
            {
                bool heard=s.HasStoryFlag(CampusYardLink.Told), seen=s.HasStoryFlag(CampusYardLink.Read);
                return (heard?"西廊那头有声音":seen?"改场的告示":"听，窗里有排练声",
                    heard?"消息带到了。离开前，还能到西廊听一会儿。"
                        :seen?"告示临时改了地点。排练的同学知道这件事吗？":"积水挡住直路。边上能绕过去，水边还卷着一块木板。",
                    "逛天井不占放学时间。西廊回教室，校门通往校外。");
            }
            if (CampusWeekV2.IsRecapDue(s))
                return ("这周的最后一页","想给下一周留点什么？",
                    home?"在家打开日程，写下这周的最后一行。":"回家后可以在日程写周记。");
            if (period==TimePeriod.Night)
                return ("书包放在门边","今天的事已经做完了。睡一觉，明天又要上课。",
                    home?"打开日程就可以睡觉。":"天黑了，回家就能休息。");
            if (CampusWeekV2.IsExamDue(s))
                return ("今天有小组展示","用手牌挂好主画，给两幅小画配上名签，不需要答题。",
                    school?"在教室打开日程开始小组展示。":"回教室才能开始小组展示。");
            if (period==TimePeriod.Morning)
            {
                if (!school) return ("快到上课时间了","教室的铃声响起前，还有点空当。","到了教室，日程里可以直接上课。");
                const string lesson="想上课时打开日程就行，不用先做别的事。";
                if (CampusWeekSocial.CanInviteAtDesk(s))
                    return ("阿禾在等我","左前排的画本今天摊开了。要不要问问阿禾放学有什么打算？",lesson);
                if (day==1 && CampusWindowWipe.Available(s) && !CampusWindowWipe.Touched(s))
                    return ("左窗蒙着一层雾","手指能在雾上划出一道道痕迹。左前排也有个新同桌。",lesson);
                if (CampusWeekSocial.CanGreet(s))
                    return ("窗边有个空位","画本占了半张桌子。坐在左前排的同桌还没和我说过话。",lesson);
                if (day==1 && s.HasStoryFlag(CampusWeekSocial.Met))
                    return ("同桌叫阿禾","阿禾合上画本，桌面空出来了。窗边的阳光正好。",lesson);
                if (day==4 && CampusWeekSocial.Unrepaired(s))
                    return ("还有话没说完","上次没能赴约。放学时，左前排还有机会把这事说开。",lesson);
                return ("铃还没响","先逛逛，还是现在就上课？放学后可以挑一处喜欢的风景速写。",lesson);
            }
            if (CampusWeekSocial.DueNow(s))
                return ("和阿禾的约定","约好了今天放学一起画画。速写、散步都来得及，另做正式安排才会错过。",
                    school?"左前排的画本已经摊开。":"阿禾还在教室左前排。");
            if (period==TimePeriod.Evening)
                return ("给自己留点时间",CampusWeekLife.AteToday(s)?"吃过晚饭了，还能去书房画画或到卧室休息。":"和妈妈聊聊今天，吃完饭还能安排一件事。",
                    home?"书房可以画画，卧室可以休息。":"回家前，先想想今晚最想做什么。");
            if (!school)
                return ("放学后还有空","逛逛、聊天、沿池边散步都不占时段。慢跑或正式练习才会到晚间。",
                    "不急着做决定，逛一逛也行。");
            if (CampusWeekBookShelf.Available(s))
                return ("书脊露错了边","书架上的封套写着「上」，露出的却是「下」。右后排两本书的号码看着很像。",
                    "拿出来比一比还能放回去，确定归架才占一次行动。");
            if (day==3)
            {
                bool yard=CampusWindowWipe.DoorOpen(s);
                bool peer=CampusEncounterRoute.PeerDue(s);
                if (s.HasStoryFlag(CampusYardLink.Placed))
                    return ("小猫到了对岸","卷起的板子已经铺平，回到左窗还能看见水上的木板。",
                        peer?"阿禾还在左前排，手里攥着一张还书条。":"放学的时间还在，可以自己安排。");
                if (peer) return ("课桌上的还书条","左前排有人议论那两本书，阿禾好像有话想说。",
                    yard?"教室右边有一串湿脚印。去天井看看，不占放学时间。":"现在过去能听听阿禾怎么说，也可以直接离开。");
                if (yard) return ("右边有串湿脚印","脚印打了个弯，一直通向天井。","出去看看再回来，放学的时间还在。");
            }
            if (day==4 && CampusWeekSocial.Unrepaired(s))
                return ("上次没说完的话","之前错过了约定。今天放学还能和阿禾谈谈。","左前排的课桌还在窗边。");
            if (CampusWeekMapProps.ShowSlip(s))
                return ("黑板边的那一页","展示结束了，想不想看看同学留的便签？","黑板前可以翻看笔记；也可以直接回家。");
            if ((day==1 || day==4) && !s.HasStoryFlag("campus_week_v2_teacher"))
                return ("老师还没走","讲桌边空出来了。想聊聊课堂上的发现，还是把时间留给自己？","到讲桌旁先问问，不会直接扣行动。");
            return ("放学后还有空",CampusWeekLife.SketchedToday(s)?"画好了速写，放学时间还在。":"校园里挑一处喜欢的风景，打开日程就能速写。",
                "可以离开教室去别处，也可以直接在日程中结束放学。");
        }

        internal static (string goal, string action) CampusNext(GameSessionState s, string scene)
        {
            bool classroom = scene == "SchoolMapScene";
            bool home = scene.StartsWith("Home", System.StringComparison.Ordinal);
            var moment = CampusWeekV2.Moment(s);
            if (scene == CampusFrontGate.SceneName)
            {
                if (CampusWeekV2.IsRecapDue(s) || moment == TimePeriod.Evening || moment == TimePeriod.Night)
                    return ("先回家", "往下出校门，再选「家里」");
                if (moment == TimePeriod.Afternoon && CampusWeekSocial.DueNow(s))
                    return ("可选 · 赴阿禾的约", CampusSchoolWalk.WayToClass(scene));
                return (moment == TimePeriod.Morning ? "去教室上课" : "在校园里逛逛",
                    moment == TimePeriod.Morning ? "向上进教学楼，再走左门" : "进教学楼，沿走廊向右去操场");
            }
            if (CampusWeekV2.IsRecapDue(s) || moment == TimePeriod.Night)
            {
                bool recap = CampusWeekV2.IsRecapDue(s);
                if (home) return recap ? ("给这一周收个尾", "打开「日程」，写周记") : ("休息到明早", "打开「日程」，选择睡觉");
                string way = scene == CampusSchoolWalk.Upper ? "下到一楼，继续往下去校门"
                    : scene == CampusSchoolWalk.Corridor ? "往下去校门，出校后选「家里」"
                    : scene == CampusSchoolWalk.Field ? "从上方楼梯回走廊"
                    : scene == CampusSchoolWalk.Club ? "从左下门回走廊"
                    : classroom ? "从教室右上门去走廊"
                    : scene == "SchoolYardRoom" ? "从天井校门离开"
                    : "在阶段地图选择「家里」";
                return ("先回家", way);
            }
            if (moment == TimePeriod.Morning)
            {
                if (classroom)
                    return CampusWeekV2.IsExamDue(s) ? ("参加小组展示", "点击「日程」开始展示")
                        : ("准备上课", "点左上「日程」上课");
                if (CampusSchoolWalk.IsAnnex(s, scene))
                    return ("回教室上课", CampusSchoolWalk.WayToClass(scene));
                if (scene == "SchoolYardRoom") return ("回教室上课", "从天井回教室");
                return ("去学校", scene == "HomeLivingRoomScene" ? "从客厅出口去阶段地图"
                    : home ? "从房门回客厅" : "在阶段地图选择「学校」");
            }
            if (moment == TimePeriod.Afternoon && CampusWeekSocial.DueNow(s))
                return ("可选 · 赴阿禾的约", classroom ? "到左前排，按 E 找阿禾"
                    : CampusSchoolWalk.IsAnnex(s, scene) ? CampusSchoolWalk.WayToClass(scene)
                    : "回教室左前排找阿禾");
            if (moment == TimePeriod.Afternoon)
            {
                string action = scene == "SchoolYardRoom" ? "沿西廊回教室，或从校门离校"
                    : !CampusSchoolWalk.IsAnnex(s, scene) ? "探索，或用「日程」推进"
                    : scene == CampusSchoolWalk.Corridor ? "向右去操场 · 向下去校门"
                    : scene == CampusSchoolWalk.Upper ? "沿窗看展 · 南侧楼梯回一楼"
                    : scene == CampusSchoolWalk.Field ? "沿北侧路到器材室借球 · 从北入口回走廊"
                    : "绕长桌参观 · 从左下门返回";
                if (CampusWeekLife.SketchSubject(scene)!=null && !CampusWeekLife.SketchedToday(s) &&
                    (classroom || scene=="HomeStudyRoomScene"))
                    action = "日程里速写，不推进时间";
                return ("放学 · 自由安排", action);
            }
            if (scene == CampusSchoolWalk.Upper) return ("先回家", "下到一楼，继续往下去校门");
            return ("晚间 · 自由安排", home ? CampusWeekLife.AteToday(s) ? "去书房画画，或到卧室休息" : "饭桌聊完，仍能安排活动"
                : "可以回家，也能用「日程」推进");
        }

        private static TaskBoardEntry LiveCalendar(GameSessionState state)
        {
            string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var lead=CampusLead(state,scene);
            var next=CampusNext(state,scene);
            string memory=state.HasStoryFlag(CampusYardLink.Told)?"我把改场的消息带给了排练的同学。"
                :state.HasStoryFlag(CampusYardLink.Placed)?"我把卷在水边的木板铺开了。"
                :CampusWeekMethods.KnowsCompare(state)?"两本书各归其位，我学会了《对照》。"
                :CampusWindowWipe.Touched(state)?"教室左窗留着我擦过的痕迹。":CampusWeekSocial.PeerMemory(state);
            return new TaskBoardEntry {
                TaskId="campus_week_v2_calendar",Category=TaskBoardCategory.Stage,Title="第一周 · "+lead.title,
                Description=lead.detail,Status=TaskBoardStatus.InProgress,OptionalNote=true,
                Progress=9-CampusWeekV2.FreeLeft(state),MaxProgress=9,
                ProgressText=CampusWeekV2.Weekday(state)+" · "+CampusWeekV2.PhaseName(state),
                SourceText="下一步  /  "+next.goal+"："+next.action,
                ReasonText=memory
            };
        }

        public static List<TaskBoardEntry> Build(GameSessionState state, IReadOnlyList<EndingData> endings)
        {
            List<TaskBoardEntry> entries = new List<TaskBoardEntry>();
            if (state == null || state.playerState == null)
            {
                return entries;
            }

            if (SummerHomeOpening.IsActive(state))
            {
                return SummerStory.JournalEntries(state);
            }
            StageTaskProgress progress = DescribeStage(state);
            if (progress.Stage != null)
            {
                if (CampusWeekV2.IsActive(state))
                {
                    if (SchoolStart(state)) entries.Add(LiveCalendar(state));
                    else entries.Add(new TaskBoardEntry {TaskId="campus_week_v2_calendar",Category=TaskBoardCategory.Stage,
                        Title="我的第一周",Description="每天上午到学校上课；放学能安排一件事，周一至周四晚间还能安排一件。"+
                            (CampusEncounterRoute.Pilot(state) && (!state.HasStoryFlag(CampusWeekV2.QuizSettled) || CampusEncounterRoute.Showcased(state))
                                ? "周五上午小组展示，晚上回家写周记。" : "周五上午数学小测，晚上回家写周记。"),
                        Status=CampusWeekV2.IsComplete(state)?TaskBoardStatus.Complete:TaskBoardStatus.InProgress,
                        Progress=9-CampusWeekV2.FreeLeft(state), MaxProgress=9,
                        ProgressText=CampusWeekV2.Weekday(state)+" · "+CampusWeekV2.PhaseName(state),
                        SourceText="本周日历",ReasonText=CampusWeekSocial.JournalLine(state)});
                    CampusWeekFridayPlan.AddEntries(state,entries);
                    return entries;
                }
                entries.Add(BuildStageEntry(progress, state));
                if (progress.Stage.bossChallenge != null)
                {
                    entries.Add(BuildBossEntry(progress));
                }
            }

            EndingData growthEnding = ResolveGrowthEnding(endings);
            if (growthEnding != null)
            {
                entries.Add(BuildGrowthEntry(state, growthEnding));
            }

            return entries;
        }

        private static TaskBoardEntry BuildStageEntry(StageTaskProgress progress, GameSessionState state)
        {
            StageData stage = progress.Stage;
            bool complete = progress.ChallengeStatus == StageChallengeStatus.Complete;
            int budget = Mathf.Max(1, StageProgression.GetActionBudget(stage, state));
            string description = string.IsNullOrWhiteSpace(stage.description)
                ? "完成本阶段活动，并参加阶段挑战。" : stage.description.Trim();
            if (PrimarySameNumbers.IsFirstChapter(stage) && PrimarySameNumbers.IsActive(state))
            {
                description = "到学校请教张老师，或在书房试做习题；也可以都不选。用完本阶段的行动即可参加课堂小测。";
            }

            return new TaskBoardEntry
            {
                TaskId = "stage_" + (string.IsNullOrEmpty(stage.stageId) ? "current" : stage.stageId),
                Category = TaskBoardCategory.Stage,
                Title = "完成「" + progress.Name + "」",
                Description = description,
                Status = complete ? TaskBoardStatus.Complete : TaskBoardStatus.InProgress,
                Progress = complete ? budget : progress.ActionsUsed,
                MaxProgress = budget,
                ProgressText = complete ? "已通关" : "剩余 " + progress.ActionsRemaining + " 次行动",
                SourceText = "阶段 · " + progress.Name,
                ReasonText = progress.NextStep
            };
        }

        private static TaskBoardEntry BuildBossEntry(StageTaskProgress progress)
        {
            StageData stage = progress.Stage;
            ChallengeData boss = stage.bossChallenge;
            string bossName = StageProgression.ChallengeName(boss);
            bool defeated = progress.ChallengeStatus == StageChallengeStatus.Complete;
            bool ready = progress.ChallengeStatus == StageChallengeStatus.Ready;
            string status = progress.ChallengeStatus switch
            {
                StageChallengeStatus.Complete => "已通过",
                StageChallengeStatus.Ready => "可以挑战",
                StageChallengeStatus.PendingStory => progress.NextStep,
                StageChallengeStatus.NeedsActions => "剩余 " + progress.ActionsRemaining + " 次行动后解锁",
                _ => "当前不可挑战"
            };
            TaskBoardEntry entry = new TaskBoardEntry
            {
                TaskId = "boss_" + (string.IsNullOrEmpty(boss.challengeId) ? "current" : boss.challengeId),
                Category = TaskBoardCategory.Stage,
                Title = "参加「" + bossName + "」",
                Description = stage.advanceOnBossFailure
                    ? "完成本阶段的挑战后进入下一阶段。"
                    : "完成本阶段行动后解锁挑战，通过后推进阶段。",
                Status = defeated ? TaskBoardStatus.Complete : ready ? TaskBoardStatus.InProgress : TaskBoardStatus.Locked,
                Progress = defeated ? 1 : 0,
                MaxProgress = 1,
                ProgressText = status,
                SourceText = "入口 · 地图右上角的挑战按钮",
                ReasonText = ready ? progress.NextStep : status
            };

            entry.Requirements.Add(new TaskBoardRequirement
            {
                Label = "挑战资格",
                Display = status,
                Met = ready || defeated
            });
            return entry;
        }

        private static TaskBoardEntry BuildGrowthEntry(GameSessionState state, EndingData ending)
        {
            PlayerState player = state.playerState;
            StageState stageState = state.stageState ?? new StageState();
            string endingName = DisplayName(ending.displayName, ending.endingId, "成长结局");

            List<TaskBoardRequirement> requirements = new List<TaskBoardRequirement>();
            if (ending.minimumSubjectAverage > 0)
            {
                requirements.Add(Requirement("三科均值", EndingController.GetSubjectAverage(player),
                    ending.minimumSubjectAverage, ComparisonType.GreaterOrEqual));
            }

            if (ending.minimumClearedStages > 0)
            {
                requirements.Add(Requirement("通关阶段", stageState.clearedStageCount,
                    ending.minimumClearedStages, ComparisonType.GreaterOrEqual));
            }

            if (ending.minimumDefeatedBosses > 0)
            {
                requirements.Add(Requirement("击败 Boss", stageState.defeatedBossCount,
                    ending.minimumDefeatedBosses, ComparisonType.GreaterOrEqual));
            }

            if (ending.maximumPressure < 100)
            {
                requirements.Add(Requirement("压力不超过", player.pressure,
                    ending.maximumPressure, ComparisonType.LessOrEqual));
            }

            if (ending.conditions != null)
            {
                foreach (EventConditionData condition in ending.conditions)
                {
                    if (condition == null)
                    {
                        continue;
                    }

                    if (condition.subject == ConditionSubject.NpcRelationship)
                    {
                        int value = state.npcRelationships == null ? 0 : state.npcRelationships.Get(condition.npcId);
                        requirements.Add(Requirement(
                            string.IsNullOrEmpty(condition.npcId) ? "NPC 好感" : "与 " + condition.npcId + " 的好感",
                            value, condition.value, condition.comparison));
                    }
                    else
                    {
                        requirements.Add(Requirement(StatLabel(condition.statKey),
                            player.GetStat(condition.statKey), condition.value, condition.comparison));
                    }
                }
            }

            int met = 0;
            for (int i = 0; i < requirements.Count; i++)
            {
                if (requirements[i].Met)
                {
                    met++;
                }
            }

            bool reached = state.endingReached;
            // 等价于 EndingController.CanUseEnding 的判定：上面已把阶段数、Boss 数、
            // 三科均值、压力上限与全部事件条件逐条翻译成 requirements。
            bool allMet = requirements.Count == 0 || met == requirements.Count;
            bool canUse = allMet && (!ending.requireEndingReached || reached);
            TaskBoardStatus status = ending.requireEndingReached && !reached
                ? TaskBoardStatus.Locked
                : canUse ? TaskBoardStatus.Complete : TaskBoardStatus.InProgress;

            int total = requirements.Count;
            int progress = total == 0 ? (status == TaskBoardStatus.Complete ? 1 : 0) : met;
            int maxProgress = total == 0 ? 1 : total;
            string progressText = total == 0
                ? (status == TaskBoardStatus.Complete ? "已达成" : "未达成")
                : met + " / " + total;

            string reason;
            if (status == TaskBoardStatus.Locked)
            {
                reason = "完成全部阶段后进入结局判定。";
            }
            else if (status == TaskBoardStatus.Complete)
            {
                reason = "全部条件已达成。";
            }
            else
            {
                reason = "还有 " + (total - met) + " 项条件未达成。";
            }

            TaskBoardEntry entry = new TaskBoardEntry
            {
                TaskId = "growth_" + (string.IsNullOrEmpty(ending.endingId) ? "current" : ending.endingId),
                Category = TaskBoardCategory.Growth,
                Title = "达成「" + endingName + "」",
                Description = string.IsNullOrWhiteSpace(ending.description)
                    ? "满足结局资产中的门槛后，在最终判定中达成此结局。"
                    : ending.description.Trim(),
                Status = status,
                Progress = progress,
                MaxProgress = maxProgress,
                ProgressText = progressText,
                SourceText = "来源：结局资产 · " + endingName + IdSuffix(ending.endingId),
                ReasonText = reason
            };
            entry.Requirements.AddRange(requirements);
            return entry;
        }

        private static TaskBoardRequirement Requirement(string label, int current, int target, ComparisonType comparison)
        {
            return new TaskBoardRequirement
            {
                Label = label,
                Current = current,
                Target = target,
                Comparison = comparison,
                Met = Compare(current, target, comparison)
            };
        }

        private static bool Compare(int current, int target, ComparisonType comparison)
        {
            switch (comparison)
            {
                case ComparisonType.LessOrEqual:
                    return current <= target;
                case ComparisonType.Equal:
                    return current == target;
                case ComparisonType.NotEqual:
                    return current != target;
                default:
                    return current >= target;
            }
        }

        private static EndingData ResolveGrowthEnding(IReadOnlyList<EndingData> endings)
        {
            if (endings == null)
            {
                return null;
            }

            EndingData first = null;
            for (int i = 0; i < endings.Count; i++)
            {
                EndingData ending = endings[i];
                if (ending == null)
                {
                    continue;
                }

                if (ending.endingId == "ending_stable_admission")
                {
                    return ending;
                }

                if (first == null)
                {
                    first = ending;
                }
            }

            return first;
        }

        private static string DisplayName(string displayName, string fallbackId, string fallback)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName.Trim();
            }

            return string.IsNullOrEmpty(fallbackId) ? fallback : fallbackId;
        }

        private static string IdSuffix(string id)
        {
            return string.IsNullOrEmpty(id) ? string.Empty : "（" + id + "）";
        }

        private static string StatLabel(PlayerStatKey key)
        {
            switch (key)
            {
                case PlayerStatKey.Chinese: return "语文";
                case PlayerStatKey.Math: return "数学";
                case PlayerStatKey.English: return "英语";
                case PlayerStatKey.Energy: return "精力";
                case PlayerStatKey.MaxEnergy: return "精力上限";
                case PlayerStatKey.Pressure: return "压力";
                case PlayerStatKey.Mood: return "心情";
                case PlayerStatKey.ParentRelation: return "亲子";
                case PlayerStatKey.Social: return "社交";
                case PlayerStatKey.Interest: return "兴趣";
                case PlayerStatKey.Confidence: return "自信";
                case PlayerStatKey.Autonomy: return "自主";
                case PlayerStatKey.Money: return "金钱";
                case PlayerStatKey.Sports: return "体育";
                default: return "属性";
            }
        }
    }
}
