using System.Collections.Generic;
using System.IO;
using StudentGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace StudentGrowthEditor
{
    /// <summary>
    /// 卧室「可编辑场景」构建器。布局的源头是 Tools/aseprite/bedroom_layout.aseprite：
    ///
    ///   Aseprite 里挪图层 → python Tools/bedroom_layout.py export
    ///     → Assets/Art/Pixel/Generated/HomeRooms/Bedroom/ 下的三张房间壳 PNG + bedroom_layout.json
    ///     → 本菜单 Rebuild From Aseprite Layout → HomeBedroomScene
    ///
    /// 生成后的场景仍可在 Unity 里手改：
    ///   地板 / 墙是两层 Tilemap（Ground_Tilemap / Wall_Tilemap），配套调色板 BedroomShellPalette；
    ///   每件家具是一个独立对象，**根物体 = 贴图底边中心**（碰撞体、Y 排序都以它为准），
    ///   贴图在子物体 Visual 上。要挪家具请拖根物体，不要单独拖 Visual
    ///   —— 2026-10-24 那次「贴图与碰撞体错位」就是只拖了 Visual 造成的。
    ///
    /// ⚠️ 重建会用布局表覆盖家具位置、壳瓦片、墙碰撞、门与出生点。
    ///    在 Unity 里手摆过又想保留，就不要再跑重建，或者先把改动同步回 .aseprite。
    ///
    /// 只改这些：房间壳、家具、墙碰撞、门位置、出生点、相机。
    /// 不动：HUD、交互流程控制器、玩家对象本体、床上的活动配置。
    /// </summary>
    public static class BedroomEditableSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity";
        private const string ArtDir = "Assets/Art/Pixel/Generated/HomeRooms/Bedroom";
        private const string LayoutPath = ArtDir + "/bedroom_layout.json";
        private const string FloorPath = ArtDir + "/bedroom_floor.png";
        private const string WallsPath = ArtDir + "/bedroom_walls.png";
        private const string ShadePath = ArtDir + "/bedroom_shade.png";
        private const string PropDir = "Assets/Art/Pixel/Generated/HomeReference/Props";
        private const string TileDir = "Assets/Tiles/StudentGrowth/HomeRooms";
        private const string TileSetPath = TileDir + "/BedroomShellTileSet.asset";
        private const string PaletteDir = "Assets/TilePalettes/StudentGrowth/HomeRooms";
        private const string PaletteName = "BedroomShellPalette";

        // 侧墙门：按西墙朝向原生绘制的四帧（关门 + 开门三帧），由 Tools/door_sidewall.py 生成。
        // 用它时门面不旋转；正面门旋转 90° 的旧做法只留给没有原生素材的方向。
        private static readonly string[] SideDoorFrames =
        {
            PropDir + "/home_ref_door_sidewall.png",
            PropDir + "/home_ref_door_sidewall_open_01.png",
            PropDir + "/home_ref_door_sidewall_open_02.png",
            PropDir + "/home_ref_door_sidewall_open_03.png",
        };

        // 玩家中心离墙内沿的最小距离，两个方向分开给：
        //   纵向 0.9 —— 沿用 HomeRoomsBuilder 的口径（贴北墙时头顶到墙根、贴南墙时脚底到墙根）。
        //   横向 0.45 —— 等于角色绘制区的半宽。RpgPlayerController 在运行时把角色放大到 1.25 倍，
        //               并把夹取范围再内缩 0.45 x 0.25 = 0.1125；此时绘制区半宽是 0.5625，
        //               两者相减正好是 0.45，所以角色的左 / 右边缘刚好贴到墙内沿。
        //               HomeRoomsBuilder 横向也用 0.9，角色离东西墙永远差 0.45，走不到侧墙的门跟前。
        private const float PlayerMarginX = .45f;
        private const float PlayerMarginY = .9f;
        private const float DoorTriggerDepth = .9f;
        private const float DoorTriggerSpan = 1.9f;

        // 与场景里 PlayerRpg 的 CapsuleCollider2D 一致（见 AGENTS §21.2）。
        private const float PlayerHalfWidth = .2125f;
        private const float PlayerBottom = -.9375f;
        private const float PlayerTop = .1281f;

        [System.Serializable]
        private sealed class Layout
        {
            public int canvasW;
            public int canvasH;
            public int ppu;
            public int tile;
            public int wall;
            public PropEntry[] props;
            public SpawnEntry[] spawns;
            public DoorEntry[] doors;
        }

        [System.Serializable]
        private sealed class PropEntry
        {
            public string name;
            public string kind;
            public string sprite;
            public string collider;
            public bool visible;
            public int x;
            public int y;
            public int w;
            public int h;
        }

        [System.Serializable]
        private sealed class SpawnEntry
        {
            public string id;
            public float x;
            public float y;
        }

        [System.Serializable]
        private sealed class DoorEntry
        {
            public string name;
            public string side;
            public string scene;
            public string spawn;
            public string label;
            public int x;
            public int y;
            public int w;
            public int h;
        }

        /// <summary>画布像素 ↔ 世界坐标：画布中心 = 世界原点，y 轴翻转。</summary>
        private readonly struct RoomSpace
        {
            public readonly float Ppu;
            public readonly float HalfW;
            public readonly float HalfH;
            public readonly float Wall;

            public RoomSpace(Layout layout)
            {
                Ppu = layout.ppu;
                HalfW = layout.canvasW / Ppu * .5f;
                HalfH = layout.canvasH / Ppu * .5f;
                Wall = layout.wall / Ppu;
            }

            public float X(float px) { return px / Ppu - HalfW; }
            public float Y(float px) { return HalfH - px / Ppu; }
            public float InnerHalfW { get { return HalfW - Wall; } }
            public float InnerHalfH { get { return HalfH - Wall; } }
        }

        [MenuItem("Tools/Student Growth/Maps/Bedroom/Rebuild From Aseprite Layout")]
        public static void Rebuild()
        {
            Layout layout = LoadLayout();
            if (layout == null)
            {
                return;
            }

            RoomSpace space = new RoomSpace(layout);
            ConfigureShellTexture(FloorPath, layout.ppu);
            ConfigureShellTexture(WallsPath, layout.ppu);
            ConfigureShellTexture(ShadePath, layout.ppu);
            for (int i = 0; i < SideDoorFrames.Length; i++)
            {
                ConfigureShellTexture(SideDoorFrames[i], layout.ppu);
            }

            RoomShellTileSet tileSet = RebuildTileSet(layout);
            if (tileSet == null)
            {
                return;
            }

            RebuildPalette(tileSet);

            if (SceneManager.GetActiveScene().isDirty)
            {
                EditorSceneManager.SaveOpenScenes();
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 切场景会卸载没人引用的资产：之前拿到的 tileSet 里的 Tile 全部变成「已销毁」，
            // SetTile 时逐个判空就一格都铺不上（2026-11-15 实测：11 层 Tilemap 全空）。必须重新加载。
            tileSet = AssetDatabase.LoadAssetAtPath<RoomShellTileSet>(TileSetPath);
            if (tileSet == null)
            {
                Debug.LogError("[Bedroom] 瓦片集重新加载失败：" + TileSetPath);
                return;
            }

            BuildShell(scene, layout, space, tileSet);
            BuildProps(scene, layout, space);
            BuildWalls(scene, layout, space);
            PlaceDoors(scene, layout, space);
            PlaceSpawns(scene, layout, space);
            ConfigureCameraAndPlayer(scene, layout, space);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log("[Bedroom] 已按 Aseprite 布局重建 " + ScenePath + (saved ? "（已保存）" : "（保存失败）"));
            Validate();
        }

        // ───────────────────────── 布局表 ─────────────────────────

        private static Layout LoadLayout()
        {
            if (!File.Exists(LayoutPath))
            {
                Debug.LogError("[Bedroom] 找不到 " + LayoutPath + "，先跑 python Tools/bedroom_layout.py export");
                return null;
            }

            Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
            if (layout == null || layout.ppu <= 0 || layout.tile <= 0 || layout.wall <= 0
                || layout.canvasW % layout.tile != 0 || layout.canvasH % layout.tile != 0)
            {
                Debug.LogError("[Bedroom] 布局表不合法（画布必须是整数格，墙厚必须大于 0）：" + LayoutPath);
                return null;
            }

            return layout;
        }

        private static void ConfigureShellTexture(string path, int ppu)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Bedroom] 房间壳贴图缺失：" + path);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        // ───────────────────────── 瓦片集与调色板 ─────────────────────────

        private static RoomShellTileSet RebuildTileSet(Layout layout)
        {
            Texture2D floor = AssetDatabase.LoadAssetAtPath<Texture2D>(FloorPath);
            Texture2D walls = AssetDatabase.LoadAssetAtPath<Texture2D>(WallsPath);
            if (floor == null || walls == null
                || floor.width != layout.canvasW || floor.height != layout.canvasH
                || walls.width != layout.canvasW || walls.height != layout.canvasH)
            {
                Debug.LogError("[Bedroom] 房间壳贴图尺寸与布局表不一致，重新 export 一次。");
                return null;
            }

            EnsureFolder(TileDir);
            if (AssetDatabase.LoadAssetAtPath<RoomShellTileSet>(TileSetPath) != null)
            {
                AssetDatabase.DeleteAsset(TileSetPath);
            }

            RoomShellTileSet tileSet = ScriptableObject.CreateInstance<RoomShellTileSet>();
            AssetDatabase.CreateAsset(tileSet, TileSetPath);

            int columns = layout.canvasW / layout.tile;
            int rows = layout.canvasH / layout.tile;
            TileBase[] floorTiles = new TileBase[columns * rows];
            TileBase[] wallTiles = new TileBase[columns * rows];
            for (int topRow = 0; topRow < rows; topRow++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int index = topRow * columns + column;
                    if (CellHasFloor(layout, column, topRow))
                    {
                        floorTiles[index] = CreateTile(tileSet, floor, layout, column, topRow, "BedroomFloor");
                    }

                    if (CellHasWall(layout, column, topRow))
                    {
                        wallTiles[index] = CreateTile(tileSet, walls, layout, column, topRow, "BedroomWall");
                    }
                }
            }

            tileSet.Configure(columns, rows, floorTiles, wallTiles);
            EditorUtility.SetDirty(tileSet);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(TileSetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<RoomShellTileSet>(TileSetPath);
        }

        private static Tile CreateTile(
            RoomShellTileSet parent, Texture2D texture, Layout layout, int column, int topRow, string prefix)
        {
            Rect rect = new Rect(
                column * layout.tile,
                texture.height - (topRow + 1) * layout.tile,
                layout.tile,
                layout.tile);
            Sprite sprite = Sprite.Create(
                texture, rect, new Vector2(.5f, .5f), layout.ppu, 0, SpriteMeshType.FullRect);
            sprite.name = prefix + "_" + column.ToString("00") + "_" + topRow.ToString("00");
            AssetDatabase.AddObjectToAsset(sprite, parent);

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = prefix + "Tile_" + column.ToString("00") + "_" + topRow.ToString("00");
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.AddObjectToAsset(tile, parent);
            return tile;
        }

        /// <summary>这一格的像素范围是否与矩形相交（墙厚 160 不是 64 的整数倍，边界格两层都要有）。</summary>
        private static bool CellOverlaps(Layout layout, int column, int topRow, int x0, int y0, int x1, int y1)
        {
            int cx0 = column * layout.tile;
            int cy0 = topRow * layout.tile;
            return cx0 < x1 && cx0 + layout.tile > x0 && cy0 < y1 && cy0 + layout.tile > y0;
        }

        private static bool CellHasFloor(Layout layout, int column, int topRow)
        {
            if (CellOverlaps(layout, column, topRow,
                layout.wall, layout.wall, layout.canvasW - layout.wall, layout.canvasH - layout.wall))
            {
                return true;
            }

            for (int i = 0; i < layout.doors.Length; i++)
            {
                DoorEntry door = layout.doors[i];
                if (CellOverlaps(layout, column, topRow, door.x, door.y, door.x + door.w, door.y + door.h))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CellHasWall(Layout layout, int column, int topRow)
        {
            // 完全落在可走区里的格子没有墙像素
            int x0 = column * layout.tile;
            int y0 = topRow * layout.tile;
            bool inside = x0 >= layout.wall && x0 + layout.tile <= layout.canvasW - layout.wall
                && y0 >= layout.wall && y0 + layout.tile <= layout.canvasH - layout.wall;
            return !inside;
        }

        private static void RebuildPalette(RoomShellTileSet tileSet)
        {
            EnsureFolder(PaletteDir);
            string palettePath = PaletteDir + "/" + PaletteName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null)
            {
                AssetDatabase.DeleteAsset(palettePath);
            }

            GameObject palette = GridPaletteUtility.CreateNewPalette(
                PaletteDir, PaletteName, GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual, Vector3.one, GridLayout.CellSwizzle.XYZ);
            if (palette == null)
            {
                Debug.LogWarning("[Bedroom] 调色板创建失败，场景仍会生成，只是 Tile Palette 里没有这套瓦片。");
                return;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(palettePath);
            Tilemap tilemap = contents.GetComponentInChildren<Tilemap>();
            if (tilemap != null)
            {
                // 调色板里按画布原样摆一份：上半是墙，隔一行是地板，方便整块框选。
                for (int topRow = 0; topRow < tileSet.Rows; topRow++)
                {
                    for (int column = 0; column < tileSet.Columns; column++)
                    {
                        int index = topRow * tileSet.Columns + column;
                        if (tileSet.WallTiles[index] != null)
                        {
                            tilemap.SetTile(new Vector3Int(column, -topRow, 0), tileSet.WallTiles[index]);
                        }

                        if (tileSet.FloorTiles[index] != null)
                        {
                            tilemap.SetTile(
                                new Vector3Int(column, -topRow - tileSet.Rows - 1, 0), tileSet.FloorTiles[index]);
                        }
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(contents, palettePath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        // ───────────────────────── 场景：房间壳 ─────────────────────────

        private static void BuildShell(Scene scene, Layout layout, RoomSpace space, RoomShellTileSet tileSet)
        {
            // 旧的整张底图与停用的参考图：整张底图只停用不删（留作对照），参考图删掉。
            GameObject oldArt = Find(scene, "RoomSpace_Background");
            if (oldArt != null)
            {
                oldArt.SetActive(false);
            }

            GameObject guide = Find(scene, "RoomReference_Guide_Disabled");
            if (guide != null)
            {
                Object.DestroyImmediate(guide);
            }

            GameObject grid = Find(scene, "Grid");
            if (grid == null)
            {
                Debug.LogError("[Bedroom] 场景里没有 Grid。");
                return;
            }

            // 模板留下的 11 层 Tilemap：只用 Ground / Wall 两层，其余清空（含旧 24x15 布局的残留瓦片）。
            Tilemap[] all = grid.GetComponentsInChildren<Tilemap>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].ClearAllTiles();
            }

            Tilemap ground = FindTilemap(grid, "Ground_Tilemap", -100);
            Tilemap wall = FindTilemap(grid, "Wall_Tilemap", -80);
            if (ground == null || wall == null)
            {
                Debug.LogError("[Bedroom] Grid 下缺 Ground_Tilemap 或 Wall_Tilemap。");
                return;
            }

            for (int topRow = 0; topRow < tileSet.Rows; topRow++)
            {
                for (int column = 0; column < tileSet.Columns; column++)
                {
                    int index = topRow * tileSet.Columns + column;
                    Vector3Int cell = new Vector3Int(
                        column - tileSet.Columns / 2, tileSet.Rows / 2 - 1 - topRow, 0);
                    if (tileSet.FloorTiles[index] != null)
                    {
                        ground.SetTile(cell, tileSet.FloorTiles[index]);
                    }

                    if (tileSet.WallTiles[index] != null)
                    {
                        wall.SetTile(cell, tileSet.WallTiles[index]);
                    }
                }
            }

            ground.CompressBounds();
            wall.CompressBounds();

            // 墙脚阴影：一张半透明黑贴图，夹在地板与墙之间；不想要就关掉这个物体。
            Transform artRoot = oldArt != null ? oldArt.transform.parent : grid.transform.parent;
            Transform shade = artRoot.Find("FloorShade");
            if (shade == null)
            {
                shade = new GameObject("FloorShade").transform;
                shade.SetParent(artRoot, false);
            }

            shade.localPosition = Vector3.zero;
            SpriteRenderer shadeRenderer = shade.GetComponent<SpriteRenderer>();
            if (shadeRenderer == null)
            {
                shadeRenderer = shade.gameObject.AddComponent<SpriteRenderer>();
            }

            shadeRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadePath);
            shadeRenderer.sortingOrder = -90;
        }

        private static Tilemap FindTilemap(GameObject grid, string name, int sortingOrder)
        {
            Transform child = grid.transform.Find(name);
            if (child == null)
            {
                return null;
            }

            TilemapRenderer renderer = child.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                renderer.enabled = true;
                renderer.sortingOrder = sortingOrder;
            }

            return child.GetComponent<Tilemap>();
        }

        // ───────────────────────── 场景：家具 ─────────────────────────

        private static void BuildProps(Scene scene, Layout layout, RoomSpace space)
        {
            GameObject decorRoot = Find(scene, "DecorativeObjects");
            GameObject interactRoot = Find(scene, "InteractableObjects");
            if (decorRoot == null || interactRoot == null)
            {
                Debug.LogError("[Bedroom] 场景里缺 DecorativeObjects 或 InteractableObjects。");
                return;
            }

            HashSet<string> wanted = new HashSet<string>();
            for (int i = 0; i < layout.props.Length; i++)
            {
                wanted.Add(layout.props[i].name);
            }

            // 布局表里没有的装饰一律删掉；交互物（床）带着活动配置，不在表里只报警不删。
            for (int i = decorRoot.transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = decorRoot.transform.GetChild(i).gameObject;
                if (!wanted.Contains(child.name))
                {
                    Object.DestroyImmediate(child);
                }
            }

            for (int i = 0; i < interactRoot.transform.childCount; i++)
            {
                string name = interactRoot.transform.GetChild(i).name;
                if (!wanted.Contains(name))
                {
                    Debug.LogWarning("[Bedroom] 交互物 " + name + " 不在布局表里，位置没有更新。");
                }
            }

            for (int i = 0; i < layout.props.Length; i++)
            {
                PropEntry entry = layout.props[i];
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PropDir + "/" + entry.sprite + ".png");
                if (sprite == null)
                {
                    Debug.LogError("[Bedroom] 缺少贴图 " + entry.sprite + "（图层 " + entry.name + "）");
                    continue;
                }

                float width = entry.w / space.Ppu;
                float height = entry.h / space.Ppu;
                float centerX = space.X(entry.x + entry.w * .5f);
                float bottomY = space.Y(entry.y + entry.h);

                Transform existing = interactRoot.transform.Find(entry.name);
                if (existing == null)
                {
                    existing = decorRoot.transform.Find(entry.name);
                }

                GameObject root = existing != null ? existing.gameObject : new GameObject(entry.name);
                if (existing == null)
                {
                    root.transform.SetParent(decorRoot.transform, false);
                }

                root.SetActive(entry.visible);
                if (entry.kind == "flat")
                {
                    BuildFlat(root, sprite, centerX, bottomY + height * .5f);
                }
                else
                {
                    BuildStanding(root, sprite, entry, centerX, bottomY, width, height);
                }
            }
        }

        /// <summary>地毯类：贴图直接挂在根物体上，位置 = 贴图中心，固定排在地板之上、家具之下。</summary>
        private static void BuildFlat(GameObject root, Sprite sprite, float centerX, float centerY)
        {
            root.transform.localPosition = new Vector3(centerX, centerY, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = root.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = sprite;
            renderer.sortingOrder = 4;
        }

        /// <summary>立着的家具：根物体 = 底边中心；贴图在子物体 Visual 上，只沿 y 抬半个身高。</summary>
        private static void BuildStanding(
            GameObject root, Sprite sprite, PropEntry entry, float centerX, float bottomY, float width, float height)
        {
            root.transform.localPosition = new Vector3(centerX, bottomY, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }

            // 贴图 pivot 在中心：抬半个身高后，贴图底边正好落在根物体上。
            visual.localPosition = new Vector3(-sprite.bounds.center.x, -sprite.bounds.min.y, 0f);
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;

            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = visual.gameObject.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = sprite;

            MapObjectYSorter sorter = root.GetComponent<MapObjectYSorter>();
            if (sorter == null)
            {
                sorter = root.AddComponent<MapObjectYSorter>();
            }

            sorter.renderers = new[] { renderer };
            sorter.baseOrder = 1000;
            sorter.orderScale = 100f;
            sorter.sortYOffset = 0f;
            sorter.useRendererCenterAsSortY = false;

            // 根物体上只保留一个实体碰撞盒；旧模板的 BlockingCollider 子物体统一去掉，免得两套口径。
            Transform oldBlocking = root.transform.Find("BlockingCollider");
            if (oldBlocking != null)
            {
                Object.DestroyImmediate(oldBlocking.gameObject);
            }

            BoxCollider2D box = root.GetComponent<BoxCollider2D>();
            if (entry.collider == "none")
            {
                if (box != null)
                {
                    Object.DestroyImmediate(box);
                }
            }
            else
            {
                if (box == null)
                {
                    box = root.AddComponent<BoxCollider2D>();
                }

                box.isTrigger = false;
                if (entry.collider == "full")
                {
                    // 整件都挡（床）：四周各收一点，免得贴边卡住
                    box.size = new Vector2(width * .94f, height * .94f);
                    box.offset = new Vector2(0f, height * .5f);
                }
                else
                {
                    // 只挡落地的那一截，上半身留给 Y 排序做遮挡
                    box.size = new Vector2(width * .82f, height * .42f);
                    box.offset = new Vector2(0f, height * .21f);
                }
            }

            // 交互触发区、靠近标记：跟着床脚走（按 E 的位置在床尾和床两侧下半段）
            Transform trigger = root.transform.Find("InteractionTrigger");
            if (trigger != null && root.GetComponent<MapInteractionTarget>() == null)
            {
                // 交互组件早已删除的物体（衣柜）上残留的三个子物体
                Object.DestroyImmediate(trigger.gameObject);
                DestroyChild(root.transform, "NearbyMarker");
                DestroyChild(root.transform, "DebugRange");
            }
        }

        // ───────────────────────── 场景：墙、门、出生点、相机 ─────────────────────────

        private static void BuildWalls(Scene scene, Layout layout, RoomSpace space)
        {
            GameObject bounds = Find(scene, "CollisionBounds");
            if (bounds == null)
            {
                Debug.LogError("[Bedroom] 场景里没有 CollisionBounds。");
                return;
            }

            for (int i = bounds.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(bounds.transform.GetChild(i).gameObject);
            }

            float w = space.HalfW * 2f;
            float h = space.HalfH * 2f;
            float t = space.Wall;
            float midX = space.HalfW - t * .5f;
            float midY = space.HalfH - t * .5f;

            // 南北墙通长；东西墙只占内沿之间，再按门洞切段
            AddWallSegments(bounds.transform, layout, space, "north", new Rect(-space.HalfW, midY - t * .5f, w, t));
            AddWallSegments(bounds.transform, layout, space, "south", new Rect(-space.HalfW, -midY - t * .5f, w, t));
            AddWallSegments(bounds.transform, layout, space, "west",
                new Rect(-midX - t * .5f, -space.InnerHalfH, t, h - t * 2f));
            AddWallSegments(bounds.transform, layout, space, "east",
                new Rect(midX - t * .5f, -space.InnerHalfH, t, h - t * 2f));
        }

        private static void AddWallSegments(Transform parent, Layout layout, RoomSpace space, string side, Rect wall)
        {
            bool vertical = side == "west" || side == "east";
            List<Vector2> gaps = new List<Vector2>();
            for (int i = 0; i < layout.doors.Length; i++)
            {
                DoorEntry door = layout.doors[i];
                if (door.side != side)
                {
                    continue;
                }

                gaps.Add(vertical
                    ? new Vector2(space.Y(door.y + door.h), space.Y(door.y))
                    : new Vector2(space.X(door.x), space.X(door.x + door.w)));
            }

            gaps.Sort((a, b) => a.x.CompareTo(b.x));
            float cursor = vertical ? wall.yMin : wall.xMin;
            float end = vertical ? wall.yMax : wall.xMax;
            for (int i = 0; i <= gaps.Count; i++)
            {
                float segmentEnd = i < gaps.Count ? gaps[i].x : end;
                if (segmentEnd - cursor > .01f)
                {
                    GameObject go = new GameObject("Wall_" + side);
                    go.transform.SetParent(parent, false);
                    BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                    if (vertical)
                    {
                        go.transform.localPosition = new Vector3(wall.center.x, (cursor + segmentEnd) * .5f, 0f);
                        box.size = new Vector2(wall.width, segmentEnd - cursor);
                    }
                    else
                    {
                        go.transform.localPosition = new Vector3((cursor + segmentEnd) * .5f, wall.center.y, 0f);
                        box.size = new Vector2(segmentEnd - cursor, wall.height);
                    }
                }

                if (i < gaps.Count)
                {
                    cursor = gaps[i].y;
                }
            }
        }

        /// <summary>门触发区（可走区内侧，玩家踩得到）的中心与尺寸。</summary>
        private static Rect DoorTriggerRect(DoorEntry door, RoomSpace space)
        {
            float cx = space.X(door.x + door.w * .5f);
            float cy = space.Y(door.y + door.h * .5f);
            float reachX = space.InnerHalfW - PlayerMarginX - DoorTriggerDepth * .5f;
            float reachY = space.InnerHalfH - PlayerMarginY - DoorTriggerDepth * .5f;
            switch (door.side)
            {
                case "west": return CenterRect(-reachX, cy, DoorTriggerDepth, DoorTriggerSpan);
                case "east": return CenterRect(reachX, cy, DoorTriggerDepth, DoorTriggerSpan);
                case "north": return CenterRect(cx, reachY, DoorTriggerSpan, DoorTriggerDepth);
                default: return CenterRect(cx, -reachY, DoorTriggerSpan, DoorTriggerDepth);
            }
        }

        private static Rect CenterRect(float cx, float cy, float w, float h)
        {
            return new Rect(cx - w * .5f, cy - h * .5f, w, h);
        }

        private static void PlaceDoors(Scene scene, Layout layout, RoomSpace space)
        {
            for (int i = 0; i < layout.doors.Length; i++)
            {
                DoorEntry entry = layout.doors[i];
                GameObject door = Find(scene, entry.name);
                if (door == null)
                {
                    Debug.LogError("[Bedroom] 场景里没有门 " + entry.name
                        + "。本构建器只挪现有的门，新门请先用 HomeRoomsBuilder 的门模板建出来。");
                    continue;
                }

                Rect trigger = DoorTriggerRect(entry, space);
                door.transform.localPosition = new Vector3(trigger.center.x, trigger.center.y, 0f);
                BoxCollider2D box = door.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.size = trigger.size;
                    box.offset = Vector2.zero;
                }

                RoomDoor roomDoor = door.GetComponent<RoomDoor>();
                if (roomDoor != null)
                {
                    roomDoor.targetSceneName = entry.scene;
                    roomDoor.targetSpawnPointId = entry.spawn;
                    roomDoor.destinationDisplayName = entry.label;
                    roomDoor.ConfigureInteraction();
                }

                // 门面贴进墙洞：洞中心的世界坐标换成门根物体的局部坐标
                Transform visual = door.transform.Find("DoorVisual");
                if (visual != null)
                {
                    Vector3 holeCenter = new Vector3(
                        space.X(entry.x + entry.w * .5f), space.Y(entry.y + entry.h * .5f), 0f);
                    visual.position = holeCenter;
                    if (entry.side == "west" && ApplySideDoorFrames(visual))
                    {
                        visual.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        float z = entry.side == "west" ? 90f : entry.side == "east" ? -90f : 0f;
                        visual.localRotation = Quaternion.Euler(0f, 0f, z);
                    }
                }
            }
        }

        /// <summary>
        /// 把门面换成侧墙门的四帧。MapDoorAnimator 的约定：openFrames[0] 是关门帧，关门 = 开门倒放。
        /// 任何一帧缺失就不换（返回 false），调用方回退到旋转正面门的旧做法。
        /// </summary>
        private static bool ApplySideDoorFrames(Transform visual)
        {
            Sprite[] open = new Sprite[SideDoorFrames.Length];
            for (int i = 0; i < open.Length; i++)
            {
                open[i] = AssetDatabase.LoadAssetAtPath<Sprite>(SideDoorFrames[i]);
                if (open[i] == null)
                {
                    Debug.LogWarning("[Bedroom] 侧墙门缺帧 " + SideDoorFrames[i] + "，回退到旋转的正面门。");
                    return false;
                }
            }

            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            MapDoorAnimator animator = visual.GetComponent<MapDoorAnimator>();
            if (renderer == null || animator == null)
            {
                return false;
            }

            Sprite[] close = new Sprite[open.Length - 1];
            for (int i = 0; i < close.Length; i++)
            {
                close[i] = open[open.Length - 2 - i];
            }

            renderer.sprite = open[0];
            animator.targetRenderer = renderer;
            animator.openFrames = open;
            animator.closeFrames = close;
            return true;
        }

        private static void PlaceSpawns(Scene scene, Layout layout, RoomSpace space)
        {
            GameObject spawnRoot = Find(scene, "PlayerSpawnPoints");
            if (spawnRoot == null)
            {
                Debug.LogError("[Bedroom] 场景里没有 PlayerSpawnPoints。");
                return;
            }

            for (int i = spawnRoot.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnRoot.transform.GetChild(i).gameObject);
            }

            for (int i = 0; i < layout.spawns.Length; i++)
            {
                SpawnEntry spawn = layout.spawns[i];
                GameObject go = new GameObject("Spawn_" + spawn.id);
                go.transform.SetParent(spawnRoot.transform, false);
                go.transform.localPosition = new Vector3(space.X(spawn.x), space.Y(spawn.y), 0f);
                go.AddComponent<PlayerSpawnPoint>().spawnPointId = spawn.id;
            }
        }

        private static void ConfigureCameraAndPlayer(Scene scene, Layout layout, RoomSpace space)
        {
            // 相机固定取景：16:9 下可见宽正好等于画布宽，上下各裁掉一点外墙，不留黑边。
            float ortho = space.HalfW * 9f / 16f;
            Vector2 view = new Vector2(space.HalfW * 2f, ortho * 2f);

            GameObject cameraObject = Find(scene, "Main Camera");
            if (cameraObject != null)
            {
                Camera camera = cameraObject.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.orthographicSize = ortho;
                }

                Vector3 p = cameraObject.transform.position;
                cameraObject.transform.position = new Vector3(0f, 0f, p.z);

                MapCameraController controller = cameraObject.GetComponent<MapCameraController>();
                if (controller != null)
                {
                    // 边界只认 CameraBounds 这一个碰撞体，旧的显式边界从不生效，关掉免得误导。
                    controller.useExplicitBounds = false;
                }
            }

            GameObject bounds = Find(scene, "CameraBounds");
            if (bounds != null)
            {
                BoxCollider2D box = bounds.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.size = view;
                    box.offset = Vector2.zero;
                }
            }

            GameObject player = Find(scene, "PlayerRpg");
            if (player != null)
            {
                RpgPlayerController rpg = player.GetComponent<RpgPlayerController>();
                if (rpg != null)
                {
                    rpg.useMovementBounds = true;
                    rpg.movementMin = new Vector2(-space.InnerHalfW + PlayerMarginX, -space.InnerHalfH + PlayerMarginY);
                    rpg.movementMax = new Vector2(space.InnerHalfW - PlayerMarginX, space.InnerHalfH - PlayerMarginY);
                }

                if (layout.spawns.Length > 0)
                {
                    player.transform.position = new Vector3(
                        space.X(layout.spawns[0].x), space.Y(layout.spawns[0].y), player.transform.position.z);
                }
            }

            FullscreenMapSceneController map = Object.FindAnyObjectByType<FullscreenMapSceneController>();
            if (map != null && layout.spawns.Length > 0)
            {
                map.defaultSpawnPointId = layout.spawns[0].id;
            }
        }

        // ───────────────────────── 体检 ─────────────────────────

        /// <summary>
        /// 只读体检，问题全部进 Console（报错不静默）。重建后自动跑一次，手摆之后也可以单独跑。
        /// 针对的就是 2026-11-15 体检里发现的那几类错误。
        /// </summary>
        [MenuItem("Tools/Student Growth/Maps/Bedroom/Validate Editable Bedroom")]
        public static void Validate()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogWarning("[Bedroom] 当前打开的不是卧室场景，体检跳过。");
                return;
            }

            // 编辑器里刚挪过的物体，碰撞体的 bounds 还停在旧位置；不先同步，
            // 下面读到的门触发区就是移动前的（2026-11-15 实测：门挪了 0.6，体检误报出生点在门里）。
            Physics2D.SyncTransforms();

            int problems = 0;
            Rect walk = new Rect();
            Layout layout = LoadLayout();
            if (layout != null)
            {
                RoomSpace space = new RoomSpace(layout);
                walk = CenterRect(0f, 0f, space.InnerHalfW * 2f, space.InnerHalfH * 2f);
            }

            foreach (string rootName in new[] { "DecorativeObjects", "InteractableObjects" })
            {
                GameObject root = Find(scene, rootName);
                if (root == null)
                {
                    continue;
                }

                foreach (Transform prop in root.transform)
                {
                    foreach (Transform t in prop.GetComponentsInChildren<Transform>(true))
                    {
                        Vector3 euler = t.eulerAngles;
                        if (Mathf.Abs(Mathf.DeltaAngle(euler.x, 0f)) > .01f
                            || Mathf.Abs(Mathf.DeltaAngle(euler.y, 0f)) > .01f
                            || Mathf.Abs(t.position.z) > .001f)
                        {
                            Debug.LogError("[Bedroom] " + PathOf(t) + " 有 X/Y 轴旋转或 Z 位移（2D 对象不该有）。", t);
                            problems++;
                        }
                    }

                    Transform visual = prop.Find("Visual");
                    SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
                    if (renderer == null || renderer.sprite == null)
                    {
                        continue;
                    }

                    Bounds b = renderer.bounds;
                    if (Mathf.Abs(b.center.x - prop.position.x) > .05f || Mathf.Abs(b.min.y - prop.position.y) > .05f)
                    {
                        Debug.LogError("[Bedroom] " + prop.name + " 的贴图底边中心 ("
                            + b.center.x.ToString("F2") + ", " + b.min.y.ToString("F2") + ") 不在根物体 ("
                            + prop.position.x.ToString("F2") + ", " + prop.position.y.ToString("F2")
                            + ") 上 —— 碰撞体和排序会与画面脱节。请拖根物体，不要单独拖 Visual。", prop);
                        problems++;
                    }

                    BoxCollider2D box = prop.GetComponent<BoxCollider2D>();
                    if (box != null && !box.bounds.Intersects(b))
                    {
                        Debug.LogError("[Bedroom] " + prop.name + " 的碰撞体与贴图不相交。", prop);
                        problems++;
                    }

                    if (layout != null && box != null
                        && (b.max.x < walk.xMin || b.min.x > walk.xMax || b.min.y > walk.yMax || b.max.y < walk.yMin))
                    {
                        Debug.LogError("[Bedroom] " + prop.name + " 整件在可走区之外。", prop);
                        problems++;
                    }
                }
            }

            // 出生点不能落在门触发区里，否则落地后必须先走出去才能用门
            GameObject doorRoot = Find(scene, "RoomDoors");
            GameObject spawnRoot = Find(scene, "PlayerSpawnPoints");
            if (doorRoot != null && spawnRoot != null)
            {
                foreach (Transform spawn in spawnRoot.transform)
                {
                    Rect body = Rect.MinMaxRect(
                        spawn.position.x - PlayerHalfWidth, spawn.position.y + PlayerBottom,
                        spawn.position.x + PlayerHalfWidth, spawn.position.y + PlayerTop);
                    foreach (BoxCollider2D trigger in doorRoot.GetComponentsInChildren<BoxCollider2D>())
                    {
                        Bounds tb = trigger.bounds;
                        if (body.Overlaps(Rect.MinMaxRect(tb.min.x, tb.min.y, tb.max.x, tb.max.y)))
                        {
                            Debug.LogError("[Bedroom] 出生点 " + spawn.name + " 落在门 " + trigger.name + " 的触发区里。", spawn);
                            problems++;
                        }
                    }
                }
            }

            // 房间壳必须真的铺上了瓦片（切场景卸载资产会让 SetTile 静默落空）
            foreach (string tilemapName in new[] { "Ground_Tilemap", "Wall_Tilemap" })
            {
                GameObject tilemapObject = Find(scene, tilemapName);
                Tilemap tilemap = tilemapObject != null ? tilemapObject.GetComponent<Tilemap>() : null;
                if (tilemap == null || tilemap.GetUsedTilesCount() == 0)
                {
                    Debug.LogError("[Bedroom] " + tilemapName + " 是空的，房间壳没有铺上。");
                    problems++;
                }
            }

            if (problems == 0)
            {
                Debug.Log("[Bedroom] 体检通过：家具贴图 / 碰撞 / 旋转 / 出生点均正常。");
            }
            else
            {
                Debug.LogError("[Bedroom] 体检发现 " + problems + " 个问题，见上。");
            }
        }

        // ───────────────────────── 小工具 ─────────────────────────

        private static GameObject Find(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
                for (int k = 0; k < all.Length; k++)
                {
                    if (all[k].name == name)
                    {
                        return all[k].gameObject;
                    }
                }
            }

            return null;
        }

        private static void DestroyChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(assetPath));
        }
    }
}
