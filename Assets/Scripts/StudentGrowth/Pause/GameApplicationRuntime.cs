using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // Composition root on the existing persistent settings owner. Services outlive panel views.
    public sealed class GameApplicationRuntime : MonoBehaviour
    {
        public const string MainMenuPath="Assets/Scenes/StudentGrowth/MainMenuScene.unity";
        public const string HomePath="Assets/Scenes/StudentGrowth/Maps/HomeLivingRoomScene.unity";
        public const string BedroomPath="Assets/Scenes/StudentGrowth/Maps/HomeBedroomScene.unity";
        public GameSessionLifetime Lifetime { get; } = new GameSessionLifetime();
        public UnityGameSaveSource Source => source;
        public UnityGameFlowBackend Backend { get; private set; }
        public ApplicationRecoveryView Recovery { get; private set; }
        private static GameApplicationRuntime instance;
        public static string CurrentRuntimeSessionId => instance == null ? null : instance.Lifetime.RuntimeSessionId;
        public static bool OwnsPause => instance != null && instance.ownsPause;
        public static bool BlocksGameplayNavigation => instance != null && instance.Coordinator != null && instance.Coordinator.State != PauseMenuState.Gameplay;
        public static GameApplicationRuntime Instance
        {
            get
            {
                if (instance == null)
                {
                    var root = SettingsMenuController.Instance.gameObject;
                    instance = root.GetComponent<GameApplicationRuntime>();
                    if (instance == null) instance = root.AddComponent<GameApplicationRuntime>();
                }
                return instance;
            }
        }
        [SerializeField] private string newGameScenePath = BedroomPath;
        public PauseMenuCoordinator Coordinator { get; private set; }
        public SaveLoadService SaveService { get; private set; }
        public IGameFlowService FlowService { get; private set; }
        public MenuTextService TextService { get; private set; }
        public SaveLoadPanelView SaveView { get; private set; }
        public PauseMenuView PauseView { get; private set; }
        public string SaveDirectory { get; private set; }
        private SettingsMenuController settingsMenu;
        private SettingsService settings;
        private UnityGameSaveSource source;
        private SaveThumbnailService thumbnails;
        private SaveSlotRepository classicSlots, weekSlots;
        private string nextCampusName;
        public bool UsesCampusSlots { get; private set; }
        public SaveSlotSummary TitleLatest(bool week,out string notice)
        {
            var index=new SaveLoadService(week ? weekSlots : classicSlots,null,null,null);
            return index.Latest(out notice);
        }
        // Select the desired root only at the title, never inside a live session.
        public bool SelectCampusSlots(bool week)
        {
            if (Lifetime.IsActive || Backend==null || Backend.IsBusy || SaveService.IsBusy || SaveService.CommitUncertain ||
                Coordinator.State!=PauseMenuState.Title) return false;
            if (UsesCampusSlots!=week)
            {
                ReleaseThumbnails();
                var repo=week ? weekSlots : classicSlots;
                SaveService.UseRepository(repo); thumbnails=new SaveThumbnailService(repo); UsesCampusSlots=week;
            }
            nextCampusName=null;
            return true;
        }
        public bool CampusAutoUnavailable => weekSlots?.ReadSummary(new SaveSlotId(0)).IsEmpty==false;
        public bool CanStartCampusGame => weekSlots?.HasWritableEmptySlot()==true;
        public bool PrepareCampusGame(string input)
        {
            if(!CampusWeekIdentity.TryName(input,out var validated) || !CanStartCampusGame || !SelectCampusSlots(true)) return false;
            nextCampusName=validated; return true;
        }
        public void RequestCampusCheckpoint(GameSessionState state)
        {
            if(!UsesCampusSlots || !Lifetime.IsActive || Lifetime.Leaving || state==null ||
                !object.ReferenceEquals(state,UnityGameSaveSource.CurrentSession())) return;
            StartCoroutine(CaptureDay(Lifetime.RuntimeSessionId,state.timeActionState.currentDay));
        }
        private TimeActionController timeController;
        private bool ownsPause, showingSlots, autoSavePending;
        private float previousScale;
        private int panelSession;
        private SaveGameRecord pendingSnapshot;
        private string pendingSession;
        private int pendingDay;
        private string automaticNotice;
        private UnityEngine.UI.Text toast;
        /// <summary>存档反馈的提示栏容器（深色横条 + 亮色加粗文字）。控制显隐用它，不直接控制文字。</summary>
        private GameObject saveFeedbackPanel;
        private float toastUntil;
        private UnityEngine.UI.Text battleSaveNotice;
        private UnityEngine.UI.Button battleSaveRetry;
        private bool showSaveAfterBattle;

        // The ordinary toast is at the top of the hand. A live battle binds the same
        // receipt to its own header, including when the save finished on the map.
        internal static void BindBattleNotice(RectTransform header)
        {
            if (instance == null || instance.saveFeedbackPanel == null) return;
            var app = instance;
            app.battleSaveNotice = PrototypeUiKit.Label(header, "BattleSaveNotice", 1280, 90, 440, 34,
                "", 22, PrototypeUiKit.PaperHi, TextAnchor.MiddleCenter);
            app.battleSaveNotice.supportRichText = false;
            app.battleSaveRetry = PrototypeUiKit.WoodButton(header, "BattleSaveRetry", 1484, 146, 272, 48,
                "战后打开存档", 21, app.ToggleSaveAfterBattle);
            app.RenderAutoSaveFeedback();
        }

        private void ToggleSaveAfterBattle()
        {
            if (battleSaveNotice == null || string.IsNullOrEmpty(automaticNotice)) return;
            showSaveAfterBattle = !showSaveAfterBattle;
            RenderAutoSaveFeedback();
        }

        private void RenderAutoSaveFeedback()
        {
            bool failed = !string.IsNullOrEmpty(automaticNotice);
            bool visible = toastUntil > 0 && (Time.realtimeSinceStartup <= toastUntil || (failed && battleSaveNotice != null));
            saveFeedbackPanel.SetActive(visible && battleSaveNotice == null);
            if (battleSaveNotice == null)
            {
                if (visible) LayoutSaveFeedback();
                return;
            }

            battleSaveNotice.gameObject.SetActive(visible);
            battleSaveRetry.gameObject.SetActive(visible && failed && !SaveService.CommitUncertain);
            if (!visible) return;
            // On failure use the full-width gap between the header and the worksheet.
            // This row never spans the cards and does not capture clicks on the question.
            if (failed) MenuUi.Place(battleSaveNotice.rectTransform, 18, 143, 1450, 54);
            else MenuUi.Place(battleSaveNotice.rectTransform, 1280, 90, 440, 34);
            battleSaveNotice.alignment = failed ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            battleSaveNotice.color = failed ? new Color(1f, .80f, .54f) : PrototypeUiKit.PaperHi;
            battleSaveNotice.text = toast.text;
            battleSaveRetry.GetComponentInChildren<UnityEngine.UI.Text>(true).text =
                showSaveAfterBattle ? "已选战后打开 · 取消" : "战后打开存档";
        }

        private void LateUpdate()
        {
            if (saveFeedbackPanel == null || !saveFeedbackPanel.activeSelf) return;
            LayoutSaveFeedback();
        }

        private void LayoutSaveFeedback()
        {
            // Keep event confirmation rows clear. When input returns, use the empty lane under
            // the clock, not the bottom interaction prompt or the top-centre location banner.
            bool campus = UsesCampusSlots && Coordinator != null && Coordinator.State == PauseMenuState.Gameplay;
            bool menuOpen = UsesCampusSlots && Coordinator != null && (Coordinator.State == PauseMenuState.Paused
                || Coordinator.State == PauseMenuState.Save || Coordinator.State == PauseMenuState.Load
                || Coordinator.State == PauseMenuState.Busy || Coordinator.State == PauseMenuState.Settings);
            // Both receipts and failures stay visible in the 110-high margin above pause/save.
            // Never cover the final two slots, the back button or a confirmation action.
            bool aboveSheet = menuOpen || (campus && GameplayInputGate.IsBlocked);
            bool onMap = campus && !aboveSheet;
            var rect = (RectTransform)saveFeedbackPanel.transform;
            // 1280-wide map HUD -> 1920-wide feedback canvas: (24,104 + 8), width 240.
            var position = onMap ? new Vector2(36, -168)
                : aboveSheet ? new Vector2(635, -4) : new Vector2(460, -806);
            bool compact = onMap && string.IsNullOrEmpty(automaticNotice);
            var size = compact
                ? new Vector2(360, 64) : new Vector2(1000, 112); // Keep full multi-line warnings.
            if (rect.anchoredPosition == position && rect.sizeDelta == size) return;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = aboveSheet ? Vector3.one * .65f : Vector3.one;
            toast.fontStyle = compact ? FontStyle.Normal : FontStyle.Bold;
            toast.fontSize = compact ? 36 : 34;
        }

        private void UpdateAutoSaveFeedback()
        {
            if (battleSaveNotice == null && !ReferenceEquals(battleSaveNotice, null))
            {
                // The worksheet was destroyed. Return an unresolved warning to the map.
                battleSaveNotice = null;
                battleSaveRetry = null;
                if (toastUntil > 0 && !string.IsNullOrEmpty(automaticNotice))
                    toastUntil = Time.realtimeSinceStartup + 4f;
                RenderAutoSaveFeedback();
            }
            if (toastUntil > 0 && Time.realtimeSinceStartup > toastUntil
                && (battleSaveNotice == null || string.IsNullOrEmpty(automaticNotice)))
            {
                toastUntil = 0;
                RenderAutoSaveFeedback();
            }

            // Explicit request only. Opening slots never selects one or attempts a save.
            if (!showSaveAfterBattle || battleSaveNotice != null || !Lifetime.IsActive || Lifetime.Leaving
                || SaveService.IsBusy || settings.IsBusy || SceneTransitionManager.HasActiveTransition
                || GameplayInputGate.IsBlocked || UnityGameSaveSource.CurrentSession()?.BattleFlow.BlocksSave == true) return;
            if (Coordinator.State != PauseMenuState.Gameplay || settingsMenu.IsOpen) return;
            showSaveAfterBattle = false;
            if (SaveService.CommitUncertain || !Coordinator.OpenPause().Success) return;
            if (!Coordinator.OpenSave().Success) return;
            toastUntil = 0;
            RenderAutoSaveFeedback();
        }

        private void ClearSaveFeedback()
        {
            automaticNotice = null;
            showSaveAfterBattle = false;
            toastUntil = 0;
            if (saveFeedbackPanel != null) RenderAutoSaveFeedback();
        }

        private void PresentAutoSaveResult(SaveOperationResult result)
        {
            string notice = result.Success ? null : result.ErrorCode ?? "SAVE_WRITE_FAILED";
            if (notice == "SAVE_CAMPUS_AUTOMATIC_OTHER_RUN" && automaticNotice == notice) return;
            automaticNotice = notice;
            toast.text = result.Success ? "自动存档已完成" : TextService.Notice(notice);
            toastUntil = Time.realtimeSinceStartup + 4f;
            RenderAutoSaveFeedback();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetRuntimeInstance() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Ensure() { _ = Instance; }
        private void Awake()
        {
            if(instance!=null && instance!=this) { Destroy(this); return; }
            instance = this; settingsMenu = SettingsMenuController.Instance; settings = AudioSettingsController.Instance.Service;
            SaveDirectory = Path.Combine(Application.persistentDataPath,"Saves");
#if UNITY_EDITOR
            string marker = Path.Combine(Application.dataPath,"../Temp/SettingsPlayVerification.active");
            if (File.Exists(marker) && Guid.TryParseExact(File.ReadAllText(marker).Trim(),"N",out var id))
                SaveDirectory = Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/PausePlayTests",id.ToString("N")));
            else if (Application.isBatchMode) SaveDirectory = Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/PauseBatchTests",Guid.NewGuid().ToString("N")));
#endif
            if(BattleP3Smoke.Requested)SaveDirectory=Path.Combine(BattleP3Smoke.PlayerOutput,"Saves",Guid.NewGuid().ToString("N"));
            if(BattleP4Smoke.Requested)SaveDirectory=Path.Combine(BattleP4Smoke.PlayerOutput,"Saves",Guid.NewGuid().ToString("N"));
            var codec = new SaveGameCodec(SaveContentResolver.CreateRuntime());
            var repository = classicSlots = new SaveSlotRepository(SaveDirectory);
            weekSlots = new SaveSlotRepository(CampusWeekIdentity.SaveDirectory(SaveDirectory));
            source = new UnityGameSaveSource(codec);
            SaveService = new SaveLoadService(repository,codec,source.Capture,source.CaptureThumbnail);
            SaveService.Lifetime=Lifetime;
            SaveService.RecordAllowed=r=>r!=null && (CampusWeekIdentity.UsesNamedArchive(r.storyFlags)==UsesCampusSlots);
            SaveService.SaveBlockReason=()=>UnityGameSaveSource.CurrentSession()?.BattleFlow.BlocksSave==true?"SAVE_BATTLE_FLOW_BUSY":null;
            thumbnails = new SaveThumbnailService(repository);
            Backend = new UnityGameFlowBackend(source,this);
            FlowService = new GameFlowService(Backend,
                new PostLoadPipeline(new IPostLoadHandler[] { new AchievementSyncService(null,new AchievementRule[0]) }),
                () => settings.IsBusy || SceneTransitionManager.HasActiveTransition);
            Coordinator = new PauseMenuCoordinator(settings,SaveService,FlowService,() => SceneTransitionManager.HasActiveTransition,
                SetPaused,settingsMenu.Open,settingsMenu.Close,GameQuit.Request,StartNewGameAsync);
            Coordinator.ReturnToMenu=ReturnToMenuAsync;
            Coordinator.ProgressDirty=() => Lifetime.IsActive && Lifetime.IsDirty(source.Capture());
            Coordinator.PrepareLeave=() => Lifetime.Leaving=true;
            Coordinator.CancelLeave=() => Lifetime.Leaving=false;
            TextService = new MenuTextService();
            var font = GameUiStyle.ResolveTheme(null).ResolveFont();
            PauseView = PauseMenuView.Create(transform,font); PauseView.Bind(Coordinator,TextService);
            SaveView = SaveLoadPanelView.Create(PauseView.Root,font); SaveView.Bind(TextService);
            Recovery=ApplicationRecoveryView.Create(transform,font,this);
            var toastRoot=new GameObject("SaveFeedback",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler)); toastRoot.transform.SetParent(transform,false);
            toastRoot.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay; toastRoot.GetComponent<Canvas>().sortingOrder=11000;
            var toastScale=toastRoot.GetComponent<UnityEngine.UI.CanvasScaler>(); toastScale.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; toastScale.referenceResolution=new Vector2(1920,1080);
            // 存档反馈做成提示栏：原来是一行纯文字直接飘在画面上，无底无色块，
            // 在明亮地图里几乎看不见（用户反馈「自动存档要足够醒目」）。
            saveFeedbackPanel=new GameObject("SaveFeedbackPanel",typeof(RectTransform));
            var saveFeedbackRect=(RectTransform)saveFeedbackPanel.transform;
            saveFeedbackRect.SetParent(toastRoot.transform,false);
            MenuUi.Place(saveFeedbackRect,460,806,1000,112);

            var backdrop = MenuUi.Panel("Backdrop", saveFeedbackRect, new Color(0.09f,0.07f,0.05f,0.94f));
            backdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // 左侧亮色竖条：在深色地图背景上也有一眼能认出的锚点。
            var saveFeedbackAccent=new GameObject("Accent",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            var saveFeedbackAccentRect=(RectTransform)saveFeedbackAccent.transform;
            saveFeedbackAccentRect.SetParent(saveFeedbackRect,false);
            MenuUi.Place(saveFeedbackAccentRect,0,0,8,0);
            saveFeedbackAccentRect.anchorMin = Vector2.zero;
            saveFeedbackAccent.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            saveFeedbackAccent.GetComponent<UnityEngine.UI.Image>().color=new Color(0.96f,0.78f,0.35f,1f);

            toast=MenuUi.Label(saveFeedbackRect,font,0,0,0,0,34);
            toast.rectTransform.anchorMin = Vector2.zero;
            toast.rectTransform.anchorMax = Vector2.one;
            toast.fontStyle=FontStyle.Bold;
            toast.color=new Color(1f,0.96f,0.86f,1f);
            saveFeedbackPanel.SetActive(false);
            PauseView.ContinueRequested += ContinueGame;
            PauseView.SaveRequested += OpenSave; PauseView.LoadRequested += OpenLoad; PauseView.SettingsRequested += OpenSettings;
            PauseView.TitleRequested += RequestTitle; PauseView.QuitRequested += RequestQuit;
            PauseView.ConfirmRequested += Confirm; PauseView.CancelRequested += Back;
            SaveView.SlotSelected += SelectSlot; SaveView.BackRequested += Back; SaveView.PanelClosed += ReleaseThumbnails;
            Coordinator.StateChanged += OnStateChanged; settingsMenu.Closed += OnSettingsClosed; settings.StateChanged += RefreshLanguage;
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshLanguage(); Render(); StartCoroutine(BindDayEvents());
        }
        public void TogglePause()
        {
            if (CampusSchoolArrival.TrySkip()) return;
            if (settingsMenu.IsOpen && Coordinator.State != PauseMenuState.Settings) { settingsMenu.Close(); return; }
            if (Coordinator.State == PauseMenuState.Gameplay &&
                (CampusJournalModal.TryCloseActive() || SummerWorldMap.TryClose())) return;
            if (Coordinator.State == PauseMenuState.Gameplay && SceneManager.GetActiveScene().path==CampusYardLink.Yard &&
                PlayerManager.Instance.CurrentPlayer?.YardFloor?.StowNotice()==true) return;
            if (Coordinator.State == PauseMenuState.Gameplay) Coordinator.OpenPause(); else Coordinator.Back();
        }
        private void ContinueGame() => Coordinator.ContinueGame();
        private void OpenSave() => Coordinator.OpenSave();
        private void OpenLoad() => Coordinator.OpenLoad();
        private void OpenSettings() => Coordinator.OpenSettings();
        private void RequestTitle() => Coordinator.RequestConfirmation(PauseConfirmation.ReturnToTitle);
        private void RequestQuit() => Coordinator.RequestConfirmation(PauseConfirmation.Quit);
        private void Confirm() => StartCoroutine(Coordinator.ConfirmAsync());
        private void Back() => Coordinator.Back();
        private void SelectSlot(SaveSlotId slot) => Coordinator.SelectSlot(slot);
        private void OnSettingsClosed() => Coordinator.SettingsClosed();
        private void OnStateChanged(PauseMenuStateChangedEventArgs args) => Render();
        private void Render()
        {
            if (PauseView == null || SaveView == null) { ReleaseThumbnails(); return; }
            bool visible = Coordinator.State == PauseMenuState.Save || Coordinator.State == PauseMenuState.Load;
            if (visible)
            {
                SaveView.Show(Coordinator.Slots,Coordinator.State == PauseMenuState.Save,Coordinator.Notice ?? automaticNotice,
                    UsesCampusSlots ? Lifetime.RunId : null);
                if (!showingSlots && !Coordinator.IsTitleContext) { showingSlots = true; int token = ++panelSession; StartCoroutine(LoadThumbnails(token)); }
            }
            else { SaveView.gameObject.SetActive(false); showingSlots = false; }
            PauseView.Refresh();
        }
        private IEnumerator LoadThumbnails(int token)
        {
            foreach (var slot in Coordinator.Slots)
            {
                if (token != panelSession || SaveView == null) yield break;
                if (slot.IsEmpty) continue;
                yield return thumbnails.LoadAsync(slot.SlotId,r => { if (token == panelSession && SaveView != null) SaveView.SetThumbnail(slot.SlotId,r.Texture); });
            }
        }
        private void ReleaseThumbnails() { panelSession++; thumbnails?.ReleaseAllForPanelSession(); if (SaveView != null) SaveView.ClearThumbnails(); showingSlots = false; }
        private void RefreshLanguage() => TextService.SetLanguage(settings.Pending.LanguageCode);
        private void SetPaused(bool value)
        {
            if (value && !ownsPause) { previousScale = Time.timeScale; ownsPause = true; Time.timeScale = 0; GameplayInputGate.Acquire(this); settingsMenu.EnsureMenuInput(); }
            else if (!value && ownsPause) { ownsPause = false; Time.timeScale = previousScale; GameplayInputGate.Release(this,true); settingsMenu?.ReleaseMenuInput(); }
        }
        private void Update()
        {
            if (Coordinator == null) return;
            UpdateAutoSaveFeedback();
            if (Lifetime.IsActive && Coordinator.State == PauseMenuState.Gameplay && !settingsMenu.IsOpen && !GameplayInputGate.IsBlocked && Time.timeScale > 0)
                source.PlayedSeconds += Time.unscaledDeltaTime;
            if(autoSavePending && UnityGameSaveSource.CurrentSession()?.BattleFlow.BlocksSave==true)
            {autoSavePending=false;pendingSnapshot=null;StartCoroutine(CaptureDay(Lifetime.RuntimeSessionId,pendingDay));}
            if (autoSavePending && Lifetime.IsActive && !Lifetime.Leaving && Coordinator.State == PauseMenuState.Gameplay && !SaveService.IsBusy && !settings.IsBusy && !SceneTransitionManager.HasActiveTransition)
            { autoSavePending = false; StartCoroutine(SaveService.SaveSnapshotAsync(pendingSnapshot,pendingSession,PresentAutoSaveResult)); }
        }
        private void OnSceneLoaded(Scene scene,LoadSceneMode mode)
        {
            SetMainMenuVisible(scene.path == MainMenuPath);
            PlayBgmForScene(scene.path);
            StartCoroutine(BindDayEvents());
        }

        /// <summary>
        /// 主菜单是挂在持久根下的（DDOL），开始游戏后场景虽然切走，它仍会绘制全屏背景，
        /// 把卧室世界整个盖住。进入非菜单场景时隐藏主菜单根，回标题时再恢复。
        /// </summary>
        private static void SetMainMenuVisible(bool visible)
        {
            MainMenuView[] views = Resources.FindObjectsOfTypeAll<MainMenuView>();
            for (int i = 0; i < views.Length; i++)
            {
                MainMenuView view = views[i];
                if (view == null)
                {
                    continue;
                }

                GameObject root = view.gameObject;
                if (root != null && root.scene.IsValid() && root.scene.name == "DontDestroyOnLoad")
                {
                    root.SetActive(visible);
                }
            }
        }

        /// <summary>
        /// 按场景切 BGM。
        ///
        /// 目前项目里**一个 BGM 素材都没有**（61 个音频全是 SFX），所以这条链路现在不发声。
        /// 提前接好是为了素材就位后不用再改代码：把文件放到
        /// Assets/Resources/Audio/BGM/{menu,map,battle}.ogg 就会自动播放。
        /// BgmPlayer.Play 在资源缺失时静默返回，不会刷错误日志。
        /// </summary>
        private static void PlayBgmForScene(string scenePath)
        {
            if(string.IsNullOrEmpty(scenePath)) return;

            string clip;
            if(scenePath.IndexOf("MainMenu",StringComparison.OrdinalIgnoreCase)>=0) clip="menu";
            else if(scenePath.IndexOf("Battle",StringComparison.OrdinalIgnoreCase)>=0) clip="battle";
            else if(scenePath.IndexOf("/Maps/",StringComparison.OrdinalIgnoreCase)>=0) clip="map";
            else return;

            BgmPlayer.Play(clip);
        }
        private IEnumerator BindDayEvents()
        {
            if (timeController != null) timeController.DayStarted -= OnDayStarted;
            yield return null;
            if (timeController != null) timeController.DayStarted -= OnDayStarted;
            timeController = UnityEngine.Object.FindAnyObjectByType<TimeActionController>();
            if(SceneManager.GetActiveScene().path==MainMenuPath) { Coordinator.EnterTitle(); settingsMenu.EnsureMenuInput(); yield break; }
            if(!Backend.IsBusy && !Lifetime.IsActive && UnityGameSaveSource.CurrentSession()!=null) BindSession(UnityGameSaveSource.CurrentSession());
            if (timeController != null) timeController.DayStarted += OnDayStarted;
        }
        private void OnDayStarted(int day)
        {
            if(!Lifetime.IsActive || Lifetime.Leaving || pendingDay==day) return;
            pendingDay=day; string token=Lifetime.RuntimeSessionId;
            StartCoroutine(CaptureDay(token,day));
        }
        private IEnumerator CaptureDay(string token,int day)
        {
            // DayStarted occurs inside Sleep; capture only after the synchronous activity finishes.
            yield return null;
            if(!Lifetime.Matches(token)) yield break;
            while(Lifetime.Matches(token) && UnityGameSaveSource.CurrentSession()?.BattleFlow.BlocksSave==true)yield return null;
            if(!Lifetime.Matches(token))yield break;
            try { pendingSnapshot=source.Capture(); pendingSession=token; autoSavePending=true; }
            catch(Exception ex) { Coordinator.SetNotice(ex.Message); }
        }
        public void BindSession(GameSessionState state)
        {
            GameBootstrapper.SharedSession?.BattleFlow.CancelSession();
            autoSavePending=false;pendingSnapshot=null;pendingSession=null;
            GameBootstrapper.SetSharedSession(state);
            if(string.IsNullOrEmpty(state.runId)) state.runId=Guid.NewGuid().ToString("N");
            Lifetime.Begin(state.runId); pendingDay=0; ClearSaveFeedback();
            var player=UnityEngine.Object.FindAnyObjectByType<RpgPlayerController>();
            var sprite=player==null ? null : player.GetComponentInChildren<SpriteRenderer>();
            if(sprite?.sprite!=null) Lifetime.PixelSize=1.0/sprite.sprite.pixelsPerUnit;
        }
        public CommandResult EndSession(string expected)
        {
            GameFlowDiagnostics.Trace("Application.EndSession begin");
            if(SaveService.IsBusy || SaveService.CommitUncertain) return new CommandResult(false,"SAVE_COMMIT_UNCERTAIN");
            if(!Lifetime.IsActive) return Lifetime.End(expected);
            if(!Lifetime.Matches(expected)) return new CommandResult(false,"FLOW_SESSION_EXPIRED");
            UnityGameSaveSource.CurrentSession()?.BattleFlow.CancelSession();
            autoSavePending=false; pendingSnapshot=null; pendingSession=null;
            ClearSaveFeedback();
            if(timeController!=null) timeController.DayStarted-=OnDayStarted; timeController=null;
            PlayerManager.Instance.EndSession(); GameBootstrapper.ClearSharedSession(); source.PlayedSeconds=0;
            GameFlowDiagnostics.Trace("Application.EndSession complete");
            return Lifetime.End(expected);
        }
        public IEnumerator ReturnToMenuAsync()
        { CommandResult result=null; yield return Backend.ReturnToMenuAsync(r=>result=r); if(result?.Success!=true) throw new InvalidOperationException(result?.ErrorCode ?? "FLOW_MENU_FAILED"); }
        private IEnumerator StartNewGameAsync()
        {
            if(UsesCampusSlots)
            {
                string name=nextCampusName; nextCampusName=null;
                OpeningCutsceneState.RequestSummer(name);
            }
            else OpeningCutsceneState.Request();
            // Continue/load selects the stored scene in RestoreAsync, never this new-game branch.
            var startScene = UsesCampusSlots ? SummerHomeOpening.ScenePath : newGameScenePath;
            CommandResult result=null; yield return Backend.StartNewAsync(startScene,r=>result=r);
            if(result?.Success!=true)
            {
                OpeningCutsceneState.Clear();
                throw new InvalidOperationException(result?.ErrorCode ?? "FLOW_NEW_GAME_FAILED");
            }
        }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (timeController != null) timeController.DayStarted -= OnDayStarted;
            if (settings != null) settings.StateChanged -= RefreshLanguage;
            if (settingsMenu != null) settingsMenu.Closed -= OnSettingsClosed;
            if (Coordinator != null) Coordinator.StateChanged -= OnStateChanged;
            if (PauseView != null)
            {
                PauseView.ContinueRequested -= ContinueGame; PauseView.SaveRequested -= OpenSave;
                PauseView.LoadRequested -= OpenLoad; PauseView.SettingsRequested -= OpenSettings;
                PauseView.TitleRequested -= RequestTitle; PauseView.QuitRequested -= RequestQuit;
                PauseView.ConfirmRequested -= Confirm; PauseView.CancelRequested -= Back;
            }
            if (SaveView != null)
            { SaveView.SlotSelected -= SelectSlot; SaveView.BackRequested -= Back; SaveView.PanelClosed -= ReleaseThumbnails; }
            ReleaseThumbnails(); SetPaused(false);
            if (instance == this) instance = null;
        }
    }
}

