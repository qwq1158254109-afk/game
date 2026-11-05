using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(Image))]
    public sealed class PixelButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public UIThemeConfig theme;
        public Image background;
        public Text labelText;
        public bool selected;

        /// <summary>
        /// true = 高亮只跟鼠标悬停（移开即恢复），忽略 selected；
        /// false = 保留 selected 语义（地图菜单、阶段节点这类需要持续高亮的场景）。
        /// 商店的商品横条用 true：需求是「只在悬停时变化」。
        /// </summary>
        public bool highlightOnHoverOnly;

        /// <summary>
        /// true = 外观只跟鼠标悬停走：点击、键盘选中都不换底图、不做按下缩放。
        /// 商店商品横条用 true（2026-10-27 用户要求「物品栏只要悬停变化，不要点击变化」）。
        /// 与 highlightOnHoverOnly 的区别：后者只管「是否看 selected」，仍会因点击进入
        /// selected 而留在高亮态；本开关连 selected / pointerDown 一起屏蔽。
        /// </summary>
        public bool hoverOnlyVisual;

        /// <summary>hoverOnlyVisual 模式下的常态底图颜色（买不起时是压暗色），由外部写入。</summary>
        public Color restingColor = Color.white;

        /// <summary>
        /// hoverOnlyVisual 模式下的常态 / 悬停底图。两者都给了就换图做「变亮」，
        /// 不给则退回「把 restingColor 往暖白偏」的颜色方案。
        /// 换图比调颜色明显得多——主题里 button_hover 本身就是暖金，一眼能看出悬停。
        /// </summary>
        public Sprite restingSprite;
        public Sprite hoverSprite;

        /// <summary>hoverOnlyVisual 模式下悬停时的暖色偏移强度（0 = 不变）。</summary>
        [Range(0f, 1f)] public float hoverWarmth = 0.5f;

        /// <summary>
        /// true = 用纯色块做底，忽略主题的 buttonSprite。
        /// 商店商品横条这种 570x100 的大条目用九宫格贴图时，四个角保持原尺寸、
        /// 四条边被拉长，看起来就是一圈多余的细框。送礼格子也因为这个原因
        /// 改成了纯色（见 GiftPickerView.ApplySlotStyle 的注释）。
        /// </summary>
        public bool solidBackground;

        // 2026-10-27：原来 (0.33,0.28,0.23) 三通道几乎相等，看起来是「灰色长方形」。
        // 改成明显偏暖的深棕，悬停时提亮一档。
        public Color solidNormal = new Color(0.26f, 0.18f, 0.12f, 1f);
        public Color solidHover = new Color(0.44f, 0.31f, 0.19f, 1f);
        public Color solidDisabled = new Color(0.17f, 0.14f, 0.11f, 1f);

        /// <summary>悬停缩放倍率覆盖；&lt;= 0 时用主题的 buttonHoverScale。</summary>
        public float hoverScaleOverride;

        public bool animateScale = true;
        public bool applyOnAwake = true;

        /// <summary>
        /// 按下时向下位移的像素（UI 设计坐标）。0 = 保持原有缩放语义；
        /// 主菜单按钮用 1px（按原型 S=2.25 换算）替代缩放。
        /// </summary>
        public float pressedOffsetY;

        private Button button;
        private RectTransform rectTransform;
        private Vector3 baseScale = Vector3.one;
        private Coroutine scaleRoutine;
        private bool pointerInside;
        private bool pointerDown;
        private Vector2 pressedBasePosition;
        private bool pressedOffsetActive;
        // 真实鼠标是否在按钮上。pointerInside 会被 OnSelect 也置 true（键盘选中），
        // hoverOnlyVisual 要区分这两者，所以单独记一份。
        private bool pointerOver;

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
            baseScale = rectTransform == null ? Vector3.one : rectTransform.localScale;
            if (applyOnAwake)
            {
                ApplyStyle();
            }
        }

        private void OnEnable()
        {
            if (applyOnAwake)
            {
                ApplyStyle();
            }
        }

        /// <summary>
        /// 面板关闭时鼠标常还停在按钮上，OnPointerExit 不一定来得及触发。
        /// 这里清掉悬停状态并复位纯色底，否则再次打开面板会看到某个按钮一直亮着，
        /// 看起来就是「悬停不跟鼠标」。
        /// </summary>
        private void OnDisable()
        {
            pointerOver = false;
            pointerInside = false;
            pointerDown = false;

            if (scaleRoutine != null)
            {
                StopCoroutine(scaleRoutine);
                scaleRoutine = null;
            }

            if (rectTransform != null)
            {
                rectTransform.localScale = baseScale;
                if (pressedOffsetActive)
                {
                    rectTransform.anchoredPosition = pressedBasePosition;
                    pressedOffsetActive = false;
                }
            }

            // 只复位纯色按钮；贴图模式由各视图在重新显示时自己刷，避免误伤自定义配色。
            if (solidBackground)
            {
                RefreshSelectionVisual();
            }
        }

        public void ApplyStyle()
        {
            ResolveReferences();
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            GameUiStyle.ApplyButton(button, background, resolved);

            // 2026-10-27：这里必须把 transition 抢回来。
            // GameUiStyle.ApplyButton 在主题有状态贴图时会把按钮设成 SpriteSwap，
            // 那是 Unity Selectable 自己的一套状态机：鼠标点击会让按钮进入 selected，
            // 于是换上 button_selected.png —— 那张是墨绿色的。用户反复报的
            // 「点击之后变绿」「翻页按钮影响页签」都是它：我们手动换的图被
            // Selectable 覆盖，且点击残留的选中态会一直亮着。
            // PixelButton 自己用 RefreshSelectionVisual 管视觉，不需要这套状态机。
            button.transition = Selectable.Transition.None;

            GameUiStyle.ApplyPixelText(labelText, resolved, GameUiTextStyle.ButtonText, true);
            RefreshSelectionVisual();
        }

        public void SetSelected(bool value)
        {
            selected = value;
            RefreshSelectionVisual();
        }

        public void SetRestingColor(Color color)
        {
            restingColor = color;
            // 只有 hoverOnlyVisual 才用得上；其他按钮保持原语义，
            // 别让这里意外把它们的底图刷一遍。
            if (hoverOnlyVisual)
            {
                RefreshSelectionVisual();
            }
        }

        public void RefreshSelectionVisual()
        {
            ResolveReferences();

            // 纯色模式优先：hoverOnlyVisual 时悬停只看真实鼠标（pointerOver），
            // 不再被 EventSystem 的 selected / pointerDown 粘住；否则仍保留原 selected 语义。
            if (solidBackground)
            {
                background.sprite = GameUiStyle.GetSolidSprite();
                background.type = Image.Type.Simple;
                bool hovered = hoverOnlyVisual ? pointerOver : pointerInside;
                background.color = button != null && !button.interactable
                    ? solidDisabled
                    : hovered ? solidHover : solidNormal;
                return;
            }

            // hoverOnlyVisual：外观只跟真实鼠标走，点击 / 键盘选中一律不参与。
            // 给了 restingSprite + hoverSprite 就换图（主题里 hover 是暖金，最直观的「变亮」）；
            // 没给就退回颜色提亮。
            if (hoverOnlyVisual)
            {
                if (restingSprite != null && hoverSprite != null)
                {
                    Sprite target = pointerOver ? hoverSprite : restingSprite;
                    if (background.sprite != target)
                    {
                        background.sprite = target;
                        background.type = Image.Type.Sliced;
                    }

                    background.color = restingColor;
                    return;
                }

                background.color = pointerOver ? WarmHighlight(restingColor) : restingColor;
                return;
            }

            // 2026-10-26：highlightOnHoverOnly 的按钮只看悬停，不看 selected。
            // 原因：鼠标点击会让 EventSystem 记住 currentSelectedGameObject，
            // 解除要等点别处，于是点过的按钮一直亮着、移开也不恢复。
            // 默认 false 保留原语义，不影响战斗 UI / 地图菜单 / 阶段节点。
            bool highlight = highlightOnHoverOnly ? pointerInside : selected;
            GameUiStyle.SetSelectedButtonVisual(button, background, theme, highlight);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerOver = true;
            pointerInside = true;
            AnimateToHoverState();
            RefreshSelectionVisual();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerOver = false;
            pointerInside = false;
            pointerDown = false;
            AnimateToHoverState();
            RefreshSelectionVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerDown = true;
            AnimateToHoverState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerDown = false;
            AnimateToHoverState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (hoverOnlyVisual)
            {
                // 点击会让 EventSystem 记住选中态，这里不接，避免点过的横条一直亮着。
                return;
            }

            pointerInside = true;
            AnimateToHoverState();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            pointerDown = false;
            if (hoverOnlyVisual)
            {
                // 鼠标可能还在上面，别把悬停态一起清掉。
                AnimateToHoverState();
                RefreshSelectionVisual();
                return;
            }

            pointerInside = false;
            AnimateToHoverState();
            RefreshSelectionVisual();
        }

        private void AnimateToHoverState()
        {
            ApplyPressedOffset();
            if (!animateScale || rectTransform == null)
            {
                return;
            }

            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            float scale = 1f;
            if (hoverOnlyVisual)
            {
                // 只要悬停缩放，按下不再额外变化。
                float hoverScale = hoverScaleOverride > 0f ? hoverScaleOverride : resolved.buttonHoverScale;
                scale = pointerOver ? hoverScale : 1f;
            }
            else if (pointerDown)
            {
                scale = resolved.buttonPressedScale;
            }
            else if (pointerInside)
            {
                scale = resolved.buttonHoverScale;
            }

            if (scaleRoutine != null)
            {
                StopCoroutine(scaleRoutine);
            }

            scaleRoutine = UiAnimationHelper.ScaleTo(this, rectTransform, baseScale * scale, 0.08f);
        }

        /// <summary>把常态色往暖白偏一点。白底乘系数不会变，所以用插值而不是乘法。</summary>
        private Color WarmHighlight(Color color)
        {
            if (hoverWarmth <= 0f)
            {
                return color;
            }

            Color warm = new Color(1f, 0.94f, 0.82f, color.a);
            return Color.Lerp(color, warm, hoverWarmth);
        }

        /// <summary>按下位移：按下时记住当前位置，松手 / 移出 / 面板关闭时复位。</summary>
        private void ApplyPressedOffset()
        {
            if (pressedOffsetY <= 0f || rectTransform == null)
            {
                return;
            }

            if (pointerDown)
            {
                if (!pressedOffsetActive)
                {
                    pressedBasePosition = rectTransform.anchoredPosition;
                    pressedOffsetActive = true;
                }

                rectTransform.anchoredPosition = pressedBasePosition + new Vector2(0f, -pressedOffsetY);
            }
            else if (pressedOffsetActive)
            {
                rectTransform.anchoredPosition = pressedBasePosition;
                pressedOffsetActive = false;
            }
        }

        private void ResolveReferences()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (rectTransform == null)
            {
                rectTransform = transform as RectTransform;
            }

            if (background == null)
            {
                background = GetComponent<Image>();
            }

            if (labelText == null)
            {
                labelText = GetComponentInChildren<Text>(true);
            }
        }
    }
}
