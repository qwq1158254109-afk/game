using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 640×480 原型的 UI 构件（1.5× 落在 1280×720 画布上）。
    /// 只做三件事：9 色平涂、1px 硬边、纸 / 木两种基础面板。
    /// 单屏专用布局仍留在各自的 View 里，这里只放多屏复用的构件。
    /// </summary>
    public static class PrototypeUiKit
    {
        public const int SmallSize = 12;
        public const int TitleSize = 24;
        public const float CanvasWidth = 1280f;
        public const float CanvasHeight = 720f;

        public static readonly Color Ink = Hex("#2A1C12");
        public static readonly Color Deep = Hex("#3B2A1E");
        public static readonly Color WoodDark = Hex("#5A4128");
        public static readonly Color Wood = Hex("#7A5A3A");
        public static readonly Color Tan = Hex("#9C7B4E");
        public static readonly Color Gold = Hex("#C9A66B");
        public static readonly Color Paper = Hex("#E8DCC0");
        public static readonly Color PaperHi = Hex("#F2E8D2");
        public static readonly Color Red = Hex("#C0392B");

        public static Color Hex(string value)
        {
            string text = (value ?? string.Empty).TrimStart('#');
            int r = System.Convert.ToInt32(text.Substring(0, 2), 16);
            int g = System.Convert.ToInt32(text.Substring(2, 2), 16);
            int b = System.Convert.ToInt32(text.Substring(4, 2), 16);
            return new Color32((byte)r, (byte)g, (byte)b, 255);
        }

        /// <summary>左上角定位：x 向右、y 向下（设计坐标 1280×720）。</summary>
        public static RectTransform Place(RectTransform parent, string name, float x, float y, float width, float height)
        {
            RectTransform rect = NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <summary>左下角定位：x 向右、y 向上（对话框这种贴底的元素用）。</summary>
        public static RectTransform PlaceBottom(RectTransform parent, string name, float x, float y, float width, float height)
        {
            RectTransform rect = NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static RectTransform NewRect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image Solid(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            return Fill(Place(parent, name, x, y, width, height), color, false);
        }

        public static Image SolidBottom(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            return Fill(PlaceBottom(parent, name, x, y, width, height), color, false);
        }

        public static Image Fill(RectTransform rect, Color color, bool raycastTarget)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = GameUiStyle.GetSolidSprite();
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>纸面板：纸底 + 1px 深墨外框 + 内缩 3px 的金内框。</summary>
        public static Image PaperBox(RectTransform parent, string name, float x, float y, float width, float height)
        {
            Image image = Solid(parent, name, x, y, width, height, Paper);
            ApplyPaper(image);
            return image;
        }

        public static Image PaperBoxBottom(RectTransform parent, string name, float x, float y, float width, float height)
        {
            Image image = SolidBottom(parent, name, x, y, width, height, Paper);
            ApplyPaper(image);
            return image;
        }

        public static void ApplyPaper(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = GameUiStyle.GetSolidSprite();
            image.type = Image.Type.Simple;
            image.color = Paper;
            AddOutline(image.rectTransform, Deep, 1f);
            AddInsetFrame(image.rectTransform, Gold, 3f, 1f);
        }

        /// <summary>木面板：木底 + 1px 墨外框 + 左上金木线 / 右下深木线。</summary>
        public static Image WoodBox(RectTransform parent, string name, float x, float y, float width, float height)
        {
            Image image = Solid(parent, name, x, y, width, height, Wood);
            ApplyWood(image);
            return image;
        }

        public static void ApplyWood(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = GameUiStyle.GetSolidSprite();
            image.type = Image.Type.Simple;
            image.color = Wood;
            AddOutline(image.rectTransform, Ink, 1f);
            AddInsetFrame(image.rectTransform, Tan, WoodDark, 1f, 1f);
        }

        public static void AddOutline(RectTransform rect, Color color, float thickness)
        {
            AddEdge(rect, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, thickness), color);
            AddEdge(rect, "BorderBottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, thickness), color);
            AddEdge(rect, "BorderLeft", Vector2.zero, new Vector2(0f, 1f), new Vector2(thickness, 0f), color);
            AddEdge(rect, "BorderRight", new Vector2(1f, 0f), Vector2.one, new Vector2(thickness, 0f), color);
        }

        public static void AddInsetFrame(RectTransform rect, Color color, float inset, float thickness)
        {
            AddInsetFrame(rect, color, color, inset, thickness);
        }

        /// <summary>内缩描边。topLeft / bottomRight 分开传，用来做木面板的斜光。</summary>
        public static void AddInsetFrame(RectTransform rect, Color topLeft, Color bottomRight, float inset, float thickness)
        {
            if (rect == null)
            {
                return;
            }

            AddEdgeInset(rect, "InsetTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(thickness, 0f),
                new Vector2(inset, -inset), topLeft);
            AddEdgeInset(rect, "InsetBottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, thickness),
                new Vector2(inset, inset), bottomRight);
            AddEdgeInset(rect, "InsetLeft", Vector2.zero, new Vector2(0f, 1f), new Vector2(thickness, 0f),
                new Vector2(inset, -inset), topLeft);
            AddEdgeInset(rect, "InsetRight", new Vector2(1f, 0f), Vector2.one, new Vector2(0f, thickness),
                new Vector2(-inset, inset), bottomRight);
        }

        private static void AddEdge(RectTransform rect, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta, Color color)
        {
            RectTransform edge = FindOrCreate(rect, name);
            edge.anchorMin = anchorMin;
            edge.anchorMax = anchorMax;
            edge.pivot = new Vector2(anchorMin.x, anchorMin.y);
            edge.anchoredPosition = Vector2.zero;
            edge.sizeDelta = sizeDelta;
            FillIfMissing(edge, color);
        }

        private static void AddEdgeInset(RectTransform rect, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 sizeDelta, Vector2 anchoredPosition, Color color)
        {
            RectTransform edge = FindOrCreate(rect, name);
            edge.anchorMin = anchorMin;
            edge.anchorMax = anchorMax;
            edge.pivot = new Vector2(anchorMin.x, anchorMin.y);
            edge.anchoredPosition = anchoredPosition;
            edge.sizeDelta = sizeDelta;
            FillIfMissing(edge, color);
        }

        private static RectTransform FindOrCreate(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing as RectTransform;
            }

            return NewRect(parent, name);
        }

        private static void FillIfMissing(RectTransform rect, Color color)
        {
            Image image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
                image.sprite = GameUiStyle.GetSolidSprite();
                image.type = Image.Type.Simple;
                image.raycastTarget = false;
            }

            image.color = color;
        }

        public static Text Label(RectTransform parent, string name, float x, float y, float width, float height,
            string text, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            return FillText(Place(parent, name, x, y, width, height), text, fontSize, color, anchor);
        }

        public static Text LabelBottom(RectTransform parent, string name, float x, float y, float width, float height,
            string text, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            return FillText(PlaceBottom(parent, name, x, y, width, height), text, fontSize, color, anchor);
        }

        public static Text FillText(RectTransform rect, string text, int fontSize, Color color, TextAnchor anchor)
        {
            Text label = rect.gameObject.AddComponent<Text>();
            UIThemeConfig theme = GameUiStyle.ResolveTheme(null);
            label.font = theme.ResolveFont();
            label.fontSize = fontSize;
            label.color = color;
            label.text = text;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        /// <summary>木底按钮（原型 .pbtn）：木底金字，悬停提亮到浅木，按下缩 2%。</summary>
        public static Button WoodButton(RectTransform parent, string name, float x, float y, float width, float height,
            string text, int fontSize, System.Action onClick)
        {
            RectTransform rect = Place(parent, name, x, y, width, height);
            Image background = Fill(rect, Wood, true);
            AddOutline(rect, Ink, 1f);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;

            Text label = Label(rect, "Label", 0f, 0f, width, height, text, fontSize, Paper, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;

            PixelButton pixel = rect.gameObject.AddComponent<PixelButton>();
            pixel.applyOnAwake = false;
            pixel.solidBackground = true;
            pixel.solidNormal = Wood;
            pixel.solidHover = Tan;
            pixel.solidDisabled = WoodDark;
            pixel.background = background;
            pixel.labelText = label;
            pixel.ApplyStyle();
            label.fontSize = fontSize;
            label.color = Paper;
            StripPixelText(label);

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            return button;
        }

        /// <summary>
        /// PixelButton.ApplyStyle 会给文字挂 PixelText，它在 OnEnable 时按主题字号重刷，
        /// 会把这里定好的 12 号字覆盖回 24。按钮建好后把这层去掉。
        /// </summary>
        public static void StripPixelText(Text label)
        {
            if (label == null)
            {
                return;
            }

            PixelText pixel = label.GetComponent<PixelText>();
            if (pixel != null)
            {
                // Destroy 是延迟到帧末执行的；组件在父面板首次 SetActive(true) 时仍会 OnEnable，
                // 把显式字号刷回主题字号。先关掉 applyOnAwake，再销毁。
                // 编辑器构建场景（主菜单）时 Destroy 会报错，必须用 DestroyImmediate。
                pixel.applyOnAwake = false;
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(pixel);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(pixel);
                }
            }
        }

        /// <summary>把某个已有 Image 变成纸面板（供各 View 的既有背景复用）。</summary>
        public static void RestyleAsPaper(Image image)
        {
            ApplyPaper(image);
        }
    }
}
