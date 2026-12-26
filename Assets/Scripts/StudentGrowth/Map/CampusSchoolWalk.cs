using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    /// <summary>
    /// These are rooms inside the school, not new stage-map destinations. In particular,
    /// a physical visit to a club or library doesn't create a separate world-map visit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampusSchoolWalk : MonoBehaviour
    {
        public const string Corridor = "SchoolCorridorRoom";
        public const string Upper = "SchoolUpperCorridorRoom";
        public const string UpperLanding = "upper_from_corridor";
        private const string LowerLanding = "corridor_from_upper";
        public const string Field = "SchoolFieldRoom";
        public const string Club = "ClubRoomMapScene";
        public const string Library = "LibraryMapScene";
        public const string Classroom = "SchoolMapScene";
        internal const string SchoolId = "location_school";
        internal const string LibraryArrival = "library_from_gate";
        private static readonly object Passage = new object();
        internal static bool InTransit { get; private set; }
        private FullscreenMapSceneController owner;
        private string stairTarget;
        private bool armed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTransit() => InTransit = false;

        private static bool SchoolVisit(GameSessionState state) =>
            state?.locationState?.currentLocationId == SchoolId &&
            (SummerHomeOpening.IsActive(state) ||
             state.HasStoryFlag(CampusWeekIdentity.SchoolStart) && CampusWeekV2.IsActive(state));

        internal static bool IsSchoolRoom(string scene) =>
            scene == Classroom || scene == Corridor || scene == Upper ||
            scene == Field || scene == Club || scene == Library || scene == CampusFrontGate.SceneName;

        internal static bool IsAnnex(GameSessionState state, string scene) =>
            SchoolVisit(state) && scene != Classroom && IsSchoolRoom(scene) &&
            (scene != Library || SummerHomeOpening.IsActive(state));

        internal static string WayToClass(string scene) => scene == CampusFrontGate.SceneName ? "向上进教学楼，再走左门"
            : scene == Corridor ? "左门回教室"
            : scene == Upper ? "从南侧下到一楼，走左门"
            : scene == Field ? "上方楼梯回走廊，再走左门" : "左下门回走廊，再走左门";

        internal static void Install(FullscreenMapSceneController map)
        {
            var scene = map.gameObject.scene;
            bool summer = SummerHomeOpening.IsActive(map.sessionState) && IsSchoolRoom(scene.name);
            if (map.GetComponentInChildren<CampusSchoolWalk>(true) != null) return;
            if (summer)
            {
                // These rooms can be visited over summer, not taken for the spring week.
                // Skip its lessons/dialogue/unlocks; install only the real campus doors below.
                map.mapId = SchoolId;
                foreach (var target in FindObjectsByType<MapInteractionTarget>())
                    if (target.gameObject.scene == scene) target.enabled = false;
            }
            if (scene.name == CampusFrontGate.SceneName)
            {
                CampusFrontGate.Install(map, (summer || SchoolVisit(map.sessionState)) &&
                    Application.CanStreamedLevelBeLoaded(Corridor));
                return;
            }
            if (!summer && (scene.name == Library || !SchoolVisit(map.sessionState))) return;
            switch (scene.name)
            {
                case Classroom:
                    // Use the existing door in the northeast corner. If an older build has
                    // no corridor scene, leave the original exit to the stage hub intact.
                    if (!Application.CanStreamedLevelBeLoaded(Corridor)) return;
                    foreach (var portal in FindObjectsByType<MapExitPortal>())
                    {
                        if (portal.gameObject.scene != scene ||
                            !portal.TryGetComponent(out MapInteractionTarget old) || old.interactionId != "school_exit") continue;
                        old.enabled = false;
                        Spawn(map, "school_from_corridor", new Vector2(8.55f, 1.65f));
                        Link(map, "school_to_corridor", portal.transform.position, Corridor,
                            "corridor_from_school", "走廊", "去走廊", 1.18f);
                        break;
                    }
                    break;
                case Upper:
                    Stair(map, Corridor);
                    break;
                case Corridor:
                    if (Application.CanStreamedLevelBeLoaded(Upper))
                    {
                        map.displayName = summer ? "一楼" : "教学楼 · 一楼";
                        Spawn(map, LowerLanding, new Vector2(0, 1.95f));
                        Stair(map, Upper);
                    }
                    // Arrive just inside the south stair, beyond its 1.35-unit interaction radius.
                    Spawn(map, CampusFrontGate.HallArrival, new Vector2(0, -3));
                    if (Application.CanStreamedLevelBeLoaded(CampusFrontGate.SceneName))
                    {
                        foreach (var portal in FindObjectsByType<MapExitPortal>())
                        {
                            if (portal.gameObject.scene != scene ||
                                !portal.TryGetComponent(out MapInteractionTarget old) || old.interactionId != "school_exit") continue;
                            old.enabled = false;
                            Link(map, "corridor_to_gate", portal.transform.position, CampusFrontGate.SceneName,
                                CampusFrontGate.FromHall, "校门", "去校门", 1.35f);
                            break;
                        }
                    }
                    Link(map, "corridor_to_school", new Vector2(-7, 3), Classroom,
                        "school_from_corridor", "教室", "回教室");
                    if (Application.CanStreamedLevelBeLoaded(Club))
                        Link(map, "corridor_to_club", new Vector2(6, 3), Club,
                            "club_from_corridor", "社团活动室", "进社团活动室看看");
                    if (Application.CanStreamedLevelBeLoaded(Field))
                        Link(map, "corridor_to_field", new Vector2(10, 1), Field,
                            SchoolFieldLayout.ArrivalId, "操场", "去操场");
                    break;
                case Field:
                    Link(map, "field_to_corridor", SchoolFieldLayout.ReturnDoor, Corridor,
                        "corridor_from_field", "走廊", "上楼回走廊");
                    CampusFieldPractice.Install(map);
                    if (!AutumnDayLife.Active(map.sessionState) && GrowthMeetWeek.UseOriginalTrack(map.sessionState)) GrowthRelay.InstallField(map);
                    break;
                case Library:
                    foreach (var portal in FindObjectsByType<MapExitPortal>())
                    {
                        if (portal.gameObject.scene != scene ||
                            !portal.TryGetComponent(out MapInteractionTarget old) || old.interactionId != "library_exit") continue;
                        old.enabled = false;
                        map.mapId = SchoolId;
                        map.displayName = "图书馆";
                        Spawn(map, LibraryArrival, new Vector2(0f, -4.15f));
                        Link(map, "library_to_gate", portal.transform.position, CampusFrontGate.SceneName,
                            CampusFrontGate.FromLibrary, "校门", "回校门", 1.4f);
                        break;
                    }
                    break;
                case Club:
                    // A visit through the school is distinct from the real club location.
                    // Keep furniture, walls and collision; suppress only the stage actions.
                    map.mapId = SchoolId;
                    map.displayName = summer ? "社团" : "社团活动室 · 参观";
                    foreach (var target in FindObjectsByType<MapInteractionTarget>())
                        if (target.gameObject.scene == scene) target.enabled = false;
                    Spawn(map, "club_from_corridor", new Vector2(-5.5f, -2.25f));
                    Link(map, "club_to_corridor", new Vector2(-5.5f, -4.1f), Corridor,
                        "corridor_from_club", "走廊", "回走廊", 1.45f);
                    break;
            }
        }

        private static void Stair(FullscreenMapSceneController map, string destination)
        {
            // No RoomDoor / MapInteractionTarget: a stair is part of the floor, not an E action.
            var stair = new GameObject("StairTo_" + destination).AddComponent<CampusSchoolWalk>();
            stair.transform.SetParent(map.transform, false);
            stair.owner = map;
            stair.stairTarget = destination;
            if (destination != Upper) return; // Upper gallery already has a pair of solid south rails.
            // A recessed opening from native x=336 to 432. Only this central span
            // extends into the wall. Elsewhere the capsule still stops at root y=3.22.
            foreach (float x in new[] { -6.75f, 6.75f })
            {
                var wall = stair.gameObject.AddComponent<BoxCollider2D>();
                wall.offset = new Vector2(x, 4.42f);
                wall.size = new Vector2(10.50f, 2f);
            }
        }

        private void LateUpdate()
        {
            if (stairTarget == null || !owner || InTransit) return;
            var player = owner.playerController;
            if (!player || !player.bodyCollider) return;
            // The collider bottom follows the shoes, about 1.17 units below the player pivot.
            // On the native map (32 px/unit) these are treads y=162 and y=420.
            bool ascending = stairTarget == Upper;
            Bounds feet = player.bodyCollider.bounds;
            bool inside = ascending ? Mathf.Abs(feet.center.x) <= 1.50f && feet.min.y >= 2.9375f
                                    : Mathf.Abs(feet.center.x) <= 1.00f && feet.min.y <= -5.125f;
            if (!inside)
            {
                armed = true;
                return;
            }
            // Restoring a save on a tread must not silently change rooms. Both landings
            // are outside the opposite tread and face into the new room, even with W/S held.
            if (!armed || !player.IsMoving || (ascending ? player.FacingDirection.y <= 0 : player.FacingDirection.y >= 0)
                || !CampusYardLink.Ready(owner) || !SchoolVisit(owner.sessionState)
                || !Application.CanStreamedLevelBeLoaded(stairTarget)) return;
            armed = false;
            var route = RoomDoorRouter.ChangeFloor(stairTarget, ascending ? UpperLanding : LowerLanding);
            FadeController.Instance.StartCoroutine(Crossing(route, true));
        }

        internal static void Spawn(FullscreenMapSceneController map, string id, Vector2 position)
        {
            var spawn = new GameObject("Spawn_" + id).AddComponent<PlayerSpawnPoint>();
            spawn.transform.SetParent(map.transform, false);
            spawn.spawnPointId = id;
            spawn.transform.position = position;
        }

        internal static void Link(FullscreenMapSceneController map, string id, Vector2 position,
            string sceneName, string spawn, string destination, string prompt, float range = 1.35f)
        {
            var obj = new GameObject(id);
            obj.transform.SetParent(map.transform, false);
            obj.transform.position = position;
            obj.AddComponent<BoxCollider2D>().isTrigger = true;
            var door = obj.AddComponent<RoomDoor>();
            door.targetSceneName = sceneName;
            door.targetSpawnPointId = spawn;
            door.destinationDisplayName = destination;
            door.ConfigureInteraction();
            var target = obj.GetComponent<MapInteractionTarget>();
            target.interactionId = id;
            target.interactionRange = range;
            target.promptText = "按 E：" + prompt;
            target.interactionPoint.description = target.promptText;
            GuardPassage(door, map);
        }

        internal static void GuardPassage(RoomDoor door, FullscreenMapSceneController map) =>
            door.gameObject.AddComponent<CampusSchoolWalk>().owner = map;

        // Use the same room fade, player rebind and inward facing as at home. Hold save,
        // movement and the interact key only while this particular passage is in use.
        internal void Cross(RoomDoor door, IEnumerator transition)
        {
            if (InTransit || !CampusYardLink.Ready(owner) || !SchoolVisit(owner.sessionState) ||
                !GetComponent<MapInteractionTarget>().CanSelect(owner.player.position, owner.playerController.FacingDirection) ||
                !Application.CanStreamedLevelBeLoaded(door.targetSceneName)) return;
            var session=owner.sessionState;
            string from=owner.gameObject.scene.name, to=door.targetSceneName, spawn=door.targetSpawnPointId;
            FadeController.Instance.StartCoroutine(Crossing(transition, arrived: GrowthJunior.Active(session) ?
                (System.Action)(()=>GrowthJunior.CampusArrival(session,from,to,spawn)) : null));
        }

        private static IEnumerator Crossing(IEnumerator transition, bool stairs = false, System.Action arrived = null)
        {
            InTransit = true;
            var player = PlayerManager.Instance;
            GameplayInputGate.Acquire(Passage);
            player.SetInputLocked(true);
            try
            {
                if (!stairs) Sfx.World.DoorOpen();
                yield return transition;
            }
            finally
            {
                player.SetInputLocked(false);
                InTransit = false;
                GameplayInputGate.Release(Passage, true);
            }
            arrived?.Invoke();
        }
    }
}
