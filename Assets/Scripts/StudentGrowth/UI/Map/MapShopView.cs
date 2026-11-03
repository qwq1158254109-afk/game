using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class MapShopView : MonoBehaviour
    {
        private const string HeaderColor = "#42D6A4";
        private const string LabelColor = "#9DA7B3";
        private const string ValueColor = "#E9EDF2";
        private const string HintColor = "#73E7C1";
        // 2026-10-27：横条改成货架格子（用户：「购买卡牌用这种栏不合适，
        // 能做成货架上摆着卡牌或者物品的形式吗」）。
        // 2026-10-28（T6）：左侧腾出立绘列，格子由 372 缩到 292 ——
        // 3*292 + 2*22 = 920 = 列表区宽；2*162 + 20 = 344 = 列表区高。
        // 原来 3*372+2*22=1160 铺满整行，没有立绘的位置。
        private const float StockRowHeight = 162f;
        private const float StockRowSpacing = 20f;
        private const float StockColumnWidth = 292f;
        private const float StockColumnGap = 22f;
        private const int StockColumns = 3;
        private const int StockPageRows = 2;
        private const int MaxVisibleStockItems = StockColumns * StockPageRows;

        /// <summary>左侧立绘列（2026-10-28，T6）。列表区左边界 = 20 + 220 + 20 = 260。</summary>
        private const float PortraitColumnWidth = 220f;
        private const float PortraitColumnGap = 20f;
        private const float StockListLeft = 20f + PortraitColumnWidth + PortraitColumnGap;
        private const float StockListWidth = StockColumns * StockColumnWidth + (StockColumns - 1) * StockColumnGap;

        /// <summary>
        /// 店长立绘（占位，2026-10-28 T6）：用场景里同一套 32x32 角色帧放大 6 倍（192px），
        /// Point 采样保持像素块。真立绘到位后换这张路径即可，布局不用动。
        /// （另有一张 256x256 的 char_shop_owner.png，但那是带扫描线条纹的风格化图，
        /// 和场景里的店长不是同一个形象，摆一起会让人以为是另一个角色。）
        /// </summary>
        private const string ShopOwnerPortraitPath =
            "Assets/Art/New2_0/Characters/ShopOwner/Yellow/Frames/yellow_shop_owner_down_1.png";
        /// <summary>32 的整数倍：6 倍 = 192，避免非整数缩放把像素块拉得宽窄不一。</summary>
        private const float PortraitSize = 192f;

        // 卡牌区在道具区下方。面板原高 424 放不下第二块列表，扩到 660；
        // 场景里已序列化的实例不会重跑 BuildDefaultLayout，靠 EnsureLayoutExpanded 幂等修正。
        private const float ShopPanelHeight = 540f;
        private const float CardSectionTitleTop = -362f;
        private const float CardListTop = -386f;
        private const float CardListHeight = 198f;

        // 2026-10-27：顶栏右侧三件套（金钱图标 / 金钱文本 / 关闭按钮）此前在
        // BuildDefaultLayout 和 EnsureLayoutExpanded 里各写一份坐标，两处对不上，
        // 表现为「金钱文本压住关闭按钮」（1400 宽下重叠 12px；旧版迁移分支更离谱，
        // 直接把关闭按钮挪到 x=516 的顶栏中间）。现在坐标只在 LayoutTopBar 里推导一次。
        // 画布参考分辨率 1280x720（MapUiFactory.EnsureRuntimeCanvas），
        // 面板必须窄于 1280，否则左右被裁。1200 留 40px 边。
        private const float PanelWidth = 1200f;
        private const float TopBarRightMargin = 20f;
        private const float CloseButtonWidth = 112f;
        private const float CloseButtonHeight = 46f;
        private const float MoneyTextWidth = 120f;
        private const float MoneyIconSize = 28f;
        private const float MoneyIconGap = 8f;
        private const float MoneyCloseGap = 16f;

        /// <summary>
        /// 商店格子专用底图（2026-10-27）：button_normal 去掉 y=7 那条金色高光线。
        /// 木牌原图 64x24、九宫格 border 5，y=5..18 属于可拉伸区——1px 金线在 372x162
        /// 的格子里被纵向拉成约 10px 的粗黄带（用户截图报的「黄条」）。
        /// 按钮只有 46 高，同一张图拉伸 2px 是可用的高光，所以不去动全局贴图，
        /// 只给高格子换这一张内容区纯木色的变体。
        /// </summary>
        private const string StockSkinResourcePath = "StudentGrowth/UI/button_normal_flat";

        /// <summary>
        /// 商店格子悬停底图（2026-10-27）：button_hover 去掉可拉伸区里的高光行。
        /// 同一张九宫格，y=5 的近白高光和 y=7 的浅黄线在 162 高的格子里都被拉成
        /// 约 10px 的粗带，悬停时格子上会横着两条亮条（用户报的「选中态黄条」）。
        /// 内容区统一成金色，悬停就只剩边框。
        /// </summary>
        private const string StockHoverSkinResourcePath = "StudentGrowth/UI/button_hover_flat";

        public UIThemeConfig theme;
        public GameSessionState sessionState;
        public FullscreenMapHudView hudView;
        public GameObject panelRoot;
        public PixelPanel panelStyle;
        public CanvasGroup canvasGroup;
        public Image shopIcon;
        public Image moneyIcon;
        public Text titleText;
        public Text moneyText;
        public Text descriptionText;
        public Text feedbackText;
        public RectTransform stockListRoot;
        public Button closeButton;

        /// <summary>用户主动关闭时的一次性回调（见 SetCloseCallback）。</summary>
        private Action closeCallback;

        // 2026-10-26 商店改版：道具与卡牌改用页签切换，共用同一块列表区域。
        private Button tabItemButton;
        private Button tabCardButton;
        private int currentTab;

        // 2026-10-26：每页 2x3 = 6 件，超出靠翻页。道具与卡牌各自记页码。
        private Button prevPageButton;
        private Button nextPageButton;
        private Text pageLabel;
        private int stockPage;
        private int cardPage;
        // 2026-10-26：道具/卡牌的图标走 imagePath 按需读盘。Refresh 每次
        // 买卖都会重跑，不缓存就是反复 IO。
        private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

        public List<ItemData> stockItems = new List<ItemData>();
        public List<CardData> shopCards = new List<CardData>();
        public RectTransform cardListRoot;
        public Text cardSectionTitle;

        /// <summary>左侧店长立绘列（2026-10-28，T6）。真立绘到位后只换 ShopOwnerPortraitPath。</summary>
        public RectTransform portraitRoot;
        public Image portraitImage;
        private static Sprite portraitSprite;

        private readonly ShopPurchaseService purchaseService = new ShopPurchaseService();

        private void Awake()
        {
            ResolveReferences();
            // 不在此 Hide：首次 Show() 激活时会同步触发 Awake，Hide 会吞掉这次显示。
            // 初始不可见由场景序列化 inactive + 工厂 BuildDefaultLayout 末尾的 Hide() 保证。
        }

        private void OnEnable()
        {
            ApplyStyle();
            EnsureCloseButtonBound();
        }

        /// <summary>
        /// 修复（2026-10-16）：与 MapActivityResultView 同源问题——场景序列化实例
        /// 从未经过 BuildDefaultLayout，closeButton.onClick 为空导致按钮点不动。
        /// 每次显示时幂等补绑。
        /// </summary>
        private void EnsureCloseButtonBound()
        {
            if (closeButton == null && panelRoot != null)
            {
                Button[] buttons = panelRoot.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (buttons[i] != null && buttons[i].gameObject.name.Contains("Close"))
                    {
                        closeButton = buttons[i];
                        break;
                    }
                }
            }

            if (closeButton == null)
            {
                return;
            }

            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
        }

        public void Configure(GameSessionState state, FullscreenMapHudView hud)
        {
            sessionState = state;
            hudView = hud;
            EnsureDefaultStock();
            ApplyStyle();
            Refresh();
        }

        /// <summary>
        /// 会话兜底。商店有三条创建路径（场景预制体 / 运行时工厂 / 对话选项 openShop），
        /// 任何一条漏掉 Configure 都会让 sessionState 为 null，界面就整体呈现
        /// 「金钱 0 + 全部金钱不足」。这里统一兜到全局共享会话，兜不到才保持 null。
        /// </summary>
        private GameSessionState ResolveSession()
        {
            if (sessionState == null)
            {
                sessionState = GameBootstrapper.SharedSession;
            }

            return sessionState;
        }

        public void SetCatalog(IReadOnlyList<ItemData> items)
        {
            stockItems.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null)
                    {
                        stockItems.Add(items[i]);
                    }
                }
            }

            Refresh();
        }

        public void BuildDefaultLayout(RectTransform parent)
        {
            if (parent == null || titleText != null && stockListRoot != null)
            {
                return;
            }

            panelRoot = panelRoot == null ? gameObject : panelRoot;
            panelRoot.name = "MapShopView";

            RectTransform panelRect = panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            panelRect.SetParent(parent, false);
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(PanelWidth, ShopPanelHeight);

            Image background = panelRoot.GetComponent<Image>();
            if (background == null)
            {
                background = panelRoot.AddComponent<Image>();
            }

            background.raycastTarget = true;
            panelStyle = panelRoot.GetComponent<PixelPanel>();
            if (panelStyle == null)
            {
                panelStyle = panelRoot.AddComponent<PixelPanel>();
            }

            panelStyle.background = background;
            panelStyle.variant = GameUiPanelVariant.Standard;
            canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panelRoot);

            shopIcon = CreateIcon("ShopIcon", panelRect);
            SetRect(shopIcon.rectTransform, new Vector2(26f, -24f), new Vector2(40f, 40f), new Vector2(0f, 1f));

            titleText = CreateText("Title", panelRect, "商店", 30, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(titleText.rectTransform, new Vector2(78f, -20f), new Vector2(300f, 48f), new Vector2(0f, 1f));

            moneyIcon = CreateIcon("MoneyIcon", panelRect);

            // 右对齐：数字变长时向左长，不会挤到关闭按钮。
            moneyText = CreateText("Money", panelRect, string.Empty, 18, FontStyle.Bold, TextAnchor.MiddleRight);

            closeButton = CreateButton("CloseButton", panelRect, "关闭", Vector2.zero, new Vector2(CloseButtonWidth, CloseButtonHeight), new Vector2(0f, 1f));
            closeButton.onClick.AddListener(Hide);
            LayoutTopBar(panelRect);

            descriptionText = CreateText("Description", panelRect, string.Empty, 17, FontStyle.Normal, TextAnchor.UpperLeft);
            descriptionText.supportRichText = true;
            descriptionText.lineSpacing = 1.05f;
            // 两行富文本（标题 + 说明）在 17 号下需要 50+ px，46 会把第二行裁成一条线。
            SetRect(descriptionText.rectTransform, new Vector2(26f, -68f), new Vector2(790f, 58f), new Vector2(0f, 1f));

            tabItemButton = CreateButton("TabItem", panelRect, "道具", new Vector2(838f, -66f), new Vector2(160f, 46f), new Vector2(0f, 1f));
            tabItemButton.onClick.AddListener(() => SetTab(0));
            tabCardButton = CreateButton("TabCard", panelRect, "卡牌", new Vector2(1014f, -66f), new Vector2(160f, 46f), new Vector2(0f, 1f));
            tabCardButton.onClick.AddListener(() => SetTab(1));

            // 左侧店长立绘列（2026-10-28，T6）：占位图，真立绘到位后只换图不动布局。
            // 容器 220x280 负责占位，真正的 Image 是它的子节点、固定 192x192（32 的 6 倍）。
            GameObject portraitObject = new GameObject("ShopPortrait", typeof(RectTransform));
            portraitRoot = portraitObject.transform as RectTransform;
            portraitRoot.SetParent(panelRect, false);
            SetRect(portraitRoot, new Vector2(20f, -170f),
                new Vector2(PortraitColumnWidth, 280f), new Vector2(0f, 1f));

            GameObject portraitImageObject = new GameObject("ShopPortraitImage", typeof(RectTransform));
            RectTransform portraitImageRect = portraitImageObject.transform as RectTransform;
            portraitImageRect.SetParent(portraitRoot, false);
            portraitImageRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitImageRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitImageRect.pivot = new Vector2(0.5f, 0.5f);
            portraitImageRect.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            portraitImageRect.anchoredPosition = Vector2.zero;
            portraitImage = portraitImageObject.AddComponent<Image>();
            // 复用 LoadIconSprite：它已经做过「缓存验活 + DontUnloadUnusedAsset + 失败不缓存」
            // 三项（2026-10-27 商店图标丢失的修复），立绘走同一条读盘链路即可。
            portraitSprite = LoadIconSprite(ShopOwnerPortraitPath);
            portraitImage.sprite = portraitSprite;
            portraitImage.type = Image.Type.Simple;
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            // 立绘只是装饰：拿不到图就整块隐藏，不占位、不显示空框。
            portraitObject.SetActive(portraitImage.sprite != null);

            GameObject stockListObject = new GameObject("StockList", typeof(RectTransform));
            stockListRoot = stockListObject.transform as RectTransform;
            stockListRoot.SetParent(panelRect, false);
            SetRect(stockListRoot, new Vector2(StockListLeft, -124f),
                new Vector2(StockListWidth, 344f), new Vector2(0f, 1f));

            cardSectionTitle = CreateText("CardSectionTitle", panelRect, "卡牌", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(cardSectionTitle.rectTransform, new Vector2(24f, CardSectionTitleTop), new Vector2(572f, 22f), new Vector2(0f, 1f));
            cardSectionTitle.gameObject.SetActive(false); // 页签替代了这个标题

            GameObject cardListObject = new GameObject("CardList", typeof(RectTransform));
            cardListRoot = cardListObject.transform as RectTransform;
            cardListRoot.SetParent(panelRect, false);
            SetRect(cardListRoot, new Vector2(StockListLeft, -124f),
                new Vector2(StockListWidth, 344f), new Vector2(0f, 1f));

            feedbackText = CreateText("Feedback", panelRect, string.Empty, 17, FontStyle.Bold, TextAnchor.MiddleLeft);
            feedbackText.supportRichText = true;
            SetRect(feedbackText.rectTransform, new Vector2(20f, 16f), new Vector2(860f, 36f), Vector2.zero);

            // 翻页组固定在反馈行右侧，不占列表空间
            // 2026-10-27：翻页原来是两个 96 宽的棕木牌按钮，和右上角的「道具/卡牌」
            // 页签长得一模一样、又都在右侧，看起来像同一组控件（用户反复说
            // 「翻页影响页签，两者应该独立」）。改成紧凑箭头 + 纯色底，视觉上分开。
            prevPageButton = CreateButton("PrevPage", panelRect, "<", new Vector2(1018f, 14f), new Vector2(40f, 40f), new Vector2(0f, 0f));
            StylePagerButton(prevPageButton);
            prevPageButton.onClick.AddListener(() => ChangePage(-1));

            pageLabel = CreateText("PageLabel", panelRect, string.Empty, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetRect(pageLabel.rectTransform, new Vector2(1066f, 14f), new Vector2(60f, 40f), new Vector2(0f, 0f));

            nextPageButton = CreateButton("NextPage", panelRect, ">", new Vector2(1134f, 14f), new Vector2(40f, 40f), new Vector2(0f, 0f));
            StylePagerButton(nextPageButton);
            nextPageButton.onClick.AddListener(() => ChangePage(1));

            ApplyStyle();
            SetTab(0);
            Hide();
        }

        public void Show()
        {
            ResolveReferences();
            ResolveSession();
            EnsureLayoutExpanded();
            EnsureDefaultStock();
            SetVisible(true);
            PanelIntroEffect.Attach(panelRoot, 6f);
            Refresh();
        }

        public void Hide()
        {
            // 只有「面板确实可见」才算一次关闭：BuildDefaultLayout / EnsureLayoutExpanded
            // 末尾也会调 Hide 做初始收起，那种调用不能触发关闭回调。
            bool wasVisible = panelRoot != null && panelRoot.activeSelf;
            SetVisible(false);

            if (!wasVisible)
            {
                return;
            }

            Action callback = closeCallback;
            closeCallback = null;
            callback?.Invoke();
        }

        /// <summary>
        /// 登记「用户关掉商店」的一次性回调（2026-10-27：售货员那条线要关店回对话菜单）。
        /// 传 null 可清除。回调在下次 Hide 且面板确实可见时触发一次，之后自动清空，
        /// 所以别的入口（活动买道具）打开商店不会被上一条回调误触发。
        /// </summary>
        public void SetCloseCallback(Action callback)
        {
            closeCallback = callback;
        }

        public void Refresh()
        {
            if (panelRoot == null || !panelRoot.activeSelf)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            SetText(titleText, "商店");
            SetText(moneyText, ResolveMoneyText());
            SetText(descriptionText, BuildDescriptionText());
            ApplyIcon(shopIcon, resolved.inventoryIcon, resolved.bodyText);
            ApplyIcon(moneyIcon, resolved.moneyIcon, resolved.gold);
            RefreshStockList();
            RefreshCardList();
            RefreshTabState();
            RefreshPageState();
            ApplyStyle();
        }

        /// <summary>
        /// 切换道具 / 卡牌页签。两个列表挂在同一块区域（y -110 起、1160x252），
        /// 靠 SetActive 切换，不再像旧版那样上下堆叠。
        /// </summary>
        /// <summary>翻页。页码在各自 Refresh 里做 Clamp，越界会自动收敛。</summary>
        private void ChangePage(int delta)
        {
            if (currentTab == 0)
            {
                stockPage += delta;
            }
            else
            {
                cardPage += delta;
            }

            Refresh();
        }

        /// <summary>按当前页签与商品数决定翻页组的显隐和页码文案。</summary>
        private void RefreshPageState()
        {
            int total = currentTab == 0 ? stockItems.Count : shopCards.Count;
            int pageCount = Mathf.Max(1, (total + MaxVisibleStockItems - 1) / MaxVisibleStockItems);
            int current = Mathf.Clamp(currentTab == 0 ? stockPage : cardPage, 0, pageCount - 1);

            bool needsPaging = pageCount > 1;
            if (prevPageButton != null)
            {
                prevPageButton.gameObject.SetActive(needsPaging);
                prevPageButton.interactable = current > 0;
            }

            if (nextPageButton != null)
            {
                nextPageButton.gameObject.SetActive(needsPaging);
                nextPageButton.interactable = current < pageCount - 1;
            }

            if (pageLabel != null)
            {
                pageLabel.gameObject.SetActive(needsPaging);
                pageLabel.text = needsPaging ? (current + 1) + "/" + pageCount : string.Empty;
            }
        }

        private void SetTab(int tab)
        {
            currentTab = tab;
            if (stockListRoot != null)
            {
                stockListRoot.gameObject.SetActive(tab == 0);
            }

            if (cardListRoot != null)
            {
                cardListRoot.gameObject.SetActive(tab == 1);
            }

            RefreshTabState();

            // 2026-10-27：切页签必须重建列表并重算页码。
            // 之前这里只切显隐，导致两个问题：
            // 1. 页码标签沿用上一个页签的（道具 2/2 会显示在只有 1 页的卡牌页上）
            // 2. 首次切到卡牌页时列表根本没构建过，一片空白
            // 道具与卡牌的页码各自独立（stockPage / cardPage），Refresh 里按
            // currentTab 取对应的那个并重新 Clamp。
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Refresh();
            }
            else
            {
                RefreshPageState();
            }
        }

        private void RefreshTabState()
        {
            // 选中态用暖金底 + 深棕字，未选中用深褐底 + 米黄字。
            // 不用 theme 字段是怕主题里没有对应的 button 配色项。
            StyleTab(tabItemButton, currentTab == 0);
            StyleTab(tabCardButton, currentTab == 1);
        }

        private static void StyleTab(Button button, bool active)
        {
            if (button == null)
            {
                return;
            }

            // 原型页签：选中的是纸底深字，未选中是木底纸字。
            Color tint = active ? PrototypeUiKit.Paper : PrototypeUiKit.Wood;

            Image background = button.targetGraphic as Image;
            if (background != null)
            {
                // 页签靠纯色区分当前页。必须清掉 sprite：否则主题底图（尤其点击后
                // 被换上的 button_selected.png）会被这个 tint 染成暗绿。
                background.sprite = null;
                background.type = Image.Type.Simple;
                background.color = tint;
            }

            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null)
            {
                // 纯色方案：别换图，悬停只做提亮。
                pixelButton.restingSprite = null;
                pixelButton.hoverSprite = null;
                pixelButton.SetRestingColor(tint);
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.color = active ? PrototypeUiKit.Deep : PrototypeUiKit.Paper;
            }
        }

        private void RefreshStockList()
        {
            ClearStockList();
            if (stockListRoot == null)
            {
                return;
            }

            EnsureDefaultStock();
            if (stockItems.Count == 0)
            {
                Text emptyText = CreateText("Empty", stockListRoot, "今日暂无商品。", 17, FontStyle.Normal, TextAnchor.UpperLeft);
                SetRect(emptyText.rectTransform, Vector2.zero, new Vector2(560f, 30f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(emptyText, theme, GameUiTextStyle.Body);
                return;
            }

            int pageCount = Mathf.Max(1, (stockItems.Count + MaxVisibleStockItems - 1) / MaxVisibleStockItems);
            stockPage = Mathf.Clamp(stockPage, 0, pageCount - 1);
            int start = stockPage * MaxVisibleStockItems;
            int count = Mathf.Min(MaxVisibleStockItems, stockItems.Count - start);
            for (int i = 0; i < count; i++)
            {
                int col = i % StockColumns;
                int row = i / StockColumns;
                Button itemButton = CreateStockButton(stockItems[start + i], start + i);
                RectTransform rect = itemButton.transform as RectTransform;
                SetRect(rect,
                    new Vector2(col * (StockColumnWidth + StockColumnGap), -row * (StockRowHeight + StockRowSpacing)),
                    new Vector2(StockColumnWidth, StockRowHeight),
                    new Vector2(0f, 1f));
            }

            // 翻页后不再需要「还有 N 件未显示」提示
        }

        private Button CreateStockButton(ItemData item, int index)
        {
            Button button = CreateButton("ShopItem_" + index, stockListRoot, ResolveItemName(item), Vector2.zero, new Vector2(StockColumnWidth, StockRowHeight), new Vector2(0f, 1f));
            // 买不起时保持不可点，让 SetSelectedButtonVisual 走 disabled 灰态，
            // 玩家一眼能看出哪些买不了（横条右下也写着「金钱不足」）。
            // 点击反馈交给 feedbackText——下方仍会写原因。
            button.interactable = CanAfford(item);
            ItemData captured = item;
            button.onClick.AddListener(() => Purchase(captured));
            ConfigureStockButton(button, item);
            return button;
        }

        private void ConfigureStockButton(Button button, ItemData item)
        {
            if (button == null)
            {
                return;
            }

            RectTransform rect = button.transform as RectTransform;
            if (rect == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);

            // 悬停放大 1.05：主题默认 1.02 在格子上几乎看不出来。
            // 底图用木牌贴图（用户要「悬停时那种形状」），变形问题在
            // ForceStockBackground 里用 pixelsPerUnitMultiplier 压住。
            PixelButton cellButton = button.GetComponent<PixelButton>();
            if (cellButton != null)
            {
                cellButton.hoverScaleOverride = 1.05f;
            }

            // 2026-10-26：所有商品横条强制使用同一张底图。
            // 之前左右两列出现不同外观（右边有内嵌亮边、左边没有），
            // 说明某条分支改过 background.sprite（selected / disabled 都会换图）。
            // 这里统一钉死，不依赖按钮状态。
            ForceStockBackground(button, resolved);

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = ResolveItemName(item);
                label.alignment = TextAnchor.MiddleLeft;
                // 2026-10-27：名字此前用 ButtonText 的 24 号字塞进 28 高的框，
                // 像素字一行就要 30+ px，被 verticalOverflow=Truncate 整行裁掉 ——
                // 表现就是「商品名字没显示」。格子布局下给足 34 高，字号 20。
                // 木牌有 5px 的上边框（九宫格拉伸后约 9px），内容从 -10 起会被压住，
                // 统一往下挪到 -24。
                // 2026-10-28（T6）：格子 372→292，格内四件套整体左移收窄。
                SetRect(label.rectTransform, new Vector2(74f, -24f), new Vector2(150f, 34f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(label, resolved, GameUiTextStyle.ButtonText, true);
                label.fontSize = 18;
            }

            // 第三个参数是染色：原来传 inverseText（深色），图标被整体压暗，
            // 在深棕横条上等于看不见。图标应该保持原色。
            CreateStockIcon("ItemIcon", rect, ResolveItemSprite(item, resolved), new Vector2(14f, -28f), new Vector2(52f, 52f), Color.white);

            Text priceText = CreateText("Price", rect, "$" + ShopPurchaseService.ResolvePrice(item), 15, FontStyle.Bold, TextAnchor.MiddleRight);
            // 2026-10-27：价格贴着格子右边缘，$98 这种三位数看起来溢出。
            // 框右边缘从 358 收到 344，字号 18 -> 16。
            // 2026-10-28（T6）：格子缩到 292，价格右边界跟着收到 278。
            SetRect(priceText.rectTransform, new Vector2(214f, -24f), new Vector2(64f, 34f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(priceText, resolved, GameUiTextStyle.StatText, true);
            priceText.fontSize = 15;
            priceText.color = resolved.gold;

            Text detailText = CreateText("Detail", rect, BuildStockDetail(item), 14, FontStyle.Normal, TextAnchor.UpperLeft);
            // 效果说明原来 12 号（SmallText 样式），用户反馈偏小，提到 14。
            // 2026-10-28（T6）：格子宽 292，扣掉图标列后还有 204，够放两行。
            SetRect(detailText.rectTransform, new Vector2(74f, -62f), new Vector2(204f, 50f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(detailText, resolved, GameUiTextStyle.SmallText, true);
            detailText.fontSize = 14;
            detailText.lineSpacing = 1f;

            bool affordable = CanAfford(item);
            Text statusText = CreateText("Status", rect, affordable ? "可购买" : "金钱不足", 14, FontStyle.Bold, TextAnchor.MiddleRight);
            // 2026-10-28：状态字原来是 x=278 宽 66（右边缘 344），这是 T6 把格子从 372
            // 缩到 292 后漏改的坐标 —— 文字右对齐到格子外 52px，第三列直接被屏幕裁掉，
            // 用户看到的就是「可购买飞出去了」。改成占满内容区（74..274，右对齐），
            // 与价格列（214..278）同一条右边线，整块落在格子内。
            SetRect(statusText.rectTransform, new Vector2(74f, -118f), new Vector2(200f, 26f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(statusText, resolved, GameUiTextStyle.SmallText, true);
            statusText.fontSize = 13;
            statusText.color = affordable ? resolved.success : resolved.danger;
        }

        private void RefreshCardList()
        {
            ClearCardList();
            if (cardListRoot == null)
            {
                return;
            }

            EnsureDefaultStock();
            if (shopCards.Count == 0)
            {
                Text emptyText = CreateText("CardEmpty", cardListRoot, "今日暂无卡牌出售。", 16, FontStyle.Normal, TextAnchor.UpperLeft);
                SetRect(emptyText.rectTransform, Vector2.zero, new Vector2(560f, 28f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(emptyText, theme, GameUiTextStyle.Body);
                return;
            }

            int pageCount = Mathf.Max(1, (shopCards.Count + MaxVisibleStockItems - 1) / MaxVisibleStockItems);
            cardPage = Mathf.Clamp(cardPage, 0, pageCount - 1);
            int start = cardPage * MaxVisibleStockItems;
            int count = Mathf.Min(MaxVisibleStockItems, shopCards.Count - start);
            for (int i = 0; i < count; i++)
            {
                int col = i % StockColumns;
                int row = i / StockColumns;
                Button cardButton = CreateCardButton(shopCards[start + i], start + i);
                RectTransform rect = cardButton.transform as RectTransform;
                SetRect(rect,
                    new Vector2(col * (StockColumnWidth + StockColumnGap), -row * (StockRowHeight + StockRowSpacing)),
                    new Vector2(StockColumnWidth, StockRowHeight),
                    new Vector2(0f, 1f));
            }

            // 翻页后不再需要「还有 N 张未显示」提示
        }

        private Button CreateCardButton(CardData card, int index)
        {
            Button button = CreateButton("ShopCard_" + index, cardListRoot, ResolveCardName(card), Vector2.zero, new Vector2(StockColumnWidth, StockRowHeight), new Vector2(0f, 1f));
            button.interactable = CanAffordCard(card);
            CardData captured = card;
            button.onClick.AddListener(() => PurchaseCard(captured));
            ConfigureCardButton(button, card);
            return button;
        }

        private void ConfigureCardButton(Button button, CardData card)
        {
            if (button == null)
            {
                return;
            }

            RectTransform rect = button.transform as RectTransform;
            if (rect == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);

            PixelButton cellButton = button.GetComponent<PixelButton>();
            if (cellButton != null)
            {
                cellButton.hoverScaleOverride = 1.05f;
            }

            ForceStockBackground(button, resolved);

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = ResolveCardName(card);
                label.alignment = TextAnchor.MiddleLeft;
                // 木牌有 5px 的上边框（九宫格拉伸后约 9px），内容从 -10 起会被压住，
                // 统一往下挪到 -24。
                // 2026-10-28：名字宽度 190 → 118，右边缘收到 210，给价格（214 起）让位。
                SetRect(label.rectTransform, new Vector2(92f, -24f), new Vector2(118f, 34f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(label, resolved, GameUiTextStyle.ButtonText, true);
                label.fontSize = 20;
            }

            // 卡牌素材是竖版，给 64x84 让它像一张牌立在格子里。
            CreateStockIcon("CardIcon", rect, ResolveCardSprite(card, resolved), new Vector2(16f, -22f), new Vector2(60f, 80f), Color.white);

            Text priceText = CreateText("Price", rect, "$" + ShopPurchaseService.ResolveCardPrice(card), 15, FontStyle.Bold, TextAnchor.MiddleRight);
            // 2026-10-27：价格贴着格子右边缘，$98 这种三位数看起来溢出。
            // 框右边缘从 358 收到 344，字号 18 -> 16。
            // 2026-10-28：价格右边缘原来到 344（格子只有 292），与道具页的 214..278 对齐。
            SetRect(priceText.rectTransform, new Vector2(214f, -24f), new Vector2(60f, 34f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(priceText, resolved, GameUiTextStyle.StatText, true);
            priceText.fontSize = 16;
            priceText.color = resolved.gold;

            Text detailText = CreateText("Detail", rect, BuildCardDetail(card), 14, FontStyle.Normal, TextAnchor.UpperLeft);
            // 2026-10-28：detail 原来 92 宽 268（右边缘 360），超出格子 68px；
            // 收到 84..274，与道具页同一条右边线。
            SetRect(detailText.rectTransform, new Vector2(84f, -62f), new Vector2(190f, 50f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(detailText, resolved, GameUiTextStyle.SmallText, true);
            detailText.fontSize = 14;
            detailText.lineSpacing = 1f;

            bool affordable = CanAffordCard(card);
            Text statusText = CreateText("Status", rect, affordable ? "可购买" : "金钱不足", 14, FontStyle.Bold, TextAnchor.MiddleRight);
            // 2026-10-28：与道具页同一个漏改，收到格子内（84..274）。
            SetRect(statusText.rectTransform, new Vector2(84f, -118f), new Vector2(190f, 26f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(statusText, resolved, GameUiTextStyle.SmallText, true);
            statusText.fontSize = 13;
            statusText.color = affordable ? resolved.success : resolved.danger;
        }

        private void PurchaseCard(CardData card)
        {
            ShopCardPurchaseResult result = purchaseService.TryPurchaseCard(card, sessionState);
            SetCardFeedback(result);
            if (result.success)
            {
                Sfx.World.Coin();
            }

            if (result.success && hudView != null)
            {
                hudView.Refresh();
            }

            Refresh();
        }

        private void SetCardFeedback(ShopCardPurchaseResult result)
        {
            if (feedbackText == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            Color color = result != null && result.success ? resolved.success : resolved.danger;
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string message = result == null || string.IsNullOrEmpty(result.message) ? "购买处理失败。" : result.message;
            feedbackText.text = "<color=#" + hex + ">" + message + "</color>";
        }

        private bool CanAffordCard(CardData card)
        {
            GameSessionState state = ResolveSession();
            if (state == null || state.playerState == null)
            {
                return false;
            }

            return state.playerState.money >= ShopPurchaseService.ResolveCardPrice(card);
        }

        private static string ResolveCardName(CardData card)
        {
            if (card == null)
            {
                return "未命名卡牌";
            }

            if (!string.IsNullOrEmpty(card.displayName))
            {
                return card.displayName;
            }

            return string.IsNullOrEmpty(card.cardId) ? "未命名卡牌" : card.cardId;
        }

        private static string BuildCardDetail(CardData card)
        {
            if (card == null)
            {
                return "卡牌数据缺失";
            }

            string rarity = GetRarityLabel(card.rarity);
            string description = string.IsNullOrEmpty(card.description) ? "暂无说明" : card.description;
            return rarity + " · 费用 " + card.cost + " · " + Truncate(description, 22);
        }

        private static string GetRarityLabel(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Rare:
                    return "稀有";
                case CardRarity.Uncommon:
                    return "罕见";
                default:
                    return "普通";
            }
        }

        private void ClearCardList()
        {
            if (cardListRoot == null)
            {
                return;
            }

            for (int i = cardListRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = cardListRoot.GetChild(i);
                child.SetParent(null, false);
                // 2026-10-27：必须先关掉再 Destroy。Destroy 是延迟到帧末的，
                // 而 SetParent(null) 之后节点留在场景根、localPosition 还是原来那套，
                // 世界位置就飘了 —— 这一帧里旧的格子会以错位的形态继续渲染，
                // 看起来就是「翻页后冒出几条横条/绿线」。SetActive(false) 立即生效。
                child.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        /// <summary>
        /// 拆掉旧布局并按当前代码重建。用于场景里序列化的历史实例——
        /// BuildDefaultLayout 有「已有 titleText/stockListRoot 就直接返回」的保护，
        /// 不清空引用它永远不会重排。
        /// </summary>
        private void RebuildLayout(RectTransform panelRect)
        {
            // 记住原来的父节点。BuildDefaultLayout(parent) 内部会执行
            // panelRect.SetParent(parent)，如果把它自己传进去就是「自己当自己的父」，
            // Unity 直接报错。
            Transform originalParent = panelRect.parent;

            // 必须用 DestroyImmediate：Destroy 是延迟到帧末销毁，而紧接着就要
            // 重建一套新子节点，同一帧内两套 UI 并存。旧字段仍指向「待销毁」的
            // 组件，任何一次访问都会抛 NullReference。UI 重建开销很小，立即销毁。
            for (int i = panelRect.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(panelRect.GetChild(i).gameObject);
            }

            // 清空全部子节点引用，绕过 BuildDefaultLayout 的 early return，
            // 也避免后续代码拿着已销毁对象继续用。
            titleText = null;
            moneyText = null;
            descriptionText = null;
            feedbackText = null;
            stockListRoot = null;
            cardListRoot = null;
            cardSectionTitle = null;
            tabItemButton = null;
            tabCardButton = null;
            prevPageButton = null;
            nextPageButton = null;
            pageLabel = null;
            closeButton = null;
            shopIcon = null;
            moneyIcon = null;
            portraitRoot = null;
            portraitImage = null;

            panelRect.sizeDelta = new Vector2(PanelWidth, ShopPanelHeight);
            BuildDefaultLayout(originalParent as RectTransform);
        }

        /// <summary>
        /// 幂等把面板撑到含卡牌区的高度，并补齐缺失的卡牌列表节点。
        /// 场景里已序列化的 MapShopView 实例不会再走 BuildDefaultLayout，
        /// 没有这一步就会出现「加了卡牌但界面上看不到」。
        /// </summary>
        private void EnsureLayoutExpanded()
        {
            if (panelRoot == null)
            {
                return;
            }

            RectTransform panelRect = panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            // 2026-10-26：三列改版后，场景里序列化的旧实例（620x660 单列布局）
            // 不会走 BuildDefaultLayout，只补高度是修不好的——旧高度 660 反而
            // 比新高度 400 大，连高度判断都过不了。这里按面板宽度判定版本，
            // 不是 1200 就拆掉子节点整体重建。
            if (!Mathf.Approximately(panelRect.sizeDelta.x, PanelWidth))
            {
                RebuildLayout(panelRect);
                return;
            }

            // 2026-10-28（T6）：加立绘列后列表区从 1160 缩到 920、左边界 20 → 260。
            // 面板宽度没变，所以上面的版本判定抓不到这种旧实例，这里按列表宽度补一刀。
            if (stockListRoot == null || !Mathf.Approximately(stockListRoot.sizeDelta.x, StockListWidth))
            {
                RebuildLayout(panelRect);
                return;
            }

            if (panelRect != null && panelRect.sizeDelta.y < ShopPanelHeight)
            {
                panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, ShopPanelHeight);
            }

            if (cardSectionTitle == null && panelRect != null)
            {
                cardSectionTitle = CreateText("CardSectionTitle", panelRect, "卡牌", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetRect(cardSectionTitle.rectTransform, new Vector2(24f, CardSectionTitleTop), new Vector2(572f, 22f), new Vector2(0f, 1f));
                // 卡牌已改成页签共用列表区，这个旧标题必须藏起来：它落在列表区下方，
                // 18 号字塞进 22 高的框会被裁成一条绿色横带（截图里那条绿线就是它）。
                cardSectionTitle.gameObject.SetActive(false);
            }

            if (cardListRoot == null && panelRect != null)
            {
                GameObject cardListObject = new GameObject("CardList", typeof(RectTransform));
                cardListRoot = cardListObject.transform as RectTransform;
                cardListRoot.SetParent(panelRect, false);
                // 卡牌已改成页签共用列表区，兜底也按同一块区域建，不要再退回旧版上下堆叠坐标。
                SetRect(cardListRoot, new Vector2(20f, -124f), new Vector2(1160f, 344f), new Vector2(0f, 1f));
            }

            // 关闭按钮也归位：场景里序列化的是旧版小尺寸，右边缘会被面板裁掉一半。
            // 坐标统一由 LayoutTopBar 推导，不要再在这里写死旧版数字（会挪到顶栏中间）。
            LayoutTopBar(panelRect);
        }

        /// <summary>
        /// 顶栏右侧布局的唯一来源。关闭按钮贴右边缘，金钱文本在其左侧右对齐，
        /// 金钱图标再往左，三者间距全部由常量推导。
        /// </summary>
        private void LayoutTopBar(RectTransform panelRect)
        {
            if (panelRect == null)
            {
                return;
            }

            float closeLeft = PanelWidth - TopBarRightMargin - CloseButtonWidth;
            float moneyRight = closeLeft - MoneyCloseGap;
            float moneyLeft = moneyRight - MoneyTextWidth;
            float iconLeft = moneyLeft - MoneyIconGap - MoneyIconSize;

            if (moneyIcon != null)
            {
                SetRect(moneyIcon.rectTransform, new Vector2(iconLeft, -28f), new Vector2(MoneyIconSize, MoneyIconSize), new Vector2(0f, 1f));
            }

            if (moneyText != null)
            {
                SetRect(moneyText.rectTransform, new Vector2(moneyLeft, -24f), new Vector2(MoneyTextWidth, 36f), new Vector2(0f, 1f));
            }

            if (closeButton != null)
            {
                SetRect(closeButton.transform as RectTransform, new Vector2(closeLeft, -20f), new Vector2(CloseButtonWidth, CloseButtonHeight), new Vector2(0f, 1f));
            }
        }

        private void Purchase(ItemData item)
        {
            ShopPurchaseResult result = purchaseService.TryPurchase(item, sessionState);
            SetFeedback(result);
            if (result.success)
            {
                Sfx.World.Coin();
            }

            if (result.success && hudView != null)
            {
                hudView.Refresh();
            }

            Refresh();
        }

        private void SetFeedback(ShopPurchaseResult result)
        {
            if (feedbackText == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            Color color = result != null && result.success ? resolved.success : resolved.danger;
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string message = result == null || string.IsNullOrEmpty(result.message) ? "购买处理失败。" : result.message;
            feedbackText.text = "<color=#" + hex + ">" + message + "</color>";
        }

        private void EnsureDefaultStock()
        {
            if (stockItems.Count == 0)
            {
                stockItems.AddRange(MvpSampleDataFactory.CreateDefaultShopItems());
            }

            if (shopCards.Count == 0)
            {
                shopCards.AddRange(MvpSampleDataFactory.CreateDefaultShopCards());
            }
        }

        private bool CanAfford(ItemData item)
        {
            GameSessionState state = ResolveSession();
            if (state == null || state.playerState == null)
            {
                return false;
            }

            return state.playerState.money >= ShopPurchaseService.ResolvePrice(item);
        }

        private string ResolveMoneyText()
        {
            GameSessionState state = ResolveSession();
            int money = state == null || state.playerState == null ? 0 : state.playerState.money;
            return money.ToString();
        }

        private string BuildDescriptionText()
        {
            // 2026-10-27：原来用 Section + Row 拼两行富文本，第二行在像素字体下
            // 渲染成一条实心色带（看起来像装饰线）。描述区不需要富文本，改单行纯文本。
            return "道具进背包，卡牌进主卡组；消耗品在背包使用，被动道具战斗时生效。";
        }

        private static string ResolveItemName(ItemData item)
        {
            return item == null || string.IsNullOrEmpty(item.displayName) ? "未命名道具" : item.displayName;
        }

        private static string BuildStockDetail(ItemData item)
        {
            if (item == null)
            {
                return "商品数据缺失";
            }

            string description = string.IsNullOrEmpty(item.description) ? "暂无说明" : item.description;
            return GetItemTypeLabel(item.itemType) + "·" + Truncate(description, 28);
        }

        private static string GetItemTypeLabel(ItemType type)
        {
            switch (type)
            {
                case ItemType.Passive:
                    return "被动";
                case ItemType.StageOnly:
                    return "地图";
                default:
                    return "消耗";
            }
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            {
                return value;
            }

            return value.Substring(0, Mathf.Max(0, maxLength - 1)) + "…";
        }

        public void ApplyStyle()
        {
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            // 原型商店是深木底、金描边、纸色文字，不用带旧配色的面板贴图。
            Image background = panelRoot == null ? null : panelRoot.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = GameUiStyle.GetSolidSprite();
                background.type = Image.Type.Simple;
                background.color = PrototypeUiKit.WoodDark;
                background.raycastTarget = true;
                if (panelRoot.transform is RectTransform)
                {
                    PrototypeUiKit.AddOutline((RectTransform)panelRoot.transform, PrototypeUiKit.Gold, 1f);
                }
            }

            ApplyShopText(titleText, 24, PrototypeUiKit.Gold, true);
            ApplyShopText(cardSectionTitle, 12, PrototypeUiKit.Paper, true);
            ApplyShopText(moneyText, 18, PrototypeUiKit.Gold, true);
            ApplyShopText(descriptionText, 12, PrototypeUiKit.Paper, false);
            ApplyShopText(feedbackText, 12, PrototypeUiKit.Paper, false);
            ApplyButton(closeButton);
            // 关闭按钮同样走纯色底：贴图版在浅色面板上只剩细边，用户反馈「关闭按钮不明显」。
            EnsureRowReadable(closeButton);

            if (stockListRoot != null)
            {
                Button[] buttons = stockListRoot.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    ApplyButton(buttons[i]);
                    EnsureRowReadable(buttons[i]);
                }
            }

            if (cardListRoot != null)
            {
                Button[] cardButtons = cardListRoot.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < cardButtons.Length; i++)
                {
                    ApplyButton(cardButtons[i]);
                    EnsureRowReadable(cardButtons[i]);
                }
            }
        }

        /// <summary>
        /// 商品行按钮的可读性兜底。
        ///
        /// 2026-10-23 用户截图反馈「商品没有图标和名字」。原因：按钮贴图在浅色面板上
        /// Sliced 之后只剩一条细边，而行标题用的是 ButtonText + inverse 的浅色字，
        /// 落在浅底上几乎不可见。这里把行按钮换成纯色底 + 高对比前景，不再依赖贴图。
        /// </summary>
        private void EnsureRowReadable(Button button)
        {
            if (button == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);

            // 商品横条 / 卡牌横条走 hoverOnlyVisual：底图由 ForceStockBackground 钉死，
            // 这里再刷成纯色会把带内嵌亮边的木牌冲掉。
            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null && pixelButton.hoverOnlyVisual)
            {
                return;
            }

            Image background = button.targetGraphic as Image;
            if (background != null)
            {
                background.sprite = null;
                background.type = Image.Type.Simple;
                background.color = resolved.buttonNormal;
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.color = resolved.inverseText;
            }
        }

        private static void ApplyShopText(Text label, int fontSize, Color color, bool bold)
        {
            if (label == null)
            {
                return;
            }

            label.font = GameUiStyle.ResolveTheme(null).ResolveFont();
            label.fontSize = fontSize;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
        }

        private void ApplyShopSprite(UIThemeConfig resolved)
        {
            Image background = panelStyle == null ? null : panelStyle.background;
            if (background == null || resolved.shopPanelSprite == null)
            {
                return;
            }

            background.sprite = resolved.shopPanelSprite;
            background.type = Image.Type.Sliced;
            GameUiStyle.ApplyPanelSprite(background, resolved.shopPanelSprite, resolved.panelBackground);
        }

        private void ApplyButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null)
            {
                pixelButton.theme = theme;
                if (pixelButton.hoverOnlyVisual)
                {
                    // 底图由 ForceStockBackground 钉死（带内嵌亮边的木牌），
                    // 这里若走 ApplyStyle 会被主题默认底图覆盖，只剩纯色。
                    GameUiStyle.ApplyPixelText(button.GetComponentInChildren<Text>(true), theme, GameUiTextStyle.ButtonText, true);
                    return;
                }

                pixelButton.ApplyStyle();
                return;
            }

            GameUiStyle.ApplyButton(button, button.targetGraphic as Image, theme);
            GameUiStyle.ApplyPixelText(button.GetComponentInChildren<Text>(true), theme, GameUiTextStyle.ButtonText, true);
        }

        private void ResolveReferences()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            if (panelStyle == null && panelRoot != null)
            {
                panelStyle = panelRoot.GetComponent<PixelPanel>();
            }

            if (canvasGroup == null && panelRoot != null)
            {
                canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panelRoot);
            }
        }

        private void ClearStockList()
        {
            if (stockListRoot == null)
            {
                return;
            }

            for (int i = stockListRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = stockListRoot.GetChild(i);
                child.SetParent(null, false);
                // 2026-10-27：必须先关掉再 Destroy。Destroy 是延迟到帧末的，
                // 而 SetParent(null) 之后节点留在场景根、localPosition 还是原来那套，
                // 世界位置就飘了 —— 这一帧里旧的格子会以错位的形态继续渲染，
                // 看起来就是「翻页后冒出几条横条/绿线」。SetActive(false) 立即生效。
                child.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private static string Section(string value)
        {
            return "<color=" + HeaderColor + ">■ " + value + "</color>\n";
        }

        private static string Row(string label, string value)
        {
            return "<color=" + LabelColor + ">" + label + "</color>  <color=" + ValueColor + ">" + value + "</color>";
        }

        private static Image CreateIcon(string name, RectTransform parent)
        {
            GameObject iconObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = iconObject.transform as RectTransform;
            rect.SetParent(parent, false);
            Image image = iconObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.enabled = false;
            return image;
        }

        /// <summary>
        /// 解析道具图标：优先 imagePath 读盘，其次 ItemData.icon，再退到
        /// GameArtAssetCatalog 的约定路径，最后用主题通用图标兜底。
        /// 运行时 CreateInstance 出来的道具 icon 字段是 null，只查它必然全空。
        /// </summary>
        private static Sprite ResolveItemSprite(ItemData item, UIThemeConfig resolved)
        {
            if (item == null)
            {
                return resolved.inventoryIcon;
            }

            Sprite loaded = LoadIconSprite(item.imagePath);
            if (loaded != null)
            {
                return loaded;
            }

            if (item.icon != null)
            {
                return item.icon;
            }

            if (!string.IsNullOrEmpty(item.itemId)
                && GameArtAssetCatalog.TryGetItemIconPath(item.itemId, out string catalogPath))
            {
                loaded = LoadIconSprite(catalogPath);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            return resolved.inventoryIcon;
        }

        /// <summary>解析卡牌图标，顺序同道具。</summary>
        private static Sprite ResolveCardSprite(CardData card, UIThemeConfig resolved)
        {
            if (card == null)
            {
                return resolved.inventoryIcon;
            }

            Sprite loaded = LoadIconSprite(card.imagePath);
            if (loaded != null)
            {
                return loaded;
            }

            if (card.icon != null)
            {
                return card.icon;
            }

            if (!string.IsNullOrEmpty(card.cardId)
                && GameArtAssetCatalog.TryGetCardImagePath(card.cardId, out string catalogPath))
            {
                loaded = LoadIconSprite(catalogPath);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            return resolved.inventoryIcon;
        }

        /// <summary>
        /// 从 Assets 目录读 PNG 并建 Sprite，结果进静态缓存。
        /// 与 GiftPickerView.LoadIconSprite 同一套做法；打包后 Assets 不随包
        /// 分发，会回退到通用图标，与项目内既有约定一致。
        /// </summary>
        private static Sprite LoadIconSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            if (iconCache.TryGetValue(assetPath, out Sprite cached))
            {
                // 2026-10-27：缓存里的 Sprite 是运行时 Sprite.Create 出来的，
                // 可能已经被销毁（Resources.UnloadUnusedAssets 等）。Unity 重载的
                // == 能识别「假 null」，这里必须验活 —— 直接把失效引用返回给
                // Image.sprite，表现就是「第二次打开商店图标全没了」。
                if (cached != null)
                {
                    return cached;
                }

                iconCache.Remove(assetPath);
            }

            Sprite sprite = null;
            try
            {
                // Application.dataPath 末尾可能带斜杠，直接用 Path.Combine 会拼出
                // 「Assets\/Art/...」这种混合分隔符，File.Exists 在某些情况下判假。
                // 这里统一成目录分隔符再拼。
                string dataPath = Application.dataPath.TrimEnd('/', '\\');
                string fullPath = assetPath.StartsWith("Assets/", StringComparison.Ordinal)
                    ? Path.Combine(dataPath,
                        assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar))
                    : assetPath;

                if (File.Exists(fullPath))
                {
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp
                    };
                    // 运行时贴图不在 Resources 里，默认会被 Resources.UnloadUnusedAssets 回收；
                    // 缓存持有的只是 Sprite，贴图没了 Sprite 也就废了。
                    texture.hideFlags = HideFlags.DontUnloadUnusedAsset;

                    if (texture.LoadImage(bytes))
                    {
                        texture.filterMode = FilterMode.Point;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        sprite = Sprite.Create(texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            Vector2.one * 0.5f, 100f);
                    }
                    else
                    {
                        Destroy(texture);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[MapShop] 读取图标失败：" + assetPath + " / " + exception.Message);
                sprite = null;
            }

            if (sprite == null)
            {
                // 2026-10-27：用户报「第二次打开商店图标丢失」，这里留下可追踪的日志，
                // 下次复现时能直接从 Console 看到是哪个路径读不出来。
                Debug.LogWarning("[MapShop] 图标为空：" + assetPath
                    + " | exists=" + File.Exists(assetPath)
                    + " | cache=" + iconCache.Count);
            }
            else
            {
                // 只缓存成功结果。原实现连 null 一起缓存，一旦某次读取失败
                // （比如面板在资源就绪前就 Refresh 过一次），这个路径就永久坏掉。
                iconCache[assetPath] = sprite;
            }

            return sprite;
        }

        /// <summary>
        /// 把商品横条的底图钉死成主题的 buttonSprite（Sliced 九宫格），
        /// 不随 selected / interactable 状态换图。买不起用整体压暗表示，
        /// 不改底图本身，保证 6 个横条外观一致。
        /// </summary>
        private static void ForceStockBackground(Button button, UIThemeConfig resolved)
        {
            if (button == null)
            {
                return;
            }

            Image background = button.targetGraphic as Image;
            if (background == null)
            {
                return;
            }

            // 2026-11-03：原型格子是 9 色平涂，不再用带旧配色的木牌九宫格。
            // 可购买是木底，买不起压到深木；悬停由 PixelButton 的暖色提亮负责。
            background.sprite = GameUiStyle.GetSolidSprite();
            background.type = Image.Type.Simple;
            background.color = button.interactable ? PrototypeUiKit.Wood : PrototypeUiKit.WoodDark;
            background.pixelsPerUnitMultiplier = 1f;
            PrototypeUiKit.AddOutline(background.rectTransform, PrototypeUiKit.Ink, 1f);

            // hoverOnlyVisual 的按钮靠颜色做悬停反馈，必须知道「常态色」是哪一档
            // （可购买是木色、买不起是深木），否则悬停一过就被刷回默认。
            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null)
            {
                pixelButton.restingSprite = null;
                pixelButton.hoverSprite = null;
                pixelButton.SetRestingColor(background.color);
            }
        }

        private static Sprite stockSkin;
        private static bool stockSkinResolved;

        /// <summary>
        /// 取商店格子底图。只在第一次调用时读 Resources，之后走静态缓存
        /// （每次翻页/切页签都会重建格子，不能反复 Load）。
        /// </summary>
        private static Sprite ResolveStockSkin(UIThemeConfig resolved)
        {
            if (!stockSkinResolved)
            {
                stockSkinResolved = true;
                stockSkin = Resources.Load<Sprite>(StockSkinResourcePath);
                if (stockSkin == null)
                {
                    Debug.LogWarning("[MapShopView] 找不到格子底图 Resources/" + StockSkinResourcePath
                        + "，退回主题按钮图（会出现被拉粗的金色横条）。");
                }
            }

            return stockSkin != null ? stockSkin : (resolved != null ? resolved.buttonSprite : null);
        }

        private static Sprite stockHoverSkin;
        private static bool stockHoverSkinResolved;

        /// <summary>取商店格子悬停底图，语义同 ResolveStockSkin。</summary>
        private static Sprite ResolveStockHoverSkin(UIThemeConfig resolved)
        {
            if (!stockHoverSkinResolved)
            {
                stockHoverSkinResolved = true;
                stockHoverSkin = Resources.Load<Sprite>(StockHoverSkinResourcePath);
                if (stockHoverSkin == null)
                {
                    Debug.LogWarning("[MapShopView] 找不到格子悬停底图 Resources/" + StockHoverSkinResourcePath
                        + "，退回主题按钮悬停图（会出现被拉粗的亮色横条）。");
                }
            }

            return stockHoverSkin != null ? stockHoverSkin : (resolved != null ? resolved.buttonHoverSprite : null);
        }

        private static Image CreateStockIcon(string name, RectTransform parent, Sprite sprite, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
        {
            GameObject iconObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = iconObject.transform as RectTransform;
            rect.SetParent(parent, false);
            SetRect(rect, anchoredPosition, sizeDelta, new Vector2(0f, 1f));

            Image image = iconObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            if (sprite == null)
            {
                // 商品没有 icon 资源时，原实现直接 Color.clear + enabled=false，
                // 整行看起来像「没有图标」（2026-10-23 用户截图反馈）。
                // 改成半透明占位块：既保留排版位置，也让玩家看出这里本该有个图标。
                image.color = new Color(1f, 1f, 1f, 0.22f);
                image.enabled = true;
            }
            else
            {
                image.color = color;
                image.enabled = true;
            }

            return image;
        }

        private static Text CreateText(string name, RectTransform parent, string value, int fontSize, FontStyle fontStyle, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = textObject.transform as RectTransform;
            rect.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.text = value;
            text.alignment = anchor;
            text.raycastTarget = false;
            GameUiStyle.ApplyTextFromFontSpec(text, null, fontSize, fontStyle);
            // 面板会反复 SetActive；PixelText.OnEnable 会把 ApplyShopText 设好的纸色刷回深色，
            // 表现为「进商店后上方说明变成黑字」。这里关掉它的自动重刷。
            PixelText pixelText = text.GetComponent<PixelText>();
            if (pixelText != null)
            {
                pixelText.applyOnAwake = false;
            }

            return text;
        }

        private Button CreateButton(string name, RectTransform parent, string label, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 anchor)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = buttonObject.transform as RectTransform;
            rect.SetParent(parent, false);
            SetRect(rect, anchoredPosition, sizeDelta, anchor);

            Image image = buttonObject.AddComponent<Image>();
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            // Button 默认 ColorTint 会接管 image.color：鼠标移开后把颜色刷成
            // normalColor（白），而 PixelButton 设的底色被覆盖，看起来就像
            // 「选中后再也不恢复」。送礼面板同样显式关掉（GiftPickerView:248）。
            button.transition = Selectable.Transition.None;

            Text text = CreateText("Text", rect, label, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            PixelButton pixelButton = buttonObject.AddComponent<PixelButton>();
            pixelButton.background = image;
            pixelButton.labelText = text;
            pixelButton.theme = theme;
            // 2026-10-27 用户要求：商店里「所有的都不要变绿，只保留鼠标悬停变亮」。
            // 变绿的根因是 SetSelectedButtonVisual 在 selected 时换 button_selected.png，
            // 而那张图是绿的——点击任何按钮都会触发 EventSystem 的选中态。
            // 所以商店内所有按钮都走 hoverOnlyVisual：屏蔽 selected / pointerDown，
            // 悬停用 button_normal -> button_hover 换图（棕 -> 暖金，这才是「变亮」）。
            pixelButton.hoverOnlyVisual = true;
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            pixelButton.restingSprite = resolved.buttonSprite;
            pixelButton.hoverSprite = resolved.buttonHoverSprite;
            pixelButton.ApplyStyle();
            return button;
        }

        /// <summary>翻页箭头：纯色小方块 + 悬停放大，不要木牌贴图（会和页签混淆）。</summary>
        private void StylePagerButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            PixelButton pixelButton = button.GetComponent<PixelButton>();
            if (pixelButton != null)
            {
                pixelButton.solidBackground = true;
                pixelButton.hoverScaleOverride = 1.08f;
                pixelButton.ApplyStyle();
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.fontSize = 22;
                label.color = GameUiStyle.ResolveTheme(theme).inverseText;
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
        }

        private static void ApplyIcon(Image icon, Sprite sprite, Color color)
        {
            if (icon == null)
            {
                return;
            }

            icon.sprite = sprite;
            icon.color = sprite == null ? Color.clear : color;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 anchor)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, anchor.y > 0.5f ? 1f : 0f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }
    }
}
