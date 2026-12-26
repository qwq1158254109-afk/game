using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    [DefaultExecutionOrder(-100)]
    public sealed class SceneTransitionManager : MonoBehaviour
    {
        private const string RootName = "SceneTransitionManager";
        private const string StageHubSceneName = "StageHubMapScene";

        private static SceneTransitionManager instance;

        // 原型转场：0.3s 淡入 / 0.3s 墨场 / 0.3s 淡出，中央显示目的地名。
        public float fadeDuration = 0.3f;
        public float holdDuration = 0.3f;
        public bool IsTransitioning { get; private set; }
        public static bool HasActiveTransition => CampusSchoolWalk.InTransit || CampusYardLink.InTransit || (instance != null && instance.IsTransitioning);

        public static SceneTransitionManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindAnyObjectByType<SceneTransitionManager>();
                }

                if (instance == null)
                {
                    GameObject root = new GameObject(RootName);
                    instance = root.AddComponent<SceneTransitionManager>();
                }

                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureExistsOnPlay()
        {
            _ = Instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void TransitionToScene(string sceneName, string spawnPointId)
        {
            TransitionToScene(sceneName, spawnPointId, 0);
        }

        public void TransitionToScene(string sceneName, string spawnPointId, int timeCostMinutes)
        {
            if (AudioSettingsController.DisplayTransitionBlocked || PauseMenuRuntime.BlocksGameplayNavigation) return;
            if (IsTransitioning)
            {
                return;
            }

            StartCoroutine(TransitionRoutine(sceneName, spawnPointId, timeCostMinutes));
        }

        // The old campaign deliberately redirects direct travel through the stage hub.
        // Only SummerRoute can resolve a pair of neighbours in the active summer session.
        internal void VisitSummer(GameSessionState state,string destination,bool checkpoint)=>TryVisitSummer(state,destination,checkpoint);
        internal bool TryVisitSummer(GameSessionState state,string destination,bool checkpoint, AutumnDayTravel travel=null)
        {
            if (HasActiveTransition || PauseMenuRuntime.BlocksGameplayNavigation || AudioSettingsController.DisplayTransitionBlocked
                || !ReferenceEquals(state, UnityGameSaveSource.CurrentSession()) || !SummerHomeOpening.IsActive(state)
                || !SummerRoute.Resolve(destination, out var scene, out var spawn, state.summerStory.outdoorEntry) || !Application.CanStreamedLevelBeLoaded(scene)) return false;
            StartCoroutine(TransitionRoutine(scene, spawn, 0, state, checkpoint, destination,travel));return true;
        }

        private IEnumerator TransitionRoutine(string sceneName, string spawnPointId, int timeCostMinutes,
            GameSessionState summer = null, bool checkpoint = false, string destination = null, AutumnDayTravel travel=null)
        {
            string requestedSceneName = ResolveSceneName(sceneName);
            string resolvedSceneName = summer != null ? requestedSceneName : ResolveAllowedSceneName(requestedSceneName);
            if (resolvedSceneName != requestedSceneName)
            {
                Debug.LogWarning(
                    $"Blocked direct map transition from '{SceneManager.GetActiveScene().name}' to '{requestedSceneName}'. Returning to '{StageHubSceneName}' instead.");
                spawnPointId = string.Empty;
            }

            if (!Application.CanStreamedLevelBeLoaded(resolvedSceneName))
            {
                travel?.Finish(false);
                Debug.LogWarning($"SceneTransitionManager could not load scene '{sceneName}' (resolved '{resolvedSceneName}'). Add it to Build Settings or fix the SceneDoor target.");
                InteractionPromptUI.Show("目标场景未加入 Build Settings：" + resolvedSceneName, this);
                yield break;
            }

            IsTransitioning = true;
            if (summer != null) GameBootstrapper.SetSharedSession(summer);
            else CaptureSharedSessionState();

            PlayerManager playerManager = PlayerManager.Instance;
            RpgPlayerController player = playerManager.CaptureCurrentPlayer();
            playerManager.SetInputLocked(true);
            InteractionPromptUI.HideAll();

            FadeController fadeController = FadeController.Instance;
            bool hillside = summer != null && SummerRoute.Hillside(destination);
            fadeController.SetPlaceName(summer != null && resolvedSceneName == "ParkMapScene"
                ? SummerRoute.OnArrival(spawnPointId, hillside) : ResolveDisplayName(resolvedSceneName));
            yield return fadeController.FadeIn(fadeDuration);

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(resolvedSceneName, LoadSceneMode.Single);
            if (loadOperation == null)
            {
                travel?.Finish(false);
                Debug.LogWarning($"SceneTransitionManager failed to start loading scene '{resolvedSceneName}'.");
                yield return fadeController.FadeOut(fadeDuration);
                fadeController.SetPlaceName(string.Empty);
                playerManager.SetInputLocked(false);
                IsTransitioning = false;
                yield break;
            }

            // Loading is asynchronous. Set the district before Awake builds the new
            // colliders, not while the player could still interact or save on the old map.
            if (summer != null)
            {
                summer.summerStory.outdoor = hillside;
                if (hillside) summer.summerStory.outdoorEntry = destination;
            }

            // 墨场停留：先等 0.3s，再等加载完成（加载更慢时黑场一直保持）。
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, holdDuration));
            while (!loadOperation.isDone)
            {
                yield return null;
            }

            yield return null;

            if (resolvedSceneName != StageHubSceneName)
            {
                player = playerManager.ResolvePlayerAfterSceneLoad();
                MovePlayerToSpawn(player, spawnPointId);
                RebindMapSceneControllers(player);
                if (summer != null && player != null)
                    SummerRoute.Land(FindAnyObjectByType<FullscreenMapSceneController>(), player, destination);
            }

            yield return fadeController.FadeOut(fadeDuration);
            fadeController.SetPlaceName(string.Empty);
            playerManager.SetInputLocked(false);
            IsTransitioning = false;
            travel?.Finish(true);
            if (summer != null && checkpoint && ReferenceEquals(summer, UnityGameSaveSource.CurrentSession()))
                SummerRoute.Checkpoint(summer);
        }

        private static void CaptureSharedSessionState()
        {
            GameSessionState state = null;

            SceneTransitionController sceneTransitionController = FindAnyObjectByType<SceneTransitionController>();
            if (sceneTransitionController != null)
            {
                state = sceneTransitionController.sessionState;
            }

            if (state == null)
            {
                StageController stageController = FindAnyObjectByType<StageController>();
                if (stageController != null)
                {
                    state = stageController.sessionState;
                }
            }

            if (state != null)
            {
                GameBootstrapper.SetSharedSession(state);
            }
        }

        private static void MovePlayerToSpawn(RpgPlayerController player, string spawnPointId)
        {
            if (player == null)
            {
                Debug.LogWarning("SceneTransitionManager could not position player because no RpgPlayerController exists in the loaded scene.");
                return;
            }

            SpawnPoint spawnPoint = FindSpawnPoint(spawnPointId);
            if (spawnPoint != null)
            {
                player.TeleportTo(spawnPoint.transform.position);
                player.SetFacingDirection(spawnPoint.facingDirection);
                return;
            }

            PlayerSpawnPoint legacySpawnPoint = FindLegacySpawnPoint(spawnPointId);
            if (legacySpawnPoint != null)
            {
                player.TeleportTo(legacySpawnPoint.transform.position);
                SpawnPoint facingSource = legacySpawnPoint.GetComponent<SpawnPoint>();
                if (facingSource != null)
                {
                    player.SetFacingDirection(facingSource.facingDirection);
                }

                return;
            }

            Debug.LogWarning($"SceneTransitionManager could not find SpawnPoint '{spawnPointId}' in scene '{SceneManager.GetActiveScene().name}'. Player kept current position.");
        }

        private static void RebindMapSceneControllers(RpgPlayerController player)
        {
            FullscreenMapSceneController[] controllers = FindObjectsByType<FullscreenMapSceneController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < controllers.Length; i++)
            {
                FullscreenMapSceneController controller = controllers[i];
                if (controller != null)
                {
                    controller.RebindPlayer(player);
                }
            }
        }

        private static SpawnPoint FindSpawnPoint(string spawnPointId)
        {
            SpawnPoint[] spawnPoints = FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                SpawnPoint spawnPoint = spawnPoints[i];
                if (spawnPoint != null && spawnPoint.Matches(spawnPointId))
                {
                    return spawnPoint;
                }
            }

            return null;
        }

        private static PlayerSpawnPoint FindLegacySpawnPoint(string spawnPointId)
        {
            PlayerSpawnPoint[] spawnPoints = FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Exclude);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                PlayerSpawnPoint spawnPoint = spawnPoints[i];
                if (spawnPoint != null && spawnPoint.Matches(spawnPointId))
                {
                    return spawnPoint;
                }
            }

            return null;
        }

        private static string ResolveSceneName(string sceneName)
        {
            if (sceneName == "Home")
            {
                return "HomeLivingRoomScene";
            }

            if (sceneName == "Shop")
            {
                return "ShopMapScene";
            }

            return sceneName;
        }

        /// <summary>黑场中央显示的地名（与场景文件名一一对应，新增地图时在这里补一行）。</summary>
        private static string ResolveDisplayName(string sceneName)
        {
            switch (sceneName)
            {
                case "HomeLivingRoomScene": return "家里 · 客厅";
                case "HomeBedroomScene": return "家里 · 卧室";
                case "HomeKitchenScene": return "家里 · 厨房";
                case "HomeStudyRoomScene": return "家里 · 书房";
                case "SchoolMapScene": return "学校";
                case CampusFrontGate.SceneName: return "学校 · 校门";
                case "ShopMapScene": return "商店";
                case "LibraryMapScene": return "图书馆";
                case "ParkMapScene": return "公园";
                case "ClubRoomMapScene": return "社团活动室";
                case "StageHubMapScene": return "阶段地图";
                case "MainMenuScene": return "主菜单";
                default: return sceneName;
            }
        }

        private static string ResolveAllowedSceneName(string requestedSceneName)
        {
            if (!Application.isPlaying
                || requestedSceneName == StageHubSceneName
                || SceneManager.GetActiveScene().name == StageHubSceneName)
            {
                return requestedSceneName;
            }

            return StageHubSceneName;
        }
    }
}
