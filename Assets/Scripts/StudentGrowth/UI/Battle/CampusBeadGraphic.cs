using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>Two twelve-pixel counters, drawn as hard-edged UI tiles without loading external art.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampusBeadGraphic : MaskableGraphic
    {
        // Opaque outer rim. Transparent hole on a white bead, contrasting dark dot on a blue one.
        static readonly string[] Tile =
        {
            "....####....",
            "..##llll##..",
            ".#l**lllll#.",
            ".#l*llllll#.",
            "#llll##llll#",
            "#lll#oo#lll#",
            "#lll#oo#lls#",
            "#llll##llss#",
            ".#llllllss#.",
            ".#sllllsss#.",
            "..##ssss##..",
            "....####...."
        };
        static readonly Color Blue = new Color32(101, 173, 208, 255);
        static readonly Color BlueShade = new Color32(51, 103, 145, 255);
        static readonly Color Porcelain = new Color32(254, 252, 239, 255);
        static readonly Color Glaze = new Color32(203, 189, 161, 255);
        bool dotted;

        public static RectTransform Place(RectTransform parent, string name, bool blue, Vector2 position,
            float size = 48f, Vector2? previous = null, float delay = 0, bool rolling = false)
        {
            var rect = PrototypeUiKit.NewRect(parent, name);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = position;
            var bead = rect.gameObject.AddComponent<CampusBeadGraphic>();
            bead.dotted = blue;
            bead.raycastTarget = false;
            if (Application.isPlaying && bead.isActiveAndEnabled)
            {
                if (rolling) bead.StartCoroutine(bead.Roll(position));
                else if (previous.HasValue && previous.Value != position)
                    bead.StartCoroutine(bead.Slide(previous.Value, position, delay));
            }
            return rect;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float unit = r.width / Tile.Length;
            for (int y = 0; y < Tile.Length; ++y)
            {
                string line = Tile[y];
                for (int x = 0; x < line.Length;)
                {
                    int start = x;
                    char mark = line[x++];
                    while (x < line.Length && line[x] == mark) ++x;
                    if (mark == '.' || (mark == 'o' && !dotted)) continue;
                    Color32 tint = mark == '*' ? Color.white :
                        mark == 'l' ? (dotted ? Blue : Porcelain) :
                        mark == 's' ? (dotted ? BlueShade : Glaze) : PrototypeUiKit.Deep;
                    int first = mesh.currentVertCount;
                    float l = r.xMin + start * unit, right = r.xMin + x * unit, top = r.yMax - y * unit;
                    mesh.AddVert(new Vector3(l, top), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(right, top - unit), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(l, top - unit), tint, Vector2.zero);
                    mesh.AddTriangle(first, first + 1, first + 2);
                    mesh.AddTriangle(first, first + 2, first + 3);
                }
            }
        }

        // Motion is expendable: Refresh always rebuilds the settled positions from the event ledger.
        IEnumerator Slide(Vector2 start, Vector2 finish, float delay)
        {
            rectTransform.anchoredPosition = start;
            float begin = Time.unscaledTime + delay;
            while (Time.unscaledTime < begin + .18f)
            {
                float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - begin) / .18f);
                rectTransform.anchoredPosition = Vector2.Lerp(start, finish, t);
                yield return null;
            }
            rectTransform.anchoredPosition = finish;
        }

        IEnumerator Roll(Vector2 home)
        {
            float begin = Time.unscaledTime;
            while (true)
            {
                float nudge = .5f - .5f * Mathf.Cos((Time.unscaledTime - begin) * 3.5f);
                rectTransform.anchoredPosition = home + new Vector2(Mathf.Round(nudge * 15), Mathf.Round(-nudge * 4));
                yield return null;
            }
        }
    }
}
