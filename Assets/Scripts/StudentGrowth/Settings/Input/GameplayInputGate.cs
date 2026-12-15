using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    public static class GameplayInputGate
    {
        private static readonly HashSet<object> Blockers = new HashSet<object>();
        private static int consumeThroughFrame = -1;

        public static bool IsBlocked => Blockers.Count > 0 || Time.frameCount <= consumeThroughFrame;

        /// <summary>
        /// 除 owner 之外，是否还有别的界面占着闸门。给「自己打开时也会占闸」的界面判断能不能打开用：
        /// 对话、战斗、确认框、过场等占着输入时，新的全屏界面不应该再盖上去。
        /// </summary>
        public static bool IsHeldByOthers(object owner)
        {
            foreach (object blocker in Blockers)
            {
                if (!ReferenceEquals(blocker, owner))
                {
                    return true;
                }
            }

            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Blockers.Clear();
            consumeThroughFrame = -1;
        }

        public static void Acquire(object owner)
        {
            if (owner != null)
            {
                Blockers.Add(owner);
            }
        }

        public static void Release(object owner, bool consumeCurrentFrame = false)
        {
            if (owner != null)
            {
                Blockers.Remove(owner);
            }

            if (consumeCurrentFrame)
            {
                consumeThroughFrame = Mathf.Max(consumeThroughFrame, Time.frameCount);
            }
        }
    }
}
