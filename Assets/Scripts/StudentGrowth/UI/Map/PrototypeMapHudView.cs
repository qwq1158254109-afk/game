using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 原型 HUD：左上身份卡（头像 / 日期 / 行动点）、右上金钱与地点、
    /// 左下精力条 + 四档表情、条件警告、右下 Esc 菜单。
    /// 版式基准为 640×480 原型的 1.5 倍（地图画布 1280×720），字号 12 / 24。
    /// </summary>
    public sealed class PrototypeMapHudView : MonoBehaviour
    {
        private const int SmallSize = 12;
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
        public Image energyFill;
        public Image[] dotFills = new Image[3];
        public RectTransform warningRoot;
        public Button menuButton;
        public Image periodIcon;
        public Image portraitImage;

        private Sprite portraitSprite;
        private Sprite[] periodIcons = new Sprite[4];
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
            ApplyWood(transform.Find("IdentityPanel") as RectTransform, resolved);
            ApplyWood(transform.Find("PlacePanel") as RectTransform, resolved);
            ApplyWood(transform.Find("EnergyPanel") as RectTransform, resolved);
            ApplyWood(transform.Find("MenuButton") as RectTransform, resolved);

            ApplyLabel(dateText, resolved, SmallSize, PaperHi);
            ApplyLabel(faceLabelText, resolved, SmallSize, PaperHi);
            ApplyLabel(moneyText, resolved, SmallSize, Gold);
            ApplyLabel(locationText, resolved, SmallSize, Gold);
            ApplyLabel(energyValueText, resolved, SmallSize, PaperHi);
            ApplyLabel(warningText, resolved, SmallSize, Red);

            portraitSprite = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/pink_player_idle_256");
            periodIcons[0] = Resources.Load<Sprite>("StudentGrowth/TimeAction/morning-icon");
            periodIcons[1] = Resources.Load<Sprite>("StudentGrowth/TimeAction/afternoon-icon");
            periodIcons[2] = Resources.Load<Sprite>("StudentGrowth/TimeAction/evening-icon");
            periodIcons[3] = Resources.Load<Sprite>("StudentGrowth/TimeAction/night-icon");

            if (portraitImage != null)
            {
                portraitImage.sprite = portraitSprite;
                portraitImage.enabled = portraitSprite != null;
                portraitImage.preserveAspect = true;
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
                fill.sizeDelta = new Vector2(154f * ratio, 8f);
            }

            int remaining = time == null ? 0 : time.RemainingDailyActionPoints;
            for (int i = 0; i < dotFills.Length; i++)
            {
                if (dotFills[i] != null)
                {
                    dotFills[i].color = i < remaining ? Gold : WoodDark;
                }
            }

            if (periodIcon != null)
            {
                Sprite icon = TimeIcon(time == null ? TimePeriod.Morning : time.currentPeriod);
                periodIcon.sprite = icon;
                periodIcon.enabled = icon != null;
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
            RectTransform identity = Panel(root, "IdentityPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin), new Vector2(168f, 60f));
            periodIcon = RectImage(identity, "PeriodIcon", 8f, 8f, 32f, 32f, Color.white).GetComponent<Image>();
            periodIcon.preserveAspect = true;

            dateText = Label(identity, "DateText", new Vector2(48f, 8f), new Vector2(112f, 14f), "第 1 天 · 早晨", TextAnchor.MiddleLeft);
            for (int i = 0; i < dotFills.Length; i++)
            {
                RectTransform dot = RectImage(identity, "Dot" + i, 48f + i * 18f, 34f, 12f, 12f, Ink);
                dotFills[i] = RectImage(dot, "Fill", 1f, 1f, 10f, 10f, Gold).GetComponent<Image>();
            }

            RectTransform place = Panel(root, "PlacePanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Margin, -Margin), new Vector2(156f, 48f));
            RectTransform coin = RectImage(place, "Coin", 8f, 8f, 10f, 10f, Gold);
            RectImage(coin, "CoinInner", 2f, 2f, 6f, 6f, Ink);
            moneyText = Label(place, "MoneyText", new Vector2(24f, 5f), new Vector2(120f, 14f), "¥0", TextAnchor.MiddleLeft);
            locationText = Label(place, "LocationText", new Vector2(8f, 26f), new Vector2(140f, 14f), "地图", TextAnchor.MiddleLeft);

            RectTransform energy = Panel(root, "EnergyPanel", Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(240f, 72f));
            portraitImage = RectImage(energy, "Portrait", 8f, 8f, 56f, 56f, Color.white).GetComponent<Image>();
            portraitImage.preserveAspect = true;
            faceLabelText = Label(energy, "FaceLabel", new Vector2(72f, 8f), new Vector2(60f, 14f), "平静", TextAnchor.MiddleLeft);
            energyValueText = Label(energy, "EnergyValue", new Vector2(132f, 8f), new Vector2(100f, 14f), "精力 0", TextAnchor.MiddleRight);

            RectTransform track = RectImage(energy, "EnergyTrack", 72f, 42f, 156f, 10f, Ink);
            RectImage(track, "EnergyTrackInner", 1f, 1f, 154f, 8f, Deep);
            energyFill = RectImage(track, "EnergyFill", 1f, 1f, 0f, 8f, Gold).GetComponent<Image>();

            warningRoot = Panel(root, "Warning", Vector2.zero, Vector2.zero, new Vector2(Margin, 108f), new Vector2(336f, 24f));
            warningRoot.GetComponent<Image>().color = Ink;
            RectImage(warningRoot, "WarningBorderLeft", 0f, 0f, 2f, 24f, Red);
            RectImage(warningRoot, "WarningBorderRight", 334f, 0f, 2f, 24f, Red);
            warningText = Label(warningRoot, "WarningText", new Vector2(8f, 5f), new Vector2(320f, 14f), string.Empty, TextAnchor.MiddleLeft);
            warningRoot.gameObject.SetActive(false);

            RectTransform menu = Panel(root, "MenuButton", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin, Margin), new Vector2(96f, 24f));
            menuButton = menu.gameObject.AddComponent<Button>();
            menuButton.targetGraphic = menu.GetComponent<Image>();
            Label(menu, "MenuLabel", new Vector2(0f, 5f), new Vector2(96f, 14f), "[Esc] 菜单", TextAnchor.MiddleCenter);
        }

        private Sprite TimeIcon(TimePeriod period)
        {
            int index = Mathf.Clamp((int)period, 0, periodIcons.Length - 1);
            return periodIcons[index];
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

        private static void ApplyWood(RectTransform target, UIThemeConfig theme)
        {
            if (target == null)
            {
                return;
            }

            Image image = target.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GameUiStyle.GetSolidSprite();
                image.type = Image.Type.Simple;
                image.color = Wood;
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
            image.sprite = GameUiStyle.GetSolidSprite();
            image.color = Ink;
            image.raycastTarget = false;
            AddEdges(rect, size);
            return rect;
        }

        private static void AddEdges(RectTransform rect, Vector2 size)
        {
            RectImage(rect, "EdgeTop", 0f, 0f, size.x, 1f, Ink);
            RectImage(rect, "EdgeBottom", 0f, size.y - 1f, size.x, 1f, Ink);
            RectImage(rect, "EdgeLeft", 0f, 0f, 1f, size.y, Ink);
            RectImage(rect, "EdgeRight", size.x - 1f, 0f, 1f, size.y, Ink);
            RectImage(rect, "HighlightTop", 1f, 1f, size.x - 2f, 1f, Tan);
            RectImage(rect, "HighlightLeft", 1f, 1f, 1f, size.y - 2f, Tan);
            RectImage(rect, "ShadeBottom", 1f, size.y - 2f, size.x - 2f, 1f, WoodDark);
            RectImage(rect, "ShadeRight", size.x - 2f, 1f, 1f, size.y - 2f, WoodDark);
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
