using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 给场景里所有 Button 自动挂一个点击音，不需要改任何预制体。
    /// 每次场景加载后扫描一遍，已经挂过的跳过。
    /// </summary>
    public sealed class UiClickSfx : MonoBehaviour, IPointerClickHandler, ISubmitHandler, IPointerEnterHandler, ISelectHandler
    {
        private static float nextFocusAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFocusGate() => nextFocusAt = 0f;

        public void OnPointerEnter(PointerEventData e)
        {
            if (e != null && e.delta.sqrMagnitude > 0f) Focus();
        }

        public void OnSelect(BaseEventData e)
        {
            // Avoid a chirp for automatic initial selection and the pointer's synthetic selection.
            if (e is AxisEventData) Focus();
        }

        private void Focus()
        {
            if (Time.unscaledTime < nextFocusAt) return;
            var b = GetComponent<Button>();
            if (!b || !b.isActiveAndEnabled || !b.IsInteractable()) return;
            nextFocusAt = Time.unscaledTime + .14f;
            SfxPlayer.PlayInternal("Campus/focus", .72f, 1f, SfxCue.Focus);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button == PointerEventData.InputButton.Left) PlayClick();
        }

        public void OnSubmit(BaseEventData eventData) => PlayClick();

        private void PlayClick()
        {
            var button = GetComponent<Button>();
            if (button != null && button.isActiveAndEnabled && button.IsInteractable())
                Sfx.Ui.Click();
        }
    }

    internal static class UiClickSfxInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Runtime title actions are materialized after sceneLoaded in some boot paths.
            Scan();
            Canvas.willRenderCanvases -= LateScan;
            Canvas.willRenderCanvases += LateScan;
        }

        private static void LateScan()
        {
            Canvas.willRenderCanvases -= LateScan;
            Scan();
        }

        private static void Scan()
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || button.GetComponent<UiClickSfx>() != null)
                {
                    continue;
                }

                button.gameObject.AddComponent<UiClickSfx>();
            }
        }
    }
}
