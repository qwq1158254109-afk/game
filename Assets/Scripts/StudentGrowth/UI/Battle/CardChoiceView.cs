using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 批次 1：战后三选一面板（独立新面板）。
    /// 只负责显示与输入，抽卡逻辑在 CardChoiceService，落账由调用方回调执行。
    /// 键位：←/→ 或 A/D 切换，Enter/E 确认，Esc 跳过。
    /// </summary>
    public sealed class CardChoiceView : MonoBehaviour
    {
        private static readonly Color Ink = PrototypeUiKit.Ink;
        private static readonly Color Selected = new Color(.98f, .84f, .36f, 1f); // 金色：在白色卡框上一眼能看出选中

        /// <summary>
        /// 工程只启用新 Input System（activeInputHandler=1）时读旧 Input 会抛异常。
        /// Pressed 是静态方法、每次按键都会走，所以标志也必须是静态的；
        /// 否则每帧重抛一次，实测会刷出数十万条报错。
        /// </summary>
        private static bool legacyInputBlocked;

        private BattleUIConfig config;
        private List<CardData> offer = new List<CardData>();
        private readonly List<Image> frames = new List<Image>();
        private int selected;
        private Action<CardData> onPick;
        private Action onSkip;
        private bool closed;

        public static CardChoiceView Open(IList<CardData> offer, Action<CardData> onPick, Action onSkip)
        {
            GameObject go = new GameObject("CardChoiceView", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            CardChoiceView view = go.AddComponent<CardChoiceView>();
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            view.config = Resources.Load<BattleUIConfig>(BattleUIConfig.ResourcePath) ?? BattleUIConfig.CreateRuntimeDefault();
            view.offer = offer == null ? new List<CardData>() : new List<CardData>(offer);
            view.onPick = onPick;
            view.onSkip = onSkip;
            view.Build();
            return view;
        }

        private void Update()
        {
            if (closed)
            {
                return;
            }

            if (Pressed(KeyCode.LeftArrow) || Pressed(KeyCode.A))
            {
                Move(-1);
            }
            else if (Pressed(KeyCode.RightArrow) || Pressed(KeyCode.D))
            {
                Move(1);
            }
            else if (Pressed(KeyCode.Return) || Pressed(KeyCode.KeypadEnter) || Pressed(KeyCode.E))
            {
                Confirm();
            }
            else if (Pressed(KeyCode.Escape))
            {
                Skip();
            }
        }

        private void Build()
        {
            RectTransform root = Rect("CardChoiceRoot", transform, Vector2.zero, new Vector2(1920, 1080));
            Image backdrop = root.gameObject.AddComponent<Image>();
            backdrop.color = new Color(PrototypeUiKit.Deep.r, PrototypeUiKit.Deep.g, PrototypeUiKit.Deep.b, .92f);
            backdrop.raycastTarget = true;

            RectTransform panel = Panel("CardChoicePanel", root, new Vector2(0, 10), new Vector2(1240, 660), "hud_tooltip_panel");
            Label("Title", panel, "选择一张卡加入牌组", new Vector2(0, 262), new Vector2(1100, 60), 24, Ink);
            Label("Hint", panel, "←/→ 或点击选中　再点一次 / Enter / E 确认　Esc 跳过（跳过没有补偿）",
                new Vector2(0, 214), new Vector2(1100, 40), 12, PrototypeUiKit.WoodDark);

            if (offer.Count == 0)
            {
                Label("Empty", panel, "牌组里没有可选的卡。", new Vector2(0, 20), new Vector2(900, 60), 18, Ink);
            }
            else
            {
                float gap = 40f;
                float width = 320f;
                float startX = -(offer.Count - 1) * (width + gap) * .5f;
                for (int i = 0; i < offer.Count; i++)
                {
                    // y=-10：卡牌行顶边 180，避开上方提示行（底边 194），原来 20 会压住提示文字
                    BuildSlot(panel, offer[i], i, new Vector2(startX + i * (width + gap), -10));
                }
            }

            Button("Skip", "跳过", panel, new Vector2(-180, -268), new Vector2(280, 70), Skip);
            Button("Confirm", "确认", panel, new Vector2(180, -268), new Vector2(280, 70), Confirm);
            RefreshSelection();
        }

        private void BuildSlot(RectTransform parent, CardData card, int index, Vector2 position)
        {
            RectTransform slot = Panel("Card_" + index, parent, position, new Vector2(320, 380), null);
            Image frame = slot.GetComponent<Image>();
            frames.Add(frame);

            Button button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() =>
            {
                if (closed)
                {
                    return;
                }

                // 2026-11-25：点已选中的那张卡 = 确认。原来点卡只做选中，选中色又很淡，看起来像点了没反应。
                if (selected == index)
                {
                    Confirm();
                    return;
                }

                selected = index;
                RefreshSelection();
            });
            HoverLiftEffect.Attach(slot.gameObject, 1.03f);

            Sprite art = config != null ? config.GetCardArtwork(card) : null;
            if (art != null)
            {
                Image image = Rect("Art", slot, new Vector2(0, 96), new Vector2(260, 150)).gameObject.AddComponent<Image>();
                image.sprite = art;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            Label("Name", slot, string.IsNullOrEmpty(card.displayName) ? card.name : card.displayName,
                new Vector2(0, -34), new Vector2(290, 44), 18, PrototypeUiKit.Deep);
            Label("Cost", slot, "费用 " + card.cost, new Vector2(0, -76), new Vector2(290, 30), 14, PrototypeUiKit.WoodDark);

            string body = string.IsNullOrEmpty(card.description) ? "（无描述）" : card.description;
            string keywords = (card.exhaust ? "\n消耗：用后移出本场" : "") + (card.retain ? "\n保留" : "");
            Label("Body", slot, body + keywords, new Vector2(0, -150), new Vector2(290, 110), 12, PrototypeUiKit.Deep);
        }

        private void Move(int delta)
        {
            if (offer.Count == 0)
            {
                return;
            }

            selected = (selected + delta + offer.Count) % offer.Count;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            for (int i = 0; i < frames.Count; i++)
            {
                if (frames[i] != null)
                {
                    frames[i].color = i == selected ? Selected : Color.white;
                }
            }
        }

        private void Confirm()
        {
            if (closed || offer.Count == 0)
            {
                return;
            }

            int index = Mathf.Clamp(selected, 0, offer.Count - 1);
            CardData picked = offer[index];
            Close();
            if (onPick != null)
            {
                onPick(picked);
            }
        }

        private void Skip()
        {
            if (closed)
            {
                return;
            }

            Close();
            if (onSkip != null)
            {
                onSkip();
            }
        }

        private void Close()
        {
            closed = true;
            Destroy(gameObject);
        }

        private static bool Pressed(KeyCode key)
        {
            if (!legacyInputBlocked)
            {
                try
                {
                    if (Input.GetKeyDown(key))
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    // 只启用新输入系统时 Legacy Input 会抛异常；置标志后不再重试，落到下面的通道。
                    legacyInputBlocked = true;
                }
            }

            return ReadInputSystemKey(key);
        }

        private static bool ReadInputSystemKey(KeyCode key)
        {
            string property;
            switch (key)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter: property = "enterKey"; break;
                case KeyCode.Escape: property = "escapeKey"; break;
                case KeyCode.E: property = "eKey"; break;
                case KeyCode.A: property = "aKey"; break;
                case KeyCode.D: property = "dKey"; break;
                case KeyCode.LeftArrow: property = "leftArrowKey"; break;
                case KeyCode.RightArrow: property = "rightArrowKey"; break;
                default: return false;
            }

            Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            if (keyboardType == null)
            {
                return false;
            }

            object keyboard = keyboardType.GetProperty("current")?.GetValue(null, null);
            if (keyboard == null)
            {
                return false;
            }

            object control = keyboardType.GetProperty(property)?.GetValue(keyboard, null);
            if (control == null)
            {
                return false;
            }

            object value = control.GetType().GetProperty("wasPressedThisFrame")?.GetValue(control, null);
            return value is bool pressed && pressed;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, string key)
        {
            // 原型版式：纸面 + 墨边 + 金内框，贴图与 key 都不再参与。
            RectTransform rect = Rect(name, parent, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            PrototypeUiKit.ApplyPaper(image);
            return rect;
        }

        private Text Label(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            Text label = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            label.text = value;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            GameUiStyle.ApplyTextFromFontSpec(label, null, fontSize, FontStyle.Normal);
            PixelText pixel = label.GetComponent<PixelText>();
            if (pixel != null)
            {
                pixel.applyOnAwake = false;
            }

            label.fontSize = fontSize;
            label.color = color;
            return label;
        }

        private Button Button(string name, string label, Transform parent, Vector2 position, Vector2 size, Action action)
        {
            RectTransform rect = Panel(name, parent, position, size, null);
            Image background = rect.GetComponent<Image>();
            PrototypeUiKit.ApplyWood(background);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;

            Text text = Label("Label", rect, label, Vector2.zero, size - Vector2.one * 12, 18, PrototypeUiKit.Paper);
            text.raycastTarget = false;

            PixelButton pixel = rect.gameObject.AddComponent<PixelButton>();
            pixel.applyOnAwake = false;
            pixel.solidBackground = true;
            pixel.solidNormal = PrototypeUiKit.Wood;
            pixel.solidHover = PrototypeUiKit.Tan;
            pixel.solidDisabled = PrototypeUiKit.WoodDark;
            pixel.background = background;
            pixel.labelText = text;
            pixel.ApplyStyle();
            text.fontSize = 18;
            text.color = PrototypeUiKit.Paper;

            button.onClick.AddListener(() => action());
            return button;
        }
    }
}
