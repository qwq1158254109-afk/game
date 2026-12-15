using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class MapShopView : MonoBehaviour
    {
        // 旧档每页六件；校园柜台按实物数量排一整层，图书馆只有一本也不留五个空框。
        private const float StockRowHeight = 178f;
        private const float StockRowSpacing = 16f;
        private const float StockColumnWidth = 236f;
        private const float StockColumnGap = 14f;
        private const int StockColumns = 3;
        private const int MaxVisibleStockItems = StockColumns * 2;
        private const float StockListLeft = 28f;
        private const float StockListWidth = StockColumns * StockColumnWidth + (StockColumns - 1) * StockColumnGap;
        private const float StockListHeight = StockRowHeight * 2 + StockRowSpacing;
        private const float ShopPanelHeight = 620f;
        private const float ReceiptWidth = 382f;

        // 使用与场景同一张店长图。图书馆则使用本柜台的练习册图标。
        private const string ShopOwnerPortraitPath =
            "StudentGrowth/Art/Portraits/ShopOwnerElder.png";
        private const string LibrarianPortraitPath =
            "StudentGrowth/Art/Portraits/LibrarianApproved.png";
        private const float PortraitSize = 64f;
        private const float PanelWidth = 1200f;
        private const float TopBarRightMargin = 20f;
        private const float CloseButtonWidth = 112f;
        private const float CloseButtonHeight = 46f;
        private const float MoneyTextWidth = 120f;
        private const float MoneyIconSize = 28f;
        private const float MoneyIconGap = 8f;
        private const float MoneyCloseGap = 16f;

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
        private CampusJournalModal counterModal;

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
        private bool weekLibrary, campusStockLoaded;
        private ItemData selectedItem;
        private CardData selectedCard;
        private int selectedIndex = -1;
        private bool checkoutArmed, purchaseComplete;
        private RectTransform ticket;
        private Image ticketIcon;
        private Text ticketTitle, ticketDescription, ticketPrice, ticketBalance, ticketOwned, ticketStatus;
        private Text shelfHeading, ledgerLabel, footerNote;
        private Button checkout;
        private readonly List<GameObject> markers = new List<GameObject>();

        public List<ItemData> stockItems = new List<ItemData>();
        public List<CardData> shopCards = new List<CardData>();
        public RectTransform cardListRoot;
        public Text cardSectionTitle;

        /// <summary>左上柜台标识沿用场景中的店长头像。</summary>
        public RectTransform portraitRoot;
        public Image portraitImage;
        private static Sprite portraitSprite;
        private static Sprite librarianPortraitSprite;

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
            Configure(state, hud, false);
        }

        public void Configure(GameSessionState state, FullscreenMapHudView hud, bool library)
        {
            ResetCounterVisit();
            weekLibrary = library;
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
            ResetCounterVisit();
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

            DeskCollectionUi.Header(panelRect, "ShopHeader", PanelWidth);
            // 旧场景仍序列化这些字段，保留节点和公共引用；新布局不再堆第二排图标。
            shopIcon = CreateIcon("ShopIcon", panelRect);
            portraitRoot = PrototypeUiKit.Place(panelRect, "ShopPortrait", 22, 7, PortraitSize, PortraitSize);
            portraitImage = CreateIcon("ShopPortraitImage", portraitRoot);
            SetRect(portraitImage.rectTransform, Vector2.zero, new Vector2(PortraitSize, PortraitSize), Vector2.up);
            if (portraitSprite == null) portraitSprite = LoadIconSprite(ShopOwnerPortraitPath);
            if (librarianPortraitSprite == null) librarianPortraitSprite = LoadIconSprite(LibrarianPortraitPath);
            titleText = DeskCollectionUi.Label(panelRect, "Title", 99, 12, 300, 52, "校园小卖部", 26,
                DeskCollectionUi.Ivory, TextAnchor.MiddleLeft, true);
            ledgerLabel = DeskCollectionUi.Label(panelRect, "LedgerLabel", 724, 15, 142, 48, "零花钱", 16,
                DeskCollectionUi.Paper, TextAnchor.MiddleRight);
            moneyIcon = CreateIcon("MoneyIcon", panelRect);
            moneyText = CreateText("Money", panelRect, "", 24, FontStyle.Normal, TextAnchor.MiddleLeft);
            closeButton = CampusJournalUi.Button(panelRect, "CloseButton", 0, 0, CloseButtonWidth, CloseButtonHeight,
                "返回地图", Hide);
            // 工厂默认绑定的是闭包；改为具名处理器，便于序列化实例再次启用时幂等地补绑。
            closeButton.onClick.RemoveAllListeners();
            EnsureCloseButtonBound();
            DeskCollectionUi.Tone(closeButton);
            LayoutTopBar(panelRect);

            shelfHeading = DeskCollectionUi.Label(panelRect, "ShelfHeading", StockListLeft, 95, 226, 40, "", 20,
                DeskCollectionUi.Ink, TextAnchor.MiddleLeft, true);
            tabItemButton = CampusJournalUi.Button(panelRect, "TabItem", StockListLeft, 95, 100, 40, "道具", () => SetTab(0));
            tabCardButton = CampusJournalUi.Button(panelRect, "TabCard", 138, 95, 100, 40, "卡牌", () => SetTab(1));
            descriptionText = DeskCollectionUi.Label(panelRect, "Description", 248, 94, 516, 42, "", 16,
                DeskCollectionUi.Muted, TextAnchor.MiddleRight);

            var shelf = PrototypeUiKit.Solid(panelRect, "ShelfCabinet", 20, 146,
                StockListWidth + 16, StockListHeight + 16, DeskCollectionUi.Toast).rectTransform;
            PrototypeUiKit.AddInsetFrame(shelf, DeskCollectionUi.Rule, DeskCollectionUi.Ivory, 1, 2);
            stockListRoot = PrototypeUiKit.Place(panelRect, "StockList", StockListLeft, 154, StockListWidth, StockListHeight);
            cardListRoot = PrototypeUiKit.Place(panelRect, "CardList", StockListLeft, 154, StockListWidth, StockListHeight);
            cardSectionTitle = CreateText("CardSectionTitle", panelRect, "卡牌", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            cardSectionTitle.gameObject.SetActive(false);
            prevPageButton = CampusJournalUi.Button(panelRect, "PrevPage", StockListLeft, 550, 94, 40,
                "上一页", () => ChangePage(-1));
            nextPageButton = CampusJournalUi.Button(panelRect, "NextPage", 670, 550, 94, 40,
                "下一页", () => ChangePage(1));
            DeskCollectionUi.Tone(prevPageButton);
            DeskCollectionUi.Tone(nextPageButton);
            pageLabel = DeskCollectionUi.Label(panelRect, "PageLabel", 320, 550, 150, 40, "", 17,
                DeskCollectionUi.Muted, TextAnchor.MiddleCenter);
            footerNote = DeskCollectionUi.Label(panelRect, "ShelfNote", StockListLeft, 550, StockListWidth, 40,
                "", 16, DeskCollectionUi.Muted, TextAnchor.MiddleCenter);
            BuildTicket(panelRect);

            ApplyStyle();
            SetTab(0);
            Hide();
        }

        private void BuildTicket(RectTransform panel)
        {
            ticket = DeskCollectionUi.Slip(panel, "Receipt", 790, 98, ReceiptWidth, 492);
            ticketStatus = DeskCollectionUi.Label(ticket, "ReceiptStatus", 24, 18, 300, 32, "", 16,
                DeskCollectionUi.Rust, TextAnchor.MiddleLeft, true);
            PrototypeUiKit.Solid(ticket, "ReceiptRule", 24, 59, ReceiptWidth - 48, 2, DeskCollectionUi.Toast);
            ticketIcon = CreateIcon("ReceiptIcon", ticket);
            SetRect(ticketIcon.rectTransform, new Vector2(21, -72), new Vector2(64, 64), Vector2.up);
            ticketTitle = DeskCollectionUi.Label(ticket, "ReceiptTitle", 100, 69, 260, 38, "", 22,
                DeskCollectionUi.Ink, TextAnchor.MiddleLeft, true);
            ticketOwned = DeskCollectionUi.Label(ticket, "ReceiptOwned", 100, 108, 258, 28, "", 15, DeskCollectionUi.Muted);
            ticketDescription = DeskCollectionUi.Label(ticket, "ReceiptDescription", 24, 153, ReceiptWidth - 48,
                80, "", 17, DeskCollectionUi.Ink, TextAnchor.UpperLeft);
            ticketDescription.lineSpacing = 1.1f;
            PrototypeUiKit.Solid(ticket, "TotalRule", 24, 242, ReceiptWidth - 48, 1, DeskCollectionUi.Rule);
            DeskCollectionUi.Label(ticket, "PriceLabel", 24, 249, 125, 36, "单价", 17, DeskCollectionUi.Muted);
            ticketPrice = DeskCollectionUi.Label(ticket, "ReceiptPrice", 134, 249, 224, 36, "", 20,
                DeskCollectionUi.Ink, TextAnchor.MiddleRight, true);
            ticketBalance = DeskCollectionUi.Label(ticket, "ReceiptBalance", 24, 286, 334, 36, "", 17,
                DeskCollectionUi.Ink, TextAnchor.MiddleRight);
            feedbackText = DeskCollectionUi.Label(ticket, "Feedback", 24, 328, 334, 88, "", 16,
                DeskCollectionUi.Rust, TextAnchor.MiddleLeft);
            feedbackText.resizeTextForBestFit = true;
            feedbackText.resizeTextMinSize = 13;
            feedbackText.resizeTextMaxSize = 16;
            checkout = CampusJournalUi.Button(ticket, "Checkout", 24, 424, 334, 48, "确认购买", ConfirmPurchase);
            DeskCollectionUi.Tone(checkout, true);
        }

        public void Show()
        {
            if (counterModal != null && counterModal.IsOpen) return;
            ResolveReferences();
            ResolveSession();
            EnsureLayoutExpanded();
            EnsureDefaultStock();
            if (Application.isPlaying && counterModal == null) BuildCounterModal();
            SetVisible(true);
            if (counterModal != null)
            {
                // 售货员对话刚释放输入时本帧仍被消费；只允许该交接，不允许越过其他持有者。
                bool fromDialogue = closeCallback != null && !GameplayInputGate.IsHeldByOthers(counterModal);
                if (!counterModal.TryOpen(closeButton, null, fromDialogue))
                {
                    SetVisible(false);
                    return;
                }
                FindAnyObjectByType<LocationToastView>()?.HideImmediate();
            }
            else FitCounter();
            Refresh();
        }

        // 保留场景对面板及按钮的全部序列化引用，外层只负责遮罩、焦点、Esc 和输入所有权。
        private void BuildCounterModal()
        {
            if (panelRoot == null || !(panelRoot.transform is RectTransform sheet) ||
                !(sheet.parent is RectTransform parent)) return;
            RectTransform host = PrototypeUiKit.NewRect(parent, "ShopModalRoot");
            host.gameObject.SetActive(false);
            host.anchorMin = Vector2.zero;
            host.anchorMax = Vector2.one;
            host.offsetMin = host.offsetMax = Vector2.zero;
            Canvas overlay = host.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 200;
            host.gameObject.AddComponent<GraphicRaycaster>();
            sheet.SetParent(host, false);
            counterModal = CampusJournalModal.BuildAround(host, sheet, true);
            counterModal.Closed += Hide;
        }

        private void OnDisable()
        {
            // 地图卸载时外层 Modal 自己释放；单独停用面板时不能留下阻挡移动的透明遮罩。
            if (counterModal == null || !counterModal.IsOpen || !counterModal.gameObject.activeInHierarchy) return;
            closeCallback = null;
            counterModal.Close();
        }

        private void OnDestroy()
        {
            if (counterModal == null) return;
            counterModal.Closed -= Hide;
            if (counterModal.IsOpen && counterModal.gameObject.activeInHierarchy) counterModal.Close();
        }

        public void Hide()
        {
            if (counterModal != null && counterModal.IsOpen)
            {
                counterModal.Close();
                return;
            }
            // 只有「面板确实可见」才算一次关闭：BuildDefaultLayout / EnsureLayoutExpanded
            // 末尾也会调 Hide 做初始收起，那种调用不能触发关闭回调。
            ResetCounterVisit();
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

            // 旧场景的子节点在首次 Show 时迁移，不能在 Configure 期间按新版路径访问它们。
            if (ticket == null) return;
            EnsureDefaultStock();
            bool week = CampusWeekEconomy.IsWeek(ResolveSession());
            if (week) currentTab = 0;
            stockListRoot.gameObject.SetActive(currentTab == 0);
            cardListRoot.gameObject.SetActive(currentTab == 1);
            tabItemButton.gameObject.SetActive(!week);
            tabCardButton.gameObject.SetActive(!week);
            shelfHeading.gameObject.SetActive(week);
            shelfHeading.text = weekLibrary ? "图书馆专柜" : "今日货架";
            SetText(titleText, week && weekLibrary ? "图书馆 · 练习册" : "校园小卖部");
            ledgerLabel.text = week ? "零花钱" : "持有金币";
            SetText(moneyText, ResolveMoneyText());
            SetText(descriptionText, BuildDescriptionText());
            var resolved = GameUiStyle.ResolveTheme(theme);
            ApplyIcon(portraitImage, weekLibrary
                ? librarianPortraitSprite ?? DeskCollectionUi.SupplyIcon(CampusWeekEconomy.Workbook)
                : portraitSprite ?? resolved.inventoryIcon, Color.white);
            ApplyIcon(moneyIcon, resolved.moneyIcon, Color.white);
            RefillShelves();
            RefreshTabState();
            RefreshPageState();
            RefreshTicket();
        }

        private void ChangePage(int delta)
        {
            ResetCounterVisit();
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
                footerNote.gameObject.SetActive(!needsPaging);
                footerNote.text = CampusWeekEconomy.IsWeek(sessionState)
                    ? "选择商品查看用法和余款    ·    确认后才扣款    ·    不消耗行动"
                    : "选择商品查看详情    ·    点击确认购买或再次点击同一件商品";
                pageLabel.text = needsPaging ? (current + 1) + "/" + pageCount : string.Empty;
            }
        }

        private void SetTab(int tab)
        {
            if (CampusWeekEconomy.IsWeek(ResolveSession())) tab = 0;
            if (currentTab != tab) ResetCounterVisit();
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
            if (tabItemButton != null) DeskCollectionUi.ShelfTone(tabItemButton, currentTab == 0);
            if (tabCardButton != null) DeskCollectionUi.ShelfTone(tabCardButton, currentTab == 1);
        }

        private void RefillShelves()
        {
            ClearStockList();
            ClearCardList();
            markers.Clear();
            bool cards = currentTab == 1;
            int total = cards ? shopCards.Count : stockItems.Count;
            int last = Mathf.Max(0, (total - 1) / MaxVisibleStockItems);
            if (cards) cardPage = Mathf.Clamp(cardPage, 0, last);
            else stockPage = Mathf.Clamp(stockPage, 0, last);
            int start = (cards ? cardPage : stockPage) * MaxVisibleStockItems;
            int count = Mathf.Min(MaxVisibleStockItems, total - start);
            RectTransform parent = cards ? cardListRoot : stockListRoot;
            if (count == 0)
            {
                DeskCollectionUi.Label(parent, "Empty", 0, 0, StockListWidth, StockListHeight,
                    "今天没有商品。", 18, DeskCollectionUi.Muted, TextAnchor.MiddleCenter);
                ResetCounterVisit();
                return;
            }
            if (selectedIndex < start || selectedIndex >= start + count ||
                (cards ? selectedCard != shopCards[selectedIndex] : selectedItem != stockItems[selectedIndex]))
            {
                ResetCounterVisit();
                selectedIndex = start;
                selectedItem = cards ? null : stockItems[start];
                selectedCard = cards ? shopCards[start] : null;
            }
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                BuildMerchandise(parent, index, i, count, cards ? null : stockItems[index], cards ? shopCards[index] : null);
            }
        }

        private Sprite ProductArt(ItemData item, CardData card)
        {
            var resolved = GameUiStyle.ResolveTheme(theme);
            if (card != null) return ResolveCardSprite(card, resolved);
            if (item == null) return null;
            return CampusJournalUi.ItemIcon(item, null) ?? DeskCollectionUi.SupplyIcon(item.itemId) ?? resolved.inventoryIcon;
        }

        private string Amount(int price) => CampusWeekEconomy.IsWeek(sessionState) ? "¥" + price : price + " 金";

        private string Blocked(ItemData item, CardData card)
        {
            if (sessionState?.playerState == null) return "暂无可用余额";
            if (CampusWeekEconomy.IsWeek(sessionState))
                return CampusWeekEconomy.BlockReason(sessionState, item, weekLibrary);
            if (card == null && item == null) return "商品缺货";
            int price = card != null ? ShopPurchaseService.ResolveCardPrice(card) : ShopPurchaseService.ResolvePrice(item);
            return sessionState.playerState.money < price ? "余额不足" : null;
        }

        private void BuildMerchandise(RectTransform parent, int index, int slot, int count, ItemData item, CardData card)
        {
            bool isCard = currentTab == 1;
            bool gallery = count <= StockColumns;
            bool single = count == 1;
            float width = single ? StockListWidth : count == 2 ? (StockListWidth - StockColumnGap) * .5f : StockColumnWidth;
            float height = gallery ? StockListHeight : StockRowHeight;
            float left = slot % StockColumns * (width + StockColumnGap);
            float top = slot / StockColumns * (StockRowHeight + StockRowSpacing);
            string title = isCard ? ResolveCardName(card) : ResolveItemName(item);
            int price = isCard ? ShopPurchaseService.ResolveCardPrice(card) : ShopPurchaseService.ResolvePrice(item);
            string reason = Blocked(item, card);
            var rect = PrototypeUiKit.Place(parent, (isCard ? "ShopCard_" : "ShopItem_") + index, left, top, width, height);
            var button = CampusJournalUi.Button(rect);
            button.onClick.AddListener(() => Pick(index, item, card));
            // 缺钱或售罄也可以读说明；只有收银按钮有扣款权。
            button.interactable = item != null || card != null;
            var mark = PrototypeUiKit.Solid(rect, "Selected", 3, 3, width - 6, 5, DeskCollectionUi.Rust);
            markers.Add(mark.gameObject);
            float picture = single ? 192 : gallery ? 112 : 64;
            float x = single ? 54 : gallery ? (width - picture) / 2 : 12;
            float y = single ? 74 : gallery ? 46 : 31;
            var mount = PrototypeUiKit.Solid(rect, "MerchandiseFrame", x - 4, y - 4, picture + 8,
                picture + 8, DeskCollectionUi.Paper).rectTransform;
            CreateStockIcon(isCard ? "CardIcon" : "ItemIcon", mount, ProductArt(item, card),
                new Vector2(4, -4), new Vector2(picture, picture), Color.white);
            float textLeft = single ? 292 : gallery ? 16 : 88;
            float textWidth = width - textLeft - 14;
            TextAnchor align = gallery && !single ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            var nameLabel = DeskCollectionUi.Label(rect, "Text", textLeft, single ? 108 : gallery ? 182 : 12,
                textWidth, gallery ? 39 : 33, title, single ? 27 : gallery ? 21 : 17, DeskCollectionUi.Ink, align, true);
            nameLabel.resizeTextForBestFit = true;
            nameLabel.resizeTextMinSize = 13;
            nameLabel.resizeTextMaxSize = nameLabel.fontSize;
            string info = isCard ? BuildCardDetail(card) : BuildStockDetail(item);
            if (CampusWeekEconomy.IsWeek(sessionState) && item != null) info = item.description;
            DeskCollectionUi.Label(rect, "Detail", textLeft, single ? 160 : gallery ? 223 : 44,
                textWidth, gallery ? 70 : 79, info, gallery ? 16 : 14, DeskCollectionUi.Muted, align);
            var strip = PrototypeUiKit.Solid(rect, "ShelfLabel", 9, height - 48, width - 18, 38, DeskCollectionUi.Toast).rectTransform;
            DeskCollectionUi.Label(strip, "Price", 8, 1, 70, 36, Amount(price), 17, DeskCollectionUi.Ink,
                TextAnchor.MiddleLeft, true);
            DeskCollectionUi.Label(strip, "Status", 76, 1, width - 101, 36,
                reason ?? "查看详情", 14, reason == null ? DeskCollectionUi.Rust : CampusJournalUi.Theme.danger, TextAnchor.MiddleRight);
            DeskCollectionUi.ShelfTone(button, false);
        }

        private void Pick(int index, ItemData item, CardData card)
        {
            if (!panelRoot.activeSelf) return;
            if (checkoutArmed && selectedIndex == index && selectedItem == item && selectedCard == card)
            {
                ConfirmPurchase();
                return;
            }
            selectedIndex = index;
            selectedItem = item;
            selectedCard = card;
            string blocked = Blocked(item, card);
            purchaseComplete = false;
            checkoutArmed = blocked == null;
            int price = card != null ? ShopPurchaseService.ResolveCardPrice(card) : ShopPurchaseService.ResolvePrice(item);
            SetFeedback(blocked ?? "确认支付 " + Amount(price) + "？\n点击下方按钮或再点一次商品。", checkoutArmed);
            Sfx.Ui.Click();
            RefreshTicket();
        }

        private void RefreshTicket()
        {
            int offset = (currentTab == 0 ? stockPage : cardPage) * MaxVisibleStockItems;
            for (int i = 0; i < markers.Count; i++) markers[i].SetActive(i + offset == selectedIndex);
            bool has = selectedItem != null || selectedCard != null;
            bool card = selectedCard != null;
            string reason = Blocked(selectedItem, selectedCard);
            if (reason != null) checkoutArmed = false;
            int cash = sessionState?.playerState?.money ?? 0;
            int cost = card ? ShopPurchaseService.ResolveCardPrice(selectedCard) : ShopPurchaseService.ResolvePrice(selectedItem);
            ticketStatus.text = purchaseComplete ? "购物小票   /   已支付" : checkoutArmed ? "购物小票   /   待确认" : "商品详情";
            ApplyIcon(ticketIcon, ProductArt(selectedItem, selectedCard), Color.white);
            ticketTitle.text = !has ? "货架空了" : card ? ResolveCardName(selectedCard) : ResolveItemName(selectedItem);
            ticketOwned.text = !has ? "" : card ? GetRarityLabel(selectedCard.rarity) + "  /  费用 " + selectedCard.cost
                : selectedItem.itemId == CampusWeekEconomy.Snack ? "立即食用  /  每日一份"
                : GetItemTypeLabel(selectedItem.itemType) + "  /  背包已有 " + InventoryModel.CountOf(sessionState, selectedItem) + " 件";
            ticketDescription.text = !has ? "" : card ? selectedCard.description : selectedItem.description;
            ticketPrice.text = has ? Amount(cost) : "—";
            ticketBalance.text = !has || reason != null || purchaseComplete ? "现有余额    " + Amount(cash)
                : "结账后    " + Amount(cash) + "  →  " + Amount(cash - cost);
            checkout.interactable = has && checkoutArmed && reason == null;
            checkout.GetComponentInChildren<Text>(true).text = !has ? "暂无商品" : reason ??
                (checkoutArmed ? "确认支付  " + Amount(cost) : purchaseComplete ? "已购买" : "请先点选商品");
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
            Action pendingClose = closeCallback;
            closeCallback = null;
            BuildDefaultLayout(originalParent as RectTransform);
            closeCallback = pendingClose;
        }

        private void EnsureLayoutExpanded()
        {
            if (panelRoot == null || !(panelRoot.transform is RectTransform panel)) return;
            if (ticket == null || stockListRoot == null || cardListRoot == null || tabItemButton == null ||
                tabCardButton == null || !Mathf.Approximately(panel.sizeDelta.x, PanelWidth) ||
                !Mathf.Approximately(stockListRoot.sizeDelta.x, StockListWidth))
                RebuildLayout(panel);
            LayoutTopBar(panel);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (counterModal == null && ticket != null && isActiveAndEnabled) FitCounter();
        }

        private void FitCounter()
        {
            if (panelRoot == null || !(panelRoot.transform.parent is RectTransform viewport)) return;
            Vector2 size = viewport.rect.size;
            if (size.x < 48 || size.y < 48) return;
            float factor = Mathf.Min(1f, Mathf.Min((size.x - 36f) / PanelWidth, (size.y - 36f) / ShopPanelHeight));
            panelRoot.transform.localScale = new Vector3(factor, factor, 1f);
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
                SetRect(moneyIcon.rectTransform, new Vector2(iconLeft, -25f), new Vector2(MoneyIconSize, MoneyIconSize), Vector2.up);
            }

            if (moneyText != null)
            {
                SetRect(moneyText.rectTransform, new Vector2(moneyLeft, -17f), new Vector2(MoneyTextWidth, 44f), Vector2.up);
            }

            if (closeButton != null)
            {
                SetRect(closeButton.transform as RectTransform, new Vector2(closeLeft, -16f), new Vector2(CloseButtonWidth, CloseButtonHeight), Vector2.up);
            }
        }

        private void ConfirmPurchase()
        {
            if (!checkoutArmed || panelRoot == null || !panelRoot.activeSelf) return;
            // UI 只发一次确认。余额、限购、入包、精力和卡组仍由正式交易服务重新校验并结算。
            checkoutArmed = false;
            bool success;
            string message;
            if (selectedCard != null)
            {
                var result = purchaseService.TryPurchaseCard(selectedCard, sessionState);
                success = result.success;
                message = result.message;
            }
            else
            {
                var result = purchaseService.TryPurchase(selectedItem, sessionState, weekLibrary);
                success = result.success;
                message = result.message;
            }
            purchaseComplete = success;
            SetFeedback(message, success);
            if (success)
            {
                Sfx.World.Coin();
                if (hudView != null) hudView.Refresh();
            }
            else Sfx.Ui.Error();
            Refresh();
        }

        private void ResetCounterVisit()
        {
            selectedIndex = -1;
            selectedCard = null;
            selectedItem = null;
            checkoutArmed = false;
            purchaseComplete = false;
            SetText(feedbackText, string.Empty);
        }

        private void SetFeedback(string message, bool success)
        {
            if (feedbackText == null) return;
            feedbackText.color = success ? DeskCollectionUi.Rust : CampusJournalUi.Theme.danger;
            feedbackText.text = string.IsNullOrEmpty(message) ? "购买处理失败。" : message;
        }

        private void EnsureDefaultStock()
        {
            if (CampusWeekEconomy.IsWeek(ResolveSession()))
            {
                stockItems.Clear();
                shopCards.Clear();
                string[] ids = weekLibrary
                    ? new [] { CampusWeekEconomy.Workbook }
                    : new [] { CampusWeekEconomy.Snack, CampusWeekEconomy.Bookmark, CampusWeekEconomy.PencilCase };
                foreach (string id in ids)
                {
                    var item = CampusWeekEconomy.Load(id);
                    if (item != null) stockItems.Add(item);
                }
                campusStockLoaded = true;
                return;
            }
            if (campusStockLoaded)
            {
                stockItems.Clear();
                shopCards.Clear();
                campusStockLoaded = false;
            }
            if (stockItems.Count == 0)
            {
                stockItems.AddRange(MvpSampleDataFactory.CreateDefaultShopItems());
            }

            if (shopCards.Count == 0)
            {
                shopCards.AddRange(MvpSampleDataFactory.CreateDefaultShopCards());
            }
        }


        private string ResolveMoneyText()
        {
            GameSessionState state = ResolveSession();
            int money = state == null || state.playerState == null ? 0 : state.playerState.money;
            return CampusWeekEconomy.IsWeek(state) ? "¥" + money : money.ToString();
        }

        private string BuildDescriptionText()
        {
            if (CampusWeekEconomy.IsWeek(ResolveSession()))
                return weekLibrary ? "练习册带回家后，可在书房使用。" : "吃的当场用，文具放进背包。";
            return currentTab == 0 ? "道具放进背包后，可在背包查看用法。" : "购买的卡牌会加入主卡组。";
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
            if (panelStyle != null)
            {
                panelStyle.applyOnAwake = false;
                panelStyle.enabled = false;
            }

            Image background = panelRoot == null ? null : panelRoot.GetComponent<Image>();
            if (background != null)
            {
                CampusJournalUi.ApplyWindow(background, DeskCollectionUi.Paper);
            }
            ApplyShopText(titleText, 24, DeskCollectionUi.Ivory);
            ApplyShopText(moneyText, 24, DeskCollectionUi.Honey);
            if (closeButton != null) DeskCollectionUi.Tone(closeButton);
        }

        private static void ApplyShopText(Text label, int fontSize, Color color)
        {
            if (label != null)
            {
                label.fontStyle = FontStyle.Normal;
                CampusJournalUi.ApplyLabel(label, fontSize, color);
            }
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

        /// <summary>统一走美术目录的 Resources 加载与缓存，保证玩家构建可用。</summary>
        private static Sprite LoadIconSprite(string assetPath)
        {
            return GameArtAssetCatalog.LoadSprite(assetPath);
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
