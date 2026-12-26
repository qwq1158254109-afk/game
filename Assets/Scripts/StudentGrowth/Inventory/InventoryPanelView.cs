using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 校园手账的道具与卡牌背包。使用、丢弃与库存计数由 InventoryModel 处理。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryPanelView : MonoBehaviour
    {
        // ── 尺寸（画布参考 1280×720）─────────────────────────────
        private const float PanelWidth = 1220f;
        private const float PanelHeight = 680f;
        private const float Padding = 28f;

        private const int ItemColumns = 5;
        private const int ItemRows = 3;
        private const int ItemPageSize = ItemColumns * ItemRows;
        private const float SlotSize = 114f;
        private const float SlotGap = 9f;

        private const float SlotIconSize = 82f;

        private const int CardColumns = 4;
        private const int CardRows = 2;
        private const int CardPageSize = CardColumns * CardRows;
        private const float CardWidth = 112f;
        private const float CardArtHeight = 140f;
        private const float CardCaptionHeight = 26f;
        private const float CardGapX = 12f;
        private const float CardGapY = 10f;

        private const float BodyTop = 203f;
        private const float GridWidth = ItemColumns * SlotSize + (ItemColumns - 1) * SlotGap;
        private const float DetailLeft = 666f;
        private const float DetailWidth = PanelWidth - DetailLeft - Padding;
        private const float FooterTop = 593f;
        private const float DropConfirmSeconds = 2.5f;

        private const string TabItemLabel = "道具";
        private const string TabCardLabel = "卡牌";
        private const string FooterHintItem = "选中物品查看用法    ·    6 / B 开关    ·    Esc 返回";
        private const string FooterHintCard = "选中卡牌查看效果    ·    6 / B 开关    ·    Esc 返回";

        private static InventoryPanelView instance;

        /// <summary>
        /// 图片缓存：运行时道具由工厂用代码建，只填 imagePath、icon 恒为 null，必须从 PNG 现读。
        /// 缓存命中要验活（域重载后 Sprite 已销毁，字典里是「伪 null」）。
        /// </summary>
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        private GameSessionState session;
        private UIThemeConfig theme;

        private GameObject root;
        private CampusJournalModal modal;
        private FullscreenMapSceneController sourceMap;
        private bool summerBag;
        private RectTransform lining;
        private CanvasGroup bagFade;
        private Coroutine reveal;
        private RectTransform gridRoot;
        private readonly List<Button> cells = new List<Button>();
        private readonly List<Image> cellIcons = new List<Image>();
        private readonly List<Text> cellCaptions = new List<Text>();
        private readonly List<Text> itemNames = new List<Text>();
        private readonly List<InventoryEntry> visibleItems = new List<InventoryEntry>();
        private readonly List<SummerPossessions.Entry> keepsakes = new List<SummerPossessions.Entry>();
        private string selectedKeepsake;
        private int ItemViewCount => visibleItems.Count+keepsakes.Count;
        private readonly Button[] filters = new Button[3];
        private RectTransform filterRow;
        private Text collectionCount;
        private Text sectionName;
        private Text inventoryTitle;
        private Text quantity;
        private Text detailGuide;
        private Text closeCaption;
        private Button tabItemButton;
        private Button tabCardButton;
        private Button statusButton;
        private Image detailIcon;
        private RectTransform energyCard;
        private RectTransform energyFill;
        private Text energyText;

        private Text pageLabel;
        private Text detailName;
        private Text detailMeta;
        private RectTransform detailTypeBadge;
        private Text detailType;
        private Text detailInfo;
        private RectTransform drinkPreviewSlip;
        private Text drinkPreview;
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
        // 同一张卡可以买多份：资源引用不是格子的唯一标识。
        private int selectedCardIndex = -1;
        private string replaceStudyId;
        private ItemData dropArmedItem;
        private float dropArmedUntil;
        private int page;
        private int tab;
        private int itemFilter;
        private Action<ItemData> selectionCallback;

        public static InventoryPanelView Instance => instance;

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>
        /// 现在能不能打开背包（2026-11-25）：对话、战斗、确认框、过场等别的界面占着输入时不开，
        /// 否则背包画布（排序 200）会盖在它们上面，被盖住的按钮全部点不动。
        /// </summary>
        public bool CanOpen => !GameplayInputGate.IsBlocked;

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
            OpenTab(state, false, null);
        }

        public void OpenTab(GameSessionState state, bool cards, Button opener)
        {
            if (cards && SummerHomeOpening.IsActive(state))
            {
                SummerChallenge.TryDeck(state, opener, null);
                return;
            }
            OpenPage(state, cards, opener, null);
        }

        private void OpenPage(GameSessionState state, bool cards, Button opener, Action<ItemData> pick)
        {
            if (!modal.TryOpen(cards ? tabCardButton : tabItemButton, opener, pick != null))
            {
                return;
            }

            session = state;
            ApplySatchel(SummerHomeOpening.IsActive(state));
            replaceStudyId = null;
            selectionCallback = pick;
            var map = FindAnyObjectByType<FullscreenMapSceneController>();
            sourceMap = map != null && map.sessionState == session ? map : null;
            if (sourceMap != null && sourceMap.locationToastView != null)
                sourceMap.locationToastView.HideImmediate();
            page = 0;
            itemFilter = 0;
            tab = cards ? 1 : 0;
            selectedItem = null;
            selectedCard = null;
            ClearDropArm();
            ClearFeedback();
            RebuildGrid();
            Refresh();
            // Only the page fades; the modal keeps its fitted scale and is interactive immediately.
            if (summerBag && Application.isPlaying)
            {
                bagFade.alpha = .52f;
                reveal = UiAnimationHelper.FadeTo(this, bagFade, 1f, .12f);
            }
        }

        /// <summary>
        /// 选择模式：点任意格子把道具交给回调，而不是「使用」。
        /// 用于对话里的「赠送礼物」——不消耗道具的使用效果，只把物品本身送出去。
        /// </summary>
        public void OpenForSelection(GameSessionState state, Action<ItemData> onPick)
        {
            OpenPage(state, false, null, onPick);
        }

        public void Close()
        {
            modal.Close();
        }

        private void OnClosed()
        {
            if (reveal != null)
            {
                StopCoroutine(reveal);
                reveal = null;
                bagFade.alpha = 1f;
            }
            ClearDropArm();
            Action<ItemData> pending = selectionCallback;
            selectionCallback = null;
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
                ClearFeedback();
            }
        }

        private void OnDestroy()
        {
            InventoryModel.Changed -= Refresh;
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
            modal = CampusJournalModal.Build(rootRect, "Window", new Vector2(PanelWidth, PanelHeight), true);
            modal.Closed += OnClosed;
            modal.Sheet.GetComponent<Image>().color = DeskCollectionUi.Paper;
            MakeSatchel(modal.Sheet);
            BuildHeader(modal.Sheet);
            BuildBody(modal.Sheet);
            BuildFooter(modal.Sheet);
            root.SetActive(false);
            InventoryModel.Changed += Refresh;
        }

        private void MakeSatchel(RectTransform panel)
        {
            bagFade=UiAnimationHelper.EnsureCanvasGroup(panel.gameObject);
            CollectionSkin.Skin(panel.GetComponent<Image>(),"wood",0,true);
            CollectionSkin.HideEdges(panel);
            lining=CollectionSkin.Art(panel,"SchoolSatchel",13,102,641,549,"cloth",9,true).rectTransform;
            var mat=CollectionSkin.Art(lining,"DenimPocket",7,93,629,373,"fabric",0,true).rectTransform;
            PrototypeUiKit.AddOutline(mat,DeskCollectionUi.Leather,3);
        }

        private void ApplySatchel(bool summer)
        {
            summerBag=summer;
            selectedKeepsake=null;
            tabItemButton.GetComponentInChildren<Text>(true).text="随身袋";
            tabCardButton.GetComponentInChildren<Text>(true).text="集卡册";
        }

        private void BuildHeader(RectTransform panel)
        {
            var top = CollectionSkin.Art(panel,"Header",13,10,PanelWidth-26,84,"cloth",9,true).rectTransform;
            CollectionSkin.Art(top,"BagInsignia",25,10,75,61,"bag");
            inventoryTitle=DeskCollectionUi.Label(top,"Title",118,11,184,61,"我的书包",30,DeskCollectionUi.Ivory);
            PrototypeUiKit.Solid(top,"TitleRule",303,21,2,43,DeskCollectionUi.Honey);
            tabItemButton=CampusJournalUi.Button(top,"TabItem",325,15,154,52,"随身袋",()=>SetTab(0));
            tabCardButton=CampusJournalUi.Button(top,"TabCard",493,15,154,52,"集卡册",()=>SetTab(1));
            collectionCount=DeskCollectionUi.Label(top,"CollectionCount",663,18,334,46,"",15,DeskCollectionUi.Paper,TextAnchor.MiddleRight);
            var close = CampusJournalUi.Button(top, "Close", 1024, 15, 145, 52, "返回", Close);
            CollectionSkin.Key(close);
            StyleButtonLabel(tabItemButton, 22);
            StyleButtonLabel(tabCardButton, 22);
            closeCaption = StyleButtonLabel(close, 22);
            Place(closeCaption.rectTransform, TopLeft, TopLeft, new Vector2(37f, 0f), new Vector2(98f, 52f));
            DeskCollectionUi.Label((RectTransform)close.transform, "BackArrow", 13, 0, 30, 52, "←", 26,
                DeskCollectionUi.Rust, TextAnchor.MiddleCenter);
        }

        private static Text StyleButtonLabel(Button button, int size)
        {
            Text label = button.GetComponentInChildren<Text>(true);
            CampusJournalUi.ApplyLabel(label, size, CollectionSkin.Ink);
            return label;
        }

        private static void AddFilterIcon(Button button, Sprite sprite)
        {
            Text label = StyleButtonLabel(button, 19);
            if (sprite == null)
                return;

            var rect = (RectTransform)button.transform;
            Place(label.rectTransform, TopLeft, TopLeft, new Vector2(44f, 0f),
                new Vector2(rect.sizeDelta.x - 53f, rect.sizeDelta.y));
            Image icon = CreateImage("CategoryIcon", rect);
            Place(icon.rectTransform, TopLeft, TopLeft, new Vector2(12f, -9f), new Vector2(30f, 31f));
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private void BuildBody(RectTransform panel)
        {
            // 左页始终是可选物品，右页始终解释“选中了什么、在哪使用、用了会怎样”。
            filterRow = PrototypeUiKit.Place(panel, "Filters", Padding+9, 124, GridWidth, 54);
            filters[0] = CampusJournalUi.Button(filterRow, "FilterAll", 0, 0, 142, 49, "全部", () => SetFilter(0));
            filters[1] = CampusJournalUi.Button(filterRow, "FilterConsumable", 156, 0, 153, 49, "消耗品", () => SetFilter(1));
            filters[2] = CampusJournalUi.Button(filterRow, "FilterPassive", 323, 0, 171, 49, "被动道具", () => SetFilter(2));
            // Category marks are only art on the buttons. They never create or grant an inventory entry.
            AddFilterIcon(filters[0], CollectionSkin.SpriteOf("bag") ?? theme.inventoryIcon);
            AddFilterIcon(filters[1], DeskCollectionUi.SupplyIcon(CampusWeekEconomy.Snack) ?? theme.inventoryIcon);
            AddFilterIcon(filters[2], DeskCollectionUi.SupplyIcon(CampusWeekEconomy.Workbook) ?? theme.cardsIcon);
            sectionName = DeskCollectionUi.Label(panel, "SectionName", Padding+477, 124, GridWidth-481, 49, "", 16,
                DeskCollectionUi.Muted, TextAnchor.MiddleRight);
            var pocket=CollectionSkin.Art(panel,"Collection",Padding-7,BodyTop-8,GridWidth+14,3*SlotSize+2*SlotGap+16,"fabric",0,true);
            PrototypeUiKit.AddInsetFrame(pocket.rectTransform,DeskCollectionUi.Honey,DeskCollectionUi.Leather,1,3);

            gridRoot = PrototypeUiKit.Place(panel, "Grid", Padding, BodyTop, GridWidth, 360);
            emptyHint = DeskCollectionUi.Label(panel, "Empty", Padding, 275, GridWidth, 112, "", 19,
                DeskCollectionUi.Muted, TextAnchor.MiddleCenter);
            RectTransform detail = DeskCollectionUi.Slip(panel, "Detail", DetailLeft, 104, DetailWidth, 547);
            CollectionSkin.BindPage(detail,DetailWidth,547);
            RectTransform iconBox = PrototypeUiKit.Solid(detail, "DetailIconBox", 52, 29, 133, 137,
                DeskCollectionUi.Paper).rectTransform;
            iconBox.GetComponent<Image>().color=Color.clear;
            detailIcon = CreateImage("DetailIcon", iconBox);
            Place(detailIcon.rectTransform, Center, Center, Vector2.zero, new Vector2(127, 127));
            detailIcon.preserveAspect = true;
            detailIcon.raycastTarget = false;

            quantity = DeskCollectionUi.Label(detail, "Quantity", 208, 28, DetailWidth - 232, 25, "", 15,
                DeskCollectionUi.Rust, TextAnchor.MiddleLeft, true);
            detailName = DeskCollectionUi.Label(detail, "Name", 208, 54, DetailWidth - 227, 50, "",
                30, CollectionSkin.Navy, TextAnchor.MiddleLeft);
            detailName.resizeTextForBestFit = true;
            detailName.resizeTextMinSize = 18;
            detailName.resizeTextMaxSize = 30;
            detailTypeBadge = PrototypeUiKit.Solid(detail, "ItemTypeBadge", 208, 107, 108, 29,
                DeskCollectionUi.Paper).rectTransform;
            PrototypeUiKit.AddOutline(detailTypeBadge, DeskCollectionUi.Rule, 1f);
            detailType = DeskCollectionUi.Label(detailTypeBadge, "ItemType", 0, 0, 108, 29, "",
                15, DeskCollectionUi.Ink, TextAnchor.MiddleCenter);
            detailMeta = DeskCollectionUi.Label(detail, "Meta", 208, 139, DetailWidth - 227, 28, "",
                15, DeskCollectionUi.Muted, TextAnchor.UpperLeft);
            PrototypeUiKit.Solid(detail, "Divider", 39, 174, DetailWidth - 56, 2, DeskCollectionUi.Toast);
            detailInfo = DeskCollectionUi.Label(detail, "Info", 52, 185, DetailWidth - 76, 107, "",
                18, DeskCollectionUi.Ink, TextAnchor.UpperLeft);
            detailInfo.lineSpacing = 1.15f;

            // Only the live drinking preview gets a plain, opaque paper insert over the ruling.
            var slip = PrototypeUiKit.Solid(detail, "DrinkPreviewSlip", 44, 185, DetailWidth - 67, 80, DeskCollectionUi.Ivory);
            slip.raycastTarget = false;
            drinkPreviewSlip = slip.rectTransform;
            PrototypeUiKit.Solid(drinkPreviewSlip, "InkRule", 0, 0, 2, 80, DeskCollectionUi.Rule).raycastTarget = false;
            drinkPreview = DeskCollectionUi.Label(drinkPreviewSlip, "DrinkPreview", 14, 2, DetailWidth - 95, 76, "",
                24, CollectionSkin.Navy);
            drinkPreview.lineSpacing = 1.1f;
            drinkPreviewSlip.gameObject.SetActive(false);

            energyCard = PrototypeUiKit.Solid(detail, "Energy", 50, 301, DetailWidth - 74, 60,
                DeskCollectionUi.Paper).rectTransform;
            DeskCollectionUi.Label(energyCard, "Label", 7, 3, 180, 29, "精力", 20, CollectionSkin.Navy);
            energyText = DeskCollectionUi.Label(energyCard, "Value", DetailWidth - 229, 3, 150, 29,
                "", 20, CollectionSkin.Navy, TextAnchor.MiddleRight);
            energyFill = CampusJournalUi.ProgressBar(energyCard, "Progress", 7, 34, DetailWidth - 90, 22, DeskCollectionUi.Honey);
            energyCard.GetComponent<Image>().color=new Color(1f,1f,1f,0f);
            energyFill.GetComponent<Image>().color=new Color32(55,139,204,255);
            var meter=(RectTransform)energyFill.parent;
            for(int tick=1;tick<12;tick++)PrototypeUiKit.Solid(meter,"Tick"+tick,meter.sizeDelta.x*tick/12,2,1,meter.sizeDelta.y-4,new Color32(62,73,86,208));
            detailGuide = DeskCollectionUi.Label(detail, "Guide", 50, 301, DetailWidth - 74, 60, "", 16, DeskCollectionUi.Rust);
            feedback = DeskCollectionUi.Label(detail, "Feedback", 52, 366, DetailWidth - 76, 57, "", 16, DeskCollectionUi.Rust);
            PrototypeUiKit.Solid(detail, "ActionRule", 45, 434, DetailWidth - 65, 1, DeskCollectionUi.Rule);
            useButton = CampusJournalUi.Button(detail, "Use", 52, 448, (DetailWidth - 98) / 2, 63, "使用", OnUse);
            dropButton = CampusJournalUi.Button(detail, "Drop", 67 + (DetailWidth - 98) / 2, 448,
                (DetailWidth - 98) / 2, 63, "丢弃", OnDrop);
            StyleButtonLabel(useButton, 22);
            dropLabel = StyleButtonLabel(dropButton, 22);
            statusButton = CampusJournalUi.Button(panel, "OpenStatus", DetailLeft+DetailWidth-146, 650, 144, 26,
                "查看角色状态", OpenStatus);
            CollectionSkin.Key(statusButton);CollectionSkin.Key(useButton,true);CollectionSkin.Key(dropButton);
        }

        private void OpenStatus()
        {
            MapFunctionMenuView statusPage = sourceMap == null ? null : sourceMap.functionMenuView;
            if (statusPage != null)
            {
                modal.SwitchTo(statusPage.ShowStatusFrom);
            }
        }

        private void BuildFooter(RectTransform panel)
        {
            prevButton = CampusJournalUi.Button(panel, "PrevPage", Padding, FooterTop - 10, 88, 40,
                "上一页", () => ChangePage(-1));
            nextButton = CampusJournalUi.Button(panel, "NextPage", Padding + GridWidth - 88, FooterTop - 10,
                88, 40, "下一页", () => ChangePage(1));
            DeskCollectionUi.Tone(prevButton);
            DeskCollectionUi.Tone(nextButton);
            pageLabel = DeskCollectionUi.Label(panel, "PageLabel", Padding + 100, FooterTop - 10,
                GridWidth - 200, 40, "", 16, DeskCollectionUi.Ink, TextAnchor.MiddleCenter);
            footerHint = DeskCollectionUi.Label(panel, "FooterHint", Padding, FooterTop + 27, GridWidth,
                32, FooterHintItem, 14, DeskCollectionUi.Muted, TextAnchor.MiddleCenter);
        }

        private void RebuildGrid()
        {
            for (int i = gridRoot.childCount - 1; i >= 0; i--)
            {
                GameObject previous = gridRoot.GetChild(i).gameObject;
                previous.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(previous);
                }
                else
                {
                    DestroyImmediate(previous);
                }
            }

            cells.Clear();
            cellIcons.Clear();
            cellCaptions.Clear();
            itemNames.Clear();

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

            Image icon = CreateImage("Icon", button.transform);
            Place(icon.rectTransform, Center, Center, new Vector2(0f, 1f), new Vector2(SlotIconSize, SlotIconSize));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            cellIcons.Add(icon);

            var count = DeskCollectionUi.Label((RectTransform)button.transform, "Count", 3, SlotSize-30, SlotSize - 12,
                24, "", 18, DeskCollectionUi.Ivory, TextAnchor.MiddleRight, true);
            var countShade=count.gameObject.AddComponent<UnityEngine.UI.Shadow>();countShade.effectColor=CollectionSkin.Ink;countShade.effectDistance=new Vector2(1,-1);
            cellCaptions.Add(count);
            Text name = CampusJournalUi.Label((RectTransform)button.transform, "ItemName", 6f, 83f, SlotSize - 12f, 23f,
                string.Empty, 14, CampusJournalUi.Ink, TextAnchor.MiddleCenter);
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.gameObject.SetActive(false); // The item name and action remain on the facing page, not stamped onto the art.
            itemNames.Add(name);
        }

        private void BuildCardCell(int index)
        {
            int col = index % CardColumns;
            int row = index / CardColumns;
            float height = CardArtHeight + CardCaptionHeight;

            Button button = CreateCell("Card" + index, new Vector2(CardWidth, height),
                new Vector2(col * (CardWidth + CardGapX), -row * (height + CardGapY)), () => SelectCell(index));

            Image art = CreateImage("Art", button.transform);
            Place(art.rectTransform, TopLeft, TopLeft, new Vector2(8f, -8f), new Vector2(CardWidth - 16f, CardArtHeight - 16f));
            art.preserveAspect = true;
            art.raycastTarget = false;
            art.enabled = false;
            cellIcons.Add(art);

            Text caption = CreateLabel(button.transform, "Caption", string.Empty, GameUiTextStyle.SmallText, false, TextAnchor.MiddleCenter);
            caption.fontSize = 14;
            caption.verticalOverflow = VerticalWrapMode.Truncate;
            Place(caption.rectTransform, TopLeft, TopLeft, new Vector2(4f, -(CardArtHeight - 8f)), new Vector2(CardWidth - 8f, CardCaptionHeight));
            cellCaptions.Add(caption);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 11;
            caption.resizeTextMaxSize = 14;
        }

        private Button CreateCell(string name, Vector2 size, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateRect(name, gridRoot, size, Vector2.zero);
            Place(rect, TopLeft, TopLeft, pos, size);

            Button button = CampusJournalUi.Button(rect);
            var selected=PrototypeUiKit.Place(rect,"Selected",0,0,size.x,size.y);selected.gameObject.SetActive(false);
            rect.gameObject.AddComponent<CanvasGroup>();
            button.onClick.AddListener(onClick);
            cells.Add(button);
            return button;
        }

        // ── 页签与翻页 ──────────────────────────────────────────

        private void SetTab(int next)
        {
            if (next == 1 && selectionCallback == null && SummerHomeOpening.IsActive(session))
            {
                modal.SwitchTo(opener => SummerChallenge.TryDeck(session, opener, null));
                return;
            }
            if (tab == next)
            {
                return;
            }

            tab = next;
            replaceStudyId = null;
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
            selectedItem = null;
            selectedCard = null;
            ClearDropArm();
            CardData pending = replaceStudyId == null ? null :
                Deck().Find(card => card != null && card.cardId == replaceStudyId);
            if (pending == null) ClearFeedback();
            else ShowFeedback("准备换出《" + ResolveCardName(pending) + "》。请选择未装备的学习或通用卡。");
            Sfx.World.PageFlip();
            Refresh();
        }

        private int PageCount()
        {
            if (tab == 0)
            {
                return Mathf.Max(1, (ItemViewCount + ItemPageSize - 1) / ItemPageSize);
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
                selectedCardIndex = cardIndex;
                Sfx.Ui.Click();
                Refresh();
                return;
            }

            int global = page * ItemPageSize + index;
            if (global < 0 || global >= ItemViewCount)
            {
                return;
            }

            if (selectionCallback != null)
            {
                Action<ItemData> callback = selectionCallback;
                selectionCallback = null;
                ItemData picked = visibleItems[global].item;
                Close();
                callback?.Invoke(picked);
                return;
            }

            if(global<visibleItems.Count){selectedKeepsake=null;selectedItem=visibleItems[global].item;}
            else{selectedItem=null;selectedKeepsake=keepsakes[global-visibleItems.Count].Key;}
            ClearDropArm();
            ClearFeedback();
            Sfx.Ui.Click();
            Refresh();
        }

        private void OnUse()
        {
            if (tab==1 && CampusWeekDeck.IsActive(session))
            {
                if (selectedCard==null || !CampusWeekDeck.CanEdit(session)) return;
                if (CampusWeekDeck.IsEquipped(session,selectedCard.cardId))
                {
                    replaceStudyId=selectedCard.cardId;
                    ShowFeedback("准备换出《"+ResolveCardName(selectedCard)+"》。请选择一张未装备的学习或通用卡，然后确认。");
                }
                else if (replaceStudyId!=null)
                {
                    if (CampusWeekDeck.TrySwap(session,replaceStudyId,selectedCard.cardId,out var reason))
                    {
                        ShowFeedback("已保存学习套牌：《"+ResolveCardName(selectedCard)+"》已加入。");
                        replaceStudyId=null;
                    }
                    else ShowFeedback(reason+" 原套牌保留。");
                }
                Refresh();
                return;
            }
            if (selectedItem == null || !useButton.interactable)
            {
                return;
            }

            bool activatesPencilCase = CampusWeekEconomy.IsWeek(session)
                && selectedItem.itemId == CampusWeekEconomy.PencilCase;
            bool usesPocketNote = selectedItem.itemId == CampusWeekPocketNote.ItemId;
            string name = DisplayName(selectedItem);
            ClearDropArm();
            int energyBefore = session.playerState.energy;
            bool ok = InventoryModel.TryUse(session, selectedItem, out string message);
            if (ok)
            {
                Sfx.Ui.Confirm();
                int energyAfter = session.playerState.energy;
                if (!activatesPencilCase && !usesPocketNote)
                {
                    message = "已使用「" + name + "」" + (energyAfter == energyBefore
                        ? "。" : " · 精力 " + energyBefore + " → " + energyAfter);
                }
                if (usesPocketNote) GameApplicationRuntime.Instance?.RequestCampusCheckpoint(session);
                if (sourceMap != null && sourceMap.hudView != null)
                {
                    sourceMap.hudView.Refresh();
                }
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
            // 2026-11-25：第一次点击只改按钮文字，玩家容易以为点了没反应。详情区同时给出明确提示。
            ShowFeedback("再点一次「确认丢弃」才会丢掉这件道具。");
            Sfx.Ui.Click();
        }

        private void UpdateDropLabel()
        {
            if (dropLabel != null)
            {
                dropLabel.text = dropArmedItem != null ? "确认丢弃" : "丢弃";
                dropLabel.color = dropArmedItem != null ? CampusJournalUi.Theme.danger : DeskCollectionUi.Muted;
                CollectionSkin.Key(dropButton, dropArmedItem != null);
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
            if (!IsOpen)
            {
                return;
            }

            BuildVisibleItems();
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

            bool multiple = pageCount > 1;
            prevButton.gameObject.SetActive(multiple);
            nextButton.gameObject.SetActive(multiple);
            pageLabel.gameObject.SetActive(multiple);
            pageLabel.text = "第 " + (page + 1) + " / " + pageCount + " 页";
            prevButton.interactable = page > 0;
            nextButton.interactable = page < pageCount - 1;
            footerHint.rectTransform.anchoredPosition = new Vector2(Padding, -(multiple ? FooterTop + 27 : FooterTop - 4));
            footerHint.text = selectionCallback != null ? "点击物品选取    ·    Esc 取消" :
                tab == 0 ? FooterHintItem : CampusWeekDeck.IsActive(session)
                    ? "◆ 已装备    ·    选择换出卡，再选换入卡" : FooterHintCard;
            int total = 0;
            foreach (var entry in visibleItems) total += entry.count;foreach(var entry in keepsakes)total+=entry.Count;
            inventoryTitle.text = selectionCallback == null ? "我的书包" : "挑选物品";
            closeCaption.text = selectionCallback == null ? "返回" : "取消";
            collectionCount.text = tab == 0 ? "当前分类    " + ItemViewCount + " 种  /  " + total + " 件"
                : "我的收藏    " + Deck().Count + " 张";
            sectionName.text = tab == 1 ? "卡牌收藏" : "";
            sectionName.color=emptyHint.color=pageLabel.color=footerHint.color=DeskCollectionUi.Ivory;
            tabCardButton.gameObject.SetActive(selectionCallback == null);
            statusButton.gameObject.SetActive(sourceMap != null && sourceMap.functionMenuView != null && selectionCallback == null);

            RefreshTabVisual();
            RefreshDetail();
        }

        private void RefreshItems()
        {
            int start = page * ItemPageSize;
            int visibleIndex = visibleItems.FindIndex(entry => entry.item == selectedItem);
            int kept=keepsakes.FindIndex(k=>k.Key==selectedKeepsake);
            if(kept>=0)visibleIndex=visibleItems.Count+kept;
            if (visibleIndex < start || visibleIndex >= start + ItemPageSize)
            {
                selectedItem = start < visibleItems.Count ? visibleItems[start].item : null;
                selectedKeepsake=start>=visibleItems.Count && start<ItemViewCount?keepsakes[start-visibleItems.Count].Key:null;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                int global = start + i;
                bool hasItem = global < visibleItems.Count;
                InventoryEntry entry = hasItem ? visibleItems[global] : default;
                ItemData item = hasItem ? entry.item : null;

                Sprite icon = ResolveItemIcon(item, out bool usedFallback);
                cellIcons[i].enabled = icon != null;
                cellIcons[i].sprite = icon;
                cellIcons[i].color = usedFallback ? TintFor(item) : Color.white;

                cellCaptions[i].text = hasItem ? "×" + entry.count : string.Empty;
                itemNames[i].text = hasItem ? DisplayName(item) : string.Empty;

                if(!hasItem && global<ItemViewCount)
                {
                    var token=keepsakes[global-visibleItems.Count];cellIcons[i].sprite=token.Icon;cellIcons[i].color=Color.white;cellIcons[i].enabled=token.Icon!=null;
                    cellCaptions[i].text="×"+token.Count;itemNames[i].text=token.Label;cells[i].interactable=true;
                    PaintCell(cells[i],token.Key==selectedKeepsake,true);continue;
                }
                cells[i].interactable = hasItem;
                PaintCell(cells[i], hasItem && item == selectedItem, hasItem);
            }

            // Keep all fifteen pockets legible even when the bag or a filter is empty.
            // Empty-state copy belongs on the facing detail page, not across the slots.
            emptyHint.gameObject.SetActive(false);
            gridRoot.gameObject.SetActive(true);

            useButton.gameObject.SetActive(selectionCallback == null);
            dropButton.gameObject.SetActive(selectionCallback == null);
            RefreshItemUseButton();
            dropButton.interactable = selectedItem != null;
            if(selectedKeepsake!=null){useButton.interactable=false;dropButton.interactable=false;}
            if (dropArmedItem != null && dropArmedItem != selectedItem) ClearDropArm();
        }

        private void RefreshItemUseButton()
        {
            string label = "使用";
            bool interactable = CanUseOnMap(selectedItem);
            if (selectedItem != null && CampusWeekEconomy.IsWeek(session))
            {
                switch (selectedItem.itemId)
                {
                    case CampusWeekEconomy.PencilCase:
                        bool enabled = session.HasStoryFlag(CampusWeekEconomy.PencilCaseEnabled);
                        label = enabled ? "已启用" : "启用收纳袋";
                        interactable = !enabled;
                        break;
                    case CampusWeekPocketNote.ItemId:
                        var reason = CampusWeekPocketNote.UseBlock(session);
                        interactable = reason == null;
                        label = reason ?? (CampusWeekV2.Moment(session) == TimePeriod.Morning
                            ? "上课前读提示" : "记下做对的一步");
                        break;
                    case CampusWeekEconomy.Workbook:
                        label = "在书房练习";
                        interactable = false;
                        break;
                    case CampusWeekEconomy.Bookmark:
                        label = "到课桌赠送";
                        interactable = false;
                        break;
                }
            }
            useButton.GetComponentInChildren<Text>(true).text = label;
            useButton.interactable = interactable;
        }

        private void RefreshCards()
        {
            List<CardData> cards = Deck();
            int start = page * CardPageSize;
            if (selectedCard == null || selectedCardIndex < start || selectedCardIndex >= start + CardPageSize ||
                selectedCardIndex >= cards.Count || cards[selectedCardIndex] != selectedCard)
            {
                selectedCardIndex = start < cards.Count ? start : -1;
                selectedCard = selectedCardIndex < 0 ? null : cards[selectedCardIndex];
            }

            for (int i = 0; i < cells.Count; i++)
            {
                int global = start + i;
                bool hasCard = global < cards.Count;
                CardData card = hasCard ? cards[global] : null;

                Sprite art = hasCard ? ResolveCardArt(card) : null;
                cellIcons[i].enabled = art != null;
                cellIcons[i].sprite = art;
                cellIcons[i].color = Color.white;

                bool equipped = card != null && CampusWeekDeck.IsActive(session) && CampusWeekDeck.IsEquipped(session,card.cardId);
                cellCaptions[i].text = hasCard ? (equipped ? "◆ " : "") + ResolveCardName(card) : string.Empty;
                cellCaptions[i].gameObject.SetActive(hasCard);

                cells[i].interactable = hasCard;
                PaintCell(cells[i], hasCard && global == selectedCardIndex, hasCard);
            }

            bool empty = cards.Count == 0;
            emptyHint.gameObject.SetActive(empty);
            gridRoot.gameObject.SetActive(!empty);
            emptyHint.text = "卡组里还没有卡牌。";

            bool week=CampusWeekDeck.IsActive(session);
            bool equippedSelected=selectedCard!=null && CampusWeekDeck.IsEquipped(session,selectedCard.cardId);
            useButton.gameObject.SetActive(week && CampusWeekDeck.CanEdit(session));
            useButton.interactable=week && CampusWeekDeck.Eligible(selectedCard) && (equippedSelected || replaceStudyId!=null);
            if (week) useButton.GetComponentInChildren<Text>(true).text=equippedSelected ? "选为换出" : "确认换入";
            dropButton.gameObject.SetActive(false);
        }

        private void SetFilter(int filter)
        {
            if (itemFilter == filter)
            {
                return;
            }

            itemFilter = filter;
            if (summerBag) Sfx.Ui.Click();
            page = 0;
            selectedItem = null;
            ClearDropArm();
            ClearFeedback();
            Refresh();
        }

        private void BuildVisibleItems()
        {
            visibleItems.Clear();keepsakes.Clear();
            foreach (InventoryEntry entry in InventoryModel.Entries(session))
            {
                if (itemFilter == 0 || (itemFilter == 1 && entry.item.itemType == ItemType.Consumable)
                    || (itemFilter == 2 && entry.item.itemType == ItemType.Passive))
                {
                    visibleItems.Add(entry);
                }
            }
            if(summerBag && itemFilter==0 && selectionCallback==null)
                foreach(var e in SummerPossessions.Held(session))
                    if(e.Count>0&&!visibleItems.Exists(v=>v.item!=null && v.item.itemId==e.Key))keepsakes.Add(e);
        }

        private void TintPocket(Button button, bool selected)
        {
            CollectionSkin.Key(button,selected);
        }

        private void PaintCell(Button cell,bool chosen,bool occupied)
        {
            CollectionSkin.Key(cell,chosen,tab==0?(chosen?"pocketHot":"pocket"):(chosen?"cardHot":"cardFrame"));
            cell.colors=NeutralEmptyColors(cell.colors);
            cell.transform.Find("Selected").gameObject.SetActive(chosen);
            cell.GetComponent<CanvasGroup>().alpha=1f;
        }

        private static ColorBlock NeutralEmptyColors(ColorBlock c){c.disabledColor=Color.white;return c;}

        private void RefreshTabVisual()
        {
            TintPocket(tabItemButton, tab == 0);
            TintPocket(tabCardButton, tab == 1);
            filterRow.gameObject.SetActive(tab == 0);
            for (int i = 0; i < filters.Length; i++)
            {
                TintPocket(filters[i], itemFilter == i);
            }
        }

        private void RefreshDetail()
        {
            PlayerState player = session?.playerState;
            bool showEnergy = tab == 0 && player != null && selectionCallback == null;
            energyCard.gameObject.SetActive(showEnergy);
            if (showEnergy)
            {
                energyText.text = player.energy + "/" + player.maxEnergy;
                CampusJournalUi.SetProgress(energyFill, player.energy, player.maxEnergy);
            }
            detailGuide.gameObject.SetActive(!showEnergy);
            detailGuide.text = selectionCallback != null ? "点选左侧的物品即可确认，取消不会消耗物品。" :
                tab == 1 && CampusWeekDeck.IsActive(session) ?
                    (CampusWeekDeck.CanEdit(session) ? "先选一张已装备的卡，再选要换入的学习或通用卡。" : "当前只能查看套牌。")
                    : string.Empty;
            detailType.text = string.Empty;
            Place(detailMeta.rectTransform, TopLeft, TopLeft, new Vector2(208f, -(tab == 0 ? 139f : 113f)),
                new Vector2(DetailWidth - 227f, tab == 0 ? 28f : 45f));
            if (tab == 0)
            {
                bool has = selectedItem != null;
                quantity.text = has ? "持有  × " + InventoryModel.CountOf(session, selectedItem) : "";
                detailName.text = has ? DisplayName(selectedItem) : itemFilter == 0 ? "暂无道具" : "这个分类是空的";
                detailType.text = has ? TypeName(selectedItem.itemType) : string.Empty;
                detailMeta.text = has ? BuildItemMeta(selectedItem) : string.Empty;
                detailInfo.text = has ? BuildItemDetail(selectedItem) : itemFilter == 0
                    ? "获得的道具会出现在这里。" : "可以切回「全部」查看已获得的物品。";
                detailIcon.sprite = ResolveItemIcon(selectedItem, out bool fallback);
                detailIcon.color = fallback ? TintFor(selectedItem) : Color.white;
            }
            else
            {
                bool has = selectedCard != null;
                quantity.text = !has ? "" : CampusWeekDeck.IsActive(session) && CampusWeekDeck.IsEquipped(session, selectedCard.cardId)
                    ? "学习套牌  /  已装备" : "卡牌收藏";
                detailName.text = has ? ResolveCardName(selectedCard) : "暂无卡牌";
                detailMeta.text = has ? BuildCardMeta(selectedCard) : string.Empty;
                detailInfo.text = has ? BuildCardDetail(CampusWeekDeck.EffectiveCard(session,selectedCard)) : "你的卡牌会出现在这里。";
                if (has && CampusWeekDeck.IsActive(session))
                    detailInfo.text += "\n"+(CampusWeekDeck.Eligible(selectedCard) ? (CampusWeekDeck.IsEquipped(session,selectedCard.cardId) ? "学习套牌 · 已装备" : "可加入学习套牌") : "仅收藏，不加入学习套牌");
                if (has && selectedCard.cardId==CampusWeekDeck.MathId) detailInfo.text+=" · 熟练度 "+CampusWeekDeck.PracticeCount(session);
                detailIcon.sprite = has ? ResolveCardArt(selectedCard) : null;
                detailIcon.color = Color.white;
            }

            if(tab==0 && selectedKeepsake!=null)
            {
                int k=keepsakes.FindIndex(t=>t.Key==selectedKeepsake);
                if(k>=0){var t=keepsakes[k];quantity.text="持有  × "+t.Count;detailName.text=t.Label;
                    detailType.text="随身物件";detailInfo.text=t.Description;detailIcon.sprite=t.Icon;detailIcon.color=Color.white;}
            }
            string preview = null;
            bool showDrinkPreview = tab == 0 && selectedKeepsake == null && selectionCallback == null
                && TryBuildDrinkPreview(selectedItem, player, out preview);
            drinkPreview.text = preview ?? string.Empty;
            drinkPreviewSlip.gameObject.SetActive(showDrinkPreview);
            detailInfo.gameObject.SetActive(!showDrinkPreview);
            detailTypeBadge.gameObject.SetActive(tab == 0 && !string.IsNullOrEmpty(detailType.text));
            CollectionSkin.Key(useButton,true);CollectionSkin.Key(dropButton,dropArmedItem!=null);
            detailIcon.enabled = detailIcon.sprite != null;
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
            if (CampusWeekEconomy.IsWeek(session) && item.itemId == CampusWeekPocketNote.ItemId)
                return "来自自己的书桌 · 非卖品";
            if (CampusWeekEconomy.IsWeek(session) && CampusWeekEconomy.IsSupply(item.itemId))
            {
                string source = item.itemId == CampusWeekEconomy.Workbook ? "图书馆" : "小卖部";
                return source + " · ¥" + item.price;
            }
            return item.price > 0 ? "价值  " + item.price + " 金" : string.Empty;
        }

        private static bool TryBuildDrinkPreview(ItemData item, PlayerState player, out string preview)
        {
            preview = null;
            if (item == null || item.itemId != "item_energy_drink" || player == null
                || item.triggerTiming != ItemTriggerTiming.OnUse || item.effects == null) return false;

            // Read the consume action's effect data; opening the bag never applies it.
            int after = player.energy;
            bool restores = false;
            foreach (var effect in item.effects)
            {
                if (effect == null || effect.effectType != CardEffectType.GainEnergy) continue;
                after = Mathf.Clamp(after + effect.value, ValueClampUtility.StatMin, player.maxEnergy);
                restores = true;
            }
            if (!restores) return false;

            string delta = player.energy == player.maxEnergy ? "精力已满" : "本次恢复 " + (after - player.energy);
            bool consumes = item.consumedOnUse || item.itemType == ItemType.Consumable;
            preview = $"饮用后：精力 {player.energy} → {after} / {player.maxEnergy}\n{delta}" +
                (consumes ? "；饮用会消耗 1 罐。" : "。");
            return true;
        }

        private string BuildItemDetail(ItemData item)
        {
            if (CampusWeekEconomy.IsWeek(session))
            {
                switch (item.itemId)
                {
                    case CampusWeekPocketNote.ItemId:
                        return item.description;
                    case CampusWeekEconomy.Workbook:
                        return "晚间在书房可选「用练习册分题练习」，或少做几题「留一页给明天」，做本周唯一一张自写提示条。";
                    case CampusWeekEconomy.Bookmark:
                        return "阿禾有空时，到教室的阿禾课桌选「送出背包里的书签」。拒收会留在背包。";
                    case CampusWeekEconomy.PencilCase:
                        if (!session.HasStoryFlag(CampusWeekEconomy.PencilCaseEnabled))
                            return "启用后，每天首次书桌练习少耗 2 精力。收纳袋不会消耗。";
                        if (CampusWeekV2.IsComplete(session)) return "已启用。本周已经结束。";
                        int day = CampusWeekV2.Day(session);
                        if (day == 5) return "已启用。今天没有书桌练习安排。";
                        return CampusWeekEconomy.DeskEnergyDiscount(session, day) > 0
                            ? "已启用。今天首次书桌练习少耗 2 精力。"
                            : "已启用。今天的首次书桌练习已完成。下次练习日的首次练习仍能少耗 2 精力。";
                }
            }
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
                    return "被动道具";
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
            Sprite supply = DeskCollectionUi.SupplyIcon(item.itemId);
            if (supply != null) return supply;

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
        /// 从美术目录加载 Sprite，并**按不透明像素的包围盒**裁出背包用图标。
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

            Sprite source = GameArtAssetCatalog.LoadSprite(assetPath);
            if (source == null)
            {
                return null;
            }

            Rect content = ContentRect(source);
            Sprite sprite = source;
            if (content.width >= 1f && content.height >= 1f
                && (content.x != source.rect.x || content.y != source.rect.y
                    || content.width != source.rect.width || content.height != source.rect.height))
            {
                sprite = Sprite.Create(source.texture, content, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
            }

            spriteCache[assetPath] = sprite;
            return sprite;
        }

        /// <summary>Crop to visible pixels, or to the sprite mesh when the texture is not readable.</summary>
        private static Rect ContentRect(Sprite sprite)
        {
            Texture2D texture = sprite.texture;
            if (texture == null)
            {
                return Rect.zero;
            }

            Rect spriteRect = sprite.rect;
            if (sprite.packed)
            {
                // A packed sprite can use a rotated or tight region of an atlas.
                return spriteRect;
            }

            if (!texture.isReadable)
            {
                return MeshContentRect(sprite, spriteRect, texture.width, texture.height);
            }

            Color32[] pixels = texture.GetPixels32();
            int width = texture.width;
            int left = Mathf.Clamp(Mathf.RoundToInt(spriteRect.xMin), 0, width);
            int right = Mathf.Clamp(Mathf.RoundToInt(spriteRect.xMax), left, width);
            int bottom = Mathf.Clamp(Mathf.RoundToInt(spriteRect.yMin), 0, texture.height);
            int top = Mathf.Clamp(Mathf.RoundToInt(spriteRect.yMax), bottom, texture.height);
            int minX = right;
            int minY = top;
            int maxX = -1;
            int maxY = -1;

            for (int y = bottom; y < top; y++)
            {
                int row = y * width;
                for (int x = left; x < right; x++)
                {
                    if (pixels[row + x].a <= 8)
                    {
                        continue;
                    }

                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return Rect.zero;
            }

            return Rect.MinMaxRect(minX, minY, maxX + 1, maxY + 1);
        }

        private static Rect MeshContentRect(Sprite sprite, Rect spriteRect, int width, int height)
        {
            Vector2[] uvs = sprite.uv;
            if (uvs.Length == 0)
            {
                return spriteRect;
            }

            Vector2 min = uvs[0];
            Vector2 max = uvs[0];
            for (int i = 1; i < uvs.Length; i++)
            {
                min = Vector2.Min(min, uvs[i]);
                max = Vector2.Max(max, uvs[i]);
            }

            return Rect.MinMaxRect(
                Mathf.Max(spriteRect.xMin, Mathf.RoundToInt(min.x * width)),
                Mathf.Max(spriteRect.yMin, Mathf.RoundToInt(min.y * height)),
                Mathf.Min(spriteRect.xMax, Mathf.RoundToInt(max.x * width)),
                Mathf.Min(spriteRect.yMax, Mathf.RoundToInt(max.y * height)));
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

        // ── 样式工具 ──────────────────────────────────────────────

        // ── 小工具 ──────────────────────────────────────────────

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private Text CreateLabel(Transform parent, string name, string content, GameUiTextStyle style, bool inverse, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.alignment = alignment;
            text.raycastTarget = false;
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
