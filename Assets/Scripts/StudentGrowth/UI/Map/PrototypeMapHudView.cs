using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 原型 HUD：左上身份卡（头像 / 日期 / 行动点）、右上金钱与地点、
    /// 左下精力条 + 四档表情、条件警告、右下状态菜单入口。
    /// 版式基准为 640×480 原型的 1.5 倍（地图画布 1280×720），字号 12 / 24。
    /// </summary>
    public sealed class PrototypeMapHudView : MonoBehaviour
    {
        // 2026-11-03：原型按 1.5× 排之后在 16:9 屏上偏小，整体再放大一档。
        private const int DateSize = 16;
        private const int LabelSize = 14;
        private const int SmallSize = 12;
        private const int TaskKickerSize = 12;
        private const int TaskObjectiveSize = 16;
        private const int TaskRemainingSize = 13;
        private const float Margin = 24f;

        private static readonly Color Ink = Hex("#2A1C12");
        private static readonly Color Deep = Hex("#3B2A1E");
        private static readonly Color WoodDark = Hex("#5A4128");
        private static readonly Color Wood = Hex("#7A5A3A");
        private static readonly Color Tan = Hex("#9C7B4E");
        private static readonly Color Gold = Hex("#C9A66B");
        private static readonly Color PaperHi = Hex("#F2E8D2");
        private static readonly Color Red = Hex("#C0392B");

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
        public Button menuButton;
        public Button taskButton;
        public Text taskKickerText;
        public Text taskObjectiveText;
        public Text taskRemainingText;
        public Image periodIcon;
        public RawImage portraitImage;

        private Sprite portraitSprite;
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
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            // 2026-11-03：三张 HUD 卡改纸色卡 + 墨字，和深棕地图拉开对比。
            ApplyCard(transform.Find("IdentityPanel") as RectTransform);
            ApplyCard(transform.Find("PlacePanel") as RectTransform);
            ApplyCard(transform.Find("EnergyPanel") as RectTransform);
            ApplyCard(transform.Find("MenuButton") as RectTransform);

            ApplyLabel(dateText, resolved, DateSize, Ink);
            ApplyLabel(faceLabelText, resolved, LabelSize, Ink);
            ApplyLabel(moneyText, resolved, DateSize, Ink);
            ApplyLabel(locationText, resolved, DateSize, Ink);
            ApplyLabel(energyValueText, resolved, LabelSize, Ink);
            ApplyLabel(warningText, resolved, LabelSize, Red);
            Text actionLabel = null;
            Text menuLabel = null;
            Transform identity = transform.Find("IdentityPanel");
            if (identity != null)
            {
                Transform child = identity.Find("ActionLabel");
                actionLabel = child == null ? null : child.GetComponent<Text>();
            }

            Transform menu = transform.Find("MenuButton");
            if (menu != null)
            {
                Transform child = menu.Find("MenuLabel");
                menuLabel = child == null ? null : child.GetComponent<Text>();
            }

            ApplyLabel(actionLabel, resolved, LabelSize, WoodDark);
            ApplyLabel(menuLabel, resolved, SmallSize, Ink);
            ApplyLabel(taskKickerText, resolved, TaskKickerSize, WoodDark);
            ApplyLabel(taskObjectiveText, resolved, TaskObjectiveSize, Ink);
            ApplyLabel(taskRemainingText, resolved, TaskRemainingSize, WoodDark);
            if (taskObjectiveText != null)
            {
                taskObjectiveText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            portraitSprite = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/pink_player_idle_256");
            // 时段图标是旧调色板的亮黄/青，和 9 色板冲突；改用纸底墨框 + 单字时段徽章。
            ApplyLabel(periodBadgeText, resolved, 24, Ink);

            // 头像只取上半身：用 RawImage 的 uvRect 裁头部，避免整只小人缩在 68×68 里。
            if (portraitImage != null && portraitSprite != null)
            {
                Texture2D texture = portraitSprite.texture;
                Rect tr = portraitSprite.textureRect;
                portraitImage.texture = texture;
                portraitImage.uvRect = new Rect(
                    (tr.x + tr.width * 0.12f) / texture.width,
                    (tr.y + tr.height * 0.32f) / texture.height,
                    tr.width * 0.76f / texture.width,
                    tr.height * 0.52f / texture.height);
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

            SetText(dateText, time == null
                ? "第 1 天 · 早晨"
                : "第 " + time.currentDay + " 天 · " + TimeActionRules.GetPeriodDisplayName(time.currentPeriod));
            SetText(locationText, ShortLocation(locationName));
            SetText(moneyText, player == null ? "¥0" : "¥" + player.money);

            int energy = player == null ? 0 : player.energy;
            int maxEnergy = player == null ? 1 : Mathf.Max(1, player.maxEnergy);
            SetText(energyValueText, "精力 " + energy);
            if (energyFill != null)
            {
                RectTransform fill = energyFill.rectTransform;
                float ratio = Mathf.Clamp01((float)energy / maxEnergy);
                fill.sizeDelta = new Vector2(198f * ratio, 10f);
            }

            int remaining = time == null ? 0 : time.RemainingDailyActionPoints;
            for (int i = 0; i < dotFills.Length; i++)
            {
                if (dotFills[i] != null)
                {
                    dotFills[i].color = i < remaining ? Gold : WoodDark;
                }
            }

            if (periodBadgeText != null)
            {
                periodBadgeText.text = PeriodBadge(time == null ? TimePeriod.Morning : time.currentPeriod);
            }

            FaceState face = ResolveFace(player);
            SetText(faceLabelText, FaceLabel(face));

            string warning = ResolveWarning(player);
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

        private void RefreshTaskCard(GameSessionState state)
        {
            if (taskObjectiveText == null || taskRemainingText == null)
            {
                return;
            }

            StageState stageState = state == null ? null : state.stageState;
            StageData stage = stageState == null ? null : stageState.currentStage;
            if (stage == null)
            {
                taskObjectiveText.text = "主线 · 尚未进入阶段";
                taskRemainingText.text = "先选择阶段";
                return;
            }

            bool cleared = state.clearedStageIds != null
                && !string.IsNullOrEmpty(stage.stageId)
                && state.clearedStageIds.Contains(stage.stageId);
            taskObjectiveText.text = "主线 · "
                + (string.IsNullOrWhiteSpace(stage.displayName) ? "当前阶段" : stage.displayName.Trim());
            taskRemainingText.text = cleared ? "阶段已完成" : DescribePrimaryObjective(state, stageState);
        }

        private static string DescribePrimaryObjective(GameSessionState state, StageState stage)
        {
            int remaining = Mathf.Max(0, stage.remainingTime);
            string stageId = stage.currentStage.stageId;
            if (stageId == MvpSampleDataFactory.PrimaryPaintingStageId)
            {
                if (stage.bossUnlocked || remaining == 0)
                {
                    return "准备好了就参加课堂小测";
                }

                if (!state.HasStoryFlag("seen:ev_p1_painting_incident"))
                {
                    int actionsToIncident = 2 - StoryEventDirector.GetStageActionsUsed(state);
                    return actionsToIncident > 0 ? "再完成 " + actionsToIncident + " 次活动" : "绘画风波即将开始";
                }

                if (state.HasStoryFlag(StoryFlags.PaintingCaught))
                {
                    return "回客厅和妈妈聊一聊";
                }

                return "到书房看书桌 · 剩 " + remaining + " 次";
            }

            if (stageId == MvpSampleDataFactory.PrimaryExamStageId)
            {
                return stage.bossUnlocked || remaining == 0 ? "准备好了就参加小升初"
                    : "小升初备考 · 剩 " + remaining + " 次";
            }

            return "剩余 " + remaining + " 次行动";
        }

        private void Update()
        {
            if (warningRoot != null && warningRoot.gameObject.activeSelf && Time.unscaledTime > warningHideAt)
            {
                warningRoot.gameObject.SetActive(false);
            }
        }

        private void Build(RectTransform root)
        {
            RectTransform identity = Panel(root, "IdentityPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin), new Vector2(240f, 80f));
            RectTransform badge = RectImage(identity, "PeriodBadge", 12f, 12f, 48f, 48f, PaperHi);
            PrototypeUiKit.AddOutline(badge, Deep, 1f);
            periodBadgeText = Label(badge, "PeriodText", Vector2.zero, new Vector2(48f, 48f), "晨", TextAnchor.MiddleCenter);
            RectTransform badgeTextRect = periodBadgeText.rectTransform;
            badgeTextRect.anchorMin = Vector2.zero;
            badgeTextRect.anchorMax = Vector2.one;
            badgeTextRect.offsetMin = badgeTextRect.offsetMax = Vector2.zero;
            badgeTextRect.pivot = new Vector2(0.5f, 0.5f);

            dateText = Label(identity, "DateText", new Vector2(72f, 12f), new Vector2(160f, 28f), "第 1 天 · 早晨", TextAnchor.MiddleLeft);
            // 行动标签与行动点挪到日期下方，避开左侧 48×48 的时段徽章。
            Label(identity, "ActionLabel", new Vector2(72f, 50f), new Vector2(44f, 16f), "行动", TextAnchor.MiddleLeft);
            for (int i = 0; i < dotFills.Length; i++)
            {
                RectTransform dot = RectImage(identity, "Dot" + i, 122f + i * 26f, 50f, 16f, 16f, Ink);
                dotFills[i] = RectImage(dot, "Fill", 2f, 2f, 12f, 12f, Gold).GetComponent<Image>();
            }

            RectTransform place = Panel(root, "PlacePanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Margin, -Margin), new Vector2(224f, 64f));
            RectTransform coin = RectImage(place, "Coin", 12f, 12f, 14f, 14f, Gold);
            RectImage(coin, "CoinInner", 2f, 2f, 10f, 10f, Ink);
            moneyText = Label(place, "MoneyText", new Vector2(34f, 6f), new Vector2(176f, 22f), "¥0", TextAnchor.MiddleLeft);
            locationText = Label(place, "LocationText", new Vector2(12f, 36f), new Vector2(196f, 20f), "地图", TextAnchor.MiddleLeft);

            // 2026-11-05：任务手账入口。放在右上角地点卡下方，整张纸卡可点。
            RectTransform task = Panel(root, "TaskCard", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-Margin, -(Margin + 64f + 12f)), new Vector2(224f, 66f));
            Image taskBackground = task.GetComponent<Image>();
            taskBackground.raycastTarget = true;
            // 纯白底 + Button 状态色，悬停才能从纸色提到纸亮色。
            taskBackground.color = Color.white;
            taskButton = task.gameObject.AddComponent<Button>();
            taskButton.targetGraphic = taskBackground;
            taskButton.transition = Selectable.Transition.ColorTint;
            ColorBlock taskColors = taskButton.colors;
            taskColors.normalColor = PrototypeUiKit.Paper;
            taskColors.highlightedColor = PrototypeUiKit.PaperHi;
            taskColors.pressedColor = PrototypeUiKit.Tan;
            taskColors.selectedColor = PrototypeUiKit.Paper;
            taskColors.disabledColor = PrototypeUiKit.WoodDark;
            taskColors.colorMultiplier = 1f;
            taskColors.fadeDuration = 0.05f;
            taskButton.colors = taskColors;
            RectImage(task, "TaskStripe", 0f, 0f, 4f, 66f, Gold);
            taskKickerText = Label(task, "TaskKicker", new Vector2(12f, 6f), new Vector2(60f, 16f), "任务", TextAnchor.MiddleLeft);
            taskObjectiveText = Label(task, "TaskObjective", new Vector2(12f, 22f), new Vector2(200f, 24f), "主线 · 当前阶段", TextAnchor.MiddleLeft);
            taskRemainingText = Label(task, "TaskRemaining", new Vector2(12f, 46f), new Vector2(200f, 16f), "剩余 0 次行动", TextAnchor.MiddleLeft);

            RectTransform energy = Panel(root, "EnergyPanel", Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(300f, 88f));
            RectTransform portraitRect = RectImage(energy, "Portrait", 12f, 10f, 68f, 68f, Color.white);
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
            // 纸卡上给头像加 1px 墨框，和原型的 face-btn 一致。
            PrototypeUiKit.AddOutline(portraitRect, Deep, 1f);
            faceLabelText = Label(energy, "FaceLabel", new Vector2(92f, 12f), new Vector2(80f, 20f), "平静", TextAnchor.MiddleLeft);
            energyValueText = Label(energy, "EnergyValue", new Vector2(176f, 12f), new Vector2(112f, 20f), "精力 0", TextAnchor.MiddleRight);

            RectTransform track = RectImage(energy, "EnergyTrack", 92f, 46f, 200f, 12f, Ink);
            RectImage(track, "EnergyTrackInner", 1f, 1f, 198f, 10f, Deep);
            energyFill = RectImage(track, "EnergyFill", 1f, 1f, 0f, 10f, Gold).GetComponent<Image>();

            warningRoot = PlainPanel(root, "Warning", Vector2.zero, Vector2.zero, new Vector2(Margin, 124f), new Vector2(420f, 30f));
            warningRoot.GetComponent<Image>().color = Ink;
            RectImage(warningRoot, "WarningBorderLeft", 0f, 0f, 3f, 30f, Red);
            RectImage(warningRoot, "WarningBorderRight", 417f, 0f, 3f, 30f, Red);
            warningText = Label(warningRoot, "WarningText", new Vector2(10f, 7f), new Vector2(400f, 16f), string.Empty, TextAnchor.MiddleLeft);
            warningRoot.gameObject.SetActive(false);

            RectTransform menu = Panel(root, "MenuButton", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin, Margin), new Vector2(120f, 30f));
            Image menuBackground = menu.GetComponent<Image>();
            // 2026-11-03：Panel() 默认把底图设成 raycastTarget=false（装饰面板不抢点击），
            // 但这是按钮；不打开射线就收不到点击（文字也被 ApplyLabel 关掉，整块点不动）。
            menuBackground.raycastTarget = true;
            menuButton = menu.gameObject.AddComponent<Button>();
            menuButton.targetGraphic = menuBackground;
            Label(menu, "MenuLabel", new Vector2(0f, 6f), new Vector2(120f, 18f), "状态", TextAnchor.MiddleCenter);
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

        private static string ResolveWarning(PlayerState player)
        {
            if (player == null)
            {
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

        private static void ApplyCard(RectTransform target)
        {
            if (target == null)
            {
                return;
            }

            Image image = target.GetComponent<Image>();
            if (image != null)
            {
                PrototypeUiKit.ApplyPaper(image);
                // 纸卡在浅色地砖上会“糊”进背景，补一圈 2px 半透明墨影把边缘拉出来。
                Outline outline = image.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = image.gameObject.AddComponent<Outline>();
                }

                outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.55f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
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

        private static void ApplyLabel(Text text, UIThemeConfig theme, int size, Color color)
        {
            if (text == null)
            {
                return;
            }

            text.font = theme.ResolveFont();
            text.fontSize = size;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }

        private static RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            PrototypeUiKit.ApplyPaper(image);
            return rect;
        }

        /// <summary>无描边的深色底板（警告条用，避免和金内框打架）。</summary>
        private static RectTransform PlainPanel(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            image.sprite = GameUiStyle.GetSolidSprite();
            image.color = Ink;
            image.raycastTarget = false;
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

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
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
