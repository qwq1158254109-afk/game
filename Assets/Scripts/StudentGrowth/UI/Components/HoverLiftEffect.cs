using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StudentGrowth
{
    /// <summary>
    /// 格子/卡片的悬停微缩放（默认 1.03）。只动 localScale，不碰底色，
    /// 适合已经有选中态配色的格子（背包、选卡、送礼）。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HoverLiftEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public float hoverScale = 1.03f;
        public float duration = 0.08f;

        private RectTransform rect;
        private Vector3 baseScale;
        private Coroutine routine;

        public static void Attach(GameObject target, float scale = 1.03f)
        {
            if (target == null)
            {
                return;
            }

            HoverLiftEffect effect = target.GetComponent<HoverLiftEffect>();
            if (effect == null)
            {
                effect = target.AddComponent<HoverLiftEffect>();
            }

            effect.hoverScale = scale;
        }

        private void Awake()
        {
            rect = transform as RectTransform;
            if (rect != null)
            {
                baseScale = rect.localScale;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Animate(baseScale * hoverScale);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Animate(baseScale);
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
                rect.localScale = baseScale;
            }
        }

        private void Animate(Vector3 target)
        {
            if (rect == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(AnimateRoutine(target));
        }

        private IEnumerator AnimateRoutine(Vector3 target)
        {
            Vector3 start = rect.localScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                t = t * t * (3f - 2f * t);
                rect.localScale = Vector3.LerpUnclamped(start, target, t);
                yield return null;
            }

            rect.localScale = target;
            routine = null;
        }
    }
}
