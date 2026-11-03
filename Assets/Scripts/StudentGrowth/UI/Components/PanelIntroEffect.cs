using System.Collections;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 面板入场：0.14s 淡入 + 自下而上 6px + 98.5% → 100% 缩放。
    /// 挂在面板根上，OnEnable 自动播放；不改变布局锚点，只改 anchoredPosition/scale/alpha。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PanelIntroEffect : MonoBehaviour
    {
        public float duration = 0.14f;
        public float rise = 6f;
        public float fromScale = 0.985f;

        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 basePosition;
        private Vector3 baseScale;
        private Coroutine routine;

        public static PanelIntroEffect Attach(GameObject target, float rise = 6f, float duration = 0.14f)
        {
            if (target == null)
            {
                return null;
            }

            PanelIntroEffect effect = target.GetComponent<PanelIntroEffect>();
            if (effect == null)
            {
                effect = target.AddComponent<PanelIntroEffect>();
            }

            effect.rise = rise;
            effect.duration = duration;
            effect.Play();
            return effect;
        }

        private void Awake()
        {
            rect = transform as RectTransform;
            if (rect != null)
            {
                basePosition = rect.anchoredPosition;
                baseScale = rect.localScale;
            }
        }

        private void OnEnable()
        {
            Play();
        }

        private void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            if (rect != null)
            {
                rect.anchoredPosition = basePosition;
                rect.localScale = baseScale;
            }

            if (group != null)
            {
                group.alpha = 1f;
            }
        }

        public void Play()
        {
            if (rect == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            group = UiAnimationHelper.EnsureCanvasGroup(gameObject);
            if (group != null)
            {
                group.alpha = 0f;
            }

            rect.anchoredPosition = basePosition + new Vector2(0f, -rise);
            rect.localScale = baseScale * fromScale;

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                t = t * t * (3f - 2f * t);
                if (group != null)
                {
                    group.alpha = t;
                }

                rect.anchoredPosition = Vector2.LerpUnclamped(basePosition + new Vector2(0f, -rise), basePosition, t);
                rect.localScale = Vector3.LerpUnclamped(baseScale * fromScale, baseScale, t);
                yield return null;
            }

            if (group != null)
            {
                group.alpha = 1f;
            }

            rect.anchoredPosition = basePosition;
            rect.localScale = baseScale;
            routine = null;
        }
    }
}
