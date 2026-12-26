using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    [DisallowMultipleComponent]
    public sealed class StageHubLocationNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string locationId;
        public string fallbackDisplayName;
        public Image nodeSprite;
        public Image selectedOutline;
        public Image locationPin;
        public Image selectionSparkles;
        public Image lockMarker;
        public Text lockText;
        public Image nameLabelBackground;
        public Text locationNameText;
        public Button hitArea;

        // Summer travel paper tags have light paper; the original campaign keeps its dark plaques.
        internal bool AtlasPaperLabel { get; set; }

        public MapLocationPortal Portal { get; private set; }
        public StageMapLocationEntry Entry { get; private set; }
        public StageMapLocationStatus CurrentStatus { get; private set; }
        public bool CanConfirm => CurrentStatus == StageMapLocationStatus.Unlocked
            || CurrentStatus == StageMapLocationStatus.Completed;

        private StageHubSelectionController controller;
        private RectTransform rootRect;
        private Vector2 basePosition;
        private bool isSelected;
        private bool isHovered;

        private void Awake()
        {
            rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                basePosition = rootRect.anchoredPosition;
            }
        }

        public void Bind(
            StageHubSelectionController owner,
            MapLocationPortal portal,
            StageMapLocationEntry entry,
            StageMapLocationStatus status)
        {
            controller = owner;
            Portal = portal;
            Entry = entry;
            CurrentStatus = status;

            if (portal != null)
            {
                locationId = portal.locationId;
            }

            string displayName = entry != null && !string.IsNullOrEmpty(entry.displayName)
                ? entry.displayName
                : portal != null && !string.IsNullOrEmpty(portal.displayName)
                    ? portal.displayName
                    : fallbackDisplayName;
            if (locationNameText != null)
            {
                locationNameText.text = string.IsNullOrEmpty(displayName) ? "未命名地点" : displayName;
            }

            if (hitArea != null)
            {
                hitArea.onClick.RemoveListener(HandleClick);
                hitArea.onClick.AddListener(HandleClick);
            }

            ApplyVisualState();
        }

        public void SetStatus(StageMapLocationEntry entry, StageMapLocationStatus status)
        {
            Entry = entry;
            CurrentStatus = status;
            ApplyVisualState();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplyVisualState();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            controller?.SetHoveredNode(this);
            ApplyVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            controller?.SetHoveredNode(null);
            ApplyVisualState();
        }

        private void HandleClick()
        {
            controller?.HandleNodeClick(this);
        }

        private void ApplyVisualState()
        {
            bool unavailable = CurrentStatus == StageMapLocationStatus.Hidden
                || CurrentStatus == StageMapLocationStatus.ComingSoon
                || CurrentStatus == StageMapLocationStatus.Disabled;
            bool locked = CurrentStatus == StageMapLocationStatus.Locked;
            bool emphasized = isSelected || isHovered;

            if (nodeSprite != null)
            {
                nodeSprite.color = unavailable
                    ? WithAlpha(PrototypeUiKit.Tan, 0.58f)
                    : locked
                        ? WithAlpha(PrototypeUiKit.WoodDark, 0.76f)
                        : emphasized
                            ? Color.white
                            : PrototypeUiKit.Paper;
            }

            if (selectedOutline != null)
            {
                selectedOutline.color = AtlasPaperLabel ? new Color32(160, 55, 43, 255) : PrototypeUiKit.Gold;
            }

            if (locationPin != null)
            {
                locationPin.color = AtlasPaperLabel ? Color.white : PrototypeUiKit.Gold;
            }

            if (selectionSparkles != null)
            {
                selectionSparkles.color = PrototypeUiKit.Gold;
            }

            SetActive(selectedOutline, isSelected);
            SetActive(locationPin, isSelected);
            SetActive(selectionSparkles, isSelected);
            SetActive(lockMarker, !CanConfirm);

            if (lockText != null)
            {
                lockText.text = locked ? "锁" : unavailable ? "未开放" : string.Empty;
            }

            if (locationNameText != null)
            {
                locationNameText.color = AtlasPaperLabel
                    ? (CanConfirm ? new Color32(69, 48, 38, 255) : new Color32(103, 84, 66, 255))
                    : (CanConfirm ? PrototypeUiKit.PaperHi : PrototypeUiKit.Tan);
            }

            if (rootRect != null)
            {
                rootRect.anchoredPosition = basePosition + (emphasized ? new Vector2(0f, 3f) : Vector2.zero);
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static void SetActive(Graphic graphic, bool active)
        {
            if (graphic != null)
            {
                graphic.gameObject.SetActive(active);
            }
        }
    }
}
