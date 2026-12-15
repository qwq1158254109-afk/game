using UnityEngine;

namespace StudentGrowth
{
    /// <summary>World-space light and a page dog-ear at R01_C01. No input or story state.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class CampusWindowCue : MonoBehaviour
    {
        enum Pose { Off, Stack, Waiting, Close, Kept }
        Pose pose;
        bool wasNear;
        SpriteRenderer floor, desk, corner, pencil;
        Sprite low, high;
        readonly System.Collections.Generic.List<Sprite> owned = new System.Collections.Generic.List<Sprite>(5);
        float breeze;

        public void Show(bool visible, bool nearby, bool settled, bool notebooks = false)
        {
            var next = !visible ? Pose.Off : notebooks ? Pose.Stack :
                settled ? Pose.Kept : nearby ? Pose.Close : Pose.Waiting;
            if (pose == next && wasNear == nearby && (visible || !enabled)) return;
            pose = next;
            wasNear = nearby;
            if (visible && !floor) Build();
            enabled = pose == Pose.Waiting;
            if (!floor) return;

            floor.enabled = desk.enabled = visible;
            // Stop the visual invitation once the work is kept, not on every HUD refresh.
            floor.color = Tint(settled ? .45f : 1f);
            desk.color = Tint(settled ? .42f : nearby ? 1f : .72f);
            pencil.enabled = pose == Pose.Kept; // Open cover already includes both pencils.
            corner.enabled = enabled;
            breeze = 0;
            corner.sprite = low;
        }

        static Color Tint(float opacity) => new Color(1f, 1f, 1f, opacity);

        void Update()
        {
            if (pose != Pose.Waiting || GameplayInputGate.IsBlocked) return;
            // Two hand-drawn poses, one brief gust per pause. Never move the whole notebook.
            breeze = Mathf.Repeat(breeze + Time.deltaTime, 3.6f);
            var frame = breeze >= .65f && breeze < 1.02f ? high : low;
            if (corner.sprite != frame) corner.sprite = frame;
        }

        void Build()
        {
            var marker = GetComponent<SpriteRenderer>();
            int order = marker.sortingOrder;
            // Local x right, y down, in map pixels from the notebook centre. The marker
            // already cancels the desk's import scale. SchoolShell is on order -1000.
            SpriteRenderer Layer(string label, Sprite sprite, int z, int x, int y)
            {
                var layer = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                layer.transform.SetParent(transform, false);
                layer.transform.localPosition = new Vector3(x / 32f, -y / 32f, 0);
                layer.sortingLayerID = marker.sortingLayerID;
                layer.sortingOrder = z;
                layer.sprite = sprite;
                return layer;
            }

            floor = Layer("窗棂 · 地板", Daylight(-256, -104, 352, 208, false), -999, -80, 0);
            desk = Layer("窗棂 · 桌面", Daylight(-32, -11, 60, 22, true), order - 1, -2, 0);
            low = Cut("低折", new[] {
                "..............", "..............", "..............", "..............",
                "..bbbbb.......", "..bwwwwbb.....", "...bwwwysbb...", "...sbwyssss...",
                "....sbyss.....", ".....sb......." });
            high = Cut("风起", new[] {
                ".bbb..........", ".bwwbbb.......", ".bwwwwwbb.....", "..bwwwwyybb...",
                "..bwwyyyaabb..", "...byyaabsss..", "...baabbsss...", "....bbsss.....",
                "....sss.......", ".............." });
            corner = Layer("纸角", low, order + 1, -13, -8);
            // The bookmark is centred at (+5,+8). Keep the pencil clear of it and
            // the moving sheet through its entire x range (-28 through +17).
            pencil = Layer("收起的蓝铅笔", Cut("蓝铅笔", new[] {
                "...........bbb", "..........brmb", "..........brrb", ".........bggbs",
                "........bggbs.", "........blcbs.", ".......blcbs..", "......blcbs...",
                "......blcbs...", ".....blcbs....", "....blcbs.....", "....blcbs.....",
                "...blcbs......", "..byybs.......", "..byabs.......", ".babs.........",
                ".bbs..........", ".s............" }), order + 1, 22, 0);
        }

        // Extend the 7:32 diagonal of SchoolShell's painted sun patch along the planks.
        // Leave interrupted, soft edges rather than placing a second hard-edged window.
        Sprite Daylight(int left, int top, int width, int height, bool onDesk)
        {
            var data = new Color32[width * height];
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                int x = col + left, y = row + top;
                int v = y + 92 - ((x + 256) * 7 >> 5);
                int border = Mathf.Min(v, 110 - v);
                int bar = Mathf.Min(Mathf.Abs(v - 37), Mathf.Abs(v - 76));
                int end = x + (v >> 2);
                int fade = Mathf.Min(x + 256, 88 - end);
                if (fade <= 0 || border < -6) continue;
                int a = Mathf.Clamp((border + 6) * 3, 0, 34)
                      + Mathf.Clamp((bar - 2) * 3, 0, 22);
                a = a * Mathf.Min(12, border + 6) / 12;
                a = a * Mathf.Min(70, fade) / 70;
                // Break up the far lip to match the uneven shadows already in the room.
                if (end > 6 && end < 50 && (v < 17 || v > 79)) a /= 2;
                if (onDesk) a = a * 3 / 2;
                data[(height - 1 - row) * width + col] = new Color32(255, 202, 119, (byte)a);
            }
            return Make("窗光", width, height, data);
        }

        Sprite Cut(string label, string[] rows)
        {
            int w = rows[0].Length, h = rows.Length;
            var data = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                data[(h - 1 - y) * w + x] = rows[y][x] switch
                {
                    'b' => new Color32(91, 56, 48, 255), 's' => new Color32(64, 38, 31, 105),
                    'w' => new Color32(255, 251, 228, 255), 'y' => new Color32(247, 216, 151, 255),
                    'a' => new Color32(196, 142, 84, 255), 'c' => new Color32(61, 96, 114, 255),
                    'l' => new Color32(128, 175, 190, 255), 'g' => new Color32(202, 225, 218, 255),
                    'r' => new Color32(181, 78, 62, 255), 'm' => new Color32(235, 141, 108, 255),
                    _ => default
                };
            return Make(label, w, h, data);
        }

        Sprite Make(string label, int w, int h, Color32[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 32f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            sprite.name = label;
            owned.Add(sprite);
            return sprite;
        }

        void OnDestroy()
        {
            foreach (var sprite in owned)
            {
                if (!sprite) continue;
                Destroy(sprite.texture);
                Destroy(sprite);
            }
        }
    }
}
