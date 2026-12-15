using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace StudentGrowth
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MainMenuView view;
        private GameApplicationRuntime app;
        private SaveSlotSummary latest;
        public bool IsReady => view!=null && app!=null && app.Coordinator!=null;
        private void Start()
        {
            GameFlowDiagnostics.Trace("MainMenu.Start begin");
            app=GameApplicationRuntime.Instance;
            if(view==null) view=GetComponentInChildren<MainMenuView>();
            if(view==null) return;
            view.WeekMenuRequested+=OpenWeek; view.WeekStartRequested+=StartWeek;
            view.WeekContinueRequested+=ContinueWeek; view.WeekLoadRequested+=OpenWeekLoad; view.WeekBackRequested+=CloseWeek;
            view.StartRequested+=StartGame; view.ContinueRequested+=ContinueSaved;
            view.LoadRequested+=OpenLoad; view.SettingsRequested+=OpenSettings; view.QuitRequested+=Quit;
            view.CoverContinueRequested+=ContinueLatest;
            if(app==null || app.Coordinator==null)
            {
                // 启动链断在中途（常见原因：SaveContentCatalog 里有已删除资产的条目，
                // 导致 GameApplicationRuntime.Awake 抛异常、Coordinator 没建起来）。
                // 这里必须停住并说清楚，否则每次点按钮都是一条 NRE，看不出病因。
                Debug.LogError("MainMenu: 启动链未就绪（GameApplicationRuntime.Coordinator 为空），开始/继续/读取均不可用。先查 SaveContentCatalog 是否有已删除资产的条目。");
                return;
            }
            app.Coordinator.StateChanged+=Changed;
            app.Coordinator.EnterTitle(); SettingsMenuController.Instance.EnsureMenuInput();
            GameFlowDiagnostics.Trace("MainMenu.Start complete");
            StartCoroutine(Scan());
        }
        private IEnumerator Scan()
        {
            yield return null;
            latest=app.TitleLatest(false,out string notice);
            view.SetSummary(latest,notice,app.TextService);
            view.SetCoverContinue(latest != null || app.TitleLatest(true, out _) != null);
        }
        private void StartGame() { if(!IsReady || app.Coordinator.State!=PauseMenuState.Title || app.Backend.IsBusy) return; if(!app.SelectCampusSlots(false)) return; StartPrepared(); }
        private void StartPrepared() { app.Coordinator.BeginNewGame(); app.StartCoroutine(app.Coordinator.ConfirmAsync()); }
        private void OpenWeek()
        {
            if(!IsReady || !app.SelectCampusSlots(true)) return;
            var w=app.TitleLatest(true,out string note); view.ShowWeek(w,note,app.CanStartCampusGame,app.CampusAutoUnavailable);
        }
        private void StartWeek(string name)
        {
            if(!IsReady) return;
            if(!app.PrepareCampusGame(name)) { OpenWeek(); return; }
            view.HideWeek(); StartPrepared();
        }
        private void ContinueWeek()
        {
            if(!IsReady || !app.SelectCampusSlots(true)) return;
            var slot=app.TitleLatest(true,out _); if(slot==null) return;
            view.HideWeek(); ContinueSlot(slot);
        }
        private void OpenWeekLoad()
        {
            if(!IsReady || !app.SelectCampusSlots(true)) return;
            view.HideWeek(); app.Coordinator.OpenLoad();
        }
        private void CloseWeek()
        {
            if(IsReady) app.SelectCampusSlots(false);
            view.HideWeek();
        }
        private void ContinueLatest()
        {
            if (!IsReady || app.Coordinator.State != PauseMenuState.Title) return;
            var campus = app.TitleLatest(true, out _);
            var classic = app.TitleLatest(false, out _);
            bool useCampus = campus != null && (classic == null || SaveTime(campus) >= SaveTime(classic));
            var slot = useCampus ? campus : classic;
            view.SetCoverContinue(slot != null);
            if (slot != null && app.SelectCampusSlots(useCampus)) ContinueSlot(slot);
        }
        private static DateTimeOffset SaveTime(SaveSlotSummary summary) =>
            DateTimeOffset.TryParse(summary.SavedAtUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal, out var stamp) ? stamp : DateTimeOffset.MinValue;
        private void ContinueSaved() {
            if(!IsReady || !app.SelectCampusSlots(false)) return; ContinueSlot(latest);
        }
        private void ContinueSlot(SaveSlotSummary selected) {
            if(selected==null || !app.Coordinator.OpenLoad().Success) return;
            if((app.Coordinator.Slots[selected.SlotId.Value] as SaveSlotSummary)?.Revision!=selected.Revision) { app.Coordinator.SetNotice("SAVE_TARGET_CHANGED"); return; }
            app.Coordinator.SelectSlot(selected.SlotId); app.StartCoroutine(app.Coordinator.ConfirmAsync());
        }
        private void OpenLoad() { if(IsReady && app.SelectCampusSlots(false)) app.Coordinator.OpenLoad(); }
        private void OpenSettings() { if(IsReady) app.Coordinator.OpenSettings(); }
        private void Quit() { if(IsReady) app.Coordinator.RequestConfirmation(PauseConfirmation.Quit); }
        private void Changed(PauseMenuStateChangedEventArgs e) { if(view!=null) view.SetInteractive(e.State==PauseMenuState.Title && app.Coordinator.Confirmation==PauseConfirmation.None); }
        private void OnDestroy() { if(app!=null) app.Coordinator.StateChanged-=Changed; }
    }
}
