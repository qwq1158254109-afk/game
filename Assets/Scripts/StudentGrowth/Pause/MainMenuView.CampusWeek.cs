using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed partial class MainMenuView
    {
        public event Action WeekMenuRequested, WeekContinueRequested, WeekLoadRequested, WeekBackRequested;
        public event Action<string> WeekStartRequested;
        private RectTransform weekPanel, nameSheet, archiveSheet;
        private InputField weekName;
        private Text weekFeedback, archiveFeedback;
        private string weekSaveNotice;
        private const string InvalidWeekName = "请写下 1–12 个可见字符，不要使用换行或尖括号。";
        private Button weekEntry, weekContinue, weekStart, weekLoad, moreSaves;
        private CanvasGroup weekMainActions;
        private static readonly Color SignInk = new Color32(73, 46, 35, 255);
        private static readonly Color SignAccent = new Color32(146, 66, 43, 255);
        private static readonly Color SignRule = new Color32(199, 149, 102, 255);

        private void EnsureWeekEntry()
        {
            if (weekEntry != null || startButton == null) return;
            var bar = (RectTransform)startButton.transform.parent;
            var font = startButton.GetComponentInChildren<Text>().font;
            ApplyMainMenuPresentation(bar, font);
            EnsureTitleCamera();
            bool deskCover = BuildDeskCover(font, bar);
            if (!deskCover)
            {
                weekEntry = MakeAction(bar, font, 28, 64, 450, 84, "开始《盛夏》  ›", () => WeekMenuRequested?.Invoke(), true);
                weekEntry.name = "CampusWeekEntry";
                weekMainActions = bar.GetComponent<CanvasGroup>();
                if (weekMainActions == null) weekMainActions = bar.gameObject.AddComponent<CanvasGroup>();
            }

            // Make use of the empty left side of the approved desk, without covering the three cards.
            weekPanel = MenuUi.Panel("CampusWeekSetup", (RectTransform)transform,
                new Color(0.15f, 0.08f, 0.05f, deskCover ? .10f : .78f));
            weekPanel.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            var layout = PrototypeUiKit.NewRect(weekPanel, "DeskNameLayout");
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(.5f, .5f);
            layout.sizeDelta = new Vector2(RefW, RefH);
            layout.anchoredPosition = Vector2.zero;
            float x = deskCover ? 90 : 570;
            Block(layout, "PaperShadow", x + 10, 332, 780, 444, new Color32(30, 15, 10, 128));
            Block(layout, "PaperEdge", x, 318, 780, 450, new Color32(166, 114, 71, 255));
            var card = MenuUi.Card(layout, "CampusWeekCard", x, 318, 780, 444);
            card.GetComponent<Image>().color = new Color32(255, 242, 211, 255);
            Block(card, "TopRule", 0, 0, 780, 8, SignAccent);
            Block(card, "PaperTape", 315, -14, 150, 38, new Color32(234, 196, 131, 211));
            Block(card, "HeaderRule", 44, 105, 692, 2, SignRule);
            // A tiny pixel blossom in the same pink as the tree outside the window.
            Color petals = new Color32(202, 106, 83, 255);
            Block(card, "Petals", 52, 49, 22, 38, petals);
            Block(card, "Petals", 44, 57, 38, 22, petals);
            Block(card, "Pollen", 58, 63, 10, 10, CoverGold);

            nameSheet = PrototypeUiKit.Place(card, "NameSheet", 0, 0, 780, 444);
            WeekLabel(nameSheet, font, 98, 39, 428, 56, 30, "盛夏 · 写下你的名字");
            moreSaves = WeekButton(nameSheet, font, 540, 34, 202, 68, "CampusWeekArchives", "更多存档  ›",
                () => { Sfx.Ui.Open(); SetArchiveOpen(true); }, link: true);
            WeekLabel(nameSheet, font, 49, 152, 112, 88, 35, "姓名");
            var frame = MenuUi.Card(nameSheet, "CampusWeekPlayerName", 170, 150, 564, 94);
            frame.GetComponent<Image>().color = new Color32(255, 252, 234, 255);
            Block(frame, "InkLine", 0, 90, 564, 4, SignAccent);
            weekName = frame.gameObject.AddComponent<InputField>();
            var text = WeekLabel(frame, font, 14, 0, 536, 90, 40, "");
            var placeholder = WeekLabel(frame, font, 14, 0, 536, 90, 31, "在这里写下你的名字");
            placeholder.color = new Color32(138, 103, 78, 255);
            weekName.targetGraphic = frame.GetComponent<Image>();
            weekName.textComponent = text;
            weekName.placeholder = placeholder;
            weekName.lineType = InputField.LineType.SingleLine;
            // TryName counts visible characters, not UTF-16 code units.
            weekName.characterLimit = 128;
            weekName.customCaretColor = true;
            weekName.caretColor = SignAccent;
            weekName.caretWidth = 3;
            weekName.selectionColor = new Color32(209, 144, 80, 76);
            weekFeedback = WeekLabel(nameSheet, font, 48, 247, 686, 66, 23, "");
            weekName.onValueChanged.AddListener(value =>
            {
                if (weekFeedback.text == InvalidWeekName && CampusWeekIdentity.TryName(value, out _))
                    ShowNameHint(weekSaveNotice);
            });
            // A focus change must not start a run. Only a true submit (including Enter) may confirm.
            weekName.onSubmit.AddListener(_ => ConfirmName());
            weekName.onEndEdit.AddListener(_ =>
            {
                if (weekName.wasCanceled && nameSheet.gameObject.activeInHierarchy) BackFromSheet();
            });
            var back = WeekButton(nameSheet, font, 42, 330, 210, 78, "CampusWeekBack", "‹  返回", BackFromSheet, link: true);
            weekStart = WeekButton(nameSheet, font, 421, 330, 313, 78, "CampusWeekStart", "确认名字  →", ConfirmName, primary: true);
            CoverNav(weekStart, weekName, back);
            CoverNav(back, weekStart, moreSaves);
            CoverNav(moreSaves, back, weekName);

            archiveSheet = PrototypeUiKit.Place(card, "ArchiveSheet", 0, 0, 780, 444);
            WeekLabel(archiveSheet, font, 98, 39, 428, 56, 30, "存档与旧章");
            WeekButton(archiveSheet, font, 530, 34, 216, 68, "CampusWeekArchiveBack", "‹  返回名签", BackFromSheet, link: true);
            archiveFeedback = WeekLabel(archiveSheet, font, 45, 116, 690, 86, 23, "");
            weekContinue = WeekButton(archiveSheet, font, 45, 221, 333, 76, "CampusWeekContinue",
                "继续最新故事", () => { Sfx.Ui.Confirm(); WeekContinueRequested?.Invoke(); });
            weekLoad = WeekButton(archiveSheet, font, 402, 221, 333, 76, "CampusWeekLoad",
                "读取故事存档", () => { Sfx.Ui.Open(); WeekLoadRequested?.Invoke(); });
            if (deskCover)
            {
                WeekButton(archiveSheet, font, 45, 322, 333, 76, "TitleClassicStart", "新开经典小学章",
                    () => { Sfx.Ui.Confirm(); HideWeek(); StartRequested?.Invoke(); });
                WeekButton(archiveSheet, font, 402, 322, 333, 76, "TitleClassicLoad", "读取经典存档",
                    () => { Sfx.Ui.Open(); HideWeek(); LoadRequested?.Invoke(); });
            }
            weekPanel.gameObject.SetActive(false);
        }

        // MainMenuScene is an overlay-only scene. Render only the clear pass on its target display,
        // never introduce a second listener or a camera that survives the trip to school.
        private void EnsureTitleCamera()
        {
            if (!Application.isPlaying || gameObject.scene.path != GameApplicationRuntime.MainMenuPath) return;
            int display = GetComponent<Canvas>().targetDisplay;
            foreach (var current in Camera.allCameras)
                if (current.targetDisplay == display && current.targetTexture == null) return;
            var camera = new GameObject("TitleBackdropCamera").AddComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.targetDisplay = display;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CoverInk;
            camera.cullingMask = 0;
            camera.orthographic = true;
            camera.depth = -100;
            camera.useOcclusionCulling = false;
            camera.allowHDR = camera.allowMSAA = false;
        }

        private static Text WeekLabel(RectTransform parent, Font font, float x, float y, float w, float h, int size, string value)
        {
            var label = MenuUi.Label(parent, font, x, y, w, h, size);
            label.supportRichText = false;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = SignInk;
            label.text = value;
            return label;
        }

        private Button WeekButton(RectTransform parent, Font font, float x, float y, float w, float h,
            string id, string caption, Action action, bool primary = false, bool link = false)
        {
            if (primary) Block(parent, "ButtonEdge", x, y + 5, w, h, new Color32(91, 46, 31, 255));
            var rect = MenuUi.Card(parent, id, x, y, w, h);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = primary ? SignAccent : link ? Color.clear : new Color32(239, 208, 159, 255);
            colors.highlightedColor = colors.selectedColor = primary ? new Color32(172, 85, 51, 255) : new Color32(235, 193, 136, 255);
            colors.pressedColor = primary ? SignInk : SignRule;
            colors.disabledColor = primary ? new Color32(141, 125, 111, 255) : new Color32(221, 210, 192, 255);
            colors.fadeDuration = .06f;
            button.colors = colors;
            var label = WeekLabel(rect, font, 0, 0, w, h, primary ? 32 : link ? 25 : 27, caption);
            label.alignment = TextAnchor.MiddleCenter;
            label.color = primary ? CoverPaper : SignInk;
            button.onClick.AddListener(() => { if (button.isActiveAndEnabled && button.IsInteractable()) action(); });
            var cancel = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
            cancel.callback.AddListener(_ => BackFromSheet());
            rect.gameObject.AddComponent<EventTrigger>().triggers.Add(cancel);
            return button;
        }

        private void ShowNameHint(string message)
        {
            weekFeedback.text = message;
            weekFeedback.color = message == InvalidWeekName ? SignAccent : PrototypeUiKit.WoodDark;
        }

        private void ConfirmName()
        {
            if (!weekStart.isActiveAndEnabled || !weekStart.IsInteractable()) return;
            if (!CampusWeekIdentity.TryName(weekName.text, out string name))
            {
                ShowNameHint(InvalidWeekName);
                Sfx.Ui.Error();
                weekName.Select();
                weekName.ActivateInputField();
                return;
            }
            Sfx.Ui.Confirm();
            WeekStartRequested?.Invoke(name);
        }

        private void BackFromSheet()
        {
            if (!weekPanel.gameObject.activeInHierarchy) return;
            Sfx.Ui.Back();
            if (archiveSheet.gameObject.activeSelf) SetArchiveOpen(false);
            else WeekBackRequested?.Invoke();
        }

        private void SetArchiveOpen(bool open)
        {
            nameSheet.gameObject.SetActive(!open);
            archiveSheet.gameObject.SetActive(open);
            if (open) (weekContinue.interactable ? weekContinue : weekLoad).Select();
            else if (weekStart.interactable)
            {
                weekName.Select();
                weekName.ActivateInputField();
            }
            else moreSaves.Select();
        }

        public void ShowWeek(SaveSlotSummary latest, string notice, bool canStart, bool needsManualSave)
        {
            EnsureWeekEntry();
            if (weekPanel == null) return;
            weekMainActions.interactable = weekMainActions.blocksRaycasts = false;
            weekMainActions.alpha = 0;
            weekPanel.gameObject.SetActive(true);
            weekPanel.SetAsLastSibling();
            string progress = latest == null ? "暂无可继续的故事存档。" : "最近：" + latest.CampusPlayerName + " · "
                + (latest.OrdinaryAutumnDay>0?"六年级秋 · 第 "+latest.OrdinaryAutumnDay+" 天 "+GrowthSchoolAfternoon.Clock(latest.OrdinaryAutumnMinute):latest.IsSummerOpening ? "盛夏" : latest.CampusWeekCompleted ? "首周完成" : "第 " + latest.Day + " 天");
            archiveFeedback.text = progress + "\n" + (notice ?? "经典小学章另存；盛夏与旧首周保留在故事存档里。");
            weekSaveNotice = !canStart ? "故事存档已满，请从「更多存档」继续或读取。"
                : needsManualSave ? "自动存档已占用，本次请在暂停菜单手动保存。"
                : notice ?? "名字可以写 1–12 个字。";
            ShowNameHint(weekSaveNotice);
            weekName.interactable = weekStart.interactable = canStart;
            weekContinue.interactable = latest != null;
            SetArchiveOpen(false);
        }

        public void HideWeek()
        {
            if (weekPanel == null) return;
            weekPanel.gameObject.SetActive(false);
            weekMainActions.alpha = 1;
            weekMainActions.interactable = weekMainActions.blocksRaycasts = true;
            weekEntry.Select();
        }
    }
}
