using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// In-world choices: speech stays on the map, replies on a narrow notebook leaf.
    /// The speaker is supplied by the story, never inferred from narrative or item names.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapEventChoiceView : MonoBehaviour
    {
        private const float CardWidth = 1040f, Split = 600f, Pad = 24f;
        private const float BodyWidth = Split - 2f * Pad;
        private const float ReplyX = Split + 20f, ReplyWidth = CardWidth - Split - 40f;
        private const float MaxHeight = 468f, ChoicesTop = 48f, Footer = 78f;
        private const float ButtonHeight = 52f, ButtonGap = 6f, ActionHeight = 42f;
        private static readonly Color Ink = MapStudyInk.Dark;
        private static readonly Color Paper = MapStudyInk.Paper;
        private static readonly Color Brass = MapStudyInk.Brass;
        private static readonly Color Mint = MapStudyInk.Mint;
        private static readonly Color SoftInk = Color.Lerp(Ink, Paper, .22f);

        private static MapEventChoiceView instance;

        private GameObject root;
        private RectTransform panelRect;
        private RectTransform headerIllustration, speakerTag;
        private Text speakerName;
        private Image portraitImage, listenerImage;
        private float listHeight;
        private Text titleText;
        private Text bodyText;
        private ScrollRect bodyScroll;
        private Text choiceHeading;
        private Text bodyScrollHint;
        private Text placeText;
        private Text reasonText;
        private Text confirmText, confirmKey;
        private Button confirmButton;
        private RectTransform choiceRoot;
        private ScrollRect choiceScroll;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<EventChoiceData> current = new List<EventChoiceData>();
        private readonly List<RowView> rows = new List<RowView>();
        private int selectedIndex = -1;
        private Action<EventChoiceData> onPick;
        private Action onCancel;
        private bool ownsGate;
        private bool legacyInputBlocked;
        private bool settled;

        private const string DefaultPlace = "地图事件";

        public static MapEventChoiceView Instance => instance;

        public bool IsOpen => root != null && root.activeSelf;

        public static MapEventChoiceView Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject host = new GameObject("[UI] EventChoiceView");
            instance = host.AddComponent<MapEventChoiceView>();
            instance.Build();
            return instance;
        }

        public void Open(string title, string body, IReadOnlyList<EventChoiceData> choices,
            Action<EventChoiceData> pick, Action cancel, string place = null,
            string speaker = null, Sprite portrait = null, Sprite listenerPortrait = null)
        {
            if (root == null)
            {
                return;
            }

            ClearHeaderIllustration();
            onPick = pick;
            onCancel = cancel;
            titleText.text = string.IsNullOrEmpty(title) ? "选择做法" : title;
            bodyText.text = body ?? string.Empty;
            placeText.text = PlaceLabel(place);
            bool speaking = !string.IsNullOrWhiteSpace(speaker);
            speakerTag.gameObject.SetActive(speaking);
            speakerName.text = speaking ? speaker : string.Empty;
            portraitImage.sprite = speaking ? portrait : null;
            portraitImage.gameObject.SetActive(portraitImage.sprite != null);
            listenerImage.sprite = speaking ? listenerPortrait : null;
            listenerImage.gameObject.SetActive(listenerImage.sprite != null);
            choiceHeading.text = speaking ? "回应" : "下一步";

            selectedIndex = -1;
            settled = false;
            reasonText.text = "↑↓  或数字键选择";
            SetConfirmEnabled(false);

            ClearChoices();
            listHeight = 0f;
            current.Clear();
            int count = choices == null ? 0 : choices.Count;
            for (int i = 0; i < count; i++)
            {
                EventChoiceData choice = choices[i];
                if (choice == null)
                {
                    continue;
                }

                CreateChoiceButton(choice, current.Count);
                current.Add(choice);
            }

            Arrange();
            RefreshRowVisuals();
            root.SetActive(true);
            AcquireGate();
        }

        // Separate scroll regions keep controls reachable even on long recaps.
        private void Arrange()
        {
            float left = speakerTag.gameObject.activeSelf ? 152f : Pad;
            float width = Split - Pad - left - (headerIllustration != null ? 108f : 0f);
            titleText.rectTransform.anchoredPosition = new Vector2(left, -15f);
            titleText.rectTransform.sizeDelta = new Vector2(width, 44f);
            float headingHeight = Mathf.Max(44f, Mathf.Ceil(titleText.preferredHeight) + 4f);
            titleText.rectTransform.sizeDelta = new Vector2(width, headingHeight);
            float bodyTop = headingHeight + 26f;
            float fullBody = Mathf.Max(38f, Mathf.Ceil(bodyText.preferredHeight) + 8f);
            float height = Mathf.Clamp(Mathf.Max(bodyTop + fullBody + 54f, ChoicesTop + listHeight + Footer),
                204f, MaxHeight);
            panelRect.sizeDelta = new Vector2(CardWidth, height);

            float bodyHeight = Mathf.Max(44f, height - bodyTop - 48f);
            bodyText.rectTransform.sizeDelta = new Vector2(BodyWidth, fullBody);
            bodyText.rectTransform.anchoredPosition = Vector2.zero;
            bodyScroll.viewport.anchoredPosition = new Vector2(Pad, -bodyTop);
            bodyScroll.viewport.sizeDelta = new Vector2(BodyWidth, bodyHeight);
            bodyScroll.StopMovement();
            bodyScroll.vertical = fullBody > bodyHeight;
            bodyScrollHint.gameObject.SetActive(bodyScroll.vertical);

            choiceRoot.sizeDelta = new Vector2(ReplyWidth, listHeight);
            choiceRoot.anchoredPosition = Vector2.zero;
            choiceScroll.viewport.sizeDelta = new Vector2(ReplyWidth, height - ChoicesTop - Footer);
            choiceScroll.StopMovement();
            choiceScroll.vertical = listHeight > choiceScroll.viewport.sizeDelta.y;
            if (choiceScroll.vertical) choiceHeading.text = "可滚动选择";

            // An optional transparent bust can rest on the speech edge. No reserved space
            // or fallback character on item receipts, missing art or narration.
            SizePortrait(portraitImage, 246f, Mathf.Min(280f, 650f - height));
            SizePortrait(listenerImage, 224f, Mathf.Min(252f, 650f - height));
        }

        private static void SizePortrait(Image image, float maxWidth, float maxHeight)
        {
            if (image.sprite == null) return;
            var source = image.sprite.rect.size;
            float scale = Mathf.Min(maxWidth / source.x, maxHeight / source.y);
            // Align the painted hem with the card rather than its transparent canvas edge.
            image.rectTransform.pivot = new Vector2(.5f, image.sprite.pivot.y / source.y);
            image.rectTransform.sizeDelta = source * scale;
        }

        /// <summary>Optional 96 × 56 non-interactive vignette owned by the current event only.</summary>
        public void SetHeaderIllustration(Action<RectTransform> draw)
        {
            ClearHeaderIllustration();
            if (!IsOpen || draw == null) return;
            headerIllustration = PrototypeUiKit.Place(panelRect, "HeaderIllustration", Split - Pad - 96f, 8f, 96f, 56f);
            Arrange();
            draw(headerIllustration);
        }

        private void ClearHeaderIllustration()
        {
            if (headerIllustration == null) return;
            headerIllustration.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(headerIllustration.gameObject);
            else DestroyImmediate(headerIllustration.gameObject);
            headerIllustration = null;
        }

        public void Close()
        {
            ClearHeaderIllustration();
            if (root != null)
            {
                root.SetActive(false);
            }

            if (portraitImage != null)
            {
                portraitImage.sprite = null;
                portraitImage.gameObject.SetActive(false);
            }
            if (listenerImage != null)
            {
                listenerImage.sprite = null;
                listenerImage.gameObject.SetActive(false);
            }
            onPick = null;
            onCancel = null;
            current.Clear();
            selectedIndex = -1;
            ReleaseGate();
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (IsKeyPressed(KeyCode.Escape, "escapeKey"))
            {
                Cancel();
                return;
            }

            if (bodyScroll.vertical && (IsKeyPressed(KeyCode.PageUp, "pageUpKey")
                || IsKeyPressed(KeyCode.PageDown, "pageDownKey")))
            {
                float page = bodyScroll.viewport.rect.height;
                float top = bodyText.rectTransform.anchoredPosition.y;
                float delta = (page - 24f) * (IsKeyPressed(KeyCode.PageUp, "pageUpKey") ? -1 : 1);
                bodyScroll.StopMovement();
                bodyText.rectTransform.anchoredPosition = new Vector2(0f,
                    Mathf.Clamp(top + delta, 0f, bodyText.rectTransform.rect.height - page));
                return;
            }

            if (current.Count > 0 && (IsKeyPressed(KeyCode.UpArrow, "upArrowKey")
                || IsKeyPressed(KeyCode.DownArrow, "downArrowKey")))
            {
                bool up = IsKeyPressed(KeyCode.UpArrow, "upArrowKey");
                SelectChoice(selectedIndex < 0 ? (up ? current.Count - 1 : 0)
                    : Mathf.Clamp(selectedIndex + (up ? -1 : 1), 0, current.Count - 1));
                return;
            }

            // 键鼠都先选再确认，只有选中的做法会进入结算。
            if (IsKeyPressed(KeyCode.Return, "enterKey") || IsKeyPressed(KeyCode.KeypadEnter, "numpadEnterKey"))
            {
                ConfirmSelection();
                return;
            }

            for (int i = 0; i < current.Count && i < 9; i++)
            {
                if (IsKeyPressed(KeyCode.Alpha1 + i, "digit" + (i + 1) + "Key"))
                {
                    SelectChoice(i);
                    return;
                }
            }
        }

        /// <summary>工程只启用新 Input System，直接读旧 Input 会每帧抛异常（历史上刷过 33 万条）。</summary>
        private bool IsKeyPressed(KeyCode legacyKey, string inputSystemKey)
        {
            if (!legacyInputBlocked)
            {
                try
                {
                    if (Input.GetKeyDown(legacyKey))
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    legacyInputBlocked = true;
                }
            }

            return ReadInputSystemKey(inputSystemKey, "wasPressedThisFrame");
        }

        private static bool ReadInputSystemKey(string keyPropertyName, string statePropertyName)
        {
            Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            if (keyboardType == null)
            {
                return false;
            }

            object keyboard = keyboardType.GetProperty("current")?.GetValue(null, null);
            object key = keyboard == null ? null : keyboardType.GetProperty(keyPropertyName)?.GetValue(keyboard, null);
            object value = key == null ? null : key.GetType().GetProperty(statePropertyName)?.GetValue(key, null);
            return value is bool pressed && pressed;
        }

        private void Cancel()
        {
            Action cancel = onCancel;
            Close();
            cancel?.Invoke();
        }

        private void OnDestroy()
        {
            ReleaseGate();
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Build()
        {
            EnsureEventSystem();

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PrototypeUiKit.CanvasWidth, PrototypeUiKit.CanvasHeight);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<SettingsCanvasFitView>();
            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform rootRect = PrototypeUiKit.NewRect(transform as RectTransform, "ChoiceRoot");
            Stretch(rootRect);
            root = rootRect.gameObject;

            // A light scrim still catches outside clicks; the desks and people stay visible.
            Image backdrop = PrototypeUiKit.Fill(rootRect, new Color32(27, 22, 19, 53), true);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(Cancel);

            panelRect = PrototypeUiKit.NewRect(rootRect, "EventCard");
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 40f);
            panelRect.sizeDelta = new Vector2(CardWidth, 204f);
            PrototypeUiKit.Fill(panelRect, Ink, true);
            PrototypeUiKit.SolidBottom(panelRect, "Shadow", 4, -5, CardWidth, 5, new Color32(22, 18, 15, 115));
            var leaf = PrototypeUiKit.NewRect(panelRect, "ReplyLeaf");
            leaf.anchorMin = new Vector2(Split / CardWidth, 0);
            leaf.anchorMax = Vector2.one;
            leaf.offsetMin = leaf.offsetMax = Vector2.zero;
            PrototypeUiKit.Fill(leaf, Paper, false);
            // A brass page clip and a folded corner, not another outlined frame.
            PrototypeUiKit.Solid(leaf, "Clip", 18, -5, 40, 10, Brass);
            PrototypeUiKit.Solid(leaf, "ClipShade", 18, 5, 40, 2, Color.Lerp(Brass, Ink, .25f));
            for (int i = 0; i < 4; i++)
                PrototypeUiKit.SolidBottom(leaf, "Fold", CardWidth - Split - (4 - i) * 4,
                    i * 4, (4 - i) * 4, 4, Brass);

            portraitImage = PrototypeUiKit.Solid(panelRect, "SpeakerPortrait", 0, 0, 0, 0, Color.white);
            portraitImage.rectTransform.pivot = new Vector2(.5f, 0f);
            portraitImage.rectTransform.anchoredPosition = new Vector2(150f, 0f);
            portraitImage.sprite = null;
            portraitImage.preserveAspect = true;
            portraitImage.gameObject.SetActive(false);

            listenerImage = PrototypeUiKit.Solid(panelRect, "ListenerPortrait", 0, 0, 0, 0, Color.white);
            listenerImage.rectTransform.pivot = new Vector2(.5f, 0f);
            listenerImage.rectTransform.anchoredPosition = new Vector2(CardWidth - 150f, 0f);
            listenerImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            listenerImage.raycastTarget = false;
            listenerImage.preserveAspect = true;
            listenerImage.sprite = null;
            listenerImage.gameObject.SetActive(false);

            speakerTag = PrototypeUiKit.Solid(panelRect, "Speaker", Pad, 17, 112, 40, Mint).rectTransform;
            PrototypeUiKit.Solid(speakerTag, "Tail", 16, 40, 12, 4, Mint);
            PrototypeUiKit.Solid(speakerTag, "TailTip", 16, 44, 6, 4, Mint);
            speakerName = Label(speakerTag, "SpeakerName", 4, 0, 104, 40, "", 24, Ink, TextAnchor.MiddleCenter);
            titleText = Label(panelRect, "Title", Pad, 15, BodyWidth, 44, "", 32, Paper);
            titleText.fontStyle = FontStyle.Normal; // Fusion Pixel: 32/16 → 24/12 px at 960×540.
            placeText = BottomLabel(panelRect, "Place", Pad + 19, 12, 320, 26, "", 16, Mint);
            PrototypeUiKit.SolidBottom(panelRect, "Mark", Pad, 20, 9, 9, Brass);
            bodyScrollHint = BottomLabel(panelRect, "ScrollNarrative", Split - Pad - 218, 12, 218, 26,
                "滚轮 / PgUp  PgDn 翻阅", 16, Mint, TextAnchor.MiddleRight);

            bodyScroll = ScrollArea("NarrativeViewport", Pad, 70f, BodyWidth, 44f);
            bodyText = Label(bodyScroll.viewport, "Body", 0, 0, BodyWidth, 44, "", 24, Paper, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.12f;
            bodyScroll.content = bodyText.rectTransform;

            choiceHeading = Label(panelRect, "ChoicesHeading", ReplyX, 11, 140, 30, "", 20, Ink);
            reasonText = Label(panelRect, "Reason", ReplyX + 146, 11, ReplyWidth - 146, 30, "",
                16, SoftInk, TextAnchor.MiddleRight);
            choiceScroll = ScrollArea("ChoiceViewport", ReplyX, ChoicesTop, ReplyWidth, 100);
            choiceRoot = PrototypeUiKit.Place(choiceScroll.viewport, "Choices", 0, 0, ReplyWidth, 100);
            choiceScroll.content = choiceRoot;
            choiceScroll.scrollSensitivity = ButtonHeight + ButtonGap;

            FooterButton("Cancel", ReplyX, 145, "取消", "Esc", Cancel, false);
            confirmButton = FooterButton("Confirm", ReplyX + 164, ReplyWidth - 164, "确认", "Enter", ConfirmSelection, true);
            SetConfirmEnabled(false);
            // Fade the whole pair together without scaling pixel art or shaking text baselines.
            PanelIntroEffect.Attach(panelRect.gameObject, 8f, .16f).fromScale = 1f;
            root.SetActive(false);
        }

        private ScrollRect ScrollArea(string id, float x, float y, float w, float h)
        {
            var viewport = PrototypeUiKit.Place(panelRect, id, x, y, w, h);
            PrototypeUiKit.Fill(viewport, Color.clear, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return scroll;
        }

        private static Text Label(RectTransform parent, string id, float x, float y, float w, float h,
            string value, int size, Color tint, TextAnchor align = TextAnchor.MiddleLeft)
        {
            return CampusJournalUi.Label(parent, id, x, y, w, h, value, size, tint, align);
        }

        private static Text BottomLabel(RectTransform parent, string id, float x, float y, float w, float h,
            string value, int size, Color tint, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = Label(parent, id, x, 0, w, h, value, size, tint, align);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            return label;
        }

        private static Button Pressable(RectTransform rect)
        {
            var graphic = PrototypeUiKit.Fill(rect, Color.white, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            // Selection belongs to this view; UI navigation must not submit a prior row twice.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.ColorTint;
            return button;
        }

        private static void Tint(Button button, Color normal, Color hover, Color pressed)
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = normal;
            c.highlightedColor = c.selectedColor = hover;
            c.pressedColor = pressed;
            c.disabledColor = Color.Lerp(Paper, Ink, .11f);
            c.fadeDuration = .065f;
            button.colors = c;
        }

        private Button FooterButton(string id, float x, float width, string text, string key,
            UnityEngine.Events.UnityAction handler, bool primary)
        {
            var rect = PrototypeUiKit.PlaceBottom(panelRect, id, x, 18, width, ActionHeight);
            var button = Pressable(rect);
            if (primary) Tint(button, Ink, Color.Lerp(Ink, Mint, .18f), Color.Lerp(Ink, Mint, .3f));
            else Tint(button, Paper, Color.Lerp(Paper, Mint, .52f), Mint);
            var label = Label(rect, "Label", 0, 0, width - 54, ActionHeight, text, 20, Ink, TextAnchor.MiddleCenter);
            var shortcut = Label(rect, "Key", width * .5f, 0, width * .5f - 6, ActionHeight, key, 16,
                primary ? Mint : SoftInk, TextAnchor.MiddleCenter);
            if (primary) { confirmText = label; confirmKey = shortcut; }
            button.onClick.AddListener(handler);
            return button;
        }

        /// <summary>
        /// 兜底补 EventSystem（多数地图场景没有，只有 StageHub 自带一个）。
        ///
        /// 模块必须优先挂 InputSystemUIInputModule：工程 `activeInputHandler = 1`（只用新 Input System），
        /// StandaloneInputModule 读旧 `UnityEngine.Input`，在这种配置下每帧抛 InvalidOperationException
        /// （历史上刷过 33 万条）。写法照抄 <see cref="SettingsMenuController"/> 的 fallback。
        /// AssignDefaultActions 不能省——不调的话模块没有 actions 资产，UI 按钮全部点不动。
        /// </summary>
        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null)
            {
                return;
            }

            GameObject host = new GameObject("[UI] EventSystem");
            host.AddComponent<UnityEngine.EventSystems.EventSystem>();
            Type moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (moduleType != null)
            {
                Component module = host.AddComponent(moduleType);
                moduleType.GetMethod("AssignDefaultActions")?.Invoke(module, null);
            }
            else
            {
                host.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        private void CreateChoiceButton(EventChoiceData choice, int index)
        {
            string label = string.IsNullOrEmpty(choice.choiceText) ? "选项 " + (index + 1) : choice.choiceText;
            SplitActionLabel(label, out string actionLabel, out string inlineDetail);
            string reward = BuildRewardLine(choice.rewards);
            string detail = inlineDetail.Length == 0 ? reward : reward.Length == 0 ? inlineDetail : inlineDetail + "  ·  " + reward;
            if (index != 0) listHeight += ButtonGap;
            var row = PrototypeUiKit.Place(choiceRoot, "Choice" + index, 0, listHeight, ReplyWidth, ButtonHeight);
            var button = Pressable(row);
            const float textWidth = ReplyWidth - 64f;
            var action = Label(row, "Label", 50, 0, textWidth, ButtonHeight, actionLabel, 20, Ink);
            float line = Mathf.Max(26f, Mathf.Ceil(action.preferredHeight) + 3f);
            float height = Mathf.Max(ButtonHeight, line + 14f);
            if (!string.IsNullOrEmpty(detail))
            {
                var terms = Label(row, "Tag", 50, 7f + line, textWidth, 24, detail, 16,
                    IsRiskChoice(choice) ? PrototypeUiKit.Hex("#84372E") : SoftInk);
                float note = Mathf.Max(23f, Mathf.Ceil(terms.preferredHeight) + 3f);
                terms.rectTransform.sizeDelta = new Vector2(textWidth, note);
                height = line + note + 14f;
                action.rectTransform.anchoredPosition = new Vector2(50, -7);
                action.rectTransform.sizeDelta = new Vector2(textWidth, line);
            }
            else action.rectTransform.sizeDelta = new Vector2(textWidth, height);

            row.sizeDelta = new Vector2(ReplyWidth, height);
            var key = PrototypeUiKit.Solid(row, "Key", 10, (height - 28f) * .5f, 28, 28, Paper);
            var number = Label(key.rectTransform, "Number", 0, 0, 28, 28, (index + 1).ToString(),
                16, Ink, TextAnchor.MiddleCenter);
            var mark = PrototypeUiKit.Solid(row, "Selection", 0, 0, 4, height, Ink);
            rows.Add(new RowView { choice = choice, button = button, key = key, number = number,
                mark = mark, top = listHeight, height = height });
            listHeight += height;
            button.onClick.AddListener(() => SelectChoice(index));
            spawned.Add(row.gameObject);
        }

        private void SelectChoice(int index)
        {
            if (!IsOpen || index < 0 || index >= rows.Count)
            {
                return;
            }

            selectedIndex = index;
            RefreshRowVisuals();
            SetConfirmEnabled(true);
            reasonText.text = "已选第 " + (index + 1) + " 项";
            var row = rows[index];
            float view = choiceScroll.viewport.rect.height;
            float offset = choiceRoot.anchoredPosition.y;
            float shown = row.height >= view ? row.top : Mathf.Clamp(offset, row.top + row.height - view, row.top);
            choiceScroll.StopMovement();
            choiceRoot.anchoredPosition = new Vector2(0f, Mathf.Clamp(shown, 0f, Mathf.Max(0f, listHeight - view)));
        }

        private void ConfirmSelection()
        {
            if (!IsOpen || settled || selectedIndex < 0 || selectedIndex >= rows.Count)
            {
                return;
            }

            settled = true;
            EventChoiceData choice = rows[selectedIndex].choice;
            Action<EventChoiceData> pick = onPick;
            Close();
            pick?.Invoke(choice);
        }

        private void RefreshRowVisuals()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                bool picked = i == selectedIndex;
                row.key.color = picked ? Ink : Paper;
                row.number.color = picked ? Paper : Ink;
                row.mark.enabled = picked;
                Tint(row.button, picked ? Mint : Color.Lerp(Paper, Ink, .065f),
                    picked ? Mint : Color.Lerp(Paper, Mint, .54f), Color.Lerp(Mint, Paper, .16f));
            }
        }

        private void SetConfirmEnabled(bool enabled)
        {
            confirmButton.interactable = enabled;
            confirmText.color = enabled ? Paper : SoftInk;
            confirmKey.color = enabled ? Mint : SoftInk;
        }

        private void ClearChoices()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null)
                {
                    spawned[i].SetActive(false);
                    Destroy(spawned[i]);
                }
            }

            spawned.Clear();
            rows.Clear();
        }

        private static bool IsRiskChoice(EventChoiceData choice)
        {
            if (choice == null || choice.rewards == null)
            {
                return false;
            }

            for (int i = 0; i < choice.rewards.Count; i++)
            {
                RewardData reward = choice.rewards[i];
                if (reward == null)
                {
                    continue;
                }

                if (reward.rewardType == RewardType.ReducePlayerStat)
                {
                    return true;
                }

                if ((reward.rewardType == RewardType.AddPlayerStat || reward.rewardType == RewardType.AddMoney)
                    && reward.value < 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string PlaceLabel(string value)
        {
            switch (value)
            {
                case "HomeBedroomScene": return "家 · 卧室";
                case "HomeLivingRoomScene": return "家 · 客厅";
                case "HomeStudyRoomScene": return "家 · 书房";
                case "HomeKitchenScene": return "家 · 厨房";
                case "SchoolMapScene": return "学校 · 教室";
                case "ParkMapScene": return "公园";
                case "ShopMapScene": return "小卖部";
                case "LibraryMapScene": return "图书馆";
                default: return string.IsNullOrEmpty(value) ? DefaultPlace : value;
            }
        }

        private static void SplitActionLabel(string source, out string action, out string detail)
        {
            action = source;
            detail = string.Empty;
            // Break only authored numeric cost/receipt suffixes, not dialogue or story captions.
            int separator = source.IndexOf("：精力", StringComparison.Ordinal);
            if (separator > 0)
            {
                action = source.Substring(0, separator + 1);
                detail = source.Substring(separator + 1);
                return;
            }

            separator = source.IndexOf("（精力", StringComparison.Ordinal);
            if (separator <= 0 || !source.EndsWith("）", StringComparison.Ordinal)) return;
            action = source.Substring(0, separator);
            detail = source.Substring(separator + 1, source.Length - separator - 2);
        }

        private static string BuildRewardLine(List<RewardData> rewards)
        {
            if (rewards == null || rewards.Count == 0)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null)
                {
                    continue;
                }

                string text = string.IsNullOrEmpty(reward.description)
                    ? DescribeReward(reward)
                    : reward.description;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(" · ");
                }

                builder.Append(text);
            }

            return builder.ToString();
        }

        private static string DescribeReward(RewardData reward)
        {
            switch (reward.rewardType)
            {
                case RewardType.AddPlayerStat:
                    return MapInteractionPromptFormatter.FormatStatName(reward.targetStat) + " " + MapInteractionPromptFormatter.SignedValue(reward.value);
                case RewardType.ReducePlayerStat:
                    return MapInteractionPromptFormatter.FormatStatName(reward.targetStat) + " −" + Math.Abs(reward.value);
                case RewardType.ReducePressure:
                    return "压力 -" + reward.value;
                case RewardType.IncreaseMaxEnergy:
                    return "精力上限 +" + reward.value;
                case RewardType.AddMoney:
                    return "金钱 +" + reward.value;
                default:
                    return string.Empty;
            }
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

        private void ReleaseGate()
        {
            if (!ownsGate)
            {
                return;
            }

            ownsGate = false;
            GameplayInputGate.Release(this, true);
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private sealed class RowView
        {
            public EventChoiceData choice;
            public Button button;
            public Image key, mark;
            public Text number;
            public float top, height;
        }
    }
}
