using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StudentGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowthEditor
{
    /// <summary>
    /// One-shot creation of school rooms. Never rebuilds the classroom, courtyard,
    /// club or a room that has subsequently been edited by an artist.
    /// </summary>
    public static class CampusSchoolRoomBuilder
    {
        private const string Maps = "Assets/Scenes/StudentGrowth/Maps/";
        private const string Art = "Assets/Art/New2_0/CampusAnnex/";
        private const string Corridor = Maps + CampusSchoolWalk.Corridor + ".unity";
        private const string Upper = Maps + CampusSchoolWalk.Upper + ".unity";
        private const string Field = Maps + CampusSchoolWalk.Field + ".unity";

        public static void Build()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the school room builder in a clean, non-playing batch.");
            var entries = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string path in new[] { Corridor, Field })
                if (File.Exists(path) || File.Exists(path + ".meta") || entries.Any(s => s.path == path))
                    throw new InvalidOperationException("Refusing to overwrite an existing room: " + path);

            Sprite hall = Background("SchoolCorridor", "9d27351722294348bc1a31fb02a60aa9");
            Sprite field = Background("SchoolField", "7d9c712d0ac44a759a15e97b9fc71604");
            Create(Corridor, hall, true);
            Create(Field, field, false);
            entries.Add(new EditorBuildSettingsScene(Corridor, true));
            entries.Add(new EditorBuildSettingsScene(Field, true));
            EditorBuildSettings.scenes = entries.ToArray();
            Debug.Log("[CampusSchoolRoomBuilder] Added SchoolCorridorRoom and SchoolFieldRoom, existing maps untouched.");
        }

        // Add the gallery without touching any existing scene, spawn, or build index.
        public static void BuildUpper()
        {
            var entries = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                File.Exists(Upper) || File.Exists(Upper + ".meta") || entries.Any(s => s.path == Upper) ||
                !entries.Any(s => s.path == Corridor && s.enabled))
                throw new InvalidOperationException("Requires a clean batch with 1F present and no existing 2F.");
            Create(Upper, Background("SchoolUpperCorridor", "906cee48187a49699a1ca75b9f72a7f8"), true);
            entries.Add(new EditorBuildSettingsScene(Upper, true));
            EditorBuildSettings.scenes = entries.ToArray();
            Debug.Log("[CampusSchoolRoomBuilder] Added " + Upper);
        }

        private static Sprite Background(string name, string guid)
        {
            string path = Art + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || AssetDatabase.AssetPathToGUID(path) != guid ||
                sprite.rect.size != new Vector2(1536, 1024) || sprite.pivot != new Vector2(768, 512) ||
                !Mathf.Approximately(sprite.pixelsPerUnit, 64) || sprite.texture.filterMode != FilterMode.Point)
                throw new InvalidOperationException("Expected a centered 1536x1024 Point sprite at 64 PPU: " + path);
            return sprite;
        }

        private static void Create(string path, Sprite sprite, bool corridor)
        {
            // The courtyard has the project camera, HUD and player but no baked furniture.
            // Copy it by GUID first; the original is never opened for editing or saved.
            if (!AssetDatabase.CopyAsset(CampusYardLink.Yard, path))
                throw new InvalidOperationException("Cannot create " + path);
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var map = scene.GetRootGameObjects().SelectMany(r =>
                r.GetComponentsInChildren<FullscreenMapSceneController>(true)).Single();
            var yard = map.GetComponent<AfterRain.SchoolYardRoom>();
            if (!yard) throw new InvalidOperationException("Unexpected school room template.");
            UnityEngine.Object.DestroyImmediate(yard);
            map.name = scene.name + "Root";
            map.mapId = "location_school";
            bool upper = path == Upper;
            map.displayName = upper ? "教学楼 · 二楼" : corridor ? "教学楼 · 一楼" : "操场";
            map.defaultSpawnPointId = upper ? CampusSchoolWalk.UpperLanding : corridor ? "corridor_from_school" : "field_from_corridor";
            map.cameraBounds.transform.parent.name = "SchoolRpgRoot";
            map.cameraBounds.transform.position = Vector3.zero;
            ((BoxCollider2D)map.cameraBounds).size = new Vector2(24, 16);
            // Match the classroom lens: preserve character size across school rooms.
            map.cameraController.targetCamera.orthographicSize = 8f;
            var backdrop = new GameObject("SchoolArtRoot").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(map.transform, false);
            backdrop.sprite = sprite;
            backdrop.sortingOrder = -100;

            var start = map.GetComponentsInChildren<PlayerSpawnPoint>(true).Single();
            SetSpawn(start, map.defaultSpawnPointId, upper ? new Vector2(0, -2.5f) : corridor ? new Vector2(-7, 1) : new Vector2(0, 2));
            if (corridor)
            {
                if (!upper)
                {
                    AddSpawn(start.transform.parent, "corridor_from_club", new Vector2(6, 1));
                    AddSpawn(start.transform.parent, "corridor_from_field", new Vector2(8.1f, 1));
                    AddSchoolExit(map.transform);
                }
                // Stop the sole just above the south rail. Leave the two-unit central
                // stair opening clear; the player approaches it from either direction.
                foreach (float x in new[] { -6.5f, 6.5f })
                {
                    var rail = backdrop.gameObject.AddComponent<BoxCollider2D>();
                    rail.isTrigger = false;
                    rail.offset = new Vector2(x, -5.5625f);
                    rail.size = new Vector2(11f, 2f);
                }
            }

            var player = map.playerController;
            player.useMovementBounds = true;
            // RpgPlayerController subtracts its 1.25x sprite margin on Awake.
            // The south track ends at the hedge, not at the bottom of the texture.
            player.movementMin = new Vector2(-10.25f, corridor ? -5.25f : -4.625f);
            // In 1F the extra unit is only accessible between the stairwell wall returns.
            player.movementMax = new Vector2(10.25f, upper ? 3.45f : corridor ? 4.45f : 4.5f);
            player.transform.position = start.transform.position + Vector3.back * .1f;
            EditorSceneManager.MarkSceneDirty(scene);
            if (scene.path != path || !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Cannot save " + path);
        }

        private static void SetSpawn(PlayerSpawnPoint point, string id, Vector2 position)
        {
            point.name = "Spawn_" + id;
            point.spawnPointId = id;
            point.transform.position = position;
        }

        private static void AddSpawn(Transform parent, string id, Vector2 position)
        {
            var point = new GameObject("Spawn_" + id).AddComponent<PlayerSpawnPoint>();
            point.transform.SetParent(parent, false);
            SetSpawn(point, id, position);
        }

        private static void AddSchoolExit(Transform parent)
        {
            var obj = new GameObject("SchoolExitDoor");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(0, -5, 0);
            var portal = obj.AddComponent<MapExitPortal>();
            portal.destinationId = "StageHubMapScene";
            portal.promptText = "按 E：出校门，返回阶段地图";
            var point = obj.GetComponent<MapInteractionPoint>();
            point.locationId = "location_school";
            point.actionId = "school_exit";
            point.displayName = "校门";
            point.description = portal.promptText;
            point.interactionType = MapInteractionType.ReturnToMainUi;
            point.requiresUnlockedLocation = false;
            var exit = obj.GetComponent<MapInteractionTarget>();
            exit.interactionId = point.actionId;
            exit.displayName = point.displayName;
            exit.interactionPoint = point;
            exit.promptText = portal.promptText;
            exit.isExitPortal = true;
            exit.requireFacing = exit.consumeTimeOnInteraction = false;
            exit.unlimitedUses = true;
            exit.interactionRange = 1.35f;
            exit.priority = 100;
        }
    }
}
