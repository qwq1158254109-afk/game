using System.Collections.Generic;

namespace StudentGrowth
{
    /// <summary>剧情标记的键名。资产里填的 flagKey 必须与这里逐字一致，改名等于换了一个标记。</summary>
    public static class StoryFlags
    {
        // 小学三线：互斥，是 p2 结算后的终态。
        public const string RoutePermit = "route_permit";
        public const string RouteSecret = "route_secret";
        public const string RouteBanned = "route_banned";

        /// <summary>约定考察期：p1 选「约定成绩换许可」时写，p2 结算时转成 RoutePermit / RouteBanned 并清除。</summary>
        public const string PaintingPromise = "painting_promise";

        /// <summary>地下线：偷偷画被妈妈发现，画本被收，暂时不能再画；谈开之后清除。</summary>
        public const string PaintingCaught = "painting_caught";

        /// <summary>p2 结算按三科均值写；决定初中进好校还是差校。</summary>
        public const string SchoolQualityGood = "school_quality_good";

        // 高中方向：互斥；都没有 = 文化线。
        public const string RouteArt = "route_art";
        public const string RouteSports = "route_sports";

        // 终局考试通过：只在对应 h2 阶段 Boss 胜利时写，给结局条件判「打赢的是哪一场」。
        public const string ExamArtPassed = "exam_art_passed";
        public const string ExamSportsPassed = "exam_sports_passed";
        public const string ExamGaokaoPassed = "exam_gaokao_passed";
    }

    /// <summary>
    /// 剧情九阶段链的阈值。★ 全部是占位值 ★——设计文档 §8.3 要求小学垂直切片跑通后按「实机可达上界 × 80%」重新标定。
    /// 三科初始均值是 35；中考线故意放在它下面，保证空链默认走得通。
    /// </summary>
    public static class StoryThresholds
    {
        /// <summary>小学约定达标线（三科均值）。</summary>
        public const int PromiseLine = 40;

        /// <summary>好初中线（三科均值）。</summary>
        public const int GoodSchoolLine = 42;

        /// <summary>中考线（三科均值）。低于它即落榜。</summary>
        public const int ZhongkaoLine = 30;

        /// <summary>
        /// 地下线「被发现」的亲子关系线：亲子 ≤ 它就触发。
        /// 设计文档写的是 30，但选「答应专心」后亲子是 55、每画一次 −2，小学两阶段最多还剩 11 次行动，
        /// 全拿去画也只到 33——30 这条线永远碰不到。先放在 40（画 8 次触发），等实测后重标。
        /// </summary>
        public const int SecretCaughtParentLine = 40;

        /// <summary>被发现之后，亲子关系回到这条线以上才会出现「好好谈一次」。</summary>
        public const int ReconcileParentLine = 46;
    }

    public static partial class MvpSampleDataFactory
    {
        public const string EndingNoHighSchoolId = "ending_no_highschool";
        public const string PrimaryPaintingStageId = "stage_p1_painting";
        public const string PrimaryExamStageId = "stage_p2_primary_exam";

        /// <summary>
        /// 剧情九阶段链：小学 p1→p2，初中 j1（好校 / 差校二选一）→j2，高中 h1→h2（艺考 / 体育 / 文化三选一）。
        /// 一局实际走 6 个阶段。两处真分叉走 StageData.nextStageBranches，路线内部差异留给事件层（P2 起）。
        ///
        /// 现在只是骨架：活动沿用旧三阶段的 9 个按学段分配，Boss 借旧卡面、数值按旧三档内插。
        /// 新档从小学章开始。初中和高中仍主要提供阶段和分叉骨架。
        /// </summary>
        public static List<StageData> CreateStoryStageSequence()
        {
            StageData p1 = CreateStoryStage(PrimaryPaintingStageId, "小学·课堂小测", 8, 1);
            StageData p2 = CreateStoryStage(PrimaryExamStageId, "小学·小升初", 5, 2);
            StageData j1Good = CreateStoryStage("stage_j1_good", "初中·好校", 8, 3);
            StageData j1Bad = CreateStoryStage("stage_j1_bad", "初中·差校", 8, 3);
            StageData j2 = CreateStoryStage("stage_j2_zhongkao", "初中·中考", 5, 3);
            StageData h1 = CreateStoryStage("stage_h1_direction", "高中·焦虑与方向", 8, 3);
            StageData h2Art = CreateStoryStage("stage_h2_art", "高中·艺考冲刺", 6, 3);
            StageData h2Sports = CreateStoryStage("stage_h2_sports", "高中·体育冲刺", 6, 3);
            StageData h2Culture = CreateStoryStage("stage_h2_culture", "高中·文化冲刺", 6, 3);

            p1.bossChallenge = CreateBoss("boss_p1_class_quiz", "课堂小测", p1.stageId, 75, 3);
            p1.bossChallenge.useMathExamRules = true;
            p1.bossChallenge.battleRulesVersion = BattleRulesVersion.Unified;
            p1.bossChallenge.mathExamExcellentRewards.Add(CreateStatReward(PlayerStatKey.Confidence, 2));
            p1.bossChallenge.intents.Add(new ChallengeIntentData
            {
                intentId = "math_quiz_stuck",
                displayName = "应用题卡壳",
                triggerTurn = 1,
                effects = new List<CardEffectData>
                {
                    new CardEffectData { effectType = CardEffectType.DamageBattleHp, value = 6 },
                    new CardEffectData { effectType = CardEffectType.ApplyDistraction, value = 7500, durationTurns = 1 }
                }
            });
            p1.bossChallenge.intents.Add(new ChallengeIntentData
            {
                intentId = "math_quiz_hurry",
                displayName = "交卷前催促",
                triggerTurn = 2,
                effects = new List<CardEffectData>
                {
                    new CardEffectData { effectType = CardEffectType.DamageBattleHp, value = 10 }
                }
            });
            p1.bossChallenge.fallbackIntent = new ChallengeIntentData
            {
                intentId = "math_quiz_check",
                displayName = "最后检查"
            };
            p2.bossChallenge = CreateBoss("boss_p2_primary_exam", "小升初考试", p2.stageId, 60, 4);
            j1Good.bossChallenge = CreateBoss("boss_j1_good_month_exam", "月考", j1Good.stageId, 90, 5);
            j1Bad.bossChallenge = CreateBoss("boss_j1_bad_month_exam", "月考", j1Bad.stageId, 80, 5);
            j2.bossChallenge = CreateBoss("boss_j2_zhongkao", "中考", j2.stageId, 110, 6);
            h1.bossChallenge = CreateBoss("boss_h1_mock_exam", "模拟考", h1.stageId, 120, 6);
            h2Art.bossChallenge = CreateBoss("boss_h2_art_exam", "艺考专业考", h2Art.stageId, 140, 7);
            h2Sports.bossChallenge = CreateBoss("boss_h2_sports_exam", "体考", h2Sports.stageId, 140, 7);
            h2Culture.bossChallenge = CreateBoss("boss_h2_gaokao", "高考", h2Culture.stageId, 150, 7);

            // 活动：每个学段一组，学段内的阶段共用同一批实例。
            AddStoryActivities(
                new[] { p1, p2 },
                CreateTrainingActivity("activity_focus_class", "认真听课", PlayerStatKey.Chinese, 3),
                CreateRestActivity("activity_rest_early_sleep", "早点休息"),
                CreateEventActivity("activity_family_dinner", "家庭晚饭聊天"));
            AddStoryActivities(
                new[] { j1Good, j1Bad, j2 },
                CreateTrainingActivity("activity_math_drill", "数学刷题", PlayerStatKey.Math, 4),
                CreateMiniGameActivity("activity_word_memory", "单词记忆", PlayerStatKey.English, 2),
                CreateRestActivity("activity_music_break", "听音乐放松"));
            AddStoryActivities(
                new[] { h1, h2Art, h2Sports, h2Culture },
                CreateTrainingActivity("activity_final_review", "综合复习", PlayerStatKey.Confidence, 4),
                CreateMiniGameActivity("activity_focus_timing", "专注计时", PlayerStatKey.Autonomy, 3),
                CreateEventActivity("activity_weekend_plan", "周末安排"));

            // ---- 小学 ----
            p1.nextStageId = p2.stageId;
            p1.advanceOnBossFailure = true;
            p1.bossChallenge.bossClearRewards[0].description = "课堂小测完成，自信 +3。接下来准备小升初。";
            p1.bossChallenge.bossFailureRewards[0].description = "小测失利，压力 +5。小升初备考照常开始。";

            // p2 结算。顺序有讲究：第 2 条靠「约定标记还在」判断第 1 条没命中。
            p2.clearStageRules.Add(Rule(
                "约定达标 → 许可线",
                new[] { HasFlag(StoryFlags.PaintingPromise), AverageAtLeast(StoryThresholds.PromiseLine) },
                SetFlag(StoryFlags.RoutePermit),
                ClearFlag(StoryFlags.PaintingPromise)));
            p2.clearStageRules.Add(Rule(
                "约定未达标 → 禁画线",
                new[] { HasFlag(StoryFlags.PaintingPromise) },
                SetFlag(StoryFlags.RouteBanned),
                ClearFlag(StoryFlags.PaintingPromise),
                CreateStatReward(PlayerStatKey.Mood, -15)));
            p2.clearStageRules.Add(Rule(
                "均值过好校线 → 好初中",
                new[] { AverageAtLeast(StoryThresholds.GoodSchoolLine) },
                SetFlag(StoryFlags.SchoolQualityGood)));
            p2.nextStageBranches.Add(Branch("好初中", j1Good.stageId, HasFlag(StoryFlags.SchoolQualityGood)));
            p2.nextStageId = j1Bad.stageId;

            // ---- 初中 ----
            j1Good.nextStageId = j2.stageId;
            j1Bad.nextStageId = j2.stageId;

            // 中考落榜有两个口子：Boss 没打过，或者打过了但均值不到线。
            j2.bossFailureEndingId = EndingNoHighSchoolId;
            j2.nextStageBranches.Add(new StageBranch
            {
                note = "均值不到中考线 → 未考上高中",
                conditions = new List<EventConditionData>
                {
                    new EventConditionData
                    {
                        subject = ConditionSubject.SubjectAverage,
                        comparison = ComparisonType.LessOrEqual,
                        value = StoryThresholds.ZhongkaoLine - 1
                    }
                },
                endingId = EndingNoHighSchoolId
            });
            j2.nextStageId = h1.stageId;

            // ---- 高中 ----
            h1.nextStageBranches.Add(Branch("艺考线", h2Art.stageId, HasFlag(StoryFlags.RouteArt)));
            h1.nextStageBranches.Add(Branch("体育线", h2Sports.stageId, HasFlag(StoryFlags.RouteSports)));
            h1.nextStageId = h2Culture.stageId;

            h2Art.isFinalStage = true;
            h2Sports.isFinalStage = true;
            h2Culture.isFinalStage = true;
            // clearStageRewards 只在 Boss 胜利时发，正好当「这场考试打赢了」的凭证。
            h2Art.clearStageRewards.Add(SetFlag(StoryFlags.ExamArtPassed));
            h2Sports.clearStageRewards.Add(SetFlag(StoryFlags.ExamSportsPassed));
            h2Culture.clearStageRewards.Add(SetFlag(StoryFlags.ExamGaokaoPassed));

            return new List<StageData> { p1, p2, j1Good, j1Bad, j2, h1, h2Art, h2Sports, h2Culture };
        }

        /// <summary>
        /// 九阶段链额外需要的结局。目前只有中途结局「未考上高中」；
        /// 六个升学主结局与评语层是 P4 的内容，届时加在这里。
        /// </summary>
        public static List<EndingData> CreateStoryEndings()
        {
            return new List<EndingData>
            {
                // priority 取负：常规打分时永远排在兜底结局（priority 0）之后，实际只会被剧情指定（forcedEndingId）选中。
                CreateEnding(
                    EndingNoHighSchoolId,
                    "未考上高中",
                    "中考没有过线。这条路在这里停下了，但它不是你的全部。",
                    -1,
                    0,
                    0,
                    0,
                    100)
            };
        }

        private static StageData CreateStoryStage(string stageId, string displayName, int timeLimit, int locationTier)
        {
            StageData stage = CreateStage(stageId, displayName, timeLimit, false);
            stage.locationTier = locationTier;
            return stage;
        }

        private static void AddStoryActivities(IEnumerable<StageData> stages, params ActivityData[] activities)
        {
            foreach (StageData stage in stages)
            {
                stage.availableActivities.AddRange(activities);
            }
        }

        private static ConditionalRewardRule Rule(string note, EventConditionData[] conditions, params RewardData[] rewards)
        {
            return new ConditionalRewardRule
            {
                note = note,
                conditions = new List<EventConditionData>(conditions),
                rewards = new List<RewardData>(rewards)
            };
        }

        private static StageBranch Branch(string note, string targetStageId, params EventConditionData[] conditions)
        {
            return new StageBranch
            {
                note = note,
                targetStageId = targetStageId,
                conditions = new List<EventConditionData>(conditions)
            };
        }

        private static EventConditionData HasFlag(string flagKey)
        {
            return new EventConditionData
            {
                subject = ConditionSubject.StoryFlag,
                flagKey = flagKey,
                comparison = ComparisonType.Equal
            };
        }

        private static EventConditionData AverageAtLeast(int value)
        {
            return new EventConditionData
            {
                subject = ConditionSubject.SubjectAverage,
                comparison = ComparisonType.GreaterOrEqual,
                value = value
            };
        }

        private static RewardData SetFlag(string flagKey)
        {
            return new RewardData { rewardType = RewardType.SetStoryFlag, flagKey = flagKey };
        }

        private static RewardData ClearFlag(string flagKey)
        {
            return new RewardData { rewardType = RewardType.ClearStoryFlag, flagKey = flagKey };
        }
    }
}
