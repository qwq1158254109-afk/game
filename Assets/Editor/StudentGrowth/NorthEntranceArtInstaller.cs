using System;
using System.Collections.Generic;
using System.Linq;
using StudentGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowthEditor
{
    /// <summary>
    /// A deliberate, replaceable north-screen module on top of the P3 layout. This
    /// opens just the already-existing playground, never calls its full-scene builder,
    /// never writes pixels, repositions actors, or alters active collision or portals.
    /// </summary>
    public static class NorthEntranceArtInstaller
    {
        public const string ScenePath = "Assets/Scenes/StudentGrowth/Maps/SchoolFieldRoom.unity";
        public const string AssetPath = "Assets/Art/New2_0/CampusAnnex/NorthEntrancePilot/";
        public const string PilotName = "NorthGate Visual Pilot";
        public const string ShadowName = "L4 - shade and soft ground detail";
        const string ManifestName = "NorthEntranceArtAssembly.json";

        [Serializable] class Manifest
        {
            public string approvedConcept;
            public string artRevision;
            public Piece[] pieces;
        }
        [Serializable] class Piece
        {
            public string name, file, layer;
            public float x, y, pivotX = .5f, pivotY = 0f, xScale = 1f;
            public int fixedOrder;
            public bool useFootOrder;
            public float sortFootY;
            public int sortOffset;
        }

        struct Slot
        {
            public Piece spec;
            public Sprite sprite;
        }

        public static void Apply()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("North pilot requires its own closed-editor batch.");
            var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetPath + ManifestName);
            if (!manifest) throw new InvalidOperationException("No complete, approved North pilot module is staged. Scene not touched.");
            var spec = JsonUtility.FromJson<Manifest>(manifest.text);
            if (spec.approvedConcept != "libfile_91ecc99218248191ad23d9f7e1936ad8" || string.IsNullOrWhiteSpace(spec.artRevision))
                throw new InvalidOperationException("Unexpected north-pilot concept or revision. Scene not touched.");
            var pieces = spec.pieces ?? Array.Empty<Piece>();
            var required = new[] { "L2", "L4", "L5Hard", "L5Soft" };
            if (required.Any(layer => pieces.All(p => p.layer != layer)) ||
                pieces.Length != pieces.Select(p => p.name).Distinct().Count())
                throw new InvalidOperationException("Separate ground, light, footprint and removable upper layers are mandatory.");
            foreach (var p in pieces)
                if (string.IsNullOrWhiteSpace(p.name) || !required.Contains(p.layer) || string.IsNullOrWhiteSpace(p.file) ||
                    p.file.Contains("/") || p.file.Contains("\\") || !p.file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                    !AssetDatabase.LoadAssetAtPath<Texture2D>(AssetPath + p.file) ||
                    float.IsNaN(p.x) || float.IsInfinity(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.y) || p.pivotX < 0 || p.pivotX > 1 || p.pivotY < 0 || p.pivotY > 1 || p.xScale < .75f || p.xScale > 1f)
                    throw new InvalidOperationException("Invalid or missing North pilot piece " + p.name);
            var slots = pieces.Select(p => new Slot { spec = p, sprite = Import(p) }).ToArray();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var map = scene.GetRootGameObjects().SelectMany(o =>
                o.GetComponentsInChildren<FullscreenMapSceneController>(true)).Single();
            var layout = map.transform.Find("Playground Layout");
            if (!layout) throw new InvalidOperationException("P3 playground root is missing.");
            var start = map.GetComponentsInChildren<PlayerSpawnPoint>(true).Single(p => p.spawnPointId == SchoolFieldLayout.ArrivalId);
            if ((Vector2)start.transform.position != SchoolFieldLayout.EntranceSpawn ||
                ((BoxCollider2D)map.cameraBounds).size != SchoolFieldLayout.Size ||
                !Mathf.Approximately(map.cameraController.targetCamera.orthographicSize, 8f))
                throw new InvalidOperationException("P3 spawn or camera differs; do not force this visual revision.");
            var north = Find(layout, "03 North entrance, shade, stand and equipment");
            var surfaces = Find(layout, "01 Surfaces");
            var legacyPath = Find(surfaces, "North covered walk").GetComponent<SpriteRenderer>();
            var legacyStand = Find(north, "Northwest cover and standings").GetComponent<SpriteRenderer>();
            var oldPieces = new[] {
                Find(north, "Entrance stair and eaves").GetComponent<SpriteRenderer>(),
                Find(north, "Existing notice board under the east eave").GetComponent<SpriteRenderer>(),
                Find(north, "Existing notice on the board").GetComponent<SpriteRenderer>(),
                Find(Find(layout, "06 Shaded south return"), "North shade tree").GetComponent<SpriteRenderer>()
            };
            var originalPath = legacyPath.bounds;
            if (Mathf.Abs(originalPath.min.x + 35.6f) > .001f || Mathf.Abs(originalPath.max.x - 26.4f) > .001f)
                throw new InvalidOperationException("Expected P3 tile phase; refusing to remap the walkway.");
            var before = Footprint(layout);
            var oldPilot = layout.Find(PilotName);
            if (oldPilot) UnityEngine.Object.DestroyImmediate(oldPilot.gameObject);
            var pilot = Group(layout, PilotName);
            Group(pilot, "L0 - P3 footprints and doors unchanged");
            var legend = Group(pilot, "L1 - material guide (visual only)");
            Group(legend, "School cement apron - ordinary footing, existing SFX");
            Group(legend, "Grass edge - ordinary footing, no new SFX");
            Group(legend, "Brick and concrete bases - existing hard footprints");
            var floor = Group(pilot, "L2 - route surface and edges");
            var trim = Group(floor, "Unchanged P3 surface outside pilot");
            KeepPathEdge(trim, legacyPath, originalPath.min.x, NorthEntranceDepth.PilotBounds.xMin);
            KeepPathEdge(trim, legacyPath, NorthEntranceDepth.PilotBounds.xMax, originalPath.max.x);
            var shadows = Group(pilot, ShadowName);
            var structures = Group(pilot, "L5 - architecture and tree");
            var hard = Group(structures, "Hard-Base - anchors, no new colliders");
            var soft = Group(structures, "Soft-Top - removable canopies");
            foreach (var slot in slots)
            {
                var data = slot.spec;
                var parent = data.layer == "L2" ? floor : data.layer == "L4" ? shadows : data.layer == "L5Hard" ? hard : soft;
                var r = Add(parent, data.name, slot.sprite, new Vector2(data.x,data.y),
                    data.useFootOrder ? NorthEntranceDepth.AtFoot(data.sortFootY) + data.sortOffset : data.fixedOrder);
                r.transform.localScale = new Vector3(data.xScale,1f,1f);
                if (r.bounds.min.x < NorthEntranceDepth.PilotBounds.xMin - .02f ||
                    r.bounds.max.x > NorthEntranceDepth.PilotBounds.xMax + .02f ||
                    r.bounds.min.y < NorthEntranceDepth.PilotBounds.yMin - .09f ||
                    r.bounds.max.y > NorthEntranceDepth.PilotBounds.yMax + .13f)
                    throw new InvalidOperationException("Piece exceeds the permitted north pilot: " + data.name + " " + r.bounds);
                Debug.Log($"[NorthEntranceArt] {data.layer} {data.file} {slot.sprite.rect.size} " +
                    $"{slot.sprite.pixelsPerUnit} PPU {slot.sprite.texture.filterMode} pivot={slot.sprite.pivot} anchor=({data.x},{data.y}) order={r.sortingOrder}");
            }
            var localDepth = pilot.gameObject.AddComponent<NorthEntranceDepth>();
            localDepth.map = map;
            foreach (var r in oldPieces) r.enabled = false;
            legacyPath.enabled = false;
            // Keep the existing west scoreboard and canopy. It stands in front of
            // the new long wall; only its render order changes, not its collider.
            legacyStand.sortingOrder = -47;
            if (!before.SequenceEqual(Footprint(layout)))
                throw new InvalidOperationException("A visual edit unexpectedly changed existing P3 collision. Scene not saved.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("North pilot save failed.");
            Debug.Log($"[NorthEntranceArt] Installed {spec.artRevision}, north presentation only, P3 footprints and routes retained.");
        }

        private static string[] Footprint(Transform root) =>
            root.GetComponentsInChildren<BoxCollider2D>(true).Select(c =>
                $"{c.name}:{c.transform.position}:{c.offset}:{c.size}:{c.enabled}:{c.isTrigger}").OrderBy(x=>x).ToArray();

        private static Sprite Import(Piece p)
        {
            string path = AssetPath + p.file;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!ti) throw new InvalidOperationException("No sprite importer for " + path);
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            var pivot = new Vector2(p.pivotX,p.pivotY);
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(ti.spritePixelsPerUnit,64f) || ti.filterMode != FilterMode.Point ||
                ti.textureCompression != TextureImporterCompression.Uncompressed || ti.mipmapEnabled ||
                settings.spriteMeshType != SpriteMeshType.FullRect || settings.spritePivot != pivot ||
                settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                ti.npotScale != TextureImporterNPOTScale.None || ti.maxTextureSize < 4096)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 64;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException("Sprite import failed for " + path);
        }

        private static void KeepPathEdge(Transform parent, SpriteRenderer p3, float min, float max)
        {
            float width = max-min;
            if (Mathf.Abs(width/p3.sprite.bounds.size.x - Mathf.Round(width/p3.sprite.bounds.size.x)) > .001f)
                throw new InvalidOperationException("P3 side strip would shift the existing outside-pilot tile phase.");
            var r = Add(parent,"North paving retained",p3.sprite,new Vector2((min+max)*.5f,p3.transform.position.y),p3.sortingOrder);
            r.drawMode = p3.drawMode;
            r.tileMode = p3.tileMode;
            r.color = p3.color;
            r.size = new Vector2(width,p3.size.y);
        }

        private static SpriteRenderer Add(Transform parent,string name,Sprite sprite,Vector2 at,int order)
        {
            var tr=Group(parent,name);
            tr.position=at;
            var r=tr.gameObject.AddComponent<SpriteRenderer>();
            r.sprite=sprite;
            r.sortingOrder=order;
            return r;
        }

        private static Transform Group(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }
        private static Transform Find(Transform t,string name) =>
            t.Find(name) ?? throw new InvalidOperationException("Missing original P3 object: " + name);
    }
}
