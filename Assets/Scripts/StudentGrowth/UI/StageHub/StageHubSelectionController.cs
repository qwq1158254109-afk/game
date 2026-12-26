using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StudentGrowth
{
    [DefaultExecutionOrder(120)]
    [DisallowMultipleComponent]
    public sealed class StageHubSelectionController : MonoBehaviour
    {
        public StageHubMapSceneController hubController;
        public FullscreenMapSceneController runtimeSceneController;
        public MapInteractionController interactionController;
        public LocationSceneRouter locationSceneRouter;
        public GameSessionState sessionState;
        public StageHubLocationNodeView[] nodes = new StageHubLocationNodeView[0];
        public StageHubLocationInfoView locationInfoView;
        public Text energyText;
        public Text pressureText;
        public Text moodText;
        public Text moneyText;
        public Image energyFill;
        public Image pressureFill;
        public Image moodFill;
        public Text residentsText;
        public Text eventsText;
        private RectTransform stageTimeCard;
        private Text stageTimeBadge;
        private Text stageTimeDate;
        private Text stageTimeActions;
        [Tooltip("是否允许玩家从阶段地图再次进入当前所在地点。")]
        public bool allowRepeatEnterCurrentLocation = true;
        public float refreshInterval = 0.2f;

        public StageHubLocationNodeView SelectedNode => selectedNode;

        private readonly StageMapLocationAvailabilityService availabilityService = new StageMapLocationAvailabilityService();
        private readonly Dictionary<string, MapLocationPortal> portalsById = new Dictionary<string, MapLocationPortal>();
        private StageHubLocationNodeView selectedNode;
        private StageHubLocationNodeView hoveredNode;
        private float nextRefreshTime;
        private bool initialized;
        private bool ownsGate;
        private StageMapLocationEntry[] travelEntries;
        private SummerTravelAtlas travelAtlas;
        private System.Action<string> travel;
        private GameObject previousFocus;
        internal bool IsTravelOverlay => travelEntries != null;
        internal bool CanUseKeyboard => initialized && (IsTravelOverlay ?
            !GameplayInputGate.IsHeldByOthers(this) : !GameplayInputGate.IsBlocked);

        internal void OpenTravel(GameSessionState liveState, StageMapLocationEntry[] entries, System.Action<string> onTravel)
        {
            sessionState = liveState;
            travelEntries = entries;
            travel = onTravel;
            allowRepeatEnterCurrentLocation = false;
            refreshInterval = 0f; // no live state changes under this modal
            previousFocus = EventSystem.current?.currentSelectedGameObject;
            AcquireGate();
            Initialize();
        }

        internal void CloseTravel(bool consumeFrame)
        {
            if (!IsTravelOverlay || !initialized) return;
            initialized = false;
            ReleaseGate(consumeFrame);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousFocus && previousFocus.activeInHierarchy ? previousFocus : null);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (IsTravelOverlay) ReleaseGate();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ReleaseGate();
        }

        /// <summary>
        /// 场景加载完成就解锁。Acquire 只发生在「确认进入地点」之后，
        /// 那一刻已经在切场景了，新场景一加载就该恢复移动。
        /// 这是兜底：万一本对象没有走 OnDestroy（例如被直接销毁），
        /// 闸门也不会跨场景残留把角色永久锁死。
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ReleaseGate();
        }

        private void AcquireGate()
        {
            if (ownsGate)
            {
                return;
            }

            ownsGate = true;
            GameplayInputGate.Acquire(this);
        }

        private void ReleaseGate(bool consumeFrame = true)
        {
            if (!ownsGate)
            {
                return;
            }

            ownsGate = false;
            // consumeCurrentFrame：确认的那一帧不要被当成移动输入带进新场景。
            GameplayInputGate.Release(this, consumeFrame);
        }

        private void Start()
        {
            Initialize();
        }

        private void Update()
        {
            if (!initialized || refreshInterval <= 0f || Time.unscaledTime < nextRefreshTime)
            {
                return;
            }

            nextRefreshTime = Time.unscaledTime + refreshInterval;
            RefreshStatusAndAvailability();
        }

        public void Initialize()
        {
            if (initialized) return;
            if (!IsTravelOverlay) ResolveRuntimeReferences();
            StageHubPixelSkin.Apply(transform);
            // 左下旧状态框、左上旧时间卡（亮黄太阳+深色底）都换成纸卡体系。
            HideLegacyLayers();
            if (IsTravelOverlay) PrepareTravelSurface();
            else
            {
                BuildStageTimeCard();
                CollectPortals();
                hubController?.RefreshPortals();
            }
            BindNodes();
            ConfigureNavigation();
            WireConfirmButton();

            initialized = true;
            SelectDefaultNode();
            RefreshStatusAndAvailability();
        }

        private void PrepareTravelSurface()
        {
            foreach (string layer in new[] { "Layer_00_Background", "Layer_01_MapRoutes", "Layer_02_LocationNodes",
                "Layer_03_SelectionFX", "Layer_06_RightLocationInfo", "Layer_07_RightResidentsEvents",
                "Layer_08_BottomControlHint", "Layer_09_OverlayFrame" })
                HideLayer(layer);
            GetComponent<Canvas>().sortingOrder = 180;
            travelAtlas = new SummerTravelAtlas(this);
            nodes = travelAtlas.BuildNodes(nodes, travelEntries);
            locationInfoView = travelAtlas.BuildDetails();
        }

        private void HideLegacyLayers()
        {
            HideLayer("Layer_05_BottomLeftPlayerStatus");
            HideLayer("Layer_04_TopLeftTimeInfo");
        }

        private void HideLayer(string layerName)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == layerName)
                {
                    children[i].gameObject.SetActive(false);
                    return;
                }
            }
        }

        /// <summary>顶替旧时间卡的纸色卡：时段徽章 + 日期 + 剩余行动。</summary>
        private void BuildStageTimeCard()
        {
            RectTransform parent = transform as RectTransform;
            if (parent == null)
            {
                return;
            }

            stageTimeCard = PrototypeUiKit.Place(parent, "StageTimeCard", 24f, 24f, 420f, 112f);
            Image background = PrototypeUiKit.Fill(stageTimeCard, PrototypeUiKit.WoodDark, false);
            PrototypeUiKit.AddOutline(stageTimeCard, PrototypeUiKit.Gold, 1f);

            RectTransform badge = PrototypeUiKit.Solid(stageTimeCard, "Badge", 12f, 20f, 64f, 64f, PrototypeUiKit.PaperHi).rectTransform;
            PrototypeUiKit.AddOutline(badge, PrototypeUiKit.Deep, 1f);
            stageTimeBadge = PrototypeUiKit.Label(badge, "BadgeText", 0f, 0f, 64f, 64f,
                "晨", 30, PrototypeUiKit.Ink, TextAnchor.MiddleCenter);

            stageTimeDate = PrototypeUiKit.Label(stageTimeCard, "Date", 90f, 18f, 300f, 32f,
                "第 1 天 · 早晨", 24, PrototypeUiKit.PaperHi, TextAnchor.MiddleLeft);
            stageTimeActions = PrototypeUiKit.Label(stageTimeCard, "Actions", 90f, 56f, 300f, 26f,
                "剩余行动 3", 16, PrototypeUiKit.Tan, TextAnchor.MiddleLeft);
        }

        private void RefreshStageTimeCard()
        {
            if (stageTimeCard == null)
            {
                return;
            }

            TimeActionState time = sessionState == null ? null : sessionState.timeActionState;
            if (time == null)
            {
                SetText(stageTimeBadge, "晨");
                SetText(stageTimeDate, "第 1 天 · 早晨");
                SetText(stageTimeActions, "剩余行动 -");
                return;
            }

            SetText(stageTimeBadge, PeriodBadge(time.currentPeriod));
            if (IsTravelOverlay)
            {
                SetText(stageTimeDate, SummerStory.TimeLabel(sessionState));
                SetText(stageTimeActions, "看地图不耗时间");
                return;
            }
            if (TaskBoardService.SchoolStart(sessionState))
            {
                SetText(stageTimeDate, CampusWeekV2.TermWeekday(sessionState) + " · " + CampusWeekV2.PhaseName(sessionState));
                SetText(stageTimeActions, CampusWeekSocial.DueNow(sessionState) ? "阿禾在教室等你 · 赶路不耗时"
                    : CampusWeekV2.IsFreeBlock(sessionState) ? "自由安排 · 换地点不耗时"
                    : CampusWeekV2.IsRecapDue(sessionState) ? "回家写周记" : time.currentPeriod == TimePeriod.Night ? "回家休息"
                    : CampusWeekV2.IsExamDue(sessionState) ? "到教室参加" + CampusWeekV2.PhaseName(sessionState) : "到教室上课");
                return;
            }
            SetText(stageTimeDate, "第 " + time.currentDay + " 天 · " + TimeActionRules.GetPeriodDisplayName(time.currentPeriod));
            SetText(stageTimeActions, "剩余行动 " + time.RemainingDailyActionPoints);
        }

        private static string PeriodBadge(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.Afternoon: return "午";
                case TimePeriod.Evening: return "夕";
                case TimePeriod.Night: return "夜";
                default: return "晨";
            }
        }

        public void HandleNodeClick(StageHubLocationNodeView node)
        {
            if (node == null)
            {
                return;
            }

            if (selectedNode == node)
            {
                ConfirmSelected();
                return;
            }

            SelectNode(node);
        }

        public void SetHoveredNode(StageHubLocationNodeView node)
        {
            hoveredNode = node;
            RefreshNodeVisuals();
        }

        public void SelectNode(StageHubLocationNodeView node)
        {
            if (node == null)
            {
                return;
            }

            selectedNode = node;
            locationInfoView?.SetResultMessage(string.Empty);
            RefreshNodeVisuals();
            RefreshLocationInfo();

            if (EventSystem.current != null && node.hitArea != null)
            {
                EventSystem.current.SetSelectedGameObject(node.hitArea.gameObject);
            }
        }

        public void MoveSelection(Vector2Int direction)
        {
            if (nodes == null || nodes.Length == 0)
            {
                return;
            }

            if (IsTravelOverlay)
            {
                SelectAdjacentTravelNode(direction);
                return;
            }

            int currentIndex = FindNodeIndex(selectedNode);
            if (currentIndex < 0)
            {
                SelectDefaultNode();
                return;
            }

            int row = currentIndex / 3;
            int column = currentIndex % 3;
            column = Mathf.Clamp(column + direction.x, 0, 2);
            row = Mathf.Clamp(row - direction.y, 0, 1);
            int nextIndex = Mathf.Clamp(row * 3 + column, 0, nodes.Length - 1);
            SelectNode(nodes[nextIndex]);
        }

        private void SelectAdjacentTravelNode(Vector2Int direction)
        {
            if (direction == Vector2Int.zero) return;
            if (!selectedNode) { SelectDefaultNode(); return; }
            StageHubLocationNodeView choice = null;
            float best = float.PositiveInfinity;
            Vector2 here = selectedNode.transform.position, forward = direction;
            foreach (var node in nodes)
            {
                if (!node || node == selectedNode || !node.gameObject.activeInHierarchy) continue;
                Vector2 delta = (Vector2)node.transform.position - here;
                float projected = Vector2.Dot(delta, forward);
                if (projected <= 1f) continue;
                float score = projected + 2f * Mathf.Abs(delta.x * forward.y - delta.y * forward.x);
                if (score >= best) continue;
                best = score;
                choice = node;
            }
            if (choice) SelectNode(choice);
        }

        public void ConfirmSelected()
        {
            if (selectedNode == null || (IsTravelOverlay && !CanUseKeyboard))
            {
                return;
            }

            if (!CanConfirmSelectedNode())
            {
                locationInfoView?.SetResultMessage(IsSelectedCurrentLocation()
                    ? "你已经在这个地点。"
                    : GetSelectedReason());
                return;
            }

            if (IsTravelOverlay)
            {
                travel?.Invoke(selectedNode.locationId);
                return;
            }

            ResolveRuntimeReferences();
            MapInteractionPoint point = selectedNode.Portal == null
                ? null
                : selectedNode.Portal.GetComponent<MapInteractionPoint>();
            if (interactionController == null || point == null)
            {
                locationInfoView?.SetResultMessage("地点入口尚未完成运行时绑定。");
                return;
            }

            // 先起守护（协程同步跑到第一个 yield，Acquire 当场生效），再执行交互。
            // 顺序反了的话，同步切场景会让协程来不及登记，过场照样能走。
            StartCoroutine(GuardUntilSceneChanges());

            LocationActionExecutionResult result = interactionController.TryInteract(point);
            if (result != null && !result.success)
            {
                locationInfoView?.SetResultMessage(result.message);
                // 交互失败 = 不会切场景，立刻解锁，别让玩家干等 1.5 秒。
                ReleaseGate();
            }
        }

        /// <summary>
        /// 锁住输入直到场景真的换了。
        /// 必须带超时：TryInteract 返回 success 不等于一定会 LoadScene
        /// （显示模式被拦、路由提前 return 等分支都会返回成功但不切场景），
        /// 无脑 Acquire 就会把角色永久锁死——比原来的「过场能走」严重得多。
        /// </summary>
        private System.Collections.IEnumerator GuardUntilSceneChanges()
        {
            AcquireGate();
            string sceneBefore = SceneManager.GetActiveScene().name;
            float deadline = Time.unscaledTime + 1.5f;
            while (Time.unscaledTime < deadline)
            {
                if (SceneManager.GetActiveScene().name != sceneBefore)
                {
                    // 已经换了场景，剩下的交给 OnSceneLoaded 释放。
                    yield break;
                }

                yield return null;
            }

            ReleaseGate();
        }

        public void Back()
        {
            if (IsTravelOverlay)
            {
                CloseTravel(true);
                return;
            }
            ResolveRuntimeReferences();
            // 先起守护（协程会在 StartCoroutine 里同步跑到第一个 yield，Acquire 当场生效），
            // 再触发路由——顺序反了的话，同步切场景会让协程来不及登记。
            StartCoroutine(GuardUntilSceneChanges());

            if (runtimeSceneController != null)
            {
                runtimeSceneController.ReturnToStageMap();
            }
            else
            {
                locationSceneRouter?.ReturnToStageMap();
            }
        }

        public bool IsCurrentLocation(string locationId)
        {
            string currentLocationId = sessionState == null || sessionState.locationState == null
                ? string.Empty
                : sessionState.locationState.currentLocationId;
            return !string.IsNullOrEmpty(locationId)
                && !string.IsNullOrEmpty(currentLocationId)
                && locationId == currentLocationId;
        }

        private void ResolveRuntimeReferences()
        {
            if (hubController == null)
            {
                hubController = FindAnyObjectByType<StageHubMapSceneController>();
            }

            if (runtimeSceneController == null)
            {
                runtimeSceneController = FindAnyObjectByType<FullscreenMapSceneController>();
            }

            if (interactionController == null)
            {
                interactionController = FindAnyObjectByType<MapInteractionController>();
            }

            if (locationSceneRouter == null && runtimeSceneController != null)
            {
                locationSceneRouter = runtimeSceneController.locationSceneRouter;
            }

            if (locationSceneRouter == null)
            {
                locationSceneRouter = FindAnyObjectByType<LocationSceneRouter>();
            }

            if (sessionState == null && runtimeSceneController != null)
            {
                sessionState = runtimeSceneController.sessionState;
            }

            if (sessionState == null && hubController != null)
            {
                sessionState = hubController.sessionState;
            }
        }

        private void CollectPortals()
        {
            portalsById.Clear();
            MapLocationPortal[] portals = FindObjectsByType<MapLocationPortal>(FindObjectsInactive.Include);
            for (int i = 0; i < portals.Length; i++)
            {
                MapLocationPortal portal = portals[i];
                if (portal != null && !string.IsNullOrEmpty(portal.locationId))
                {
                    portalsById[portal.locationId] = portal;
                }
            }
        }

        private void BindNodes()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node == null || IsTravelOverlay && !node.gameObject.activeSelf)
                {
                    continue;
                }

                portalsById.TryGetValue(node.locationId, out MapLocationPortal portal);
                StageMapLocationEntry entry = FindEntry(node.locationId);
                StageMapLocationStatus status = IsTravelOverlay ? entry.defaultStatus :
                    portal == null ? StageMapLocationStatus.Disabled : portal.CurrentStatus;
                node.Bind(this, portal, entry, status);
            }
        }

        private void ConfigureNavigation()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                Button button = nodes[i] == null ? null : nodes[i].hitArea;
                if (button == null)
                {
                    continue;
                }

                if (IsTravelOverlay)
                {
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    continue;
                }

                int row = i / 3;
                int column = i % 3;
                Navigation navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = GetButton(row, Mathf.Max(0, column - 1)),
                    selectOnRight = GetButton(row, Mathf.Min(2, column + 1)),
                    selectOnUp = GetButton(Mathf.Max(0, row - 1), column),
                    selectOnDown = GetButton(Mathf.Min(1, row + 1), column)
                };
                button.navigation = navigation;
            }
        }

        private void WireConfirmButton()
        {
            if (locationInfoView == null || locationInfoView.confirmButton == null)
            {
                return;
            }

            locationInfoView.confirmButton.onClick.RemoveListener(ConfirmSelected);
            locationInfoView.confirmButton.onClick.AddListener(ConfirmSelected);
        }

        private void SelectDefaultNode()
        {
            StageHubLocationNodeView fallback = null;
            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (!IsTravelOverlay || node.gameObject.activeSelf) fallback ??= node;
            }

            // 光标默认落在角色当前所在地点；找不到（例如尚未进入过任何地点）再退回
            // 第一个可进入的地点。原实现只挑「第一个可确认节点」，光标总是停在家里。
            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node != null && (!IsTravelOverlay || node.gameObject.activeSelf) && IsCurrentLocation(node.locationId))
                {
                    SelectNode(node);
                    return;
                }
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node != null && (!IsTravelOverlay || node.gameObject.activeSelf) && node.CanConfirm)
                {
                    SelectNode(node);
                    return;
                }
            }

            SelectNode(fallback);
        }

        private void RefreshStatusAndAvailability()
        {
            if (!IsTravelOverlay)
            {
                ResolveRuntimeReferences();
                hubController?.RefreshPortals();
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                StageMapLocationEntry entry = FindEntry(node.locationId);
                if (IsTravelOverlay && entry == null) continue;
                StageMapLocationStatus status = IsTravelOverlay ? entry.defaultStatus :
                    node.Portal == null ? StageMapLocationStatus.Disabled : node.Portal.CurrentStatus;
                node.SetStatus(entry, status);
            }

            StageState stageState = sessionState == null ? null : sessionState.stageState;
            StageData stage = stageState == null ? null : stageState.currentStage;
            PlayerState player = sessionState == null ? null : sessionState.playerState;

            SetText(energyText, player == null ? "精力 -" : "精力 " + player.energy + "/" + player.maxEnergy);
            SetText(pressureText, player == null ? "压力 -" : "压力 " + player.pressure);
            SetText(moodText, player == null ? "心情 -" : "心情 " + player.mood);
            SetText(moneyText, player == null ? "金币 -" : "金币 " + player.money);
            RefreshStageTimeCard();
            SetFill(energyFill, player == null || player.maxEnergy <= 0 ? 0f : (float)player.energy / player.maxEnergy);
            SetFill(pressureFill, player == null ? 0f : player.pressure / 100f);
            SetFill(moodFill, player == null ? 0f : player.mood / 100f);
            SetText(residentsText, "居民：暂无可用信息");
            SetText(eventsText, "事件：暂无额外事件");

            RefreshNodeVisuals();
            RefreshLocationInfo();
        }

        private void RefreshLocationInfo()
        {
            if (locationInfoView == null || selectedNode == null)
            {
                return;
            }

            StageMapLocationEntry entry = FindEntry(selectedNode.locationId);
            string reason = availabilityService.ResolveReason(entry, selectedNode.CurrentStatus);
            locationInfoView.Refresh(
                selectedNode.Portal,
                entry,
                selectedNode.CurrentStatus,
                selectedNode.nodeSprite == null ? null : selectedNode.nodeSprite.sprite,
                reason,
                IsSelectedCurrentLocation(),
                allowRepeatEnterCurrentLocation);
            if (travelAtlas != null && locationInfoView.statusBadgeText)
            {
                locationInfoView.statusBadgeText.color = selectedNode.CanConfirm ? PrototypeUiKit.Ink : PrototypeUiKit.Red;
                if (CanConfirmSelectedNode() && selectedNode.locationId != CampusSchoolWalk.SchoolId)
                    SetText(locationInfoView.confirmButtonText, "前往");
            }
        }

        private bool CanConfirmSelectedNode()
        {
            return selectedNode != null
                && selectedNode.CanConfirm
                && (allowRepeatEnterCurrentLocation || !IsSelectedCurrentLocation());
        }

        private bool IsSelectedCurrentLocation()
        {
            return selectedNode != null && IsCurrentLocation(selectedNode.locationId);
        }

        private void RefreshNodeVisuals()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                StageHubLocationNodeView node = nodes[i];
                if (node != null)
                {
                    node.SetSelected(node == selectedNode);
                }
            }
            travelAtlas?.UpdateRoute(sessionState?.locationState?.currentLocationId, selectedNode, CanConfirmSelectedNode());
        }

        private StageMapLocationEntry FindEntry(string locationId)
        {
            if (IsTravelOverlay) return System.Array.Find(travelEntries, e => e.locationId == locationId);
            if (hubController == null || hubController.stageMapData == null || hubController.stageMapData.locations == null)
            {
                return null;
            }

            for (int i = 0; i < hubController.stageMapData.locations.Count; i++)
            {
                StageMapLocationEntry entry = hubController.stageMapData.locations[i];
                if (entry != null && entry.locationId == locationId)
                {
                    return entry;
                }
            }

            return null;
        }

        private string GetSelectedReason()
        {
            if (selectedNode == null)
            {
                return "没有可选择的地点。";
            }

            return availabilityService.ResolveReason(FindEntry(selectedNode.locationId), selectedNode.CurrentStatus);
        }

        private Button GetButton(int row, int column)
        {
            int index = row * 3 + column;
            return index >= 0 && index < nodes.Length && nodes[index] != null ? nodes[index].hitArea : null;
        }

        private int FindNodeIndex(StageHubLocationNodeView node)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == node)
                {
                    return i;
                }
            }

            return -1;
        }

        private static string GetDisplayName(StageHubLocationNodeView node)
        {
            if (node.Entry != null && !string.IsNullOrEmpty(node.Entry.displayName))
            {
                return node.Entry.displayName;
            }

            return node.Portal != null ? node.Portal.displayName : node.fallbackDisplayName;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }

        private static void SetFill(Image target, float value)
        {
            if (target != null)
            {
                target.fillAmount = Mathf.Clamp01(value);
            }
        }
    }
}
