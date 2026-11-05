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
        // 2026-11-05：16px 字配 40 高单行条、左右各 12 内边距、12 标记 + 12 间距；
        // 长文案在 312 宽文字区内换行，条高按两行上限增长，不横向裁切。
        private const float RowHeight = 40f;
        private const float RowGap = 6f;
        private const float RowMaxWidth = 360f;
        private const float RowMinWidth = 140f;
        private const float PaddingHorizontal = 12f;
        private const float PaddingVertical = 10f;
        private const float MarkSize = 12f;
        private const float MarkGap = 12f;
        private const float TextLeft = PaddingHorizontal + MarkSize + MarkGap;
        private const float MaxTextWidth = RowMaxWidth - TextLeft - PaddingHorizontal;
        private const float MaxTextHeight = 44f;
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
            root.sizeDelta = new Vector2(RowMinWidth, RowHeight);

            Image background = PrototypeUiKit.Fill(root, PrototypeUiKit.Wood, false);
            PrototypeUiKit.ApplyWood(background);

            Image mark = PrototypeUiKit.Solid(root, "Mark",
                PaddingHorizontal, (RowHeight - MarkSize) * 0.5f, MarkSize, MarkSize,
                warn ? PrototypeUiKit.Red : PrototypeUiKit.Gold);

            Text label = PrototypeUiKit.Label(root, "Text", TextLeft, PaddingVertical,
                MaxTextWidth, RowHeight - PaddingVertical * 2f,
                message, FontSize, PrototypeUiKit.Paper, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;

            // 短文案按单行宽度收窄；长文案占满上限后在 312 宽文字区内换行。
            float singleLineWidth = Mathf.Min(label.preferredWidth, MaxTextWidth);
            float width = Mathf.Clamp(singleLineWidth + TextLeft + PaddingHorizontal, RowMinWidth, RowMaxWidth);
            float labelWidth = width - TextLeft - PaddingHorizontal;
            label.rectTransform.sizeDelta = new Vector2(labelWidth, RowHeight - PaddingVertical * 2f);

            // 最多按两行增高；单行保持 40 高，两行约 61 高。
            // 向上取整多给 1px，避免 preferredHeight 的 0.x 小数被 Truncate 丢掉整行。
            float textHeight = Mathf.Min(label.preferredHeight, MaxTextHeight);
            float height = Mathf.Max(RowHeight, Mathf.Ceil(textHeight + PaddingVertical * 2f));
            root.sizeDelta = new Vector2(width, height);
            label.rectTransform.sizeDelta = new Vector2(labelWidth, height - PaddingVertical * 2f);
            mark.rectTransform.anchoredPosition = new Vector2(
                PaddingHorizontal, -(height - MarkSize) * 0.5f);

            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            return new ToastRow { root = root, group = group };
        }

        private void LayoutRows()
        {
            // 最新一条贴底，旧条按各自实际高度依次向上堆叠。
            float y = LayerBottom;
            for (int i = 0; i < rows.Count; i++)
            {
                ToastRow row = rows[i];
                if (row.root == null)
                {
                    continue;
                }

                row.root.anchoredPosition = new Vector2(-LayerRight, y);
                y += row.root.sizeDelta.y + RowGap;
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
