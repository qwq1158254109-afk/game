using UnityEditor;
using UnityEngine;

namespace StudentGrowth.EditorTools
{
    // This is a viewer, not a player replacement. No startup hooks, no scene or save writes.
    public sealed class LpcWalkLab : EditorWindow
    {
        internal const string Folder = "Assets/Editor/StudentGrowth/LpcWalkLab/";
        internal const string Menu = "Tools/Student Growth/Dev/LPC 四向试走";
        private const int Size = 64;
        private const int Steps = 8;
        private static readonly string[] DirectionNames = { "向上", "向左", "向下", "向右" };
        private static readonly string[] Outfits = { "冰白", "暖黄" };
        private static readonly string[] FrameLabels = { "站立", "1", "2", "3", "4", "5", "6", "7", "8" };
        private static readonly Color Paper = new Color32(225, 234, 229, 255);
        private static readonly Color Storm = new Color32(110, 134, 144, 255);
        private static readonly Color Ground = new Color32(75, 110, 109, 100);

        private Texture2D ice;
        private Texture2D amber;
        private int row = 2;
        private int column = 1;
        private int outfit = 1;
        private int fps = 10;
        private bool playing = true;
        private bool lowLight;
        private bool showLine = true;
        private double stamp;
        private Vector2 offset;
        private KeyCode held = KeyCode.None;

        [MenuItem(Menu)]
        public static void Open()
        {
            var view = GetWindow<LpcWalkLab>();
            view.titleContent = new GUIContent("LPC 四向试走");
            view.minSize = new Vector2(556, 448);
            view.Show();
        }

        private void OnEnable()
        {
            ice = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "LpcStudentIce.png");
            amber = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "LpcStudentAmber.png");
            stamp = EditorApplication.timeSinceStartup;
            minSize = new Vector2(556, 448);
        }

        private void OnLostFocus()
        {
            if (held != KeyCode.None) StopAtRest();
        }

        private void StopAtRest()
        {
            held = KeyCode.None;
            playing = false;
            column = 0;
            Repaint();
        }

        private void StartWalking()
        {
            playing = true;
            column = Mathf.Clamp(column, 1, Steps);
            stamp = EditorApplication.timeSinceStartup;
            Repaint();
        }

        private void Update()
        {
            if (!playing) return;
            double now = EditorApplication.timeSinceStartup;
            int elapsed = (int)((now - stamp) * fps);
            if (elapsed < 1) return;
            stamp += elapsed / (double)fps;
            column = 1 + (column - 1 + elapsed) % Steps;
            if (held != KeyCode.None)
            {
                // Fixed pixel increments match the frame rhythm. No runtime Input binding.
                float d = 3 * Mathf.Min(3, elapsed);
                if (row == 0) offset.y -= d;
                if (row == 1) offset.x -= d;
                if (row == 2) offset.y += d;
                if (row == 3) offset.x += d;
            }
            Repaint();
        }

        private void HandleKeys(Event e)
        {
            if (e.type != EventType.KeyDown && e.type != EventType.KeyUp) return;
            if (e.type == EventType.KeyUp)
            {
                if (held != KeyCode.None && held == e.keyCode)
                {
                    StopAtRest();
                    e.Use();
                }
                return;
            }
            if (e.alt || e.control || e.command || EditorGUIUtility.editingTextField) return;
            int next;
            switch (e.keyCode)
            {
                case KeyCode.W: case KeyCode.UpArrow: next = 0; break;
                case KeyCode.A: case KeyCode.LeftArrow: next = 1; break;
                case KeyCode.S: case KeyCode.DownArrow: next = 2; break;
                case KeyCode.D: case KeyCode.RightArrow: next = 3; break;
                case KeyCode.Space:
                    held = KeyCode.None;
                    if (playing) playing = false; else StartWalking();
                    Repaint();
                    e.Use();
                    return;
                default: return;
            }
            if (held != e.keyCode)
            {
                held = e.keyCode;
                row = next;
                StartWalking();
            }
            e.Use();
        }

        // Source rows count down from the top; Unity texture coordinates count up.
        internal static Rect Uv(int direction, int frame)
        {
            return new Rect(frame / 9f, (3 - direction) / 4f, 1f / 9f, 1f / 4f);
        }

        private static void Frame(Texture2D atlas, int direction, int frame, Vector2 centre, int zoom)
        {
            float p = EditorGUIUtility.pixelsPerPoint;
            float side = Size * zoom;
            var rect = new Rect(Mathf.Round(centre.x * p - side * .5f) / p,
                Mathf.Round(centre.y * p - side * .5f) / p, side / p, side / p);
            GUI.DrawTextureWithTexCoords(rect, atlas, Uv(direction, frame), true);
        }

        private void OnGUI()
        {
            HandleKeys(Event.current);
            if (ice == null || amber == null)
            {
                EditorGUILayout.HelpBox("请在此目录中保留两套 LPC 图集。", MessageType.Error);
                if (GUILayout.Button("重新读取")) OnEnable();
                return;
            }

            GUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(6);
                int picked = GUILayout.Toolbar(row, DirectionNames, GUILayout.MinWidth(260));
                if (picked != row)
                {
                    held = KeyCode.None;
                    row = picked;
                    StartWalking();
                }
                outfit = GUILayout.Toolbar(outfit, Outfits, GUILayout.Width(116));
                if (GUILayout.Button("回到中央", GUILayout.Width(76))) offset = Vector2.zero;
                GUILayout.Space(6);
            }

            EditorGUILayout.LabelField("   按住方向键或 WASD 试走，松开站定。空格播放 / 暂停。右侧按原尺寸同步对比。", EditorStyles.miniLabel);
            var area = GUILayoutUtility.GetRect(1f, 205f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            area.xMin += 10;
            area.xMax -= 10;
            float p = EditorGUIUtility.pixelsPerPoint;
            float split = Mathf.Round((area.xMax - 128) * p) / p;
            var stage = new Rect(area.x, area.y, split - area.x, area.height);
            var comparison = new Rect(split + 2, area.y, area.xMax - split - 2, area.height);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(stage, lowLight ? Storm : Paper);
                EditorGUI.DrawRect(comparison, lowLight ? Paper : Storm);
                int zoom = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(stage.width - 18, stage.height - 18) * p / Size), 1, 4);
                float dx = Mathf.Max(0, Mathf.Floor((stage.width - 10) * p / (zoom * 2) - Size / 2f));
                float dy = Mathf.Max(0, Mathf.Floor((stage.height - 10) * p / (zoom * 2) - Size / 2f));
                offset.x = Mathf.Clamp(offset.x, -dx, dx);
                offset.y = Mathf.Clamp(offset.y, -dy, dy);
                var centre = stage.center + offset * (zoom / p);
                if (showLine)
                {
                    float y = Mathf.Round(centre.y * p + 31 * zoom) / p;
                    EditorGUI.DrawRect(new Rect(stage.x + 8, y, stage.width - 16, 1 / p), Ground);
                }
                Frame(outfit == 0 ? ice : amber, row, column, centre, zoom);
                Frame(ice, row, column, comparison.center + Vector2.down * (42f / p), 1);
                Frame(amber, row, column, comparison.center + Vector2.up * (42f / p), 1);
            }
            GUILayout.Space(5);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(8);
                if (GUILayout.Button(playing ? "暂停" : "播放", GUILayout.Width(58)))
                {
                    held = KeyCode.None;
                    if (playing) playing = false; else StartWalking();
                }
                if (GUILayout.Button("站定", GUILayout.Width(58))) StopAtRest();
                int newFps = EditorGUILayout.IntSlider(fps, 4, 16, GUILayout.MinWidth(118));
                if (newFps != fps)
                {
                    fps = newFps;
                    stamp = EditorApplication.timeSinceStartup;
                }
                GUILayout.Label("帧/秒", GUILayout.Width(38));
                showLine = GUILayout.Toggle(showLine, "脚线", GUILayout.Width(59));
                lowLight = GUILayout.Toggle(lowLight, "暗底", GUILayout.Width(59));
                GUILayout.Space(8);
            }
            GUILayout.Space(3);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(10);
                var tex = outfit == 0 ? ice : amber;
                float side = Mathf.Floor(Mathf.Min(64, (position.width - 30) / 9f));
                float cell = side / p;
                float width = (position.width - 24) / 9;
                for (int c = 0; c < 9; c++)
                {
                    var tile = GUILayoutUtility.GetRect(width, cell + 19, GUILayout.ExpandWidth(false));
                    var pic = new Rect(tile.center.x - cell * .5f, tile.y, cell, cell);
                    EditorGUI.DrawRect(new Rect(tile.x, tile.y, tile.width - 1, cell), c == column ? new Color32(245, 213, 145, 255) : Paper);
                    GUI.DrawTextureWithTexCoords(pic, tex, Uv(row, c), true);
                    GUI.Label(new Rect(tile.x, pic.yMax, tile.width, 19), FrameLabels[c], EditorStyles.centeredGreyMiniLabel);
                    if (GUI.Button(tile, GUIContent.none, GUIStyle.none))
                    {
                        held = KeyCode.None;
                        playing = false;
                        column = c;
                    }
                }
                GUILayout.Space(6);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(8);
                GUILayout.Label("64 × 64    ·    24 PPU    ·    点击下方帧格检查动作    ·    仅编辑器", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("部件和授权", GUILayout.Width(90)))
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "LPC-Credits.txt");
                GUILayout.Space(8);
            }
            GUILayout.Space(4);
        }
    }
}
