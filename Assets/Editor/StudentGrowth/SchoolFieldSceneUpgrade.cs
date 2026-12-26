using System;
using System.Linq;
using StudentGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StudentGrowthEditor
{
    // One-time assembly of imported artwork as editable native scene sprites and collision.
    // This never writes pixels, edits the original map texture, or rebuilds another scene.
    public static class SchoolFieldSceneUpgrade
    {
        const string ScenePath = "Assets/Scenes/StudentGrowth/Maps/SchoolFieldRoom.unity";
        const string Crops = "Assets/Art/New2_0/CampusAnnex/FieldExpansion/";
        const string Park = "Assets/Art/New2_0/Park/Sprites/";

        public static void Build()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("This upgrade requires a closed editor and an exclusive batch.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var map = scene.GetRootGameObjects().SelectMany(o =>
                o.GetComponentsInChildren<FullscreenMapSceneController>(true)).Single();
            var old = map.transform.Find("SchoolArtRoot");
            var previous = map.transform.Find("Playground Layout");
            if (!old || old.GetComponent<SpriteRenderer>()?.sprite == null)
                throw new InvalidOperationException("Missing the existing editable playground baseline.");
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            old.gameObject.SetActive(false); // Keep the historical source linked for artists.
            var root = Group("Playground Layout", map.transform);
            var at = SchoolFieldLayout.Size;
            ((BoxCollider2D)map.cameraBounds).size = at;
            map.cameraBounds.transform.position = Vector3.zero;
            var player = map.playerController;
            player.movementMin = new Vector2(-37.4f, -15.85f);
            player.movementMax = new Vector2(36.9f, 15.95f);
            var spawn = map.GetComponentsInChildren<PlayerSpawnPoint>(true)
                .Single(p => p.spawnPointId == SchoolFieldLayout.ArrivalId);
            spawn.transform.position = SchoolFieldLayout.EntranceSpawn;
            player.transform.position = (Vector3)SchoolFieldLayout.EntranceSpawn + Vector3.back * .1f;

            var floor = Group("01 Surfaces", root);
            Tiled(floor, "Ground", Read("Turf"), Vector2.zero, at, -140);
            var track = Group("02 Track and open infield", root);
            Patch(track, "West curve", "TrackWest", 46, 141, 160, 310);
            Patch(track, "East curve", "TrackEast", 561, 141, 161, 310);
            Patch(track, "North relay straight", "TrackNorth", 206, 141, 355, 64);
            Patch(track, "South straight", "TrackSouth", 206, 388, 355, 63);
            // The grass strips mask only the former basketball rectangle; all lane
            // markings and the imported concentric curved ends stay as original pixels.
            Tiled(track, "Grass in place of old court", Read("Turf"), SchoolFieldLayout.Track(384, 296.5f),
                new Vector2(426f / 16, 183f / 16), -107);

            var north = Group("03 North entrance, shade, stand and equipment", root);
            var pave = Read("Pavers");
            Tiled(floor, "North covered walk", pave, new Vector2(-4.6f, 10.0f), new Vector2(62f, 3.1f), -125);
            Tiled(floor, "East link", pave, new Vector2(15.5f, 6.8f), new Vector2(3.5f, 4f), -125);
            Tiled(floor, "West activity path", pave, new Vector2(-34.5f, -1.7f), new Vector2(3f, 24f), -125);
            Tiled(floor, "South return path", pave, new Vector2(-.5f, -13.6f), new Vector2(71.5f, 2.4f), -125);
            Tiled(floor, "Southeast return lane", pave, new Vector2(34.85f, -8.4f), new Vector2(2.65f, 10.9f), -125);
            Tiled(floor, "Equipment front apron", pave, new Vector2(-.25f, 12.1f), new Vector2(8.4f, 1.5f), -125);

            SpriteAt(north, "Entrance stair and eaves", Read("Entrance"), new Vector2(-18, 14.58f), -72);
            var noticeAt = new Vector2(-15.38f, 14.23f);
            var notices = "Assets/Art/New2_0/School/Editable/Props/";
            var board = SpriteAt(north, "Existing notice board under the east eave", AssetDatabase.LoadAssetAtPath<Sprite>(notices + "School_WallNoticeBoard.png"), noticeAt, -70);
            board.transform.localScale = new Vector3(.40f, .40f, 1f);
            var note = SpriteAt(north, "Existing notice on the board", AssetDatabase.LoadAssetAtPath<Sprite>(notices + "School_NoticePaperWhite.png"), noticeAt + new Vector2(-.21f, .09f), -69);
            note.transform.localScale = new Vector3(.40f, .40f, 1f);
            // The solid parts of the entrance flank the opening; the upper cap stops
            // walking into the painted stair's upper wall, not into the return trigger.
            Solid(north, "Entrance west wing", new Vector2(-20.65f, 14.40f), new Vector2(1.95f, 2.0f));
            Solid(north, "Entrance east wing", new Vector2(-15.35f, 14.40f), new Vector2(1.95f, 2.0f));
            Solid(north, "Upper stair wall", new Vector2(-18, 15.02f), new Vector2(3.5f, .8f));
            SpriteAt(north, "Northwest cover and standings", Read("Stand"), SchoolFieldLayout.StandCenter, -72);
            Solid(north, "Stand front", new Vector2(-29.4f, 13.3f), new Vector2(6.1f, 1.65f));
            SpriteAt(north, "Separate equipment room", Read("Equipment"), SchoolFieldLayout.StorageCenter, -71);
            Solid(north, "Equipment room footprint", new Vector2(-.8f, 14.1f), new Vector2(6.1f, 2.9f));

            var west = Group("04 West practice pocket", root);
            Tiled(floor, "West practice hardstanding", pave, new Vector2(-35, 1.5f), new Vector2(4.35f, 6f), -126);
            foreach (float y in new[] { 0.3f, 1.7f, 3.1f })
            {
                var r = SpriteAt(west, "Movable hurdle", Read("WestEquipment"), new Vector2(-36, y), -65);
                Solid(r.transform, "Hurdle feet", new Vector2(-36, y - .22f), new Vector2(.70f, .23f));
            }

            var east = Group("05 East basketball courtyard", root);
            var court = SpriteAt(east, "Court surface", Read("Court"), SchoolFieldLayout.CourtCenter, -115);
            court.transform.localScale = new Vector3(SchoolFieldLayout.CourtArtScale.x, SchoolFieldLayout.CourtArtScale.y, 1);
            FenceSection(east, "North court fence, west end", 11.6f, 13.6f, 6.35f);
            FenceSection(east, "North court fence, east end", 17.65f, 34.2f, 6.35f);
            FenceSection(east, "South court fence", 11.6f, 34.2f, -7.5f);
            // Court entry is a genuine northern opening. A second opening just
            // before the southeast verge joins the southern return, not a dead end.
            PlantEdge(east, 11.45f, -7.5f, 5.9f, "West side of court");
            PlantEdge(east, 34.3f, -4.45f, 6.0f, "East side of court");

            var south = Group("06 Shaded south return", root);
            Tree(south, "North shade tree", "Park_Tree_Medium", new Vector2(-12.2f, 13.0f));
            Tree(south, "West activity shade", "Park_Tree_Medium", new Vector2(-36.6f, 7.5f));
            Tree(south, "South main shade", "Park_Tree_Large", new Vector2(1.6f, -15.3f));
            Tree(south, "South secondary shade", "Park_Tree_Medium", new Vector2(-9.5f, -15.2f));
            Tree(south, "South end shade", "Park_Tree_Medium", new Vector2(18.4f, -15.12f));
            Bench(south, "Bench below the track", new Vector2(-1.8f, -14.82f));
            Bench(south, "Bench beside east return", new Vector2(16.3f, -14.89f));
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(Crops + "CementTrough.png"))
            {
                var basin = new Vector2(5.85f, -14.82f);
                SpriteAt(south, "South wash basin (temporary ImageGen art)", Read("CementTrough"), basin + Vector2.up * .58f, -57);
                Solid(south, "Actual wash basin base", basin + Vector2.up * .16f, new Vector2(2.10f, .39f));
            }

            var edges = Group("07 Site perimeter", root);
            FenceSection(edges, "North boundary", -39.5f, 39.5f, 16.9f);
            FenceSection(edges, "South boundary", -39.5f, 39.5f, -17.1f);
            PlantEdge(edges, -38.45f, -16.46f, 16.4f, "West boundary");
            PlantEdge(edges, 38.2f, -16.46f, 16.4f, "East boundary");

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Failed to save " + ScenePath);
            Debug.Log("[SchoolFieldSceneUpgrade] Edited only the original playground scene; art uses imported source crops.");
        }

        static Transform Group(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
        static Sprite Read(string name)
        {
            string path = Crops + name + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("Missing source-art crop: " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 64 ||
                importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var options = new TextureImporterSettings();
                importer.ReadTextureSettings(options);
                options.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(options);
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidOperationException("Missing sprite " + path);
            return sprite;
        }

        static Sprite ParkSprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Park + name + ".png");
            if (!sprite) throw new InvalidOperationException("Missing existing park prop: " + name);
            return sprite;
        }
        static SpriteRenderer SpriteAt(Transform parent, string name, Sprite sprite, Vector2 at, int order)
        {
            var tr = Group(name, parent);
            tr.position = at;
            var r = tr.gameObject.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }
        static void Tiled(Transform parent, string name, Sprite sprite, Vector2 at, Vector2 size, int order)
        {
            var r = SpriteAt(parent, name, sprite, at, order);
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = size;
        }
        static void Patch(Transform parent, string label, string source, int x, int y, int w, int h) =>
            SpriteAt(parent, label, Read(source), SchoolFieldLayout.Track(x + w / 2f, y + h / 2f), -110)
                .transform.localScale = new Vector3(2f, 2f, 1f);
        static void Solid(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var t = Group(name, parent);
            t.position = at;
            t.gameObject.AddComponent<BoxCollider2D>().size = size;
        }
        static void FenceSection(Transform parent, string label, float x1, float x2, float y)
        {
            var at = new Vector2((x1 + x2) / 2, y);
            Tiled(parent, label, Read("Fence"), at, new Vector2(x2 - x1, 1), -55);
            Solid(parent, label + " foot", at + Vector2.down * .13f, new Vector2(x2 - x1, .32f));
        }
        static void Tree(Transform parent, string name, string art, Vector2 foot)
        {
            var sprite = ParkSprite(art);
            SpriteAt(parent, name, sprite, foot + Vector2.up * (sprite.bounds.size.y * .5f - .24f), 1190);
            Solid(parent, name + " trunk", foot, new Vector2(.44f, .44f));
        }
        static void Bench(Transform parent, string name, Vector2 foot)
        {
            var sprite = ParkSprite("Park_Bench");
            SpriteAt(parent, name, sprite, foot + Vector2.up * (sprite.bounds.size.y * .5f - .13f), -57);
            Solid(parent, name + " seat", foot + Vector2.up * .08f, new Vector2(sprite.bounds.size.x * .93f, .5f));
        }
        static void PlantEdge(Transform parent, float x, float y1, float y2, string label)
        {
            // Existing shrubs from the fence are also used as the repeated verge;
            // individual trunks are not used as invisible barriers.
            var plant = ParkSprite("Park_Tree_Small");
            for (float y = y1 + .75f; y <= y2; y += 1.5f)
                SpriteAt(parent, label + " hedge", plant, new Vector2(x, y), -75);
            Solid(parent, label + " boundary", new Vector2(x, (y1 + y2) / 2), new Vector2(.53f, y2 - y1));
        }
    }
}
