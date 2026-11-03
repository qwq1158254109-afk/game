using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 背包面板（2026-10-28 重做）。
    ///
    /// ① 「道具 / 卡牌」两页：卡牌页翻看主卡组（deckState.masterDeck）的卡面与效果，
    ///    道具页保留使用 / 丢弃。
    /// ② 面板 800×560 → 1120×620，与商店（1200×540）、送礼条（1200×400）同一视觉尺度；
    ///    原来 800 宽在 1280 参考下只有 62% 屏宽，12 号小字落到屏幕上约 10px。
    /// ③ 图标与格子终于对齐：图标按 PNG 的**实际像素包围盒**裁切再缩放，
    ///    不再受源图四周透明留白影响 —— 钢笔内容只有 10px 宽、茶壶 32px 宽，
    ///    之前都塞进同一个 62×62 框，看起来一个占满一个缩成一条。
    /// ④ 道具格 / 卡牌格统一用同一张纸纹格（theme.quickbarSlotSprite）做底，
    ///    选中才换暖金，不再出现「空格浅、有物品的格深」两套外观。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryPanelView : MonoBehaviour
    {
        // ── 尺寸（画布参考 1280×720）─────────────────────────────
        private const float PanelWidth = 1120f;
        private const float PanelHeight = 620f;
        private const float Padding = 28f;

        private const int ItemColumns = 6;
        private const int ItemRows = 4;
        private const int ItemPageSize = ItemColumns * ItemRows;
        private const float SlotSize = 96f;
        private const float SlotGap = 12f;

        /// <summary>道具图标边长：格子 96 去掉两侧各 15，留出纸纹框的边。</summary>
        private const float SlotIconSize = 70f;

        private const int CardColumns = 5;
        private const int CardRows = 2;
        private const int CardPageSize = CardColumns * CardRows;
        private const float CardWidth = 112f;
        private const float CardArtHeight = 152f;
        private const float CardCaptionHeight = 26f;
        private const float CardGapX = 12f;
        private const float CardGapY = 10f;

        private const float BodyTop = 92f;
        private const float BodyHeight = 420f;
        private const float DetailLeft = 688f;
        private const float DetailWidth = 404f;
        private const float FooterTop = 536f;
        private const float DropConfirmSeconds = 2.5f;

        private const string TabItemLabel = "道具";
        private const string TabCardLabel = "卡牌";
        private const string FooterHintItem = "点击格子选中 · 6 / B 开关 · Esc 关闭";
        private const string FooterHintCard = "点击卡牌查看效果 · 6 / B 开关 · Esc 关闭";

        private static InventoryPanelView instance;

        /// <summary>
        /// 图片缓存：运行时道具由工厂用代码建，只填 imagePath、icon 恒为 null，必须从 PNG 现读。
        /// 缓存命中要验活（域重载后 Sprite 已销毁，字典里是「伪 null」）。
        /// </summary>
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        private GameSessionState session;
        private UIThemeConfig theme;

        private GameObject root;
        private RectTransform gridRoot;
        private readonly List<Button> cells = new List<Button>();
        private readonly List<Image> cellFrames = new List<Image>();
        private readonly List<Image> cellIcons = new List<Image>();
        private readonly List<Text> cellCaptions = new List<Text>();

        private Button tabItemButton;
        private Button tabCardButton;
        private PixelButton tabItemPixel;
        private PixelButton tabCardPixel;

        private Text pageLabel;
        private Text detailName;
        private Text detailMeta;
        private Text detailInfo;
        private Text feedback;
        private Text emptyHint;
        private Text footerHint;
        private Button prevButton;
        private Button nextButton;
        private Button useButton;
        private Button dropButton;
        private Text dropLabel;

        private ItemData selectedItem;
        private CardData selectedCard;
        private ItemData dropArmedItem;
        private float dropArmedUntil;
        private int page;
        private int tab;
        private bool ownsGate;
        private Action<ItemData> selectionCallback;

        public static InventoryPanelView Instance => instance;

        public bool IsOpen => root != null && root.activeSelf;

        public static InventoryPanelView Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject host = new GameObject("[UI] InventoryPanel");
            instance = host.AddComponent<InventoryPanelView>();
            instance.Build();
            return instance;
        }

        public void Open(GameSessionState state)
        {
            session = state;
            if (root != null)
            {
                root.SetActive(true);
            }

            page = 0;
            tab = 0;
            selectedItem = null;
            selectedCard = null;
            ClearDropArm();
            ClearFeedback();
            AcquireGate();
            RebuildGrid();
            Refresh();
        }

        /// <summary>
        /// 选择模式：点任意格子把道具交给回调，而不是「使用」。
        /// 用于对话里的「赠送礼物」——不消耗道具的使用效果，只把物品本身送出去。
        /// </summary>
        public void OpenForSelection(GameSessionState state, Action<ItemData> onPick)
        {
            Open(state);
            selectionCallback = onPick;
        }

        public void Close()
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            ClearDropArm();

            // 2026-10-24：还挂着选择回调时，关闭面板 = 玩家取消选择，必须以 null 回调
            // 让调用方收尾（对话送礼流程靠它复位输入锁并回到菜单）。
            Action<ItemData> pending = selectionCallback;
            selectionCallback = null;
            ReleaseGate();
            pending?.Invoke(null);
        }

        public void Toggle(GameSessionState state)
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open(state);
            }
        }

        private void Update()
        {
            if (root == null || !root.activeSelf || dropArmedItem == null)
            {
                return;
            }

            if (Time.unscaledTime > dropArmedUntil)
            {
                ClearDropArm();
                UpdateDropLabel();
            }
        }

        private void OnDisable()
        {
            ReleaseGate();
        }

        private void OnDestroy()
        {
            InventoryModel.Changed -= Refresh;
            ReleaseGate();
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
            canvas.sortingOrder = 200;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform rootRect = CreateRect("InventoryRoot", transform, Vector2.zero, Vector2.zero);
            Stretch(rootRect);
            root = rootRect.gameObject;

            // 遮罩：挡住 HUD 点击，同时压暗背景；点空白处关闭
            RectTransform backdrop = CreateRect("Backdrop", root.transform, Vector2.zero, Vector2.zero);
            Stretch(backdrop);
            Image backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.color = new Color(PrototypeUiKit.Ink.r, PrototypeUiKit.Ink.g, PrototypeUiKit.Ink.b, 0.55f);
            Button backdropButton = backdrop.gameObject.AddComponent<Button>();
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.onClick.AddListener(Close);

            RectTransform panel = CreateRect("Window", root.transform, new Vector2(PanelWidth, PanelHeight), Vector2.zero);
            Image background = panel.gameObject.AddComponent<Image>();
            PixelPanel panelStyle = panel.gameObject.AddComponent<PixelPanel>();
            panelStyle.theme = theme;
            panelStyle.background = background;
            panelStyle.variant = GameUiPanelVariant.Standard;
            panelStyle.createBorder = true;
            panelStyle.applyOnAwake = false;
            // 原型版式：深木底 + 金描边，不再用带旧配色的背包面板贴图。
            background.sprite = GameUiStyle.GetSolidSprite();
            background.type = Image.Type.Simple;
            background.color = PrototypeUiKit.WoodDark;
            PrototypeUiKit.AddOutline(panel, PrototypeUiKit.Gold, 1f);

            BuildHeader(panel);
            BuildBody(panel);
            BuildFooter(panel);

            PanelIntroEffect.Attach(panel.gameObject, 6f);
            root.SetActive(false);
            InventoryModel.Changed += Refresh;
        }

        private void BuildHeader(RectTransform panel)
        {
            Image icon = CreateImage("InventoryIcon", panel);
            Place(icon.rectTransform, TopLeft, TopLeft, new Vector2(Padding, -24f), new Vector2(28f, 28f));
            icon.sprite = theme.inventoryIcon;
            icon.enabled = theme.inventoryIcon != null;
            icon.raycastTarget = false;

            Text title = CreateLabel(panel, "Title", "背包", GameUiTextStyle.Subtitle, false, TextAnchor.MiddleLeft);
            title.fontSize = 24;
            title.color = PrototypeUiKit.Gold;
            Place(title.rectTransform, TopLeft, TopLeft, new Vector2(Padding + 40f, -18f), new Vector2(160f, 44f));

            tabItemButton = CreateButton(panel, "TabItem", TabItemLabel, Vector2.zero, new Vector2(112f, 44f), () => SetTab(0), 18);
            Place(tabItemButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(232f, -20f), new Vector2(112f, 44f));
            tabItemPixel = tabItemButton.GetComponent<PixelButton>();

            tabCardButton = CreateButton(panel, "TabCard", TabCardLabel, Vector2.zero, new Vector2(112f, 44f), () => SetTab(1), 18);
            Place(tabCardButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(352f, -20f), new Vector2(112f, 44f));
            tabCardPixel = tabCardButton.GetComponent<PixelButton>();

            Button close = CreateButton(panel, "Close", "关闭", Vector2.zero, new Vector2(96f, 44f), Close, 18);
            Place(close.transform as RectTransform, TopRight, TopRight, new Vector2(-24f, -20f), new Vector2(96f, 44f));
        }

        private void BuildBody(RectTransform panel)
        {
            // 2026-10-28：先铺一张实心「内容纸」。面板贴图 inventory_window.png 的两条金色
            // 装饰线落在九宫格的**可拉伸区**里，拉到 1120×620 会被拉成横穿屏幕两条金带，
            // 正好从格子与详情标题中间穿过去。铺一层同色不透明底把中段盖掉，
            // 只留外圈 3px 描边和 16px 纸边。
            RectTransform sheet = CreateRect("ContentSheet", panel, new Vector2(PanelWidth - 32f, 520f), Vector2.zero);
            Place(sheet, TopLeft, TopLeft, new Vector2(16f, -80f), new Vector2(PanelWidth - 32f, 520f));
            Image sheetImage = sheet.gameObject.AddComponent<Image>();
            sheetImage.sprite = GameUiStyle.GetSolidSprite();
            sheetImage.type = Image.Type.Simple;
            sheetImage.color = PrototypeUiKit.WoodDark;
            sheetImage.raycastTarget = false;

            float gridWidth = ItemColumns * SlotSize + (ItemColumns - 1) * SlotGap;
            gridRoot = CreateRect("Grid", panel, new Vector2(gridWidth, BodyHeight), Vector2.zero);
            Place(gridRoot, TopLeft, TopLeft, new Vector2(Padding, -BodyTop), new Vector2(gridWidth, BodyHeight));

            emptyHint = CreateLabel(panel, "Empty", string.Empty, GameUiTextStyle.Body, false, TextAnchor.MiddleCenter);
            Place(emptyHint.rectTransform, TopLeft, TopLeft, new Vector2(Padding, -BodyTop), new Vector2(gridWidth, 120f));
            emptyHint.gameObject.SetActive(false);

            RectTransform detail = CreateRect("Detail", panel, new Vector2(DetailWidth, BodyHeight), Vector2.zero);
            Place(detail, TopLeft, TopLeft, new Vector2(DetailLeft, -BodyTop), new Vector2(DetailWidth, BodyHeight));

            Image detailBackground = detail.gameObject.AddComponent<Image>();
            // 2026-10-28：原来用 0.26 的黑色蒙版，太淡 —— 面板贴图自带两条金色装饰线，
            // 直接从中穿过「未选择」标题。改成实心暖深棕，把装饰线压住。
            PrototypeUiKit.ApplyPaper(detailBackground);

            detailName = CreateLabel(detail, "Name", "未选择", GameUiTextStyle.Subtitle, false, TextAnchor.UpperLeft);
            detailName.fontSize = 20;
            Place(detailName.rectTransform, TopLeft, TopLeft, new Vector2(16f, -14f), new Vector2(DetailWidth - 32f, 38f));

            detailMeta = CreateLabel(detail, "Meta", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.UpperLeft);
            detailMeta.fontSize = 14;
            detailMeta.lineSpacing = 1.15f;
            Place(detailMeta.rectTransform, TopLeft, TopLeft, new Vector2(16f, -58f), new Vector2(DetailWidth - 32f, 84f));

            detailInfo = CreateLabel(detail, "Info", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.UpperLeft);
            detailInfo.fontSize = 14;
            detailInfo.lineSpacing = 1.15f;
            detailInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailInfo.verticalOverflow = VerticalWrapMode.Truncate;
            Place(detailInfo.rectTransform, TopLeft, TopLeft, new Vector2(16f, -150f), new Vector2(DetailWidth - 32f, 190f));

            feedback = CreateLabel(detail, "Feedback", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.UpperLeft);
            feedback.fontSize = 12;
            feedback.color = PrototypeUiKit.Red;
            Place(feedback.rectTransform, TopLeft, TopLeft, new Vector2(16f, -348f), new Vector2(DetailWidth - 32f, 28f));

            useButton = CreateButton(detail, "Use", "使用", Vector2.zero, new Vector2(120f, 44f), OnUse, 20);
            Place(useButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(16f, -386f), new Vector2(120f, 44f));

            dropButton = CreateButton(detail, "Drop", "丢弃", Vector2.zero, new Vector2(120f, 44f), OnDrop, 20);
            Place(dropButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(148f, -386f), new Vector2(120f, 44f));
            dropLabel = dropButton.GetComponentInChildren<Text>(true);
        }

        private void BuildFooter(RectTransform panel)
        {
            prevButton = CreateButton(panel, "PrevPage", "上页", Vector2.zero, new Vector2(84f, 38f), () => ChangePage(-1), 16);
            Place(prevButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(Padding, -FooterTop), new Vector2(84f, 38f));

            pageLabel = CreateLabel(panel, "PageLabel", "第 1 / 1 页", GameUiTextStyle.SmallText, false, TextAnchor.MiddleCenter);
            pageLabel.fontSize = 16;
            Place(pageLabel.rectTransform, TopLeft, TopLeft, new Vector2(Padding + 96f, -FooterTop), new Vector2(120f, 38f));

            nextButton = CreateButton(panel, "NextPage", "下页", Vector2.zero, new Vector2(84f, 38f), () => ChangePage(1), 16);
            Place(nextButton.transform as RectTransform, TopLeft, TopLeft, new Vector2(Padding + 224f, -FooterTop), new Vector2(84f, 38f));

            footerHint = CreateLabel(panel, "FooterHint", FooterHintItem, GameUiTextStyle.SmallText, false, TextAnchor.MiddleRight);
            footerHint.fontSize = 16;
            Place(footerHint.rectTransform, TopRight, TopRight, new Vector2(-24f, -FooterTop), new Vector2(520f, 36f));
        }

        /// <summary>
        /// 按当前页签重建格子。道具格 96×96（6×4=24），卡牌格 112×178（5×2=10）。
        /// 两种格都用同一张纸纹底，选中才换暖金 —— 之前「空格浅、有物品的格深」
        /// 是两套外观，同一屏看着不像同一个控件。
        /// </summary>
        private void RebuildGrid()
        {
            for (int i = gridRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(gridRoot.GetChild(i).gameObject);
            }

            cells.Clear();
            cellFrames.Clear();
            cellIcons.Clear();
            cellCaptions.Clear();

            if (tab == 0)
            {
                for (int i = 0; i < ItemPageSize; i++)
                {
                    BuildItemCell(i);
                }
            }
            else
            {
                for (int i = 0; i < CardPageSize; i++)
                {
                    BuildCardCell(i);
                }
            }
        }

        private void BuildItemCell(int index)
        {
            int col = index % ItemColumns;
            int row = index / ItemColumns;

            Button button = CreateCell("Slot" + index, new Vector2(SlotSize, SlotSize),
                new Vector2(col * (SlotSize + SlotGap), -row * (SlotSize + SlotGap)), () => SelectCell(index));

            cellFrames.Add(button.GetComponent<Image>());

            Image icon = CreateImage("Icon", button.transform);
            Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(SlotIconSize, SlotIconSize));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            cellIcons.Add(icon);

            Text count = CreateLabel(button.transform, "Count", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.LowerRight);
            count.fontSize = 14;
            count.color = PrototypeUiKit.Deep;
            Place(count.rectTransform, BottomRight, BottomRight, new Vector2(-8f, 4f), new Vector2(48f, 22f));
            cellCaptions.Add(count);
        }

        private void BuildCardCell(int index)
        {
            int col = index % CardColumns;
            int row = index / CardColumns;
            float height = CardArtHeight + CardCaptionHeight;

            Button button = CreateCell("Card" + index, new Vector2(CardWidth, height),
                new Vector2(col * (CardWidth + CardGapX), -row * (height + CardGapY)), () => SelectCell(index));

            cellFrames.Add(button.GetComponent<Image>());

            Image art = CreateImage("Art", button.transform);
            Place(art.rectTransform, TopLeft, TopLeft, new Vector2(8f, -8f), new Vector2(CardWidth - 16f, CardArtHeight - 16f));
            art.preserveAspect = true;
            art.raycastTarget = false;
            art.enabled = false;
            cellIcons.Add(art);

            Text caption = CreateLabel(button.transform, "Caption", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.MiddleCenter);
            caption.fontSize = 14;
            caption.color = PrototypeUiKit.Deep;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(caption.rectTransform, TopLeft, TopLeft, new Vector2(4f, -(CardArtHeight - 8f)), new Vector2(CardWidth - 8f, CardCaptionHeight));
            cellCaptions.Add(caption);
        }

        private Button CreateCell(string name, Vector2 size, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateRect(name, gridRoot, size, Vector2.zero);
            Place(rect, TopLeft, TopLeft, pos, size);

            // 2026-10-28：格子改成「实心暖深棕凹槽」，不再用 theme.quickbarSlotSprite。
            // 那张纸纹格只有 32×32、九宫格边框极粗，拉到 96×96 会退化成「两侧铁夹 + 一道金条」
            // 的相机形状（截图可证），24 个排在一起就是一片噪点 —— 用户说的
            // 「图标和物品框不匹配」有一半是它。凹槽 + 图标的关系最稳，也不受格数影响。
            Image frame = rect.gameObject.AddComponent<Image>();
            PrototypeUiKit.ApplyPaper(frame);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            HoverLiftEffect.Attach(rect.gameObject, 1.03f);
            cells.Add(button);
            return button;
        }

        // ── 页签与翻页 ──────────────────────────────────────────

        private void SetTab(int next)
        {
            if (tab == next)
            {
                return;
            }

            tab = next;
            page = 0;
            if (tab == 0)
            {
                selectedCard = null;
            }
            else
            {
                selectedItem = null;
            }

            ClearDropArm();
            ClearFeedback();
            RebuildGrid();
            Refresh();
            Sfx.Ui.Click();
        }

        private void ChangePage(int delta)
        {
            int pageCount = PageCount();
            int next = Mathf.Clamp(page + delta, 0, pageCount - 1);
            if (next == page)
            {
                return;
            }

            page = next;
            ClearDropArm();
            ClearFeedback();
            Sfx.World.PageFlip();
            Refresh();
        }

        private int PageCount()
        {
            if (tab == 0)
            {
                IReadOnlyList<InventoryEntry> entries = InventoryModel.Entries(session);
                return Mathf.Max(1, (entries.Count + ItemPageSize - 1) / ItemPageSize);
            }

            return Mathf.Max(1, (Deck().Count + CardPageSize - 1) / CardPageSize);
        }

        // ── 交互 ────────────────────────────────────────────────

        private void SelectCell(int index)
        {
            if (tab != 0)
            {
                List<CardData> cards = Deck();
                int cardIndex = page * CardPageSize + index;
                if (cardIndex < 0 || cardIndex >= cards.Count)
                {
                    return;
                }

                selectedCard = cards[cardIndex];
                Sfx.Ui.Click();
                Refresh();
                return;
            }

            IReadOnlyList<InventoryEntry> entries = InventoryModel.Entries(session);
            int global = page * ItemPageSize + index;
            if (global < 0 || global >= entries.Count)
            {
                return;
            }

            if (selectionCallback != null)
            {
                Action<ItemData> callback = selectionCallback;
                selectionCallback = null;
                ItemData picked = entries[global].item;
                Close();
                callback?.Invoke(picked);
                return;
            }

            selectedItem = entries[global].item;
            ClearDropArm();
            ClearFeedback();
            Sfx.Ui.Click();
            Refresh();
        }

        private void OnUse()
        {
            if (selectedItem == null)
            {
                return;
            }

            bool ok = InventoryModel.TryUse(session, selectedItem, out string message);
            if (ok)
            {
                Sfx.Ui.Confirm();
            }
            else
            {
                Sfx.Ui.Error();
            }

            ShowFeedback(message);
            Refresh();
        }

        private void OnDrop()
        {
            if (selectedItem == null)
            {
                return;
            }

            if (dropArmedItem == selectedItem && Time.unscaledTime <= dropArmedUntil)
            {
                bool removed = InventoryModel.Drop(session, selectedItem);
                Sfx.Ui.Back();
                ClearDropArm();
                if (removed)
                {
                    selectedItem = null;
                }

                ShowFeedback(removed ? "已丢弃一件。" : "丢弃失败。");
                Refresh();
                return;
            }

            dropArmedItem = selectedItem;
            dropArmedUntil = Time.unscaledTime + DropConfirmSeconds;
            UpdateDropLabel();
            Sfx.Ui.Click();
        }

        private void UpdateDropLabel()
        {
            if (dropLabel != null)
            {
                dropLabel.text = dropArmedItem != null ? "确认丢弃" : "丢弃";
            }
        }

        private void ClearDropArm()
        {
            dropArmedItem = null;
            dropArmedUntil = 0f;
            UpdateDropLabel();
        }

        private void ShowFeedback(string message)
        {
            if (feedback != null)
            {
                feedback.text = message ?? string.Empty;
            }
        }

        private void ClearFeedback()
        {
            ShowFeedback(string.Empty);
        }

        // ── 刷新 ────────────────────────────────────────────────

        private void Refresh()
        {
            if (root == null)
            {
                return;
            }

            int pageCount = PageCount();
            page = Mathf.Clamp(page, 0, pageCount - 1);

            if (tab == 0)
            {
                RefreshItems();
            }
            else
            {
                RefreshCards();
            }

            pageLabel.text = "第 " + (page + 1) + " / " + pageCount + " 页";
            prevButton.interactable = page > 0;
            nextButton.interactable = page < pageCount - 1;
            footerHint.text = tab == 0 ? FooterHintItem : FooterHintCard;

            RefreshTabVisual();
            RefreshDetail();
        }

        private void RefreshItems()
        {
            IReadOnlyList<InventoryEntry> entries = InventoryModel.Entries(session);
            int start = page * ItemPageSize;

            for (int i = 0; i < cells.Count; i++)
            {
                int global = start + i;
                bool hasItem = global < entries.Count;
                InventoryEntry entry = hasItem ? entries[global] : default;
                ItemData item = hasItem ? entry.item : null;

                Sprite icon = ResolveItemIcon(item, out bool usedFallback);
                cellIcons[i].enabled = icon != null;
                cellIcons[i].sprite = icon;
                cellIcons[i].color = usedFallback ? TintFor(item) : Color.white;

                bool showCount = hasItem && entry.count > 1;
                cellCaptions[i].text = showCount ? entry.count.ToString() : string.Empty;
                cellCaptions[i].gameObject.SetActive(showCount);

                cells[i].interactable = hasItem;
                cellFrames[i].color = FrameColor(item != null && item == selectedItem);
            }

            bool empty = entries.Count == 0;
            emptyHint.gameObject.SetActive(empty);
            emptyHint.text = "背包是空的。";

            useButton.gameObject.SetActive(true);
            dropButton.gameObject.SetActive(true);
            useButton.interactable = selectedItem != null && CanUseOnMap(selectedItem);
            dropButton.interactable = selectedItem != null;
        }

        private void RefreshCards()
        {
            List<CardData> cards = Deck();
            int start = page * CardPageSize;

            for (int i = 0; i < cells.Count; i++)
            {
                int global = start + i;
                bool hasCard = global < cards.Count;
                CardData card = hasCard ? cards[global] : null;

                Sprite art = hasCard ? ResolveCardArt(card) : null;
                cellIcons[i].enabled = art != null;
                cellIcons[i].sprite = art;
                cellIcons[i].color = Color.white;

                cellCaptions[i].text = hasCard ? ResolveCardName(card) : string.Empty;
                cellCaptions[i].gameObject.SetActive(hasCard);

                cells[i].interactable = hasCard;
                cellFrames[i].color = FrameColor(hasCard && card == selectedCard);
            }

            bool empty = cards.Count == 0;
            emptyHint.gameObject.SetActive(empty);
            emptyHint.text = "卡组里还没有卡牌。";

            // 卡牌页不给使用 / 丢弃入口。
            useButton.gameObject.SetActive(false);
            dropButton.gameObject.SetActive(false);
        }

        private static Color FrameColor(bool selected)
        {
            return selected ? CellSelectedColor : CellRestColor;
        }

        /// <summary>格子 / 详情区的常态底色：暖深棕，压在米黄纸纹面板上像凹槽。</summary>
        private static readonly Color CellRestColor = PrototypeUiKit.Paper;

        /// <summary>选中态：亮纸（金内框由 PrototypeUiKit 画在每格上）。</summary>
        private static readonly Color CellSelectedColor = PrototypeUiKit.PaperHi;

        private void RefreshTabVisual()
        {
            StyleTab(tabItemPixel, tab == 0);
            StyleTab(tabCardPixel, tab == 1);
        }

        /// <summary>原型页签：选中纸底深字，未选中木底纸字；悬停只提亮不改字形。</summary>
        private static void StyleTab(PixelButton pixel, bool active)
        {
            if (pixel == null)
            {
                return;
            }

            Image background = pixel.background;
            Color tint = active ? PrototypeUiKit.Paper : PrototypeUiKit.Wood;
            if (background != null)
            {
                background.sprite = GameUiStyle.GetSolidSprite();
                background.type = Image.Type.Simple;
                background.color = tint;
            }

            pixel.hoverOnlyVisual = true;
            pixel.restingSprite = null;
            pixel.hoverSprite = null;
            pixel.hoverWarmth = 0.25f;
            pixel.SetRestingColor(tint);

            if (pixel.labelText != null)
            {
                pixel.labelText.color = active ? PrototypeUiKit.Deep : PrototypeUiKit.Paper;
            }
        }

        private void RefreshDetail()
        {
            if (tab == 0)
            {
                bool has = selectedItem != null;
                detailName.text = has ? DisplayName(selectedItem) : "未选择";
                detailMeta.text = has ? BuildItemMeta(selectedItem) : string.Empty;
                detailInfo.text = has ? BuildItemDetail(selectedItem) : "点上面的格子查看道具。";
                return;
            }

            bool hasCard = selectedCard != null;
            detailName.text = hasCard ? ResolveCardName(selectedCard) : "未选择";
            detailMeta.text = hasCard ? BuildCardMeta(selectedCard) : string.Empty;
            detailInfo.text = hasCard ? BuildCardDetail(selectedCard) : "点上面的卡牌查看效果。";
        }

        // ── 数据 ────────────────────────────────────────────────

        private List<CardData> Deck()
        {
            if (session == null || session.deckState == null || session.deckState.masterDeck == null)
            {
                return new List<CardData>();
            }

            return session.deckState.masterDeck;
        }

        private string BuildItemMeta(ItemData item)
        {
            int count = InventoryModel.CountOf(session, item);
            return "类型：" + TypeName(item.itemType) + "\n数量：" + count + "\n价格：" + item.price;
        }

        private static string BuildItemDetail(ItemData item)
        {
            return string.IsNullOrEmpty(item.description) ? "（无描述）" : item.description;
        }

        private static string BuildCardMeta(CardData card)
        {
            string exhaust = card.exhaust ? "　消耗" : string.Empty;
            return "费用：" + card.cost + "　类型：" + CardTypeName(card.cardType)
                + "\n稀有度：" + RarityName(card.rarity) + exhaust;
        }

        private static string BuildCardDetail(CardData card)
        {
            return string.IsNullOrEmpty(card.description) ? "（这张卡没有说明）" : card.description;
        }

        private static string ResolveCardName(CardData card)
        {
            if (card == null)
            {
                return "未知卡牌";
            }

            return string.IsNullOrEmpty(card.displayName) ? card.cardId : card.displayName;
        }

        private static string CardTypeName(CardType type)
        {
            switch (type)
            {
                case CardType.Rest:
                    return "休息";
                case CardType.Social:
                    return "社交";
                case CardType.Family:
                    return "家庭";
                case CardType.Interest:
                    return "兴趣";
                case CardType.Trait:
                    return "特质";
                case CardType.Status:
                    return "状态";
                default:
                    return "学习";
            }
        }

        private static string RarityName(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Rare:
                    return "稀有";
                case CardRarity.Uncommon:
                    return "进阶";
                default:
                    return "普通";
            }
        }

        private static string TypeName(ItemType type)
        {
            switch (type)
            {
                case ItemType.Consumable:
                    return "消耗品";
                case ItemType.Passive:
                    return "被动";
                case ItemType.StageOnly:
                    return "阶段限定";
                default:
                    return type.ToString();
            }
        }

        private static string DisplayName(ItemData item)
        {
            if (item == null)
            {
                return "未知道具";
            }

            return string.IsNullOrEmpty(item.displayName) ? item.itemId : item.displayName;
        }

        private static bool CanUseOnMap(ItemData item)
        {
            return item != null && (item.itemType == ItemType.Consumable || item.canUseInStageScreen);
        }

        // ── 图片 ────────────────────────────────────────────────

        /// <summary>
        /// 道具图标：icon 资产 → imagePath 现读 → 美术目录表 → 主题兜底。
        /// 与 GiftPickerView 同一条链路；usedFallback 为真时才染色。
        /// </summary>
        private Sprite ResolveItemIcon(ItemData item, out bool usedFallback)
        {
            usedFallback = false;
            if (item == null)
            {
                return null;
            }

            if (item.icon != null)
            {
                return item.icon;
            }

            Sprite loaded = LoadSprite(item.imagePath);
            if (loaded == null
                && !string.IsNullOrEmpty(item.itemId)
                && GameArtAssetCatalog.TryGetItemIconPath(item.itemId, out string catalogPath))
            {
                loaded = LoadSprite(catalogPath);
            }

            if (loaded != null)
            {
                return loaded;
            }

            usedFallback = true;
            return item.itemType == ItemType.Passive ? theme.cardsIcon : theme.inventoryIcon;
        }

        /// <summary>卡面：cardSprite → imagePath → 美术目录表 → 主题兜底卡背。</summary>
        private Sprite ResolveCardArt(CardData card)
        {
            if (card == null)
            {
                return null;
            }

            if (card.cardSprite != null)
            {
                return card.cardSprite;
            }

            Sprite loaded = LoadSprite(card.imagePath);
            if (loaded == null
                && !string.IsNullOrEmpty(card.cardId)
                && GameArtAssetCatalog.TryGetCardImagePath(card.cardId, out string catalogPath))
            {
                loaded = LoadSprite(catalogPath);
            }

            return loaded != null ? loaded : theme.cardsIcon;
        }

        /// <summary>
        /// 读 PNG 并**按不透明像素的包围盒**裁出 Sprite。
        ///
        /// 这一步是「图标和物品框不匹配」的真解：源图都是 48×48，但内容大小差很远
        /// （钢笔 10×37、茶壶 32×35、饮料 23×38）。按整张 48 图缩放，
        /// 同一个框里钢笔只剩一条、茶壶快撑满。紧裁之后每个道具按内容最长边铺满，
        /// 视觉重量才一致。
        /// </summary>
        private static Sprite LoadSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            if (spriteCache.TryGetValue(assetPath, out Sprite cached))
            {
                if (cached != null)
                {
                    return cached;
                }

                spriteCache.Remove(assetPath);
            }

            Sprite sprite = null;
            try
            {
                string fullPath = assetPath.StartsWith("Assets/", StringComparison.Ordinal)
                    ? Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length))
                    : assetPath;

                if (File.Exists(fullPath))
                {
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp
                    };

                    if (texture.LoadImage(bytes))
                    {
                        texture.filterMode = FilterMode.Point;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        // 运行时贴图没有资产引用，会被 Resources.UnloadUnusedAssets 收走，
                        // 之后缓存里的 Sprite 变伪 null。标住不让卸。
                        texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        Rect rect = ContentRect(texture);
                        if (rect.width >= 1f && rect.height >= 1f)
                        {
                            sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
                        }
                        else
                        {
                            Destroy(texture);
                        }
                    }
                    else
                    {
                        Destroy(texture);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Inventory] 读取图片失败：" + assetPath + " / " + exception.Message);
                sprite = null;
            }

            // 读失败不写缓存：一次临时失败不能变成永久缺图。
            if (sprite != null)
            {
                spriteCache[assetPath] = sprite;
            }

            return sprite;
        }

        /// <summary>不透明像素（alpha &gt; 8）的包围盒；全透明返回零矩形。</summary>
        private static Rect ContentRect(Texture2D texture)
        {
            Color32[] pixels = texture.GetPixels32();
            int width = texture.width;
            int height = texture.height;
            int minX = width;
            int minY = height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x].a <= 8)
                    {
                        continue;
                    }

                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return new Rect(0f, 0f, 0f, 0f);
            }

            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>同一道具永远得到同一个颜色，让共用的兜底图标也能一眼区分。</summary>
        private static Color TintFor(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId))
            {
                return Color.white;
            }

            int hash = 0;
            string key = item.itemId;
            for (int i = 0; i < key.Length; i++)
            {
                hash = unchecked(hash * 31 + key[i]);
            }

            float hue = Mathf.Abs(hash % 360) / 360f;
            return Color.HSVToRGB(hue, 0.45f, 0.95f);
        }

        // ── 闸门与样式 ──────────────────────────────────────────

        private void AcquireGate()
        {
            if (ownsGate)
            {
                return;
            }

            ownsGate = true;
            GameplayInputGate.Acquire(this);
        }

        private void ReleaseGate()
        {
            if (!ownsGate)
            {
                return;
            }

            ownsGate = false;
            GameplayInputGate.Release(this, true);
        }

        private void ApplyInventoryPanelSprite(Image background)
        {
            Sprite sprite = theme.inventoryPanelSprite != null ? theme.inventoryPanelSprite : theme.panelSprite;
            GameUiStyle.ApplyPanelSprite(background, sprite, theme.panelBackground);
        }

        // ── 小工具 ──────────────────────────────────────────────

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private Text CreateLabel(Transform parent, string name, string content, GameUiTextStyle style, bool inverse, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.alignment = alignment;
            text.raycastTarget = false;
            // 2026-10-28：用 ApplyText 而不是 ApplyPixelText。挂 PixelText 组件后
            // OnEnable 会按样式字号再刷一遍，下面所有显式写死的字号都会被抹回 12 / 24。
            GameUiStyle.ApplyText(text, theme, style, inverse);
            return text;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            return rect.gameObject.AddComponent<Image>();
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            UnityEngine.Events.UnityAction onClick, int labelSize = 0)
        {
            RectTransform rect = CreateRect(name, parent, size, pos);
            Image image = rect.gameObject.AddComponent<Image>();

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            Text text = CreateLabel(rect, "Label", label, GameUiTextStyle.ButtonText, true, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);

            // 原型按钮：木底纸字，悬停提亮到浅木，不用主题里的旧配色贴图。
            PixelButton pixel = rect.gameObject.AddComponent<PixelButton>();
            pixel.theme = theme;
            pixel.applyOnAwake = false;
            pixel.solidBackground = true;
            pixel.solidNormal = PrototypeUiKit.Wood;
            pixel.solidHover = PrototypeUiKit.Tan;
            pixel.solidDisabled = PrototypeUiKit.WoodDark;
            pixel.background = image;
            pixel.labelText = text;
            pixel.ApplyStyle();
            PrototypeUiKit.AddOutline(rect, PrototypeUiKit.Ink, 1f);

            if (labelSize > 0)
            {
                // 2026-10-28：主题 ButtonText 是 24 号，塞进 36~44 高的按钮里，
                // 两个汉字直接叠成一团（截图可见「关闭」「道具」「上页」）。
                // 压小字号有两道拦截：PixelButton 的 OnEnable（applyOnAwake）
                // 和 ApplyPixelText 顺手挂上的 PixelText 组件（它 OnEnable 会按样式刷回 24）。
                PixelText autoStyle = text.GetComponent<PixelText>();
                if (autoStyle != null)
                {
                    autoStyle.enabled = false;
                }

                text.fontSize = labelSize;
                text.color = PrototypeUiKit.Paper;
            }

            button.onClick.AddListener(onClick);
            return button;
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
