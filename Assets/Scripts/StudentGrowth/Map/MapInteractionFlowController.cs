using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public enum MapInteractionFlowState
    {
        Idle,
        Nearby,
        Confirming,
        Executing,
        Completed,
        Locked,
        Debug
    }

    public sealed partial class MapInteractionFlowController : MonoBehaviour
    {
        private const string HeaderColor = "#5B3B24";
        private const string LabelColor = "#8F7650";
        private const string ValueColor = "#342216";
        private const string HintColor = "#6D3E24";

        public MapInteractionController interactionController;
        public MapInteractionPromptView promptView;
        public MapDebugOverlayView debugOverlay;
        public SceneTransitionController sceneTransitionController;
        public GameSessionState sessionState;
        public MapDialogueView dialogueView;
        /// <summary>剧情对话播放器。为 null 时自动在场景里找。</summary>
        public DialogueRunner dialogueRunner;
        /// <summary>阶段成长报告。首次需要时运行时创建。</summary>
        public StageReportView stageReportView;
        public MapShopView shopView;
        /// <summary>扭蛋抽奖界面。首次需要时运行时创建。</summary>
        public CapsuleView capsuleView;
        public MapInteractionConfirmView confirmView;
        public MapActivityResultView resultView;
        public bool requireConfirmForActivities = true;
        public bool debugVisible;
        public MapInteractionStateVisual[] stateVisuals = new MapInteractionStateVisual[0];

        public UIThemeConfig theme;
        public GameObject confirmPanel;
        public PixelPanel confirmPanelStyle;
        public CanvasGroup confirmCanvasGroup;
        public Text confirmTitleText;
        public Text confirmBodyText;
        public Button confirmButton;
        public Button cancelButton;
        public Image confirmButtonIcon;
        public Image cancelButtonIcon;

        public MapInteractionFlowState CurrentState { get; private set; } = MapInteractionFlowState.Idle;

        private readonly List<string> completedInteractionKeys = new List<string>();
        private MapInteractionTarget currentTarget;
        private MapInteractionTarget pendingTarget;
        private float promptHoldUntil;
        // 「本阶段已完成」提示的保持期。
        private MapInteractionTarget completedHoldTarget;
        private float completedHoldUntil;
        /// <summary>
        /// 刚交互过的目标 + 抑制截止时刻。
        ///
        /// 2026-10-21（用户第二次报"交互之后提示栏一直存在"）：
        ///   只藏 2.2 秒是不够的 —— 交互后目标进入 Nearby（可重复交互的点位
        ///   `IsCompleted` 恒为 false），下一帧 `ShowTarget()` 就把行动提示**又**显示出来，
        ///   于是看起来"提示栏一直在"。
        ///   现在改成：交互过的目标，在玩家**离开它之前**提示栏保持隐藏；
        ///   走开再回来才重新显示。这才是"交互后跟着淡化消失"的语义。
        /// </summary>
        private MapInteractionTarget suppressPromptTarget;
        private bool promptSuppressed;
        private bool legacyInputBlocked;
        private int confirmStartedFrame = -1;
        /// <summary>对话是否占着输入闸门（对话结束/对象销毁时必须释放）。</summary>
        private bool dialogueGateHeld;
        /// <summary>选项面板里选中的分支；执行完立即清空，避免影响下一次交互。</summary>
        private EventChoiceData pendingChoice;

        private void OnDestroy()
        {
            if (dialogueGateHeld)
            {
                dialogueGateHeld = false;
                GameplayInputGate.Release(this, true);
            }
        }

        private void Awake()
        {
            ResolveReferences();
            BindConfirmViewActions();
            HideConfirm();
            ApplyConfirmStyle();
            ApplyVisuals();
        }

        private void Start()
        {
            ResolveReferences();
            CreateConfirmUiIfNeeded();
            BindConfirmViewActions();
            HideConfirm();
            ApplyConfirmStyle();
            ApplyVisuals();
            ShowStageReportIfPending();
        }

        /// <summary>
        /// 打完阶段 Boss 回地图后弹成长报告。
        /// 放在 Update 而不是只在 Start：战斗返回不一定重载地图场景，
        /// 只靠 Start 会漏掉「不重载」的那条路径。
        /// </summary>
        private void ShowStageReportIfPending()
        {
            if (!StageReportQueue.HasPending)
            {
                return;
            }

            StageData stage = StageReportQueue.Consume();
            if (stage == null)
            {
                return;
            }

            if (stageReportView == null)
            {
                RectTransform canvasRect = ResolveCanvasRect();
                if (canvasRect == null)
                {
                    // 画布还没就绪，放回队列等下一帧。
                    StageReportQueue.Enqueue(stage);
                    return;
                }

                GameObject reportObject = new GameObject("StageReportView", typeof(RectTransform));
                reportObject.transform.SetParent(canvasRect, false);
                stageReportView = reportObject.AddComponent<StageReportView>();
                stageReportView.theme = theme;
                stageReportView.BuildDefaultLayout(canvasRect);
            }

            stageReportView.theme = theme;
            stageReportView.ApplyStyle();
            stageReportView.Show(stage, ResolveSessionState());
        }

        private void Update()
        {
            ShowStageReportIfPending();
            TryPlayPendingStoryEvent();

            if (GameplayInputGate.IsBlocked)
            {
                return;
            }

            if (IsKeyPressed(KeyCode.F3, "f3Key"))
            {
                ToggleDebug();
            }

            if (CurrentState != MapInteractionFlowState.Confirming || Time.frameCount <= confirmStartedFrame)
            {
                return;
            }

            if (IsKeyPressed(KeyCode.Escape, "escapeKey"))
            {
                CancelPending();
            }
            else if (IsKeyPressed(KeyCode.Return, "enterKey")
                || IsKeyPressed(KeyCode.KeypadEnter, "numpadEnterKey")
                || IsKeyPressed(KeyCode.E, "eKey"))
            {
                ExecutePending();
            }
        }

        public void RefreshTarget(MapInteractionTarget target)
        {
            if (CurrentState == MapInteractionFlowState.Confirming
                || CurrentState == MapInteractionFlowState.Executing)
            {
                return;
            }

            currentTarget = target;
            if (ShowCampusChildPrompt(target)) return;
            if (target != null && SummerHomeOpening.IsActive(ResolveSessionState()))
            {
                SetState(MapInteractionFlowState.Nearby);
                if (Time.unscaledTime >= promptHoldUntil && promptView != null)
                    promptView.ShowSummerTarget(target, SummerRoute.Prompt(target));
                ApplyVisuals();
                return;
            }
            if (target == null)
            {
                SetState(debugVisible ? MapInteractionFlowState.Debug : MapInteractionFlowState.Idle);
                // 临时提示保持期内不覆盖（“次数已用完/执行结果”等消息需要 2 秒可读窗口，
                // 而本方法由玩家控制器每帧调用，不设保持期会把消息一帧冲掉）。
                if (promptView != null && Time.unscaledTime >= promptHoldUntil)
                {
                    promptView.ShowDefault();
                }

                // 玩家已离开交互物 → 解除抑制，下次靠近重新显示提示。
                ClearPromptSuppression();
                ApplyVisuals();
                return;
            }

            if (IsCompleted(target) && BattleMapBridge.GetDeskActivity(target)==null)
            {
                SetState(MapInteractionFlowState.Completed);

                if (completedHoldTarget == target && Time.unscaledTime >= completedHoldUntil)
                {
                    // 保持期已过且仍在原地 → 隐藏（保持期本身不重置，因此只淡出一次）。
                    SuppressPromptFor(target);
                    ApplyVisuals();
                    return;
                }

                if (Time.unscaledTime >= promptHoldUntil && completedHoldTarget != target)
                {
                    completedHoldTarget = target;
                    completedHoldUntil = Time.unscaledTime + 2.2f;
                    ShowPrompt("本阶段已完成：" + ResolveDisplayName(target) + "。");
                }

                ApplyVisuals();
                return;
            }

            // 换了目标 / 走开 / 它又能交互了 → 重置「已完成」保持期，下次靠近还能看到一次提醒。
            completedHoldTarget = null;
            SetState(debugVisible ? MapInteractionFlowState.Debug : MapInteractionFlowState.Nearby);

            // 刚交互过、人还没走 → 提示栏保持隐藏（只淡出一次，之后每帧提前返回）。
            if (suppressPromptTarget == target)
            {
                SuppressPromptFor(target);
                ApplyVisuals();
                return;
            }

            if (promptView != null && Time.unscaledTime >= promptHoldUntil)
            {
                promptView.ShowTarget(target);
            }

            ApplyVisuals();
        }

        /// <summary>把提示栏藏起来（清空文案 → SetVisible(false) → BeginHide 淡出）。只做一次。</summary>
        private void SuppressPromptFor(MapInteractionTarget target)
        {
            if (promptSuppressed && suppressPromptTarget == target)
            {
                return;
            }

            suppressPromptTarget = target;
            promptSuppressed = true;
            if (promptView != null)
            {
                promptView.ShowMessage(string.Empty);
            }
        }

        private void ClearPromptSuppression()
        {
            suppressPromptTarget = null;
            promptSuppressed = false;
        }

        public bool TryBeginInteraction(MapInteractionTarget target)
        {
            return TryBeginInteraction(target, false);
        }

        /// <summary>
        /// skipDialogue = true：跳过剧情对话分支，直接走活动/事件流程。
        /// 用于 NPC 菜单里「一起吃晚饭」这类选项——对话结束后回落执行交互点上原定的活动，
        /// 时间消耗与次数上限和直接交互完全一致。
        /// </summary>
        private bool TryBeginInteraction(MapInteractionTarget target, bool skipDialogue)
        {
            ResolveReferences();
            if (target == null)
            {
                return false;
            }

            if (CurrentState == MapInteractionFlowState.Executing)
            {
                return true;
            }

            if (CurrentState == MapInteractionFlowState.Confirming)
            {
                return true;
            }

            if (TryCampusChildInteraction(target)) return true;
            if (SummerHomeOpening.IsActive(ResolveSessionState()))
            {
                if (target.GetComponent<RoomDoor>() != null) ExecuteTarget(target);
                else if (!CampusFieldPractice.TryInteract(target))
                    SummerRoute.Interact(FindAnyObjectByType<FullscreenMapSceneController>(), target);
                return true;
            }

            if (!skipDialogue && CampusFieldPractice.TryInteract(target)) return true;
            if (!skipDialogue && TryOpenLibraryFoldout(target)) return true;
            if (!skipDialogue && TryBeginCampusCommerce(target)) return true;
            if (!skipDialogue && TryBeginCampusLife(target)) return true;
            if (!skipDialogue && TryBeginCampusScheduleAt(target)) return true;

            // 剧情对话优先于一切：不消耗时间、不计次数、不弹确认面板。
            // 剧情组往 target.dialogue 里填资产即可，不用碰这里的流程。
            if (!skipDialogue && CampusWeekSocial.TryOpenSeat(ResolveSessionState(), target)) return true;
            if (!skipDialogue && target.dialogue != null)
            {
                BeginDialogue(target);
                return true;
            }

            // 交互点上寄宿着可见的路线活动（如地下线的「偷偷画画」）时，先让玩家选做哪件事。
            // 没有路线活动时返回 false，下面的旧流程一步不变。
            if (TryBeginStoryActivityChoice(target))
            {
                return true;
            }

            if (IsCompleted(target) && BattleMapBridge.GetDeskActivity(target)==null)
            {
                SetState(MapInteractionFlowState.Completed);

                if (completedHoldTarget == target && Time.unscaledTime >= completedHoldUntil)
                {
                    // 保持期已过且仍在原地 → 隐藏。
                    SuppressPromptFor(target);
                    ApplyVisuals();
                    return true;
                }

                if (Time.unscaledTime >= promptHoldUntil && completedHoldTarget != target)
                {
                    completedHoldTarget = target;
                    completedHoldUntil = Time.unscaledTime + 2.2f;
                    ShowPrompt("本阶段已完成：" + ResolveDisplayName(target) + "。");
                }

                ApplyVisuals();
                return true;
            }

            if (target.isExitPortal || IsExitPoint(target))
            {
                ExecuteTarget(target);
                return true;
            }

            // 事件类活动且可选项 ≥2 时，先弹选项面板；单选事件仍走原来的确认/执行。
            if (TryBeginEventChoice(target))
            {
                return true;
            }

            if (requireConfirmForActivities && IsActivityTarget(target) && !IsDirectExecuteActivity(target))
            {
                ShowConfirm(target);
                return true;
            }

            ExecuteTarget(target);
            return true;
        }

        /// <summary>
        /// 「界面即确认」的活动不走确认面板：扭蛋抽奖界面自带价格展示与扣费时机，
        /// 弹确认面板是多余的一步（2026-10-24 用户反馈）。与商店/出口一样直接执行。
        /// </summary>
        private static bool IsDirectExecuteActivity(MapInteractionTarget target)
        {
            ActivityData activity = target == null ? null : target.fallbackActivity;
            return activity != null && activity.activityType == ActivityType.Capsule;
        }

        public void ConfirmPending()
        {
            if (Time.frameCount <= confirmStartedFrame)
            {
                return;
            }

            ExecutePending();
        }

        public void CancelPending()
        {
            pendingTarget = null;
            pendingChoice = null;
            if (MapEventChoiceView.Instance != null && MapEventChoiceView.Instance.IsOpen)
            {
                MapEventChoiceView.Instance.Close();
            }
            HideConfirm();
            SetState(currentTarget == null ? MapInteractionFlowState.Idle : MapInteractionFlowState.Nearby);
            // 取消 = 放弃这次确认，提示栏要恢复（ShowConfirm 里为了收起它做过抑制）。
            ClearPromptSuppression();
            if (currentTarget != null && promptView != null)
            {
                promptView.ShowTarget(currentTarget);
            }
            else if (promptView != null)
            {
                promptView.ShowDefault();
            }

            ApplyVisuals();
        }

        public void ToggleDebug()
        {
            debugVisible = !debugVisible;
            if (debugOverlay != null)
            {
                debugOverlay.SetVisible(debugVisible);
            }

            if (promptView != null)
            {
                promptView.debugVisible = debugVisible;
            }

            if (CurrentState != MapInteractionFlowState.Confirming
                && CurrentState != MapInteractionFlowState.Executing)
            {
                SetState(debugVisible ? MapInteractionFlowState.Debug : currentTarget == null ? MapInteractionFlowState.Idle : MapInteractionFlowState.Nearby);
            }

            ApplyVisuals();
        }

        private bool TryBeginEventChoice(MapInteractionTarget target)
        {
            ActivityData activity = ResolveActivity(target);
            if (activity == null || activity.activityType != ActivityType.Event || activity.linkedEvent == null)
            {
                return false;
            }

            GameSessionState state = ResolveSessionState();
            if (state == null || state.playerState == null)
            {
                return false;
            }

            List<EventChoiceData> eligible = new List<EventChoiceData>();
            foreach (EventChoiceData choice in activity.linkedEvent.choices)
            {
                if (choice != null
                    && EventConditionResolver.AreConditionsMet(choice.requirements, state))
                {
                    eligible.Add(choice);
                }
            }

            if (eligible.Count < 2)
            {
                return false;
            }

            pendingTarget = target;
            confirmStartedFrame = Time.frameCount;
            SetState(MapInteractionFlowState.Confirming);
            if (resultView != null)
            {
                resultView.Hide();
            }

            // 面板带全屏遮罩，底部行动提示栏必须收起，否则「按 E：询问图书管理员」会从遮罩下透出来。
            SuppressPromptFor(target);

            // 面板本身替代了确认框，所以「消耗多少行动」得写进面板，不然玩家是盲选。
            string body = activity.linkedEvent.description;
            string costText = MapInteractionPromptFormatter.FormatTimeCost(
                ResolveTimeCost(target.locationAction, activity));
            if (!string.IsNullOrEmpty(costText))
            {
                body = string.IsNullOrEmpty(body) ? costText : body + "\n" + costText;
            }

            MapEventChoiceView view = MapEventChoiceView.Ensure();
            view.Open(ResolveDisplayName(target), body, eligible,
                OnEventChoicePicked, CancelPending, BuildEventPlace());
            return true;
        }

        private void OnEventChoicePicked(EventChoiceData choice)
        {
            MapInteractionTarget target = pendingTarget;
            pendingTarget = null;
            if (target == null)
            {
                pendingChoice = null;
                CancelPending();
                return;
            }

            // 与 ExecutePending 走同一道门禁：面板打开期间次数可能已被别的入口用掉，
            // 不能等玩家选完分支才发现「本阶段已用完」。
            if (IsCompleted(target))
            {
                pendingChoice = null;
                promptHoldUntil = Time.unscaledTime + 2.2f;
                CancelPending();
                ShowPrompt("该活动本阶段次数已用完，请选择其他行动。");
                return;
            }

            pendingChoice = choice;
            ExecuteTarget(target);
        }

        private void ShowConfirm(MapInteractionTarget target)
        {
            pendingTarget = target;
            confirmStartedFrame = Time.frameCount;
            SetState(MapInteractionFlowState.Confirming);
            CreateConfirmUiIfNeeded();
            // 互斥：打开确认面板时收起「行动完成」结果面板，避免两层面板同屏叠加（2026-10-14 用户截图：书桌+行动完成同屏）。
            if (resultView != null)
            {
                resultView.Hide();
            }
            if (confirmView != null)
            {
                confirmView.Show(ResolveDisplayName(target), BuildConfirmBody(target));
                var battleOption=BattleMapBridge.GetDeskActivity(target);
                var battleRequestId=Guid.NewGuid().ToString("N");
                var battleSessionId=GameApplicationRuntime.CurrentRuntimeSessionId;
                // 「确认」不再按次数禁用：用完时保持可点，由 ExecutePending 弹提示
                // （原先禁用会让按钮静默失效——「点了没反应」的主要来源）；此处显式恢复可点，
                // 防止上一次打开留下的禁用态残留。
                if(confirmView.confirmButton!=null)confirmView.confirmButton.interactable=true;
                var strategyOption=BattleMapBridge.GetStrategyActivity(target);
                var strategyRequestId=Guid.NewGuid().ToString("N");
                if(strategyOption!=null)
                {
                    var original=ResolveActivity(target);
                    string cost=MapInteractionPromptFormatter.FormatTimeCost(ResolveTimeCost(target.locationAction,original));
                    string rewards=ResolveRewardPreview(target.locationAction,original);
                    // 文案重设放在选项按钮布局之前；正文用主题默认正文色（深棕）——
                    // 原先的 <color=#F4E9D0> 是为深色底设计的，浅纸面板下「浅底浅字」看不清。
                    confirmView.Show("书桌 · 选择行动","确认：整理计划\n"+cost+"；获得："+rewards
                        +"\n\n策略练习：借用 10 张练习牌（6 种）\n消耗 1 时间；胜利数学 +2。练习牌不带出。"
                        +"\n\n习题挑战：使用当前永久牌组\n消耗 1 时间；胜利数学 +2。");
                }
                confirmView.SetBattleOption(battleOption==null?null:()=>
                {
                    if(battleSessionId!=GameApplicationRuntime.CurrentRuntimeSessionId)return;
                    var request=target.interactionPoint.CreateExecutionRequest(LocationActionSource.Map);
                    request.activity=battleOption;request.requestId=battleRequestId;
                    CancelPending();
                    var result=interactionController.locationActionExecutor.TryExecute(request);
                    ShowPrompt(result.message);
                });
                // SetStrategyOption 放到最后：它对面板/正文做按钮区（+140/+96）的高度补偿，
                // 若之后再有 Show（内部 FitBodyHeight）会覆盖补偿，导致正文压住按钮。
                confirmView.SetStrategyOption(strategyOption==null?null:()=>
                {
                    if(battleSessionId!=GameApplicationRuntime.CurrentRuntimeSessionId)return;
                    var request=target.interactionPoint.CreateExecutionRequest(LocationActionSource.Map);
                    request.activity=strategyOption;request.requestId=strategyRequestId;
                    CancelPending();
                    var result=interactionController.locationActionExecutor.TryExecute(request);
                    ShowPrompt(result.message);
                });
            }
            else
            {
                if (confirmPanel != null)
                {
                    confirmPanel.SetActive(true);
                }

                if (confirmCanvasGroup != null)
                {
                    confirmCanvasGroup.alpha = 1f;
                    confirmCanvasGroup.interactable = true;
                    confirmCanvasGroup.blocksRaycasts = true;
                }

                SetText(confirmTitleText, ResolveDisplayName(target));
                SetText(confirmBodyText, BuildConfirmBody(target));
            }

            ApplyConfirmStyle();
            // 2026-10-21 用户报「交互之后底部的提示栏还在」：
            //   原先这里写 ShowPrompt("确认执行：…")，等于把提示栏**重新点亮**。
            //   而确认面板自己已经把「确认执行：xxx」写在面板正文里了（见 confirmView.Show），
            //   底部再来一条是重复信息，还会一直挂到玩家确认/取消为止。
            //   现在：确认面板打开 = 提示栏收起，信息只在面板里出现。
            SuppressPromptFor(target);
            ApplyVisuals();
        }

        /// <summary>
        /// 播放交互点绑定的剧情对话。对话不改时间、不计次数，
        /// 结束后玩家仍可再点（剧情通常需要复听）。
        /// </summary>
        private bool BeginDialogue(MapInteractionTarget target, DialogueData overrideDialogue=null,
            System.Action after=null,System.Action<DialogueOption> onPick=null)
        {
            var data=overrideDialogue ?? target?.dialogue;
            if (target == null || data == null) return false;

            if (dialogueRunner == null)
            {
                dialogueRunner = FindAnyObjectByType<DialogueRunner>();
            }

            if (dialogueRunner == null)
            {
                // 场景里没人挂 DialogueRunner（10/23 的对话系统只做了 View 和 Data）。
                // 这里补一个宿主：Awake 里会自己 Find 场景中的 DialogueView。
                GameObject host = new GameObject("[Game] DialogueRunner");
                dialogueRunner = host.AddComponent<DialogueRunner>();
            }

            SuppressPromptFor(target);
            dialogueRunner.sessionState = ResolveSessionState();
            dialogueRunner.ClearPendingActions();
            if (dialogueRunner.view == null)
            {
                dialogueRunner.view = EnsureDialogueView();
            }

            var view=dialogueRunner.view;
            bool started = dialogueRunner.Play(data, () => {
                if(onPick!=null && view!=null) view.onOptionChosen-=onPick;
                EndDialogue(target); after?.Invoke();
            }, target.npc);
            if (!started)
            {
                ShowPrompt("对话播放失败：缺少对话界面。");
                return false;
            }
            if(onPick!=null && view!=null) view.onOptionChosen+=onPick;

            // 对话期间锁住玩法输入：否则玩家能一边看对话一边走开，
            // 结束回调回来时目标已换，提示栏和交互状态就"卡住不恢复"。
            GameplayInputGate.Acquire(this);
            dialogueGateHeld = true;
            SetState(MapInteractionFlowState.Completed);
            ApplyVisuals();
            return true;
        }

        /// <summary>
        /// 场景里原本没有 DialogueView（10/23 的对话系统只提交了脚本，没放进任何场景/预制体）。
        /// 这里按 DialogueView.BuildDefaultLayout 现场搭一套，保证第一次按 E 就能说话。
        /// </summary>
        private DialogueView EnsureDialogueView()
        {
            // 先只找激活的：FindAnyObjectByType 不保证优先返回激活实例，
            // 拿到一个未激活的 DialogueView 就等于「界面不显示」。
            DialogueView existing = FindAnyObjectByType<DialogueView>();
            if (existing == null)
            {
                existing = FindAnyObjectByType<DialogueView>(FindObjectsInactive.Include);
            }

            if (existing != null)
            {
                return existing;
            }

            // 优先用预制体（Tools → Student Growth → UI → 生成对话预制体 产出），
            // 这样布局可以直接在 Unity 里改；没有预制体才回退到代码搭建。
            GameObject prefab = Resources.Load<GameObject>("StudentGrowth/UI/DialogueView");
            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab);
                DialogueView instantiated = instance.GetComponentInChildren<DialogueView>(true);
                if (instantiated != null)
                {
                    if (instantiated.theme == null)
                    {
                        instantiated.theme = theme;
                    }

                    return instantiated;
                }

                Destroy(instance);
            }

            GameObject canvasObject = new GameObject("[UI] DialogueCanvas", typeof(RectTransform));
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 215;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 与地图 HUD 同一口径（1280×720），对话版式按原型 1.5× 排。
            scaler.referenceResolution = new Vector2(PrototypeUiKit.CanvasWidth, PrototypeUiKit.CanvasHeight);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject host = new GameObject("DialogueHost", typeof(RectTransform));
            RectTransform rect = host.transform as RectTransform;
            rect.SetParent(canvasObject.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            DialogueView view = host.AddComponent<DialogueView>();
            // Awake 里的 ResolveReferences 会把 panelRoot 兜底成自身，先清空才建得出默认布局。
            view.panelRoot = null;
            view.theme = theme;
            view.BuildDefaultLayout(rect);
            return view;
        }

        /// <summary>对话结束：放开输入、恢复提示栏与交互状态。</summary>
        private void EndDialogue(MapInteractionTarget target)
        {
            // 对话选项可以携带「结束后动作」：打开商店 / 回落执行交互点原定的活动。
            // 必须在释放输入闸门前取走，且 fallback 重入会在流程里自己管理状态。
            bool openShop = dialogueRunner != null && dialogueRunner.ConsumePendingOpenShop();
            bool fallbackActivity = dialogueRunner != null
                && dialogueRunner.ConsumePendingFallbackActivity()
                && target != null
                && target.fallbackActivity != null;

            if (dialogueGateHeld)
            {
                dialogueGateHeld = false;
                GameplayInputGate.Release(this, true);
            }

            if (target && target.npc && dialogueRunner && dialogueRunner.GiftRecipient == target.npc)
                NpcReaction.Show(target, NpcReaction.Face.Delighted);

            if (openShop)
            {
                OpenShopAfterDialogue(target);
                SetState(MapInteractionFlowState.Idle);
                ApplyVisuals();
                return;
            }

            if (fallbackActivity)
            {
                TryBeginInteraction(target, true);
                return;
            }

            if (target != null && currentTarget == target)
            {
                ClearPromptSuppression();
                if (promptView != null)
                {
                    promptView.ShowTarget(target);
                }
            }

            SetState(currentTarget == null ? MapInteractionFlowState.Idle : MapInteractionFlowState.Nearby);
            ApplyVisuals();
        }

        private void ExecutePending()        {
            if (pendingTarget == null)
            {
                CancelPending();
                return;
            }

            // The desk can reopen for its repeatable battle option. Keyboard confirmation must
            // still respect the original planning activity's per-stage use limit (GDD §5.2).
            if(IsCompleted(pendingTarget))
            {
                promptHoldUntil = Time.unscaledTime + 2.2f;
                CancelPending();
                ShowPrompt("该活动本阶段次数已用完，请选择其他行动。");
                return;
            }

            MapInteractionTarget target = pendingTarget;
            pendingTarget = null;
            ExecuteTarget(target);
        }

        private void ExecuteTarget(MapInteractionTarget target)
        {
            HideConfirm();
            if (Application.isPlaying && TryPlayDoorAnimationBeforeExecution(target))
            {
                return;
            }

            ExecuteTargetImmediate(target);
        }

        private bool TryPlayDoorAnimationBeforeExecution(MapInteractionTarget target)
        {
            if (target == null || (!target.isExitPortal && !IsExitPoint(target)))
            {
                return false;
            }

            MapDoorAnimator doorAnimator = target.GetComponent<MapDoorAnimator>();
            if (doorAnimator == null)
            {
                doorAnimator = target.GetComponentInChildren<MapDoorAnimator>(true);
            }

            if (doorAnimator == null || !doorAnimator.HasOpenAnimation)
            {
                return false;
            }

            if (doorAnimator.IsPlaying)
            {
                return true;
            }

            SetState(MapInteractionFlowState.Executing);
            ShowPrompt(string.IsNullOrEmpty(doorAnimator.openingPromptText) ? "开门中……" : doorAnimator.openingPromptText);
            ApplyVisuals();
            return doorAnimator.TryPlayOpenThen(() =>
            {
                ExecuteTargetImmediate(target);
                if (doorAnimator != null)
                {
                    doorAnimator.ResetToClosed();
                }
            });
        }

        private void ExecuteTargetImmediate(MapInteractionTarget target)
        {
            if (interactionController == null)
            {
                pendingChoice = null;
                ShowPrompt("互动控制器未初始化。");
                SetState(MapInteractionFlowState.Locked);
                ApplyVisuals();
                return;
            }

            SetState(MapInteractionFlowState.Executing);
            LocationActionExecutionResult result = interactionController.TryInteract(target, pendingChoice);
            pendingChoice = null;
            bool exit = target != null && (target.isExitPortal || target.unlimitedUses || IsExitPoint(target));
            if (result != null && result.success)
            {
                // 行动完成的听觉反馈。开门/传送有自己的门声，这里不重复。
                if (!exit)
                {
                    Sfx.Ui.Confirm();
                }
                if (!exit && !result.shouldOpenBattle)
                {
                    MarkCompleted(target);
                    // 交互过的目标：结果提示淡出后**保持隐藏**，直到玩家离开它。
                    // （可重复交互的点位 IsCompleted 恒为 false，不抑制的话下一帧就会
                    //  重新显示行动提示，表现为"提示栏一直在"。）
                    suppressPromptTarget = target;
                    promptSuppressed = false;
                }

                SetState(exit ? MapInteractionFlowState.Idle : MapInteractionFlowState.Completed);
                if (result.shouldOpenCapsule)
                {
                    // 扭蛋自带全屏界面，「开始扭蛋抽奖」的行动提示条是多余弹窗（2026-10-24
                    // 用户反馈），直接抑制；玩家离开机台前不重新点亮。
                    SuppressPromptFor(target);
                }
                else
                {
                    // 执行结果提示给 2.2 秒保持期，不被下一帧的面向刷新覆盖。
                    // 注意：抑制（suppress）只影响**下一帧起**的显示，这句结果提示必须照常出现，
                    // 否则玩家看不到"做了什么/得到什么"。
                    promptHoldUntil = Time.unscaledTime + 2.2f;
                    ShowPrompt(result.message);
                }

                RefreshHudIfNeeded(result);
                ShowShopIfNeeded(result);
                ShowCapsuleIfNeeded(result);
                ShowDialogueIfNeeded(result);
                ShowActivityResultIfNeeded(result, exit);
            }
            else
            {
                SetState(MapInteractionFlowState.Locked);
                ShowPrompt(result == null || string.IsNullOrEmpty(result.message) ? "互动无法执行。" : result.message);
            }

            ApplyVisuals();
        }

        private void MarkCompleted(MapInteractionTarget target)
        {
            if (!ShouldTrackCompletion(target))
            {
                return;
            }

            string key = GetInteractionKey(target);
            if (!string.IsNullOrEmpty(key) && !completedInteractionKeys.Contains(key))
            {
                completedInteractionKeys.Add(key);
            }

            GameSessionState state = ResolveSessionState();
            if (state == null || state.locationState == null || string.IsNullOrEmpty(key))
            {
                return;
            }

            if (!state.locationState.actionUseCount.ContainsKey(key))
            {
                state.locationState.actionUseCount[key] = 0;
            }

            state.locationState.actionUseCount[key]++;
        }

        /// <summary>
        /// 本阶段是否已用尽次数（= 不可再执行）。GDD §5.2：执行门禁看「本阶段次数」——
        /// 计数由 StageController.StartStage 在进阶段时清空，上限取 maxUsesPerStage
        /// （负数 = 不限次数，如睡觉）。
        /// </summary>
        private bool IsCompleted(MapInteractionTarget target)
        {
            if (!ShouldTrackCompletion(target))
            {
                return false;
            }

            string key = GetInteractionKey(target);
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            int maxUses = ResolveMaxUsesPerStage(target);
            if (maxUses < 0)
            {
                return false;
            }

            GameSessionState state = ResolveSessionState();
            if (state != null
                && state.locationState != null
                && state.locationState.actionUseCount.TryGetValue(key, out int count))
            {
                return count >= maxUses;
            }

            // 计数不可用（sessionState 未挂载）时的兜底：本次运行内记录过即视为完成。
            return completedInteractionKeys.Contains(key);
        }

        /// <summary>
        /// 读取该互动的每阶段次数上限：优先 LocationActionData（GDD §5.2 指定），
        /// 其次 ActivityData。0 按 1 处理（旧资产兼容）；负数 = 不限次数。
        /// </summary>
        private static int ResolveMaxUsesPerStage(MapInteractionTarget target)
        {
            // 门 / 传送点：不限次数（不写计数，也就谈不上用完）。
            if (target != null && target.unlimitedUses)
            {
                return -1;
            }

            int configured = 0;
            if (target != null && target.locationAction != null)
            {
                configured = target.locationAction.maxUsesPerStage;
            }
            else
            {
                ActivityData activity = ResolveActivity(target);
                if (activity != null)
                {
                    configured = activity.maxUsesPerStage;
                }
            }

            return configured == 0 ? 1 : configured;
        }

        private static bool ShouldTrackCompletion(MapInteractionTarget target)
        {
            if (target == null || target.isExitPortal || target.unlimitedUses || IsExitPoint(target))
            {
                return false;
            }

            ActivityData activity = ResolveActivity(target);
            if (activity == null && target.locationAction == null)
            {
                // 既没有活动也没有 LocationAction 的目标只是占位（例如早期未做完的家具）。
                // 不计数，避免「点一次就提示本阶段已完成」。
                return false;
            }

            return activity == null || activity.activityType != ActivityType.Shop;
        }

        private void ApplyVisuals()
        {
            if (stateVisuals == null)
            {
                return;
            }

            bool paperDesk = gameObject.scene.name == "HomeStudyRoomScene" && SummerHomeOpening.IsActive(ResolveSessionState());
            for (int i = 0; i < stateVisuals.Length; i++)
            {
                MapInteractionStateVisual visual = stateVisuals[i];
                if (visual == null)
                {
                    continue;
                }

                MapInteractionTarget target = visual.target;
                bool isCurrent = target != null && target == currentTarget;
                // This desk already has a live E bubble. Do not also tint its furniture or
                // pop a second yellow marker. Preserve the resolver, hit box and debug layer.
                bool hasDeskKey = paperDesk && isCurrent && target.interactionId == "activity_home_desk_plan";
                visual.Apply(isCurrent && !hasDeskKey, debugVisible, IsCompleted(target), CurrentState == MapInteractionFlowState.Locked && isCurrent);
            }
        }

        private void ResolveReferences()
        {
            if (interactionController == null)
            {
                interactionController = FindAnyObjectByType<MapInteractionController>();
            }

            if (promptView == null)
            {
                promptView = FindAnyObjectByType<MapInteractionPromptView>();
            }

            if (debugOverlay == null)
            {
                debugOverlay = FindAnyObjectByType<MapDebugOverlayView>();
            }

            if (sceneTransitionController == null)
            {
                sceneTransitionController = FindAnyObjectByType<SceneTransitionController>();
            }

            if (dialogueView == null)
            {
                dialogueView = FindAnyObjectByType<MapDialogueView>();
            }

            if (shopView == null)
            {
                shopView = FindAnyObjectByType<MapShopView>();
            }

            if (confirmView == null)
            {
                confirmView = FindAnyObjectByType<MapInteractionConfirmView>();
            }

            SyncLegacyConfirmFields();

            if (resultView == null)
            {
                resultView = FindAnyObjectByType<MapActivityResultView>();
            }

            if (sessionState == null && sceneTransitionController != null)
            {
                sessionState = sceneTransitionController.sessionState;
            }

            if (stateVisuals == null || stateVisuals.Length == 0)
            {
                stateVisuals = FindObjectsByType<MapInteractionStateVisual>(FindObjectsInactive.Exclude);
            }
        }

        private GameSessionState ResolveSessionState()
        {
            if (sessionState == null && sceneTransitionController != null)
            {
                sessionState = sceneTransitionController.sessionState;
            }

            return sessionState;
        }

        private void BindConfirmViewActions()
        {
            if (confirmView == null)
            {
                return;
            }

            confirmView.BindActions(ConfirmPending, CancelPending);
        }

        private void SyncLegacyConfirmFields()
        {
            if (confirmView == null)
            {
                return;
            }

            confirmPanel = confirmView.panelRoot;
            confirmPanelStyle = confirmView.panelStyle;
            confirmCanvasGroup = confirmView.canvasGroup;
            confirmTitleText = confirmView.titleText;
            confirmBodyText = confirmView.bodyText;
            confirmButton = confirmView.confirmButton;
            cancelButton = confirmView.cancelButton;
            confirmButtonIcon = confirmView.confirmButtonIcon;
            cancelButtonIcon = confirmView.cancelButtonIcon;
        }

        private void BindLegacyConfirmButtons()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveListener(ConfirmPending);
                confirmButton.onClick.AddListener(ConfirmPending);
            }

            if (cancelButton != null)
            {
                cancelButton.onClick.RemoveListener(CancelPending);
                cancelButton.onClick.AddListener(CancelPending);
            }
        }

        private void CreateConfirmUiIfNeeded()
        {
            if (confirmView != null)
            {
                confirmView.theme = theme;
                BindConfirmViewActions();
                SyncLegacyConfirmFields();
                ApplyConfirmStyle();
                return;
            }

            if (confirmPanel != null)
            {
                confirmView=confirmPanel.GetComponent<MapInteractionConfirmView>();
                if(confirmView==null)confirmView=confirmPanel.AddComponent<MapInteractionConfirmView>();
                confirmView.panelRoot=confirmPanel;confirmView.panelStyle=confirmPanelStyle;confirmView.canvasGroup=confirmCanvasGroup;
                confirmView.titleText=confirmTitleText;confirmView.bodyText=confirmBodyText;
                confirmView.confirmButton=confirmButton;confirmView.cancelButton=cancelButton;
                confirmView.confirmButtonIcon=confirmButtonIcon;confirmView.cancelButtonIcon=cancelButtonIcon;confirmView.theme=theme;
                BindConfirmViewActions();
                ApplyConfirmStyle();
                return;
            }

            Canvas canvas = MapUiFactory.EnsureRuntimeCanvas();
            RectTransform canvasRect = canvas == null ? null : canvas.transform as RectTransform;
            if (canvasRect == null)
            {
                return;
            }

            confirmView = MapUiFactory.CreateInteractionConfirmView(canvasRect);
            confirmView.theme = theme;
            BindConfirmViewActions();
            SyncLegacyConfirmFields();
            ApplyConfirmStyle();
        }

        private void ShowDialogueIfNeeded(LocationActionExecutionResult result)
        {
            if (result == null || !result.shouldOpenDialogue || result.activityResult == null)
            {
                return;
            }

            CreateDialogueUiIfNeeded();
            if (dialogueView != null)
            {
                dialogueView.theme = theme;
                dialogueView.Show(result.activityResult);
            }
        }

        private void ShowShopIfNeeded(LocationActionExecutionResult result)
        {
            if (result == null || !result.shouldOpenShop)
            {
                return;
            }

            CreateShopUiIfNeeded();
            if (shopView != null)
            {
                shopView.theme = theme;
                shopView.Configure(ResolveSessionState(), FindAnyObjectByType<FullscreenMapHudView>());
                // 活动路径打开商店后关门就回地图，别继承对话那条线的「关店回菜单」回调。
                shopView.SetCloseCallback(null);
                shopView.Show();
            }
        }

        /// <summary>
        /// 对话选项 openShop 的落点：与 ShowShopIfNeeded 同一套打开逻辑，只是不经过活动执行。
        ///
        /// 2026-10-27：关掉商店要回到对话菜单（用户指定）。售货员那条线是
        /// 「菜单 → 看看货架 → 商店 → 关掉 → 接着聊」，不该一关店就把玩家丢回地图。
        /// </summary>
        private void OpenShopAfterDialogue(MapInteractionTarget target)
        {
            CreateShopUiIfNeeded();
            if (shopView != null)
            {
                shopView.theme = theme;
                shopView.Configure(ResolveSessionState(), FindAnyObjectByType<FullscreenMapHudView>());
                shopView.SetCloseCallback(target != null && target.dialogue != null
                    ? (Action)(() => ReturnToDialogueAfterShop(target))
                    : null);
                shopView.Show();
            }
        }

        /// <summary>商店关掉之后把菜单对话接回来（关店不结束整段对话）。</summary>
        private void ReturnToDialogueAfterShop(MapInteractionTarget target)
        {
            if (target == null || target.dialogue == null)
            {
                SetState(MapInteractionFlowState.Idle);
                ApplyVisuals();
                return;
            }

            BeginDialogue(target);
        }

        /// <summary>
        /// 扭蛋机交互的落点（ActivityType.Capsule → shouldOpenCapsule）。
        /// 卡包配置与奖励卡池都按约定路径加载，缺资产时明确提示而不是静默失败。
        /// </summary>
        private void ShowCapsuleIfNeeded(LocationActionExecutionResult result)
        {
            if (result == null || !result.shouldOpenCapsule)
            {
                return;
            }

            CapsulePackData pack = Resources.Load<CapsulePackData>("StudentGrowth/NPC/capsule_pack_default");
            if (pack == null)
            {
                Debug.LogWarning("[Capsule] 缺少卡包配置 Resources/StudentGrowth/NPC/capsule_pack_default");
                return;
            }

            CardPoolData poolData = CardPoolCatalog.Find("pool_reward");
            if (poolData == null || poolData.cards == null || poolData.cards.Count == 0)
            {
                Debug.LogWarning("[Capsule] 缺少奖励卡池 pool_reward");
                return;
            }

            // 专属画布（Ensure 内自建）：挂错画布会导致按钮收不到点击（2026-10-25）。
            if (capsuleView == null)
            {
                capsuleView = CapsuleView.Ensure();
                capsuleView.theme = theme;
            }

            capsuleView.Open(ResolveSessionState(), pack, poolData.cards);
        }

        private void ShowActivityResultIfNeeded(LocationActionExecutionResult result, bool exit)
        {
            if (result == null
                || exit
                || result.activity == null
                || result.isSleepActivity
                || result.shouldOpenShop
                || result.shouldOpenCapsule
                || result.shouldOpenDialogue
                || result.shouldOpenBattle)
            {
                return;
            }

            CreateActivityResultUiIfNeeded();
            if (resultView != null)
            {
                resultView.theme = theme;
                resultView.Show(result);
            }
        }

        private void CreateDialogueUiIfNeeded()
        {
            if (dialogueView != null)
            {
                return;
            }

            RectTransform canvasRect = ResolveCanvasRect();
            if (canvasRect == null)
            {
                return;
            }

            dialogueView = MapUiFactory.CreateDialogueView(canvasRect);
            dialogueView.theme = theme;
            dialogueView.ApplyStyle();
        }

        private void CreateShopUiIfNeeded()
        {
            if (shopView != null)
            {
                return;
            }

            RectTransform canvasRect = ResolveCanvasRect();
            if (canvasRect == null)
            {
                return;
            }

            shopView = MapUiFactory.CreateShopView(canvasRect);
            shopView.theme = theme;
            shopView.ApplyStyle();
        }

        private void CreateActivityResultUiIfNeeded()
        {
            if (resultView != null)
            {
                return;
            }

            RectTransform canvasRect = ResolveCanvasRect();
            if (canvasRect == null)
            {
                return;
            }

            resultView = MapUiFactory.CreateActivityResultView(canvasRect);
            resultView.theme = theme;
            resultView.ApplyStyle();
        }

        private static RectTransform ResolveCanvasRect()
        {
            Canvas canvas = MapUiFactory.EnsureRuntimeCanvas();
            return canvas == null ? null : canvas.transform as RectTransform;
        }

        private void ApplyConfirmStyle()
        {
            if (confirmView != null)
            {
                confirmView.theme = theme;
                confirmView.ApplyStyle();
                SyncLegacyConfirmFields();
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            if (confirmPanel != null)
            {
                if (confirmPanelStyle == null)
                {
                    confirmPanelStyle = confirmPanel.GetComponent<PixelPanel>();
                    if (confirmPanelStyle == null)
                    {
                        Image image = confirmPanel.GetComponent<Image>();
                        if (image == null)
                        {
                            image = confirmPanel.AddComponent<Image>();
                        }

                        confirmPanelStyle = confirmPanel.AddComponent<PixelPanel>();
                        confirmPanelStyle.background = image;
                    }
                }

                confirmPanelStyle.theme = resolved;
                confirmPanelStyle.variant = GameUiPanelVariant.Standard;
                confirmPanelStyle.ApplyStyle();

                if (confirmCanvasGroup == null)
                {
                    confirmCanvasGroup = UiAnimationHelper.EnsureCanvasGroup(confirmPanel);
                }
            }

            GameUiStyle.ApplyPixelText(confirmTitleText, resolved, GameUiTextStyle.Subtitle);
            GameUiStyle.ApplyPixelText(confirmBodyText, resolved, GameUiTextStyle.Body);
            ApplyConfirmButton(confirmButton, confirmButtonIcon, resolved.confirmIcon);
            ApplyConfirmButton(cancelButton, cancelButtonIcon, resolved.cancelIcon);
        }

        private void ApplyConfirmButton(Button button, Image icon, Sprite iconSprite)
        {
            if (button == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null)
            {
                pixelButton.theme = theme;
                pixelButton.ApplyStyle();
            }
            else
            {
                GameUiStyle.ApplyButton(button, button.targetGraphic as Image, theme);
                GameUiStyle.ApplyPixelText(button.GetComponentInChildren<Text>(true), theme, GameUiTextStyle.ButtonText, true);
            }

            ApplyIcon(icon, iconSprite, resolved.inverseText);
        }

        private static void ApplyIcon(Image icon, Sprite sprite, Color color)
        {
            if (icon == null)
            {
                return;
            }

            icon.sprite = sprite;
            icon.color = color;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private void HideConfirm()
        {
            if (confirmView != null)
            {
                confirmView.Hide();
                SyncLegacyConfirmFields();
                return;
            }

            if (confirmCanvasGroup != null)
            {
                confirmCanvasGroup.alpha = 0f;
                confirmCanvasGroup.interactable = false;
                confirmCanvasGroup.blocksRaycasts = false;
            }

            if (confirmPanel != null)
            {
                confirmPanel.SetActive(false);
            }
        }

        private void SetState(MapInteractionFlowState state)
        {
            CurrentState = state;
        }

        private void ShowPrompt(string message)
        {
            if (promptView != null)
            {
                promptView.ShowMessage(message);
            }
        }

        private static void RefreshHudIfNeeded(LocationActionExecutionResult result)
        {
            if (result == null || !result.shouldRefreshUi)
            {
                return;
            }

            FullscreenMapHudView hud = FindAnyObjectByType<FullscreenMapHudView>();
            if (hud != null)
            {
                hud.Refresh();
            }
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }

        private static bool IsActivityTarget(MapInteractionTarget target)
        {
            // 房间门虽然也标成 LocationAction（这样能进统一交互系统），但它不是"活动"：
            // 不耗时间、没有次数限制、不需要确认面板。按 E 直接开门。
            if (target != null && target.GetComponent<RoomDoor>() != null)
            {
                return false;
            }

            return target != null
                && !target.isExitPortal
                && (target.fallbackActivity != null
                    || target.locationAction != null
                    || target.interactionPoint == null
                    || target.interactionPoint.interactionType == MapInteractionType.LocationAction);
        }

        private static bool IsExitPoint(MapInteractionTarget target)
        {
            return target != null
                && target.interactionPoint != null
                && target.interactionPoint.interactionType == MapInteractionType.ReturnToMainUi;
        }

        private static string ResolveDisplayName(MapInteractionTarget target)
        {
            if (target == null)
            {
                return "互动";
            }

            if (!string.IsNullOrEmpty(target.displayName))
            {
                return target.displayName;
            }

            return target.interactionPoint == null || string.IsNullOrEmpty(target.interactionPoint.displayName)
                ? "互动"
                : target.interactionPoint.displayName;
        }

        /// <summary>
        /// 事件卡左上角的时间/地点上下文：由调用方从当前会话读取，不写死剧情。
        /// sessionState 缺失时返回 null，由面板回落到「校园 · 放学后」。
        /// </summary>
        private string BuildEventPlace()
        {
            if (sessionState == null)
            {
                return null;
            }

            string location = LocationDisplayName(sessionState.locationState.currentLocationId);
            string period = TimeActionRules.GetPeriodDisplayName(sessionState.timeActionState.currentPeriod);
            string day = "第 " + sessionState.timeActionState.currentDay + " 天";
            return string.IsNullOrEmpty(location) ? day + " · " + period : day + " · " + period + " · " + location;
        }

        private static string LocationDisplayName(string locationId)
        {
            switch (locationId)
            {
                case "location_home": return "家";
                case "location_school": return "学校";
                case "location_shop": return "商店";
                case "location_park": return "公园";
                case "location_library": return "图书馆";
                case "location_club": return "社团活动室";
                default: return string.IsNullOrEmpty(locationId) ? null : locationId;
            }
        }

        private string BuildConfirmBody(MapInteractionTarget target)
        {
            if (target == null)
            {
                return "确认执行该互动？";
            }

            ActivityData activity = ResolveActivity(target);
            LocationActionData action = target.locationAction;
            StringBuilder builder = new StringBuilder();

            string description = ResolveConfirmDescription(target, action, activity);
            if (!string.IsNullOrEmpty(description))
            {
                AppendSection(builder, "行动说明");
                builder.Append("<color=");
                builder.Append(ValueColor);
                builder.Append(">");
                builder.Append(description);
                builder.AppendLine("</color>");
                builder.AppendLine();
            }

            AppendSection(builder, "消耗");
            int timeCost = ResolveTimeCost(action, activity);
            AppendRow(builder, "行动值", MapInteractionPromptFormatter.FormatTimeCost(timeCost));
            TimeActionState timeState = ResolveSessionState() == null ? null : ResolveSessionState().timeActionState;
            if (timeState != null)
            {
                if (IsHomeSleepActivity(activity))
                {
                    string sleepDestination = timeState.currentPeriod == TimePeriod.Night
                        ? "次日早晨"
                        : TimeActionRules.GetPeriodDisplayName((TimePeriod)((int)timeState.currentPeriod + 1));
                    AppendRow(builder, "预计", "睡眠后进入" + sleepDestination);
                }
                else
                {
                    TimeActionPreview preview = TimeActionRules.Preview(timeState, Mathf.Max(0, timeCost));
                    string previewText = preview.canConsume
                        ? TimeActionRules.GetPeriodDisplayName(preview.periodAfter) + " · " + preview.actionPointsAfter + "/3"
                        : preview.message;
                    AppendRow(builder, "预计", previewText);
                }
            }
            if (action != null && action.energyCost > 0)
            {
                AppendRow(builder, "精力", "-" + action.energyCost);
            }

            if (action != null && action.moneyCost > 0)
            {
                AppendRow(builder, "金钱", "-" + action.moneyCost);
            }

            builder.AppendLine();

            string rewardPreview = ResolveRewardPreview(action, activity);
            AppendSection(builder, "预期结果");
            AppendRow(builder, "获得", string.IsNullOrEmpty(rewardPreview) ? "无明确奖励预览" : rewardPreview);
            builder.AppendLine();

            AppendHint(builder, "Enter / E 确认，Esc 取消。");
            return builder.ToString();
        }

        private static ActivityData ResolveActivity(MapInteractionTarget target)
        {
            if (target == null)
            {
                return null;
            }

            if (target.fallbackActivity != null)
            {
                return target.fallbackActivity;
            }

            return target.locationAction == null ? null : target.locationAction.linkedActivity;
        }

        private static int ResolveTimeCost(LocationActionData action, ActivityData activity)
        {
            if (action != null)
            {
                return action.timeCost;
            }

            return activity == null ? 0 : activity.timeCost;
        }

        private static bool IsHomeSleepActivity(ActivityData activity)
        {
            return activity != null
                && activity.activityType == ActivityType.Rest
                && !string.IsNullOrEmpty(activity.activityId)
                && activity.activityId.IndexOf("sleep", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ResolveRewardPreview(LocationActionData action, ActivityData activity)
        {
            string actionPreview = MapInteractionPromptFormatter.BuildRewardPreview(action);
            if (!string.IsNullOrEmpty(actionPreview))
            {
                return actionPreview;
            }

            return MapInteractionPromptFormatter.BuildRewardPreview(activity);
        }

        private static string ResolveConfirmDescription(MapInteractionTarget target, LocationActionData action, ActivityData activity)
        {
            if (action != null)
            {
                if (!string.IsNullOrEmpty(action.confirmMessage))
                {
                    return action.confirmMessage;
                }

                if (!string.IsNullOrEmpty(action.description))
                {
                    return action.description;
                }
            }

            if (activity != null && !string.IsNullOrEmpty(activity.description))
            {
                return activity.description;
            }

            if (target != null && target.interactionPoint != null && !string.IsNullOrEmpty(target.interactionPoint.description))
            {
                return target.interactionPoint.description;
            }

            return target == null ? string.Empty : target.promptText;
        }

        private static void AppendSection(StringBuilder builder, string title)
        {
            builder.Append("<color=");
            builder.Append(HeaderColor);
            builder.Append(">■ ");
            builder.Append(title);
            builder.AppendLine("</color>");
        }

        private static void AppendRow(StringBuilder builder, string label, string value)
        {
            builder.Append("<color=");
            builder.Append(LabelColor);
            builder.Append(">");
            builder.Append(label);
            builder.Append("</color>  <color=");
            builder.Append(ValueColor);
            builder.Append(">");
            builder.Append(value);
            builder.AppendLine("</color>");
        }

        private static void AppendHint(StringBuilder builder, string value)
        {
            builder.Append("<color=");
            builder.Append(HintColor);
            builder.Append(">");
            builder.Append(value);
            builder.AppendLine("</color>");
        }

        private static string GetInteractionKey(MapInteractionTarget target)
        {
            if (target == null)
            {
                return string.Empty;
            }

            MapInteractionPoint point = target.interactionPoint;
            if (point != null && !string.IsNullOrEmpty(point.actionId))
            {
                return point.locationId + ":" + point.actionId;
            }

            return string.IsNullOrEmpty(target.interactionId) ? target.name : target.interactionId;
        }

        private bool IsKeyPressed(KeyCode legacyKey, string inputSystemKey)
        {
            if (!legacyInputBlocked)
            {
                try
                {
                    if (Input.GetKeyDown(legacyKey))
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    legacyInputBlocked = true;
                }
            }

            return ReadInputSystemKey(inputSystemKey, "wasPressedThisFrame");
        }

        private static bool ReadInputSystemKey(string keyPropertyName, string statePropertyName)
        {
            Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            if (keyboardType == null)
            {
                return false;
            }

            object keyboard = keyboardType.GetProperty("current")?.GetValue(null, null);
            if (keyboard == null)
            {
                return false;
            }

            object key = keyboardType.GetProperty(keyPropertyName)?.GetValue(keyboard, null);
            if (key == null)
            {
                return false;
            }

            object value = key.GetType().GetProperty(statePropertyName)?.GetValue(key, null);
            return value is bool pressed && pressed;
        }
    }
}
