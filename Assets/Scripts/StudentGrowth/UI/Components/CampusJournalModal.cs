using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    [DisallowMultipleComponent]
    public sealed class CampusJournalModal : MonoBehaviour, IPointerClickHandler
    {
        private const float ViewportMargin = 24f;
        private static CampusJournalModal activeModal;

        private RectTransform sheet;
        private GameObject backdrop;
        private bool closeOnBackdrop;
        private GameObject initialFocus;
        private GameObject returnFocus;

        public event Action Closed;
        internal Action OnBackRequested { get; set; }

        public static CampusJournalModal Build(RectTransform root, string sheetName, Vector2 sheetSize,
            bool closeOnBackdrop = false)
        {
            Image surface = CampusJournalUi.Surface(root, sheetName, 0f, 0f,
                sheetSize.x, sheetSize.y, CampusJournalUi.Paper, true);
            return BuildAround(root, surface.rectTransform, closeOnBackdrop);
        }

        public static CampusJournalModal BuildAround(RectTransform root, RectTransform sheet,
            bool closeOnBackdrop = false)
        {
            RectTransform backdrop = PrototypeUiKit.NewRect(root, "Backdrop");
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            PrototypeUiKit.Fill(backdrop, CampusJournalUi.Theme.panelShadow, true);
            backdrop.SetAsFirstSibling();

            CampusJournalModal modal = root.gameObject.AddComponent<CampusJournalModal>();
            modal.backdrop = backdrop.gameObject;
            modal.closeOnBackdrop = closeOnBackdrop;
            modal.sheet = sheet;
            sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);
            sheet.anchoredPosition = Vector2.zero;
            modal.FitSheet();
            return modal;
        }

        public RectTransform Sheet => sheet;
        public bool IsOpen => activeModal == this;

        public bool TryOpen(Button focus, Button opener, bool selectingForAnotherView = false)
        {
            if (activeModal != null || (!selectingForAnotherView && GameplayInputGate.IsBlocked)
                || AudioSettingsController.DisplayTransitionBlocked || SceneTransitionManager.HasActiveTransition)
            {
                return false;
            }

            EventSystem events = EventSystem.current;
            returnFocus = opener != null ? opener.gameObject : events?.currentSelectedGameObject;
            initialFocus = focus != null ? focus.gameObject : null;
            activeModal = this;
            GameplayInputGate.Acquire(this);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            FitSheet();
            RestoreModalFocus();
            return true;
        }

        public void Close()
        {
            Close(true);
        }

        public void SwitchTo(Action<Button> openPage)
        {
            if (!IsOpen || GameplayInputGate.IsHeldByOthers(this))
            {
                return;
            }

            Button opener = returnFocus == null ? null : returnFocus.GetComponent<Button>();
            Close(false);
            openPage?.Invoke(opener);
        }

        private void Close(bool consumeFrame)
        {
            bool wasOpen = IsOpen;
            ReleaseInput(consumeFrame);
            gameObject.SetActive(false);
            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (closeOnBackdrop && eventData.button == PointerEventData.InputButton.Left
                && eventData.pointerCurrentRaycast.gameObject == backdrop)
            {
                Close();
            }
        }

        public static bool TryCloseActive()
        {
            if (activeModal == null)
            {
                return false;
            }

            if (activeModal.OnBackRequested != null)
                activeModal.OnBackRequested();
            else
                activeModal.Close();
            return true;
        }

        private void LateUpdate()
        {
            if (activeModal == this && !GameplayInputGate.IsHeldByOthers(this))
            {
                RestoreModalFocus();
            }
        }

        private void RestoreModalFocus()
        {
            EventSystem events = EventSystem.current;
            if (events != null && initialFocus != null && !OwnsFocus(events.currentSelectedGameObject))
            {
                events.SetSelectedGameObject(initialFocus);
            }
        }

        private bool OwnsFocus(GameObject selected)
        {
            return selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(transform);
        }

        private void OnDisable()
        {
            ReleaseInput(true);
        }

        private void ReleaseInput(bool consumeFrame)
        {
            if (activeModal != this)
            {
                return;
            }

            activeModal = null;
            GameplayInputGate.Release(this, consumeFrame && Application.isPlaying);
            EventSystem events = EventSystem.current;
            if (events != null && !GameplayInputGate.IsHeldByOthers(this)
                && (events.currentSelectedGameObject == null || events.currentSelectedGameObject.transform.IsChildOf(transform)))
            {
                GameObject focus = returnFocus != null && returnFocus.activeInHierarchy ? returnFocus : null;
                if (focus != null && focus.TryGetComponent(out Selectable opener)
                    && opener.navigation.mode == Navigation.Mode.None)
                {
                    focus = null;
                }

                events.SetSelectedGameObject(focus);
            }

            returnFocus = null;
            initialFocus = null;
        }

        private void OnRectTransformDimensionsChange()
        {
            FitSheet();
        }

        private void FitSheet()
        {
            if (sheet == null)
            {
                return;
            }

            Vector2 viewport = ((RectTransform)transform).rect.size;
            Vector2 available = viewport - Vector2.one * (2f * ViewportMargin);
            float scale = Mathf.Clamp(Mathf.Min(available.x / sheet.sizeDelta.x, available.y / sheet.sizeDelta.y), 0.01f, 1f);
            sheet.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
