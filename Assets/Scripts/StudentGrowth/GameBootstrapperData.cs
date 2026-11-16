using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    [CreateAssetMenu(menuName = "Game Data/Game Bootstrapper Data")]
    public class GameBootstrapperData : ScriptableObject
    {
        public List<CardData> starterDeck = new List<CardData>();
        public List<ItemData> starterItems = new List<ItemData>();
        public List<StageData> stages = new List<StageData>();
        public List<LocationData> locations = new List<LocationData>();
        public List<EndingData> endings = new List<EndingData>();
        public StageData firstStage;

        [Tooltip("stages 留空时用哪条代码内置的阶段链：false = 旧三阶段（默认，可玩基线）；" +
            "true = 剧情九阶段链（小学→初中→高中，含分叉）。九阶段链目前只有骨架，内容铺好前不要在正式入口打开。")]
        public bool useStoryStageChain;
    }
}
