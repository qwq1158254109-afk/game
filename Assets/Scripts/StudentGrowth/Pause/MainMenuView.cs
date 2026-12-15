using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 主菜单：取原型的纸标题卡 / 金内框 / 折角 / 木按钮 / 左右页脚，
    /// 但背景沿用项目现有的房间截图（压暗 + 金框），布局按 16:9 适配，不做 640×480 逐像素复制。
    ///
    /// 入口：开始 / 继续（主按钮）、读取 / 设置 / 退出（次级按钮）。
    /// </summary>
    public sealed partial class MainMenuView : MonoBehaviour
    {
        private const float RefW = 1920f;
        private const float RefH = 1080f;

        private const float CardW = 640f;
        private const float CardH = 220f;
        private const float CardX = (RefW - CardW) * .5f;
        private const float CardY = 96f;

        // 底部操作栏（方案 B）：1640×180 @ (140,820)，五个入口全部落在栏内。
        private const float ActionBarX = 140f;
        private const float ActionBarY = 820f;
        private const float ActionBarW = 1640f;
        private const float ActionBarH = 180f;

        private const float SummaryX = 670f;
        private const float SummaryY = 838f;
        private const float SummaryW = 1000f;
        private const float SummaryH = 55f;

        private const float PrimaryX1 = 670f;
        private const float PrimaryX2 = 902f;
        private const float PrimaryY = 918f;
        private const float PrimaryW = 214f;
        private const float PrimaryH = 56f;

        private const float SecondaryX1 = 1134f;
        private const float SecondaryX2 = 1330f;
        private const float SecondaryX3 = 1526f;
        private const float SecondaryY = 918f;
        private const float SecondaryW = 180f;
        private const float SecondaryH = 56f;

        private const int TitleFont = 64;
        private const int KickerFont = 20;
        private const int PrimaryFont = 26;
        private const int SecondaryFont = 20;
        private const int FooterFont = 18;

        public event Action StartRequested, ContinueRequested, LoadRequested, SettingsRequested, QuitRequested;

        [SerializeField] private Button startButton, continueButton, loadButton, settingsButton, quitButton;
        [SerializeField] private Text summary, version;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private RectTransform summaryRect;
        [SerializeField] private RectTransform titleCard;
        [SerializeField] private CanvasGroup titleGroup;

        private void Awake()
        {
            if (startButton == null)
            {
                return;
            }

            startButton.onClick.AddListener(() => StartRequested?.Invoke());
            continueButton.onClick.AddListener(() => ContinueRequested?.Invoke());
            loadButton.onClick.AddListener(() => LoadRequested?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsRequested?.Invoke());
            quitButton.onClick.AddListener(() => QuitRequested?.Invoke());
        }

        private void Start()
        {
            EnsureWeekEntry();
            PlayTitleIntro();
        }

        public void SetInteractive(bool value)
        {
            if (controls == null)
            {
                return;
            }

            controls.interactable = value;
            controls.blocksRaycasts = value;
        }

        public void SetSummary(SaveSlotSummary latest, string notice, MenuTextService text)
        {
            bool hasSave = latest != null;
            continueButton.gameObject.SetActive(hasSave);

            var bootstrap = Resources.Load<GameBootstrapperData>(GameBootstrapper.DefaultResourcePath);
            bool startsPrimaryStory = bootstrap != null && bootstrap.useStoryStageChain;
            if (startsPrimaryStory && startButton.GetComponentInChildren<Text>(true) is Text startLabel)
            {
                startLabel.text = text == null ? "经典小学章" : text.Pick("经典小学章", "Classic Chapter");
            }

            string line = hasSave
                ? "经典小学章 · " + BuildSaveLine(latest, text)
                : "经典小学章 · 保留旧剧情和存档，和校园首周分开。";
            string noticeLine = string.IsNullOrEmpty(notice) ? string.Empty : notice;
            summary.text = Compact(line, noticeLine, 74);
            version.text = "v" + Application.version;

            LayoutActions(hasSave);
            if (controls != null && controls.interactable)
            {
                (weekEntry != null ? weekEntry : (hasSave ? continueButton : startButton)).Select();
            }
        }

        public static MainMenuView Create(Font font, Texture2D background)
        {
            var root = new GameObject("MainMenuView", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.matchWidthOrHeight = .5f;
            root.AddComponent<SettingsCanvasFitView>();

            var view = root.AddComponent<MainMenuView>();
            view.Build(font, (RectTransform)root.transform, background);
            root.AddComponent<MainMenuController>();
            return view;
        }

        private void Build(Font font, RectTransform root, Texture2D background)
        {
            controls = root.gameObject.AddComponent<CanvasGroup>();

            BuildBackground(root, background);
            BuildTitleCard(font, root);
            BuildActions(font, root);

            var foot = MenuUi.Label(root, font, 36f, RefH - 24f - 26f, 900f, 26f, FooterFont);
            foot.text = "方向键 / Tab 选择 · Enter 确认 · Esc 返回";
            foot.alignment = TextAnchor.MiddleLeft;
            foot.color = PrototypeUiKit.Gold;

            version = MenuUi.Label(root, font, RefW - 36f - 360f, RefH - 24f - 26f, 360f, 26f, FooterFont);
            version.alignment = TextAnchor.MiddleRight;
            version.color = PrototypeUiKit.Paper;
            version.text = "v" + Application.version;
        }

        private static void BuildBackground(RectTransform root, Texture2D background)
        {
            Image backdrop = PrototypeUiKit.Fill(PrototypeUiKit.NewRect(root, "RoomBackground"), PrototypeUiKit.Ink, false);
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = Vector2.zero;
            backdrop.rectTransform.offsetMax = Vector2.zero;

            if (background != null)
            {
                var art = new GameObject("RoomArt", typeof(RectTransform), typeof(RawImage));
                art.transform.SetParent(root, false);
                var rect = (RectTransform)art.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var image = art.GetComponent<RawImage>();
                image.texture = background;
                image.color = Color.white;
                image.raycastTarget = false;
                var fit = art.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = (float)background.width / background.height;
            }

            // 压暗房间截图，让纸卡与木按钮成为视觉中心；操作栏落在底部，下半屏不再空。
            Image dim = Block(root, "RoomDim", 0f, 0f, RefW, RefH, new Color(PrototypeUiKit.Ink.r, PrototypeUiKit.Ink.g, PrototypeUiKit.Ink.b, .40f));
            dim.raycastTarget = false;

            Block(root, "GoldFrameTop", 20f, 20f, RefW - 40f, 2f, PrototypeUiKit.Gold);
            Block(root, "GoldFrameBottom", 20f, RefH - 22f, RefW - 40f, 2f, PrototypeUiKit.Gold);
            Block(root, "GoldFrameLeft", 20f, 20f, 2f, RefH - 40f, PrototypeUiKit.Gold);
            Block(root, "GoldFrameRight", RefW - 22f, 20f, 2f, RefH - 40f, PrototypeUiKit.Gold);
        }

        private void BuildTitleCard(Font font, RectTransform root)
        {
            titleCard = MenuUi.Card(root, "TitleCard", CardX, CardY, CardW, CardH);
            var image = titleCard.GetComponent<Image>();
            image.color = PrototypeUiKit.Paper;
            PrototypeUiKit.ApplyPaper(image);

            const float fold = 18f;
            Block(titleCard, "Fold", CardW - fold, 0f, fold, fold, PrototypeUiKit.Tan);
            Block(titleCard, "FoldLeft", CardW - fold, 0f, 2f, fold, PrototypeUiKit.Deep);
            Block(titleCard, "FoldBottom", CardW - fold, fold - 2f, fold, 2f, PrototypeUiKit.Deep);

            var kicker = MenuUi.Label(titleCard, font, 30f, 24f, CardW - 60f, 28f, KickerFont);
            kicker.text = "校园生活 · 像素角色扮演";
            kicker.alignment = TextAnchor.MiddleCenter;
            kicker.color = PrototypeUiKit.WoodDark;
            kicker.verticalOverflow = VerticalWrapMode.Overflow;

            var title = MenuUi.Label(titleCard, font, 30f, 54f, CardW - 60f, 90f, TitleFont);
            title.text = "青春卡牌";
            title.alignment = TextAnchor.MiddleCenter;
            title.color = PrototypeUiKit.Deep;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;

            Block(titleCard, "TitleRule", (CardW - 360f) * .5f, 148f, 360f, 2f, PrototypeUiKit.Gold);

            var sub = MenuUi.Label(titleCard, font, 30f, 166f, CardW - 60f, 28f, KickerFont);
            sub.text = "从入学第一天，写下自己的成长故事";
            sub.alignment = TextAnchor.MiddleCenter;
            sub.color = PrototypeUiKit.WoodDark;
            sub.verticalOverflow = VerticalWrapMode.Overflow;

            titleGroup = titleCard.gameObject.AddComponent<CanvasGroup>();
        }

        private void BuildActions(Font font, RectTransform root)
        {
            // 底部木栏：wood 底 + 2px ink 外框 + 左上 tan / 右下 wood-dark 内高光 + 顶部 2px 金线。
            Image bar = PrototypeUiKit.Solid(root, "ActionBar", ActionBarX, ActionBarY, ActionBarW, ActionBarH, PrototypeUiKit.Wood);
            PrototypeUiKit.ApplyWood(bar);
            PrototypeUiKit.AddOutline(bar.rectTransform, PrototypeUiKit.Ink, 2f);
            PrototypeUiKit.Solid(bar.rectTransform, "ActionBarGoldLine", 0f, 0f, ActionBarW, 2f, PrototypeUiKit.Gold);

            float barX = PrimaryX1 - ActionBarX;
            float barY = PrimaryY - ActionBarY;
            float secondaryRelY = SecondaryY - ActionBarY;

            startButton = MakeAction(bar.rectTransform, font, barX, barY, PrimaryW, PrimaryH, "经典小学章", () => StartRequested?.Invoke(), false);
            continueButton = MakeAction(bar.rectTransform, font, PrimaryX2 - ActionBarX, barY, PrimaryW, PrimaryH, "继续经典档", () => ContinueRequested?.Invoke(), false);
            continueButton.gameObject.SetActive(false);

            summaryRect = MenuUi.Label(bar.rectTransform, font, SummaryX - ActionBarX, SummaryY - ActionBarY, SummaryW, SummaryH, SecondaryFont).rectTransform;
            summary = summaryRect.GetComponent<Text>();
            summary.alignment = TextAnchor.MiddleLeft;
            summary.color = PrototypeUiKit.PaperHi;
            summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            summary.verticalOverflow = VerticalWrapMode.Overflow;
            summary.lineSpacing = .70f;
            summary.text = "正在检查存档…";

            loadButton = MakeAction(bar.rectTransform, font, SecondaryX1 - ActionBarX, secondaryRelY, SecondaryW, SecondaryH, "读取存档", () => LoadRequested?.Invoke(), false);
            settingsButton = MakeAction(bar.rectTransform, font, SecondaryX2 - ActionBarX, secondaryRelY, SecondaryW, SecondaryH, "设置", () => SettingsRequested?.Invoke(), false);
            quitButton = MakeAction(bar.rectTransform, font, SecondaryX3 - ActionBarX, secondaryRelY, SecondaryW, SecondaryH, "退出游戏", () => QuitRequested?.Invoke(), false);

            LayoutActions(false);
        }

        private Button MakeAction(RectTransform parent, Font font, float x, float y, float w, float h, string label, Action click, bool primary)
        {
            var button = MenuUi.Button(parent, font, x, y, w, h, click);
            var text = button.GetComponentInChildren<Text>();
            PrototypeUiKit.StripPixelText(text);
            text.text = label;
            text.fontSize = primary ? PrimaryFont : SecondaryFont;
            text.color = PrototypeUiKit.Paper;
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var pixel = button.GetComponent<PixelButton>();
            pixel.animateScale = false;
            pixel.hoverOnlyVisual = true;
            pixel.pressedOffsetY = 2f;
            pixel.solidDisabled = Desaturate(PrototypeUiKit.Wood, .72f);
            pixel.RefreshSelectionVisual();

            PrototypeUiKit.AddOutline((RectTransform)button.transform, PrototypeUiKit.Ink, 2f);

            var focus = button.gameObject.AddComponent<MenuFocusIndicator>();
            focus.indicatorFontSize = primary ? PrimaryFont : SecondaryFont;
            focus.indicatorWidth = primary ? 26f : 20f;
            focus.indicatorHeight = h;
            focus.indicatorX = primary ? 8f : 6f;
            focus.outlineDistance = 2f;
            return button;
        }

        private void ApplyMainMenuPresentation(RectTransform bar, Font font)
        {
            // MainMenuScene contains a serialized view. Keep it and all existing listeners, but give it
            // the same presentation as the code-created fallback instead of requiring a prefab rebuild.
            if (GetComponent<CanvasScaler>() != null && GetComponent<SettingsCanvasFitView>() == null)
                gameObject.AddComponent<SettingsCanvasFitView>();

            if (titleCard != null)
            {
                foreach (var label in titleCard.GetComponentsInChildren<Text>(true))
                {
                    switch (label.text)
                    {
                        case "学生成长物语": label.text = "青春卡牌"; break;
                        case "2D PIXEL / STUDENT LIFE": label.text = "校园生活 · 像素角色扮演"; break;
                        case "学生成长 · 地图探索 · 卡牌挑战": label.text = "从入学第一天，写下自己的成长故事"; break;
                    }
                }
            }

            if (transform.Find("RoomDim")?.GetComponent<Image>() is Image dim)
            {
                var color = dim.color;
                color.a = .40f;
                dim.color = color;
            }

            if (summaryRect != null)
                MenuUi.Place(summaryRect, SummaryX - ActionBarX, SummaryY - ActionBarY, SummaryW, SummaryH);

            var recommended = MenuUi.Label(bar, font, 28f, 22f, 450f, 32f, SecondaryFont);
            recommended.name = "RecommendedEntryLabel";
            recommended.text = "推荐开局 · 小学第一周";
            recommended.color = PrototypeUiKit.PaperHi;
            recommended.alignment = TextAnchor.MiddleLeft;

            PlaceClassicAction(startButton, PrimaryX1, PrimaryY, PrimaryW, PrimaryH, "经典小学章");
            PlaceClassicAction(continueButton, PrimaryX2, PrimaryY, PrimaryW, PrimaryH, "继续经典档");
            PlaceClassicAction(loadButton, SecondaryX1, SecondaryY, SecondaryW, SecondaryH, null);
            PlaceClassicAction(settingsButton, SecondaryX2, SecondaryY, SecondaryW, SecondaryH, null);
            PlaceClassicAction(quitButton, SecondaryX3, SecondaryY, SecondaryW, SecondaryH, null);
        }

        private static void PlaceClassicAction(Button button, float x, float y, float width, float height, string caption)
        {
            if (button == null) return;
            MenuUi.Place((RectTransform)button.transform, x - ActionBarX, y - ActionBarY, width, height);
            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null) return;
            if (caption != null) label.text = caption;
            label.fontSize = SecondaryFont;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(10f, 4f);
            label.rectTransform.offsetMax = new Vector2(-10f, -4f);
        }

        private void LayoutActions(bool hasSave)
        {
            // 方案 B 固定坐标：开始按钮保持原位，仅控制「继续」显隐，不再按存档上下重排。
            continueButton.gameObject.SetActive(hasSave);
            if (hasSave)
            {
                MenuUi.Place((RectTransform)continueButton.transform, PrimaryX2 - ActionBarX, PrimaryY - ActionBarY, PrimaryW, PrimaryH);
            }
        }

        private static string BuildSaveLine(SaveSlotSummary latest, MenuTextService text)
        {
            string location;
            switch (latest.LocationId)
            {
                case "location_home": location = "家"; break;
                case "location_school": location = "学校"; break;
                case "location_shop": location = "商店"; break;
                case "location_park": location = "公园"; break;
                default: location = string.IsNullOrEmpty(latest.LocationId) ? "未知地点" : latest.LocationId; break;
            }

            string prefix = text == null ? "存档：" : text.Pick("存档：", "Save: ");
            return prefix + "第 " + latest.Day + " 天 · " + TimeActionRules.GetPeriodDisplayName(latest.Period) + " · " + location;
        }

        private static string Compact(string firstLine, string secondLine, int maxCharacters)
        {
            string combined = string.IsNullOrEmpty(secondLine) ? firstLine : firstLine + "\n" + secondLine;
            if (combined.Length <= maxCharacters)
            {
                return combined;
            }

            return combined.Substring(0, Mathf.Max(0, maxCharacters - 1)) + "…";
        }

        private static Color Desaturate(Color color, float saturation)
        {
            Color.RGBToHSV(color, out float hue, out float s, out float value);
            return Color.HSVToRGB(hue, s * saturation, value);
        }

        private static Image Block(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            Image image = PrototypeUiKit.Solid(parent, name, x, y, w, h, color);
            image.raycastTarget = false;
            return image;
        }

        private void PlayTitleIntro()
        {
            if (titleCard == null || titleGroup == null)
            {
                return;
            }

            Vector2 basePosition = titleCard.anchoredPosition;
            titleGroup.alpha = 0f;
            titleCard.anchoredPosition = basePosition + new Vector2(0f, -9f);
            StartCoroutine(IntroRoutine(basePosition));
        }

        private IEnumerator IntroRoutine(Vector2 basePosition)
        {
            // 0.12s、两帧跳变：opacity 0→0.5→1，位移 9→4.5→0（原型 4px 在 1920 下约 9）。
            yield return new WaitForSecondsRealtime(.06f);
            titleGroup.alpha = .5f;
            titleCard.anchoredPosition = basePosition + new Vector2(0f, -4.5f);
            yield return new WaitForSecondsRealtime(.06f);
            titleGroup.alpha = 1f;
            titleCard.anchoredPosition = basePosition;
        }
    }
}
