using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 对话中的赠礼选择面板，与下方对白保持同一宽度。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GiftPickerView : MonoBehaviour
    {
        private const int Columns = 5;
        private const int Rows = 2;
        private const int PageSize = Columns * Rows;

        private const float SlotSize = 112f;
        private const float SlotGap = 8f;
        private const float PanelWidth = DialogueView.PanelWidth;
        private const float PanelHeight = 344f;
        private const float PanelBottom = DialogueView.PanelTop + 12f;
        private const float IconSize = 64f;

        private const float Padding = 20f;
        private const float GridTop = 85f;
        private const float DetailLeft = 640f;
        private const float DetailWidth = PanelWidth - DetailLeft - Padding;

        private static GiftPickerView instance;

        private GameSessionState session;
        private UIThemeConfig theme;
        private Action<ItemData> pickCallback;
        private Action cancelCallback;

        private GameObject root;
        private readonly List<Button> slots = new List<Button>();
        private readonly List<Image> slotIcons = new List<Image>();
        private readonly List<Text> slotCounts = new List<Text>();
        private readonly List<Text> slotNames = new List<Text>();
        private Text titleText;
        private string receiverName;

        private Text pageLabel;
        private Text detailName;
        private Text detailMeta;
        private Text detailInfo;
        private Text emptyHint;
        private Button prevButton;
        private Button nextButton;
        private Button giftButton;

        private ItemData selected;
        private int page;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public bool IsOpen => root != null && root.activeSelf;

        public static GiftPickerView Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject host = new GameObject("[UI] GiftPicker");
            instance = host.AddComponent<GiftPickerView>();
            instance.Build();
            return instance;
        }

        /// <summary>打开选择条。onPick 收到选中的道具，onCancel 表示玩家放弃送礼。</summary>
        public void Open(GameSessionState state, Action<ItemData> onPick, Action onCancel, string recipient = null)
        {
            session = state;
            pickCallback = onPick;
            receiverName = recipient;
            cancelCallback = onCancel;
            page = 0;
            selected = null;

            if (root == null)
            {
                Build();
            }

            titleText.text = string.IsNullOrEmpty(receiverName) ? "挑选礼物" : "给" + receiverName + "挑选礼物";
            root.SetActive(true);
            SelectFirstOnPage();
            Refresh();
        }

        public void Close()
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            pickCallback = null;
            cancelCallback = null;
            selected = null;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // ── 构建 ────────────────────────────────────────────────

        private void Build()
        {
            theme = GameUiStyle.ResolveTheme(null);

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 比背包（200）高一层：送礼时若背包残留也不会被压住。
            canvas.sortingOrder = 210;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PrototypeUiKit.CanvasWidth, PrototypeUiKit.CanvasHeight);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // 全屏 root 但不带 Image：不挡射线，只有卡片本身接点击。
            RectTransform rootRect = CreateRect("GiftRoot", transform, Vector2.zero, Vector2.zero);
            Stretch(rootRect);
            root = rootRect.gameObject;

            RectTransform panel = CreateRect("Card", root.transform, new Vector2(PanelWidth, PanelHeight), Vector2.zero);
            panel.anchorMin = new Vector2(0.5f, 0f);
            panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, PanelBottom);

            Image background = panel.gameObject.AddComponent<Image>();
            CampusJournalUi.ApplyWindow(background, CampusJournalUi.Paper);
            BuildHeader(panel);
            BuildGrid(panel);
            BuildDetail(panel);
            PanelIntroEffect.Attach(panel.gameObject, 6f);
            root.SetActive(false);
        }

        private void BuildHeader(RectTransform panel)
        {
            CampusJournalUi.Surface(panel, "Header", 3f, 3f, PanelWidth - 6f, 62f, CampusJournalUi.Wood);
            titleText = CampusJournalUi.Label(panel, "Title", Padding, 13f, PanelWidth - 280f, 40f, "挑选礼物", 25,
                CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;
            prevButton = CampusJournalUi.Button(panel, "PrevPage", PanelWidth - 234f, 13f, 78f, 38f, "上页", () => ChangePage(-1));
            pageLabel = CampusJournalUi.Label(panel, "PageLabel", PanelWidth - 150f, 13f, 58f, 38f, string.Empty, 16,
                CampusJournalUi.Ink, TextAnchor.MiddleCenter);
            nextButton = CampusJournalUi.Button(panel, "NextPage", PanelWidth - 87f, 13f, 67f, 38f, "下页", () => ChangePage(1));
        }

        private void BuildGrid(RectTransform panel)
        {
            float gridWidth = Columns * SlotSize + (Columns - 1) * SlotGap;
            float gridHeight = Rows * SlotSize + (Rows - 1) * SlotGap;

            for (int i = 0; i < PageSize; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                Vector2 pos = new Vector2(
                    Padding + col * (SlotSize + SlotGap),
                    -GridTop - row * (SlotSize + SlotGap));

                RectTransform slot = CreateRect("Slot" + i, panel, new Vector2(SlotSize, SlotSize), Vector2.zero);
                Place(slot, TopLeft, TopLeft, pos, new Vector2(SlotSize, SlotSize));

                Button button = CampusJournalUi.Button(slot);
                int captured = i;
                button.onClick.AddListener(() => OnSlotClicked(captured));
                slots.Add(button);

                Image icon = CreateImage("Icon", slot);
                Place(icon.rectTransform, Center, Center, new Vector2(0f, 9f), new Vector2(IconSize, IconSize));
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                // 初始关闭：Image 的 sprite 为 null 且 enabled=true 时会渲染一块白色方块，
                // 在 Refresh 之前会看到 15 个白格。背包同样先关后开（InventoryPanelView:264）。
                icon.enabled = false;
                slotIcons.Add(icon);

                Text count = CreateLabel(slot, "Count", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.MiddleRight);
                Place(count.rectTransform, TopRight, TopRight, new Vector2(-7f, -5f), new Vector2(40f, 20f));
                slotCounts.Add(count);
                slotNames.Add(CampusJournalUi.Label(slot, "ItemName", 6f, 83f, SlotSize - 12f, 24f, string.Empty,
                    13, CampusJournalUi.Ink, TextAnchor.MiddleCenter));
            }

            emptyHint = CreateLabel(panel, "EmptyHint", "身上没有可以送出的东西。", GameUiTextStyle.Body, false, TextAnchor.MiddleCenter);
            Place(emptyHint.rectTransform, TopLeft, TopLeft, new Vector2(Padding, -GridTop), new Vector2(gridWidth, gridHeight));
            emptyHint.gameObject.SetActive(false);
        }

        private void BuildDetail(RectTransform panel)
        {
            CampusJournalUi.Surface(panel, "GiftDetail", DetailLeft - 12f, GridTop, DetailWidth + 12f, PanelHeight - GridTop - Padding,
                CampusJournalUi.Cream);
            detailName = CampusJournalUi.Label(panel, "DetailName", DetailLeft, 98f, DetailWidth - 12f, 36f,
                string.Empty, 21, CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            PrototypeUiKit.Solid(panel, "DetailRule", DetailLeft, 137f, DetailWidth - 12f, 1f, CampusJournalUi.Divider);
            detailMeta = CampusJournalUi.Label(panel, "DetailMeta", DetailLeft, 148f, DetailWidth - 12f, 46f,
                string.Empty, 15, CampusJournalUi.Accent, TextAnchor.UpperLeft);
            detailInfo = CampusJournalUi.Label(panel, "DetailInfo", DetailLeft, 193f, DetailWidth - 12f, 73f,
                string.Empty, 15, CampusJournalUi.Ink, TextAnchor.UpperLeft);
            detailInfo.lineSpacing = 1.15f;

            giftButton = CampusJournalUi.Button(panel, "Gift", DetailLeft, 271f, 116f, 40f, "赠送", OnGift, true);
            CampusJournalUi.Button(panel, "Cancel", DetailLeft + 124f, 271f, 100f, 40f, "取消", OnCancel);
        }

        // ── 数据 ────────────────────────────────────────────────

        private List<InventoryEntry> CollectGiftable()
        {
            List<InventoryEntry> result = new List<InventoryEntry>();
            if (session == null)
            {
                return result;
            }

            IReadOnlyList<InventoryEntry> entries = InventoryModel.Entries(session);
            for (int i = 0; i < entries.Count; i++)
            {
                InventoryEntry entry = entries[i];
                // StageOnly 是关卡内专用道具，送出去没有意义。
                if (!entry.IsValid || entry.item.itemType == ItemType.StageOnly)
                {
                    continue;
                }

                result.Add(entry);
            }

            return result;
        }

        private int PageCount(List<InventoryEntry> entries)
        {
            return Mathf.Max(1, (entries.Count + PageSize - 1) / PageSize);
        }

        private void SelectFirstOnPage()
        {
            List<InventoryEntry> entries = CollectGiftable();
            int start = page * PageSize;
            selected = start < entries.Count ? entries[start].item : null;
        }

        private void ChangePage(int delta)
        {
            List<InventoryEntry> entries = CollectGiftable();
            int pageCount = PageCount(entries);
            int next = Mathf.Clamp(page + delta, 0, pageCount - 1);
            if (next == page)
            {
                return;
            }

            page = next;
            SelectFirstOnPage();
            Sfx.World.PageFlip();
            Refresh();
        }

        private void OnSlotClicked(int index)
        {
            List<InventoryEntry> entries = CollectGiftable();
            int global = page * PageSize + index;
            if (global < 0 || global >= entries.Count)
            {
                return;
            }

            selected = entries[global].item;
            Sfx.Ui.Click();
            Refresh();
        }

        private void OnGift()
        {
            if (selected == null)
            {
                Sfx.Ui.Error();
                return;
            }

            Action<ItemData> callback = pickCallback;
            ItemData picked = selected;
            Close();
            callback?.Invoke(picked);
        }

        private void OnCancel()
        {
            Action callback = cancelCallback;
            Close();
            Sfx.Ui.Back();
            callback?.Invoke();
        }

        // ── 刷新 ────────────────────────────────────────────────

        private void Refresh()
        {
            List<InventoryEntry> entries = CollectGiftable();
            int pageCount = PageCount(entries);
            page = Mathf.Clamp(page, 0, pageCount - 1);

            for (int i = 0; i < slots.Count; i++)
            {
                int global = page * PageSize + i;
                bool filled = global < entries.Count;
                InventoryEntry entry = filled ? entries[global] : default;

                slots[i].gameObject.SetActive(filled);
                if (!filled)
                {
                    continue;
                }

                Sprite icon = ResolveIcon(entry.item, out Color tint);
                slotIcons[i].sprite = icon;
                slotIcons[i].color = tint;
                // sprite 为 null 时必须关掉，否则会渲染成纯色方块（旧版就是这里恒为 true）。
                slotIcons[i].enabled = icon != null;

                slotCounts[i].text = "×" + entry.count;
                slotNames[i].text = DisplayName(entry.item);
                CampusJournalUi.SetButtonState(slots[i], selected == entry.item);


            }

            bool any = entries.Count > 0;
            emptyHint.gameObject.SetActive(!any);
            giftButton.interactable = selected != null;

            pageLabel.text = pageCount > 1 ? (page + 1) + "/" + pageCount : string.Empty;
            prevButton.gameObject.SetActive(pageCount > 1);
            nextButton.gameObject.SetActive(pageCount > 1);
            prevButton.interactable = page > 0;
            nextButton.interactable = page < pageCount - 1;

            RefreshDetail();
        }

        private void RefreshDetail()
        {
            if (selected == null)
            {
                detailName.text = string.Empty;
                detailMeta.text = string.Empty;
                detailInfo.text = string.Empty;
                return;
            }

            detailName.text = DisplayName(selected);
            int bonus = GiftMoodBonus(selected);
            detailMeta.text = TypeName(selected.itemType) + " · 赠送 1 件\n心情 +" + bonus
                + (string.IsNullOrEmpty(receiverName) ? string.Empty : " · 好感 +" + bonus);
            detailInfo.text = string.IsNullOrEmpty(selected.description) ? "（没有描述）" : selected.description;
        }

        // ── 图标 ────────────────────────────────────────────────

        /// <summary>
        /// 取道具图标，并给出应当乘上去的着色。
        ///
        /// 运行时道具（MvpSampleDataFactory 建的）只有 imagePath，icon 恒为 null，
        /// 所以这里按 icon → imagePath → Resources 目录表 → 通用图标 的顺序回退。
        /// 回退到通用图标时按 itemId 加色相，至少能靠颜色区分不同道具。
        /// </summary>
        private Sprite ResolveIcon(ItemData item, out Color tint)
        {
            Sprite loaded = CampusJournalUi.ItemIcon(item, null);
            tint = loaded != null ? Color.white : FallbackColor(item);
            return item == null ? null : loaded != null ? loaded : theme?.inventoryIcon;
        }

        // ── 小工具 ────────────────────────────────────────────────

        /// <summary>与 DialogueRunner 的送礼结算保持一致，玩家选之前就知道能涨多少。</summary>
        private static int GiftMoodBonus(ItemData item)
        {
            return Mathf.Clamp(2 + item.price / 8, 2, 8);
        }

        private static string DisplayName(ItemData item)
        {
            if (item == null)
            {
                return "未知道具";
            }

            return string.IsNullOrEmpty(item.displayName) ? item.itemId : item.displayName;
        }

        private static string TypeName(ItemType type)
        {
            switch (type)
            {
                case ItemType.Consumable: return "消耗品";
                case ItemType.Passive: return "被动";
                case ItemType.StageOnly: return "关卡专用";
                default: return type.ToString();
            }
        }

        /// <summary>同一道具永远得到同一个颜色，让兜底图标也能一眼区分（与背包 TintFor 同算法）。</summary>
        private static Color FallbackColor(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId))
            {
                return new Color(0.7f, 0.7f, 0.7f, 1f);
            }

            int hash = 0;
            for (int i = 0; i < item.itemId.Length; i++)
            {
                hash = (hash * 31 + item.itemId[i]) & 0x7fffffff;
            }

            float hue = Mathf.Abs(hash % 360) / 360f;
            return Color.HSVToRGB(hue, 0.45f, 0.95f);
        }

        private Text CreateLabel(Transform parent, string name, string content, GameUiTextStyle style, bool inverse, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.alignment = alignment;
            text.raycastTarget = false;
            // 2026-10-26：这里不用 ApplyPixelText。挂上 PixelText 组件后，OnEnable 会用
            // 组件自身的 textStyle 再刷一次字号，实测标题被刷成 Body 的字号（主题 Title 更大），
            // 表现为「标题比正文还小」。ApplyText 只设字体/字号/颜色，不挂组件，字号稳定。
            GameUiStyle.ApplyText(text, CampusJournalUi.Theme, style, inverse);
            CampusJournalUi.ApplyLabel(text, text.fontSize, CampusJournalUi.Ink);
            return text;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            return rect.gameObject.AddComponent<Image>();
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = Center;
            rect.anchorMax = Center;
            rect.pivot = Center;
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = Center;
        }
    }
}
