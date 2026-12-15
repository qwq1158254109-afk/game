using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    // Runtime integration on the existing home desk; original planning action stays available.
    public sealed partial class BattleMapBridge : MonoBehaviour
    {
        private FullscreenMapSceneController map;
        private Button bossButton;
        private Text bossLabel;
        private ChallengeData displayedChallenge;
        private static ActivityData deskActivity;
        private static ActivityData strategyActivity;
        public static ActivityData GetStrategyActivity(MapInteractionTarget target)
        {
            if(target==null||target.interactionId!="activity_home_desk_plan")return null;
            var challenge=Resources.Load<BattleChallengeAsset>("StudentGrowth/Battle/P4/challenge_strategy_practice");
            if(challenge==null)return null;
            if(strategyActivity==null)
            {
                strategyActivity=ScriptableObject.CreateInstance<ActivityData>();
                strategyActivity.activityId="activity_home_strategy_practice";strategyActivity.displayName="策略练习";
                strategyActivity.activityType=ActivityType.CardBattle;strategyActivity.timeCost=1;
                strategyActivity.description="借用练习牌组，组合专注、推进、格挡和行动能量。消耗 1 时间，胜利数学 +2；练习牌不带出战斗。";
                strategyActivity.linkedChallenge=challenge;
            }
            return strategyActivity;
        }
        public void Configure(FullscreenMapSceneController source){map=source;}
        public static ActivityData GetDeskActivity(MapInteractionTarget target)
        {
            if(target==null || target.interactionId!="activity_home_desk_plan")return null;
            if(deskActivity==null)
            {
                deskActivity=ScriptableObject.CreateInstance<ActivityData>();deskActivity.activityId="activity_home_desk_challenge";
                deskActivity.displayName="书桌习题挑战";deskActivity.activityType=ActivityType.CardBattle;deskActivity.timeCost=1;
                deskActivity.description="用卡牌完成一组习题。消耗 1 时间，胜利获得数学成长。";
                var challenge=ScriptableObject.CreateInstance<BattleChallengeAsset>();challenge.challengeId="challenge_home_exercises";
                challenge.displayName="习题难题";challenge.targetProgress=24;challenge.maxTurns=3;challenge.startingEnergy=3;challenge.startingHandSize=5;
                challenge.successRewards.Add(new RewardData{rewardType=RewardType.AddPlayerStat,targetStat=PlayerStatKey.Math,value=2});
                deskActivity.linkedChallenge=challenge;
            }
            return deskActivity;
        }
        private void Update()
        {
            UpdateCampusSchedule();
            ChallengeData challenge = GetAvailableChallenge();
            if (challenge != null)
            {
                if (bossButton == null)
                {
                    BuildBossButton();
                }

                if (challenge != displayedChallenge)
                {
                    displayedChallenge = challenge;
                    bossLabel.text = CampusEncounterRoute.Pilot(map.sessionState) ? CampusEncounterRoute.ShowcaseLabel : "参加" + StageProgression.ChallengeName(challenge);
                }
            }

            if (bossButton != null)
            {
                bossButton.gameObject.SetActive(challenge != null);
            }
        }

        private ChallengeData GetAvailableChallenge()
        {
            GameSessionState state = map == null ? null : map.sessionState;
            if (CampusWeekV2.IsActive(state) && map.gameObject.scene.name!="SchoolMapScene") return null;
            if (state == null || map.stageController == null || map.challengeController == null
                || state.BattleFlow.BlocksSave || GameplayInputGate.IsBlocked || StageReportQueue.HasPending
                || StageProgression.GetChallengeStatus(state) != StageChallengeStatus.Ready)
            {
                return null;
            }

            return state.stageState.currentStage.bossChallenge;
        }

        private void BuildBossButton()
        {
            var taskCard = map.hudView?.prototypeHud?.taskButton?.transform as RectTransform;
            var rect = new GameObject("StageBossEntry", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(taskCard != null ? taskCard.parent : CreateEntryCanvas(), false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = taskCard != null
                ? taskCard.anchoredPosition - new Vector2(0f, taskCard.rect.height + 12f)
                : new Vector2(-24f, -228f);
            rect.sizeDelta = new Vector2(taskCard != null ? taskCard.rect.width : 256f, 48f);
            bossButton = CampusJournalUi.Button(rect, true);
            bossLabel = CampusJournalUi.Label(rect, "Label", 8f, 0f, rect.sizeDelta.x - 16f, 48f, string.Empty,
                18, CampusJournalUi.Ink, TextAnchor.MiddleCenter);
            bossButton.onClick.AddListener(StartBoss);
        }

        private Transform CreateEntryCanvas()
        {
            var root = new GameObject("MapBattleEntry", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            return root.transform;
        }

        public void StartBoss()
        {
            ChallengeData challenge = GetAvailableChallenge();
            if (CampusEncounterRoute.Pilot(map?.sessionState))
            {
                CampusEncounterRoute.OpenQuiz(map, challenge);
                return; // Both calendar and challenge button use this gate. Never fall through.
            }
            if (challenge == null)
            {
                return;
            }

            try
            {
                if (!map.sessionState.BattleFlow.Start(Guid.NewGuid().ToString("N"), challenge,
                    null, map.stageController, null, map.challengeController, BattleReturnContext.Capture(),
                    (uint)Environment.TickCount, out string error))
                {
                    map.promptView?.ShowMessage(error);
                }
            }
            catch (InvalidOperationException exception)
            {
                map.promptView?.ShowMessage(exception.Message);
            }
        }
    }
}
