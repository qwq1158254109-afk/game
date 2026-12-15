using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 地图获得物品与通用提示。提示在任务便签下堆叠，并穿透指针。
    ///
    /// 使用：<see cref="ShowItem"/> / <see cref="Show"/>。首次调用时自建
    /// ScreenSpaceOverlay Canvas（排序 500），并 DontDestroyOnLoad 跨场景保留。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameToastView : MonoBehaviour
    {
        private const float LayerRight = 24f;
        private const float LayerTop = 286f;
        private const float RowHeight = 52f;
        private const float RowGap = 8f;
        private const float RowMaxWidth = 360f;
        private const float RowMinWidth = 238f;
        private const float PaddingHorizontal = 12f;
        private const float PaddingVertical = 10f;
        private const float MarkSize = 36f;
        private const float MarkGap = 12f;
        private const float TextLeft = PaddingHorizontal + MarkSize + MarkGap;
        private const float MaxTextWidth = RowMaxWidth - TextLeft - PaddingHorizontal;
        private const float MaxTextHeight = 44f;
        private const int FontSize = 16;
        private const int MaxRows = 3;
        private const float VisibleSeconds = 3.2f;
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
            if (!Application.isPlaying || item == null)
            {
                return;
            }

            string name = !string.IsNullOrEmpty(item.displayName)
                ? item.displayName
                : !string.IsNullOrEmpty(item.itemId) ? item.itemId : "道具";
            var defaults = GameUiStyle.ResolveTheme(null);
            Ensure().AddRow(name, false, "获得道具", CampusJournalUi.ItemIcon(item, defaults.inventoryIcon));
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

        private void AddRow(string message, bool warn, string heading = null, Sprite icon = null)
        {
            ToastRow row = CreateRow(message, warn, heading, icon);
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

        private ToastRow CreateRow(string message, bool warn, string heading, Sprite icon)
        {
            RectTransform root = PrototypeUiKit.NewRect(layer, "Toast");
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one;
            root.sizeDelta = new Vector2(RowMinWidth, RowHeight);

            Image background = PrototypeUiKit.Fill(root, CampusJournalUi.Cream, false);
            CampusJournalUi.ApplyWindow(background, CampusJournalUi.Cream, false);

            Image mark = CampusJournalUi.Surface(root, "Mark",
                PaddingHorizontal, (RowHeight - MarkSize) * 0.5f, MarkSize, MarkSize,
                warn ? CampusJournalUi.Wood : CampusJournalUi.Sage);
            if (icon != null)
            {
                Image art = PrototypeUiKit.Solid(mark.rectTransform, "ItemIcon", 4f, 4f, 28f, 28f, Color.white);
                art.sprite = icon;
                art.preserveAspect = true;
            }
            else
            {
                CampusJournalUi.Label(mark.rectTransform, "MarkText", 0f, 0f, MarkSize, MarkSize,
                    warn ? "!" : "+", 18, CampusJournalUi.Ink, TextAnchor.MiddleCenter);
            }

            bool hasHeading = !string.IsNullOrEmpty(heading);
            float textTop = hasHeading ? 29f : PaddingVertical;
            if (hasHeading)
            {
                CampusJournalUi.Label(root, "Heading", TextLeft, 9f, MaxTextWidth, 18f,
                    heading, 12, CampusJournalUi.Accent, TextAnchor.MiddleLeft);
            }

            Text label = CampusJournalUi.Label(root, "Text", TextLeft, textTop,
                MaxTextWidth, RowHeight - PaddingVertical * 2f,
                message, FontSize, CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;

            float singleLineWidth = Mathf.Min(label.preferredWidth, MaxTextWidth);
            float width = Mathf.Clamp(singleLineWidth + TextLeft + PaddingHorizontal, RowMinWidth, RowMaxWidth);
            float labelWidth = width - TextLeft - PaddingHorizontal;
            label.rectTransform.sizeDelta = new Vector2(labelWidth, RowHeight - PaddingVertical * 2f);

            float textHeight = Mathf.Min(label.preferredHeight, MaxTextHeight);
            float height = Mathf.Max(RowHeight, Mathf.Ceil(textTop + textHeight + PaddingVertical));
            root.sizeDelta = new Vector2(width, height);
            label.rectTransform.sizeDelta = new Vector2(labelWidth, height - textTop - PaddingVertical);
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
            float y = -LayerTop;
            for (int i = 0; i < rows.Count; i++)
            {
                ToastRow row = rows[i];
                if (row.root == null)
                {
                    continue;
                }

                row.root.anchoredPosition = new Vector2(-LayerRight, y);
                y -= row.root.sizeDelta.y + RowGap;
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
