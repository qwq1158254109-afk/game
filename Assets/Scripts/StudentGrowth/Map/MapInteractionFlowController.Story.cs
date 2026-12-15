using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 地图交互流程里的剧情部分（2026-11-16，剧情 P2）：
    ///   1. 地图空闲时自动弹出条件满足的剧情事件（StoryEventData）；
    ///   2. 交互点上寄宿的路线活动（StoryActivityData）——有可见的路线活动时先让玩家选做哪件事。
    /// 两件事在没有任何剧情资产 / 标记时都不介入，旧流程一步不变。
    /// </summary>
    public sealed partial class MapInteractionFlowController
    {
        /// <summary>两次「有没有该弹的事件」检查之间的间隔。事件不需要逐帧响应。</summary>
        private const float StoryEventCheckInterval = 0.5f;

        private float nextStoryEventCheck;
        /// <summary>路线活动面板里的选项 → 对应活动。面板关掉即清空。</summary>
        private readonly Dictionary<EventChoiceData, ActivityData> storyChoiceActivities = new Dictionary<EventChoiceData, ActivityData>();
        /// <summary>玩家在路线活动面板里选了交互点原本的活动：下一次进入交互流程时不再弹这个面板。</summary>
        private bool bypassStoryActivityChoice;

        // ---------- 剧情事件 ----------

        private void TryPlayPendingStoryEvent()
        {
            if (dialogueGateHeld || Time.unscaledTime < nextStoryEventCheck)
            {
                return;
            }

            nextStoryEventCheck = Time.unscaledTime + StoryEventCheckInterval;
            if (!CanInterruptForStoryEvent())
            {
                return;
            }

            GameSessionState state = ResolveSessionState();
            StoryEventData storyEvent = StoryEventDirector.FindPending(state);
            if (storyEvent == null)
            {
                return;
            }

            DialogueRunner runner = EnsureDialogueRunner(state);
            if (runner.view == null)
            {
                // 对话界面还没就绪：不记「已看过」，过一会儿再试。
                nextStoryEventCheck = Time.unscaledTime + 3f;
                return;
            }

            if (!runner.Play(StoryEventDirector.GetDialogue(storyEvent, state), EndStoryEvent))
            {
                nextStoryEventCheck = Time.unscaledTime + 3f;
                return;
            }

            // 仅在对话已成功打开后记账；必须先于玩家下一次输入，避免失败重试重复发奖励。
            StoryEventDirector.Begin(storyEvent, state);
            if (currentTarget != null)
            {
                SuppressPromptFor(currentTarget);
            }

            GameplayInputGate.Acquire(this);
            dialogueGateHeld = true;
            ApplyVisuals();
        }

        /// <summary>只在玩家手上没有别的界面时打断：不抢确认框、结果面板、成长报告、选项面板和战斗。</summary>
        private bool CanInterruptForStoryEvent()
        {
            if (GameplayInputGate.IsBlocked
                || CurrentState == MapInteractionFlowState.Confirming
                || CurrentState == MapInteractionFlowState.Executing
                || Time.unscaledTime < promptHoldUntil)
            {
                return false;
            }

            if (resultView != null && IsShown(resultView.panelRoot))
            {
                return false;
            }

            if (stageReportView != null && IsShown(stageReportView.panelRoot))
            {
                return false;
            }

            if (MapEventChoiceView.Instance != null && MapEventChoiceView.Instance.IsOpen)
            {
                return false;
            }

            GameSessionState state = ResolveSessionState();
            return state != null && !state.BattleFlow.BlocksSave && !StageReportQueue.HasPending;
        }

        private void EndStoryEvent()
        {
            // 2026-11-25：剧情对话的选项同样可以带「结束后动作」（打开商店 / 执行交互点原定活动）。
            // 原来这里不取，标记会一直留在 DialogueRunner 上，漏到下一段 NPC 对话结束时才生效。
            // 必须在放开输入闸门前取走。剧情事件没有交互点，所以「执行原定活动」在这里无处执行，只清掉标记。
            bool openShop = dialogueRunner != null && dialogueRunner.ConsumePendingOpenShop();
            if (dialogueRunner != null)
            {
                dialogueRunner.ConsumePendingFallbackActivity();
            }

            if (dialogueGateHeld)
            {
                dialogueGateHeld = false;
                GameplayInputGate.Release(this, true);
            }

            // 选项可能改了属性和标记：HUD 要跟上，接下来的事件（选择之后的反应）也应尽快接上。
            RefreshStoryHud();
            if (openShop)
            {
                OpenShopAfterDialogue(null);
                ClearPromptSuppression();
                SetState(MapInteractionFlowState.Idle);
                ApplyVisuals();
                return;
            }

            nextStoryEventCheck = Time.unscaledTime + 0.2f;
            ClearPromptSuppression();
            if (currentTarget != null && promptView != null)
            {
                promptView.ShowTarget(currentTarget);
            }

            SetState(currentTarget == null ? MapInteractionFlowState.Idle : MapInteractionFlowState.Nearby);
            ApplyVisuals();
        }

        private DialogueRunner EnsureDialogueRunner(GameSessionState state)
        {
            if (dialogueRunner == null)
            {
                dialogueRunner = FindAnyObjectByType<DialogueRunner>();
            }

            if (dialogueRunner == null)
            {
                GameObject host = new GameObject("[Game] DialogueRunner");
                dialogueRunner = host.AddComponent<DialogueRunner>();
            }

            dialogueRunner.sessionState = state;
            dialogueRunner.ClearPendingActions();
            if (dialogueRunner.view == null)
            {
                dialogueRunner.view = EnsureDialogueView();
            }

            return dialogueRunner;
        }

        // ---------- 路线活动 ----------

        /// <summary>
        /// 交互点上有可见的路线活动时，先弹面板让玩家选做哪件事。
        /// 返回 true 表示已接管这次交互；没有路线活动时返回 false，旧流程照常走。
        /// </summary>
        private bool TryBeginStoryActivityChoice(MapInteractionTarget target)
        {
            if (bypassStoryActivityChoice)
            {
                bypassStoryActivityChoice = false;
                return false;
            }

            ActivityData host = ResolveActivity(target);
            GameSessionState state = ResolveSessionState();
            if (host == null || state == null || target.interactionPoint == null
                || string.IsNullOrEmpty(host.activityId))
            {
                return false;
            }

            List<StoryActivityData> extras = StoryActivityCatalog.FindFor(host.activityId, state);
            if (extras.Count == 0)
            {
                return false;
            }

            storyChoiceActivities.Clear();
            List<EventChoiceData> choices = new List<EventChoiceData>();
            // 原本的活动次数用完时不再列出，只剩路线活动可选。
            if (!IsCompleted(target))
            {
                choices.Add(BuildStoryChoice(host));
            }

            foreach (StoryActivityData extra in extras)
            {
                choices.Add(BuildStoryChoice(extra));
            }

            pendingTarget = target;
            confirmStartedFrame = Time.frameCount;
            SetState(MapInteractionFlowState.Confirming);
            if (resultView != null)
            {
                resultView.Hide();
            }

            SuppressPromptFor(target);
            MapEventChoiceView.Ensure().Open(
                // 标题不用交互点的名字：它就是原活动的名字（「整理计划」），会和第一条选项重复。
                "选择行动",
                "想做点什么？每件事都会消耗各自的行动次数。",
                choices,
                OnStoryActivityPicked,
                CancelPending,
                BuildEventPlace());
            return true;
        }

        private EventChoiceData BuildStoryChoice(ActivityData activity)
        {
            string cost = MapInteractionPromptFormatter.FormatTimeCost(Mathf.Max(0, activity.timeCost));
            EventChoiceData choice = new EventChoiceData
            {
                choiceText = string.IsNullOrEmpty(cost) ? activity.displayName : activity.displayName + "（" + cost + "）",
                rewards = BuildChoiceRewardPreview(activity.fixedRewards)
            };
            storyChoiceActivities[choice] = activity;
            return choice;
        }

        /// <summary>
        /// 选项行右侧只有一行的宽度，放不下五六条效果。这份列表只用于显示（执行走的是活动本身的 fixedRewards）：
        /// 语数英三科数值相同时合并成一条「三科 ±N」。
        /// </summary>
        private static List<RewardData> BuildChoiceRewardPreview(List<RewardData> rewards)
        {
            List<RewardData> preview = new List<RewardData>(rewards);
            RewardData chinese = FindSubjectReward(preview, PlayerStatKey.Chinese);
            RewardData math = FindSubjectReward(preview, PlayerStatKey.Math);
            RewardData english = FindSubjectReward(preview, PlayerStatKey.English);
            if (chinese == null || math == null || english == null
                || chinese.value != math.value || math.value != english.value)
            {
                return preview;
            }

            int index = preview.IndexOf(chinese);
            preview.Remove(math);
            preview.Remove(english);
            preview[index] = new RewardData
            {
                rewardType = RewardType.AddPlayerStat,
                targetStat = PlayerStatKey.Chinese,
                value = chinese.value,
                description = "三科 " + MapInteractionPromptFormatter.SignedValue(chinese.value)
            };
            return preview;
        }

        private static RewardData FindSubjectReward(List<RewardData> rewards, PlayerStatKey subject)
        {
            foreach (RewardData reward in rewards)
            {
                if (reward != null && reward.rewardType == RewardType.AddPlayerStat && reward.targetStat == subject)
                {
                    return reward;
                }
            }

            return null;
        }

        private void OnStoryActivityPicked(EventChoiceData choice)
        {
            MapInteractionTarget target = pendingTarget;
            ActivityData picked = null;
            if (choice != null)
            {
                storyChoiceActivities.TryGetValue(choice, out picked);
            }

            storyChoiceActivities.Clear();
            CancelPending();
            if (target == null || picked == null)
            {
                return;
            }

            if (!(picked is StoryActivityData))
            {
                // 选的是交互点原本的活动：回到旧流程（确认框 / 直接执行），只是这一次不再弹本面板。
                bypassStoryActivityChoice = true;
                TryBeginInteraction(target, true);
                bypassStoryActivityChoice = false;
                return;
            }

            if (interactionController == null || interactionController.locationActionExecutor == null)
            {
                ShowPrompt("互动控制器未初始化。");
                return;
            }

            LocationActionExecutionRequest request = target.interactionPoint.CreateExecutionRequest(LocationActionSource.Map);
            request.activity = picked;
            request.requestId = Guid.NewGuid().ToString("N");
            LocationActionExecutionResult result = interactionController.locationActionExecutor.TryExecute(request);
            promptHoldUntil = Time.unscaledTime + 2.2f;
            if (result != null && result.success)
            {
                Sfx.Ui.Confirm();
                suppressPromptTarget = target;
                promptSuppressed = false;
                SetState(MapInteractionFlowState.Completed);
                ShowPrompt(result.message);
                RefreshHudIfNeeded(result);
            }
            else
            {
                SetState(MapInteractionFlowState.Locked);
                ShowPrompt(result == null || string.IsNullOrEmpty(result.message) ? "互动无法执行。" : result.message);
            }

            ApplyVisuals();
        }

        private static void RefreshStoryHud()
        {
            FullscreenMapHudView hud = FindAnyObjectByType<FullscreenMapHudView>();
            if (hud != null)
            {
                hud.Refresh();
            }
        }

        private static bool IsShown(GameObject target)
        {
            return target != null && target.activeInHierarchy;
        }
    }
}
