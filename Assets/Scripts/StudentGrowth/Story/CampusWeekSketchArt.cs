using UnityEngine;
using UnityEngine.UI;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth
{
    /// <summary>
    /// A small 96 × 56 in-code study for the window illustration. The desk, paper and
    /// journal all render the same base + marks. No per-frame drawing or texture lifetime.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampusWeekSketchArt : MaskableGraphic
    {
        const int W = 96, H = 56;
        const byte Paper = 0, Shade = 1, Pencil = 2, Ink = 3, Light = 4, Leaf = 5,
            Moss = 6, Deep = 7, Honey = 8, Wood = 9, Brown = 10, Glass = 11;
        static readonly Color32[] Palette =
        {
            new Color32(255,246,215,255), new Color32(239,221,183,255),
            new Color32(182,160,128,255), new Color32(86,74,71,255),
            new Color32(255,253,232,255), new Color32(207,212,133,255),
            new Color32(147,170,112,255), new Color32(71,110,93,255),
            new Color32(245,191,112,255), new Color32(205,130,77,255),
            new Color32(132,83,60,255), new Color32(182,210,203,255)
        };
        readonly byte[] paper = new byte[W * H];
        public Part Marks { get; private set; }

        public static CampusWeekSketchArt Draw(RectTransform rect, Part marks)
        {
            var art = rect.gameObject.AddComponent<CampusWeekSketchArt>();
            art.raycastTarget = false;
            art.Show(marks);
            return art;
        }

        public static void AttachMemory(MapEventChoiceView view, GameSessionState s)
        {
            if (view == null || !CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekSocial.Kept)) return;
            Part blank = CampusWeekSketch.Result(s);
            // Older kept appointments and the quick finish show the shared base, not an invented choice.
            view.SetHeaderIllustration(rect => Draw(rect, blank == Part.None ? Part.None : CampusWeekSketch.All ^ blank));
        }

        public void Show(Part marks)
        {
            if (Marks == marks) return;
            Marks = marks;
            SetVerticesDirty();
        }

        void Dot(byte color, int x, int y) => paper[y * W + x] = color;

        void Box(byte color, int x, int y, int width, int height)
        {
            for (int j = y; j < y + height; j++)
                for (int i = x; i < x + width; i++) Dot(color, i, j);
        }

        void Line(byte color, int x, int y, int toX, int toY)
        {
            int dx = Mathf.Abs(toX - x), dy = -Mathf.Abs(toY - y);
            int sx = x < toX ? 1 : -1, sy = y < toY ? 1 : -1, error = dx + dy;
            while (true)
            {
                Dot(color, x, y);
                if (x == toX && y == toY) return;
                int turn = 2 * error;
                if (turn >= dy) { error += dy; x += sx; }
                if (turn <= dx) { error += dx; y += sy; }
            }
        }

        void Base()
        {
            Box(Paper, 0,0,W,H);
            // Loose graphite contours and sunbeams. Keep the centre pane light.
            Box(Shade, 0,0,W,2); Box(Shade, 0,2,3,H-2);
            Box(Shade, 0,H-2,W,2); Box(Shade, W-3,2,3,H-2);
            Box(Light, 8,6,78,31);
            for (int x = 9; x < 21; x++)
                Line(Shade, x,46,x+10,40);
            for (int i = 0; i < 8; i++)
                Line(Shade, 37+i*2,49,51+i*2,41);
            Line(Pencil, 6,4,87,4); Line(Shade, 6,5,85,5);
            Box(Pencil, 5,5,1,35); Box(Pencil, 7,6,1,32);
            Box(Pencil, 86,5,1,34); Box(Pencil, 89,5,1,35);
            // Far rooftops below the moving branches.
            Line(Shade, 31,31,49,30); Line(Shade, 50,33,62,26);
            Line(Shade, 62,26,70,30); Line(Shade, 71,30,85,29);
            Box(Shade, 43,34,43,4);
            for (int x = 41; x < 84; x += 5) Box(Paper, x,35,2,2);
            Line(Glass, 36,24,46,24); Line(Glass, 45,23,55,23);
            Line(Shade, 66,19,82,19); Line(Shade, 65,20,75,20);
            Line(Shade, 20,12,24,11); Line(Shade, 29,22,30,17);
            // The half-drawn trunk: the player supplies the crown.
            Line(Pencil, 24,37,27,25); Line(Pencil, 29,38,29,26);
            Line(Ink, 25,37,27,30); Line(Pencil, 26,29,17,23);
            Line(Ink, 22,29,16,25); Line(Pencil, 28,28,37,21);
            Line(Pencil, 29,31,34,27); Line(Pencil, 12,28,22,29);
            Line(Shade, 26,37,28,31); Line(Ink, 14,28,8,31);
            Box(Leaf, 8,25,6,3); Box(Moss, 10,24,6,2); Box(Leaf, 13,22,4,3);
            Box(Moss, 8,27,4,2); Box(Deep, 13,26,3,1);
            // Window ledge and a small stack of schoolbooks in the sun.
            Box(Paper, 4,38,87,3); Line(Ink, 5,38,88,38);
            Line(Pencil, 5,41,90,41); Line(Shade, 7,42,87,42);
            Line(Pencil, 10,44,34,44); Box(Pencil, 14,35,14,4); Box(Paper, 14,36,13,2);
            Box(Deep, 11,32,14,4); Box(Paper, 12,33,13,2); Box(Glass, 11,32,14,1);
            Box(Wood, 17,34,1,4); Line(Pencil, 12,39,25,39);
            // Seat and legs stay as faint construction lines if the chair is left blank.
            Line(Pencil, 49,47,73,47); Line(Pencil, 49,47,55,44);
            Line(Pencil, 52,48,52,52); Line(Pencil, 72,48,73,52);
            Line(Shade, 55,49,70,49); Line(Shade, 61,46,79,44);
            Line(Shade, 61,45,61,36); Line(Shade, 77,44,78,36);
        }

        void Leaves(int x, int y)
        {
            Box(Leaf, x-5,y-1,10,5); Box(Moss, x-3,y+2,8,3);
            Box(Leaf, x-2,y-3,5,2); Box(Moss, x+4,y,3,3);
            Line(Deep, x-4,y+3,x-2,y+4); Box(Deep, x+2,y+4,4,1);
            Line(Leaf, x+3,y+2,x+5,y+1); Line(Deep, x+1,y+3,x+3,y+2);
            Box(Light, x-3,y-1,3,1); Box(Light, x-1,y-2,2,1);
            Dot(Moss, x-6,y+1); Dot(Light, x+1,y); Dot(Deep, x+7,y+4);
        }

        void Tree()
        {
            Leaves(14,15); Leaves(18,10); Leaves(29,9); Leaves(37,12);
            Leaves(42,17); Leaves(33,19); Leaves(24,14); Leaves(17,19);
            Line(Brown, 26,37,28,26); Line(Ink, 27,27,23,20);
            Line(Ink, 23,20,22,15); Line(Brown, 27,27,33,18);
            Line(Ink, 29,28,38,20); Line(Brown, 38,20,42,18);
            Line(Ink, 29,28,35,25); Line(Brown, 26,27,18,21);
            Line(Ink, 18,21,11,19); Line(Ink, 18,21,17,17);
            Line(Deep, 15,30,19,28); Box(Leaf, 34,26,4,2);
            Line(Deep, 37,28,40,26); Line(Moss, 45,26,47,27);
            Dot(Leaf, 41,23); Dot(Deep, 27,19);
        }

        void Frame()
        {
            Line(Ink, 6,4,90,4); Line(Brown, 8,6,86,6);
            Box(Pencil, 49,7,4,31); Box(Paper, 50,7,2,30);
            Box(Ink, 48,5,1,33); Box(Ink, 85,5,1,33);
            Line(Ink, 53,7,80,12); Line(Brown, 53,9,78,14);
            Line(Glass, 54,10,77,15); Line(Glass, 54,11,55,34);
            Box(Brown, 78,13,3,21); Box(Honey, 78,14,1,18);
            Line(Ink, 53,37,80,33); Line(Pencil, 53,35,78,31);
            Line(Glass, 65,15,58,22); Line(Glass, 70,15,59,26);
            Line(Glass, 69,21,66,24); Box(Ink, 75,23,6,2);
            Box(Honey, 76,23,4,1); Box(Pencil, 51,10,2,3); Box(Ink, 51,29,2,3);
            Line(Brown, 42,40,77,40); Line(Pencil, 77,37,82,37);
        }

        void Chair()
        {
            Line(Brown, 45,50,71,50); Line(Pencil, 39,51,66,51);
            Box(Ink, 49,46,25,3); Box(Honey, 49,46,24,1);
            Line(Wood, 50,45,56,42); Box(Wood, 54,44,23,2);
            Box(Honey, 57,43,20,2); Line(Ink, 73,47,79,45);
            Box(Brown, 51,48,3,5); Box(Ink, 71,48,3,5);
            Box(Ink, 59,33,3,14); Box(Ink, 77,31,3,16);
            Box(Wood, 60,37,1,9); Box(Wood, 78,35,1,11);
            for (int x = 57; x <= 81; x++)
            {
                int y = x < 64 ? 32 : x < 75 ? 31 : 30;
                Box(Ink, x,y,1,8);
                if (x == 57 || x == 81) continue;
                Box(Wood, x,y+1,1,6); Box(Honey, x,y+1,1,3);
            }
            Line(Paper, 59,33,64,32); Line(Brown, 65,36,74,35);
            Dot(Ink, 61,35); Dot(Ink, 78,33); Line(Brown, 66,44,75,43);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Base();
            if ((Marks & Part.Tree) != 0) Tree();
            if ((Marks & Part.Frame) != 0) Frame();
            if ((Marks & Part.Chair) != 0) Chair();
            // One quad per horizontal colour run, always integer-aligned at 1x and 6x.
            Rect rect = GetPixelAdjustedRect();
            float dx = rect.width / W, dy = rect.height / H;
            for (int y = 0; y < H; y++)
            {
                int cursor = 0;
                while (cursor < W)
                {
                    int start = cursor;
                    byte index = paper[y * W + cursor++];
                    while (cursor < W && paper[y * W + cursor] == index) cursor++;
                    Color32 tint = Palette[index];
                    int n = vh.currentVertCount;
                    float x0 = rect.xMin + start * dx, x1 = rect.xMin + cursor * dx, y0 = rect.yMax - y * dy;
                    vh.AddVert(new Vector3(x0, y0), tint, Vector2.zero);
                    vh.AddVert(new Vector3(x0, y0 - dy), tint, Vector2.zero);
                    vh.AddVert(new Vector3(x1, y0 - dy), tint, Vector2.zero);
                    vh.AddVert(new Vector3(x1, y0), tint, Vector2.zero);
                    vh.AddTriangle(n, n+1, n+2);
                    vh.AddTriangle(n+2, n+3, n);
                }
            }
        }
    }
}
