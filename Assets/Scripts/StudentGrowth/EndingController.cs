using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public class EndingController : MonoBehaviour
    {
        public GameSessionState sessionState = new GameSessionState();
        public List<EndingData> endingOptions = new List<EndingData>();

        public void SetSessionState(GameSessionState state)
        {
            sessionState = state ?? new GameSessionState();
        }

        public void SetEndingOptions(IEnumerable<EndingData> endings)
        {
            endingOptions.Clear();
            if (endings == null)
            {
                return;
            }

            foreach (EndingData ending in endings)
            {
                if (ending != null)
                {
                    endingOptions.Add(ending);
                }
            }
        }

        public EndingData SelectEnding()
        {
            EndingData selected = SelectEnding(sessionState, endingOptions);
            sessionState.currentEnding = selected;
            return selected;
        }

        public EndingData SelectEnding(GameSessionState state, IEnumerable<EndingData> endings)
        {
            if (state == null || endings == null)
            {
                return null;
            }

            // 剧情指定了结局（中途结局等）就直接用它，不参与打分，也不受通关数等门槛限制。
            if (!string.IsNullOrEmpty(state.forcedEndingId))
            {
                foreach (EndingData ending in endings)
                {
                    if (ending != null && ending.endingId == state.forcedEndingId)
                    {
                        return ending;
                    }
                }

                Debug.LogWarning("[EndingController] 剧情指定的结局 " + state.forcedEndingId + " 不在结局列表里，改按常规打分选结局。");
            }

            EndingData bestEnding = null;
            int bestScore = int.MinValue;
            foreach (EndingData ending in endings)
            {
                if (!CanUseEnding(ending, state))
                {
                    continue;
                }

                int score = CalculateScore(ending, state);
                if (bestEnding == null || score > bestScore)
                {
                    bestEnding = ending;
                    bestScore = score;
                }
            }

            return bestEnding;
        }

        public bool CanUseEnding(EndingData ending, GameSessionState state)
        {
            if (ending == null || state == null)
            {
                return false;
            }

            if (ending.requireEndingReached && !state.endingReached)
            {
                return false;
            }

            StageState stageState = state.stageState;
            if (stageState.clearedStageCount < ending.minimumClearedStages)
            {
                return false;
            }

            if (stageState.defeatedBossCount < ending.minimumDefeatedBosses)
            {
                return false;
            }

            PlayerState playerState = state.playerState;
            if (GetSubjectAverage(playerState) < ending.minimumSubjectAverage)
            {
                return false;
            }

            if (playerState.pressure > ending.maximumPressure)
            {
                return false;
            }

            return EventConditionResolver.AreConditionsMet(ending.conditions, state);
        }

        public static int GetSubjectAverage(PlayerState playerState)
        {
            if (playerState == null)
            {
                return 0;
            }

            return (playerState.chinese + playerState.math + playerState.english) / 3;
        }

        private static int CalculateScore(EndingData ending, GameSessionState state)
        {
            PlayerState player = state.playerState;
            StageState stage = state.stageState;
            int score = ending.priority * 1000;
            score += stage.defeatedBossCount * 100;
            score += stage.clearedStageCount * 50;
            score += GetSubjectAverage(player);
            score += Mathf.Max(0, 100 - player.pressure) / 2;
            return score;
        }
    }
}
