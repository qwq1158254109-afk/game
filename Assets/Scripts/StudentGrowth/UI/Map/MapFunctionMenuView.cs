using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public enum MapFunctionMenuTab
    {
        Status,
        Inventory,
        Deck,
        Settings
    }

    public sealed class MapFunctionMenuView : MonoBehaviour
    {
        private const string HeaderColor = "#77583E";
        private const string LabelColor = "#6C5743";
        private const string ValueColor = "#3C3025";
        private const string HintColor = "#6C5743";
        private const float ListRowHeight = 44f;
        private const float ListRowSpacing = 4f;
        private const int MaxVisibleListItems = 4;

        private const float NarrowPanelWidth = 430f;
        private const float NarrowPanelHeight = 392f;
        private const float WidePanelWidth = 1120f;
        private const float WidePanelHeight = 620f;
        private const float StatusCardWidth = 420f;
        private const float StatusCardHeight = 228f;
        private const float StatusCardGap = 16f;
        private const float StatusGridLeft = 240f;
        private const float StatusGridTop = 100f;
        private const float StatusBarWidth = StatusCardWidth - 36f;
        private const float MoneyDisplayMax = 300f;

        public UIThemeConfig theme;
        public FullscreenMapHudView hudView;
        public GameSessionState sessionState;
        public SceneTransitionController sceneTransitionController;
        public GameObject panelRoot;
        public PixelPanel panelStyle;
        public CanvasGroup canvasGroup;
        public Text titleText;
        public Text bodyText;
        public Button statusTabButton;
        public Button inventoryTabButton;
        public Button deckTabButton;
        public Button settingsTabButton;
        public Button closeButton;
        public RectTransform inventoryListRoot;
        public RectTransform deckListRoot;

        private readonly ItemEffectResolver itemEffectResolver = new ItemEffectResolver();
        private MapFunctionMenuTab currentTab;
        private CampusJournalModal modal;
        private MapTaskBoardView taskBoard;
        private FullscreenMapHudView wiredHudView;
        private string inventoryFeedbackMessage;

        // 状态页构件在首次打开时按需创建，避免预制体里的序列化实例缺少新节点。
        private RectTransform statusRoot;
        private GameObject statusHeader;
        private Text statusSubtitleText;
        private Text progressLabelText;
        private Text progressValueText;
        private Text progressNoteText;
        private RectTransform progressFillRect;
        private GameObject progressBarObject;
        private bool progressEndingResolved;
        private EndingData progressEnding;
        private readonly List<StatusRowBinding> statusRowBindings = new List<StatusRowBinding>();

        private enum StatusMaxKind
        {
            Percent,
            Energy,
            Money
        }

        private struct StatusRowSpec
        {
            public string Label;
            public PlayerStatKey Key;
            public StatusMaxKind MaxKind;
            public bool ShowMax;
            public bool Pressure;
        }

        private sealed class StatusRowBinding
        {
            public PlayerStatKey Key;
            public StatusMaxKind MaxKind;
            public bool ShowMax;
            public Text ValueText;
            public RectTransform FillRect;
        }

        private void Awake()
        {
            ResolveReferences();
            ApplyStyle();
            // 不在此 Hide：首次 Show() 激活时会同步触发 Awake，Hide 会吞掉这次显示。
            // 初始不可见由场景序列化 inactive + 工厂 BuildDefaultLayout 末尾的 Hide() 保证。
        }

        private void OnEnable()
        {
            ApplyStyle();
            EnsureCloseButtonBound();
            WireButton(statusTabButton, ShowStatus);
            WireButton(inventoryTabButton, ShowInventory);
            WireButton(deckTabButton, ShowDeck);
            WireButton(settingsTabButton, ShowSettings);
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

        public void Configure(GameSessionState state, SceneTransitionController sceneTransition, FullscreenMapHudView hud,
            MapTaskBoardView journal = null)
        {
            sessionState = state;
            sceneTransitionController = sceneTransition;
            hudView = hud;
            taskBoard = journal;
            WireHudButtons();
            ApplyStyle();
            Refresh();
        }

        public void ShowStatus()
        {
            ShowStatusFrom(hudView?.statusButton);
        }

        public void ShowStatusFrom(Button opener)
        {
            Show(MapFunctionMenuTab.Status, opener);
        }

        public void ShowInventory()
        {
            OpenBackpack(false);
        }

        public void ShowDeck()
        {
            OpenBackpack(true);
        }

        public void ShowSettings()
        {
            if (modal != null && modal.IsOpen)
            {
                modal.SwitchTo(_ => SettingsMenuController.Instance.Open());
            }
            else
            {
                SettingsMenuController.Instance.Open();
            }
        }

        public void Hide()
        {
            if (modal != null && modal.IsOpen)
            {
                modal.Close();
            }
            else
            {
                SetVisible(false);
            }
        }

        public void Refresh()
        {
            if (panelRoot == null || !panelRoot.activeSelf)
            {
                return;
            }

            EnsureStatusLayout();
            ApplyPanelLayout();
            SetText(titleText, GetTitle(currentTab));
            ApplyBodyLayout();
            SetText(bodyText, BuildBody(currentTab));
            RefreshStatusValues();
            ApplyTabSelection();
            RefreshInventoryList();
            RefreshDeckList();
        }

        public void BuildDefaultLayout(RectTransform parent)
        {
            if (parent == null || titleText != null && bodyText != null)
            {
                return;
            }

            GameObject panel = panelRoot == null ? gameObject : panelRoot;
            panel.name = "MapFunctionMenuPanel";
            RectTransform panelRect = panel.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            panelRect.SetParent(parent, false);
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-18f, -4f);
            panelRect.sizeDelta = new Vector2(430f, 392f);

            Image image = panel.GetComponent<Image>();
            if (image == null)
            {
                image = panel.AddComponent<Image>();
            }

            image.raycastTarget = true;
            panelStyle = panel.GetComponent<PixelPanel>();
            if (panelStyle == null)
            {
                panelStyle = panel.AddComponent<PixelPanel>();
            }

            panelStyle.background = image;
            panelStyle.variant = GameUiPanelVariant.Dark;
            panelStyle.applyOnAwake = false;
            canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panel);
            panelRoot = panel;

            titleText = CreateText("Title", panelRect, "状态", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(titleText.rectTransform, new Vector2(20f, -16f), new Vector2(250f, 30f), new Vector2(0f, 1f));

            closeButton = CreateButton("CloseButton", panelRect, "X", new Vector2(378f, -16f), new Vector2(32f, 30f), new Vector2(0f, 1f));
            closeButton.onClick.AddListener(Hide);

            statusTabButton = CreateButton("StatusTab", panelRect, "状态", new Vector2(20f, -58f), new Vector2(88f, 32f), new Vector2(0f, 1f));
            inventoryTabButton = CreateButton("InventoryTab", panelRect, "背包", new Vector2(116f, -58f), new Vector2(88f, 32f), new Vector2(0f, 1f));
            deckTabButton = CreateButton("DeckTab", panelRect, "卡组", new Vector2(212f, -58f), new Vector2(88f, 32f), new Vector2(0f, 1f));
            settingsTabButton = CreateButton("SettingsTab", panelRect, "设置", new Vector2(308f, -58f), new Vector2(88f, 32f), new Vector2(0f, 1f));

            bodyText = CreateText("Body", panelRect, string.Empty, 17, FontStyle.Normal, TextAnchor.UpperLeft);
            SetRect(bodyText.rectTransform, new Vector2(22f, -104f), new Vector2(386f, 246f), new Vector2(0f, 1f));

            GameObject inventoryListObject = new GameObject("InventoryItemList", typeof(RectTransform));
            inventoryListRoot = inventoryListObject.transform as RectTransform;
            inventoryListRoot.SetParent(panelRect, false);
            SetRect(inventoryListRoot, new Vector2(22f, -176f), new Vector2(386f, 170f), new Vector2(0f, 1f));
            inventoryListRoot.gameObject.SetActive(false);

            GameObject deckListObject = new GameObject("DeckCardList", typeof(RectTransform));
            deckListRoot = deckListObject.transform as RectTransform;
            deckListRoot.SetParent(panelRect, false);
            SetRect(deckListRoot, new Vector2(22f, -176f), new Vector2(386f, 170f), new Vector2(0f, 1f));
            deckListRoot.gameObject.SetActive(false);

            PanelIntroEffect.Attach(panelRoot, 6f);
            ApplyStyle();
            Hide();
        }

        private void OpenBackpack(bool cards)
        {
            ResolveSessionState();
            if (sessionState == null)
            {
                Show(cards ? MapFunctionMenuTab.Deck : MapFunctionMenuTab.Inventory, null);
                return;
            }

            if (modal != null && modal.IsOpen)
            {
                modal.SwitchTo(opener => InventoryPanelView.Ensure().OpenTab(sessionState, cards, opener));
            }
            else
            {
                Button opener = cards ? hudView?.deckButton : hudView?.inventoryButton;
                InventoryPanelView.Ensure().OpenTab(sessionState, cards, opener);
            }
        }

        private void Show(MapFunctionMenuTab tab, Button opener)
        {
            ResolveReferences();
            if (!EnsureWindow() || modal.IsOpen)
            {
                return;
            }

            currentTab = tab;
            ApplyPanelLayout();
            if (modal.TryOpen(closeButton, opener))
            {
                SetVisible(true);
                ApplyStyle();
                Refresh();
            }
        }

        private bool EnsureWindow()
        {
            if (modal != null)
            {
                return true;
            }

            if (!(panelRoot?.transform is RectTransform panel) || !(panel.parent is RectTransform parent))
            {
                return false;
            }

            RectTransform windowRoot = PrototypeUiKit.NewRect(parent, "CampusStatusRoot");
            windowRoot.gameObject.SetActive(false);
            windowRoot.anchorMin = Vector2.zero;
            windowRoot.anchorMax = Vector2.one;
            windowRoot.offsetMin = windowRoot.offsetMax = Vector2.zero;
            panel.SetParent(windowRoot, false);
            modal = CampusJournalModal.BuildAround(windowRoot, panel);
            modal.Closed += () => SetVisible(false);
            return true;
        }

        private void WireHudButtons()
        {
            if (hudView == null)
            {
                return;
            }

            if (wiredHudView != null && wiredHudView != hudView)
            {
                UnwireHudButtons(wiredHudView);
            }

            wiredHudView = hudView;
            WireButton(hudView.statusButton, ShowStatus);
            WireButton(hudView.inventoryButton, ShowInventory);
            WireButton(hudView.deckButton, ShowDeck);
            WireButton(hudView.settingsButton, ShowSettings);
            hudView.SetOptionalButtonsInteractable(true);
        }

        private void UnwireHudButtons(FullscreenMapHudView hud)
        {
            if (hud == null)
            {
                return;
            }

            UnwireButton(hud.statusButton, ShowStatus);
            UnwireButton(hud.inventoryButton, ShowInventory);
            UnwireButton(hud.deckButton, ShowDeck);
            UnwireButton(hud.settingsButton, ShowSettings);
        }

        private static void WireButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void UnwireButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }

        private string BuildBody(MapFunctionMenuTab tab)
        {
            ResolveSessionState();
            switch (tab)
            {
                case MapFunctionMenuTab.Inventory:
                    return BuildInventoryBody();
                case MapFunctionMenuTab.Deck:
                    return BuildDeckBody();
                case MapFunctionMenuTab.Settings:
                    return BuildSettingsBody();
                default:
                    return BuildStatusBody();
            }
        }

        private string BuildStatusBody()
        {
            PlayerState player = sessionState == null ? null : sessionState.playerState;
            StageState stage = sessionState == null ? null : sessionState.stageState;
            StageData stageData = stage == null ? null : stage.currentStage;
            if (player == null)
            {
                return "暂无学生状态数据。";
            }

            StringBuilder builder = new StringBuilder();
            AppendSection(builder, "阶段进度");
            AppendRow(builder, "当前阶段", stageData == null ? "-" : stageData.displayName);
            AppendRow(builder, "剩余时间", stage == null ? "-" : stage.remainingTime.ToString());
            AppendSpacer(builder);

            AppendSection(builder, "学习能力");
            AppendStatLine(builder, ("语文", player.chinese), ("数学", player.math), ("英语", player.english));
            AppendSpacer(builder);

            AppendSection(builder, "生活状态");
            AppendStatLine(builder, ("精力", player.energy + "/" + player.maxEnergy), ("压力", player.pressure), ("心情", player.mood));
            AppendStatLine(builder, ("亲子", player.parentRelation), ("社交", player.social), ("金钱", player.money));
            AppendSpacer(builder);

            AppendSection(builder, "成长倾向");
            AppendStatLine(builder, ("兴趣", player.interest), ("自信", player.confidence), ("自主", player.autonomy));
            return builder.ToString();
        }

        // ===== 状态属性面板 =====

        /// <summary>
        /// 序列化实例里没有 StatusPanel 节点，首次打开状态页时按需创建并缓存引用。
        /// </summary>
        private void EnsureStatusLayout()
        {
            if (statusRoot != null)
            {
                return;
            }

            if (panelRoot == null || titleText == null)
            {
                return;
            }

            RectTransform panelRect = panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            statusRoot = PrototypeUiKit.Place(panelRect, "StatusPanel", 0f, 0f, WidePanelWidth, WidePanelHeight);
            statusHeader = CampusJournalUi.Surface(panelRect, "StatusHeader", 0f, 0f, WidePanelWidth, 80f,
                CampusJournalUi.Wood).gameObject;
            statusHeader.transform.SetAsFirstSibling();
            BuildStatusPanel(statusRoot);
        }

        private void ApplyPanelLayout()
        {
            RectTransform panelRect = panelRoot == null ? null : panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            bool wide = currentTab == MapFunctionMenuTab.Status;
            panelRect.sizeDelta = new Vector2(
                wide ? WidePanelWidth : NarrowPanelWidth,
                wide ? WidePanelHeight : NarrowPanelHeight);
            panelRect.anchoredPosition = Vector2.zero;

            ApplyTabRects(wide);

            if (titleText != null)
            {
                SetRect(titleText.rectTransform,
                    wide ? new Vector2(28f, -18f) : new Vector2(20f, -16f),
                    wide ? new Vector2(640f, 34f) : new Vector2(250f, 30f),
                    new Vector2(0f, 1f));
                titleText.fontSize = wide ? 26 : 22;
            }

            if (closeButton != null)
            {
                SetRect(closeButton.transform as RectTransform,
                    wide ? new Vector2(WidePanelWidth - 124f, -22f) : new Vector2(378f, -16f),
                    wide ? new Vector2(100f, 38f) : new Vector2(32f, 30f),
                    new Vector2(0f, 1f));
                SetText(closeButton.GetComponentInChildren<Text>(true), wide ? "返回地图" : "关闭");
            }

            if (bodyText != null)
            {
                bodyText.gameObject.SetActive(!wide);
            }

            if (statusRoot != null)
            {
                statusRoot.gameObject.SetActive(wide);
                statusHeader.SetActive(wide);
            }
        }

        private void ApplyTabRects(bool wide)
        {
            if (wide)
            {
                PlaceTab(statusTabButton, 24f, 528f, 94f);
                PlaceTab(inventoryTabButton, 126f, 528f, 94f);
                PlaceTab(deckTabButton, 24f, 570f, 94f);
                PlaceTab(settingsTabButton, 126f, 570f, 94f);
                return;
            }

            PlaceTab(statusTabButton, 20f, 58f, 88f);
            PlaceTab(inventoryTabButton, 116f, 58f, 88f);
            PlaceTab(deckTabButton, 212f, 58f, 88f);
            PlaceTab(settingsTabButton, 308f, 58f, 88f);
        }

        private static void PlaceTab(Button button, float x, float y, float width)
        {
            if (button == null)
            {
                return;
            }

            SetRect(button.transform as RectTransform, new Vector2(x, -y), new Vector2(width, 32f), new Vector2(0f, 1f));
        }

        private void BuildStatusPanel(RectTransform root)
        {
            statusRowBindings.Clear();

            statusSubtitleText = CampusJournalUi.Label(root, "Subtitle", 28f, 49f, 890f, 24f,
                string.Empty, 15, CampusJournalUi.MutedInk, TextAnchor.MiddleLeft);

            BuildStudentRecord(root);
            BuildProgressCard(root);

            BuildStatusGroup(root, "BodyGroup", StatusGridLeft, StatusGridTop, "身心状态", new[]
            {
                EnergyRow("精力"),
                PressureRow("压力"),
                PercentRow("心情", PlayerStatKey.Mood)
            });
            BuildStatusGroup(root, "AcademicGroup", StatusGridLeft + StatusCardWidth + StatusCardGap, StatusGridTop,
                "学业能力", new[]
            {
                PercentRow("语文", PlayerStatKey.Chinese),
                PercentRow("数学", PlayerStatKey.Math),
                PercentRow("英语", PlayerStatKey.English),
                PercentRow("体育", PlayerStatKey.Sports)
            });
            BuildStatusGroup(root, "RelationGroup", StatusGridLeft, StatusGridTop + StatusCardHeight + StatusCardGap,
                "人际关系", new[]
            {
                PercentRow("亲子", PlayerStatKey.ParentRelation),
                PercentRow("社交", PlayerStatKey.Social),
                PercentRow("自信", PlayerStatKey.Confidence)
            });
            BuildStatusGroup(root, "OtherGroup", StatusGridLeft + StatusCardWidth + StatusCardGap,
                StatusGridTop + StatusCardHeight + StatusCardGap, "成长属性", new[]
            {
                PercentRow("兴趣", PlayerStatKey.Interest),
                PercentRow("自主", PlayerStatKey.Autonomy),
                MoneyRow("金钱")
            });
        }

        private void BuildStudentRecord(RectTransform root)
        {
            RectTransform record = CampusJournalUi.Surface(root, "StudentRecord", 24f, StatusGridTop, 196f, 278f,
                CampusJournalUi.Cream).rectTransform;
            CampusJournalUi.Label(record, "Title", 14f, 9f, 168f, 29f, "学生档案", 18, CampusJournalUi.Ink,
                TextAnchor.MiddleLeft);
            RectTransform photo = CampusJournalUi.Surface(record, "PortraitFrame", 14f, 43f, 168f, 146f,
                CampusJournalUi.Sage).rectTransform;
            Sprite portrait = GameArtAssetCatalog.TryGetPortraitSprite("player_pink");
            if (portrait != null)
            {
                Image image = PrototypeUiKit.Solid(photo, "Portrait", 14f, 8f, 140f, 130f, Color.white);
                image.sprite = portrait;
                image.preserveAspect = true;
            }

            CampusJournalUi.Label(record, "StudentName", 14f, 195f, 168f, 28f, CampusWeekIdentity.NameOf(sessionState), 22,
                CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            if (taskBoard != null)
            {
                CampusJournalUi.Button(record, "OpenTasks", 14f, 232f, 168f, 32f, "查看主线任务",
                    () => modal.SwitchTo(taskBoard.OpenFrom));
            }
        }

        private void BuildProgressCard(RectTransform root)
        {
            Image card = CampusJournalUi.Surface(root, "EndingProgress", 24f, 392f, 196f, 118f,
                CampusJournalUi.Cream);
            RectTransform rect = card.rectTransform;

            progressLabelText = CampusJournalUi.Label(rect, "Label", 14f, 10f, 168f, 22f,
                string.Empty, 14, CampusJournalUi.MutedInk, TextAnchor.MiddleLeft);
            progressValueText = CampusJournalUi.Label(rect, "Value", 14f, 34f, 168f, 29f,
                string.Empty, 18, CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            progressNoteText = CampusJournalUi.Label(rect, "Note", 14f, 68f, 168f, 20f,
                string.Empty, 13, CampusJournalUi.MutedInk, TextAnchor.MiddleLeft);
            progressFillRect = CampusJournalUi.ProgressBar(rect, "ProgressBar", 14f, 94f, 168f, 10f, CampusJournalUi.Accent);
            progressBarObject = progressFillRect.parent.gameObject;
        }

        private void BuildStatusGroup(RectTransform root, string name, float x, float y, string title, StatusRowSpec[] rows)
        {
            Image card = CampusJournalUi.Surface(root, name, x, y, StatusCardWidth, StatusCardHeight,
                CampusJournalUi.Cream);
            RectTransform rect = card.rectTransform;

            CampusJournalUi.Label(rect, "Title", 18f, 8f, 240f, 32f, title, 18, CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            PrototypeUiKit.Solid(rect, "Rule", 18f, 42f, StatusCardWidth - 36f, 1f, CampusJournalUi.Divider);

            for (int i = 0; i < rows.Length; i++)
            {
                StatusRowSpec spec = rows[i];
                float rowY = 51f + i * 43f;

                CampusJournalUi.Label(rect, "RowLabel_" + i, 18f, rowY, 150f, 24f,
                    spec.Label, 16, CampusJournalUi.Ink, TextAnchor.MiddleLeft);

                Text value = CampusJournalUi.Label(rect, "RowValue_" + i,
                    StatusCardWidth - 18f - 170f, rowY, 170f, 24f,
                    string.Empty, 16, CampusJournalUi.Ink, TextAnchor.MiddleRight);
                value.fontStyle = FontStyle.Bold;

                RectTransform fill = CampusJournalUi.ProgressBar(rect, "RowTrack_" + i, 18f, rowY + 24f,
                    StatusBarWidth, 9f, spec.Pressure ? CampusJournalUi.Theme.danger : CampusJournalUi.Accent);

                StatusRowBinding binding = new StatusRowBinding();
                binding.Key = spec.Key;
                binding.MaxKind = spec.MaxKind;
                binding.ShowMax = spec.ShowMax;
                binding.ValueText = value;
                binding.FillRect = fill;
                statusRowBindings.Add(binding);
            }
        }

        private static StatusRowSpec PercentRow(string label, PlayerStatKey key)
        {
            return new StatusRowSpec
            {
                Label = label,
                Key = key,
                MaxKind = StatusMaxKind.Percent,
                ShowMax = false,
                Pressure = false
            };
        }

        private static StatusRowSpec EnergyRow(string label)
        {
            return new StatusRowSpec
            {
                Label = label,
                Key = PlayerStatKey.Energy,
                MaxKind = StatusMaxKind.Energy,
                ShowMax = true,
                Pressure = false
            };
        }

        private static StatusRowSpec PressureRow(string label)
        {
            return new StatusRowSpec
            {
                Label = label,
                Key = PlayerStatKey.Pressure,
                MaxKind = StatusMaxKind.Percent,
                ShowMax = false,
                Pressure = true
            };
        }

        private static StatusRowSpec MoneyRow(string label)
        {
            return new StatusRowSpec
            {
                Label = label,
                Key = PlayerStatKey.Money,
                MaxKind = StatusMaxKind.Money,
                ShowMax = true,
                Pressure = false
            };
        }

        private void RefreshStatusValues()
        {
            if (statusRoot == null || !statusRoot.gameObject.activeSelf)
            {
                return;
            }

            if (statusSubtitleText != null)
            {
                statusSubtitleText.text = BuildStatusSubtitle();
            }

            PlayerState player = sessionState == null ? null : sessionState.playerState;
            if (player == null)
            {
                return;
            }

            for (int i = 0; i < statusRowBindings.Count; i++)
            {
                StatusRowBinding binding = statusRowBindings[i];
                int value = player.GetStat(binding.Key);
                float max = ResolveStatusMax(player, binding.MaxKind);
                if (binding.ValueText != null)
                {
                    binding.ValueText.text = binding.ShowMax
                        ? value + " / " + Mathf.RoundToInt(max)
                        : value.ToString();
                }

                if (binding.FillRect != null)
                {
                    CampusJournalUi.SetProgress(binding.FillRect, value, max);
                }
            }

            RefreshProgressCard(player);
        }

        private static float ResolveStatusMax(PlayerState player, StatusMaxKind kind)
        {
            switch (kind)
            {
                case StatusMaxKind.Energy:
                    return Mathf.Max(1, player.maxEnergy);
                case StatusMaxKind.Money:
                    return MoneyDisplayMax;
                default:
                    return 100f;
            }
        }

        private void RefreshProgressCard(PlayerState player)
        {
            if (SummerHomeOpening.IsActive(sessionState))
            {
                progressLabelText.text = "盛夏 · 随身记事";
                progressValueText.text = SummerStory.TimeLabel(sessionState);
                progressNoteText.text = "手账里有今天的新发现";
                if (progressBarObject != null) progressBarObject.SetActive(false);
                return;
            }
            EndingData ending = ResolveProgressEnding();
            if (ending != null && ending.minimumSubjectAverage > 0)
            {
                int average = EndingController.GetSubjectAverage(player);
                int target = ending.minimumSubjectAverage;
                float ratio = Mathf.Clamp01((float)average / target);
                if (progressLabelText != null)
                {
                    progressLabelText.text = (string.IsNullOrEmpty(ending.displayName) ? "结局条件" : ending.displayName) + " · 三科均值";
                }

                if (progressValueText != null)
                {
                    progressValueText.text = average + " / " + target;
                }

                if (progressNoteText != null)
                {
                    progressNoteText.text = "进度 " + Mathf.RoundToInt(ratio * 100f) + "%";
                }

                if (progressBarObject != null)
                {
                    progressBarObject.SetActive(true);
                }

                if (progressFillRect != null)
                {
                    CampusJournalUi.SetProgress(progressFillRect, average, target);
                }

                return;
            }

            StageState stage = sessionState == null ? null : sessionState.stageState;
            StageData stageData = stage == null ? null : stage.currentStage;
            if (progressLabelText != null)
            {
                progressLabelText.text = "阶段进度";
            }

            if (progressValueText != null)
            {
                progressValueText.text = stageData == null || string.IsNullOrEmpty(stageData.displayName)
                    ? "未开始"
                    : stageData.displayName;
            }

            if (progressNoteText != null)
            {
                progressNoteText.text = "剩余 " + (stage == null ? 0 : Mathf.Max(0, stage.remainingTime))
                    + " · 已通关 " + (stage == null ? 0 : stage.clearedStageCount);
            }

            if (progressBarObject != null)
            {
                progressBarObject.SetActive(false);
            }
        }

        private EndingData ResolveProgressEnding()
        {
            if (progressEndingResolved)
            {
                return progressEnding;
            }

            progressEndingResolved = true;
            GameBootstrapperData data = Resources.Load<GameBootstrapperData>(GameBootstrapper.DefaultResourcePath);
            if (data == null || data.endings == null)
            {
                return null;
            }

            for (int i = 0; i < data.endings.Count; i++)
            {
                EndingData ending = data.endings[i];
                if (ending != null && ending.endingId == "ending_stable_admission")
                {
                    progressEnding = ending;
                    return progressEnding;
                }
            }

            for (int i = 0; i < data.endings.Count; i++)
            {
                EndingData ending = data.endings[i];
                if (ending != null && ending.minimumSubjectAverage > 0)
                {
                    progressEnding = ending;
                    return progressEnding;
                }
            }

            return null;
        }

        private string BuildStatusSubtitle()
        {
            if (sessionState == null || sessionState.timeActionState == null)
            {
                return string.Empty;
            }

            if (SummerHomeOpening.IsActive(sessionState))
                return SummerRoute.Chapter(sessionState) + " · " + SummerStory.Hint(sessionState);
            string day = "第 " + sessionState.timeActionState.currentDay + " 天";
            string period = TimeActionRules.GetPeriodDisplayName(sessionState.timeActionState.currentPeriod);
            string location = StatusLocationName(sessionState.locationState == null
                ? null
                : sessionState.locationState.currentLocationId);
            return string.IsNullOrEmpty(location) ? day + " · " + period : day + " · " + period + " · " + location;
        }

        private static string StatusLocationName(string locationId)
        {
            switch (locationId)
            {
                case "location_home": return "家";
                case "location_school": return "学校";
                case "location_shop": return "商店";
                case "location_park": return "公园";
                case "location_library": return "图书馆";
                case "location_club": return "社团活动室";
                default: return string.IsNullOrEmpty(locationId) ? null : locationId;
            }
        }

        private string BuildInventoryBody()
        {
            IReadOnlyList<ItemData> items = sessionState == null || sessionState.itemInventory == null
                ? null
                : sessionState.itemInventory.ownedItems;
            if (items == null || items.Count == 0)
            {
                return "背包为空。";
            }

            StringBuilder builder = new StringBuilder();
            AppendSection(builder, "持有道具");
            AppendRow(builder, "数量", items.Count.ToString());
            AppendHint(builder, "选择可用道具可直接在地图中使用。");
            if (!string.IsNullOrEmpty(inventoryFeedbackMessage))
            {
                AppendHint(builder, inventoryFeedbackMessage);
            }

            return builder.ToString();
        }

        private string BuildDeckBody()
        {
            IReadOnlyList<CardData> cards = sessionState == null || sessionState.deckState == null
                ? null
                : sessionState.deckState.masterDeck;
            if (cards == null || cards.Count == 0)
            {
                return "卡组为空。";
            }

            StringBuilder builder = new StringBuilder();
            AppendSection(builder, "当前卡组");
            AppendRow(builder, "数量", cards.Count.ToString());
            AppendHint(builder, "卡牌详情会在战斗界面中生效，地图菜单仅作预览。");
            return builder.ToString();
        }

        private string BuildSettingsBody()
        {
            StringBuilder builder = new StringBuilder();
            AppendSection(builder, "基础设置");
            AppendRow(builder, "音量", "默认");
            AppendRow(builder, "画面", "自适应");
            AppendRow(builder, "交互提示", "开启");
            AppendRow(builder, "调试显示", "关闭");
            AppendSpacer(builder);
            AppendHint(builder, "设置页目前只展示状态，后续接入真实设置控制。");
            return builder.ToString();
        }

        private void RefreshInventoryList()
        {
            if (inventoryListRoot == null)
            {
                return;
            }

            bool showInventoryList = currentTab == MapFunctionMenuTab.Inventory
                && panelRoot != null
                && panelRoot.activeSelf;
            inventoryListRoot.gameObject.SetActive(showInventoryList);
            ClearInventoryList();

            if (!showInventoryList)
            {
                return;
            }

            // 旧的道具列表已移除：背包统一由 InventoryPanelView 承载（网格 + 详情 + 使用/丢弃）。
            // 这里只留一个入口，避免两处都能用道具导致状态不同步。
            Button open = CreateButton(
                "OpenInventory",
                inventoryListRoot,
                "打开背包（6）",
                Vector2.zero,
                new Vector2(374f, ListRowHeight),
                new Vector2(0f, 1f));
            ApplyButton(open);
            open.onClick.AddListener(() => InventoryPanelView.Ensure().Open(sessionState));
        }

        private void ConfigureListButton(Button button, string title, string status, string detail, Sprite icon, bool positiveStatus)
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
            Text titleLabel = button.GetComponentInChildren<Text>(true);
            if (titleLabel != null)
            {
                titleLabel.text = title;
                titleLabel.alignment = TextAnchor.MiddleLeft;
                SetRect(titleLabel.rectTransform, new Vector2(46f, -5f), new Vector2(184f, 18f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(titleLabel, resolved, GameUiTextStyle.ButtonText, true);
            }

            CreateListIcon("ItemIcon", rect, icon == null ? resolved.inventoryIcon : icon, new Vector2(10f, -8f), new Vector2(28f, 28f), resolved.inverseText);

            Text statusText = CreateText("Status", rect, status, 14, FontStyle.Bold, TextAnchor.MiddleRight);
            SetRect(statusText.rectTransform, new Vector2(258f, -5f), new Vector2(96f, 18f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(statusText, resolved, GameUiTextStyle.SmallText, true);
            statusText.color = positiveStatus ? resolved.success : resolved.danger;

            Text detailText = CreateText("Detail", rect, detail, 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetRect(detailText.rectTransform, new Vector2(46f, -24f), new Vector2(308f, 16f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(detailText, resolved, GameUiTextStyle.SmallText, true);
        }

        private void RefreshDeckList()
        {
            if (deckListRoot == null)
            {
                return;
            }

            bool showDeckList = currentTab == MapFunctionMenuTab.Deck
                && panelRoot != null
                && panelRoot.activeSelf;
            deckListRoot.gameObject.SetActive(showDeckList);
            ClearDeckList();

            if (!showDeckList)
            {
                return;
            }

            IReadOnlyList<CardData> cards = sessionState == null || sessionState.deckState == null
                ? null
                : sessionState.deckState.masterDeck;
            if (cards == null || cards.Count == 0)
            {
                Text empty = CreateText("DeckEmpty", deckListRoot, "当前没有卡牌。", 16, FontStyle.Normal, TextAnchor.MiddleCenter);
                SetRect(empty.rectTransform, Vector2.zero, deckListRoot.sizeDelta, new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(empty, GameUiStyle.ResolveTheme(theme), GameUiTextStyle.Body);
                return;
            }

            int count = Mathf.Min(cards.Count, MaxVisibleListItems);
            for (int i = 0; i < count; i++)
            {
                CreateDeckCardPanel(cards[i], i);
            }

            if (cards.Count > count)
            {
                Text overflow = CreateText("DeckOverflow", deckListRoot, "还有 " + (cards.Count - count) + " 张卡牌未显示。", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
                SetRect(overflow.rectTransform, new Vector2(0f, -count * (ListRowHeight + ListRowSpacing)), new Vector2(374f, 24f), new Vector2(0f, 1f));
                GameUiStyle.ApplyPixelText(overflow, GameUiStyle.ResolveTheme(theme), GameUiTextStyle.SmallText);
            }
        }

        private void CreateDeckCardPanel(CardData card, int index)
        {
            GameObject row = new GameObject("DeckCard_" + index, typeof(RectTransform));
            RectTransform rect = row.transform as RectTransform;
            rect.SetParent(deckListRoot, false);
            SetRect(rect, new Vector2(0f, -index * (ListRowHeight + ListRowSpacing)), new Vector2(374f, ListRowHeight), new Vector2(0f, 1f));

            Image background = row.AddComponent<Image>();
            background.raycastTarget = false;
            PixelPanel panel = row.AddComponent<PixelPanel>();
            panel.background = background;
            panel.theme = theme;
            panel.variant = GameUiPanelVariant.Dark;
            panel.ApplyStyle();

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            CreateListIcon("CardIcon", rect, GetCardIcon(card, resolved), new Vector2(10f, -8f), new Vector2(28f, 28f), resolved.inverseText);

            string cardName = card == null || string.IsNullOrEmpty(card.displayName) ? "未知卡牌" : card.displayName;
            Text nameText = CreateText("Name", rect, cardName, 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(nameText.rectTransform, new Vector2(46f, -5f), new Vector2(170f, 18f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(nameText, resolved, GameUiTextStyle.ButtonText, true);

            Text costText = CreateText("Cost", rect, "费用 " + (card == null ? 0 : card.cost), 14, FontStyle.Bold, TextAnchor.MiddleRight);
            SetRect(costText.rectTransform, new Vector2(258f, -5f), new Vector2(96f, 18f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(costText, resolved, GameUiTextStyle.SmallText, true);
            costText.color = resolved.gold;

            Text detailText = CreateText("Detail", rect, BuildCardDetail(card), 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetRect(detailText.rectTransform, new Vector2(46f, -24f), new Vector2(308f, 16f), new Vector2(0f, 1f));
            GameUiStyle.ApplyPixelText(detailText, resolved, GameUiTextStyle.SmallText, true);
        }

        private void UseInventoryItem(ItemData item)
        {
            ResolveSessionState();
            if (item == null || sessionState == null)
            {
                inventoryFeedbackMessage = "道具数据不可用。";
                Refresh();
                return;
            }

            ItemUseResult result = itemEffectResolver.UseItem(item, sessionState);
            string itemName = string.IsNullOrEmpty(item.displayName) ? item.itemId : item.displayName;
            if (result.success)
            {
                inventoryFeedbackMessage = "已使用：" + itemName + (result.consumed ? "，已消耗。" : "。");
                if (hudView != null)
                {
                    hudView.Refresh();
                }
            }
            else
            {
                inventoryFeedbackMessage = "无法使用：" + (string.IsNullOrEmpty(result.message) ? itemName : result.message);
            }

            Refresh();
        }

        private Sprite GetInventoryItemIcon(ItemData item)
        {
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            if (item != null && item.icon != null)
            {
                return item.icon;
            }

            return resolved.inventoryIcon;
        }

        private static Sprite GetCardIcon(CardData card, UIThemeConfig resolved)
        {
            if (card != null)
            {
                if (card.icon != null)
                {
                    return card.icon;
                }

                if (card.cardSprite != null)
                {
                    return card.cardSprite;
                }
            }

            return resolved == null ? null : resolved.cardsIcon;
        }

        private static string BuildInventoryItemDetail(ItemData item)
        {
            if (item == null)
            {
                return "道具数据缺失";
            }

            string description = string.IsNullOrEmpty(item.description)
                ? GetTriggerLabel(item.triggerTiming)
                : item.description;
            return GetItemTypeLabel(item.itemType) + " · " + Truncate(description, 24);
        }

        private static string BuildCardDetail(CardData card)
        {
            if (card == null)
            {
                return "卡牌数据缺失";
            }

            string description = string.IsNullOrEmpty(card.description)
                ? GetRarityLabel(card.rarity)
                : card.description;
            return GetCardTypeLabel(card.cardType) + " · " + GetRarityLabel(card.rarity) + " · " + Truncate(description, 18);
        }

        private static bool CanUseItemOnMap(ItemData item)
        {
            return item != null
                && item.canUseInStageScreen
                && item.triggerTiming == ItemTriggerTiming.OnUse;
        }

        private static string GetInventoryItemStatus(ItemData item)
        {
            if (item == null)
            {
                return "不可用";
            }

            if (!CanUseItemOnMap(item))
            {
                return "地图不可用";
            }

            return item.consumedOnUse || item.itemType == ItemType.Consumable ? "使用" : "触发";
        }

        private void ClearInventoryList()
        {
            ClearList(inventoryListRoot);
        }

        private void ClearDeckList()
        {
            ClearList(deckListRoot);
        }

        private void ClearList(RectTransform root)
        {
            if (root == null)
            {
                return;
            }

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                child.SetParent(null, false);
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

        private void ApplyBodyLayout()
        {
            if (bodyText == null)
            {
                return;
            }

            RectTransform bodyRect = bodyText.rectTransform;
            if (currentTab == MapFunctionMenuTab.Inventory || currentTab == MapFunctionMenuTab.Deck)
            {
                SetRect(bodyRect, new Vector2(22f, -104f), new Vector2(386f, 58f), new Vector2(0f, 1f));
                return;
            }

            SetRect(bodyRect, new Vector2(22f, -104f), new Vector2(386f, 246f), new Vector2(0f, 1f));
        }

        private static void AppendSection(StringBuilder builder, string title)
        {
            builder.Append("<color=");
            builder.Append(HeaderColor);
            builder.Append(">■ ");
            builder.Append(title);
            builder.AppendLine("</color>");
        }

        private static void AppendRow(StringBuilder builder, string label, string value)
        {
            builder.Append("<color=");
            builder.Append(LabelColor);
            builder.Append(">");
            builder.Append(label);
            builder.Append("</color>  <color=");
            builder.Append(ValueColor);
            builder.Append(">");
            builder.Append(value);
            builder.AppendLine("</color>");
        }

        private static void AppendStatLine(StringBuilder builder, (string Label, object Value) first, (string Label, object Value) second, (string Label, object Value) third)
        {
            AppendStat(builder, first);
            builder.Append("    ");
            AppendStat(builder, second);
            builder.Append("    ");
            AppendStat(builder, third);
            builder.AppendLine();
        }

        private static void AppendStat(StringBuilder builder, (string Label, object Value) stat)
        {
            builder.Append("<color=");
            builder.Append(LabelColor);
            builder.Append(">");
            builder.Append(stat.Label);
            builder.Append("</color> <color=");
            builder.Append(ValueColor);
            builder.Append(">");
            builder.Append(stat.Value);
            builder.Append("</color>");
        }

        private static void AppendHint(StringBuilder builder, string value)
        {
            builder.Append("<color=");
            builder.Append(HintColor);
            builder.Append(">");
            builder.Append(value);
            builder.AppendLine("</color>");
        }

        private static void AppendSpacer(StringBuilder builder)
        {
            builder.AppendLine();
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

        private static string GetTriggerLabel(ItemTriggerTiming timing)
        {
            switch (timing)
            {
                case ItemTriggerTiming.OnAcquire:
                    return "获得时生效";
                case ItemTriggerTiming.OnStageStart:
                    return "阶段开始";
                case ItemTriggerTiming.OnBattleStart:
                    return "战斗开始";
                case ItemTriggerTiming.OnCardPlayed:
                    return "出牌时机";
                case ItemTriggerTiming.OnBossStart:
                    return "Boss 开始";
                case ItemTriggerTiming.OnStageEnd:
                    return "阶段结束";
                default:
                    return "主动使用";
            }
        }

        private static string GetCardTypeLabel(CardType type)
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

        private static string GetRarityLabel(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Uncommon:
                    return "进阶";
                case CardRarity.Rare:
                    return "稀有";
                default:
                    return "普通";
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

        private static Image CreateListIcon(string name, RectTransform parent, Sprite sprite, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
        {
            GameObject iconObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = iconObject.transform as RectTransform;
            rect.SetParent(parent, false);
            SetRect(rect, anchoredPosition, sizeDelta, new Vector2(0f, 1f));

            Image image = iconObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = sprite == null ? Color.clear : color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        public void ApplyStyle()
        {
            ResolveReferences();
            if (panelStyle != null)
            {
                panelStyle.applyOnAwake = false;
            }

            Image background = panelRoot == null ? null : panelRoot.GetComponent<Image>();
            if (background != null)
            {
                CampusJournalUi.ApplySurface(background, CampusJournalUi.Paper, true);
            }

            ApplyMenuText(titleText, currentTab == MapFunctionMenuTab.Status ? 26 : 22, true);
            ApplyMenuText(bodyText, 14, false);
            ApplyButton(statusTabButton);
            ApplyButton(inventoryTabButton);
            ApplyButton(deckTabButton);
            ApplyButton(settingsTabButton);
            ApplyButton(closeButton);
            ApplyTabSelection();
        }

        private static void ApplyMenuText(Text label, int fontSize, bool bold)
        {
            if (label != null)
            {
                label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                CampusJournalUi.ApplyLabel(label, fontSize, CampusJournalUi.Ink);
            }
        }

        private void ApplyButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            PixelButton legacy = button.GetComponent<PixelButton>();
            if (legacy != null)
            {
                legacy.applyOnAwake = false;
                legacy.enabled = false;
            }

            CampusJournalUi.ApplyButton(button, button == closeButton);
            ApplyMenuText(button.GetComponentInChildren<Text>(true), 16, false);
        }

        private void ApplyTabSelection()
        {
            SetSelected(statusTabButton, currentTab == MapFunctionMenuTab.Status);
            SetSelected(inventoryTabButton, currentTab == MapFunctionMenuTab.Inventory);
            SetSelected(deckTabButton, currentTab == MapFunctionMenuTab.Deck);
            SetSelected(settingsTabButton, currentTab == MapFunctionMenuTab.Settings);
        }

        private static void SetSelected(Button button, bool selected)
        {
            if (button != null)
            {
                CampusJournalUi.SetButtonState(button, selected);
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

            RectTransform panelRect = panelRoot == null ? null : panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            if (inventoryListRoot == null)
            {
                inventoryListRoot = FindChildRect(panelRect, "InventoryItemList");
            }

            if (deckListRoot == null)
            {
                deckListRoot = FindChildRect(panelRect, "DeckCardList");
            }

            bool canPatchExistingLayout = titleText != null && bodyText != null;
            if (canPatchExistingLayout && inventoryListRoot == null)
            {
                inventoryListRoot = CreateListRoot("InventoryItemList", panelRect, new Vector2(22f, -176f), new Vector2(386f, 170f));
                inventoryListRoot.gameObject.SetActive(false);
            }

            if (canPatchExistingLayout && deckListRoot == null)
            {
                deckListRoot = CreateListRoot("DeckCardList", panelRect, new Vector2(22f, -176f), new Vector2(386f, 170f));
                deckListRoot.gameObject.SetActive(false);
            }

            if (canPatchExistingLayout && inventoryListRoot != null)
            {
                SetRect(inventoryListRoot, new Vector2(22f, -176f), new Vector2(386f, 170f), new Vector2(0f, 1f));
            }

            if (canPatchExistingLayout && deckListRoot != null)
            {
                SetRect(deckListRoot, new Vector2(22f, -176f), new Vector2(386f, 170f), new Vector2(0f, 1f));
            }
        }

        private void ResolveSessionState()
        {
            if (sessionState == null && sceneTransitionController != null)
            {
                sessionState = sceneTransitionController.sessionState;
            }
        }

        private static string GetTitle(MapFunctionMenuTab tab)
        {
            switch (tab)
            {
                case MapFunctionMenuTab.Inventory:
                    return "背包";
                case MapFunctionMenuTab.Deck:
                    return "卡组";
                case MapFunctionMenuTab.Settings:
                    return "设置";
                default:
                    return "小满的状态";
            }
        }

        private static Text CreateText(string name, RectTransform parent, string value, int fontSize, FontStyle fontStyle, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = textObject.transform as RectTransform;
            rect.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.text = value;
            text.alignment = anchor;
            text.lineSpacing = 1.05f;
            text.raycastTarget = false;
            GameUiStyle.ApplyTextFromFontSpec(text, null, fontSize, fontStyle);
            // 面板会 SetActive 反复开关，PixelText.OnEnable 会把显式字号刷回样式字号。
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

            Text text = CreateText("Text", rect, label, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            PixelButton pixelButton = buttonObject.AddComponent<PixelButton>();
            pixelButton.background = image;
            pixelButton.labelText = text;
            pixelButton.theme = theme;
            pixelButton.ApplyStyle();
            return button;
        }

        private static RectTransform FindChildRect(RectTransform parent, string childName)
        {
            if (parent == null)
            {
                return null;
            }

            Transform child = parent.Find(childName);
            return child == null ? null : child as RectTransform;
        }

        private static RectTransform CreateListRoot(string name, RectTransform parent, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject listObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = listObject.transform as RectTransform;
            rect.SetParent(parent, false);
            SetRect(rect, anchoredPosition, sizeDelta, new Vector2(0f, 1f));
            return rect;
        }

        private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 anchor)
        {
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
