using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class MapDialogueView : MonoBehaviour
    {
        private const string HintColor = "#59694A";

        public UIThemeConfig theme;
        public GameObject panelRoot;
        public PixelPanel panelStyle;
        public CanvasGroup canvasGroup;
        public Image eventIcon;
        public PixelPanel choicePanelStyle;
        public PixelPanel rewardPanelStyle;
        public Image choiceIcon;
        public Image rewardIcon;
        public Text titleText;
        public Text bodyText;
        public Text choiceText;
        public Text rewardText;
        public Button closeButton;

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

        public void BuildDefaultLayout(RectTransform parent)
        {
            if (parent == null || titleText != null)
            {
                return;
            }

            panelRoot = gameObject;
            panelRoot.name = "MapDialogueView";

            RectTransform panelRect = panelRoot.transform as RectTransform;
            if (panelRect == null)
            {
                return;
            }

            panelRect.SetParent(parent, false);
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 88f);
            panelRect.sizeDelta = new Vector2(760f, 286f);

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
            panelStyle.applyOnAwake = false;
            canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panelRoot);

            eventIcon = CreateIcon("EventIcon", panelRect);
            SetRect(eventIcon.rectTransform, new Vector2(24f, 218f), new Vector2(42f, 42f), Vector2.zero);

            titleText = CreateText("Title", panelRect, string.Empty, 24, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(titleText.rectTransform, new Vector2(78f, 226f), new Vector2(520f, 34f), Vector2.zero);

            bodyText = CreateText("Body", panelRect, string.Empty, 18, FontStyle.Normal, TextAnchor.UpperLeft);
            bodyText.supportRichText = true;
            bodyText.lineSpacing = 1.08f;
            SetRect(bodyText.rectTransform, new Vector2(28f, 132f), new Vector2(704f, 78f), Vector2.zero);

            RectTransform choicePanel = CreateInfoPanel("ChoicePanel", panelRect, out choicePanelStyle);
            SetRect(choicePanel, new Vector2(28f, 78f), new Vector2(704f, 42f), Vector2.zero);
            choiceIcon = CreateIcon("ChoiceIcon", choicePanel);
            SetRect(choiceIcon.rectTransform, new Vector2(14f, 8f), new Vector2(24f, 24f), Vector2.zero);

            choiceText = CreateText("Choice", choicePanel, string.Empty, 17, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(choiceText.rectTransform, new Vector2(50f, 7f), new Vector2(628f, 26f), Vector2.zero);

            RectTransform rewardPanel = CreateInfoPanel("RewardPanel", panelRect, out rewardPanelStyle);
            SetRect(rewardPanel, new Vector2(28f, 30f), new Vector2(560f, 40f), Vector2.zero);
            rewardIcon = CreateIcon("RewardIcon", rewardPanel);
            SetRect(rewardIcon.rectTransform, new Vector2(14f, 8f), new Vector2(22f, 22f), Vector2.zero);

            rewardText = CreateText("Reward", rewardPanel, string.Empty, 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(rewardText.rectTransform, new Vector2(50f, 7f), new Vector2(484f, 24f), Vector2.zero);

            closeButton = CreateButton("CloseButton", panelRect, "继续");
            SetRect(closeButton.transform as RectTransform, new Vector2(626f, 28f), new Vector2(104f, 38f), Vector2.zero);
            closeButton.onClick.AddListener(Hide);

            PanelIntroEffect.Attach(panelRoot, 6f);
            ApplyStyle();
            Hide();
        }

        public void Show(ActivityResult result)
        {
            if (result == null || result.linkedEvent == null)
            {
                Hide();
                return;
            }

            ResolveReferences();
            SetVisible(true);

            GameEventData eventData = result.linkedEvent;
            SetText(titleText, string.IsNullOrEmpty(eventData.title) ? ResolveActivityName(result) : eventData.title);
            SetText(bodyText, FormatBody(eventData));
            SetText(choiceText, FormatChoice(result.selectedChoice));
            SetText(rewardText, FormatRewards(result));
            ApplyEventIcon(eventData);
            ApplyStyle();
        }

        public void Hide()
        {
            SetVisible(false);
        }

        public void ApplyStyle()
        {
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            if (panelStyle != null)
            {
                panelStyle.applyOnAwake = false;
                panelStyle.enabled = false;
            }

            Image background = panelRoot == null ? null : panelRoot.GetComponent<Image>();
            if (background != null)
            {
                CampusJournalUi.ApplyWindow(background, CampusJournalUi.Paper);
            }

            ApplyInfoPanel(choicePanelStyle, CampusJournalUi.Wood);
            ApplyInfoPanel(rewardPanelStyle, CampusJournalUi.Sage);
            ApplyEventText(titleText, 22, CampusJournalUi.Ink, true);
            ApplyEventText(bodyText, 16, CampusJournalUi.Ink, false);
            ApplyEventText(choiceText, 15, CampusJournalUi.Ink, true);
            ApplyEventText(rewardText, 15, CampusJournalUi.Ink, true);
            ApplyIcon(choiceIcon, resolved.confirmIcon, CampusJournalUi.Accent);
            ApplyIcon(rewardIcon, resolved.inventoryIcon ?? resolved.moneyIcon, CampusJournalUi.Theme.gold);
            if (closeButton != null)
            {
                CampusJournalUi.ApplyButton(closeButton, true);
                ApplyEventText(closeButton.GetComponentInChildren<Text>(true), 15, CampusJournalUi.Ink, true);
            }
        }

        private void ApplyEventIcon(GameEventData eventData)
        {
            if (eventIcon == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            ApplyIcon(eventIcon, eventData.icon != null ? eventData.icon : resolved.relationIcon, resolved.bodyText);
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

        private static string FormatBody(GameEventData eventData)
        {
            string body = eventData == null || string.IsNullOrEmpty(eventData.description)
                ? "事件已经触发。"
                : eventData.description;
            return WrapValue(body);
        }

        private static string FormatChoice(EventChoiceData selectedChoice)
        {
            string choice = selectedChoice == null || string.IsNullOrEmpty(selectedChoice.choiceText)
                ? "系统已完成默认处理。"
                : selectedChoice.choiceText;
            return "行动  " + choice;
        }

        private static string FormatRewards(ActivityResult result)
        {
            string rewards = result == null ? string.Empty : MapInteractionPromptFormatter.BuildRewardPreview(result.rewards);
            return "获得  " + (string.IsNullOrEmpty(rewards) ? "无额外奖励" : rewards);
        }

        private static string ResolveActivityName(ActivityResult result)
        {
            return result == null || result.activityData == null || string.IsNullOrEmpty(result.activityData.displayName)
                ? "事件"
                : result.activityData.displayName;
        }

        private static string WrapValue(string value)
        {
            return "<color=" + HintColor + ">" + value + "</color>";
        }

        private static void ApplyInfoPanel(PixelPanel panel, Color color)
        {
            if (panel != null && panel.background != null)
            {
                panel.applyOnAwake = false;
                panel.enabled = false;
                CampusJournalUi.ApplySurface(panel.background, color);
            }
        }

        private static void ApplyEventText(Text label, int fontSize, Color color, bool bold)
        {
            if (label != null)
            {
                label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                CampusJournalUi.ApplyLabel(label, fontSize, color);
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

        private static RectTransform CreateInfoPanel(string name, RectTransform parent, out PixelPanel panel)
        {
            GameObject panelObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = panelObject.transform as RectTransform;
            rect.SetParent(parent, false);

            Image background = panelObject.AddComponent<Image>();
            background.raycastTarget = false;
            panel = panelObject.AddComponent<PixelPanel>();
            panel.background = background;
            panel.variant = GameUiPanelVariant.Dark;
            panel.applyOnAwake = false;
            return rect;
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
            PixelText pixelText = text.GetComponent<PixelText>();
            if (pixelText != null)
            {
                pixelText.applyOnAwake = false;
            }

            return text;
        }

        private Button CreateButton(string name, RectTransform parent, string label)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = buttonObject.transform as RectTransform;
            rect.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            Text text = CreateText("Text", rect, label, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            PixelButton pixelButton = buttonObject.AddComponent<PixelButton>();
            pixelButton.background = image;
            pixelButton.labelText = text;
            pixelButton.theme = theme;
            pixelButton.ApplyStyle();
            return button;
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

        private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 anchor)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 0f);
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
