using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public static class CampusJournalUi
    {
        private const string ThemePath = "StudentGrowth/UI/CampusJournalTheme";
        private static UIThemeConfig theme;

        public static UIThemeConfig Theme
        {
            get
            {
                if (theme == null)
                {
                    theme = GameUiStyle.ResolveTheme(Resources.Load<UIThemeConfig>(ThemePath));
                }

                return theme;
            }
        }

        public static Color Paper => Theme.panelBackground;
        public static Color Wood => Theme.buttonNormal;
        public static Color Frame => Theme.panelBorder;
        public static Color Ink => Theme.bodyText;
        public static Color MutedInk => Theme.disabledText;
        public static Color Accent => Theme.success;
        public static Color Cream => Theme.buttonHover;
        public static Color Sage => Theme.buttonSelected;
        public static Color Divider => Theme.hintText;

        public static void ApplySurface(Image image, Color color, bool acceptsPointer = false)
        {
            GameUiStyle.ApplyPanelSprite(image, null, color);
            image.raycastTarget = acceptsPointer;
            PrototypeUiKit.AddOutline(image.rectTransform, Frame, Theme.panelBorderThickness);
        }

        public static Image Surface(RectTransform parent, string name, float x, float y,
            float width, float height, Color color, bool acceptsPointer = false)
        {
            Image image = PrototypeUiKit.Solid(parent, name, x, y, width, height, color);
            ApplySurface(image, color, acceptsPointer);
            return image;
        }

        public static void ApplyWindow(Image image, Color color, bool acceptsPointer = true)
        {
            ApplySurface(image, color, acceptsPointer);
            // Hard-edged bevel gives the in-game windows depth without blurring the pixel art.
            PrototypeUiKit.AddInsetFrame(image.rectTransform, Cream, Divider, 3f, 1f);
        }

        public static Sprite ItemIcon(ItemData item, Sprite fallback)
        {
            if (item == null)
            {
                return fallback;
            }

            if (item.icon != null)
            {
                return item.icon;
            }

            Sprite icon = string.IsNullOrEmpty(item.imagePath) ? null : GameArtAssetCatalog.LoadSprite(item.imagePath);
            if (icon == null && !string.IsNullOrEmpty(item.itemId)
                && GameArtAssetCatalog.TryGetItemIconPath(item.itemId, out string path))
            {
                icon = GameArtAssetCatalog.LoadSprite(path);
            }

            return icon != null ? icon : fallback;
        }

        public static Button Button(RectTransform rect, bool wooden = false)
        {
            Button button = rect.gameObject.AddComponent<Button>();
            ApplyButton(button, wooden);
            return button;
        }

        public static void ApplyButton(Button button, bool wooden = false)
        {
            if (button.TryGetComponent(out PixelButton legacy) && legacy.enabled)
            {
                legacy.applyOnAwake = false;
                legacy.enabled = false;
            }

            var rect = (RectTransform)button.transform;
            Image image = button.targetGraphic as Image ?? rect.GetComponent<Image>()
                ?? PrototypeUiKit.Fill(rect, Color.white, true);
            ApplySurface(image, Color.white, true);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            SetButtonState(button, false, wooden);
        }

        public static Button Button(RectTransform parent, string name, float x, float y,
            float width, float height, string value, Action clicked, bool wooden = false)
        {
            RectTransform rect = PrototypeUiKit.Place(parent, name, x, y, width, height);
            Button button = Button(rect, wooden);
            Label(rect, "Label", 0f, 0f, width, height, value, Theme.buttonTextSize, Ink, TextAnchor.MiddleCenter);
            button.onClick.AddListener(() => clicked());
            return button;
        }

        public static void SetButtonState(Button button, bool active, bool wooden = false)
        {
            ColorBlock colors = Theme.CreateButtonColorBlock();
            colors.normalColor = active ? Sage : wooden ? Wood : Paper;
            colors.highlightedColor = active ? Color.Lerp(Sage, Cream, 0.35f) : Cream;
            colors.selectedColor = FocusColor;
            button.colors = colors;
        }

        public static RectTransform ProgressBar(RectTransform parent, string name, float x, float y,
            float width, float height, Color fillColor)
        {
            Image track = Surface(parent, name, x, y, width, height, Divider);
            return PrototypeUiKit.Solid(track.rectTransform, "Fill", 2f, 2f, 0f, height - 4f, fillColor).rectTransform;
        }

        public static void SetProgress(RectTransform fill, float value, float maximum)
        {
            float ratio = maximum > 0f ? Mathf.Clamp01(value / maximum) : 0f;
            float width = ((RectTransform)fill.parent).sizeDelta.x - 4f;
            fill.sizeDelta = new Vector2(width * ratio, fill.sizeDelta.y);
        }

        private static Color FocusColor => Color.Lerp(Sage, Accent, 0.30f);

        public static bool Owns(Component component)
        {
            return component.GetComponentInParent<CampusJournalModal>(true) != null
                || component.GetComponentInParent<PrototypeMapHudView>(true) != null;
        }

        public static bool HasThemedButton(Button button)
        {
            return button.transition == Selectable.Transition.ColorTint && button.colors.selectedColor == FocusColor
                && button.targetGraphic is Image image && image.raycastTarget && HasThemedSurface(image);
        }

        public static bool HasThemedSurface(Image image)
        {
            Image edge = image.transform.Find("BorderTop")?.GetComponent<Image>();
            return image.sprite == GameUiStyle.GetSolidSprite() && edge != null && edge.color == Frame;
        }

        public static Text Label(RectTransform parent, string name, float x, float y,
            float width, float height, string value, int size, Color color, TextAnchor alignment)
        {
            Text label = PrototypeUiKit.Label(parent, name, x, y, width, height, value, size, color, alignment);
            ApplyLabel(label, size, color);
            return label;
        }

        public static void ApplyLabel(Text label, int size, Color color)
        {
            PixelText pixel = label.GetComponent<PixelText>();
            if (pixel == null)
            {
                pixel = label.gameObject.AddComponent<PixelText>();
            }

            pixel.Configure(Theme, GameUiStyle.ResolveTextStyle(size, label.fontStyle), false, false);
            pixel.applyOnAwake = false;
            pixel.FontSizeOverride = size;
            label.color = color;
        }
    }
}
