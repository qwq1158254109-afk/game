using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace StudentGrowth
{
    // One local palette for the map and its pocket journal. Leave the project-wide
    // theme, PixelText, EventSystem focus tint and input ownership untouched.
    internal static class MapStudyInk
    {
        public static readonly Color Dark = new Color32(54, 46, 41, 255);
        public static readonly Color Glass = new Color32(42, 36, 32, 232);
        public static readonly Color Paper = new Color32(246, 237, 219, 255);
        public static readonly Color Brass = new Color32(205, 171, 108, 255);
        public static readonly Color Mint = new Color32(209, 185, 156, 255);
        public static readonly Color Chalk = new Color32(229, 213, 190, 255);
        public static readonly Color Pen = new Color32(102, 82, 70, 255);
        public static readonly Color Line = new Color32(204, 190, 164, 255);

        // Keep the theme's top seam, but replace four heavy bevels with a single hairline.
        public static void Seam(RectTransform rect)
        {
            var seam = rect.Find("BorderTop") as RectTransform;
            if (seam != null) seam.sizeDelta = new Vector2(0f, 1f);
            foreach (var name in new[] { "BorderLeft", "BorderBottom", "BorderRight" })
            {
                Transform edge = rect.Find(name);
                if (edge != null) edge.gameObject.SetActive(false);
            }
        }

        public static void Style(Button button, bool night, bool chosen = false)
        {
            Seam((RectTransform)button.transform);
            button.image.color = night ? (Color)new Color32(111, 83, 66, 255) : Color.white;
            ColorBlock tint = button.colors;
            tint.normalColor = night
                ? (chosen ? new Color(0.91f, 0.94f, 0.91f, 1f) : new Color(0.59f, 0.65f, 0.67f, 0.70f))
                : (chosen ? Mint : (Color)new Color32(230, 219, 200, 255));
            tint.highlightedColor = night ? Color.white : Mint;
            tint.pressedColor = night ? new Color(0.39f, 0.52f, 0.47f, 1f) : Brass;
            tint.disabledColor = night ? new Color(0.53f, 0.47f, 0.42f, 0.42f) : (Color)new Color32(213, 203, 179, 255);
            tint.fadeDuration = 0.075f;
            button.colors = tint;
            var label = button.transform.Find("Label")?.GetComponent<Text>();
            if (label != null) label.color = night ? Paper : Dark;
        }
    }

    /// <summary>探索地图的日期、行动点、地点、精力与任务便签。</summary>
    public sealed class PrototypeMapHudView : MonoBehaviour
    {
        private const int DateSize = 16;
        private const int LabelSize = 16;
        private const int SmallSize = 15;
        private const int TaskKickerSize = 14;
        private const int TaskObjectiveSize = 18;
        private const int TaskRemainingSize = 14;
        private const float Margin = 24f;

        private static Color Ink => MapStudyInk.Paper;
        private static Color WoodDark => MapStudyInk.Chalk;
        private static Color Gold => MapStudyInk.Brass;
        private static Color Red => new Color32(255, 177, 133, 255);

        public UIThemeConfig theme;
        public Text dateText;
        public Text faceLabelText;
        public Text moneyText;
        public Text locationText;
        public Text energyValueText;
        public Text warningText;
        public Text periodBadgeText;
        public Image energyFill;
        public Image[] dotFills = new Image[3];
        public RectTransform warningRoot;
        public Button taskButton;
        public Text taskKickerText;
        public Text taskObjectiveText;
        public Text taskRemainingText;
        public Image periodIcon;
        public RawImage portraitImage;

        internal MapTaskBoardView Journal { get; set; }
        private GameObject energyCorner;
        private Text legacyActionLabel;
        private Text campusActionText;
        private Text openJournalText;
        private bool classroomHeader;
        private Button campusScheduleButton;
        private UnityAction openCampusSchedule;
        private Sprite portraitSprite;
        internal bool HoldingExerciseBooks { get; set; }
        private string activeWarning;
        private float warningHideAt;

        public static PrototypeMapHudView Create(RectTransform parent, UIThemeConfig theme)
        {
            GameObject root = new GameObject("PrototypeMapHud", typeof(RectTransform));
            RectTransform rect = root.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);

            PrototypeMapHudView view = root.AddComponent<PrototypeMapHudView>();
            view.theme = theme;
            view.Build(rect);
            view.ApplyStyle(theme);
            return view;
        }

        public void ApplyStyle(UIThemeConfig config)
        {
            theme = config != null ? config : theme;
            ApplyLabel(dateText, DateSize, Ink);
            ApplyLabel(faceLabelText, LabelSize, Ink);
            ApplyLabel(moneyText, DateSize, Ink);
            ApplyLabel(locationText, DateSize, MapStudyInk.Mint);
            locationText.horizontalOverflow = HorizontalWrapMode.Wrap;
            locationText.verticalOverflow = VerticalWrapMode.Truncate;
            locationText.resizeTextForBestFit = true;
            locationText.resizeTextMinSize = 11;
            locationText.resizeTextMaxSize = DateSize;
            ApplyLabel(energyValueText, LabelSize, Ink);
            ApplyLabel(warningText, LabelSize, Red);
            ApplyLabel(legacyActionLabel, LabelSize, WoodDark);
            ApplyLabel(campusActionText, LabelSize, WoodDark);
            ApplyLabel(taskKickerText, TaskKickerSize, WoodDark);
            ApplyLabel(taskObjectiveText, TaskObjectiveSize, Ink);
            ApplyLabel(taskRemainingText, TaskRemainingSize, WoodDark);
            if (taskObjectiveText != null)
            {
                taskObjectiveText.fontStyle = classroomHeader || guideLayout ? FontStyle.Normal : FontStyle.Bold;
                if (classroomHeader) taskObjectiveText.fontSize = DateSize;
                taskObjectiveText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            Sprite face = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/XiaomanHudFace");
            portraitSprite = face != null ? face : Resources.Load<Sprite>("StudentGrowth/Art/Portraits/pink_player_idle_256");
            ApplyLabel(periodBadgeText, 24, Gold);

            // 头像只取上半身：用 RawImage 的 uvRect 裁头部，避免整只小人缩在 68×68 里。
            if (portraitImage != null && portraitSprite != null)
            {
                Texture2D texture = portraitSprite.texture;
                Rect tr = portraitSprite.textureRect;
                portraitImage.texture = texture;
                portraitImage.uvRect = face != null
                    ? new Rect(tr.x / texture.width, tr.y / texture.height,
                        tr.width / texture.width, tr.height / texture.height)
                    : new Rect((tr.x + tr.width * 0.12f) / texture.width,
                        (tr.y + tr.height * 0.32f) / texture.height,
                        tr.width * 0.76f / texture.width, tr.height * 0.52f / texture.height);
                portraitImage.enabled = true;
            }
            else if (portraitImage != null)
            {
                portraitImage.enabled = false;
            }
        }

        public void Refresh(GameSessionState state, string locationName)
        {
            PlayerState player = state == null ? null : state.playerState;
            TimeActionState time = state == null ? null : state.timeActionState;

            bool liveCampus = TaskBoardService.SchoolStart(state);
            SetClassroomHeader((liveCampus || (gameObject.scene.name == "SchoolMapScene" && CampusWeekV2.IsActive(state)
                && state.HasStoryFlag(CampusWeekV2.Prologue) && !CampusWeekV2.IsComplete(state)
                && CampusWeekV2.Moment(state) == TimePeriod.Morning)) && !CampusWeekV2.IsExamDue(state), liveCampus);
            RefreshIdentity(state, time);
            SetText(locationText, ShortLocation(locationName));
            SetText(moneyText, player == null ? "¥0" : "¥" + player.money);

            int energy = player == null ? 0 : player.energy;
            int maxEnergy = player == null ? 1 : Mathf.Max(1, player.maxEnergy);
            SetText(energyValueText, "精力 " + energy + " / " + maxEnergy);
            if (energyFill != null)
            {
                RectTransform fill = energyFill.rectTransform;
                float ratio = Mathf.Clamp01((float)energy / maxEnergy);
                fill.sizeDelta = new Vector2(Mathf.Round(156f * ratio), 4f);
                energyFill.color = ratio < 0.25f ? Gold : MapStudyInk.Mint;
            }

            if (periodBadgeText != null)
            {
                periodBadgeText.text = PeriodBadge(time == null ? TimePeriod.Morning : time.currentPeriod);
            }

            FaceState face = ResolveFace(player);
            SetText(faceLabelText, FaceLabel(face));

            string warning = ResolveWarning(state, player);
            if (!string.Equals(warning, activeWarning))
            {
                activeWarning = warning;
                warningHideAt = Time.unscaledTime + 3f;
            }

            bool show = !string.IsNullOrEmpty(warning) && Time.unscaledTime <= warningHideAt;
            if (warningRoot != null)
            {
                warningRoot.gameObject.SetActive(show);
            }
            SetText(warningText, warning);
            RefreshTaskCard(state);
        }

        private void RefreshIdentity(GameSessionState state, TimeActionState time)
        {
            bool campus = CampusWeekV2.IsActive(state) && state.HasStoryFlag(CampusWeekV2.Prologue);
            string phase = !campus ? string.Empty
                : classroomHeader && CampusWeekV2.Moment(state) == TimePeriod.Morning && !CampusWeekV2.IsExamDue(state)
                    ? "课前" : CampusWeekV2.PhaseName(state);
            SetText(dateText, campus
                ? CampusWeekV2.TermWeekday(state) + " · " + phase
                : time == null ? "第 1 天 · 早晨"
                : "第 " + time.currentDay + " 天 · " + TimeActionRules.GetPeriodDisplayName(time.currentPeriod));

            if (legacyActionLabel != null) legacyActionLabel.gameObject.SetActive(!campus);
            if (campusActionText != null)
            {
                campusActionText.gameObject.SetActive(campus && !classroomHeader);
                if (campus)
                {
                    SetText(campusActionText, CampusWeekV2.IsFreeBlock(state) ? (state.HasStoryFlag(CampusWeekIdentity.SchoolStart) ? "自由安排" : "可行动 1 次")
                        : CampusWeekV2.Moment(state) == TimePeriod.Night ? "无自由行动" : "固定日程");
                }
            }

            int remaining = !campus && time != null ? time.RemainingDailyActionPoints : 0;
            foreach (Image dot in dotFills)
            {
                if (dot == null) continue;
                dot.transform.parent.gameObject.SetActive(!campus);
            }
            if (!campus)
            {
                for (int i = 0; i < dotFills.Length; i++)
                {
                    if (dotFills[i] != null)
                    {
                        dotFills[i].color = i < remaining ? MapStudyInk.Mint : MapStudyInk.Pen;
                    }
                }
            }
        }

        internal void SetCampusScheduleControl(bool visible, bool interactable, UnityAction onOpen)
        {
            if (campusScheduleButton == null) return;
            if (onOpen != openCampusSchedule)
            {
                if (openCampusSchedule != null) campusScheduleButton.onClick.RemoveListener(openCampusSchedule);
                openCampusSchedule = onOpen;
                if (openCampusSchedule != null) campusScheduleButton.onClick.AddListener(openCampusSchedule);
            }

            if (campusScheduleButton.gameObject.activeSelf != visible)
                campusScheduleButton.gameObject.SetActive(visible);
            if (campusScheduleButton.interactable != interactable)
                campusScheduleButton.interactable = interactable;
        }

        // Use the existing journal opener below the date, not over the school door.
        // The exam still uses the right-hand TaskCard as the anchor for its entry button.
        private bool guideLayout;
        private void SetClassroomHeader(bool compact, bool campusGuide)
        {
            if ((classroomHeader == compact && guideLayout == campusGuide) || !taskButton || !openJournalText || !campusScheduleButton) return;
            guideLayout = campusGuide;
            classroomHeader = compact;
            var identity = (RectTransform)dateText.transform.parent;
            var schedule = (RectTransform)campusScheduleButton.transform;
            var task = (RectTransform)taskButton.transform;
            identity.sizeDelta = new Vector2(compact ? 324f : 240f, compact && campusGuide ? 96f : 80f);
            dateText.rectTransform.anchoredPosition = new Vector2(72f, compact ? -6f : -12f);
            dateText.rectTransform.sizeDelta = new Vector2(compact ? 180f : 160f, 28f);
            schedule.anchoredPosition = compact ? new Vector2(256f, -6f) : new Vector2(172f, -44f);

            // Keep the button, its listeners, and its no-navigation policy intact.
            task.SetParent(compact ? identity : transform, false);
            task.anchoredPosition = compact ? new Vector2(-8f, -40f) : new Vector2(-Margin, -(Margin + 50f));
            task.sizeDelta = compact ? new Vector2(244f, campusGuide ? 48f : 32f) : new Vector2(256f, 84f);
            taskKickerText.gameObject.SetActive(!compact);
            taskRemainingText.gameObject.SetActive(!compact || campusGuide);
            taskRemainingText.resizeTextForBestFit = campusGuide;
            taskRemainingText.resizeTextMinSize = 12;
            taskRemainingText.resizeTextMaxSize = TaskRemainingSize;
            var action = taskRemainingText.rectTransform;
            action.anchoredPosition = compact ? new Vector2(8f, -23f) : new Vector2(12f, -56f);
            action.sizeDelta = compact ? new Vector2(220f, 20f) : new Vector2(232f, 18f);
            var line = taskObjectiveText.rectTransform;
            line.anchoredPosition = compact ? new Vector2(8f, campusGuide ? -1f : 0f) : new Vector2(12f, -27f);
            line.sizeDelta = compact ? new Vector2(172f, campusGuide ? 24f : 32f) : new Vector2(232f, 24f);
            taskObjectiveText.fontStyle = compact || campusGuide ? FontStyle.Normal : FontStyle.Bold;
            taskObjectiveText.fontSize = compact ? DateSize : TaskObjectiveSize;
            var link = openJournalText.rectTransform;
            link.anchoredPosition = compact ? new Vector2(182f, 0f) : new Vector2(172f, -6f);
            link.sizeDelta = compact ? new Vector2(54f, 32f) : new Vector2(70f, 18f);
            openJournalText.fontSize = compact ? LabelSize : SmallSize;
        }

        private void RefreshTaskCard(GameSessionState state)
        {
            if (taskObjectiveText == null || taskRemainingText == null)
            {
                return;
            }

            if (TaskBoardService.SchoolStart(state))
            {
                var next = TaskBoardService.CampusNext(state, gameObject.scene.name);
                SetText(taskKickerText, "下一步");
                SetText(taskObjectiveText, HoldingExerciseBooks ? "帮忙收练习本" : next.goal);
                SetText(taskRemainingText, HoldingExerciseBooks ? "交到讲桌，也能放回原桌" : next.action);
                return;
            }
            SetText(taskKickerText,"下一步");
            if (CampusWeekV2.IsActive(state) && state.HasStoryFlag(CampusWeekV2.Prologue)
                && !CampusWeekV2.IsComplete(state) && CampusWeekV2.Moment(state) == TimePeriod.Morning)
            {
                if (classroomHeader)
                {
                    SetText(taskObjectiveText, HoldingExerciseBooks ? "讲台交本，原桌可放回"
                        : CampusWeekSocial.CanHelpAtDesk(state) ? "上课铃还没响"
                        : CampusWeekSocial.CanInviteAtDesk(state) ? "离上课还有一会儿"
                        : "点日程就能上课");
                    return;
                }
                bool examDue = CampusWeekV2.IsExamDue(state);
                SetText(taskObjectiveText, examDue ? (CampusEncounterRoute.Pilot(state) ? "主线 · 随堂小测" : "主线 · 参加课堂小测")
                    : CampusWeekV2.Day(state) == 1 ? "主线 · 到学校认识教室" : "主线 · 到学校上课");
                SetText(taskRemainingText, examDue && CampusEncounterRoute.Pilot(state) && gameObject.scene.name=="SchoolMapScene"
                    ? "点「随堂小测 · 不记分」" : CampusSchoolWalk.IsAnnex(state, gameObject.scene.name)
                    ? CampusSchoolWalk.WayToClass(gameObject.scene.name) : CampusMorningHint(gameObject.scene.name, examDue));
                return;
            }

            StageTaskProgress progress = TaskBoardService.DescribeStage(state);
            SetText(taskObjectiveText, "主线 · " + progress.Name);
            SetText(taskRemainingText, progress.NextStep);
        }

        private static string CampusMorningHint(string scene, bool examDue)
        {
            switch (scene)
            {
                case "HomeBedroomScene": return "卧室门按 E，先去客厅";
                case "HomeLivingRoomScene": return "客厅出口按 E，地图选学校";
                case "HomeKitchenScene":
                case "HomeStudyRoomScene": return "从房门回客厅，再出发";
                case CampusFrontGate.SceneName: return "向上走到门口，按 E 进教学楼";
                case "SchoolMapScene": return examDue ? "点「参加课堂小测」" : "点左上「日程 ›」上课";
                default: return "返阶段地图，选择「学校」";
            }
        }

        private void Update()
        {
            if (warningRoot != null && warningRoot.gameObject.activeSelf && Time.unscaledTime > warningHideAt)
            {
                warningRoot.gameObject.SetActive(false);
            }
        }

        // Both overlays cut across the lower-left portrait. Watch only these owners,
        // not the shared input gate (which is also held by transitions and other menus).
        private void LateUpdate()
        {
            var conversation = MapEventChoiceView.Instance;
            bool covered = (conversation && conversation.IsOpen) || (Journal && Journal.IsOpen);
            if (energyCorner && energyCorner.activeSelf == covered)
                energyCorner.SetActive(!covered);
        }

        private void Build(RectTransform root)
        {
            RectTransform identity = Panel(root, "IdentityPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin), new Vector2(240f, 80f));
            // The time and the place belong to the same little timetable, not opposite corners.
            RectImage(identity, "Ribbon", 0f, 0f, 3f, 80f, Gold);
            RectImage(identity, "Spine", 62f, 10f, 1f, 60f, MapStudyInk.Pen);
            RectTransform badge = PrototypeUiKit.Place(identity, "PeriodBadge", 9f, 6f, 48f, 34f);
            periodBadgeText = Label(badge, "PeriodText", Vector2.zero, new Vector2(48f, 48f), "晨", TextAnchor.MiddleCenter);
            RectTransform badgeTextRect = periodBadgeText.rectTransform;
            badgeTextRect.anchorMin = Vector2.zero;
            badgeTextRect.anchorMax = Vector2.one;
            badgeTextRect.offsetMin = badgeTextRect.offsetMax = Vector2.zero;
            badgeTextRect.pivot = new Vector2(0.5f, 0.5f);

            locationText = Label(identity, "LocationText", new Vector2(5f, 39f), new Vector2(55f, 35f),
                "学校", TextAnchor.MiddleCenter);
            dateText = Label(identity, "DateText", new Vector2(72f, 12f), new Vector2(160f, 28f), "第 1 天 · 早晨", TextAnchor.MiddleLeft);
            // 行动标签与行动点挪到日期下方，避开左侧 48×48 的时段徽章。
            legacyActionLabel = Label(identity, "ActionLabel", new Vector2(72f, 50f), new Vector2(44f, 16f), "行动", TextAnchor.MiddleLeft);
            for (int i = 0; i < dotFills.Length; i++)
            {
                RectTransform dot = RectImage(identity, "Dot" + i, 122f + i * 26f, 50f, 16f, 16f, Ink);
                dotFills[i] = RectImage(dot, "Fill", 2f, 2f, 12f, 12f, Gold).GetComponent<Image>();
            }

            campusActionText = Label(identity, "CampusWeekActionText", new Vector2(72f, 46f), new Vector2(96f, 24f), string.Empty, TextAnchor.MiddleLeft);
            campusActionText.gameObject.SetActive(false);
            RectTransform schedule = PrototypeUiKit.Place(identity, "CampusWeekSchedule", 172f, 44f, 56f, 28f);
            campusScheduleButton = CampusJournalUi.Button(schedule, true);
            CampusJournalUi.Label(schedule, "Label", 0f, 0f, 56f, 28f, "日程 ›", LabelSize, Ink, TextAnchor.MiddleCenter);
            MapStudyInk.Style(campusScheduleButton, true, true);
            schedule.gameObject.SetActive(false);

            RectTransform place = Panel(root, "PlacePanel", Vector2.one, Vector2.one,
                new Vector2(-Margin, -Margin), new Vector2(112f, 36f));
            // A stepped bronze token, drawn on the same integer grid as the energy gauge.
            RectImage(place, "Coin", 13f, 11f, 10f, 14f, Gold);
            RectImage(place, "CoinRim", 11f, 13f, 14f, 10f, Gold);
            RectImage(place, "CoinInner", 16f, 16f, 4f, 4f, MapStudyInk.Dark);
            moneyText = Label(place, "MoneyText", new Vector2(30f, 4f), new Vector2(70f, 28f), "¥0", TextAnchor.MiddleRight);

            RectTransform task = Panel(root, "TaskCard", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-Margin, -(Margin + 42f + 8f)), new Vector2(256f, 84f));
            taskButton = CampusJournalUi.Button(task);
            MapStudyInk.Style(taskButton, true);
            // 地图移动和 UI 导航共享方向键。便签通过指针打开，手账内仍可用键盘导航。
            taskButton.navigation = new Navigation { mode = Navigation.Mode.None };
            taskKickerText = Label(task, "TaskKicker", new Vector2(12f, 6f), new Vector2(160f, 18f), "下一步", TextAnchor.MiddleLeft);
            openJournalText = CampusJournalUi.Label(task, "OpenJournal", 172f, 6f, 70f, 18f,
                "手账 ›", SmallSize, MapStudyInk.Mint, TextAnchor.MiddleRight);
            taskObjectiveText = Label(task, "TaskObjective", new Vector2(12f, 27f), new Vector2(232f, 24f), "主线 · 当前阶段", TextAnchor.MiddleLeft);
            taskRemainingText = Label(task, "TaskRemaining", new Vector2(12f, 56f), new Vector2(232f, 18f), "剩余 0 次行动", TextAnchor.MiddleLeft);

            RectTransform energy = Panel(root, "EnergyPanel", Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(224f, 52f));
            energyCorner = energy.gameObject;
            RectTransform portraitRect = RectImage(energy, "Portrait", 8f, 6f, 40f, 40f, Color.white);
            portraitRect.GetComponent<Image>().enabled = false;
            GameObject rawObject = new GameObject("PortraitFace", typeof(RectTransform), typeof(RawImage));
            RectTransform rawRect = rawObject.transform as RectTransform;
            rawRect.SetParent(portraitRect, false);
            rawRect.anchorMin = Vector2.zero;
            rawRect.anchorMax = Vector2.one;
            rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;
            portraitImage = rawObject.GetComponent<RawImage>();
            portraitImage.raycastTarget = false;
            portraitImage.enabled = false;
            faceLabelText = Label(energy, "FaceLabel", new Vector2(56f, 6f), new Vector2(46f, 22f), "平静", TextAnchor.MiddleLeft);
            energyValueText = Label(energy, "EnergyValue", new Vector2(102f, 6f), new Vector2(110f, 22f), "精力 0", TextAnchor.MiddleRight);
            RectTransform track = RectImage(energy, "EnergyTrack", 56f, 34f, 156f, 4f, MapStudyInk.Pen);
            energyFill = RectImage(track, "EnergyFill", 0f, 0f, 0f, 4f, MapStudyInk.Mint).GetComponent<Image>();
            for (int i = 1; i < 4; i++)
                RectImage(track, "Tick" + i, 39f * i - 1f, 0f, 2f, 4f, MapStudyInk.Dark);

            warningRoot = Panel(root, "Warning", Vector2.zero, Vector2.zero, new Vector2(Margin, 84f), new Vector2(414f, 34f));
            RectImage(warningRoot, "WarningBorderLeft", 0f, 0f, 3f, 34f, Red);
            warningText = Label(warningRoot, "WarningText", new Vector2(10f, 4f), new Vector2(400f, 26f), string.Empty, TextAnchor.MiddleLeft);
            warningRoot.gameObject.SetActive(false);

        }

        private static string PeriodBadge(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.Afternoon: return "午";
                case TimePeriod.Evening: return "夕";
                case TimePeriod.Night: return "夜";
                default: return "晨";
            }
        }

        private static FaceState ResolveFace(PlayerState player)
        {
            if (player == null)
            {
                return FaceState.Calm;
            }

            if (player.pressure >= 70)
            {
                return FaceState.Tense;
            }

            if (player.mood <= 30)
            {
                return FaceState.Low;
            }

            if (player.pressure >= 55 || player.mood <= 45)
            {
                return FaceState.Tired;
            }

            return FaceState.Calm;
        }

        private static string FaceLabel(FaceState state)
        {
            switch (state)
            {
                case FaceState.Tense: return "紧绷";
                case FaceState.Low: return "低落";
                case FaceState.Tired: return "疲惫";
                default: return "平静";
            }
        }

        private static string ResolveWarning(GameSessionState state, PlayerState player)
        {
            if (player == null)
            {
                return string.Empty;
            }

            if (CampusWeekV2.IsActive(state))
            {
                if (!state.HasStoryFlag(CampusWeekV2.Prologue) || CampusWeekV2.IsComplete(state))
                    return string.Empty;
                if (player.energy < 25)
                    return "有些累：练习类收益降低，压力会上升";
                if (player.pressure >= 60)
                    return CampusEncounterRoute.Pilot(state) ? "压力偏高" : "压力偏高：小测开始时专注会减少";
                return string.Empty;
            }

            if (player.pressure >= 70)
            {
                return "压力高：行动消耗 +1";
            }

            if (player.mood <= 30)
            {
                return "心情低：交谈收益 −1";
            }

            return string.Empty;
        }

        private static string ShortLocation(string locationName)
        {
            if (string.IsNullOrEmpty(locationName))
            {
                return "地图";
            }

            string name = locationName;
            int cut = name.IndexOf('｜');
            if (cut < 0)
            {
                cut = name.IndexOf('|');
            }
            if (cut > 0)
            {
                name = name.Substring(0, cut);
            }

            return name.Length > 10 ? name.Substring(0, 10) : name;
        }

        private static void ApplyLabel(Text text, int size, Color color)
        {
            if (text == null)
            {
                return;
            }

            CampusJournalUi.ApplyLabel(text, size, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }

        private static RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = PrototypeUiKit.NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = PrototypeUiKit.Fill(rect, MapStudyInk.Glass, false);
            CampusJournalUi.ApplySurface(image, MapStudyInk.Glass);
            MapStudyInk.Seam(rect);
            return rect;
        }

        private static Text Label(RectTransform parent, string name, Vector2 position, Vector2 size, string value, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            return text;
        }

        private static RectTransform RectImage(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            Image image = go.AddComponent<Image>();
            image.sprite = GameUiStyle.GetSolidSprite();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }

        private enum FaceState
        {
            Calm,
            Tired,
            Low,
            Tense
        }
    }
}
