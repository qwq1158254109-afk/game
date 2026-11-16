using System.Collections.Generic;
using System.IO;
using StudentGrowth;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 剧情 P2：小学章「绘画风波」的内容资产生成器（2026-11-16）。
///
/// 菜单 Tools/Student Growth/Story/Build Primary Chapter Content 会在 Resources 下建出：
///   · 对话   Resources/StudentGrowth/Dialogue/Story/
///   · 事件   Resources/StudentGrowth/Story/Events/
///   · 活动   Resources/StudentGrowth/Story/Activities/
///
/// ★ 只在资产不存在时创建，已存在的一律不动 ★——建出来之后文案和数值归剧情组在 Inspector 里改，
/// 重跑本菜单不会覆盖他们的修改。想从头重建某一个，先手动删掉那个资产再跑。
/// </summary>
public static class StoryPrimaryChapterBuilder
{
    private const string DialogueDir = "Assets/Resources/StudentGrowth/Dialogue/Story";
    private const string EventDir = "Assets/Resources/StudentGrowth/Story/Events";
    private const string ActivityDir = "Assets/Resources/StudentGrowth/Story/Activities";
    private const string BootstrapperPath = "Assets/Resources/StudentGrowth/MvpBootstrapperData.asset";

    private const string StageP1 = "stage_p1_painting";
    private const string StageP2 = "stage_p2_primary_exam";
    private const string StageJ1Good = "stage_j1_good";
    private const string StageJ1Bad = "stage_j1_bad";

    /// <summary>书房书桌上原本的活动；路线活动寄宿在它所在的交互点上。</summary>
    private const string DeskHostActivityId = "activity_home_desk_plan";

    public const string EventIncident = "ev_p1_painting_incident";
    public const string EventAfterSecret = "ev_p1_after_secret";
    public const string EventAfterPromise = "ev_p1_after_promise";
    public const string EventGradeWarning = "ev_p1_grade_warning";
    public const string EventCaught = "ev_painting_caught";
    public const string EventReconcile = "ev_painting_reconcile";
    public const string EventAfterReconcile = "ev_painting_after_reconcile";
    public const string EventPermitResult = "ev_j1_permit_result";
    public const string EventBannedResult = "ev_j1_banned_result";

    private static int created;
    private static int kept;

    [MenuItem("Tools/Student Growth/Story/Build Primary Chapter Content")]
    public static void Build()
    {
        created = 0;
        kept = 0;
        EnsureFolder(DialogueDir);
        EnsureFolder(EventDir);
        EnsureFolder(ActivityDir);

        BuildIncident();
        BuildChoiceReactions();
        BuildGradeWarning();
        BuildCaughtAndReconcile();
        BuildSettlementResults();
        BuildActivities();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        StoryEventDirector.InvalidateCache();
        StoryActivityCatalog.InvalidateCache();
        Debug.Log("[StoryPrimaryChapterBuilder] 小学章内容：新建 " + created + " 个，已存在未动 " + kept + " 个。");
    }

    [MenuItem("Tools/Student Growth/Story/Toggle Story Stage Chain")]
    public static void ToggleStoryChain()
    {
        GameBootstrapperData data = AssetDatabase.LoadAssetAtPath<GameBootstrapperData>(BootstrapperPath);
        if (data == null)
        {
            Debug.LogError("[StoryPrimaryChapterBuilder] 找不到 " + BootstrapperPath);
            return;
        }

        data.useStoryStageChain = !data.useStoryStageChain;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        Debug.Log("[StoryPrimaryChapterBuilder] 阶段链已切到："
            + (data.useStoryStageChain ? "剧情九阶段链（新开局生效）" : "旧三阶段链（新开局生效）"));
    }

    // ---------- 风波与抉择 ----------

    private static void BuildIncident()
    {
        DialogueData dialogue = Dialogue("story_p1_painting_incident", d =>
        {
            d.lines.Add(Line("数学课上，你在练习本的角落画了一只趴在窗台上的猫。画到尾巴的时候，一只手按住了本子。"));
            d.lines.Add(Line("又在画。放学让你妈妈来一趟。", "老师"));
            d.lines.Add(Line("晚上，妈妈把练习本摊在桌上，一页一页翻过去。每一页的边角都有画。"));
            d.lines.Add(Line("画得是不差。可你现在是学生，成绩才是正事。以后上课不许再画了，听见没有？", "妈妈"));

            DialogueLine choice = Line("你看着那只没画完尾巴的猫。");
            choice.options.Add(Option(
                "……知道了，我会专心学习。",
                SetFlag(StoryFlags.RouteSecret),
                Stat(PlayerStatKey.ParentRelation, 5, "妈妈的信任 +5"),
                Stat(PlayerStatKey.Autonomy, -3, "自主 -3")));
            choice.options.Add(Option(
                "如果我成绩达标，能不能让我继续画？",
                SetFlag(StoryFlags.PaintingPromise),
                Stat(PlayerStatKey.ParentRelation, 10, "妈妈的信任 +10"),
                Stat(PlayerStatKey.Autonomy, 5, "自主 +5")));
            d.lines.Add(choice);
        });

        Event(EventIncident, "上课画画被抓 → 妈妈谈话 → 两个选择决定小学路线", dialogue, e =>
        {
            e.stageIds.Add(StageP1);
            e.minStageActionsUsed = 2;
            e.conditions.Add(FlagUnset(StoryFlags.RouteSecret));
            e.conditions.Add(FlagUnset(StoryFlags.PaintingPromise));
            e.priority = 100;
        });
    }

    private static void BuildChoiceReactions()
    {
        DialogueData secret = Dialogue("story_p1_after_secret", d =>
        {
            d.lines.Add(Line("这就对了。画本我先替你收着。", "妈妈"));
            d.lines.Add(Line("你点了点头。回到房间，你从书包夹层里摸出另一本——那本她不知道。"));
            d.lines.Add(Line("（书房的书桌现在可以「偷偷画画」。每画一次，成绩和妈妈的信任都会掉一点。）"));
        });
        Event(EventAfterSecret, "选了「答应专心」之后的反应：地下线开始", secret, e =>
        {
            e.stageIds.Add(StageP1);
            e.conditions.Add(FlagSet(StoryFlags.RouteSecret));
            e.priority = 90;
        });

        DialogueData promise = Dialogue("story_p1_after_promise", d =>
        {
            d.lines.Add(Line("……行。小升初之前，语数英平均到 {promise_line} 分，画画的事我就不管你。到不了，画具全部收走。", "妈妈"));
            d.lines.Add(Line("她说得很平静，你知道她是认真的。你现在的平均分是 {avg}。"));
            d.lines.Add(Line("（书房的书桌现在可以「画一会儿」。约定会在小升初考试结束时结算。）"));
        });
        Event(EventAfterPromise, "选了「约定成绩换许可」之后的反应：考察期开始，亮出达标线", promise, e =>
        {
            e.stageIds.Add(StageP1);
            e.conditions.Add(FlagSet(StoryFlags.PaintingPromise));
            e.priority = 90;
        });
    }

    private static void BuildGradeWarning()
    {
        DialogueData dialogue = Dialogue("story_p1_grade_warning", d =>
        {
            d.lines.Add(Line("你妈妈跟我说了你们的约定。我替你算了一下。", "老师"));
            d.lines.Add(Line("你现在三科平均 {avg}，约定是 {promise_line}，还差 {promise_gap} 分。小升初之前还有时间，自己掂量。", "老师"));
        });
        Event(EventGradeWarning, "考察期中段的成绩预警：报当前均值与差距", dialogue, e =>
        {
            e.stageIds.Add(StageP1);
            e.minStageActionsUsed = 5;
            e.conditions.Add(FlagSet(StoryFlags.PaintingPromise));
            e.priority = 50;
        });
    }

    // ---------- 地下线：被发现与谈开 ----------

    private static void BuildCaughtAndReconcile()
    {
        DialogueData caught = Dialogue("story_painting_caught", d =>
        {
            d.lines.Add(Line("你推开房门的时候，妈妈正站在书桌前。那本藏在夹层里的画本摊开着。"));
            d.lines.Add(Line("你答应过我的。", "妈妈"));
            d.lines.Add(Line("她没有再说别的，把画本合上带走了。那天晚饭谁都没怎么说话。"));
            d.lines.Add(Line("（画本被收走，暂时不能偷偷画画了。和妈妈的关系缓和之后，也许可以好好谈一次。）"));
        });
        Event(EventCaught, "地下线：亲子关系掉到线下 → 被发现，暂停偷偷画", caught, e =>
        {
            e.stageIds.Add(StageP1);
            e.stageIds.Add(StageP2);
            e.conditions.Add(FlagSet(StoryFlags.RouteSecret));
            e.conditions.Add(FlagUnset(StoryFlags.PaintingCaught));
            e.conditions.Add(StatAtMost(PlayerStatKey.ParentRelation, StoryThresholds.SecretCaughtParentLine));
            e.triggerRewards.Add(SetFlag(StoryFlags.PaintingCaught));
            e.triggerRewards.Add(Stat(PlayerStatKey.Mood, -10, "心情 -10"));
            // 让「谈开」这条线在下一次被发现之后还能再走一遍。
            e.triggerRewards.Add(ClearFlag(StoryEventDirector.SeenFlag(EventReconcile)));
            e.triggerRewards.Add(ClearFlag(StoryEventDirector.SeenFlag(EventAfterReconcile)));
            e.priority = 80;
        });

        DialogueData reconcile = Dialogue("story_painting_reconcile", d =>
        {
            d.lines.Add(Line("这阵子家里的气氛松了一些。晚饭后，妈妈在阳台收衣服。"));
            DialogueLine choice = Line("你站在阳台门口。");
            choice.options.Add(Option(
                "妈，我想跟你说说画画的事。",
                ClearFlag(StoryFlags.PaintingCaught),
                Stat(PlayerStatKey.ParentRelation, 3, "妈妈的信任 +3"),
                Stat(PlayerStatKey.Autonomy, 3, "自主 +3"),
                ClearFlag(StoryEventDirector.SeenFlag(EventCaught))));
            d.lines.Add(choice);
        });
        Event(EventReconcile, "地下线：关系回到线上 → 诚恳沟通，解除监管", reconcile, e =>
        {
            e.conditions.Add(FlagSet(StoryFlags.PaintingCaught));
            e.conditions.Add(StatAtLeast(PlayerStatKey.ParentRelation, StoryThresholds.ReconcileParentLine));
            e.priority = 70;
        });

        DialogueData after = Dialogue("story_painting_after_reconcile", d =>
        {
            d.lines.Add(Line("……你藏了这么久，就为了这个？", "妈妈"));
            d.lines.Add(Line("她把画本从柜子里拿出来，放在你手上。", string.Empty));
            d.lines.Add(Line("别让我再从夹层里翻出来。成绩掉下来，我照样收。", "妈妈"));
            d.lines.Add(Line("（可以继续在书桌画画了。）"));
        });
        Event(EventAfterReconcile, "谈开之后妈妈的回应", after, e =>
        {
            e.conditions.Add(FlagSet(StoryEventDirector.SeenFlag(EventReconcile)));
            e.conditions.Add(FlagUnset(StoryFlags.PaintingCaught));
            e.conditions.Add(FlagSet(StoryFlags.RouteSecret));
            e.priority = 69;
        });
    }

    // ---------- 小升初结算之后 ----------

    private static void BuildSettlementResults()
    {
        DialogueData permit = Dialogue("story_j1_permit_result", d =>
        {
            d.lines.Add(Line("小升初的成绩单贴在冰箱上。妈妈把收走的画本放回了你的书桌。"));
            d.lines.Add(Line("说话算话。", "妈妈"));
            d.lines.Add(Line("（约定达成。书房的书桌现在可以「自由画画」。）"));
        });
        Event(EventPermitResult, "约定达标的结果：许可线", permit, e =>
        {
            e.stageIds.Add(StageJ1Good);
            e.stageIds.Add(StageJ1Bad);
            e.conditions.Add(FlagSet(StoryFlags.RoutePermit));
            e.priority = 60;
        });

        DialogueData banned = Dialogue("story_j1_banned_result", d =>
        {
            d.lines.Add(Line("小升初的成绩单贴在冰箱上，差了一点。妈妈没有多说，把画具装进了柜子顶层的箱子。"));
            d.lines.Add(Line("你够不着那个箱子。至少现在够不着。"));
        });
        Event(EventBannedResult, "约定未达标的结果：禁画线", banned, e =>
        {
            e.stageIds.Add(StageJ1Good);
            e.stageIds.Add(StageJ1Bad);
            e.conditions.Add(FlagSet(StoryFlags.RouteBanned));
            e.priority = 60;
        });
    }

    // ---------- 路线活动 ----------

    private static void BuildActivities()
    {
        Activity("activity_story_paint_secret", "偷偷画画", "趁妈妈不注意，在书桌上摊开那本藏起来的画本。", 10, a =>
        {
            a.appearConditions.Add(FlagSet(StoryFlags.RouteSecret));
            a.appearConditions.Add(FlagUnset(StoryFlags.PaintingCaught));
            a.fixedRewards.Add(Stat(PlayerStatKey.Interest, 4, "绘画 +4"));
            a.fixedRewards.Add(Stat(PlayerStatKey.Chinese, -1, "语文 -1"));
            a.fixedRewards.Add(Stat(PlayerStatKey.Math, -1, "数学 -1"));
            a.fixedRewards.Add(Stat(PlayerStatKey.English, -1, "英语 -1"));
            a.fixedRewards.Add(Stat(PlayerStatKey.ParentRelation, -2, "信任 -2"));
        });

        Activity("activity_story_paint_promise", "画一会儿", "约定之内的画画时间。作业写完了，妈妈没有说什么。", 20, a =>
        {
            a.appearConditions.Add(FlagSet(StoryFlags.PaintingPromise));
            a.fixedRewards.Add(Stat(PlayerStatKey.Interest, 3, "绘画 +3"));
        });

        Activity("activity_story_paint_free", "自由画画", "画本就放在书桌上，想画就画。", 30, a =>
        {
            a.appearConditions.Add(FlagSet(StoryFlags.RoutePermit));
            a.fixedRewards.Add(Stat(PlayerStatKey.Interest, 5, "绘画 +5"));
            a.fixedRewards.Add(Stat(PlayerStatKey.Mood, 3, "心情 +3"));
        });
    }

    // ---------- 资产与数据的小工具 ----------

    private static DialogueData Dialogue(string dialogueId, System.Action<DialogueData> fill)
    {
        return LoadOrCreate<DialogueData>(DialogueDir + "/" + dialogueId + ".asset", d =>
        {
            d.dialogueId = dialogueId;
            fill(d);
        });
    }

    private static void Event(string eventId, string note, DialogueData dialogue, System.Action<StoryEventData> fill)
    {
        LoadOrCreate<StoryEventData>(EventDir + "/" + eventId + ".asset", e =>
        {
            e.eventId = eventId;
            e.note = note;
            e.dialogue = dialogue;
            fill(e);
        });
    }

    private static void Activity(string activityId, string displayName, string description, int sortOrder, System.Action<StoryActivityData> fill)
    {
        LoadOrCreate<StoryActivityData>(ActivityDir + "/" + activityId + ".asset", a =>
        {
            a.activityId = activityId;
            a.displayName = displayName;
            a.description = description;
            a.activityType = ActivityType.Training;
            a.timeCost = 1;
            a.maxUsesPerStage = -1;
            a.hostActivityId = DeskHostActivityId;
            a.sortOrder = sortOrder;
            fill(a);
        });
    }

    private static T LoadOrCreate<T>(string path, System.Action<T> fill) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            kept++;
            return existing;
        }

        T asset = ScriptableObject.CreateInstance<T>();
        fill(asset);
        AssetDatabase.CreateAsset(asset, path);
        created++;
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>speaker 留空 = 旁白。</summary>
    private static DialogueLine Line(string text, string speaker = null)
    {
        return new DialogueLine { text = text, speakerOverride = speaker ?? string.Empty };
    }

    private static DialogueOption Option(string text, params RewardData[] rewards)
    {
        return new DialogueOption { text = text, rewards = new List<RewardData>(rewards) };
    }

    private static RewardData Stat(PlayerStatKey key, int value, string description)
    {
        return new RewardData { rewardType = RewardType.AddPlayerStat, targetStat = key, value = value, description = description };
    }

    private static RewardData SetFlag(string flagKey)
    {
        return new RewardData { rewardType = RewardType.SetStoryFlag, flagKey = flagKey };
    }

    private static RewardData ClearFlag(string flagKey)
    {
        return new RewardData { rewardType = RewardType.ClearStoryFlag, flagKey = flagKey };
    }

    private static EventConditionData FlagSet(string flagKey)
    {
        return new EventConditionData { subject = ConditionSubject.StoryFlag, flagKey = flagKey, comparison = ComparisonType.Equal };
    }

    private static EventConditionData FlagUnset(string flagKey)
    {
        return new EventConditionData { subject = ConditionSubject.StoryFlag, flagKey = flagKey, comparison = ComparisonType.NotEqual };
    }

    private static EventConditionData StatAtLeast(PlayerStatKey key, int value)
    {
        return new EventConditionData { statKey = key, comparison = ComparisonType.GreaterOrEqual, value = value };
    }

    private static EventConditionData StatAtMost(PlayerStatKey key, int value)
    {
        return new EventConditionData { statKey = key, comparison = ComparisonType.LessOrEqual, value = value };
    }
}
