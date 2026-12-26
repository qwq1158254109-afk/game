using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    [Serializable]
    public class GameSessionState
    {
        [NonSerialized] private BattleResultConsumer battleResults;
        public BattleResultConsumer BattleResults => battleResults ?? (battleResults = new BattleResultConsumer(this));
        [NonSerialized] private BattleSessionFlow battleFlow;
        public BattleSessionFlow BattleFlow => battleFlow ?? (battleFlow = new BattleSessionFlow(this));
        public string runId;
        // Kept separate from the school stage deck. Only a named summer route uses these values.
        public SummerStoryState summerStory = new SummerStoryState();
        public SummerChallengeState summerChallenge = new SummerChallengeState();
        public bool tutorialSeen;
        /// <summary>扭蛋首抽保底是否已用掉（每局一次，进存档）。</summary>
        public bool capsulePityUsed;
        public PlayerState playerState = new PlayerState();
        public TimeActionState timeActionState = new TimeActionState();
        public StageState stageState = new StageState();
        public LocationState locationState = new LocationState();
        public DeckState deckState = new DeckState();
        public ItemInventory itemInventory = new ItemInventory();
        public NpcRelationshipState npcRelationships = new NpcRelationshipState();
        /// <summary>扭蛋抽卡记录（上限 200 条，新的挤掉最旧的）。</summary>
        public List<CapsulePullEntry> capsulePulls = new List<CapsulePullEntry>();
        public List<ActivityData> unlockedActivities = new List<ActivityData>();
        public List<StageData> unlockedStages = new List<StageData>();
        public List<string> clearedStageIds = new List<string>();
        public List<string> defeatedBossIds = new List<string>();
        public List<string> unlockedActivityIds = new List<string>();
        public List<string> unlockedLocationIds = new List<string>();
        public EndingData currentEnding;
        public bool endingReached;

        /// <summary>
        /// 剧情全局标记（2026-11-16，剧情 P1）。存在 = 已设置。
        /// 不复用 LocationState.locationFlags：那是地点局部标记，这里是跨阶段的路线 / 抉择记录。
        /// 读写一律走下面三个方法，不要直接改表。
        /// </summary>
        public List<string> storyFlags = new List<string>();

        /// <summary>
        /// 被剧情指定的结局（中途坏结局等）。非空时 EndingController 直接选它，不再按 priority 打分。
        /// </summary>
        public string forcedEndingId;

        public bool HasStoryFlag(string flagKey)
        {
            return !string.IsNullOrEmpty(flagKey) && storyFlags != null && storyFlags.Contains(flagKey);
        }

        public void SetStoryFlag(string flagKey)
        {
            if (string.IsNullOrEmpty(flagKey))
            {
                return;
            }

            if (storyFlags == null)
            {
                storyFlags = new List<string>();
            }

            if (!storyFlags.Contains(flagKey))
            {
                storyFlags.Add(flagKey);
            }
        }

        public void ClearStoryFlag(string flagKey)
        {
            if (!string.IsNullOrEmpty(flagKey) && storyFlags != null)
            {
                storyFlags.Remove(flagKey);
            }
        }

        public void ClampAll()
        {
            playerState.ClampAll();
            if (timeActionState == null)
            {
                timeActionState = new TimeActionState();
            }

            timeActionState.Normalize();
            if (stageState.remainingTime < 0)
            {
                stageState.remainingTime = 0;
            }
        }
    }
}
