using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    [CreateAssetMenu(menuName = "Game Data/Stage Data")]
    public class StageData : ScriptableObject
    {
        public string stageId;
        public string displayName;
        public string description;
        public Sprite backgroundSprite;
        public Sprite icon;
        public string imagePath;

        public int timeLimit;

        [Tooltip("日期标签表。约定：长度 = timeLimit + 1，第 0 项是进入本阶段，最后一项是 Boss 前。" +
            "★ 长度限制：HUD 日期槽只有 80x32px / 20px 粗体，最多放 4 个汉字（如「初三下」）。" +
            "超过会折行被裁切。正文更长的日期请放在阶段进入弹窗里，不要塞这里。" +
            "整表留空是合法状态，HUD 会回退显示「剩 N 次」。")]
        public string[] dateMilestones = new string[0];

        public List<ActivityData> availableActivities = new List<ActivityData>();
        public ChallengeData bossChallenge;

        public List<RewardData> enterStageRewards = new List<RewardData>();
        public List<RewardData> clearStageRewards = new List<RewardData>();

        public string nextStageId;
        public bool isFinalStage;

        // ---- 剧情分支（2026-11-16，剧情 P1）。三项全部留空 = 旧行为，存量阶段不受影响。 ----

        [Tooltip("通关结算规则：Boss 胜利、clearStageRewards 发完之后，按顺序逐条求值，条件满足的规则都会发奖励。" +
            "后一条规则能读到前一条刚写的标记。用来写「达标 → 写路线标记」这类结算。")]
        public List<ConditionalRewardRule> clearStageRules = new List<ConditionalRewardRule>();

        [Tooltip("下一阶段分叉：在 clearStageRules 之后按顺序求值，第一条条件满足的生效；都不满足时回落到 nextStageId。" +
            "分支填 endingId 表示就此结束本局并指定结局（中途结局）。")]
        public List<StageBranch> nextStageBranches = new List<StageBranch>();

        [Tooltip("非空 = 本阶段 Boss 失败不可重试，直接以该结局结束本局（例：中考落榜）。留空 = 失败可重试（默认）。")]
        public string bossFailureEndingId;

        [Tooltip("失败后发放失败奖励并推进阶段，不发通关奖励。")]
        public bool advanceOnBossFailure;

        [Tooltip("地点开放档位，供阶段地图的 stage_02_or_later / stage_03_or_later 判定用。" +
            "0 = 未配置，回退到旧的按 stageId 判定。")]
        public int locationTier;
    }

    /// <summary>条件满足才发的一组奖励（阶段结算用）。conditions 为空 = 恒满足。</summary>
    [Serializable]
    public class ConditionalRewardRule
    {
        [Tooltip("给策划看的备注，不参与逻辑。")]
        public string note;
        public List<EventConditionData> conditions = new List<EventConditionData>();
        public List<RewardData> rewards = new List<RewardData>();
    }

    /// <summary>阶段分叉的一条分支。conditions 为空 = 恒满足（可放在最后当兜底）。</summary>
    [Serializable]
    public class StageBranch
    {
        [Tooltip("给策划看的备注，不参与逻辑。")]
        public string note;
        public List<EventConditionData> conditions = new List<EventConditionData>();

        [Tooltip("命中后进入的阶段。")]
        public string targetStageId;

        [Tooltip("非空 = 命中后不进下一阶段，直接以该结局结束本局。优先于 targetStageId。")]
        public string endingId;
    }

    [CreateAssetMenu(menuName = "Game Data/Activity Data")]
    public class ActivityData : ScriptableObject
    {
        public string activityId;
        public string displayName;
        public string description;
        public ActivityType activityType;
        public Sprite backgroundSprite;
        public Sprite icon;
        public string imagePath;

        public int timeCost = 1;

        [Tooltip("本阶段最多可执行次数（GDD §5.2）。1 = 只做一次（默认）；n > 1 = 上限 n；负数 = 不限次数（睡觉等循环活动）。" +
            "计数在进入新阶段时清空。0 按 1 处理（兼容旧资产）。")]
        public int maxUsesPerStage = 1;

        public BattleRewardTiming battleRewardTiming = BattleRewardTiming.Participation;

        public ChallengeData linkedChallenge;
        public GameEventData linkedEvent;
        public MiniGameData linkedMiniGame;

        public List<RewardData> fixedRewards = new List<RewardData>();
        public List<RewardData> possibleRewards = new List<RewardData>();
        public List<EventConditionData> appearConditions = new List<EventConditionData>();
    }

    [CreateAssetMenu(menuName = "Game Data/Card Data")]
    public class CardData : ScriptableObject
    {
        public CardEffectSchemaVersion effectSchemaVersion = CardEffectSchemaVersion.Legacy;
        [Tooltip("Also require a stable ID and nonnegative cost. Unsupported targets, effects and keywords are always blocked.")]
        public bool requireSupportedBattleContent;
        public string cardId;
        public string displayName;
        public CardType cardType;
        public CardRarity rarity;
        public int cost;
        [Tooltip("商店售价。<=0 时按稀有度兜底（Common 50 / Uncommon 90 / Rare 150），见 ShopPurchaseService.ResolveCardPrice。")]
        public int price;
        public string description;
        public Sprite cardSprite;
        public Sprite icon;
        public string imagePath;
        public CardTargetType targetType;
        public int damage;
        public int block;
        public int drawCount;
        public int discardCount;
        public bool exhaust;
        public bool ethereal;
        public bool retain;
        public List<CardEffectData> effects = new List<CardEffectData>();
        public List<string> tags = new List<string>();
        public int mathExamProgressBonus;
        public bool ignoresMathExamDistraction;
        public bool exhaustAfterUse;
        public bool isUpgradeable;
        public CardData upgradedVersion;
    }

    [Serializable]
    public class CardEffectData
    {
        public CardEffectType effectType;
        public PlayerStatKey targetStat;
        public int value;
        public string tag;
        [Tooltip("For timed battle statuses: number of player action turns covered.")]
        public int durationTurns = 1;
    }

    [CreateAssetMenu(menuName = "Game Data/Challenge Data")]
    public class ChallengeData : ScriptableObject
    {
        public BattleRulesVersion battleRulesVersion = BattleRulesVersion.Legacy;
        public bool useMathExamRules;
        // Runtime-only option on the detached Wednesday challenge; never serialized into authored challenges or saves.
        [NonSerialized] internal bool splitPractice;
        public int unifiedHandLimit = 10;
        public int focusIntensityLimit = 10;
        [Tooltip("Optional loan deck for a learning challenge. Empty uses the permanent deck; never saved as owned cards.")]
        public List<CardData> loanDeck = new List<CardData>();
        public BattleIntentMode intentMode = BattleIntentMode.ByTurn;
        public ChallengeIntentData fallbackIntent;
        public bool requireSupportedBattleContent;
        public string challengeId;
        public string displayName;
        public string description;
        public Sprite backgroundSprite;
        public Sprite icon;
        public string imagePath;

        public bool isBoss;
        public string requiredStageId;

        public int targetProgress;
        public int maxTurns;
        public int startingEnergy;
        public int startingHandSize;

        public List<ChallengeIntentData> intents = new List<ChallengeIntentData>();
        public List<RewardData> successRewards = new List<RewardData>();
        public List<RewardData> failureRewards = new List<RewardData>();
        public List<RewardData> bossClearRewards = new List<RewardData>();
        public List<RewardData> bossFailureRewards = new List<RewardData>();
        public List<RewardData> mathExamExcellentRewards = new List<RewardData>();

        [Tooltip("胜利后是否弹「三选一」：从玩家自己的牌组抽 N 张互不重复的卡，选一张复制进牌组（批次 1）")]
        public bool victoryCardChoice;

        [Tooltip("三选一的候选张数，默认 3；牌组里种类不足时有多少给多少")]
        public int victoryCardChoiceCount = 3;
    }

    [Serializable]
    public class ChallengeIntentData
    {
        public string intentId;
        public string displayName;
        public string description;
        public int triggerTurn;
        public List<CardEffectData> effects = new List<CardEffectData>();
    }

    [CreateAssetMenu(menuName = "Game Data/Mini Game Data")]
    public class MiniGameData : ScriptableObject
    {
        public string miniGameId;
        public string displayName;
        public string description;
        public MiniGameType miniGameType;
        public Sprite backgroundSprite;
        public Sprite icon;
        public string imagePath;

        public int difficulty;
        public PlayerStatKey primaryStat;

        public List<RewardData> successRewards = new List<RewardData>();
        public List<RewardData> failureRewards = new List<RewardData>();
    }

    [CreateAssetMenu(menuName = "Game Data/Item Data")]
    public class ItemData : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public ItemType itemType;
        public string description;
        public int price;
        public Sprite icon;
        public string imagePath;

        public List<CardEffectData> effects = new List<CardEffectData>();
        public ItemTriggerTiming triggerTiming = ItemTriggerTiming.OnUse;
        public bool consumedOnUse;
        public bool canUseInBattle;
        public bool canUseInStageScreen;
    }

    [Serializable]
    public class RewardData
    {
        public BattleRewardTiming battleTiming = BattleRewardTiming.InheritActivity;
        public RewardType rewardType;
        public PlayerStatKey targetStat;
        public int value;

        public CardData card;
        public ItemData item;
        public ActivityData activity;
        public StageData stage;

        [Tooltip("RewardType = AddRelationship 时生效：好感度记到哪个 NPC 头上（NpcData.npcId）。")]
        public string npcId;

        [Tooltip("RewardType = SetStoryFlag / ClearStoryFlag 时生效：要写入或清除的剧情标记。")]
        public string flagKey;

        public string description;
    }

    [CreateAssetMenu(menuName = "Game Data/Event Data")]
    public class GameEventData : ScriptableObject
    {
        public string eventId;
        public string title;
        public string description;
        public Sprite backgroundSprite;
        public Sprite icon;
        public string imagePath;
        public List<EventChoiceData> choices = new List<EventChoiceData>();
        public List<EventConditionData> appearConditions = new List<EventConditionData>();
    }

    [Serializable]
    public class EventChoiceData
    {
        public string choiceText;
        public List<EventConditionData> requirements = new List<EventConditionData>();
        public List<RewardData> rewards = new List<RewardData>();
    }

    [Serializable]
    public class EventConditionData
    {
        // 2026-10-24：subject 默认 PlayerStat，存量资产（不序列化新字段）行为不变。
        public ConditionSubject subject;
        public PlayerStatKey statKey;
        public ComparisonType comparison;
        public int value;

        [Tooltip("subject = NpcRelationship 时生效：判与哪个 NPC 的好感度（NpcData.npcId）。")]
        public string npcId;

        [Tooltip("subject = StoryFlag 时生效：判哪个剧情标记。Equal = 已设置，NotEqual = 未设置。")]
        public string flagKey;

        [Tooltip("仅用于对话：条件未满足时显示的完整选项文字。留空沿用通用提示。")]
        public string unavailableOptionText;
    }
}
