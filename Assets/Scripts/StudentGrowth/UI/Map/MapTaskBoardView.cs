using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public enum TaskBoardFilter
    {
        All,
        Stage,
        Growth
    }

    /// <summary>
    /// 随身手账：墨绿索引和一页笔记。
    /// 数据由 <see cref="TaskBoardService"/> 从阶段状态与结局资产派生；
    /// 保留既有日程与周四计划入口，翻页本身不改变进度。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapTaskBoardView : MonoBehaviour
    {
        private const float SheetWidth = 1120f;
        private const float SheetHeight = 640f;
        private const float ListLeft = 28f;
        private const float ListTop = 152f;
        private const float ListWidth = 408f;
        private const float ListHeight = 448f;
        private const float RowHeight = 92f;
        private const float RowGap = 6f;
        private const int MaxVisibleRows = 4;
        private const float DetailLeft = 460f;
        private const float DetailWidth = 632f;
        private const float DetailInset = 32f;
        private const float DetailContentWidth = 568f;
        private const float DetailHeight = 490f;
        private const float DetailTop = 84f;
        private GameObject weekStrip;
        private readonly Image[] weekMarks = new Image[5];
        private readonly Text[] weekDays = new Text[5];
        private Text pageNumber;
        private Image keepsake;
        private const int MaxRequirementRows = 4;
        private const string CampusCalendarId = "campus_week_v2_calendar";

        public GameSessionState sessionState;
        public string locationName;
        public GameObject panelRoot;
        public RectTransform sheetRoot;
        public Text titleText;
        public Text subtitleText;
        public Text summaryLabelText;
        public Text summaryValueText;
        public RectTransform summaryFillRect;
        public Button allTabButton;
        public Button stageTabButton;
        public Button growthTabButton;
        public Button closeButton;
        public RectTransform listRoot;
        public RectTransform detailRoot;
        public Text emptyText;
        public Text detailKickerText;
        public Text detailTitleText;
        public Text detailStatusText;
        public Text detailDescriptionText;
        public GameObject detailProgressGroup;
        public Text detailProgressLabelText;
        public Text detailProgressValueText;
        public RectTransform detailFillRect;
        public Text detailConditionTitleText;
        public Text detailSourceText;
        public Text detailReasonText;

        private readonly List<TaskBoardEntry> entries = new List<TaskBoardEntry>();
        private readonly List<TaskRow> taskRows = new List<TaskRow>();
        private readonly List<RequirementRow> requirementRows = new List<RequirementRow>();
        private IReadOnlyList<EndingData> endingOptions;
        private TaskBoardFilter currentFilter = TaskBoardFilter.All;
        private string selectedTaskId;
        private CampusJournalModal modal;
        private Button opener;
        private GameObject campusShortcutRoot;
        private Text campusShortcutStatus;
        private Button campusShortcutButton;
        private Text campusShortcutCaption;
        private GameObject fridayPlanRoot;
        private Button planBoard, planRest, planErase;

        public void Configure(GameSessionState state, string location, IReadOnlyList<EndingData> endings)
        {
            sessionState = state;
            locationName = location;
            endingOptions = endings;
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Refresh();
            }
        }

        internal bool IsOpen => modal != null && modal.IsOpen && isActiveAndEnabled;

        public void SetOpener(Button button)
        {
            if (opener == button) return;
            var oldHud = opener ? opener.GetComponentInParent<PrototypeMapHudView>(true) : null;
            if (oldHud && oldHud.Journal == this) oldHud.Journal = null;
            opener = button;
            var hud = button ? button.GetComponentInParent<PrototypeMapHudView>(true) : null;
            if (hud) hud.Journal = this;
        }

        public void Open()
        {
            OpenFrom(opener);
        }

        public void OpenFrom(Button returnButton)
        {
            Button activeTab = GetActiveTab();
            if (modal != null && modal.TryOpen(activeTab, returnButton))
            {
                Refresh();
            }
        }

        public void Toggle()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Hide();
                return;
            }

            Open();
        }

        public void Hide()
        {
            if (modal != null)
            {
                modal.Close();
            }
        }

        public void BuildDefaultLayout(RectTransform parent)
        {
            if (parent == null || panelRoot != null)
            {
                return;
            }

            RectTransform root = transform as RectTransform;
            if (root == null)
            {
                root = gameObject.GetComponent<RectTransform>();
            }

            if (root == null)
            {
                return;
            }

            root.SetParent(parent, false);
            Stretch(root);
            panelRoot = gameObject;

            modal = CampusJournalModal.Build(root, "TaskSheet", new Vector2(SheetWidth, SheetHeight));
            sheetRoot = modal.Sheet;
            // A single bound spread: cloth cover on the left, one unboxed page on the right.
            sheetRoot.GetComponent<Image>().color = MapStudyInk.Paper;
            MapStudyInk.Seam(sheetRoot);
            root.Find("Backdrop").GetComponent<Image>().color = new Color32(24, 20, 17, 162);
            PrototypeUiKit.Solid(sheetRoot, "IndexCloth", 0, 0, 448, SheetHeight, MapStudyInk.Dark);
            PrototypeUiKit.Solid(sheetRoot, "Fold", 448, 0, 7, SheetHeight, new Color32(214, 207, 183, 255));
            PrototypeUiKit.Solid(sheetRoot, "Crease", 455, 0, 2, SheetHeight, MapStudyInk.Line);
            for (int i = 0; i < 7; i++)
            {
                float y = 56 + i * 88;
                PrototypeUiKit.Solid(sheetRoot, "Eyelet" + i, 458, y - 3, 10, 10, MapStudyInk.Pen);
                PrototypeUiKit.Solid(sheetRoot, "Loop" + i, 435, y, 30, 4, MapStudyInk.Brass);
            }
            PrototypeUiKit.Solid(sheetRoot, "Bookmark", 374, 0, 22, 60, MapStudyInk.Brass);
            PrototypeUiKit.Solid(sheetRoot, "TailLeft", 374, 60, 7, 5, MapStudyInk.Brass);
            PrototypeUiKit.Solid(sheetRoot, "TailRight", 389, 60, 7, 5, MapStudyInk.Brass);

            titleText = Label(sheetRoot, "Title", 36, 18, 302, 42, "随身手账", 28,
                MapStudyInk.Paper, TextAnchor.MiddleLeft);
            subtitleText = Label(sheetRoot, "Subtitle", 36, 62, 380, 28, string.Empty,
                16, MapStudyInk.Chalk, TextAnchor.MiddleLeft);
            pageNumber = Label(sheetRoot, "Folio", DetailLeft + DetailInset, 29, 370, 36, "",
                16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            closeButton = CampusJournalUi.Button(sheetRoot, "Close", 934, 24, 126, 42, "返回地图", Hide);
            MapStudyInk.Style(closeButton, false);
            PrototypeUiKit.Solid(sheetRoot, "TopRule", DetailLeft + DetailInset, 80,
                DetailContentWidth, 2, MapStudyInk.Dark);

            BuildSummary();
            BuildTabs();
            BuildList();
            BuildDetail();
            Label(sheetRoot, "Hint", DetailLeft + DetailInset, 589, DetailContentWidth, 26,
                "方向键翻看    ·    回车选中    ·    Esc 合上", 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            ApplyTabVisual();
            Hide();
        }

        private void BuildSummary()
        {
            var rect = PrototypeUiKit.Place(sheetRoot, "Summary", ListLeft, 568, ListWidth, 54);
            summaryLabelText = Label(rect, "Label", 8, 6, 200, 28, "已完成", 16,
                MapStudyInk.Chalk, TextAnchor.MiddleLeft);
            summaryValueText = Label(rect, "Value", 208, 6, 188, 28, "", 18,
                MapStudyInk.Paper, TextAnchor.MiddleRight);
            summaryFillRect = ThinTrack(rect, 8, 39, 388, MapStudyInk.Pen, MapStudyInk.Brass);

            // A small, non-interactive weekday bookmark. Only shown when the index has room.
            var week = PrototypeUiKit.Place(sheetRoot, "SchoolWeek", ListLeft + 8, 484, 388, 60);
            weekStrip = week.gameObject;
            PrototypeUiKit.Solid(week, "Thread", 0, 44, 388, 1, MapStudyInk.Pen);
            for (int i = 0; i < weekDays.Length; i++)
            {
                float x = i * 80;
                weekDays[i] = Label(week, "Day" + i, x, 0, 68, 36, "周" + "一二三四五"[i],
                    16, MapStudyInk.Chalk, TextAnchor.MiddleCenter);
                weekMarks[i] = PrototypeUiKit.Solid(week, "DayMark" + i, x + 8, 42, 52, 4, MapStudyInk.Brass);
            }
            weekStrip.SetActive(false);
        }

        private static RectTransform ThinTrack(RectTransform parent, float x, float y, float width, Color track, Color fill)
        {
            RectTransform root = PrototypeUiKit.Solid(parent, "ProgressTrack", x, y, width, 4, track).rectTransform;
            return PrototypeUiKit.Solid(root, "Fill", 2, 0, 0, 4, fill).rectTransform;
        }

        private void BuildTabs()
        {
            allTabButton = CreateTab("TabAll", 28, "全部", TaskBoardFilter.All);
            stageTabButton = CreateTab("TabStage", 166, "这段日子", TaskBoardFilter.Stage);
            growthTabButton = CreateTab("TabGrowth", 304, "我的成长", TaskBoardFilter.Growth);
        }

        private Button CreateTab(string name, float x, string text, TaskBoardFilter filter)
        {
            var button = CampusJournalUi.Button(sheetRoot, name, x, 98, 128, 40, text, () => SetFilter(filter));
            PrototypeUiKit.Solid((RectTransform)button.transform, "ActiveLeaf", 8, 37, 112, 3, MapStudyInk.Brass);
            return button;
        }

        private void BuildList()
        {
            listRoot = PrototypeUiKit.Place(sheetRoot, "TaskList", ListLeft, ListTop, ListWidth, ListHeight);
            emptyText = Label(listRoot, "Empty", 0f, 180f, ListWidth, 36f,
                "这页还空着", 18, MapStudyInk.Chalk, TextAnchor.MiddleCenter);
            emptyText.gameObject.SetActive(false);
        }

        private void BuildDetail()
        {
            detailRoot = PrototypeUiKit.Place(sheetRoot, "TaskDetail", DetailLeft, DetailTop, DetailWidth, DetailHeight);
            PrototypeUiKit.Solid(detailRoot, "TitleRule", DetailInset, 114, DetailContentWidth, 1, MapStudyInk.Line);
            PrototypeUiKit.Solid(detailRoot, "FooterRule", DetailInset, 378, DetailContentWidth, 1, MapStudyInk.Line);
            keepsake = PrototypeUiKit.Solid(detailRoot, "DeskStamp", 474, 18, 126, 66, Color.white);
            keepsake.preserveAspect = true;
            keepsake.enabled = false;

            detailKickerText = Label(detailRoot, "Kicker", DetailInset, 13, 406, 24,
                "今天", 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            detailTitleText = Label(detailRoot, "Title", DetailInset, 39, DetailContentWidth, 44,
                string.Empty, 24, MapStudyInk.Dark, TextAnchor.MiddleLeft);
            detailTitleText.resizeTextForBestFit = true;
            detailTitleText.resizeTextMinSize = 16;
            detailTitleText.resizeTextMaxSize = 24;
            detailTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailStatusText = Label(detailRoot, "Status", DetailInset, 83, DetailContentWidth, 26,
                string.Empty, 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            detailDescriptionText = Label(detailRoot, "Description", DetailInset, 126, DetailContentWidth, 66,
                string.Empty, 18, MapStudyInk.Dark, TextAnchor.UpperLeft);
            detailDescriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform progressGroup = PrototypeUiKit.Place(detailRoot, "ProgressGroup",
                0, 0, DetailWidth, DetailHeight);
            detailProgressGroup = progressGroup.gameObject;
            detailProgressLabelText = Label(progressGroup, "ProgressLabel", DetailInset, 196, 132, 24,
                "进度", 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            detailProgressValueText = Label(progressGroup, "ProgressValue", 170, 196, 430, 24,
                string.Empty, 16, MapStudyInk.Dark, TextAnchor.MiddleRight);
            detailFillRect = ThinTrack(progressGroup, DetailInset, 226, DetailContentWidth,
                MapStudyInk.Line, MapStudyInk.Pen);

            detailConditionTitleText = Label(detailRoot, "ConditionTitle", DetailInset, 238f, DetailContentWidth, 22f,
                "达成条件", 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);

            for (int i = 0; i < MaxRequirementRows; i++)
            {
                RectTransform row = PrototypeUiKit.Place(detailRoot, "Requirement_" + i,
                    0f, 266f + i * 28f, DetailWidth, 24f);
                Text label = Label(row, "Label", DetailInset, 0f, 320f, 24f,
                    string.Empty, 16, MapStudyInk.Dark, TextAnchor.MiddleLeft);
                Text value = Label(row, "Value", 400f, 0f, 200f, 24f,
                    string.Empty, 16, MapStudyInk.Dark, TextAnchor.MiddleRight);
                PrototypeUiKit.Solid(row, "Rule", DetailInset, 25, DetailContentWidth, 1, MapStudyInk.Line);
                row.gameObject.SetActive(false);
                requirementRows.Add(new RequirementRow { Root = row.gameObject, Label = label, Value = value });
            }

            detailSourceText = Label(detailRoot, "Source", DetailInset, 390, DetailContentWidth, 46,
                string.Empty, 16, MapStudyInk.Pen, TextAnchor.UpperLeft);
            detailSourceText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailSourceText.resizeTextForBestFit = true;
            detailSourceText.resizeTextMinSize = 14;
            detailSourceText.resizeTextMaxSize = 16;
            detailReasonText = Label(detailRoot, "Reason", DetailInset, 437, DetailContentWidth, 50,
                string.Empty, 16, MapStudyInk.Dark, TextAnchor.UpperLeft);
            detailReasonText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // The campus calendar has no legacy requirement rows. Use that space without covering its diary note.
            RectTransform shortcut = PrototypeUiKit.Place(detailRoot, "CampusWeekShortcut", DetailInset, 243f, DetailContentWidth, 120f);
            campusShortcutRoot = shortcut.gameObject;
            Label(shortcut, "Heading", 0, 0, DetailContentWidth, 24, "在这里", 16,
                MapStudyInk.Pen, TextAnchor.MiddleLeft);
            campusShortcutStatus = Label(shortcut, "Availability", 0, 28, DetailContentWidth, 43, string.Empty, 16,
                MapStudyInk.Dark, TextAnchor.UpperLeft);
            campusShortcutStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            campusShortcutButton = CampusJournalUi.Button(shortcut, "CampusWeekOpenLocalSchedule", 0f, 76f, 240f, 42f,
                string.Empty, OpenCampusShortcut, wooden: true);
            MapStudyInk.Style(campusShortcutButton, true, true);
            campusShortcutCaption = campusShortcutButton.transform.Find("Label").GetComponent<Text>();
            campusShortcutRoot.SetActive(false);
            RectTransform plan = PrototypeUiKit.Place(detailRoot, "FridayPencilNote", DetailInset, 248f, DetailContentWidth, 120f);
            fridayPlanRoot = plan.gameObject;
            Label(plan, "Note", 0f, 0f, DetailContentWidth, 26f, "铅笔记下 · 周四内随时能改", 16, MapStudyInk.Pen, TextAnchor.MiddleLeft);
            planBoard = CampusJournalUi.Button(plan, "PlanBoard", 0f, 42f, 201f, 44f, "去黑板复盘", () => WritePlan(CampusWeekFridayPlan.Choice.Board));
            planRest = CampusJournalUi.Button(plan, "PlanRest", 211f, 42f, 184f, 44f, "回家先休息", () => WritePlan(CampusWeekFridayPlan.Choice.Rest));
            planErase = CampusJournalUi.Button(plan, "PlanErase", 405f, 42f, 138f, 44f, "擦掉计划", () => WritePlan(CampusWeekFridayPlan.Choice.None));
            MapStudyInk.Style(planBoard, false);
            MapStudyInk.Style(planRest, false);
            MapStudyInk.Style(planErase, false);
            fridayPlanRoot.SetActive(false);
        }

        // The four summer leaves are optional notes. Only the pencils on the first leaf
        // write anything; neither browsing nor hiding a wish settles an appointment.
        private Button[] summerWishes;
        private Button nextLeaf;
        private int summerLeaf;

        private void BuildSummerControls()
        {
            summerWishes = new Button[SummerStory.WishNotes.Count];
            for (int i = 0; i < summerWishes.Length; i++)
            {
                int index = i;
                var b = CampusJournalUi.Button(detailRoot, "SummerWish" + i, DetailInset + 192f * i,
                    322, 182, 44, SummerStory.WishNotes[i], () => MarkWish(index));
                PrototypeUiKit.Solid((RectTransform)b.transform, "Strike", 20, 22, 142, 2, MapStudyInk.Pen);
                summerWishes[i] = b;
            }
            nextLeaf = CampusJournalUi.Button(detailRoot, "SummerLeaf", 414, 38, 186, 44,
                "接着翻", () =>
                {
                    if (!IsOpen || !SummerHomeOpening.IsActive(sessionState)) return;
                    summerLeaf++;
                    ShowSummerLeaf(FindEntry(selectedTaskId));
                });
            MapStudyInk.Style(nextLeaf, false);
        }

        private void MarkWish(int index)
        {
            if (!IsOpen || selectedTaskId != "summer_today" || !SummerHomeOpening.IsActive(sessionState)
                || !ReferenceEquals(sessionState, GameBootstrapper.SharedSession)
                || AudioSettingsController.DisplayTransitionBlocked || SceneTransitionManager.HasActiveTransition) return;
            SummerStory.ToggleJournalWish(sessionState, index);
            Refresh();
            summerWishes[index].Select();
            GameApplicationRuntime.Instance?.RequestCampusCheckpoint(sessionState);
        }

        private void ShowSummerLeaf(TaskBoardEntry entry)
        {
            bool summer = entry != null && SummerHomeOpening.IsActive(sessionState);
            if (summer && summerWishes == null) BuildSummerControls();
            if (summerWishes == null) return;
            bool wish = summer && entry.TaskId == "summer_today";
            for (int i = 0; i < summerWishes.Length; i++)
            {
                Button b = summerWishes[i];
                b.gameObject.SetActive(wish);
                if (!wish) continue;
                bool crossed = (sessionState.summerStory.journalStruckWishes & (1 << i)) != 0;
                b.transform.Find("Strike").gameObject.SetActive(crossed);
                MapStudyInk.Style(b, false, !crossed);
            }
            if (!summer) { nextLeaf.gameObject.SetActive(false); return; }

            // Let the active font measure wrapped Chinese. Never silently cut away an older memory.
            float height = wish ? 184f : 236f;
            var box = detailDescriptionText.rectTransform;
            box.sizeDelta = new Vector2(DetailContentWidth, height);
            string body = entry.Description;
            detailDescriptionText.text = body;
            if (detailDescriptionText.preferredHeight <= height) { nextLeaf.gameObject.SetActive(false); return; }
            var leaves = new List<string>();
            string page = "";
            foreach (string line in body.Split('\n'))
            {
                string candidate = page.Length == 0 ? line : page + "\n" + line;
                detailDescriptionText.text = candidate;
                if (page.Length > 0 && detailDescriptionText.preferredHeight > height)
                {
                    leaves.Add(page);
                    page = line;
                }
                else page = candidate;
            }
            leaves.Add(page);
            summerLeaf %= leaves.Count;
            detailDescriptionText.text = leaves[summerLeaf];
            nextLeaf.transform.Find("Label").GetComponent<Text>().text =
                (summerLeaf + 1 == leaves.Count ? "翻回开头" : "接着翻") + "  " + (summerLeaf + 1) + "/" + leaves.Count;
            nextLeaf.gameObject.SetActive(leaves.Count > 1);
        }

        private void WritePlan(CampusWeekFridayPlan.Choice pick)
        {
            if (modal == null || !modal.IsOpen || selectedTaskId != CampusWeekFridayPlan.Id
                || !ReferenceEquals(sessionState, GameBootstrapper.SharedSession)
                || AudioSettingsController.DisplayTransitionBlocked || SceneTransitionManager.HasActiveTransition
                || !CampusWeekFridayPlan.TryWrite(sessionState,pick)) return;
            Refresh();
            var focus=pick==CampusWeekFridayPlan.Choice.Board ? planRest : planBoard;
            if (focus != null && focus.isActiveAndEnabled) focus.Select();
            GameApplicationRuntime.Instance?.RequestCampusCheckpoint(sessionState);
        }

        private void RefreshPlan(string taskId)
        {
            if (fridayPlanRoot == null) return;
            bool visible=taskId==CampusWeekFridayPlan.Id && CampusWeekFridayPlan.CanWrite(sessionState);
            fridayPlanRoot.SetActive(visible);
            if (!visible) return;
            var chosen=CampusWeekFridayPlan.Written(sessionState);
            planBoard.interactable=chosen!=CampusWeekFridayPlan.Choice.Board;
            planRest.interactable=chosen!=CampusWeekFridayPlan.Choice.Rest;
            planErase.interactable=chosen!=CampusWeekFridayPlan.Choice.None;
        }

        private void Refresh()
        {
            if (panelRoot == null)
            {
                return;
            }

            RefreshSubtitle();
            entries.Clear();
            entries.AddRange(TaskBoardService.Build(sessionState, endingOptions));

            List<TaskBoardEntry> filtered = FilteredEntries();
            if (string.IsNullOrEmpty(selectedTaskId) || !ContainsTask(filtered, selectedTaskId))
            {
                selectedTaskId = filtered.Count > 0 ? filtered[0].TaskId : null;
            }

            RefreshSummary(filtered);
            RefreshRows(filtered);
            RefreshDetail(FindEntry(selectedTaskId));
            ApplyTabVisual();
            WireNavigation();
        }

        private void RefreshSubtitle()
        {
            if (subtitleText == null)
            {
                return;
            }

            TimeActionState time = sessionState == null ? null : sessionState.timeActionState;
            string dayPeriod = time == null
                ? string.Empty
                : "第 " + time.currentDay + " 天 · " + TimeActionRules.GetPeriodDisplayName(time.currentPeriod);
            if (CampusWeekV2.IsActive(sessionState))
                dayPeriod = CampusWeekV2.Weekday(sessionState) + " · " + CampusWeekV2.PhaseName(sessionState);
            if (SummerHomeOpening.IsActive(sessionState)) dayPeriod = SummerStory.TimeLabel(sessionState);
            string location = CompactLocation(locationName);
            subtitleText.text = string.IsNullOrEmpty(location)
                ? dayPeriod
                : string.IsNullOrEmpty(dayPeriod) ? location : dayPeriod + " · " + location;
        }

        private void RefreshSummary(List<TaskBoardEntry> filtered)
        {
            int completed = 0, counted=0;
            for (int i = 0; i < filtered.Count; i++)
            {
                if (filtered[i].OptionalNote) continue;
                counted++;
                if (filtered[i].Status == TaskBoardStatus.Complete)
                {
                    completed++;
                }
            }

            summaryLabelText.text = currentFilter == TaskBoardFilter.All
                ? "已完成"
                : currentFilter == TaskBoardFilter.Stage ? "阶段完成" : "成长完成";
            if (counted==0 && filtered.Count>0) {
                summaryLabelText.text="生活记事"; summaryValueText.text=filtered.Count+" 页";
            } else summaryValueText.text = completed + " / " + counted;
            summaryFillRect.parent.gameObject.SetActive(counted > 0);
            CampusJournalUi.SetProgress(summaryFillRect, completed, counted);
            bool thisWeek = filtered.Count < MaxVisibleRows && CampusWeekV2.IsActive(sessionState);
            weekStrip.SetActive(thisWeek);
            if (thisWeek)
            {
                int today = CampusWeekV2.Day(sessionState);
                for (int i = 0; i < weekDays.Length; i++)
                {
                    weekMarks[i].enabled = i + 1 == today;
                    weekDays[i].color = i + 1 == today ? MapStudyInk.Brass : MapStudyInk.Chalk;
                }
            }
        }

        private void RefreshRows(List<TaskBoardEntry> filtered)
        {
            ClearTaskRows();
            emptyText.gameObject.SetActive(filtered.Count == 0);

            int count = Mathf.Min(filtered.Count, MaxVisibleRows);
            for (int i = 0; i < count; i++)
            {
                taskRows.Add(CreateTaskRow(filtered[i], i));
            }

            if (filtered.Count > count)
            {
                Label(listRoot, "Overflow", 0f, count * (RowHeight + RowGap), ListWidth, 24f,
                    "还有 " + (filtered.Count - count) + " 项未显示", 13,
                    MapStudyInk.Chalk, TextAnchor.MiddleLeft);
            }
        }

        private TaskRow CreateTaskRow(TaskBoardEntry entry, int index)
        {
            float y = index * (RowHeight + RowGap);
            RectTransform rect = PrototypeUiKit.Place(listRoot, "Task_" + index, 0f, y, ListWidth, RowHeight);
            Button button = CampusJournalUi.Button(rect);
            string taskId = entry.TaskId;
            button.onClick.AddListener(() => SelectTask(taskId));

            bool selected = entry.TaskId == selectedTaskId;
            MapStudyInk.Style(button, true, selected);
            Image strip = PrototypeUiKit.Solid(rect, "Selected", 0, 3, 4, RowHeight - 5, MapStudyInk.Brass);
            strip.gameObject.SetActive(selected);
            Color accent = entry.Status == TaskBoardStatus.Locked ? (Color)new Color32(244, 176, 134, 255)
                : entry.Status == TaskBoardStatus.Complete ? MapStudyInk.Mint : MapStudyInk.Brass;
            Label(rect, "Mark", 9, 8, 34, 28, (index + 1).ToString("00"), 16,
                accent, TextAnchor.MiddleCenter);
            bool today = entry.TaskId == CampusCalendarId && entry.OptionalNote;
            Label(rect, "Title", 50, today ? 14 : 6, 276, 30, Truncate(entry.Title, 15), 18,
                MapStudyInk.Paper, TextAnchor.MiddleLeft);
            Label(rect, "Status", ListWidth - 77, 8, 65, 26,
                EntryLabel(entry), 16, accent, TextAnchor.MiddleRight);
            string preview = entry.Description;
            int stop = preview?.IndexOf('。') ?? -1;
            if (SummerHomeOpening.IsActive(sessionState) && preview != null)
            {
                int lineEnd = preview.IndexOf('\n');
                if (lineEnd >= 0) preview = preview.Substring(0, lineEnd);
            }
            if (today && stop >= 0) preview = preview.Substring(0, stop + 1);
            Label(rect, "Description", 50, today ? 48 : 36, 346, 24,
                Truncate(preview, 21), 16, MapStudyInk.Chalk, TextAnchor.MiddleLeft);
            if (!entry.OptionalNote)
            {
                var track = ThinTrack(rect, 50, 72, 110, MapStudyInk.Pen, accent);
                CampusJournalUi.SetProgress(track, entry.Progress, entry.MaxProgress);
            }
            if (!today)
                Label(rect, "Progress", entry.OptionalNote ? 50 : 175, 62, entry.OptionalNote ? 346 : 220, 24,
                    Truncate(entry.ProgressText, entry.OptionalNote ? 21 : 13), 16,
                    MapStudyInk.Mint, TextAnchor.MiddleLeft);

            return new TaskRow
            {
                Button = button,
                TaskId = entry.TaskId,
                SelectedStrip = strip.gameObject
            };
        }

        private void ClearTaskRows()
        {
            for (int i = 0; i < taskRows.Count; i++)
            {
                if (taskRows[i].Button != null)
                {
                    GameObject row = taskRows[i].Button.gameObject;
                    row.SetActive(false);
                    if (Application.isPlaying)
                    {
                        Destroy(row);
                    }
                    else
                    {
                        DestroyImmediate(row);
                    }
                }
            }

            taskRows.Clear();
            for (int i = listRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = listRoot.GetChild(i);
                if (child != null && child.name == "Overflow")
                {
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
        }

        private void SelectTask(string taskId)
        {
            selectedTaskId = taskId;
            for (int i = 0; i < taskRows.Count; i++)
            {
                if (taskRows[i].SelectedStrip != null)
                {
                    bool selected = taskRows[i].TaskId == taskId;
                    taskRows[i].SelectedStrip.SetActive(selected);
                    MapStudyInk.Style(taskRows[i].Button, true, selected);
                }
            }

            RefreshDetail(FindEntry(taskId));
            WireNavigation();
        }

        private static string EntryLabel(TaskBoardEntry entry)
        {
            if (entry.TaskId == "summer_explore") return "见闻";
            if (entry.TaskId == "summer_people") return "相识";
            if (entry.TaskId == "summer_memory") return "随笔";
            if (entry.TaskId == "summer_today" || (entry.TaskId == CampusCalendarId && entry.OptionalNote)) return "今天";
            return StatusLabel(entry.Status);
        }

        // Use the actual state of the objects at school, not a reward sticker from a future branch.
        private void ShowPage(TaskBoardEntry entry)
        {
            int index = taskRows.FindIndex(row => row.TaskId == entry.TaskId);
            pageNumber.text = index < 0 ? "随身手账" : "第 " + (index + 1) + " 页    /    共 " + taskRows.Count + " 页";
            string asset = null;
            if (entry.TaskId == CampusCalendarId || entry.TaskId == CampusWeekFridayPlan.PeerId)
                asset = CampusWeekMapProps.Notebook(sessionState);
            else if (entry.TaskId == CampusWeekFridayPlan.Id)
                asset = CampusWeekMapProps.Art + "board_slip";
            else if (entry.TaskId == CampusWeekFridayPlan.DiscoveriesId &&
                (sessionState.HasStoryFlag(CampusWeekBookShelf.Paired) || sessionState.HasStoryFlag(CampusWeekBookShelf.Explained)))
                asset = CampusWeekMapProps.Sleeve(sessionState);
            keepsake.sprite = asset == null ? null : Resources.Load<Sprite>(asset);
            keepsake.enabled = keepsake.sprite != null;
            if (keepsake.enabled)
            {
                Vector2 size = keepsake.sprite.rect.size;
                float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(126f / size.x, 66f / size.y)));
                keepsake.rectTransform.sizeDelta = size * scale;
                keepsake.rectTransform.anchoredPosition = new Vector2(600 - size.x * scale, -18f);
            }
            detailTitleText.rectTransform.sizeDelta = new Vector2(keepsake.enabled ? 426 : DetailContentWidth, 44);
        }

        private void RefreshDetail(TaskBoardEntry entry)
        {
            if (entry == null)
            {
                ShowEmptyDetail();
                return;
            }

            ShowPage(entry);
            detailKickerText.text = entry.TaskId == CampusCalendarId ? "今天的发现"
                : entry.Category == TaskBoardCategory.Stage ? "这段日子" : "我的成长";
            detailTitleText.text = entry.Title;
            detailStatusText.text = entry.OptionalNote ? entry.ProgressText : StatusLabel(entry.Status);
            detailStatusText.color = StatusColor(entry.Status);
            detailDescriptionText.text = entry.Description;
            // Summer pages have no school requirement rows; use the space for the player's own memories.
            var size = detailDescriptionText.rectTransform.sizeDelta;
            size.y = SummerHomeOpening.IsActive(sessionState) ? 236f : 66f;
            detailDescriptionText.rectTransform.sizeDelta = size;
            detailProgressGroup.SetActive(!entry.OptionalNote);
            detailProgressLabelText.text = "进度";
            detailFillRect.parent.gameObject.SetActive(!entry.OptionalNote);
            detailProgressValueText.text = entry.ProgressText;

            CampusJournalUi.SetProgress(detailFillRect, entry.Progress, entry.MaxProgress);
            Image detailFill = detailFillRect.GetComponent<Image>();
            if (detailFill != null)
            {
                detailFill.color = entry.Status == TaskBoardStatus.Locked
                    ? MapStudyInk.Brass
                    : MapStudyInk.Pen;
            }

            bool hasRequirements = entry.Requirements.Count > 0;
            detailConditionTitleText.text=entry.OptionalNote?"留下的细节":"达成条件";
            detailConditionTitleText.gameObject.SetActive(hasRequirements);
            for (int i = 0; i < requirementRows.Count; i++)
            {
                RequirementRow row = requirementRows[i];
                bool active = hasRequirements && i < entry.Requirements.Count;
                row.Root.SetActive(active);
                if (!active)
                {
                    continue;
                }

                TaskBoardRequirement requirement = entry.Requirements[i];
                row.Label.text = requirement.Label;
                row.Value.text = FormatRequirement(requirement);
                row.Value.color = requirement.Met ? MapStudyInk.Dark : CampusJournalUi.Theme.danger;
            }

            // The calendar's prefix and spaced slash force Unity to wrap the entire
            // Chinese sentence onto a second line. Keep the schedule verbatim, minus that label.
            const string prefix = "一周安排  /  ";
            string source = entry.SourceText;
            if (entry.TaskId == CampusCalendarId && source != null && source.StartsWith(prefix, System.StringComparison.Ordinal))
                source = source.Substring(prefix.Length);
            detailSourceText.text = source;
            detailReasonText.text = entry.ReasonText;
            detailReasonText.color = entry.Status == TaskBoardStatus.Locked
                ? CampusJournalUi.Theme.danger
                : MapStudyInk.Pen;
            RefreshCampusShortcut(entry.TaskId);
            RefreshPlan(entry.TaskId);
            summerLeaf = 0;
            ShowSummerLeaf(entry);
        }

        private void RefreshCampusShortcut(string taskId)
        {
            if (campusShortcutRoot == null) return;
            bool visible = taskId == CampusCalendarId && CampusWeekV2.IsActive(sessionState)
                && sessionState.HasStoryFlag(CampusWeekV2.Prologue) && !CampusWeekV2.IsComplete(sessionState);
            campusShortcutRoot.SetActive(visible);
            if (!visible) return;

            DescribeCampusShortcut(out string status, out string action);
            // Keep genuine unlocked shortcuts. Otherwise show the local object or consequence,
            // not an unrelated instruction to seek out the teacher on every campus day.
            if (action==null && TaskBoardService.SchoolStart(sessionState) &&
                (gameObject.scene.name=="SchoolMapScene" || gameObject.scene.name=="SchoolYardRoom" ||
                 CampusSchoolWalk.IsAnnex(sessionState,gameObject.scene.name)))
                status=TaskBoardService.CampusLead(sessionState,gameObject.scene.name).nearby;
            campusShortcutStatus.text = status;
            campusShortcutButton.gameObject.SetActive(action != null);
            if (action != null) campusShortcutCaption.text = action + " ›";
        }

        // This view only describes shortcuts at the current physical location. It grants neither discovery
        // nor rewards, and does not calculate costs or apply activities.
        private void DescribeCampusShortcut(out string status, out string action)
        {
            DescribeLocalShortcut(out status, out action);
            if (action != null || !TaskBoardService.SchoolStart(sessionState) ||
                !CampusWeekV2.IsFreeBlock(sessionState) || gameObject.scene.path == CampusYardLink.Yard) return;
            // Only open this room's existing schedule. Never teleport, mark it discovered or
            // spend time here. The Wednesday yard keeps its special return-only calendar.
            if (gameObject.scene.name != "HomeStudyRoomScene" || CampusWeekV2.Moment(sessionState) != TimePeriod.Evening)
                status = TaskBoardService.CampusLead(sessionState,gameObject.scene.name).nearby;
            action = "打开日程";
        }

        private void DescribeLocalShortcut(out string status, out string action)
        {
            action = null;
            var s = sessionState;
            int day = CampusWeekV2.Day(s);
            TimePeriod period = CampusWeekV2.Moment(s);
            bool free = CampusWeekV2.IsFreeBlock(s);
            switch (gameObject.scene.name)
            {
                case "SchoolMapScene" when day == 5:
                    if (!s.HasStoryFlag(CampusWeekV2.QuizSettled))
                        status = "黑板复盘 · 先参加课堂小测。";
                    else if (s.HasStoryFlag(CampusWeekDeck.AftermathDone))
                        status = "黑板复盘 · 已完成。";
                    else if (!free || period != TimePeriod.Afternoon)
                        status = "黑板复盘 · 仅周五放学时可用。";
                    else if (!s.HasStoryFlag("campus_week_v2_found_board"))
                        status = "尚未发现复盘点。先走到教室黑板旁，按 E 查看。";
                    else
                    {
                        bool spring = s.HasStoryFlag(CampusWeekIdentity.SchoolStart);
                        status = spring ? "看便签不耗时，留下整理才会进入晚间。" : "黑板已发现。进入放学日程查看可选的复盘做法。";
                        action = spring ? "看看便签" : "去确认黑板复盘";
                    }
                    return;
                case "SchoolMapScene":
                    if (s.HasStoryFlag("campus_week_v2_teacher"))
                        status = "张老师答疑 · 本周已完成。";
                    else if (!free || period != TimePeriod.Afternoon || (day != 1 && day != 4))
                        status = "张老师答疑 · 周一或周四放学，在教室讲桌旁。";
                    else if (!s.HasStoryFlag("campus_week_v2_found_teacher"))
                        status = "尚未发现讲桌答疑。走近讲桌，按 E 和张老师说话。";
                    else
                    {
                        bool spring = s.HasStoryFlag(CampusWeekIdentity.SchoolStart);
                        status = spring ? "复盘到晚间。先查看不会耽误约定。" : "讲桌已发现。答疑用 1 次自由行动，确认前可取消。";
                        action = spring ? "查看复盘" : "去确认讲桌答疑";
                    }
                    return;
                case "HomeStudyRoomScene":
                    if (!free || period != TimePeriod.Evening)
                        status = "书桌习题 · 周一至周四晚间可做。";
                    else if (!s.HasStoryFlag("campus_week_v2_found_desk"))
                        status = "尚未发现习题。走近书房的书桌，按 E 查看。";
                    else
                    {
                        status = CampusWeekEconomy.OwnsWorkbook(s)
                            ? "书桌已发现。带了练习册，可在日程选择普通习题或分题练习。"
                            : "书桌已发现。普通习题可选；分题练习需要练习册。";
                        action = "去确认书桌练习";
                    }
                    return;
                default:
                    status = "先走到教室讲桌、黑板或家中书桌并按 E 查看；发现后可在原地点从手账打开日程。";
                    return;
            }
        }

        private void OpenCampusShortcut()
        {
            var s = sessionState;
            if (modal == null || !modal.IsOpen || selectedTaskId != CampusCalendarId
                || !CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekV2.Prologue)
                || !CampusWeekV2.IsFreeBlock(s) || s.BattleFlow.BlocksSave
                || !ReferenceEquals(s, GameBootstrapper.SharedSession)
                || AudioSettingsController.DisplayTransitionBlocked || SceneTransitionManager.HasActiveTransition)
                return;

            DescribeCampusShortcut(out _, out string action);
            if (action == null) { RefreshCampusShortcut(selectedTaskId); return; }

            foreach (BattleMapBridge bridge in Object.FindObjectsByType<BattleMapBridge>())
            {
                if (bridge.gameObject.scene != gameObject.scene) continue;
                // The modal relinquishes its own input reservation before the ordinary schedule checks its gate.
                // No route call, movement or reward takes place from the journal itself.
                modal.SwitchTo(_ => bridge.OpenCampusWeekAction());
                return;
            }
        }

        private void ShowEmptyDetail()
        {
            RefreshCampusShortcut(null);
            RefreshPlan(null);
            ShowSummerLeaf(null);
            keepsake.enabled = false;
            pageNumber.text = "随身手账";
            detailKickerText.text = "留白";
            detailTitleText.text = "还没有写下什么";
            detailStatusText.text = string.Empty;
            detailDescriptionText.text = "在学校和家里走走，遇到的事会留在这里。";
            detailProgressGroup.SetActive(false);
            detailConditionTitleText.gameObject.SetActive(false);
            for (int i = 0; i < requirementRows.Count; i++)
            {
                requirementRows[i].Root.SetActive(false);
            }

            detailSourceText.text = string.Empty;
            detailReasonText.text = "翻回「全部」看看今天的安排。";
            detailReasonText.color = MapStudyInk.Pen;
        }

        private void SetFilter(TaskBoardFilter filter)
        {
            currentFilter = filter;
            selectedTaskId = null;
            Refresh();
        }

        private void ApplyTabVisual()
        {
            ApplyTab(allTabButton, currentFilter == TaskBoardFilter.All);
            ApplyTab(stageTabButton, currentFilter == TaskBoardFilter.Stage);
            ApplyTab(growthTabButton, currentFilter == TaskBoardFilter.Growth);
        }

        private static void ApplyTab(Button button, bool selected)
        {
            if (button != null)
            {
                MapStudyInk.Style(button, true, selected);
                button.transform.Find("ActiveLeaf").gameObject.SetActive(selected);
            }
        }

        private Button GetActiveTab()
        {
            switch (currentFilter)
            {
                case TaskBoardFilter.Stage: return stageTabButton;
                case TaskBoardFilter.Growth: return growthTabButton;
                default: return allTabButton;
            }
        }

        private void WireNavigation()
        {
            Button first = taskRows.Count > 0 ? taskRows[0].Button : closeButton;
            Button last = taskRows.Count > 0 ? taskRows[taskRows.Count - 1].Button : GetActiveTab();
            Navigate(allTabButton, closeButton, stageTabButton, null, first);
            Navigate(stageTabButton, allTabButton, growthTabButton, null, first);
            Navigate(growthTabButton, stageTabButton, closeButton, null, first);
            Navigate(closeButton, growthTabButton, allTabButton, last, first == closeButton ? null : first);

            for (int i = 0; i < taskRows.Count; i++)
            {
                Button previous = i == 0 ? GetActiveTab() : taskRows[i - 1].Button;
                Button next = i + 1 == taskRows.Count ? closeButton : taskRows[i + 1].Button;
                var row=taskRows[i];
                bool write=row.TaskId==selectedTaskId && fridayPlanRoot!=null && fridayPlanRoot.activeSelf;
                bool shortcut = row.TaskId == selectedTaskId && campusShortcutButton != null
                    && campusShortcutRoot.activeSelf && campusShortcutButton.gameObject.activeSelf;
                Button detail = write ? (planBoard.interactable ? planBoard : planRest)
                    : shortcut ? campusShortcutButton : null;
                if (row.TaskId == selectedTaskId && summerWishes != null && SummerHomeOpening.IsActive(sessionState))
                {
                    var picks = new List<Button>(4);
                    if (nextLeaf.gameObject.activeSelf) picks.Add(nextLeaf);
                    foreach (var wish in summerWishes) if (wish.gameObject.activeSelf) picks.Add(wish);
                    if (picks.Count > 0)
                    {
                        detail = picks[0];
                        for (int j = 0; j < picks.Count; j++)
                            Navigate(picks[j], j == 0 ? row.Button : picks[j-1],
                                j + 1 < picks.Count ? picks[j+1] : null, row.Button, closeButton);
                    }
                }
                if (shortcut) Navigate(campusShortcutButton, row.Button, null, row.Button, closeButton);
                Navigate(row.Button, null, detail, previous, next);
                if(write) {
                    var picks=new List<Button>(3);
                    foreach(var b in new[]{planBoard,planRest,planErase}) if(b.interactable) picks.Add(b);
                    for(int j=0;j<picks.Count;j++) Navigate(picks[j],j==0?row.Button:picks[j-1],
                        j+1==picks.Count?null:picks[j+1],row.Button,closeButton);
                }
            }
        }

        private static void Navigate(Button button, Button left, Button right, Button up, Button down)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnUp = up,
                selectOnDown = down
            };
        }

        private List<TaskBoardEntry> FilteredEntries()
        {
            List<TaskBoardEntry> filtered = new List<TaskBoardEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                TaskBoardEntry entry = entries[i];
                if (currentFilter == TaskBoardFilter.All
                    || currentFilter == TaskBoardFilter.Stage && entry.Category == TaskBoardCategory.Stage
                    || currentFilter == TaskBoardFilter.Growth && entry.Category == TaskBoardCategory.Growth)
                {
                    filtered.Add(entry);
                }
            }

            return filtered;
        }

        private TaskBoardEntry FindEntry(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
            {
                return null;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].TaskId == taskId)
                {
                    return entries[i];
                }
            }

            return null;
        }

        private static bool ContainsTask(List<TaskBoardEntry> list, string taskId)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].TaskId == taskId)
                {
                    return true;
                }
            }

            return false;
        }

        private static string StatusLabel(TaskBoardStatus status)
        {
            switch (status)
            {
                case TaskBoardStatus.Locked:
                    return "未解锁";
                case TaskBoardStatus.Complete:
                    return "已完成";
                case TaskBoardStatus.Noted:
                    return "记事";
                default:
                    return "进行中";
            }
        }

        private static Color StatusColor(TaskBoardStatus status)
        {
            switch (status)
            {
                case TaskBoardStatus.Locked:
                    return CampusJournalUi.Theme.danger;
                case TaskBoardStatus.Complete:
                    return MapStudyInk.Pen;
                default:
                    return MapStudyInk.Dark;
            }
        }

        private static string FormatRequirement(TaskBoardRequirement requirement)
        {
            if (!string.IsNullOrEmpty(requirement.Display))
            {
                return requirement.Display;
            }

            switch (requirement.Comparison)
            {
                case ComparisonType.LessOrEqual:
                    return requirement.Current + " ≤ " + requirement.Target;
                case ComparisonType.Equal:
                    return requirement.Current + " = " + requirement.Target;
                case ComparisonType.NotEqual:
                    return requirement.Current + " ≠ " + requirement.Target;
                default:
                    return requirement.Current + " / " + requirement.Target;
            }
        }

        private static string CompactLocation(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            int cut = value.IndexOf('｜');
            if (cut < 0)
            {
                cut = value.IndexOf('|');
            }

            string result = (cut > 0 ? value.Substring(0, cut) : value).Trim();
            return result.Length > 10 ? result.Substring(0, 10) : result;
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            {
                return value;
            }

            return value.Substring(0, Mathf.Max(0, maxLength - 1)) + "…";
        }

        private static Text Label(RectTransform parent, string name, float x, float y, float width, float height,
            string value, int fontSize, Color color, TextAnchor anchor)
        {
            return CampusJournalUi.Label(parent, name, x, y, width, height, value, fontSize, color, anchor);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private sealed class TaskRow
        {
            public Button Button;
            public string TaskId;
            public GameObject SelectedStrip;
        }

        private sealed class RequirementRow
        {
            public GameObject Root;
            public Text Label;
            public Text Value;
        }
    }
}
