using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public class GameBootstrapper : MonoBehaviour
    {
        public const string DefaultResourcePath = "StudentGrowth/MvpBootstrapperData";

        public GameBootstrapperData bootstrapperData;
        private static GameSessionState sharedSessionState;
        public static GameSessionState SharedSession => sharedSessionState;
        public static GameSessionState RestoringSession { get; private set; }
        public static void BeginRestore(GameSessionState state) { RestoringSession = state; sharedSessionState = state; }
        public static void EndRestore() { RestoringSession = null; }
        public static void ClearSharedSession() { sharedSessionState = null; RestoringSession = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedSession() => ClearSharedSession();

        public GameSessionState CreateSession()
        {
            if (sharedSessionState != null)
            {
                return sharedSessionState;
            }

            GameBootstrapperData data = GetData();
            if (data == null)
            {
                GameSessionState fallbackState = MvpSampleDataFactory.CreateSessionWithStarterDeck();
                MvpSampleDataFactory.AddDefaultStarterItems(fallbackState);
                sharedSessionState = fallbackState;
                return fallbackState;
            }

            GameSessionState sessionState = new GameSessionState();
            // 批次 0（2026-10-17）：起始牌组优先读卡池资产（Resources/StudentGrowth/Battle/Pools/pool_starter），
            // 池子没建或为空时回退到 bootstrapperData.starterDeck，行为与旧版一致。
            AddCards(sessionState, ResolveStarterCards(data));
            AddItems(sessionState, data.starterItems);

            if (sessionState.deckState.masterDeck.Count == 0)
            {
                GameSessionState fallbackDeckState = MvpSampleDataFactory.CreateSessionWithStarterDeck();
                AddCards(sessionState, fallbackDeckState.deckState.masterDeck);
            }

            if (sessionState.itemInventory.ownedItems.Count == 0)
            {
                MvpSampleDataFactory.AddDefaultStarterItems(sessionState);
            }

            sharedSessionState = sessionState;
            return sessionState;
        }

        public static void SetSharedSession(GameSessionState sessionState)
        {
            if (sessionState != null)
            {
                sharedSessionState = sessionState;
            }
        }

        public List<StageData> GetStageSequence()
        {
            GameBootstrapperData data = GetData();
            if (data == null || data.stages == null || data.stages.Count == 0)
            {
                return data != null && data.useStoryStageChain
                    ? MvpSampleDataFactory.CreateStoryStageSequence()
                    : MvpSampleDataFactory.CreateThreeStageSequence();
            }

            List<StageData> stageSequence = new List<StageData>();
            foreach (StageData stage in data.stages)
            {
                if (stage != null)
                {
                    stageSequence.Add(stage);
                }
            }

            return stageSequence.Count > 0 ? stageSequence : MvpSampleDataFactory.CreateThreeStageSequence();
        }

        public List<StageData> GetStageSequenceFor(StageData currentStage)
        {
            List<StageData> sequence = GetStageSequence();
            GameBootstrapperData data = GetData();
            if (currentStage == null || sequence.Exists(stage => stage.stageId == currentStage.stageId)
                || (data != null && data.stages != null && data.stages.Count > 0))
            {
                return sequence;
            }

            // 旧档继续沿其当前阶段所在的链推进。
            List<StageData> alternative = data != null && data.useStoryStageChain
                ? MvpSampleDataFactory.CreateThreeStageSequence()
                : MvpSampleDataFactory.CreateStoryStageSequence();
            return alternative.Exists(stage => stage.stageId == currentStage.stageId) ? alternative : sequence;
        }

        public StageData GetFirstStage(IReadOnlyList<StageData> stageSequence)
        {
            GameBootstrapperData data = GetData();
            if (data != null && data.firstStage != null)
            {
                return data.firstStage;
            }

            return stageSequence != null && stageSequence.Count > 0 ? stageSequence[0] : null;
        }

        public List<LocationData> GetLocations()
        {
            GameBootstrapperData data = GetData();
            if (data == null || data.locations == null || data.locations.Count == 0)
            {
                return MvpSampleDataFactory.CreateDefaultLocations();
            }

            List<LocationData> locations = new List<LocationData>();
            foreach (LocationData location in data.locations)
            {
                if (location != null)
                {
                    locations.Add(location);
                }
            }

            return locations.Count > 0 ? locations : MvpSampleDataFactory.CreateDefaultLocations();
        }

        public List<EndingData> GetEndingOptions()
        {
            GameBootstrapperData data = GetData();
            if (data == null || data.endings == null || data.endings.Count == 0)
            {
                return MvpSampleDataFactory.CreateDefaultEndings();
            }

            List<EndingData> endings = new List<EndingData>();
            foreach (EndingData ending in data.endings)
            {
                if (ending != null)
                {
                    endings.Add(ending);
                }
            }

            if (endings.Count == 0)
            {
                return MvpSampleDataFactory.CreateDefaultEndings();
            }

            if (data.useStoryStageChain)
            {
                // 九阶段链会指定中途结局；结局资产里还没有它们时由代码补上，避免指定了却找不到。
                foreach (EndingData storyEnding in MvpSampleDataFactory.CreateStoryEndings())
                {
                    if (!endings.Exists(e => e.endingId == storyEnding.endingId))
                    {
                        endings.Add(storyEnding);
                    }
                }
            }

            return endings;
        }

        private GameBootstrapperData GetData()
        {
            if (bootstrapperData != null)
            {
                return bootstrapperData;
            }

            bootstrapperData = Resources.Load<GameBootstrapperData>(DefaultResourcePath);
            return bootstrapperData;
        }

        /// <summary>
        /// 起始牌组来源：卡池资产优先，其次 bootstrapperData.starterDeck。
        /// 卡池为空返回 null，让 AddCards 跳过、后续走 Factory 兜底。
        /// </summary>
        private static IEnumerable<CardData> ResolveStarterCards(GameBootstrapperData data)
        {
            List<CardData> fromPool = new List<CardData>();
            if (CardPoolCatalog.TryGetStarterCards(fromPool))
            {
                return fromPool;
            }

            return data == null ? null : data.starterDeck;
        }

        private static void AddCards(GameSessionState sessionState, IEnumerable<CardData> cards)
        {
            if (cards == null)
            {
                return;
            }

            foreach (CardData card in cards)
            {
                sessionState.deckState.AddCardToMasterDeck(card);
            }
        }

        private static void AddItems(GameSessionState sessionState, IEnumerable<ItemData> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (ItemData item in items)
            {
                sessionState.itemInventory.AddItem(item);
            }
        }
    }
}
