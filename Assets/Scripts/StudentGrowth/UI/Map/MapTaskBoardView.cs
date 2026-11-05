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
    /// 任务手账（2026-11-05，只读目标版）。
    /// 数据由 <see cref="TaskBoardService"/> 从阶段状态与结局资产派生；
    /// 本类只做页签过滤、列表选择与详情显示，不写状态、不发奖励。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapTaskBoardView : MonoBehaviour
    {
        private const float SheetLeft = 80f;
        private const float SheetTop = 40f;
        private const float SheetWidth = 1120f;
        private const float SheetHeight = 640f;
        private const float ListLeft = 28f;
        private const float ListTop = 152f;
        private const float ListWidth = 660f;
        private const float ListHeight = 448f;
        private const float RowHeight = 96f;
        private const float RowGap = 12f;
        private const int MaxVisibleRows = 4;
        private const float DetailLeft = 712f;
        private const float DetailWidth = 380f;
        private const float DetailHeight = 448f;
        private const int MaxRequirementRows = 4;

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

        public void Open()
        {
            SetVisible(true);
            Refresh();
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
            SetVisible(false);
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

            RectTransform backdrop = PrototypeUiKit.NewRect(root, "Backdrop");
            Stretch(backdrop);
            PrototypeUiKit.Fill(backdrop, new Color(
                PrototypeUiKit.Ink.r, PrototypeUiKit.Ink.g, PrototypeUiKit.Ink.b, 0.55f), true);

            sheetRoot = PrototypeUiKit.PaperBox(root, "TaskSheet",
                SheetLeft, SheetTop, SheetWidth, SheetHeight).rectTransform;

            titleText = Label(sheetRoot, "Title", 28f, 20f, 380f, 40f, "任务手账", 26, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;
            subtitleText = Label(sheetRoot, "Subtitle", 28f, 60f, 700f, 24f, string.Empty, 15, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);

            BuildSummary();
            BuildTabs();
            BuildList();
            BuildDetail();

            Label(sheetRoot, "Hint", 28f, 600f, 1000f, 24f,
                "只读目标 · 进度随阶段与属性实时更新 · 数据来自阶段状态与结局资产",
                14, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);

            closeButton = PrototypeUiKit.WoodButton(sheetRoot, "Close",
                1056f, 100f, 36f, 36f, "X", 16, Hide);

            ApplyTabVisual();
            Hide();
        }

        private void BuildSummary()
        {
            Image summary = PrototypeUiKit.WoodBox(sheetRoot, "Summary", 832f, 20f, 260f, 72f);
            RectTransform rect = summary.rectTransform;
            summaryLabelText = Label(rect, "Label", 12f, 8f, 140f, 22f,
                "已完成", 13, PrototypeUiKit.PaperHi, TextAnchor.MiddleLeft);
            summaryValueText = Label(rect, "Value", 140f, 6f, 108f, 28f,
                "0 / 0", 20, PrototypeUiKit.Paper, TextAnchor.MiddleRight);
            summaryValueText.fontStyle = FontStyle.Bold;

            Image track = PrototypeUiKit.Solid(rect, "Bar", 12f, 50f, 236f, 10f, PrototypeUiKit.Ink);
            PrototypeUiKit.AddOutline(track.rectTransform, PrototypeUiKit.Deep, 1f);
            summaryFillRect = PrototypeUiKit.Solid(track.rectTransform, "Fill",
                1f, 1f, 0f, 8f, PrototypeUiKit.Gold).rectTransform;
        }

        private void BuildTabs()
        {
            allTabButton = CreateTab("TabAll", 28f, "全部", TaskBoardFilter.All);
            stageTabButton = CreateTab("TabStage", 138f, "阶段", TaskBoardFilter.Stage);
            growthTabButton = CreateTab("TabGrowth", 248f, "成长", TaskBoardFilter.Growth);
        }

        private Button CreateTab(string name, float x, string text, TaskBoardFilter filter)
        {
            return PrototypeUiKit.WoodButton(sheetRoot, name, x, 100f, 100f, 36f,
                text, 16, () => SetFilter(filter));
        }

        private void BuildList()
        {
            listRoot = PrototypeUiKit.Place(sheetRoot, "TaskList", ListLeft, ListTop, ListWidth, ListHeight);
            emptyText = Label(listRoot, "Empty", 0f, 180f, ListWidth, 36f,
                "暂无任务", 18, PrototypeUiKit.WoodDark, TextAnchor.MiddleCenter);
            emptyText.gameObject.SetActive(false);
        }

        private void BuildDetail()
        {
            detailRoot = PrototypeUiKit.PaperBox(sheetRoot, "TaskDetail",
                DetailLeft, ListTop, DetailWidth, DetailHeight).rectTransform;

            detailKickerText = Label(detailRoot, "Kicker", 20f, 16f, 340f, 22f,
                "目标详情", 13, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            detailTitleText = Label(detailRoot, "Title", 20f, 40f, 340f, 56f,
                string.Empty, 22, PrototypeUiKit.Deep, TextAnchor.UpperLeft);
            detailTitleText.fontStyle = FontStyle.Bold;
            detailTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailStatusText = Label(detailRoot, "Status", 20f, 98f, 340f, 24f,
                string.Empty, 15, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
            detailStatusText.fontStyle = FontStyle.Bold;
            detailDescriptionText = Label(detailRoot, "Description", 20f, 126f, 340f, 60f,
                string.Empty, 15, PrototypeUiKit.WoodDark, TextAnchor.UpperLeft);
            detailDescriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform progressGroup = PrototypeUiKit.Place(detailRoot, "ProgressGroup",
                0f, 0f, DetailWidth, DetailHeight);
            detailProgressGroup = progressGroup.gameObject;
            detailProgressLabelText = Label(progressGroup, "ProgressLabel", 20f, 192f, 160f, 22f,
                "进度", 14, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            detailProgressValueText = Label(progressGroup, "ProgressValue", 180f, 192f, 180f, 22f,
                string.Empty, 14, PrototypeUiKit.Deep, TextAnchor.MiddleRight);
            detailProgressValueText.fontStyle = FontStyle.Bold;

            Image track = PrototypeUiKit.Solid(progressGroup, "Bar", 20f, 220f, 340f, 10f, PrototypeUiKit.Ink);
            PrototypeUiKit.AddOutline(track.rectTransform, PrototypeUiKit.Deep, 1f);
            detailFillRect = PrototypeUiKit.Solid(track.rectTransform, "Fill",
                1f, 1f, 0f, 8f, PrototypeUiKit.Gold).rectTransform;

            detailConditionTitleText = Label(detailRoot, "ConditionTitle", 20f, 238f, 340f, 22f,
                "达成条件", 14, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);

            for (int i = 0; i < MaxRequirementRows; i++)
            {
                RectTransform row = PrototypeUiKit.Place(detailRoot, "Requirement_" + i,
                    0f, 266f + i * 28f, DetailWidth, 24f);
                Text label = Label(row, "Label", 20f, 0f, 220f, 24f,
                    string.Empty, 14, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
                Text value = Label(row, "Value", 200f, 0f, 160f, 24f,
                    string.Empty, 14, PrototypeUiKit.Deep, TextAnchor.MiddleRight);
                value.fontStyle = FontStyle.Bold;
                row.gameObject.SetActive(false);
                requirementRows.Add(new RequirementRow { Root = row.gameObject, Label = label, Value = value });
            }

            detailSourceText = Label(detailRoot, "Source", 20f, 382f, 340f, 34f,
                string.Empty, 12, PrototypeUiKit.WoodDark, TextAnchor.UpperLeft);
            detailSourceText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailReasonText = Label(detailRoot, "Reason", 20f, 418f, 340f, 26f,
                string.Empty, 13, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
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
            string location = CompactLocation(locationName);
            subtitleText.text = string.IsNullOrEmpty(location)
                ? dayPeriod
                : string.IsNullOrEmpty(dayPeriod) ? location : dayPeriod + " · " + location;
        }

        private void RefreshSummary(List<TaskBoardEntry> filtered)
        {
            int completed = 0;
            for (int i = 0; i < filtered.Count; i++)
            {
                if (filtered[i].Status == TaskBoardStatus.Complete)
                {
                    completed++;
                }
            }

            summaryLabelText.text = currentFilter == TaskBoardFilter.All
                ? "已完成"
                : currentFilter == TaskBoardFilter.Stage ? "阶段完成" : "成长完成";
            summaryValueText.text = completed + " / " + filtered.Count;
            float ratio = filtered.Count == 0 ? 0f : (float)completed / filtered.Count;
            summaryFillRect.sizeDelta = new Vector2(234f * ratio, 8f);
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
                    PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            }
        }

        private TaskRow CreateTaskRow(TaskBoardEntry entry, int index)
        {
            float y = index * (RowHeight + RowGap);
            Image card = PrototypeUiKit.PaperBox(listRoot, "Task_" + index, 0f, y, ListWidth, RowHeight);
            card.color = Color.white;
            RectTransform rect = card.rectTransform;

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = PrototypeUiKit.Paper;
            colors.highlightedColor = PrototypeUiKit.PaperHi;
            colors.pressedColor = PrototypeUiKit.Tan;
            colors.selectedColor = PrototypeUiKit.Paper;
            colors.disabledColor = PrototypeUiKit.WoodDark;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            string taskId = entry.TaskId;
            button.onClick.AddListener(() => SelectTask(taskId));

            Image strip = PrototypeUiKit.Solid(rect, "Selected", 0f, 0f, 4f, RowHeight, PrototypeUiKit.Gold);
            strip.gameObject.SetActive(entry.TaskId == selectedTaskId);

            Color markColor = entry.Status == TaskBoardStatus.Locked
                ? PrototypeUiKit.Red
                : entry.Status == TaskBoardStatus.Complete ? PrototypeUiKit.Deep : PrototypeUiKit.Gold;
            Color markTextColor = entry.Status == TaskBoardStatus.Locked
                ? PrototypeUiKit.Paper
                : entry.Status == TaskBoardStatus.Complete ? PrototypeUiKit.Gold : PrototypeUiKit.Ink;
            Image mark = PrototypeUiKit.Solid(rect, "Mark", 14f, 12f, 22f, 22f, markColor);
            PrototypeUiKit.AddOutline(mark.rectTransform, PrototypeUiKit.Ink, 1f);
            Label(mark.rectTransform, "MarkText", 0f, 0f, 22f, 22f,
                entry.Status == TaskBoardStatus.Locked ? "锁" : entry.Status == TaskBoardStatus.Complete ? "完" : "进",
                12, markTextColor, TextAnchor.MiddleCenter);

            Text title = Label(rect, "Title", 48f, 10f, 420f, 28f,
                Truncate(entry.Title, 22), 18, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;

            Text status = Label(rect, "Status", ListWidth - 12f - 160f, 10f, 160f, 26f,
                StatusLabel(entry.Status), 14, StatusColor(entry.Status), TextAnchor.MiddleRight);
            status.fontStyle = FontStyle.Bold;

            Text description = Label(rect, "Description", 48f, 42f, 596f, 22f,
                Truncate(entry.Description, 40), 14, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);

            Image track = PrototypeUiKit.Solid(rect, "Bar", 48f, 74f, 300f, 8f, PrototypeUiKit.Ink);
            PrototypeUiKit.AddOutline(track.rectTransform, PrototypeUiKit.Deep, 1f);
            float ratio = entry.MaxProgress <= 0 ? 0f : Mathf.Clamp01((float)entry.Progress / entry.MaxProgress);
            PrototypeUiKit.Solid(track.rectTransform, "Fill", 1f, 1f,
                298f * ratio, 6f, entry.Status == TaskBoardStatus.Locked ? PrototypeUiKit.Tan : PrototypeUiKit.Gold);

            Label(rect, "Progress", 356f, 68f, 286f, 18f,
                Truncate(entry.ProgressText, 20), 13, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);

            return new TaskRow
            {
                Root = rect,
                TaskId = entry.TaskId,
                SelectedStrip = strip.gameObject
            };
        }

        private void ClearTaskRows()
        {
            for (int i = 0; i < taskRows.Count; i++)
            {
                if (taskRows[i].Root != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(taskRows[i].Root.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(taskRows[i].Root.gameObject);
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
                    taskRows[i].SelectedStrip.SetActive(taskRows[i].TaskId == taskId);
                }
            }

            RefreshDetail(FindEntry(taskId));
        }

        private void RefreshDetail(TaskBoardEntry entry)
        {
            if (entry == null)
            {
                ShowEmptyDetail();
                return;
            }

            detailKickerText.text = "目标详情";
            detailTitleText.text = entry.Title;
            detailStatusText.text = StatusLabel(entry.Status);
            detailStatusText.color = StatusColor(entry.Status);
            detailDescriptionText.text = entry.Description;
            detailProgressGroup.SetActive(true);
            detailProgressLabelText.text = "进度";
            detailProgressValueText.text = entry.ProgressText;

            float ratio = entry.MaxProgress <= 0 ? 0f : Mathf.Clamp01((float)entry.Progress / entry.MaxProgress);
            detailFillRect.sizeDelta = new Vector2(338f * ratio, 8f);
            Image detailFill = detailFillRect.GetComponent<Image>();
            if (detailFill != null)
            {
                detailFill.color = entry.Status == TaskBoardStatus.Locked
                    ? PrototypeUiKit.Tan
                    : PrototypeUiKit.Gold;
            }

            bool hasRequirements = entry.Requirements.Count > 0;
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
                row.Value.color = requirement.Met ? PrototypeUiKit.Deep : PrototypeUiKit.Red;
            }

            detailSourceText.text = entry.SourceText;
            detailReasonText.text = entry.ReasonText;
            detailReasonText.color = entry.Status == TaskBoardStatus.Locked
                ? PrototypeUiKit.Red
                : PrototypeUiKit.WoodDark;
        }

        private void ShowEmptyDetail()
        {
            detailKickerText.text = "目标详情";
            detailTitleText.text = "暂无任务";
            detailStatusText.text = string.Empty;
            detailDescriptionText.text = "当前没有可显示的目标。";
            detailProgressGroup.SetActive(false);
            detailConditionTitleText.gameObject.SetActive(false);
            for (int i = 0; i < requirementRows.Count; i++)
            {
                requirementRows[i].Root.SetActive(false);
            }

            detailSourceText.text = string.Empty;
            detailReasonText.text = "进入阶段或达成结局条件后，这里会自动出现目标。";
            detailReasonText.color = PrototypeUiKit.WoodDark;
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
            if (button == null)
            {
                return;
            }

            PixelButton pixel = button.GetComponent<PixelButton>();
            if (pixel == null)
            {
                return;
            }

            pixel.solidNormal = selected ? PrototypeUiKit.Paper : PrototypeUiKit.Wood;
            pixel.solidHover = selected ? PrototypeUiKit.PaperHi : PrototypeUiKit.Tan;
            if (pixel.labelText != null)
            {
                pixel.labelText.color = selected ? PrototypeUiKit.Deep : PrototypeUiKit.Paper;
            }

            pixel.RefreshSelectionVisual();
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

        private void SetVisible(bool visible)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
        }

        private static string StatusLabel(TaskBoardStatus status)
        {
            switch (status)
            {
                case TaskBoardStatus.Locked:
                    return "未解锁";
                case TaskBoardStatus.Complete:
                    return "已完成";
                default:
                    return "进行中";
            }
        }

        private static Color StatusColor(TaskBoardStatus status)
        {
            switch (status)
            {
                case TaskBoardStatus.Locked:
                    return PrototypeUiKit.Red;
                case TaskBoardStatus.Complete:
                    return PrototypeUiKit.WoodDark;
                default:
                    return PrototypeUiKit.Deep;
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
            return PrototypeUiKit.Label(parent, name, x, y, width, height, value, fontSize, color, anchor);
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
            public RectTransform Root;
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
