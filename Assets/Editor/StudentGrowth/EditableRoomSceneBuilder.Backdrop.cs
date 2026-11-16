using System.Collections.Generic;
using System.IO;
using StudentGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowthEditor
{
    /// <summary>
    /// 「整图底图」房间（目前只有教室）。与家里四间房共用同一套 Aseprite 布局流程和家具摆放规则
    /// （根物体 = 贴图底边中心、1:1 不缩放、碰撞盒按规则生成），区别只在房间壳：
    ///
    ///   家里：地板 / 墙是材质砖铺出来的两层 Tilemap，墙厚固定，碰撞墙、门、移动范围都从墙厚推出来。
    ///   教室：一整张手绘透视底图（斜墙、窗户光影），构建器**不碰底图和墙面装饰**，
    ///         墙、可走范围、交互点的位置改由布局文件里的切片标定：
    ///
    ///     block:&lt;名字&gt;    一块矩形的实体碰撞（南北墙）。
    ///     slope:&lt;名字&gt;    斜墙（东西墙）：切片的一条对角线 = 墙脚线，User Data 写 side=west|east。
    ///                      生成的是多边形碰撞体。不要用矩形台阶去近似斜墙 ——
    ///                      贴着墙走会被每一级台阶的下沿卡住（2026-11-16 试过 0.5 和 0.2 两种级差）。
    ///     walk:feet        主角**脚底**能到的范围（一个矩形），移动范围从它推出来。
    ///     zone:&lt;对象名&gt;  场景里已有、没有贴图的交互点（黑板 / 讲桌 / 出口）：只定位置和触发盒大小，
    ///                      活动、提示文案、交互范围、优先级都不动。
    ///     spawn:&lt;id&gt;      出生点，与家里相同。
    ///
    /// 流程：python Tools/room_layout.py school export
    ///        → 菜单 Tools/Student Growth/School/Rebuild From Aseprite Layout
    /// 布局文件里那张底图只是参照（不导出）。墙面装饰改过之后，用
    /// Tools/Student Growth/School/Export Layout Backdrop 重新出一张。
    /// </summary>
    public static partial class EditableRoomSceneBuilder
    {
        private static readonly RoomConfig SchoolRoom = new RoomConfig
        {
            Key = "school", Tag = "School", Label = "教室",
            ScenePath = "Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity",
            Backdrop = true,
            ArtDirOverride = "Assets/Art/New2_0/School/Editable/Layout",
            PropDirOverride = "Assets/Art/New2_0/School/Editable/Props",
            DecorRoot = "EditableSchoolFurniture",
        };

        private const string CollisionRootName = "Collision";
        private const float SlopeDepth = 1.5f;
        private const string BackdropReferencePath = "Tools/aseprite/school_backdrop.png";
        private const int BackdropCanvasW = 1536;
        private const int BackdropCanvasH = 1024;
        private const int BackdropPpu = 64;

        // 可达性体检：通道至少要比主角碰撞体宽 / 高出这么多（四周各一半），否则算「挤不过去」。
        // 2026-11-16 的教室就是只差在这上面：通道 1.16，主角 1.367。
        private const float ReachClearance = .2f;
        private const float ReachStep = .05f;

        [MenuItem("Tools/Student Growth/School/Rebuild From Aseprite Layout")]
        public static void RebuildSchool()
        {
            Rebuild(SchoolRoom);
        }

        [MenuItem("Tools/Student Growth/School/Validate Editable Classroom")]
        public static void ValidateSchool()
        {
            Validate(SchoolRoom);
        }

        // ───────────────────────── 重建 ─────────────────────────

        private static void RebuildBackdrop(RoomConfig config)
        {
            room = config;
            Layout layout = LoadLayout();
            if (layout == null)
            {
                return;
            }

            if (!layout.backdrop)
            {
                Debug.LogError(LogTag + "布局表不是整图底图模式（缺 kind=backdrop 图层），没有重建。");
                return;
            }

            if (SceneManager.GetActiveScene().isDirty)
            {
                EditorSceneManager.SaveOpenScenes();
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RoomSpace space = new RoomSpace(layout);

            // 教室家具身上没有任何活动 / 对话配置（交互点是另外三个没有贴图的对象），
            // 所以整批清掉重建，不留旧结构（贴图挂在根物体上、根物体带非整数缩放）。
            GameObject decorRoot = Find(scene, room.DecorRoot);
            if (decorRoot == null)
            {
                Debug.LogError(LogTag + "场景里没有 " + room.DecorRoot + "。");
                return;
            }

            for (int i = decorRoot.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(decorRoot.transform.GetChild(i).gameObject);
            }

            BuildProps(scene, layout, space);
            ApplyStackedSorting(scene, layout, space);
            BuildBlocks(scene, layout, space);
            PlaceZones(scene, layout, space);
            PlaceSpawns(scene, layout, space);
            ConfigureBackdropPlayer(scene, layout, space);
            ApplySortingOrders(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log(LogTag + "已按 Aseprite 布局重建 " + ScenePath + (saved ? "（已保存）" : "（保存失败）"));
            Validate(config);
        }

        /// <summary>
        /// 摆在别的家具上面的小物件：自己的底边比承载它的家具高，按底边排序会被压到后面。
        /// 把排序点挪到承载家具的底边再往前一点，它就始终压在那件家具上、并且和它一起被主角遮挡。
        /// </summary>
        private static void ApplyStackedSorting(Scene scene, Layout layout, RoomSpace space)
        {
            Dictionary<string, float> bottoms = new Dictionary<string, float>();
            for (int i = 0; i < layout.props.Length; i++)
            {
                bottoms[layout.props[i].name] = space.Y(layout.props[i].y + layout.props[i].h);
            }

            for (int i = 0; i < layout.props.Length; i++)
            {
                PropEntry entry = layout.props[i];
                if (string.IsNullOrEmpty(entry.on))
                {
                    continue;
                }

                float carrierBottom;
                GameObject go = Find(scene, entry.name);
                MapObjectYSorter sorter = go != null ? go.GetComponent<MapObjectYSorter>() : null;
                if (sorter == null || !bottoms.TryGetValue(entry.on, out carrierBottom))
                {
                    Debug.LogError(LogTag + entry.name + " 写了 on=" + entry.on + "，但找不到这件家具。");
                    continue;
                }

                sorter.sortYOffset = carrierBottom - bottoms[entry.name] - .01f;
            }
        }

        private static Rect WorldRect(RectEntry r, RoomSpace space)
        {
            return Rect.MinMaxRect(space.X(r.x), space.Y(r.y + r.h), space.X(r.x + r.w), space.Y(r.y));
        }

        private static void BuildBlocks(Scene scene, Layout layout, RoomSpace space)
        {
            GameObject root = Find(scene, CollisionRootName);
            if (root == null)
            {
                Debug.LogError(LogTag + "场景里没有 " + CollisionRootName + "。");
                return;
            }

            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            for (int i = 0; layout.blocks != null && i < layout.blocks.Length; i++)
            {
                Rect rect = WorldRect(layout.blocks[i], space);
                GameObject go = new GameObject("Block_" + layout.blocks[i].name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
                go.AddComponent<BoxCollider2D>().size = rect.size;
            }

            // 斜墙：对角线朝房间一侧，另一侧往外垫 SlopeDepth 厚
            for (int i = 0; layout.slopes != null && i < layout.slopes.Length; i++)
            {
                RectEntry slope = layout.slopes[i];
                Rect rect = WorldRect(slope, space);
                bool west = slope.side == "west";
                // west：对角线从右上到左下；east：从左上到右下
                Vector2 top = new Vector2(west ? rect.xMax : rect.xMin, rect.yMax);
                Vector2 bottom = new Vector2(west ? rect.xMin : rect.xMax, rect.yMin);
                float outer = west ? rect.xMin - SlopeDepth : rect.xMax + SlopeDepth;
                GameObject go = new GameObject("Slope_" + slope.name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = Vector3.zero;
                PolygonCollider2D polygon = go.AddComponent<PolygonCollider2D>();
                polygon.pathCount = 1;
                polygon.SetPath(0, new[]
                {
                    top, bottom, new Vector2(outer, rect.yMin), new Vector2(outer, rect.yMax),
                });
            }
        }

        private static void PlaceZones(Scene scene, Layout layout, RoomSpace space)
        {
            for (int i = 0; layout.zones != null && i < layout.zones.Length; i++)
            {
                Rect rect = WorldRect(layout.zones[i], space);
                GameObject go = Find(scene, layout.zones[i].name);
                if (go == null || go.GetComponent<MapInteractionTarget>() == null)
                {
                    Debug.LogError(LogTag + "场景里没有交互点 " + layout.zones[i].name
                        + "。本构建器只挪现有的交互点，不新建（活动配置在它身上）。");
                    continue;
                }

                go.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
                BoxCollider2D box = go.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.isTrigger = true;
                    box.offset = Vector2.zero;
                    box.size = rect.size;
                }
            }
        }

        /// <summary>主角碰撞体在运行时（放大之后）相对根物体的范围。</summary>
        private static bool TryGetRuntimeBody(Scene scene, out RpgPlayerController rpg, out CapsuleCollider2D capsule,
            out Vector2 size, out Vector2 offset)
        {
            rpg = null;
            capsule = null;
            size = Vector2.zero;
            offset = Vector2.zero;
            GameObject player = Find(scene, "PlayerRpg");
            if (player == null)
            {
                return false;
            }

            rpg = player.GetComponent<RpgPlayerController>();
            capsule = player.GetComponent<CapsuleCollider2D>();
            if (rpg == null || capsule == null)
            {
                return false;
            }

            float scale = rpg.visualScale > 0f ? rpg.visualScale : 1f;
            size = capsule.size * scale;
            offset = capsule.offset * scale;
            return true;
        }

        /// <summary>
        /// 运行时 RpgPlayerController 会把序列化的移动范围再内缩 (0.45, 0.92) x (放大倍数 - 1)。
        /// 这里从「脚底能到的范围」反推出该写进场景的值：
        ///   横向：角色绘制区（运行时半宽 0.45 x 放大倍数）不出范围；
        ///   纵向：碰撞体底边（脚底）不出范围。
        /// </summary>
        private static void ConfigureBackdropPlayer(Scene scene, Layout layout, RoomSpace space)
        {
            RpgPlayerController rpg;
            CapsuleCollider2D capsule;
            Vector2 size, offset;
            if (!TryGetRuntimeBody(scene, out rpg, out capsule, out size, out offset))
            {
                Debug.LogError(LogTag + "场景里没有带 RpgPlayerController 和 CapsuleCollider2D 的 PlayerRpg。");
                return;
            }

            if (layout.walk == null || layout.walk.Length != 1)
            {
                Debug.LogError(LogTag + "布局文件里要有且只有一个 walk:feet 切片（主角脚底能到的范围）。");
            }
            else
            {
                Rect feet = WorldRect(layout.walk[0], space);
                float scale = rpg.visualScale > 0f ? rpg.visualScale : 1f;
                float feetOffset = offset.y - size.y * .5f;   // 脚底相对根物体，负数
                float halfDraw = PlayerMarginX * scale;
                Vector2 shrink = new Vector2(PlayerMarginX, .92f) * (scale - 1f);
                rpg.useMovementBounds = true;
                rpg.movementMin = new Vector2(feet.xMin + halfDraw, feet.yMin - feetOffset) - shrink;
                rpg.movementMax = new Vector2(feet.xMax - halfDraw, feet.yMax - feetOffset) + shrink;
                EditorUtility.SetDirty(rpg);
            }

            if (layout.spawns.Length > 0)
            {
                rpg.transform.position = new Vector3(
                    space.X(layout.spawns[0].x), space.Y(layout.spawns[0].y), rpg.transform.position.z);
                FullscreenMapSceneController map = Object.FindAnyObjectByType<FullscreenMapSceneController>();
                if (map != null)
                {
                    map.defaultSpawnPointId = layout.spawns[0].id;
                }
            }
        }

        // ───────────────────────── 体检 ─────────────────────────

        private static void ValidateBackdrop(RoomConfig config)
        {
            room = config;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogWarning(LogTag + "当前打开的不是" + room.Label + "场景，体检跳过。");
                return;
            }

            Physics2D.SyncTransforms();
            int problems = 0;

            GameObject decorRoot = Find(scene, room.DecorRoot);
            if (decorRoot != null)
            {
                foreach (Transform prop in decorRoot.transform)
                {
                    if (prop.lossyScale != Vector3.one || prop.eulerAngles != Vector3.zero)
                    {
                        Debug.LogError(LogTag + prop.name + " 带缩放或旋转（家具一律 1:1）。", prop);
                        problems++;
                    }

                    Transform visual = prop.Find("Visual");
                    SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
                    if (renderer == null || renderer.sprite == null)
                    {
                        continue;   // 贴地的（根物体上直接挂贴图）不查底边
                    }

                    Bounds b = renderer.bounds;
                    if (Mathf.Abs(b.center.x - prop.position.x) > .05f || Mathf.Abs(b.min.y - prop.position.y) > .05f)
                    {
                        Debug.LogError(LogTag + prop.name + " 的贴图底边中心不在根物体上 —— 碰撞体和排序会与画面脱节。"
                            + "请拖根物体，不要单独拖 Visual。", prop);
                        problems++;
                    }

                    BoxCollider2D box = prop.GetComponent<BoxCollider2D>();
                    if (box != null && !box.bounds.Intersects(b))
                    {
                        Debug.LogError(LogTag + prop.name + " 的碰撞体与贴图不相交。", prop);
                        problems++;
                    }
                }
            }

            problems += CheckReachability(scene);

            if (problems == 0)
            {
                Debug.Log(LogTag + "体检通过：家具贴图 / 碰撞 / 缩放正常；可走区连成一块，出生点与全部交互点都走得到。");
            }
            else
            {
                Debug.LogError(LogTag + "体检发现 " + problems + " 个问题，见上。");
            }
        }

        /// <summary>
        /// 拿主角运行时的碰撞体（再四周各多留 ReachClearance / 2）在网格上做填充：
        ///   1. 出生点必须是空的（不压在墙或家具里）；
        ///   2. 空着的地方必须和出生点连成一块 —— 有走不到的孤岛就是通道被堵了；
        ///   3. 每个交互点都要有一片走得到、且在它交互范围之内的落脚处。
        /// </summary>
        private static int CheckReachability(Scene scene)
        {
            RpgPlayerController rpg;
            CapsuleCollider2D capsule;
            Vector2 size, offset;
            if (!TryGetRuntimeBody(scene, out rpg, out capsule, out size, out offset))
            {
                Debug.LogError(LogTag + "可达性体检：场景里没有 PlayerRpg。");
                return 1;
            }

            float scale = rpg.visualScale > 0f ? rpg.visualScale : 1f;
            Vector2 shrink = new Vector2(PlayerMarginX, .92f) * (scale - 1f);
            Vector2 min = rpg.movementMin + shrink;
            Vector2 max = rpg.movementMax - shrink;
            int nx = Mathf.FloorToInt((max.x - min.x) / ReachStep) + 1;
            int ny = Mathf.FloorToInt((max.y - min.y) / ReachStep) + 1;
            if (nx <= 1 || ny <= 1)
            {
                Debug.LogError(LogTag + "可达性体检：主角的移动范围是空的。");
                return 1;
            }

            Collider2D[] buffer = new Collider2D[16];
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            Vector2 grown = size + new Vector2(ReachClearance, ReachClearance);

            bool[,] free = new bool[nx, ny];
            for (int ix = 0; ix < nx; ix++)
            {
                for (int iy = 0; iy < ny; iy++)
                {
                    Vector2 pos = new Vector2(min.x + ix * ReachStep, min.y + iy * ReachStep);
                    int hits = Physics2D.OverlapCapsule(pos + offset, grown, CapsuleDirection2D.Vertical, 0f, filter, buffer);
                    bool blocked = false;
                    for (int i = 0; i < hits; i++)
                    {
                        if (buffer[i] != capsule && !buffer[i].isTrigger)
                        {
                            blocked = true;
                        }
                    }

                    free[ix, iy] = !blocked;
                }
            }

            int problems = 0;
            Vector2 spawn = rpg.transform.position;
            GameObject spawnRoot = Find(scene, "PlayerSpawnPoints");
            if (spawnRoot != null && spawnRoot.transform.childCount > 0)
            {
                spawn = spawnRoot.transform.GetChild(0).position;
            }

            int sx = Mathf.Clamp(Mathf.RoundToInt((spawn.x - min.x) / ReachStep), 0, nx - 1);
            int sy = Mathf.Clamp(Mathf.RoundToInt((spawn.y - min.y) / ReachStep), 0, ny - 1);
            if (!free[sx, sy])
            {
                Debug.LogError(LogTag + "出生点 " + spawn.ToString("F2") + " 压在墙或家具里（或离它不到 "
                    + (ReachClearance * .5f).ToString("F2") + "）。");
                return 1;
            }

            bool[,] reached = new bool[nx, ny];
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            reached[sx, sy] = true;
            queue.Enqueue(new Vector2Int(sx, sy));
            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int x = c.x + (d == 0 ? 1 : d == 1 ? -1 : 0);
                    int y = c.y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (x >= 0 && x < nx && y >= 0 && y < ny && free[x, y] && !reached[x, y])
                    {
                        reached[x, y] = true;
                        queue.Enqueue(new Vector2Int(x, y));
                    }
                }
            }

            // 走不到的空地：只报够大的（0.5 平方单位以上），家具之间的小夹缝不算
            bool[,] seen = new bool[nx, ny];
            for (int ix = 0; ix < nx; ix++)
            {
                for (int iy = 0; iy < ny; iy++)
                {
                    if (!free[ix, iy] || reached[ix, iy] || seen[ix, iy])
                    {
                        continue;
                    }

                    int cells = 0;
                    int ax = ix, bx = ix, ay = iy, by = iy;
                    seen[ix, iy] = true;
                    queue.Enqueue(new Vector2Int(ix, iy));
                    while (queue.Count > 0)
                    {
                        Vector2Int c = queue.Dequeue();
                        cells++;
                        ax = Mathf.Min(ax, c.x);
                        bx = Mathf.Max(bx, c.x);
                        ay = Mathf.Min(ay, c.y);
                        by = Mathf.Max(by, c.y);
                        for (int d = 0; d < 4; d++)
                        {
                            int x = c.x + (d == 0 ? 1 : d == 1 ? -1 : 0);
                            int y = c.y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                            if (x >= 0 && x < nx && y >= 0 && y < ny && free[x, y] && !reached[x, y] && !seen[x, y])
                            {
                                seen[x, y] = true;
                                queue.Enqueue(new Vector2Int(x, y));
                            }
                        }
                    }

                    float area = cells * ReachStep * ReachStep;
                    if (area >= .5f)
                    {
                        Debug.LogError(LogTag + "有一块 " + area.ToString("F1") + " 平方单位的空地从出生点走不到：x "
                            + (min.x + ax * ReachStep).ToString("F2") + ".." + (min.x + bx * ReachStep).ToString("F2") + "，y "
                            + (min.y + ay * ReachStep).ToString("F2") + ".." + (min.y + by * ReachStep).ToString("F2")
                            + "（主角位置坐标）。通往它的通道比主角碰撞体 " + size.ToString("F2") + " 宽裕不到 " + ReachClearance + "。");
                        problems++;
                    }
                }
            }

            foreach (MapInteractionTarget target in Object.FindObjectsByType<MapInteractionTarget>(FindObjectsInactive.Exclude))
            {
                Vector2 point = target.transform.position;
                int cells = 0;
                for (int ix = 0; ix < nx; ix++)
                {
                    for (int iy = 0; iy < ny; iy++)
                    {
                        if (reached[ix, iy] && Vector2.Distance(
                                new Vector2(min.x + ix * ReachStep, min.y + iy * ReachStep), point) <= target.interactionRange)
                        {
                            cells++;
                        }
                    }
                }

                float area = cells * ReachStep * ReachStep;
                if (area < .5f)
                {
                    Debug.LogError(LogTag + "交互点 " + target.name + "（范围 " + target.interactionRange.ToString("F2")
                        + "）走得到的落脚处只有 " + area.ToString("F2") + " 平方单位，基本选不中。", target);
                    problems++;
                }
            }

            return problems;
        }

        // ───────────────────────── 布局参照图 ─────────────────────────

        /// <summary>
        /// 把「底图 + 墙面装饰 + 地毯」渲染成与布局画布等大的一张图，给 Aseprite 布局文件当参照。
        /// 家具、主角不画进去。只在墙面装饰或底图改过之后才需要重出；出完跑
        /// python Tools/room_layout.py school build --force 会重建布局文件（**覆盖手工布局**），
        /// 所以日常更稳妥的做法是在 Aseprite 里把 Backdrop 图层的图换掉。
        /// </summary>
        [MenuItem("Tools/Student Growth/School/Export Layout Backdrop")]
        public static void ExportSchoolBackdrop()
        {
            room = SchoolRoom;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError(LogTag + "请先打开" + room.Label + "场景再导出参照图。");
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError(LogTag + "场景里没有主相机。");
                return;
            }

            List<GameObject> hidden = new List<GameObject>();
            foreach (string name in new[] { room.DecorRoot, room.InteractRoot, "PlayerRpg" })
            {
                GameObject go = Find(scene, name);
                if (go != null && go.activeSelf)
                {
                    go.SetActive(false);
                    hidden.Add(go);
                }
            }

            Vector3 oldPosition = camera.transform.position;
            float oldOrtho = camera.orthographicSize;
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture rt = new RenderTexture(BackdropCanvasW, BackdropCanvasH, 24);
            rt.filterMode = FilterMode.Point;
            Texture2D texture = new Texture2D(BackdropCanvasW, BackdropCanvasH, TextureFormat.RGBA32, false);
            try
            {
                camera.transform.position = new Vector3(0f, 0f, oldPosition.z);
                camera.orthographicSize = BackdropCanvasH / (float)BackdropPpu * .5f;
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, BackdropCanvasW, BackdropCanvasH), 0, 0);
                texture.Apply();
                File.WriteAllBytes(BackdropReferencePath, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = null;
                camera.targetTexture = oldTarget;
                camera.transform.position = oldPosition;
                camera.orthographicSize = oldOrtho;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(texture);
                for (int i = 0; i < hidden.Count; i++)
                {
                    hidden[i].SetActive(true);
                }
            }

            Debug.Log(LogTag + "布局参照图已导出：" + BackdropReferencePath + "（" + BackdropCanvasW + "x" + BackdropCanvasH + "）");
        }
    }
}
