using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StudentGrowth.Editor
{
    /// <summary>
    /// 把 MvpSampleDataFactory 的当前权威数值快照成 ScriptableObject 资产。
    ///
    /// 2026-10-24 重写：旧版本内嵌一份 MVP 时代的硬编码数值表（24 卡 / 8 道具 / 6 小游戏 /
    /// 8 事件 / 6 挑战 / 12 活动 / 3 阶段 / 6 结局），与工厂在 2026-10-22/23 的修复
    /// （结局阈值重标定、活动不限次、Boss 通关加钱、精力上限来源）严重漂移，一旦执行会用旧值
    /// 覆盖运行时数据，并写出 7 个与 Battle/P2 撞 ID 的卡牌资产。完整差异表：
    /// Docs/GeneratorVsFactoryDiff-2026-10-24.md。旧实现备份在
    /// _backup_generator_snapshot_20261024/。
    ///
    /// 本工具不再自带任何数值，一律取自 MvpSampleDataFactory（单一事实来源），快照资产与
    /// 实机兜底数值天然一致。当前只快照结局（差异表方案 A）；阶段 / 活动 / 道具的资产化
    /// 前置条件见差异表第 5 节方案 B。
    /// </summary>
    public static class MvpSampleAssetGenerator
    {
        private const string EndingsRoot = "Assets/Data/StudentGrowth/Endings";
        private const string BootstrapperPath = "Assets/Resources/StudentGrowth/MvpBootstrapperData.asset";

        [MenuItem("Tools/Student Growth/Data/Generate MVP Sample Assets")]
        public static void GenerateMvpSampleAssets()
        {
            // 批处理模式（-executeMethod）下 DisplayDialog 无法交互，直接执行。
            if (!Application.isBatchMode
                && !EditorUtility.DisplayDialog(
                    "从工厂补齐数据资产",
                    "只补齐缺失的结局资产，并同步 MvpBootstrapperData.asset。"
                    + "已存在的结局资产和已有引用会保留，不会被工厂数值覆盖。\n\n是否继续？",
                    "快照",
                    "取消"))
            {
                return;
            }

            EnsureFolders();

            List<EndingData> endings = SnapshotEndings();
            GameBootstrapperData bootstrapperData = GetOrCreateAsset<GameBootstrapperData>(BootstrapperPath);

            // 2026-11-08：结局资产是唯一真源。只补齐缺失资产，保留已有引用（含手写结局），
            // 也不再清空 starterDeck / stages / locations 等字段。
            List<EndingData> merged = bootstrapperData.endings != null
                ? new List<EndingData>(bootstrapperData.endings)
                : new List<EndingData>();
            foreach (EndingData ending in endings)
            {
                if (ending != null && !merged.Contains(ending))
                {
                    merged.Add(ending);
                }
            }

            bootstrapperData.endings = merged;
            EditorUtility.SetDirty(bootstrapperData);

            AssetDatabase.SaveAssets();
            VerifySnapshotAssets();
            Debug.Log("[Snapshot] 结局资产 " + endings.Count + " 个 → " + EndingsRoot
                      + "；BootstrapperData → " + BootstrapperPath + "（只补齐 endings）");
        }

        /// <summary>生成后自校验：所有结局资产都能加载，且 BootstrapperData 已收录。</summary>
        private static void VerifySnapshotAssets()
        {
            int failures = 0;
            foreach (EndingData source in MvpSampleDataFactory.CreateDefaultEndings())
            {
                if (source == null)
                {
                    continue;
                }

                EndingData loaded = AssetDatabase.LoadAssetAtPath<EndingData>(
                    EndingsRoot + "/" + source.endingId + ".asset");
                if (loaded == null || loaded.endingId != source.endingId)
                {
                    Debug.LogError("[Snapshot] 校验失败：" + source.endingId + " 无法作为 EndingData 加载");
                    failures++;
                }
            }

            GameBootstrapperData bootstrapper = AssetDatabase.LoadAssetAtPath<GameBootstrapperData>(BootstrapperPath);
            List<EndingData> allEndings = LoadEndingAssets();
            if (bootstrapper == null || bootstrapper.endings == null)
            {
                Debug.LogError("[Snapshot] 校验失败：BootstrapperData 缺失或 endings 为空");
                failures++;
            }
            else
            {
                foreach (EndingData ending in allEndings)
                {
                    if (!bootstrapper.endings.Contains(ending))
                    {
                        Debug.LogError("[Snapshot] 校验失败：" + ending.endingId + " 未收录进 BootstrapperData");
                        failures++;
                    }
                }
            }

            Debug.Log(failures == 0
                ? "[Snapshot] 自校验通过：" + allEndings.Count + " 个结局资产 + BootstrapperData"
                : "[Snapshot] 自校验失败 " + failures + " 项");
        }

        private static List<EndingData> LoadEndingAssets()
        {
            List<EndingData> result = new List<EndingData>();
            string[] guids = AssetDatabase.FindAssets("t:EndingData", new[] { EndingsRoot });
            foreach (string guid in guids)
            {
                EndingData ending = AssetDatabase.LoadAssetAtPath<EndingData>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (ending != null)
                {
                    result.Add(ending);
                }
            }

            return result;
        }

        private static List<EndingData> SnapshotEndings()
        {
            List<EndingData> result = LoadEndingAssets();

            foreach (EndingData source in MvpSampleDataFactory.CreateDefaultEndings())
            {
                if (source == null)
                {
                    continue;
                }

                string path = EndingsRoot + "/" + source.endingId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<EndingData>(path) != null)
                {
                    // 资产是唯一真源：已有资产不再用工厂数值覆盖。
                    continue;
                }

                EndingData ending = GetOrCreateAsset<EndingData>(path);
                ending.endingId = source.endingId;
                ending.displayName = source.displayName;
                ending.description = source.description;
                ending.illustrationSprite = source.illustrationSprite;
                ending.imagePath = source.imagePath;
                ending.conditions = source.conditions != null
                    ? new List<EventConditionData>(source.conditions)
                    : new List<EventConditionData>();
                ending.minimumClearedStages = source.minimumClearedStages;
                ending.minimumDefeatedBosses = source.minimumDefeatedBosses;
                ending.minimumSubjectAverage = source.minimumSubjectAverage;
                ending.maximumPressure = source.maximumPressure;
                ending.requireEndingReached = source.requireEndingReached;
                ending.priority = source.priority;
                EditorUtility.SetDirty(ending);
                result.Add(ending);
            }
            return result;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "StudentGrowth");
            EnsureFolder("Assets/Data/StudentGrowth", "Endings");
        }

        private static void EnsureFolder(string parent, string folder)
        {
            string path = parent + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}
