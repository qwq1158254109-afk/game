using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using StudentGrowth;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace StudentGrowthEditor
{
    public static partial class EditableRoomSceneBuilder
    {
        private static bool WideHome(Layout layout) =>
            !room.Backdrop && (room == BedroomRoom || room == LivingRoom || room == KitchenRoom || room == StudyRoom)
            && layout.canvasW == 1792 && layout.canvasH == 1024 && layout.ppu == 64;

        private static void CheckHome(bool ok, string message)
        {
            if (!ok) throw new System.InvalidOperationException("[HomeInteriors] " + room.Key + ": " + message);
        }

        // Batch entry point, deliberately no scene argument. The active scene is never
        // a build target. Check all four sources before mutating the first tile set.
        public static void RebuildHomeInteriors()
        {
            CheckHome(Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode,
                "Requires Unity batch mode, outside Play.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                CheckHome(!SceneManager.GetSceneAt(i).isDirty, "Save the open scene first.");

            var targets = new[] { LivingRoom, BedroomRoom, KitchenRoom, StudyRoom };
            RoomConfig previous = room;
            try
            {
                foreach (RoomConfig config in targets)
                {
                    room = config;
                    string file = config == BedroomRoom ? "HomeBedroomScene" : config == LivingRoom ?
                        "HomeLivingRoomScene" : config == KitchenRoom ? "HomeKitchenScene" : "HomeStudyRoomScene";
                    CheckHome(ScenePath == "Assets/Scenes/StudentGrowth/Maps/" + file + ".unity" &&
                        AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), "Refusing unrecognised scene: " + ScenePath);
                    Layout layout = LoadLayout();
                    CheckHome(layout != null && WideHome(layout) && !layout.backdrop && layout.tile == 64 && layout.wall == 160,
                        "Expected 28 x 16 home layout; re-export " + LayoutPath);
                    int exits = room == LivingRoom ? 4 : 1;
                    CheckHome(layout.spawns.Length == exits && layout.doors.Length == exits,
                        "Missing door or spawn in " + LayoutPath);
                    foreach (string path in new[] { FloorPath, WallsPath, ShadePath })
                    {
                        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                        CheckHome(texture && texture.width == layout.canvasW && texture.height == layout.canvasH,
                            "Missing or mismatched shell: " + path);
                    }
                    foreach (PropEntry prop in layout.props)
                    {
                        CheckHome(prop.x >= 0 && prop.y >= 0 && prop.x + prop.w <= layout.canvasW &&
                            prop.y + prop.h <= layout.canvasH, prop.name + " outside background");
                        if (prop.kind == "npc") continue;
                        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PropDir + "/" + prop.sprite + ".png");
                        CheckHome(sprite && Mathf.Approximately(sprite.pixelsPerUnit, 64f) &&
                            sprite.rect.width == prop.w && sprite.rect.height == prop.h,
                            "Invalid native prop: " + prop.name + " / " + prop.sprite);
                    }
                }

                foreach (RoomConfig config in targets)
                {
                    Rebuild(config);
                    Scene scene = SceneManager.GetActiveScene();
                    CheckHome(scene.path == ScenePath && !scene.isDirty, "Failed to write " + ScenePath);
                    var cam = Find(scene, "Main Camera").GetComponent<Camera>();
                    CheckHome(cam && Mathf.Approximately(cam.orthographicSize, 8f), "Unexpected camera");
                    var shade = Find(scene, "FloorShade").GetComponent<SpriteRenderer>();
                    CheckHome(shade && shade.sprite && shade.sortingOrder == 5 &&
                        shade.GetComponent<HomeRoomDressing>(), "Missing furnished floor");
                    var ground = Find(scene, "Ground_Tilemap").GetComponent<Tilemap>();
                    var wall = Find(scene, "Wall_Tilemap").GetComponent<Tilemap>();
                    CheckHome(ground.GetUsedTilesCount() > 0 && wall.GetUsedTilesCount() > 0, "Empty tilemap");
                    var markers = Find(scene, "PlayerSpawnPoints").GetComponentsInChildren<PlayerSpawnPoint>();
                    CheckHome(markers.Length == (room == LivingRoom ? 4 : 1), "Missing markers");
                    if (room == LivingRoom)
                    {
                        var mother = Find(scene, "FamilyNpcObject").transform.Find("Visual");
                        var sprite = mother.GetComponent<SpriteRenderer>().sprite;
                        CheckHome(sprite && sprite.name == "MotherIdle64" && sprite.pixelsPerUnit == 32f &&
                            mother.localScale == Vector3.one * 1.25f, "Mother changed unexpectedly");
                    }
                    Debug.Log("[HomeInteriors] " + config.Key + " 28x16, ortho=8, PPU64, markers=" + markers.Length);
                }
                Debug.Log("[HomeInteriors] PASS 4 rooms");
            }
            finally { room = previous; }
        }

        // Same wood and glazing projected onto each side wall. Only
        // the art changes: never copy the south portal or rotate a side trigger.
        public static void RefreshLivingDoorArt()
        {
            const string path = "Assets/Scenes/StudentGrowth/Maps/HomeLivingRoomScene.unity";
            RoomConfig previous = room;
            try
            {
                room = LivingRoom;
                CheckHome(Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode,
                    "Requires Unity batch mode, outside Play.");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    CheckHome(!SceneManager.GetSceneAt(i).isDirty, "Save the open scene first.");
                CheckHome(ScenePath == path && AssetDatabase.LoadAssetAtPath<SceneAsset>(path),
                    "Expected the original living room.");
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (ApplyLivingDoorArt(scene))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    CheckHome(EditorSceneManager.SaveScene(scene), "Failed to save living room.");
                }
                Debug.Log("[LivingDoors] PASS side thresholds face inward, 4 open / 3 close frames; routes preserved.");
            }
            finally { room = previous; }
        }

        private static bool ApplyLivingDoorArt(Scene scene)
        {
            CheckHome(room == LivingRoom && scene.path == LivingRoom.ScenePath, "Refusing a non-living room.");
            MapDoorAnimator ReadDoor(string name, string destination)
            {
                var root = Find(scene, name);
                CheckHome(root && root.scene == scene, "Missing door " + name);
                var visual = root.transform.Find("DoorVisual");
                CheckHome(visual && visual.localRotation == Quaternion.identity, "Expected upright door " + name);
                var portal = root.GetComponent<MapExitPortal>();
                var route = root.GetComponent<RoomDoor>();
                var action = root.GetComponent<MapInteractionTarget>();
                if (destination == null)
                    CheckHome(portal && portal.destinationId == "stage_hub" && !route && action && action.isExitPortal,
                        "Expected the existing south exit.");
                else
                    CheckHome(!portal && route && route.targetSceneName == destination &&
                        route.targetSpawnPointId == "spawn_from_living" && action && !action.isExitPortal &&
                        action.interactionId == "room_door_" + name, "Unexpected room route: " + name);
                var animator = (portal ? root : visual.gameObject).GetComponent<MapDoorAnimator>();
                CheckHome(animator && animator.targetRenderer && animator.targetRenderer.transform == visual &&
                    !animator.targetRenderer.flipY && animator.framesPerSecond == 12f, "Unexpected animation: " + name);
                return animator;
            }

            var north = ReadDoor("DoorToKitchen", "HomeKitchenScene");
            var south = ReadDoor("ExitDoorObject", null);
            var west = ReadDoor("DoorToStudy", "HomeStudyRoomScene");
            var east = ReadDoor("DoorToBedroom", "HomeBedroomScene");
            CheckHome(north.openFrames.Length == 4 && north.closeFrames.Length == 3, "Missing wood door frames.");
            for (int i = 0; i < 4; i++)
            {
                var frame = north.openFrames[i];
                string suffix = i == 0 ? "" : "_open_0" + i;
                CheckHome(frame && AssetDatabase.GetAssetPath(frame) == HomePropDir + "/home_ref_door_inwall" + suffix + ".png"
                    && frame.pixelsPerUnit == 64f && frame.rect.size == new Vector2(160, 160), "Unexpected door frame " + i);
                if (i < 3) CheckHome(north.closeFrames[2 - i] == frame, "Unexpected close frame " + i);
            }
            bool Matches(MapDoorAnimator door, Sprite[] open, Sprite[] close, bool mirrored) =>
                door.targetRenderer.sprite == open[0] && door.targetRenderer.flipX == mirrored &&
                door.openFrames.SequenceEqual(open) && door.closeFrames.SequenceEqual(close);
            CheckHome(Matches(north, north.openFrames, north.closeFrames, false) &&
                Matches(south, north.openFrames, north.closeFrames, false), "North / south door art changed.");
            var sideOpen = new Sprite[4];
            for (int i = 0; i < sideOpen.Length; i++)
            {
                string suffix = i == 0 ? "" : "_open_0" + i;
                var frame = AssetDatabase.LoadAssetAtPath<Sprite>(HomePropDir + "/home_ref_living_door_side" + suffix + ".png");
                CheckHome(frame && frame.pixelsPerUnit == 64f && frame.rect.size == new Vector2(160, 160),
                    "Missing side wall door frame " + i);
                sideOpen[i] = frame;
            }
            var sideClose = new[] { sideOpen[2], sideOpen[1], sideOpen[0] };
            bool changed = false;
            foreach (var side in new[] { west, east })
            {
                bool mirrored = side == east;
                if (Matches(side, sideOpen, sideClose, mirrored)) continue;
                side.targetRenderer.sprite = sideOpen[0];
                side.targetRenderer.flipX = mirrored;
                side.openFrames = (Sprite[])sideOpen.Clone();
                side.closeFrames = (Sprite[])sideClose.Clone();
                EditorUtility.SetDirty(side.targetRenderer);
                EditorUtility.SetDirty(side);
                changed = true;
            }
            CheckHome(Matches(west, sideOpen, sideClose, false) && Matches(east, sideOpen, sideClose, true),
                "Side wall frames did not apply.");
            return changed;
        }

        private static void BindHomeDetails(Scene scene)
        {
            var dressing = Find(scene, "FloorShade").GetComponent<HomeRoomDressing>();
            CheckHome(dressing, "Missing existing time-of-day decorations");
            if (room == LivingRoom) ApplyLivingDoorArt(scene);
            if (room != KitchenRoom) return;
            var supper = AssetDatabase.LoadAssetAtPath<Sprite>(PropDir + "/home_oak_supper.png");
            CheckHome(supper && supper.pixelsPerUnit == 64f && supper.rect.width == 184 && supper.rect.height == 100,
                "Missing matching supper table");
            var so = new SerializedObject(dressing);
            so.FindProperty("furnishing").objectReferenceValue =
                Find(scene, "DiningTable").transform.Find("Visual").GetComponent<SpriteRenderer>();
            so.FindProperty("dinner").objectReferenceValue = supper;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Old tiles stay as dormant subassets so past references survive. Re-running
        // this command reuses the wide set by stable name; it never deletes an asset.
        private static RoomShellTileSet RefreshHomeTiles(Layout layout, Texture2D floor, Texture2D walls)
        {
            RoomShellTileSet set = AssetDatabase.LoadAssetAtPath<RoomShellTileSet>(TileSetPath);
            if (!set)
            {
                set = ScriptableObject.CreateInstance<RoomShellTileSet>();
                AssetDatabase.CreateAsset(set, TileSetPath);
            }
            var cache = new Dictionary<string, Tile>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(TileSetPath))
                if (asset is Tile tile) cache[tile.name] = tile;
            Tile Get(Texture2D texture, int column, int row, string layer)
            {
                string prefix = room.Tag + "Wide" + layer;
                string key = prefix + "Tile_" + column.ToString("00") + "_" + row.ToString("00");
                if (!cache.TryGetValue(key, out Tile existing)) return CreateTile(set, texture, layout, column, row, prefix);
                CheckHome(existing.sprite && existing.sprite.texture == texture &&
                    existing.sprite.rect == new Rect(column * 64, layout.canvasH - (row + 1) * 64, 64, 64),
                    "Damaged generated tile " + key);
                return existing;
            }
            int columns = layout.canvasW / layout.tile, rows = layout.canvasH / layout.tile;
            var floors = new TileBase[columns * rows];
            var sides = new TileBase[columns * rows];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * columns + x;
                    if (CellHasFloor(layout, x, y)) floors[i] = Get(floor, x, y, "Floor");
                    if (CellHasWall(layout, x, y)) sides[i] = Get(walls, x, y, "Wall");
                }
            set.Configure(columns, rows, floors, sides);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            AssetDatabase.ImportAsset(TileSetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<RoomShellTileSet>(TileSetPath);
        }
    }
}
