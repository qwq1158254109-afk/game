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
        // 黄发店主时期的柜台布局；只复用陈列，不将旧档货品、币制或人物带进《盛夏》。
        private const float SummerPanelHeight = 660f, SummerStockWidth = 652f;
        private Vector2 CounterSize => new Vector2(PanelWidth, IsSummerCounter ? SummerPanelHeight : ShopPanelHeight);
        private float ShelfWidth => IsSummerCounter ? SummerStockWidth : StockListWidth;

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
        private bool weekLibrary, curatedStockLoaded;
        private FullscreenMapSceneController summerCounter;
        private ItemData icePop, orangeSoda, hawthorn;
        private readonly Button[] foodButtons = new Button[3];
        private readonly Text[] foodStatus = new Text[3];
        private readonly Image[] foodIcon = new Image[3];
        private readonly GameObject[] foodMark = new GameObject[3];
        private Image orderArt;
        private Text orderName, orderEffect, orderPrice;
        private bool IsSummerCounter => summerCounter != null;
        private Text summerBalancePreview;
        private Button summerShelfButton;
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
            ConfigureCounter(state, hud, library, null);
        }

        internal void ShowSummerCounter(FullscreenMapSceneController map)
        {
            if (!map || counterModal != null && counterModal.IsOpen) return;
            ConfigureCounter(map.sessionState, map.hudView, false, map);
            SetCloseCallback(null);
            Show();
        }

        private void ConfigureCounter(GameSessionState state, FullscreenMapHudView hud, bool library,
            FullscreenMapSceneController summer)
        {
            ResetCounterVisit();
            weekLibrary = library;
            summerCounter = summer;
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
            panelRect.sizeDelta = CounterSize;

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

            if (IsSummerCounter)
            {
                EnsureDefaultStock();
                BuildSummerCounter(panelRect);
                ApplyStyle();
                Hide();
                return;
            }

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

        // The shop is a conversation at a counter, not another destination. All commerce
        // still uses Pick / ConfirmPurchase; the art, stock presentation and copy live here.
        private static readonly Color32 Ledger = new Color32(254, 237, 205, 255);
        private static readonly Color32 Letter = new Color32(62, 39, 31, 255);
        private static readonly Color32 Rule = new Color32(185, 150, 109, 255);
        private static readonly Color32 Gold = new Color32(246, 184, 72, 255);
        private static readonly Color32 Vermilion = new Color32(148, 58, 43, 255);
        private Text boothVoice;
        private static Sprite boothPlate;
        private const string BoothShelfPath = "StudentGrowth/Art/ShopCounterShelf";
        private const string BoothTreePath = "StudentGrowth/Art/ShopCounterTree";

        private static Image Swatch(RectTransform p,string name,float x,float y,float w,float h, Color c)
            => PrototypeUiKit.Solid(p,name,x,y,w,h,c);
        private static Text Write(RectTransform p,string name,float x,float y,float w,float h,string words,
            int point,Color color,TextAnchor alignment=TextAnchor.MiddleLeft,bool bold=false)
        {
            var t=DeskCollectionUi.Label(p,name,x,y,w,h,words,point,color,alignment,bold);
            t.fontSize=point; t.raycastTarget=false;
            return t;
        }
        // Stepped pixel corners, no drop shadow on text or faux controls.
        private static RectTransform Slip(RectTransform p,string name,float x,float y,float w,float h, Color fill)
        {
            var root=PrototypeUiKit.Place(p,name,x,y,w,h);
            void Shape(string n,float inset,float dy,Color color)
            {
                float a=w-2*inset,b=h-2*inset;
                Swatch(root,n+"C",inset+4,inset+dy,a-8,b,color);
                Swatch(root,n+"H",inset,inset+dy+5,a,b-10,color);
                Swatch(root,n+"M",inset+2,inset+dy+2,a-4,b-4,color);
            }
            Shape("Shadow",0,3,new Color32(70,42,31,125));
            Shape("Keyline",0,0,Letter); Shape("Rim",2,0,Gold);
            Shape("InnerInk",4,0,new Color32(128,83,48,255)); Shape("Face",5,0,fill);
            return root;
        }
        private static void Ruled(RectTransform p,float x,float y,float w,float h,int interval=28)
        {
            for(int i=0;i*interval<h;i++) Swatch(p,"Rule"+i,x,y+i*interval,w,1,new Color32(133,154,153,60));
        }
        private static void Tape(RectTransform p,string name,float x,float y,float angle)
        {
            var t=Swatch(p,name,x,y,48,17,new Color32(216,179,118,197)).rectTransform;
            t.localRotation=Quaternion.Euler(0,0,angle);
            Swatch(t,"Fold",1,2,45,2,new Color32(248,225,177,160));
        }
        private static void InkButton(Button b,bool payment)
        {
            var im=b.targetGraphic as Image; if(im!=null) im.color=Color.white;
            var c=b.colors;
            c.normalColor=payment?Gold:Ledger;
            c.highlightedColor=new Color32(255,219,133,255);
            c.selectedColor=new Color32(252,210,122,255);
            c.pressedColor=new Color32(220,159,76,255);
            c.disabledColor=new Color32(212,198,168,255); c.colorMultiplier=1f;
            b.colors=c;
        }
        private static RawImage SwatchArt(RectTransform p,string name,string path,float x,float y,float w,float h,Rect uv)
        {
            var sprite=Resources.Load<Sprite>(path);
            if(sprite==null) return null;
            var r=PrototypeUiKit.Place(p,name,x,y,w,h);
            var image=r.gameObject.AddComponent<RawImage>();
            image.raycastTarget=false; image.texture=sprite.texture; image.uvRect=uv;
            return image;
        }
        private void BuildSummerCounter(RectTransform p)
        {
            var booth=PrototypeUiKit.Place(p,"Counter",0,0,502,660);
            var plaster=Swatch(booth,"PaintedBooth",0,0,502,660,Color.white);
            plaster.sprite=SummerPlate(); plaster.type=Image.Type.Simple;
            // These are original map-pack cutouts. A RectMask clips the treetop to the
            // outside of the window; the shelf's existing advertising header is excluded via UVs.
            var window=PrototypeUiKit.Place(booth,"WindowOpening",4,91,142,248);
            window.gameObject.AddComponent<RectMask2D>();
            SwatchArt(window,"TreeOutside",BoothTreePath,-64,-10,233,217,new Rect(0,0,1,1));
            Swatch(window,"WindowRail",46,0,5,248,new Color32(63,94,86,255));
            Swatch(window,"WindowRailLight",51,0,2,248,new Color32(158,169,127,255));
            Swatch(window,"WindowCrossbar",0,114,142,5,new Color32(76,105,95,255));
            SwatchArt(booth,"StockedBackWall",BoothShelfPath,184,101,318,237,new Rect(0,0,1,.80f));
            var sign=Slip(booth,"EnamelSign",144,20,338,66,Vermilion);
            titleText=Write(sign,"Title",7,4,324,55,"老街小卖部",32,new Color32(255,234,188,255),TextAnchor.MiddleCenter,true);
            portraitRoot=PrototypeUiKit.Place(booth,"ShopPortrait",49,127,382,369);
            portraitImage=CreateIcon("ShopPortraitImage",portraitRoot);
            // The current approved elder, cropped by the *physical* foreground counter only.
            SetRect(portraitImage.rectTransform,new Vector2(0,0),new Vector2(382,369),Vector2.up);
            portraitSprite=LoadIconSprite(ShopOwnerPortraitPath);
            ApplyIcon(portraitImage,portraitSprite,Color.white);
            var edge=Swatch(booth,"CounterLedge",0,409,502,130,Color.white);
            edge.sprite=CounterFront(); edge.type=Image.Type.Simple;
            var voice=Slip(booth,"DialoguePaper",10,535,480,108,Ledger);
            Ruled(voice,12,32,456,63,25);
            var tag=Slip(booth,"NameTag",36,513,101,38,Vermilion);
            Write(tag,"Speaker",4,1,93,35,"大爷",21,Ledger,TextAnchor.MiddleCenter,true);
            boothVoice=Write(voice,"ClerkLine",24,22,438,63,"冰棍在这儿，拿出来可得趁凉吃。",23,Letter);
            var paper=Slip(p,"CounterLedger",494,7,700,645,Ledger);
            Ruled(paper,9,90,681,543,28);
            Tape(paper,"TopTape",40,8,30); Tape(paper,"BottomTape",647,633,30);
            var tab=Slip(paper,"CurrentSection",22,27,148,51,Gold);
            Write(tab,"Section",4,1,140,47,"全部",23,Letter,TextAnchor.MiddleCenter,true);
            Write(paper,"ActualStock",181,26,160,50,"冷饮和零嘴  /  3 种",17,new Color32(107,85,65,255));
            Swatch(paper,"HeaderRule",22,94,656,2,Rule);
            var wallet=Slip(paper,"Wallet",400,27,147,51,Ledger);
            Write(wallet,"MoneyCaption",9,2,59,43,"零钱",17,Letter,TextAnchor.MiddleLeft);
            moneyIcon=CreateIcon("MoneyIcon",p);
            moneyText=CreateText("Money",p,"",24,FontStyle.Bold,TextAnchor.MiddleRight);
            string back=summerCounter.mapId=="location_shop"?"回到店里":"回到老街";
            closeButton=CreateShelfButton("CloseButton",p,back,Vector2.zero,new Vector2(112,47),Vector2.up);
            EnsureCloseButtonBound(); InkButton(closeButton,false); LayoutTopBar(p);
            shopIcon=CreateIcon("ShopIcon",p); shopIcon.gameObject.SetActive(false);
            descriptionText=Write(paper,"Description",29,103,300,38,"今日柜台",25,Letter,TextAnchor.MiddleLeft,true);
            stockListRoot=PrototypeUiKit.Place(p,"StockList",521,158,SummerStockWidth,219);
            cardListRoot=PrototypeUiKit.Place(p,"CardList",521,158,SummerStockWidth,219);
            cardListRoot.gameObject.SetActive(false);
            tabItemButton=CreateShelfButton("TabItem",p,"",Vector2.zero,Vector2.one,Vector2.up);
            tabCardButton=CreateShelfButton("TabCard",p,"",Vector2.zero,Vector2.one,Vector2.up);
            tabItemButton.gameObject.SetActive(false);tabCardButton.gameObject.SetActive(false);
            Swatch(paper,"CheckoutRule",22,390,656,2,Rule);
            Write(paper,"OrderSection",26,401,300,29,"柜台结账",18,Vermilion);
            orderArt=CreateStockIcon("OrderItemArt",paper,ProductArt(icePop,null),new Vector2(24,-442),new Vector2(80,80),Color.white);
            Swatch(paper,"OrderSpine",115,444,2,79,Rule);
            orderName=Write(paper,"OrderTitle",133,442,240,43,ResolveItemName(icePop),26,Letter,TextAnchor.MiddleLeft,true);
            orderEffect=Write(paper,"OrderEffect",134,490,260,33,"最多恢复 8 点精力",18,Letter);
            orderPrice=Write(paper,"Unit",418,442,225,38,"单价   "+Amount(icePop.price),23,Vermilion,TextAnchor.MiddleRight,true);
            feedbackText=Write(p,"Feedback",520,548,372,72,"",18,Letter);
            summerBalancePreview=Write(p,"BalancePreview",901,513,256,32,"",17,Letter,TextAnchor.MiddleRight);
            checkout=CreateShelfButton("Checkout",p,"确认支付",new Vector2(916,-556),new Vector2(246,62),Vector2.up);
            InkButton(checkout,true);
            ApplyShopText(checkout.GetComponentInChildren<Text>(true),24,Letter,true);
            checkout.onClick.AddListener(ConfirmPurchase);
            BuildSummerShelf();
        }
        // One small, non-interactive ink/pixel layer is cheaper than putting every jar,
        // sweet and glass glint in the canvas as an individually selectable object.
        private static Sprite counterGlassPlate;
        private static Sprite CounterFront()
        {
            if(counterGlassPlate!=null) return counterGlassPlate;
            const int w=251,h=65; var px=new Color32[w*h];
            void R(int x,int y,int width,int height,Color32 c)
            {
                for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+height);j++)
                    for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+width);i++)px[(h-1-j)*w+i]=c;
            }
            Color32 dark=new Color32(78,61,54,255), pale=new Color32(241,223,177,255),
                blue=new Color32(138,161,151,255), blueLight=new Color32(189,203,179,255),
                warm=new Color32(166,113,73,255), steel=new Color32(155,152,131,255);
            R(0,27,w,4,dark); R(0,31,w,3,pale);R(0,34,w,21,blue);R(0,35,w,3,blueLight);
            R(0,55,w,4,dark);R(0,59,w,6,warm);R(0,60,w,1,pale);
            Color32[] wraps={new Color32(195,113,90,255),new Color32(215,170,88,255),new Color32(125,147,134,255)};
            for(int i=0;i<12;i++) {
                int x=4+i*21,y=43+(i%3);
                R(x,y,17,8,dark);R(x+1,y+1,15,6,wraps[i%3]);R(x+4,y+3,7,2,pale);
            }
            for(int i=0;i<4;i++){ R(4+i*69,34,2,21,blueLight); R(6+i*69,34,1,21,steel); }
            for(int i=0;i<9;i++) {R(130+i*2,34+i,5,1,blueLight); R(144+i*2,34+i,2,1,blueLight);}
            // Glass jar with resolved rim, side wall, contents, neck and tin lid.
            void Jar(int x,int y,int k)
            {
                int a=22+k*3,b=24+k*4;
                R(x+3,y+3,a-6,b,dark);R(x+1,y+6,a-2,b-5,dark);
                R(x+2,y+6,a-4,b-6,blue);R(x+3,y+6,a-6,b-9,new Color32(194,187,149,255));
                for(int row=0;row<3;row++)
                    for(int col=0;col<3;col++){
                        int xx=x+4+5*col+(row%2),yy=y+b-7-4*row;
                        var c=wraps[(row+col+k)%wraps.Length]; R(xx,yy,4,3,c);R(xx,yy,2,1,pale);
                    }
                R(x+2,y+8,1,b-12,pale);R(x+4,y+7,1,8,blueLight);R(x+a-4,y+7,1,b-12,blueLight);
                R(x+4,y+b-2,a-8,1,pale);
                R(x+3,y+3,a-6,3,steel);R(x+2,y+2,a-4,2,dark);R(x+3,y+2,a-6,1,pale);
                R(x+6,y,a-12,2,steel);R(x+a/2-1,y-2,3,2,dark);
            }
            Jar(5,3,1); Jar(30,6,0);
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave,name="Old Street display glass"};
            t.SetPixels32(px);t.Apply(false,true);
            counterGlassPlate=Sprite.Create(t,new Rect(0,0,w,h),Vector2.one*.5f,32f,0,SpriteMeshType.FullRect);
            counterGlassPlate.hideFlags=HideFlags.HideAndDontSave;
            return counterGlassPlate;
        }


        private static Sprite SummerPlate()
        {
            if(boothPlate!=null)return boothPlate;
            const int w=251,h=330;
            var px=new Color32[w*h];
            void Rect(int x,int y,int width,int height,Color32 c)
            {
                for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+height);j++)
                    for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+width);i++)px[(h-1-j)*w+i]=c;
            }
            var mortar=new Color32(189,150,112,255);
            Rect(0,0,w,h,mortar);
            for(int y=0;y<241;y+=11) for(int x=-23+(y/11%2)*23;x<w;x+=45)
            {
                int k=(Mathf.Abs(x)*7+y*13)%15;
                Rect(x+1,y+1,43,9,new Color32((byte)(213+k),(byte)(173+k),(byte)(127+k),255));
                Rect(x+1,y+1,41,1,new Color32(240,206,157,255));
            }
            Rect(0,39,81,139,new Color32(64,80,64,255));
            Rect(0,42,77,130,new Color32(114,142,122,255));
            Rect(0,45,73,125,new Color32(144,202,220,255));
            Rect(0,136,73,33,new Color32(205,196,154,255));
            Rect(0,141,72,7,new Color32(244,225,166,255));
            for(int i=0;i<7;i++) Rect(2+i*11,150,2,16,new Color32(112,121,98,255));
            Rect(0,167,76,4,new Color32(218,199,145,255));
            Rect(0,172,81,3,new Color32(87,99,71,255));
            Rect(0,205,w,125,new Color32(119,77,52,255));
            for(int y=205;y<h;y+=13)
            {
                Rect(0,y,w,1,new Color32(80,55,42,255));
                Rect(0,y+1,w,1,new Color32(171,117,75,255));
                for(int j=0;j<8;j++) Rect((y*3+j*39)%w,y+5+(j%4),4+(j*3)%16,1,new Color32(125,84,58,255));
            }
            var tx=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave,name="Old Street booth finish"};
            tx.SetPixels32(px);tx.Apply(false,true);
            boothPlate=Sprite.Create(tx,new Rect(0,0,w,h),Vector2.one*.5f,32f,0,SpriteMeshType.FullRect);
            boothPlate.hideFlags=HideFlags.HideAndDontSave;
            return boothPlate;
        }

        private static Button CreateShelfButton(string name, RectTransform parent, string label, Vector2 anchoredPosition,
            Vector2 sizeDelta, Vector2 anchor)
        {
            var rect = PrototypeUiKit.NewRect(parent, name);
            SetRect(rect, anchoredPosition, sizeDelta, anchor);
            Button button = CampusJournalUi.Button(rect);
            CampusJournalUi.Label(rect, "Text", 0f, 0f, sizeDelta.x, sizeDelta.y, label,
                16, CampusJournalUi.Ink, TextAnchor.MiddleCenter);
            return button;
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
            // 选择和付款期间不重建商品，键盘焦点始终指向有效节点。
            if (IsSummerCounter) Refresh();
            if (counterModal != null)
            {
                // 售货员对话刚释放输入时本帧仍被消费；只允许该交接，不允许越过其他持有者。
                bool fromDialogue = closeCallback != null && !GameplayInputGate.IsHeldByOthers(counterModal);
                Button focus = IsSummerCounter && summerShelfButton != null ? summerShelfButton : closeButton;
                if (!counterModal.TryOpen(focus, null, fromDialogue))
                {
                    SetVisible(false);
                    return;
                }
                if (IsSummerCounter) summerCounter.promptView?.Hide();
                FindAnyObjectByType<LocationToastView>()?.HideImmediate();
            }
            else FitCounter();
            if (!IsSummerCounter) Refresh();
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
            if (icePop != null) Destroy(icePop);
            if (orangeSoda != null) Destroy(orangeSoda);
            if (hawthorn != null) Destroy(hawthorn);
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
            if (IsSummerCounter)
            {
                if (summerShelfButton == null) return;
                EnsureDefaultStock();
                SetText(moneyText, ResolveMoneyText());
                SetText(descriptionText, BuildDescriptionText());
                var summerTheme = GameUiStyle.ResolveTheme(theme);
                ApplyIcon(shopIcon, summerTheme.inventoryIcon, CampusJournalUi.Frame);
                ApplyIcon(moneyIcon, summerTheme.moneyIcon, CampusJournalUi.Theme.gold);
                RefreshSummerCheckout();
                return;
            }
            if (ticket == null || !(panelRoot.transform is RectTransform rect) ||
                !Mathf.Approximately(rect.sizeDelta.x, CounterSize.x)) return;
            EnsureDefaultStock();
            bool week = CampusWeekEconomy.IsWeek(ResolveSession());
            bool curated = week;
            if (curated) currentTab = 0;
            stockListRoot.gameObject.SetActive(currentTab == 0);
            cardListRoot.gameObject.SetActive(currentTab == 1);
            tabItemButton.gameObject.SetActive(!curated);
            tabCardButton.gameObject.SetActive(!curated);
            shelfHeading.gameObject.SetActive(curated);
            shelfHeading.text = weekLibrary ? "图书馆专柜" : "今日货架";
            SetText(titleText, week && weekLibrary ? "图书馆 · 练习册" : "校园小卖部");
            ledgerLabel.text = curated ? "零花钱" : "持有金币";
            if (closeButton != null) SetText(closeButton.GetComponentInChildren<Text>(true), "返回地图");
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
                footerNote.text = CampusWeekEconomy.IsWeek(sessionState) ? "选择商品查看用法和余款    ·    确认后才扣款    ·    不消耗行动"
                    : "选择商品查看详情    ·    点击确认购买或再次点击同一件商品";
                pageLabel.text = needsPaging ? (current + 1) + "/" + pageCount : string.Empty;
            }
        }

        private void SetTab(int tab)
        {
            if (IsSummerCounter || CampusWeekEconomy.IsWeek(ResolveSession())) tab = 0;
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

        private void BuildSummerShelf()
        {
            for (int i = 0; i < stockItems.Count && i < foodButtons.Length; i++)
            {
                int index = i;
                var item = stockItems[i];
                var b = CreateShelfButton("ShopItem_" + i, stockListRoot, item.displayName,
                    new Vector2(219 * i, 0), new Vector2(208, 218), Vector2.up);
                foodButtons[i] = b;
                if (i == 0) summerShelfButton = b;
                b.onClick.AddListener(() => Pick(index, item, null));
                var r = (RectTransform)b.transform;
                InkButton(b, false);
                var well = Swatch(r, "MerchandiseFrame", 8, 8, 192, 108, new Color32(238,218,173,255)).rectTransform;
                Ruled(well, 3, 24, 186, 79, 25);
                foodIcon[i] = CreateStockIcon("ItemIcon",well,ProductArt(item,null),new Vector2(65,-18),new Vector2(64,64),Color.white);
                var label = b.GetComponentInChildren<Text>(true);
                SetRect(label.rectTransform, new Vector2(6,-116), new Vector2(196,43), Vector2.up);
                label.alignment = TextAnchor.MiddleCenter;
                ApplyShopText(label, 23, Letter, true);
                var strip = Swatch(r, "ShelfLabel", 8, 165, 192, 42, Ledger);
                Write(strip.rectTransform, "Price", 6, 0, 62, 40, Amount(item.price), 22, Vermilion, TextAnchor.MiddleLeft,true);
                foodStatus[i] = Write(strip.rectTransform, "Status", 61, 0, 123, 40, "", 16, Letter, TextAnchor.MiddleRight);
                var mark = PrototypeUiKit.Place(r, "SelectedBrass", 0, 0, 208, 218);
                Swatch(mark, "Top", 4, 2, 200, 3, Gold); Swatch(mark, "Right", 203, 5, 3, 208, Gold);
                Swatch(mark, "Bottom", 4, 213, 200, 3, Gold); Swatch(mark, "Left", 2, 5, 3, 208, Gold);
                foodMark[i] = mark.gameObject; foodMark[i].SetActive(false);
            }
        }

        private Sprite ProductArt(ItemData item, CardData card)
        {
            var resolved = GameUiStyle.ResolveTheme(theme);
            if (card != null) return ResolveCardSprite(card, resolved);
            if (item == null) return null;
            return CampusJournalUi.ItemIcon(item, null) ?? DeskCollectionUi.SupplyIcon(item.itemId) ?? resolved.inventoryIcon;
        }

        private string Amount(int price) => IsSummerCounter || CampusWeekEconomy.IsWeek(sessionState)
            ? "¥" + price : price + " 金";

        private string Blocked(ItemData item, CardData card)
        {
            if (IsSummerCounter) return item != null ? SummerStory.CounterBlockReason(sessionState, item.itemId) : "商品缺货";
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
                reason ?? "查看详情", 14,
                reason == null ? DeskCollectionUi.Rust : CampusJournalUi.Theme.danger, TextAnchor.MiddleRight);
            DeskCollectionUi.ShelfTone(button, false);
        }

        private void Pick(int index, ItemData item, CardData card)
        {
            if (!panelRoot.activeSelf || (IsSummerCounter && purchaseComplete && selectedItem == item)) return;
            if (!IsSummerCounter && checkoutArmed && selectedIndex == index && selectedItem == item && selectedCard == card)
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
            if (!IsSummerCounter)
                SetFeedback(blocked ?? "确认支付 " + Amount(price) + "？\n点击下方按钮或再点一次商品。", checkoutArmed);
            Sfx.Ui.Click();
            RefreshTicket();
        }

        private void RefreshTicket()
        {
            if (IsSummerCounter)
            {
                RefreshSummerCheckout();
                return;
            }
            int offset = (currentTab == 0 ? stockPage : cardPage) * MaxVisibleStockItems;
            bool has = selectedItem != null || selectedCard != null;
            bool card = selectedCard != null;
            string reason = Blocked(selectedItem, selectedCard);
            if (reason != null) checkoutArmed = false;
            for (int i = 0; i < markers.Count; i++) markers[i].SetActive(i + offset == selectedIndex);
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

        private void RefreshSummerCheckout()
        {
            if (!summerShelfButton) return;
            var display = selectedItem;
            bool selected = display && stockItems.Contains(display);
            string reason = selected ? Blocked(display, null) : null;
            if (reason != null) checkoutArmed = false;
            bool payable = selected && checkoutArmed && reason == null;
            int price = selected ? display.price : 0, cash = sessionState?.playerState?.money ?? 0;
            for (int i = 0; i < stockItems.Count && i < foodButtons.Length; i++)
            {
                var b = foodButtons[i]; if (!b) continue;
                string unavailable = Blocked(stockItems[i], null);
                bool active = selected && stockItems[i] == display;
                foodStatus[i].text = active && purchaseComplete ? "已支付" : unavailable ?? (active && payable ? "已选中" : "可购买");
                foodIcon[i].color = unavailable == "今天卖完了" ? new Color(1,1,1,.44f) : Color.white;
                foodMark[i].SetActive(active && payable);
                b.navigation = new Navigation { mode=Navigation.Mode.Explicit,
                    selectOnLeft=i>0?foodButtons[i-1]:closeButton, selectOnRight=i+1<stockItems.Count?foodButtons[i+1]:closeButton,
                    selectOnUp=closeButton, selectOnDown=payable?checkout:closeButton };
            }
            orderArt.gameObject.SetActive(selected);
            if (selected) ApplyIcon(orderArt, ProductArt(display,null), Color.white);
            orderName.text = selected ? display.displayName : "先选商品";
            orderEffect.text = selected ? display.description : "选货不扣钱，确认才付款。";
            orderPrice.text = selected ? "单价   " + Amount(price) : "单价   —";
            if (boothVoice) boothVoice.text = purchaseComplete ? "收好啦。还有什么想看看？" :
                !selected ? "冰棍在冰柜里，边上还有汽水和山楂片。看看要哪个？" :
                reason == "今天卖完了" ? "今儿这一样卖完啦，看看别的吧。" :
                reason == "余额不足" ? "没事，先逛逛，下回再来。" :
                display == orangeSoda ? "玻璃瓶喝完放这儿，我来收。" :
                display == hawthorn ? "山楂片酸酸甜甜的，慢慢吃。" : "一根？行，我给你拿。";
            if (!purchaseComplete)
            {
                feedbackText.color = reason != null ? CampusJournalUi.Theme.danger : DeskCollectionUi.Ink;
                feedbackText.text = reason ?? (payable ? "选了" + display.displayName + " × 1，确认后才扣款。" :
                    "每样每天一份，点货品看价格和用途。");
            }
            summerBalancePreview.text = payable ? "付款后剩 " + Amount(cash - price) : "";
            checkout.interactable = payable;
            var text = checkout.GetComponentInChildren<Text>(true);
            text.color = Letter;
            text.text = purchaseComplete ? "已付款" : payable ? "确认支付  " + Amount(price) : reason ?? "确认支付";
            Button focus = selected && selectedIndex >= 0 && selectedIndex < foodButtons.Length ? foodButtons[selectedIndex] : summerShelfButton;
            checkout.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnUp=focus, selectOnLeft=focus };
            closeButton.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnLeft=focus, selectOnDown=focus };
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

            ticket = null;
            checkout = null;
            summerShelfButton = null;
            summerBalancePreview = null;
            markers.Clear();

            panelRect.sizeDelta = CounterSize;
            Action pendingClose = closeCallback;
            closeCallback = null;
            BuildDefaultLayout(originalParent as RectTransform);
            closeCallback = pendingClose;
        }

        private void EnsureLayoutExpanded()
        {
            if (panelRoot == null || !(panelRoot.transform is RectTransform panel)) return;
            bool missingLayout = IsSummerCounter ? summerShelfButton == null : ticket == null;
            if (missingLayout || stockListRoot == null || cardListRoot == null || tabItemButton == null ||
                tabCardButton == null || !Mathf.Approximately(panel.sizeDelta.x, CounterSize.x) ||
                !Mathf.Approximately(panel.sizeDelta.y, CounterSize.y) ||
                !Mathf.Approximately(stockListRoot.sizeDelta.x, ShelfWidth))
                RebuildLayout(panel);
            LayoutTopBar(panel);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (counterModal == null && (ticket != null || summerShelfButton != null) && isActiveAndEnabled) FitCounter();
        }

        private void FitCounter()
        {
            if (panelRoot == null || !(panelRoot.transform.parent is RectTransform viewport)) return;
            Vector2 size = viewport.rect.size;
            if (size.x < 48 || size.y < 48) return;
            Vector2 sheet = CounterSize;
            float factor = Mathf.Min(1f, Mathf.Min((size.x - 36f) / sheet.x, (size.y - 36f) / sheet.y));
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

            if (IsSummerCounter)
            {
                if (moneyIcon!=null) moneyIcon.gameObject.SetActive(false);
                if (moneyText!=null) SetRect(moneyText.rectTransform,new Vector2(952,-39),new Vector2(79,39),Vector2.up);
                if (closeButton!=null) SetRect((RectTransform)closeButton.transform,new Vector2(1054,-36),new Vector2(112,47),Vector2.up);
                return;
            }
            float closeLeft = CounterSize.x - TopBarRightMargin - CloseButtonWidth;
            float moneyRight = closeLeft - MoneyCloseGap;
            float moneyLeft = moneyRight - MoneyTextWidth;
            float iconLeft = moneyLeft - MoneyIconGap - MoneyIconSize;

            if (moneyIcon != null)
            {
                SetRect(moneyIcon.rectTransform, new Vector2(iconLeft, IsSummerCounter ? -28f : -25f),
                    new Vector2(MoneyIconSize, MoneyIconSize), Vector2.up);
            }

            if (moneyText != null)
            {
                SetRect(moneyText.rectTransform, new Vector2(moneyLeft, IsSummerCounter ? -24f : -17f),
                    new Vector2(MoneyTextWidth, IsSummerCounter ? 36f : 44f), Vector2.up);
            }

            if (closeButton != null)
            {
                SetRect(closeButton.transform as RectTransform, new Vector2(closeLeft, IsSummerCounter ? -20f : -16f),
                    new Vector2(CloseButtonWidth, CloseButtonHeight), Vector2.up);
            }
        }

        private void ConfirmPurchase()
        {
            if (!checkoutArmed || panelRoot == null || !panelRoot.activeSelf) return;
            // UI 只发一次确认。余额、限购、入包、精力和卡组仍由正式交易服务重新校验并结算。
            checkoutArmed = false;
            bool success;
            string message;
            if (IsSummerCounter)
            {
                if (counterModal == null || !counterModal.IsOpen || summerCounter.sessionState != sessionState || selectedItem == null || !stockItems.Contains(selectedItem)) return;
                success = SummerStory.TryBuyCounterFood(sessionState, selectedItem.itemId, out message);
            }
            else if (selectedCard != null)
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
            // 底栏只讲实际购买结果，不把柜台对白或整段说明再贴一遍。
            string feedback = message;
            if (IsSummerCounter && success && !string.IsNullOrEmpty(message))
            {
                int separator = message.LastIndexOf('\n');
                if (separator >= 0 && separator + 1 < message.Length)
                    feedback = message.Substring(separator + 1).Trim();
            }
            SetFeedback(feedback, success);
            if (success)
            {
                Sfx.World.Coin();
                if (IsSummerCounter) summerCounter.RefreshHud(); // includes the visible ice in the freezer
                else if (hudView != null) hudView.Refresh();
            }
            else Sfx.Ui.Error();
            if (IsSummerCounter)
            {
                SetText(moneyText, ResolveMoneyText());
                RefreshSummerCheckout();
                if (success) closeButton.Select();
            }
            else Refresh();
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

        private static ItemData NewCounterFood(string id, string title, int price, string detail)
        {
            var item = ScriptableObject.CreateInstance<ItemData>(); item.hideFlags = HideFlags.HideAndDontSave;
            item.itemId = id; item.displayName = title; item.price = price; item.description = detail; item.itemType = ItemType.Consumable; return item;
        }

        private void EnsureDefaultStock()
        {
            if (IsSummerCounter)
            {
                if (icePop == null)
                {
                    icePop = ScriptableObject.CreateInstance<ItemData>();
                    icePop.hideFlags = HideFlags.HideAndDontSave;
                    icePop.itemId = SummerStory.IcePopId;
                    icePop.displayName = "冰棍";
                    icePop.description = "当场吃 · 最多恢复 8 点精力";
                    icePop.itemType = ItemType.Consumable;
                    icePop.price = SummerStory.IcePopPrice;
                }
                stockItems.Clear();
                if (!orangeSoda) orangeSoda = NewCounterFood(SummerStory.SodaId, "橘子汽水", 2, "还瓶 · 精力最多 +12");
                if (!hawthorn) hawthorn = NewCounterFood(SummerStory.HawId, "山楂片", 1, "当场吃 · 心情最多 +3");
                stockItems.Add(icePop);
                stockItems.Add(orangeSoda);
                stockItems.Add(hawthorn);
                shopCards.Clear();
                curatedStockLoaded = true;
                return;
            }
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
                curatedStockLoaded = true;
                return;
            }
            if (curatedStockLoaded)
            {
                stockItems.Clear();
                shopCards.Clear();
                curatedStockLoaded = false;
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
            return IsSummerCounter || CampusWeekEconomy.IsWeek(state) ? "¥" + money : money.ToString();
        }

        private string BuildDescriptionText()
        {
            if (IsSummerCounter) return "今日柜台";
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
            if (IsSummerCounter)
            {
                if (background == null || summerShelfButton == null) return;
                background.sprite=GameUiStyle.GetSolidSprite();
                background.type=Image.Type.Simple;
                background.color=new Color32(92,64,48,255);
                background.raycastTarget=true;
                ApplyShopText(moneyText,23,Letter,true);
                InkButton(closeButton,false);
                ApplyShopText(closeButton.GetComponentInChildren<Text>(true),19,Letter,false);
                return;
            }
            if (background != null)
            {
                CampusJournalUi.ApplyWindow(background, DeskCollectionUi.Paper);
            }
            ApplyShopText(titleText, 24, DeskCollectionUi.Ivory);
            ApplyShopText(moneyText, 24, DeskCollectionUi.Honey);
            if (closeButton != null) DeskCollectionUi.Tone(closeButton);
        }

        private static void ApplyShopText(Text label, int fontSize, Color color, bool bold)
        {
            if (label != null)
            {
                label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                CampusJournalUi.ApplyLabel(label, fontSize, color);
            }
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
