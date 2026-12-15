using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed partial class MainMenuView
    {
        public event Action CoverContinueRequested;
        private Button coverContinue, coverSettings, coverQuit;
        private Texture2D coverShade;
        private static readonly Color CoverInk = new Color32(48, 29, 23, 255);
        private static readonly Color CoverPaper = new Color32(255, 239, 208, 255);
        private static readonly Color CoverGold = new Color32(240, 208, 155, 255);

        private bool BuildDeskCover(Font font, RectTransform oldBar)
        {
            var cover = Resources.Load<Texture2D>("StudentGrowth/UI/TitleDeskCover");
            if (cover == null) return false;
            var root = (RectTransform)transform;
            var screen = MenuUi.Panel("DeskTitleScreen", root, CoverInk);
            screen.GetComponent<Image>().raycastTarget = false;
            var stage = PrototypeUiKit.NewRect(screen, "DeskTitleLayout");
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
            stage.sizeDelta = new Vector2(RefW, RefH);
            stage.anchoredPosition = Vector2.zero;
            CoverImage(stage, "ApprovedDeskCover", cover);
            CoverImage(stage, "LeftLegibilityShade", coverShade = CreateCoverShade());

            // Hide only the typography and four actions while writing the name. Keep the real cover.
            stage = PrototypeUiKit.Place(stage, "DeskTitleActions", 0, 0, RefW, RefH);
            oldBar.gameObject.SetActive(false);
            if (titleCard != null) titleCard.gameObject.SetActive(false);
            titleCard = PrototypeUiKit.NewRect(stage, "DeskTitleTypography");
            MenuUi.Place(titleCard, 150, 225, 620, 215);
            titleGroup = titleCard.gameObject.AddComponent<CanvasGroup>();
            Block(titleCard, "SeasonRule", 0, 24, 32, 2, CoverGold);
            CoverLabel(titleCard, font, "春季学期 · 校园首周", 46, 6, 500, 37, 21, CoverGold);
            CoverLabel(titleCard, font, "青春卡牌", 0, 52, 620, 123, 105, CoverPaper).fontStyle = FontStyle.Bold;
            CoverLabel(titleCard, font, "把日常过成手里的牌。", 2, 176, 600, 33, 24, CoverPaper);

            weekMainActions = stage.gameObject.AddComponent<CanvasGroup>();
            weekEntry = CoverAction(stage, font, "CampusWeekEntry", "开始游戏", 493, true,
                "paper", () => WeekMenuRequested?.Invoke());
            coverContinue = CoverAction(stage, font, "DeskTitleContinue", "继续游戏", 570, false,
                "confirm", () => CoverContinueRequested?.Invoke());
            coverSettings = CoverAction(stage, font, "DeskTitleSettings", "设置", 647, false,
                "paper", () => SettingsRequested?.Invoke());
            coverQuit = CoverAction(stage, font, "DeskTitleQuit", "退出游戏", 724, false,
                "back", () => QuitRequested?.Invoke());
            SetCoverContinue(false);

            if (FindFirstObjectByType<AudioListener>() == null)
                screen.gameObject.AddComponent<AudioListener>();
            return true;
        }

        private Button CoverAction(RectTransform parent, Font font, string id, string label, float y,
            bool primary, string cue, Action action)
        {
            const float x = 150, w = 338, h = 65;
            if (primary) Block(parent, "StartShadow", x + 5, y + 5, w, h, new Color32(143, 94, 61, 255));
            var rect = MenuUi.Card(parent, id, x, y, w, h);
            var fill = rect.GetComponent<Image>();
            fill.color = Color.white;
            var choice = rect.gameObject.AddComponent<Button>();
            choice.targetGraphic = fill;
            var colors = choice.colors;
            colors.normalColor = primary ? CoverGold : new Color(1f, .82f, .59f, 0f);
            colors.highlightedColor = primary ? (Color)new Color32(255, 227, 170, 255) : new Color32(227, 176, 120, 42);
            colors.selectedColor = primary ? (Color)new Color32(255, 227, 170, 255) : new Color32(227, 176, 120, 55);
            colors.pressedColor = primary ? (Color)new Color32(214, 170, 111, 255) : new Color32(227, 176, 120, 72);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = .09f;
            choice.colors = colors;
            Color labelColor = primary ? CoverInk : CoverPaper;
            var mark = Block(rect, "ChoiceMark", 17, 28, 8, 8, primary ? (Color)new Color32(147, 92, 64, 255) : CoverGold);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            CoverLabel(rect, font, label, 42, 0, 245, h, 27, labelColor).name = "Caption";
            CoverLabel(rect, font, primary ? "→" : "›", w - 40, 0, 30, h, 31, labelColor).name = "Arrow";
            if (!primary) Block(rect, "ChoiceRule", 0, h - 1, w, 1, new Color32(226, 178, 129, 95));
            choice.onClick.AddListener(() =>
            {
                if (!choice.IsInteractable()) return;
                Sfx.Play("UI/TitleDesk/title_" + cue);
                action();
            });
            return choice;
        }

        public void SetCoverContinue(bool hasSave)
        {
            if (coverContinue == null) return;
            coverContinue.interactable = hasSave;
            Color disabledLabel = new Color32(165, 140, 116, 255);
            foreach (var label in coverContinue.GetComponentsInChildren<Text>())
                label.color = hasSave ? CoverPaper : disabledLabel;
            coverContinue.transform.Find("ChoiceMark").GetComponent<Image>().color = hasSave ? CoverGold : disabledLabel;
            CoverNav(weekEntry, coverQuit, hasSave ? coverContinue : coverSettings);
            CoverNav(coverContinue, weekEntry, coverSettings);
            CoverNav(coverSettings, hasSave ? coverContinue : weekEntry, coverQuit);
            CoverNav(coverQuit, coverSettings, weekEntry);
        }

        private static void CoverNav(Button button, Selectable previous, Selectable next)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = previous, selectOnDown = next, selectOnLeft = previous, selectOnRight = next };
        }

        private static Text CoverLabel(RectTransform parent, Font font, string value, float x, float y,
            float width, float height, int size, Color color)
        {
            var label = MenuUi.Label(parent, font, x, y, width, height, size);
            label.text = value;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static void CoverImage(RectTransform parent, string name, Texture2D texture)
        {
            var rect = PrototypeUiKit.NewRect(parent, name);
            MenuUi.Place(rect, 0, 0, RefW, RefH);
            var art = rect.gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
        }

        private static Texture2D CreateCoverShade()
        {
            const int width = 128;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false)
                { name = "DeskTitleRuntimeShade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var colors = new Color32[width];
            for (int i = 0; i < width; i++)
            {
                float x = i / (width - 1f);
                byte alpha = (byte)Mathf.RoundToInt(215f * (1f - Mathf.SmoothStep(0f, 1f, x / .57f)));
                colors[i] = new Color32(35, 23, 21, alpha);
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            if (coverShade != null) Destroy(coverShade);
        }
    }
}
