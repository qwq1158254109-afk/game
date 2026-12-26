using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>背包和柜台共用的纸张、票签和五种校园用品图例。不修改全局主题或道具资产。</summary>
    internal static class DeskCollectionUi
    {
        internal static readonly Color Ink = new Color32(62, 39, 30, 255);
        internal static readonly Color Leather = new Color32(86, 51, 38, 255);
        internal static readonly Color Honey = new Color32(244, 193, 106, 255);
        internal static readonly Color Paper = new Color32(247, 232, 201, 255);
        internal static readonly Color Ivory = new Color32(255, 249, 232, 255);
        internal static readonly Color Toast = new Color32(233, 207, 164, 255);
        internal static readonly Color Rule = new Color32(202, 160, 112, 255);
        internal static readonly Color Rust = new Color32(143, 63, 33, 255);
        internal static readonly Color Muted = new Color32(111, 80, 59, 255);

        internal static RectTransform Header(RectTransform parent, string id, float width)
        {
            var band = PrototypeUiKit.Solid(parent, id, 3, 3, width - 6, 74, Leather).rectTransform;
            PrototypeUiKit.Solid(band, "UpperSeam", 0, 3, width - 6, 1, Rule);
            PrototypeUiKit.Solid(band, "BrassEdge", 0, 70, width - 6, 4, Honey);
            PrototypeUiKit.Solid(band, "Binding", 12, 0, 5, 70, Rust);
            return band;
        }

        internal static RectTransform Slip(RectTransform parent, string name, float x, float y, float w, float h)
        {
            PrototypeUiKit.Solid(parent, name + "Shadow", x + 4, y + 5, w, h, Rule);
            var paper = PrototypeUiKit.Solid(parent, name, x, y, w, h, Ivory).rectTransform;
            PrototypeUiKit.AddOutline(paper, Rule, 1f);
            PrototypeUiKit.Solid(paper, "Binding", 0, 0, w, 5, Honey);
            // 只做纸角装饰，不拦截底下的按钮。
            PrototypeUiKit.Solid(paper, "FoldShadow", w - 30, 0, 30, 30, Toast);
            PrototypeUiKit.Solid(paper, "FoldTop", w - 20, 0, 20, 10, Paper);
            PrototypeUiKit.Solid(paper, "FoldRight", w - 10, 10, 10, 10, Paper);
            return paper;
        }

        internal static Text Label(RectTransform parent, string name, float x, float y, float width, float height,
            string value, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            Text label = CampusJournalUi.Label(parent, name, x, y, width, height, value, size, color, align);
            // 像素字库的人工描粗会糊掉横竖笔画，层级改用字号与墨色区分。
            if (bold && size >= 21) label.fontSize = 24;
            label.fontStyle = FontStyle.Normal;
            return label;
        }

        internal static void Tone(Button button, bool accent = false, bool danger = false)
        {
            var colors = button.colors;
            colors.normalColor = danger ? (Color)new Color32(254, 209, 177, 255) : accent ? Honey : Ivory;
            colors.highlightedColor = accent ? new Color32(255, 217, 141, 255) : new Color32(255, 230, 170, 255);
            colors.pressedColor = Rule;
            colors.disabledColor = new Color32(226, 209, 181, 255);
            colors.selectedColor = accent ? new Color32(255, 209, 119, 255) : new Color32(255, 228, 172, 255);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
        }

        // 货架与页签沿用旧交互：悬停提亮，不把 EventSystem 的选中状态当成一笔交易。
        internal static void ShelfTone(Button button, bool active)
        {
            var pixel = button.GetComponent<PixelButton>();
            if (pixel == null)
            {
                button.gameObject.SetActive(false);
                pixel = button.gameObject.AddComponent<PixelButton>();
                pixel.applyOnAwake = false;
                pixel.solidBackground = pixel.hoverOnlyVisual = true;
                pixel.animateScale = false;
                button.transition = Selectable.Transition.None;
                button.gameObject.SetActive(true);
            }
            pixel.solidNormal = active ? Honey : Ivory;
            pixel.solidHover = active ? new Color32(255, 220, 148, 255) : new Color32(255, 228, 169, 255);
            pixel.solidDisabled = new Color32(226, 211, 185, 255);
            pixel.RefreshSelectionVisual();
        }

        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

        // 仅资源缺图时使用 16×16 点阵。与游戏的木色、砖红和灰蓝共用一套色阶。
        internal static Sprite SupplyIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (Icons.TryGetValue(id, out var cached) && cached != null) return cached;
            string[] rows;
            switch (id)
            {
                case SummerStory.SodaId:
                    rows = new[] {
                        "......####......","......#WW#......","......#bb#......","......#WB#......",
                        ".....#WWBb#.....","....#WRgggb#....","....#Wggggo#....","....#WWWWWw#....",
                        "....#WRRRRw#....","....#WrrRRw#....","....#Wwwwww#....","....#Wgggoo#....",
                        "....#Wgggoo#....","....#Bwoooo#....",".....######.....","................" };
                    break;
                case SummerStory.HawId:
                    rows = new[] {
                        "................","................","................","....########....",
                        "...#WwwwwwwR#...","...#RrRRRRrr#...","...#RWggggRr#...","...#RWgRRgRr#...",
                        "...#RWgRRgRr#...","...#RWggggRr#...","...#Rrrrrrrr#...","...#WWWwwwww#...",
                        "....########....","................","................","................" };
                    break;
                case SummerStory.IcePopId:
                    rows = new[]
                    {
                        "................", ".....######.....", "....#WWRRRr#....", "....#WRRRRr#....",
                        "....#WRRRRr#....", "....#RRRRRr#....", "....#RRRRRr#....", "....#RRRRrr#....",
                        "....#rrrrrr#....", ".....######.....", ".......#w#......", ".......#w#......",
                        ".......#o#......", ".......###......", "................", "................"
                    };
                    break;
                case CampusWeekEconomy.Snack:
                    rows = new[]
                    {
                        "................", "...##########...", "..#RRRWRRWRRR#..", "..#rRRWRRWRRr#..",
                        "...#rrrrrrrr#...", "..#WwwwwwwwwW#..", "..#WWggggggWW#..", "..#Wgg#gggggW#..",
                        "..#Wggggg#ggw#..", "..#wgg#ggggow#..", "..#wwooooooww#..", "...#rrrrrrrr#...",
                        "..#RRRWRRWRRr#..", "..#rrrrrrrrrr#..", "...##########...", "................"
                    };
                    break;
                case CampusWeekEconomy.Bookmark:
                    rows = new[]
                    {
                        "......###.......", ".....#g#w#......", ".....#g.#g#.....", "......##g#......",
                        "....####g###....", "....#RRWgRR#....", "....#RrrrrR#....", "....#RrrgrR#....",
                        "....#Rrgggr#....", "....#Rrrgrr#....", "....#Rrrrrr#....", "....#Rrrrrr#....",
                        "....#Rr##rr#....", "....#R#..#r#....", "....##....##....", "................"
                    };
                    break;
                case CampusWeekEconomy.PencilCase:
                    rows = new[]
                    {
                        "................", "................", "................", "....#########...",
                        "...#wBBBBBBBB#..", "..#BBBBBBBBBBb#.", ".#bbbbbbbbbbbb#.", ".#ggggggggg#gg#.",
                        ".#bBBBBBBB#g#b#.", ".#bBBBWWWB#o#b#.", ".#bBBBwwwBB#bb#.", ".#bbbbbbbbbbbb#.",
                        "..############..", "................", "................", "................"
                    };
                    break;
                case CampusWeekEconomy.Workbook:
                    rows = new[]
                    {
                        "................", "...##########...", "..#ggBBBBBBBB#..", "..#ogBBBBBBBB#..",
                        "..#ogBWWWWWWB#..", "..#ogBwbbbbwB#..", "..#ogBWWWWWWB#..", "..#ogBBBBBBBB#..",
                        "..#ogBBBBBBBB#..", "..#ogBBBBBBBB#..", "..#ogBBBBBrrB#..", "..#obbbbbbbbb#..",
                        "..#WWWWWWWW#r#..", "..#wwwwwwww#r#..", "...#########r#..", "...........##..."
                    };
                    break;
                case CampusWeekPocketNote.ItemId:
                    rows = new[]
                    {
                        "................", "....#########...", "...#wwwwwwwww#..", "..#WWWWWWWWWW#..",
                        "..#WWWWWWWWWW#..", "..#WbbbbbbbWW#..", "..#WWWWWWWWWW#..", "..#WbbbbbWWWg#..",
                        "..#WWWWWWWWgg#..", "..#WBBBBBWWgo#..", "..#WWWWWW###o#..", "..#WWWWWW#wg#...",
                        "..#WWWWWW#o#....", "..#wwwwww##.....", "...#######......", "................"
                    };
                    break;
                default: return null;
            }
            var pixels = new Color32[16 * 16];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    pixels[(15 - y) * 16 + x] = Pigment(rows[y][x]);
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "Counter_" + id, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 16f, 0, SpriteMeshType.FullRect);
            sprite.name = id;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Icons[id] = sprite;
            return sprite;
        }

        private static Color32 Pigment(char code)
        {
            switch (code)
            {
                case '#': return new Color32(72, 43, 38, 255);
                case 'R': return new Color32(236, 120, 84, 255);
                case 'r': return new Color32(166, 68, 48, 255);
                case 'W': return new Color32(255, 247, 211, 255);
                case 'w': return new Color32(220, 190, 145, 255);
                case 'g': return new Color32(255, 198, 92, 255);
                case 'o': return new Color32(184, 108, 50, 255);
                case 'B': return new Color32(118, 165, 186, 255);
                case 'b': return new Color32(57, 88, 122, 255);
                default: return new Color32(0, 0, 0, 0);
            }
        }
    }
}
