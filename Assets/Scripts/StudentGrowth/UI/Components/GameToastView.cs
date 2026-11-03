using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 全局 toast（640×480 原型「通用组件」）：右下角、最多叠 3 条、2 秒后淡出。
    /// 木底 + 墨边 + 金色标记，用于「获得物品」这类轻量反馈，不挡鼠标。
    ///
    /// 使用：<see cref="ShowItem"/> / <see cref="Show"/>。首次调用时自建
    /// ScreenSpaceOverlay Canvas（排序 500），并 DontDestroyOnLoad 跨场景保留。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameToastView : MonoBehaviour
    {
        private const float LayerRight = 24f;
        private const float LayerBottom = 108f;
        private const float RowHeight = 34f;
        private const float RowGap = 6f;
        private const float RowMaxWidth = 360f;
        private const float RowMinWidth = 140f;
        private const int FontSize = 16;
        private const int MaxRows = 3;
        private const float VisibleSeconds = 2f;
        private const float FadeSeconds = 0.2f;

        private static GameToastView instance;

        private RectTransform layer;
        private readonly List<ToastRow> rows = new List<ToastRow>();

        public static GameToastView Instance => instance;

        /// <summary>当前存活条数（探针/测试用）。</summary>
        public int ActiveToastCount => rows.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            instance = null;
        }

        public static void ShowItem(ItemData item)
        {
            if (item == null)
            {
                return;
            }

            string name = !string.IsNullOrEmpty(item.displayName)
                ? item.displayName
                : !string.IsNullOrEmpty(item.itemId) ? item.itemId : "道具";
            Show("获得 " + name, false);
        }

        public static void Show(string message, bool warn = false)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(message))
            {
                return;
            }

            Ensure().AddRow(message, warn);
        }

        private static GameToastView Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject host = new GameObject("[UI] GameToast", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(host);

            Canvas canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PrototypeUiKit.CanvasWidth, PrototypeUiKit.CanvasHeight);
            scaler.matchWidthOrHeight = 0.5f;

            instance = host.AddComponent<GameToastView>();
            instance.Build();
            return instance;
        }

        private void Build()
        {
            layer = PrototypeUiKit.NewRect(transform as RectTransform, "ToastLayer");
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = Vector2.zero;
            layer.offsetMax = Vector2.zero;
            layer.pivot = new Vector2(0.5f, 0.5f);
        }

        private void AddRow(string message, bool warn)
        {
            ToastRow row = CreateRow(message, warn);
            // 最新一条排在最下面（贴近底部），旧的往上推。
            rows.Insert(0, row);
            while (rows.Count > MaxRows)
            {
                ToastRow oldest = rows[rows.Count - 1];
                rows.RemoveAt(rows.Count - 1);
                if (oldest.routine != null)
                {
                    StopCoroutine(oldest.routine);
                }

                if (oldest.root != null)
                {
                    Destroy(oldest.root.gameObject);
                }
            }

            LayoutRows();
            row.routine = StartCoroutine(Expire(row));
        }

        private ToastRow CreateRow(string message, bool warn)
        {
            RectTransform root = PrototypeUiKit.NewRect(layer, "Toast");
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.sizeDelta = new Vector2(RowMaxWidth, RowHeight);

            Image background = PrototypeUiKit.Fill(root, PrototypeUiKit.Wood, false);
            PrototypeUiKit.ApplyWood(background);

            PrototypeUiKit.Solid(root, "Mark", 10f, (RowHeight - 12f) * 0.5f, 12f, 12f,
                warn ? PrototypeUiKit.Red : PrototypeUiKit.Gold);

            Text label = PrototypeUiKit.Label(root, "Text", 30f, 0f, RowMaxWidth - 42f, RowHeight,
                message, FontSize, PrototypeUiKit.Paper, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;

            float textWidth = Mathf.Clamp(label.preferredWidth, 60f, RowMaxWidth - 42f);
            float width = Mathf.Clamp(textWidth + 42f, RowMinWidth, RowMaxWidth);
            root.sizeDelta = new Vector2(width, RowHeight);
            label.rectTransform.sizeDelta = new Vector2(width - 42f, RowHeight);

            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            return new ToastRow { root = root, group = group };
        }

        private void LayoutRows()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                ToastRow row = rows[i];
                if (row.root != null)
                {
                    row.root.anchoredPosition = new Vector2(-LayerRight, LayerBottom + i * (RowHeight + RowGap));
                }
            }
        }

        private IEnumerator Expire(ToastRow row)
        {
            yield return new WaitForSecondsRealtime(VisibleSeconds);

            float elapsed = 0f;
            while (elapsed < FadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                if (row.group != null)
                {
                    row.group.alpha = 1f - Mathf.Clamp01(elapsed / FadeSeconds);
                }

                yield return null;
            }

            rows.Remove(row);
            if (row.root != null)
            {
                Destroy(row.root.gameObject);
            }

            LayoutRows();
        }

        private sealed class ToastRow
        {
            public RectTransform root;
            public CanvasGroup group;
            public Coroutine routine;
        }
    }
}
