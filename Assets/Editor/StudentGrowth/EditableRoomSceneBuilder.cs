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
    /// 房间「可编辑场景」构建器（家里四间房共用）。布局的源头是 Tools/aseprite/<房间>_layout.aseprite：
    ///
    ///   Aseprite 里挪图层 → python Tools/room_layout.py <房间> export
    ///     → Assets/Art/Pixel/Generated/HomeRooms/<Room>/ 下的三张房间壳 PNG + <房间>_layout.json
    ///     → 菜单 Tools/Student Growth/Maps/<Room>/Rebuild From Aseprite Layout → 对应场景
    ///
    /// 生成后的场景仍可在 Unity 里手改：
    ///   地板 / 墙是两层 Tilemap（Ground_Tilemap / Wall_Tilemap），配套调色板 <Room>ShellPalette；
    ///   每件家具是一个独立对象，**根物体 = 贴图底边中心**（碰撞体、Y 排序都以它为准），
    ///   贴图在子物体 Visual 上。要挪家具请拖根物体，不要单独拖 Visual
    ///   —— 2026-10-24 那次「贴图与碰撞体错位」就是只拖了 Visual 造成的。
    ///
    /// ⚠️ 重建会用布局表覆盖家具位置、壳瓦片、墙碰撞、门、NPC 位置与出生点。
    ///    在 Unity 里手摆过又想保留，就不要再跑重建，或者先把改动同步回 .aseprite。
    ///
    /// 只改这些：房间壳、家具、墙碰撞、门位置、NPC 位置、出生点、相机。
    /// 不动：HUD、交互流程控制器、玩家对象本体、交互物上的活动 / 对话配置。
    ///
    /// 新增一间房：在 Rooms 里加一条 RoomConfig、加两个菜单入口、
    /// 在 Tools/room_layout.py 的 ROOMS 与 Tools/aseprite/rooms/ 里各加一份。
    /// </summary>
    public static partial class EditableRoomSceneBuilder
    {
        /// <summary>一间房的全部差异：名字与路径。其余逻辑各房间共用。</summary>
        private sealed class RoomConfig
        {
            /// <summary>小写房间名：布局文件、导出产物的文件名前缀（bedroom / living）。</summary>
            public string Key;
            /// <summary>首字母大写：产物目录名、瓦片集 / 调色板 / 瓦片名的前缀，也是日志前缀。</summary>
            public string Tag;
            public string Label;
            public string ScenePath;

            // ── 以下只有「整图底图」房间（教室）才填，家里四间房都用默认值 ──
            /// <summary>true = 房间壳是一整张手绘底图，不切瓦片、不按墙厚生成碰撞（见 EditableRoomSceneBuilder.Backdrop.cs）。</summary>
            public bool Backdrop;
            /// <summary>布局表所在目录；不填则是 HomeRooms/&lt;Tag&gt;。</summary>
            public string ArtDirOverride;
            /// <summary>家具贴图目录；不填则是家里那套 HomeReference/Props。</summary>
            public string PropDirOverride;
            public string DecorRoot = "DecorativeObjects";
            public string InteractRoot = "InteractableObjects";

            public string ArtDir
            {
                get { return ArtDirOverride ?? "Assets/Art/Pixel/Generated/HomeRooms/" + Tag; }
            }
        }

        private static readonly RoomConfig BedroomRoom = new RoomConfig
        {
            Key = "bedroom", Tag = "Bedroom", Label = "卧室",
            ScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity",
        };

        private static readonly RoomConfig LivingRoom = new RoomConfig
        {
            Key = "living", Tag = "Living", Label = "客厅",
            ScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeLivingRoomScene.unity",
        };

        private static readonly RoomConfig KitchenRoom = new RoomConfig
        {
            Key = "kitchen", Tag = "Kitchen", Label = "厨房",
            ScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeKitchenScene.unity",
        };

        private static readonly RoomConfig StudyRoom = new RoomConfig
        {
            Key = "study", Tag = "Study", Label = "书房",
            ScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity",
        };

        /// <summary>当前正在处理的房间。Rebuild / Validate 入口处设置，下面的路径属性都从它派生。</summary>
        private static RoomConfig room = BedroomRoom;

        private static string LogTag { get { return "[" + room.Tag + "] "; } }
        private static string ScenePath { get { return room.ScenePath; } }
        private static string ArtDir { get { return room.ArtDir; } }
        private static string LayoutPath { get { return ArtDir + "/" + room.Key + "_layout.json"; } }
        private static string FloorPath { get { return ArtDir + "/" + room.Key + "_floor.png"; } }
        private static string WallsPath { get { return ArtDir + "/" + room.Key + "_walls.png"; } }
        private static string ShadePath { get { return ArtDir + "/" + room.Key + "_shade.png"; } }
        private static string TileSetPath { get { return TileDir + "/" + room.Tag + "ShellTileSet.asset"; } }
        private static string PaletteName { get { return room.Tag + "ShellPalette"; } }

        private const string HomePropDir = "Assets/Art/Pixel/Generated/HomeReference/Props";
        private static string PropDir { get { return room.PropDirOverride ?? HomePropDir; } }
        private const string TileDir = "Assets/Tiles/StudentGrowth/HomeRooms";
        private const string PaletteDir = "Assets/TilePalettes/StudentGrowth/HomeRooms";

        // 侧墙门：按西墙朝向原生绘制的四帧（关门 + 开门三帧），由 Tools/door_sidewall.py 生成。
        // 西墙直接用；东墙用同一套帧水平翻转（SpriteRenderer.flipX），门面都不旋转。
        // 代价：这套帧的光源在左上，翻转后东墙那扇门的高光在右上，与全场光源相反。
        // 正面门旋转 90° 的旧做法只在缺帧时兜底。
        private static readonly string[] SideDoorFrames =
        {
            HomePropDir + "/home_ref_door_sidewall.png",
            HomePropDir + "/home_ref_door_sidewall_open_01.png",
            HomePropDir + "/home_ref_door_sidewall_open_02.png",
            HomePropDir + "/home_ref_door_sidewall_open_03.png",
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

        // 场景里 PlayerRpg 的 CapsuleCollider2D（0.425 x 1.0656，offset y -0.4047，见 AGENTS §21.2）
        // 乘上 RpgPlayerController 运行时的 1.25 倍放大。体检要按玩家实际占的范围算，
        // 用未放大的尺寸会让「出生点不在门里」的余量看起来比实际多。
        private const float PlayerHalfWidth = .2656f;
        private const float PlayerBottom = -1.172f;
        private const float PlayerTop = .160f;

        // NPC：根物体放在脚底（贴图不透明部分的底边中心），碰撞体只挡脚边这一截。
        private const float NpcFootHeight = .5f;
        // 交互距离量的是「玩家位置（身体中心，比脚底高 1.17）到 NPC 根物体」。
        // 玩家站在 NPC 正北时，脚底最近到 NPC 碰撞体顶，两点相距 0.5 + 1.17 = 1.67；
        // 取 1.9，保证四个方向贴近都能对话。
        private const float NpcInteractionRange = 1.9f;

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
            // 只有「整图底图」房间才有（见 EditableRoomSceneBuilder.Backdrop.cs）
            public bool backdrop;
            public RectEntry[] blocks;
            public RectEntry[] zones;
            public RectEntry[] walk;
            public RectEntry[] slopes;
        }

        /// <summary>画布像素坐标的一个矩形（切片）：左上角 + 宽高。</summary>
        [System.Serializable]
        private sealed class RectEntry
        {
            public string name;
            /// <summary>只有斜墙（slope）才有：west / east，墙在对角线的哪一侧。</summary>
            public string side;
            public int x;
            public int y;
            public int w;
            public int h;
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
            // 只有 kind=npc 才有：贴图不透明部分在画布上的左上角与宽高（脚底按它算，整帧四周有留白）
            public int ax;
            public int ay;
            public int aw;
            public int ah;
            /// <summary>摆在另一件家具上面的小物件（书、盆栽）：填那件家具的图层名，排序跟着它走。</summary>
            public string on;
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
            /// <summary>"room" = 房间门（RoomDoor）；"exit" = 带 MapExitPortal 的出口大门。</summary>
            public string kind;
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
            Rebuild(BedroomRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Living Room/Rebuild From Aseprite Layout")]
        public static void RebuildLiving()
        {
            Rebuild(LivingRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Kitchen/Rebuild From Aseprite Layout")]
        public static void RebuildKitchen()
        {
            Rebuild(KitchenRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Study/Rebuild From Aseprite Layout")]
        public static void RebuildStudy()
        {
            Rebuild(StudyRoom);
        }

        private static void Rebuild(RoomConfig config)
        {
            room = config;
            if (config.Backdrop)
            {
                RebuildBackdrop(config);
                return;
            }

            Layout layout = LoadLayout();
            if (layout == null)
            {
                return;
            }

            RoomSpace space = new RoomSpace(layout);
            ConfigureShellTexture(FloorPath, layout.ppu);
            ConfigureShellTexture(WallsPath, layout.ppu);
            ConfigureShellTexture(ShadePath, layout.ppu);
            for (int i = 0; !WideHome(layout) && i < SideDoorFrames.Length; i++)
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
                Debug.LogError(LogTag + "瓦片集重新加载失败：" + TileSetPath);
                return;
            }

            BuildShell(scene, layout, space, tileSet);
            BuildProps(scene, layout, space);
            PlaceNpcs(scene, layout, space);
            BuildWalls(scene, layout, space);
            PlaceDoors(scene, layout, space);
            PlaceSpawns(scene, layout, space);
            ConfigureCameraAndPlayer(scene, layout, space);
            ApplySortingOrders(scene);
            if (WideHome(layout)) BindHomeDetails(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log(LogTag + "已按 Aseprite 布局重建 " + ScenePath + (saved ? "（已保存）" : "（保存失败）"));
            Validate(config);
        }

        // ───────────────────────── 布局表 ─────────────────────────

        private static Layout LoadLayout()
        {
            if (!File.Exists(LayoutPath))
            {
                Debug.LogError(LogTag + "找不到 " + LayoutPath + "，先跑 python Tools/room_layout.py " + room.Key + " export");
                return null;
            }

            Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
            if (layout == null || layout.ppu <= 0 || layout.tile <= 0 || (layout.wall <= 0 && !layout.backdrop)
                || layout.canvasW % layout.tile != 0 || layout.canvasH % layout.tile != 0)
            {
                Debug.LogError(LogTag + "布局表不合法（画布必须是整数格，墙厚必须大于 0）：" + LayoutPath);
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
                Debug.LogError(LogTag + "房间壳贴图缺失：" + path);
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
                Debug.LogError(LogTag + "房间壳贴图尺寸与布局表不一致，重新 export 一次。");
                return null;
            }

            EnsureFolder(TileDir);
            if (WideHome(layout)) return RefreshHomeTiles(layout, floor, walls);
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
                        floorTiles[index] = CreateTile(tileSet, floor, layout, column, topRow, room.Tag + "Floor");
                    }

                    if (CellHasWall(layout, column, topRow))
                    {
                        wallTiles[index] = CreateTile(tileSet, walls, layout, column, topRow, room.Tag + "Wall");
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
            // Update the palette in place. Keeping the prefab GUID also preserves the
            // currently selected Unity Tile Palette and other project references.
            GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(palettePath);
            if (palette == null)
                palette = GridPaletteUtility.CreateNewPalette(
                    PaletteDir, PaletteName, GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual, Vector3.one, GridLayout.CellSwizzle.XYZ);
            if (palette == null)
            {
                Debug.LogWarning(LogTag + "调色板创建失败，场景仍会生成，只是 Tile Palette 里没有这套瓦片。");
                return;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(palettePath);
            Tilemap tilemap = contents.GetComponentInChildren<Tilemap>();
            if (tilemap != null)
            {
                tilemap.ClearAllTiles();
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
                Debug.LogError(LogTag + "场景里没有 Grid。");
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
                Debug.LogError(LogTag + "Grid 下缺 Ground_Tilemap 或 Wall_Tilemap。");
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
            // The enlarged rooms include native furniture contact shadows above rugs (4).
            shadeRenderer.sortingOrder = WideHome(layout) ? 5 : -90;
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
            GameObject decorRoot = Find(scene, room.DecorRoot);
            GameObject interactRoot = Find(scene, room.InteractRoot);
            if (decorRoot == null || interactRoot == null)
            {
                Debug.LogError(LogTag + "场景里缺 " + room.DecorRoot + " 或 " + room.InteractRoot + "。");
                return;
            }

            HashSet<string> wanted = new HashSet<string>();
            for (int i = 0; i < layout.props.Length; i++)
            {
                wanted.Add(layout.props[i].name);
            }

            // 出口大门挂在 InteractableObjects 下，但它的位置由门切片决定（见 PlaceExitDoor）
            for (int i = 0; i < layout.doors.Length; i++)
            {
                wanted.Add(layout.doors[i].name);
            }

            // 没有贴图的交互点（教室的黑板 / 讲桌 / 出口）由交互区切片定位（见 PlaceZones）
            for (int i = 0; layout.zones != null && i < layout.zones.Length; i++)
            {
                wanted.Add(layout.zones[i].name);
            }

            // 布局表里没有的装饰一律删掉；交互物（床、NPC）带着活动 / 对话配置，不在表里只报警不删。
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
                    Debug.LogWarning(LogTag + "交互物 " + name + " 不在布局表里，位置没有更新。");
                }
            }

            for (int i = 0; i < layout.props.Length; i++)
            {
                PropEntry entry = layout.props[i];
                if (entry.kind == "npc")
                {
                    continue;   // 见 PlaceNpcs
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PropDir + "/" + entry.sprite + ".png");
                if (sprite == null)
                {
                    Debug.LogError(LogTag + "缺少贴图 " + entry.sprite + "（图层 " + entry.name + "）");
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

            // 同名物体以前如果是立着的家具，把那套零件拆掉
            DestroyChild(root.transform, "Visual");
            DestroyChild(root.transform, "BlockingCollider");
            MapObjectYSorter sorter = root.GetComponent<MapObjectYSorter>();
            if (sorter != null)
            {
                Object.DestroyImmediate(sorter);
            }

            BoxCollider2D box = root.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                Object.DestroyImmediate(box);
            }
        }

        /// <summary>立着的家具：根物体 = 底边中心；贴图在子物体 Visual 上，只沿 y 抬半个身高。</summary>
        private static void BuildStanding(
            GameObject root, Sprite sprite, PropEntry entry, float centerX, float bottomY, float width, float height)
        {
            root.transform.localPosition = new Vector3(centerX, bottomY, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // 同名物体以前如果是贴地的（客厅的两个坐垫），贴图直接挂在根物体上；
            // 不拆掉就会和下面的 Visual 画两遍。
            SpriteRenderer rootRenderer = root.GetComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                Object.DestroyImmediate(rootRenderer);
            }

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
                Debug.LogError(LogTag + "场景里没有 CollisionBounds。");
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
                if (entry.kind == "exit")
                {
                    PlaceExitDoor(scene, entry, space);
                    continue;
                }

                GameObject door = Find(scene, entry.name);
                if (door == null)
                {
                    Debug.LogError(LogTag + "场景里没有门 " + entry.name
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
                    visual.localScale = Vector3.one;
                    bool sideWall = entry.side == "west" || entry.side == "east";
                    SpriteRenderer doorRenderer = visual.GetComponent<SpriteRenderer>();
                    if (sideWall && ApplySideDoorFrames(visual, WideHome(layout)))
                    {
                        // 侧墙门按西墙朝向画的；东墙用同一套帧水平翻转
                        visual.localRotation = Quaternion.identity;
                        doorRenderer.flipX = entry.side == "east";
                    }
                    else
                    {
                        float z = entry.side == "west" ? 90f : entry.side == "east" ? -90f : 0f;
                        visual.localRotation = Quaternion.Euler(0f, 0f, z);
                        if (doorRenderer != null)
                        {
                            doorRenderer.flipX = false;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 出口大门（带 MapExitPortal 的 ExitDoorObject）：根物体放在门前的可走区里（交互距离从它量），
        /// 门面贴进墙洞。顺手把旧模板留下的包袱清掉：
        ///   根物体 0.68 的缩放与门面 1.47 的反向缩放 → 都归 1；
        ///   被关掉的旧门贴图 Visual → 删除，靠近变色改为作用在新门面上；
        ///   靠近标记的渲染器被 HomeRoomsBuilder 一并关掉了 → 重新打开，挪到门楣上方。
        /// </summary>
        private static void PlaceExitDoor(Scene scene, DoorEntry entry, RoomSpace space)
        {
            GameObject door = Find(scene, entry.name);
            if (door == null)
            {
                Debug.LogError(LogTag + "场景里没有出口大门 " + entry.name + "。");
                return;
            }

            Transform visual = door.transform.Find("DoorVisual");
            SpriteRenderer doorRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            if (doorRenderer == null)
            {
                Debug.LogError(LogTag + entry.name + " 下没有 DoorVisual，门面没法摆。");
                return;
            }

            Rect trigger = DoorTriggerRect(entry, space);
            Vector3 holeCenter = new Vector3(
                space.X(entry.x + entry.w * .5f), space.Y(entry.y + entry.h * .5f), 0f);

            door.transform.localRotation = Quaternion.identity;
            door.transform.localScale = Vector3.one;
            door.transform.localPosition = new Vector3(trigger.center.x, trigger.center.y, 0f);

            visual.localScale = Vector3.one;
            visual.position = holeCenter;
            float z = entry.side == "west" ? 90f : entry.side == "east" ? -90f : 0f;
            visual.localRotation = Quaternion.Euler(0f, 0f, z);
            doorRenderer.flipX = false;

            DestroyChild(door.transform, "Visual");

            // 门面自己带 MapObjectYSorter；根物体上那个原先管的是已删除的旧贴图
            MapObjectYSorter rootSorter = door.GetComponent<MapObjectYSorter>();
            if (rootSorter != null)
            {
                Object.DestroyImmediate(rootSorter);
            }

            MapInteractionStateVisual state = door.GetComponent<MapInteractionStateVisual>();
            if (state != null)
            {
                state.tintRenderers = new[] { doorRenderer };
            }

            Transform interaction = door.transform.Find("InteractionTrigger");
            if (interaction != null)
            {
                interaction.localPosition = Vector3.zero;
                interaction.localScale = Vector3.one;
                BoxCollider2D box = interaction.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.size = trigger.size;
                    box.offset = Vector2.zero;
                }
            }

            // 靠近标记：门洞中心朝房间内推到墙内沿再多 0.35，正好在门楣外侧
            Vector3 inward = (new Vector3(trigger.center.x, trigger.center.y, 0f) - holeCenter).normalized;
            Transform marker = door.transform.Find("NearbyMarker");
            if (marker != null)
            {
                marker.position = holeCenter + inward * (space.Wall * .5f + .35f);
                SpriteRenderer markerRenderer = marker.GetComponent<SpriteRenderer>();
                if (markerRenderer != null)
                {
                    markerRenderer.enabled = true;
                }
            }

            Transform debugRange = door.transform.Find("DebugRange");
            if (debugRange != null)
            {
                debugRange.localPosition = Vector3.zero;
                SpriteRenderer debugRenderer = debugRange.GetComponent<SpriteRenderer>();
                if (debugRenderer != null)
                {
                    debugRenderer.enabled = true;
                }
            }
        }

        // ───────────────────────── 场景：NPC ─────────────────────────

        /// <summary>
        /// NPC（布局表里 kind=npc 的条目）：只定位置，不换贴图、不动对话 / 活动配置。
        /// 根物体放在脚底 —— Y 排序和碰撞都以脚底为准。旧场景里妈妈的根物体在腰上，
        /// 排序点比脚底高 1.09，从侧面贴近她时前后关系是反的（2026-11-15 客厅体检 P1-2）。
        /// </summary>
        private static void PlaceNpcs(Scene scene, Layout layout, RoomSpace space)
        {
            for (int i = 0; i < layout.props.Length; i++)
            {
                PropEntry entry = layout.props[i];
                if (entry.kind != "npc")
                {
                    continue;
                }

                GameObject npc = Find(scene, entry.name);
                if (npc == null)
                {
                    Debug.LogError(LogTag + "场景里没有 NPC " + entry.name
                        + "。本构建器只挪现有的 NPC（对话与活动配置挂在它身上），不会新建。");
                    continue;
                }

                Transform visual = npc.transform.Find("Visual");
                SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
                if (renderer == null || renderer.sprite == null)
                {
                    Debug.LogError(LogTag + "NPC " + entry.name + " 下没有带贴图的 Visual。");
                    continue;
                }

                // Keep the authored 1.25x Visual, shoe pivot and interaction children.
                // The root alone follows the same foot point as the Aseprite contact shadow.
                if (entry.name == "FamilyNpcObject" && renderer.sprite.name == "MotherIdle64")
                {
                    npc.transform.localPosition = new Vector3(space.X(entry.ax + entry.aw * .5f), space.Y(entry.ay + entry.ah), 0f);
                    renderer.color = new Color(1f, .955f, .91f, 1f);
                    continue;
                }

                float bodyHeight = entry.ah / space.Ppu;
                float feetX = space.X(entry.ax + entry.aw * .5f);
                float feetY = space.Y(entry.ay + entry.ah);

                npc.SetActive(entry.visible);
                npc.transform.localRotation = Quaternion.identity;
                npc.transform.localScale = Vector3.one;
                npc.transform.localPosition = new Vector3(feetX, feetY, 0f);

                // 整帧（含四周留白）按布局表里的位置放回去，脚底自然落在根物体上
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
                Vector3 frameCenter = new Vector3(
                    space.X(entry.x + entry.w * .5f), space.Y(entry.y + entry.h * .5f), 0f);
                visual.position = frameCenter - renderer.sprite.bounds.center;

                Vector2 frameSize = renderer.sprite.bounds.size;
                if (Mathf.Abs(frameSize.x - entry.w / space.Ppu) > .01f
                    || Mathf.Abs(frameSize.y - entry.h / space.Ppu) > .01f)
                {
                    Debug.LogWarning(LogTag + "NPC " + entry.name + " 的贴图在场景里是 "
                        + frameSize.x.ToString("F2") + " x " + frameSize.y.ToString("F2")
                        + "，布局文件里画的是 " + (entry.w / space.Ppu).ToString("F2") + " x "
                        + (entry.h / space.Ppu).ToString("F2") + "：图层的 scale= 填错了，脚底位置会对不上。");
                }

                MapObjectYSorter sorter = npc.GetComponent<MapObjectYSorter>();
                if (sorter != null)
                {
                    sorter.sortYOffset = 0f;
                    sorter.useRendererCenterAsSortY = false;
                }

                Transform blocking = npc.transform.Find("BlockingCollider");
                if (blocking != null)
                {
                    blocking.localPosition = new Vector3(0f, NpcFootHeight * .5f, 0f);
                    BoxCollider2D box = blocking.GetComponent<BoxCollider2D>();
                    if (box != null)
                    {
                        box.size = new Vector2(box.size.x, NpcFootHeight);
                        box.offset = Vector2.zero;
                    }
                }

                Transform trigger = npc.transform.Find("InteractionTrigger");
                if (trigger != null)
                {
                    trigger.localPosition = new Vector3(0f, bodyHeight * .5f, 0f);
                }

                Transform marker = npc.transform.Find("NearbyMarker");
                if (marker != null)
                {
                    marker.localPosition = new Vector3(0f, bodyHeight + .3f, 0f);
                }

                Transform debugRange = npc.transform.Find("DebugRange");
                if (debugRange != null)
                {
                    debugRange.localPosition = Vector3.zero;
                }

                MapInteractionTarget target = npc.GetComponent<MapInteractionTarget>();
                if (target != null && target.interactionRange < NpcInteractionRange)
                {
                    target.interactionRange = NpcInteractionRange;
                }
            }
        }

        /// <summary>
        /// 把门面换成侧墙门的四帧。MapDoorAnimator 的约定：openFrames[0] 是关门帧，关门 = 开门倒放。
        /// 任何一帧缺失就不换（返回 false），调用方回退到旋转正面门的旧做法。
        /// </summary>
        private static bool ApplySideDoorFrames(Transform visual, bool wideHome)
        {
            Sprite[] open = new Sprite[SideDoorFrames.Length];
            for (int i = 0; i < open.Length; i++)
            {
                string path = wideHome
                    ? HomePropDir + "/home_ref_living_door_side" + (i == 0 ? "" : "_open_0" + i) + ".png"
                    : SideDoorFrames[i];
                open[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (open[i] == null)
                {
                    Debug.LogWarning(LogTag + "侧墙门缺帧 " + path + "，回退到旋转的正面门。");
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
                Debug.LogError(LogTag + "场景里没有 PlayerSpawnPoints。");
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
            // Match the school camera exactly. A narrow wooden frame fills the extra
            // 0.22 units at the left and right of a 16:9 view without stretching any art.
            float ortho = WideHome(layout) ? space.HalfH : space.HalfW * 9f / 16f;
            Vector2 view = new Vector2(space.HalfW * 2f, ortho * 2f);

            GameObject cameraObject = Find(scene, "Main Camera");
            if (cameraObject != null)
            {
                Camera camera = cameraObject.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.orthographicSize = ortho;
                    if (WideHome(layout)) camera.backgroundColor = new Color32(66, 37, 25, 255);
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

        /// <summary>
        /// 把家具、NPC、门的排序值当场算好写进场景。MapObjectYSorter 只在 LateUpdate 里算，
        /// 而重建是「改完立刻保存」，等不到那一帧：新建的 Visual 会带着默认的 0 存盘，
        /// 编辑器里看就是被地毯（固定 4）盖住（2026-11-15 实测：客厅两个坐垫只露出地毯外的半边）。
        /// 运行时 MapObjectYSorter 会接着按同一个公式更新，两边结果一致。
        /// </summary>
        private static void ApplySortingOrders(Scene scene)
        {
            foreach (string rootName in new[] { room.DecorRoot, room.InteractRoot, "RoomDoors" })
            {
                GameObject root = Find(scene, rootName);
                if (root == null)
                {
                    continue;
                }

                foreach (MapObjectYSorter sorter in root.GetComponentsInChildren<MapObjectYSorter>(true))
                {
                    if (sorter.renderers == null || sorter.useRendererCenterAsSortY)
                    {
                        continue;
                    }

                    int order = MapObjectYSorter.CalculateSortingOrder(
                        sorter.transform.position.y + sorter.sortYOffset, sorter.baseOrder, sorter.orderScale);
                    for (int i = 0; i < sorter.renderers.Length; i++)
                    {
                        if (sorter.renderers[i] != null)
                        {
                            sorter.renderers[i].sortingOrder = order;
                        }
                    }
                }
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
            Validate(BedroomRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Living Room/Validate Editable Living Room")]
        public static void ValidateLiving()
        {
            Validate(LivingRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Kitchen/Validate Editable Kitchen")]
        public static void ValidateKitchen()
        {
            Validate(KitchenRoom);
        }

        [MenuItem("Tools/Student Growth/Maps/Study/Validate Editable Study")]
        public static void ValidateStudy()
        {
            Validate(StudyRoom);
        }

        private static void Validate(RoomConfig config)
        {
            room = config;
            if (config.Backdrop)
            {
                ValidateBackdrop(config);
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogWarning(LogTag + "当前打开的不是" + room.Label + "场景，体检跳过。");
                return;
            }

            // 编辑器里刚挪过的物体，碰撞体的 bounds 还停在旧位置；不先同步，
            // 下面读到的门触发区就是移动前的（2026-11-15 实测：门挪了 0.6，体检误报出生点在门里）。
            Physics2D.SyncTransforms();

            int problems = 0;
            Rect walk = new Rect();
            HashSet<string> npcNames = new HashSet<string>();
            Layout layout = LoadLayout();
            if (layout != null)
            {
                RoomSpace space = new RoomSpace(layout);
                walk = CenterRect(0f, 0f, space.InnerHalfW * 2f, space.InnerHalfH * 2f);
                for (int i = 0; i < layout.props.Length; i++)
                {
                    if (layout.props[i].kind == "npc")
                    {
                        npcNames.Add(layout.props[i].name);
                    }
                }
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
                            Debug.LogError(LogTag + "" + PathOf(t) + " 有 X/Y 轴旋转或 Z 位移（2D 对象不该有）。", t);
                            problems++;
                        }
                    }

                    Transform visual = prop.Find("Visual");
                    SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
                    if (renderer == null || renderer.sprite == null)
                    {
                        continue;
                    }

                    if (npcNames.Contains(prop.name))
                    {
                        // NPC 的整帧四周有留白，底边不等于脚底；只要求根物体落在贴图范围的下半截里
                        Bounds nb = renderer.bounds;
                        if (prop.position.x < nb.min.x || prop.position.x > nb.max.x
                            || prop.position.y < nb.min.y || prop.position.y > nb.center.y)
                        {
                            Debug.LogError(LogTag + "NPC " + prop.name
                                + " 的根物体不在贴图下半截里 —— 排序和碰撞会与画面脱节。请拖根物体，不要单独拖 Visual。", prop);
                            problems++;
                        }

                        continue;
                    }

                    Bounds b = renderer.bounds;
                    if (Mathf.Abs(b.center.x - prop.position.x) > .05f || Mathf.Abs(b.min.y - prop.position.y) > .05f)
                    {
                        Debug.LogError(LogTag + "" + prop.name + " 的贴图底边中心 ("
                            + b.center.x.ToString("F2") + ", " + b.min.y.ToString("F2") + ") 不在根物体 ("
                            + prop.position.x.ToString("F2") + ", " + prop.position.y.ToString("F2")
                            + ") 上 —— 碰撞体和排序会与画面脱节。请拖根物体，不要单独拖 Visual。", prop);
                        problems++;
                    }

                    BoxCollider2D box = prop.GetComponent<BoxCollider2D>();
                    if (box != null && !box.bounds.Intersects(b))
                    {
                        Debug.LogError(LogTag + "" + prop.name + " 的碰撞体与贴图不相交。", prop);
                        problems++;
                    }

                    if (layout != null && box != null
                        && (b.max.x < walk.xMin || b.min.x > walk.xMax || b.min.y > walk.yMax || b.max.y < walk.yMin))
                    {
                        Debug.LogError(LogTag + "" + prop.name + " 整件在可走区之外。", prop);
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
                            Debug.LogError(LogTag + "出生点 " + spawn.name + " 落在门 " + trigger.name + " 的触发区里。", spawn);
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
                    Debug.LogError(LogTag + "" + tilemapName + " 是空的，房间壳没有铺上。");
                    problems++;
                }
            }

            if (problems == 0)
            {
                Debug.Log(LogTag + "体检通过：家具贴图 / 碰撞 / 旋转 / NPC / 出生点均正常。");
            }
            else
            {
                Debug.LogError(LogTag + "体检发现 " + problems + " 个问题，见上。");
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
