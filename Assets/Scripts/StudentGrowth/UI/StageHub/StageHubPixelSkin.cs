using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 阶段地图整屏换色：把预制体里手工调出的绿 / 蓝 / 灰配色，
    /// 收敛到原型的 9 色板与统一字体。只做一次性静态换色，
    /// 运行中由各 View 刷新的文字颜色仍以 View 里的常量为准。
    /// </summary>
    public static class StageHubPixelSkin
    {
        public static void Apply(Transform root)
        {
            if (root == null)
            {
                return;
            }

            UIThemeConfig theme = GameUiStyle.ResolveTheme(null);
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic is Text)
                {
                    SkinText((Text)graphic, theme);
                }
                else if (graphic is Image)
                {
                    SkinImage((Image)graphic);
                }
            }

            // 预制体底层是旧版深色世界地图 + 压暗渐变；整层隐藏，换成原型式纸面地图。
            SetLayerActive(root, "Layer_00_Background", false);
            EnsurePaperBackdrop(root);
            StyleLocationNodes(root);
            StyleLocationInfoPanel(root);
        }

        private static void EnsurePaperBackdrop(Transform root)
        {
            RectTransform rootRect = root as RectTransform;
            if (rootRect == null || rootRect.Find("PaperBackdrop") != null)
            {
                return;
            }

            RectTransform backdrop = PrototypeUiKit.NewRect(rootRect, "PaperBackdrop");
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            Image image = PrototypeUiKit.Fill(backdrop, PrototypeUiKit.Paper, false);
            image.raycastTarget = false;
            backdrop.SetAsFirstSibling();
        }

        private static void SetLayerActive(Transform root, string name, bool active)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == name)
                {
                    children[i].gameObject.SetActive(active);
                    return;
                }
            }
        }

        private static void StyleLocationNodes(Transform root)
        {
            StageHubLocationNodeView[] nodes = root.GetComponentsInChildren<StageHubLocationNodeView>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (node.nameLabelBackground != null)
                {
                    PrototypeUiKit.ApplyWood(node.nameLabelBackground);
                }

                if (node.locationNameText != null)
                {
                    node.locationNameText.color = PrototypeUiKit.PaperHi;
                }

                if (node.lockText != null)
                {
                    node.lockText.color = PrototypeUiKit.Gold;
                }
            }
        }

        private static void StyleLocationInfoPanel(Transform root)
        {
            Image panel = FindImage(root, "Panel_LocationInfo");
            if (panel != null)
            {
                PrototypeUiKit.ApplyWood(panel);
            }

            Image confirm = FindImage(root, "Button_Confirm");
            if (confirm != null)
            {
                PrototypeUiKit.ApplyWood(confirm);
                Text label = confirm.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.color = PrototypeUiKit.Paper;
                }
            }
        }

        private static Image FindImage(Transform root, string name)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == name)
                {
                    return children[i].GetComponent<Image>();
                }
            }

            return null;
        }

        private static void SkinText(Text text, UIThemeConfig theme)
        {
            text.font = theme.ResolveFont();
            text.color = Map(text.color);
            // 预制体里 14/15 号在 1080p 下落屏约 10px，抬到原型的最小字号。
            if (text.fontSize < 12)
            {
                text.fontSize = 12;
            }
        }

        private static void SkinImage(Image image)
        {
            // 地点图标与人像预览是美术资源，保留原样；其余底图 / 面板 / 分隔线统一换色。
            string name = image.gameObject.name;
            if (name.Contains("Icon") || name.Contains("Preview") || name.Contains("Portrait"))
            {
                return;
            }

            image.color = Map(image.color);
        }

        private static Color Map(Color color)
        {
            float alpha = color.a;
            float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            float min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            bool accent = max - min > 0.22f;

            if (accent)
            {
                Color accentColor = color.r >= color.g && color.r >= color.b ? PrototypeUiKit.Red : PrototypeUiKit.Gold;
                return WithAlpha(accentColor, alpha);
            }

            float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            Color target;
            if (luminance >= 0.82f)
            {
                target = PrototypeUiKit.Paper;
            }
            else if (luminance >= 0.62f)
            {
                target = PrototypeUiKit.PaperHi;
            }
            else if (luminance >= 0.42f)
            {
                target = PrototypeUiKit.Tan;
            }
            else if (luminance >= 0.24f)
            {
                target = PrototypeUiKit.WoodDark;
            }
            else if (luminance >= 0.10f)
            {
                target = PrototypeUiKit.Deep;
            }
            else
            {
                target = PrototypeUiKit.Ink;
            }

            return WithAlpha(target, alpha);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}
