using UnityEngine;

namespace StudentGrowth
{
    // Physical arrival from the world map. Classrooms remain independent save destinations.
    internal static class CampusFrontGate
    {
        public const string SceneName = "SchoolFrontGateRoom";
        public const string Arrival = "gate_from_world";
        public const string FromHall = "gate_from_corridor";
        public const string HallArrival = "corridor_from_gate";
        public const string BuildingDoor = "gate_to_building";
        public const string Exit = "gate_to_world";
        public const string FromLibrary = "gate_from_library";
        private const string LibraryWing = "gate_to_library";

        public static void Install(FullscreenMapSceneController map, bool usesCampusWalk)
        {
            if (map.transform.Find(BuildingDoor) != null) return;
            Block(map, "GateBenchLeft", new Vector2(-7.31f, -2.08f), new Vector2(1.23f, .31f));
            Block(map, "GateBenchRight", new Vector2(7.31f, -2.08f), new Vector2(1.23f, .31f));
            Block(map, "GateNoticeBoard", new Vector2(5.52f, 2.64f), new Vector2(2.11f, .25f));
            var incoming = new GameObject("Spawn_" + FromHall).AddComponent<PlayerSpawnPoint>();
            incoming.transform.SetParent(map.transform, false);
            incoming.transform.position = new Vector2(0, 1.95f);
            incoming.spawnPointId = FromHall;

            var stairs = new GameObject(BuildingDoor, typeof(BoxCollider2D), typeof(RoomDoor));
            stairs.transform.SetParent(map.transform, false);
            stairs.transform.position = new Vector2(0, 3.65f);
            stairs.GetComponent<BoxCollider2D>().isTrigger = true;
            var door = stairs.GetComponent<RoomDoor>();
            door.targetSceneName = usesCampusWalk ? CampusSchoolWalk.Corridor : "SchoolMapScene";
            door.targetSpawnPointId = usesCampusWalk ? HallArrival : "school_entry";
            door.destinationDisplayName = usesCampusWalk ? "教学楼" : "教室";
            door.ConfigureInteraction();
            if (usesCampusWalk) CampusSchoolWalk.GuardPassage(door, map);
            var stairTarget = stairs.GetComponent<MapInteractionTarget>();
            stairTarget.interactionId = BuildingDoor;
            stairTarget.interactionPoint.actionId = BuildingDoor;
            stairTarget.promptText = usesCampusWalk ? "按 E：进教学楼" : "按 E：进教室";
            stairTarget.interactionPoint.description = stairTarget.promptText;

            if (usesCampusWalk && SummerHomeOpening.IsActive(map.sessionState) &&
                Application.CanStreamedLevelBeLoaded(CampusSchoolWalk.Library))
                InstallLibraryWing(map);

            var portalRoot = new GameObject(Exit, typeof(MapExitPortal));
            portalRoot.transform.SetParent(map.transform, false);
            portalRoot.transform.position = new Vector2(0, -4.25f);
            bool summerExit = SummerHomeOpening.IsActive(map.sessionState);
            string prompt = summerExit ? "按 E：出校门，沿南巷回老街" : "按 E：出校门，返回地图";
            var portal = portalRoot.GetComponent<MapExitPortal>();
            portal.destinationId = summerExit ? "ParkMapScene" : "StageHubMapScene";
            portal.promptText = prompt;
            var target = portalRoot.GetComponent<MapInteractionTarget>();
            var point = portalRoot.GetComponent<MapInteractionPoint>();
            point.locationId = "location_school";
            point.actionId = Exit;
            point.displayName = "校门";
            point.description = prompt;
            target.interactionId = Exit;
            target.displayName = point.displayName;
            target.promptText = prompt;
            target.requireFacing = false;
            target.interactionRange = 1.45f;
            target.priority = 100;
        }
        private static void InstallLibraryWing(FullscreenMapSceneController map)
        {
            var sprite = Resources.Load<Sprite>("StudentGrowth/Art/CampusAnnex/school_library_door_overlay");
            if (!sprite) return; // no invisible door if the art is unavailable
            var facade = new GameObject("Library wing entrance").AddComponent<SpriteRenderer>();
            facade.transform.SetParent(map.transform, false);
            facade.transform.position = new Vector3(-4.1875f, 4.75f, 0f);
            facade.sprite = sprite;
            facade.sortingOrder = -99; // the original school-gate background is -100
            CampusSchoolWalk.Spawn(map, FromLibrary, new Vector2(-4.1875f, 1.70f));
            CampusSchoolWalk.Link(map, LibraryWing, new Vector2(-4.1875f, 3.65f), CampusSchoolWalk.Library,
                CampusSchoolWalk.LibraryArrival, "图书馆", "进图书馆");
        }

        private static void Block(FullscreenMapSceneController map, string name, Vector2 p, Vector2 size)
        {
            var solid = new GameObject(name).AddComponent<BoxCollider2D>();
            solid.transform.SetParent(map.transform, false);
            solid.transform.position = p;
            solid.size = size;
        }
    }
}
