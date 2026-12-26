using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// In-world choices: a ruled notebook below the scene, loose reply slips above it.
    /// The speaker is supplied by the story, never inferred from narrative or item names.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapEventChoiceView : MonoBehaviour
    {
        private const float CardWidth = 1136f, CardHeight = 188f, Pad = 30f;
        private const float ReplyWidth = 356f, ReplyX = CardWidth - ReplyWidth - 26f;
        private const float ButtonHeight = 56f, ButtonGap = 10f, ActionHeight = 36f, FooterWidth = 480f;
        private const float MaxReplyHeight = 368f, BodyHeight = 112f;
        private static readonly Color Ink = new Color32(68, 41, 31, 255);
        private static readonly Color Paper = new Color32(255, 246, 214, 255);
        private static readonly Color Brass = new Color32(255, 205, 101, 255);
        private static readonly Color Brick = new Color32(184, 75, 45, 255);
        private static readonly Color SoftInk = new Color32(112, 76, 55, 255);

        private static MapEventChoiceView instance;

        private GameObject root;
        private RectTransform panelRect;
        private RectTransform headerIllustration, speakerTag, footer, plane;
        private Sprite paperFrame;
        private Text speakerName;
        private Image portraitImage, listenerImage;
        private float listHeight;
        private Text titleText;
        private Text bodyText;
        private ScrollRect bodyScroll;
        private RectTransform choiceHeading;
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
        // Visual/keyboard focus is not a pointer click. Only the same live reply can be clicked again.
        private Button clickedReply;
        private int lastConfirmFrame = -1;
        private Action<EventChoiceData> onPick;
        private Action onCancel;
        private bool ownsGate;
        private bool legacyInputBlocked;
        private bool settled;
        private int lastEscapeFrame = -1;

        // The settings shortcut may update before or after this view. The key only closes the top sheet.
        public static bool OwnsEscapeThisFrame => instance != null && (instance.IsOpen || instance.lastEscapeFrame == Time.frameCount);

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
            string speaker = null, Sprite portrait = null, Sprite listenerPortrait = null,
            bool paperPlane = false)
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
            if (paperPlane)
            {
                // Keep the measured landing (第3道缝) together and separate the observation from the next thought.
                string note = bodyText.text.Replace("第 ", "第").Replace(" 道缝", "道缝");
                int stop = note.IndexOf('。');
                if (stop >= 0 && stop + 1 < note.Length && note.IndexOf('\n') < 0) note = note.Insert(stop + 1, "\n");
                bodyText.text = note;
            }
            placeText.text = PlaceLabel(place);
            bool speaking = !string.IsNullOrWhiteSpace(speaker);
            speakerName.text = speaking ? speaker : titleText.text;
            titleText.gameObject.SetActive(speaking);
            plane.gameObject.SetActive(paperPlane);
            portraitImage.sprite = speaking ? portrait : null;
            portraitImage.gameObject.SetActive(portraitImage.sprite != null);
            listenerImage.sprite = speaking ? listenerPortrait : null;
            listenerImage.gameObject.SetActive(listenerImage.sprite != null);

            selectedIndex = -1;
            clickedReply = null;
            settled = false;
            reasonText.text = "↑↓ 选项";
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
            bool portrait = portraitImage.sprite != null;
            bool listener = listenerImage.sprite != null;
            SizePortrait(portraitImage, 204f, 220f);
            SizePortrait(listenerImage, 176f, 198f);
            float left = portrait ? 254f : Pad;
            float right = CardWidth - (listener ? 210f : Pad);
            float width = right - left;
            if (headerIllustration != null)
            {
                headerIllustration.anchoredPosition = new Vector2(right - 96f, -42f);
                width -= 114f;
            }
            if (plane.gameObject.activeSelf) width -= 100f;

            float tagWidth = Mathf.Clamp(speakerName.preferredWidth + 44f, 120f, CardWidth - left - 154f);
            speakerTag.anchoredPosition = new Vector2(portrait ? 194f : 26f, 22f);
            speakerTag.sizeDelta = new Vector2(tagWidth, 48f);
            speakerName.rectTransform.sizeDelta = new Vector2(tagWidth - 16f, 48f);

            // Keep the text's actual width when measuring wrapped lines. Only long
            // paragraphs step down a size; recaps scroll independently of the replies.
            RectTransform text = bodyText.rectTransform;
            text.sizeDelta = new Vector2(width, BodyHeight);
            bodyText.fontSize = 36;
            if (bodyText.preferredHeight + 4f > BodyHeight) bodyText.fontSize = 24;
            float fullBody = Mathf.Max(36f, Mathf.Ceil(bodyText.preferredHeight) + 5f);
            float visible = Mathf.Min(BodyHeight, fullBody);
            text.sizeDelta = new Vector2(width, fullBody);
            text.anchoredPosition = Vector2.zero;
            bodyScroll.viewport.anchoredPosition = new Vector2(left, -30f - (BodyHeight - visible) * .5f);
            bodyScroll.viewport.sizeDelta = new Vector2(width, visible);
            bodyScroll.StopMovement();
            bodyScroll.vertical = fullBody > visible;
            bodyScrollHint.gameObject.SetActive(bodyScroll.vertical);
            bodyScrollHint.rectTransform.anchoredPosition = new Vector2(right - 202f, -6f);

            float controlsRight = right - (plane.gameObject.activeSelf ? 95f : 0f);
            footer.anchoredPosition = new Vector2(controlsRight - FooterWidth, -143f);
            float contextWidth = Mathf.Max(0f, controlsRight - FooterWidth - 12f - left);
            float placeWidth = Mathf.Min(Mathf.Ceil(placeText.preferredWidth) + 12f, Mathf.Round(contextWidth * .54f));
            placeText.rectTransform.anchoredPosition = new Vector2(left, -143f);
            placeText.rectTransform.sizeDelta = new Vector2(placeWidth, ActionHeight);
            titleText.rectTransform.anchoredPosition = new Vector2(left + placeWidth, -143f);
            titleText.rectTransform.sizeDelta = new Vector2(contextWidth - placeWidth, ActionHeight);
            if (current.Count == 0) reasonText.text = "没有可选项";

            // The bottom slip sits above the notebook, independently of line count.
            choiceScroll.gameObject.SetActive(current.Count > 0);
            float stack = Mathf.Clamp(listHeight, 1f, MaxReplyHeight);
            choiceRoot.sizeDelta = new Vector2(ReplyWidth, listHeight);
            choiceRoot.anchoredPosition = Vector2.zero;
            choiceScroll.viewport.sizeDelta = new Vector2(ReplyWidth, stack);
            choiceScroll.viewport.anchoredPosition = new Vector2(ReplyX, 44f + stack);
            choiceScroll.StopMovement();
            choiceScroll.vertical = listHeight > stack;
            choiceHeading.gameObject.SetActive(choiceScroll.vertical);
            choiceHeading.anchoredPosition = new Vector2(ReplyX + ReplyWidth - 122f, 78f + stack);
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
            headerIllustration = PrototypeUiKit.Place(panelRect, "HeaderIllustration", CardWidth - Pad - 96f, 42f, 96f, 56f);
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
            clickedReply = null;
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
                lastEscapeFrame = Time.frameCount;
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
            if (paperFrame != null)
            {
                var texture = paperFrame.texture;
                if (Application.isPlaying) { Destroy(paperFrame); Destroy(texture); }
                else { DestroyImmediate(paperFrame); DestroyImmediate(texture); }
            }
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
            Image backdrop = PrototypeUiKit.Fill(rootRect, new Color32(45, 29, 17, 25), true);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(Cancel);

            panelRect = PrototypeUiKit.NewRect(rootRect, "EventCard");
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 34f);
            panelRect.sizeDelta = new Vector2(CardWidth, CardHeight);
            paperFrame = MakeStationery();
            PaperImage(PrototypeUiKit.Solid(panelRect, "Shadow", 3, 6, CardWidth, CardHeight,
                new Color32(54, 30, 13, 135)));
            var sheet = PrototypeUiKit.Solid(panelRect, "RuledPaper", 0, 0, CardWidth, CardHeight, Paper);
            PaperImage(sheet);
            sheet.raycastTarget = true;
            // An empty spot on the notebook is not a click on the backdrop.
            sheet.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            for (int i = 0; i < 6; i++)
                PrototypeUiKit.Solid(panelRect, "Rule", 10, 31 + i * 24, CardWidth - 20, 1,
                    new Color32(110, 149, 164, 76));
            var tape = PrototypeUiKit.Solid(panelRect, "PaperTape", CardWidth - 45, -8, 58, 23,
                new Color32(225, 175, 98, 218)).rectTransform;
            tape.localRotation = Quaternion.Euler(0, 0, -33f);
            PrototypeUiKit.Solid(tape, "Edge", 0, 21, 58, 2, new Color32(170, 111, 61, 121));
            plane = PrototypeUiKit.Place(panelRect, "FlightSketch", CardWidth - 118, 119, 98, 50);
            DrawPlane(plane);

            portraitImage = PrototypeUiKit.Solid(panelRect, "SpeakerPortrait", 0, 0, 0, 0, Color.white);
            portraitImage.rectTransform.pivot = new Vector2(.5f, 0f);
            portraitImage.rectTransform.anchoredPosition = new Vector2(116f, -179f);
            portraitImage.sprite = null;
            portraitImage.preserveAspect = true;
            portraitImage.gameObject.SetActive(false);

            listenerImage = PrototypeUiKit.Solid(panelRect, "ListenerPortrait", 0, 0, 0, 0, Color.white);
            listenerImage.rectTransform.pivot = new Vector2(.5f, 0f);
            listenerImage.rectTransform.anchoredPosition = new Vector2(CardWidth - 110f, -179f);
            listenerImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            listenerImage.raycastTarget = false;
            listenerImage.preserveAspect = true;
            listenerImage.sprite = null;
            listenerImage.gameObject.SetActive(false);

            var tab = PrototypeUiKit.Solid(panelRect, "Speaker", 26, -22, 120, 48, Brick);
            PaperImage(tab);
            speakerTag = tab.rectTransform;
            speakerName = Label(speakerTag, "SpeakerName", 8, 0, 104, 48, "", 24, Paper, TextAnchor.MiddleCenter);
            speakerName.resizeTextForBestFit = true;
            speakerName.resizeTextMinSize = 16;
            speakerName.resizeTextMaxSize = 24;
            titleText = Label(panelRect, "Title", Pad, 143, 230, ActionHeight, "", 24, Ink);
            placeText = Label(panelRect, "Place", Pad, 143, 80, ActionHeight, "", 24, Ink);
            bodyScrollHint = Label(panelRect, "ScrollNarrative", 0, 6, 190, 24,
                "滚轮 / PgUp PgDn 翻阅", 16, SoftInk, TextAnchor.MiddleRight);

            bodyScroll = ScrollArea("NarrativeViewport", Pad, 30f, CardWidth - Pad * 2f, BodyHeight);
            bodyText = Label(bodyScroll.viewport, "Body", 0, 0, 700, BodyHeight, "", 36, Ink, TextAnchor.UpperLeft);
            bodyText.fontStyle = FontStyle.Normal;
            bodyText.lineSpacing = 1.12f;
            bodyScroll.content = bodyText.rectTransform;

            var hint = PrototypeUiKit.Solid(panelRect, "MoreReplies", ReplyX, -78, 122, 30, Ink);
            PaperImage(hint);
            choiceHeading = hint.rectTransform;
            Label(choiceHeading, "ChoicesHeading", 0, 0, 122, 30, "↑↓  可滚动", 16, Paper, TextAnchor.MiddleCenter);
            choiceScroll = ScrollArea("ChoiceViewport", ReplyX, -144f, ReplyWidth, 100);
            choiceRoot = PrototypeUiKit.Place(choiceScroll.viewport, "Choices", 0, 0, ReplyWidth, 100);
            choiceScroll.content = choiceRoot;
            choiceScroll.scrollSensitivity = ButtonHeight + ButtonGap;

            footer = PrototypeUiKit.Place(panelRect, "Actions", 0, 143, FooterWidth, ActionHeight);
            reasonText = Label(footer, "Reason", 0, 0, 164, ActionHeight, "", 24, Ink, TextAnchor.MiddleRight);
            FooterButton("Cancel", 175, 129, "取消", "Esc", Cancel, false);
            confirmButton = FooterButton("Confirm", 314, 166, "确认", "Enter", ConfirmSelection, true);
            SetConfirmEnabled(false);
            // Fade the notebook and the reply stack together without scaling pixel art or shaking text baselines.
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

        // A single point-sampled nine-slice gives every slip the same two-pixel
        // steps and inset gold edge. The centre stays white for UI colour tints.
        private static Sprite MakeStationery()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x), dy = Mathf.Min(y, size - 1 - y);
                int d = Mathf.Min(Mathf.Min(dx, dy), ((dx / 2 + dy / 2) - 4) * 2);
                if (d < 0) continue;
                pixels[y * size + x] = d < 3 ? new Color32(96, 64, 45, 255)
                    : d < 5 ? new Color32(237, 198, 141, 255)
                    : d == 6 ? new Color32(199, 156, 116, 255)
                    : new Color32(255, 255, 255, 255);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Event stationery", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private void PaperImage(Image image)
        {
            image.sprite = paperFrame;
            image.type = Image.Type.Sliced;
        }

        private static void DrawPlane(RectTransform corner)
        {
            void Pen(float x, float y, float x2, float y2)
            {
                var delta = new Vector2(x2 - x, y2 - y);
                var mark = PrototypeUiKit.Solid(corner, "Fold", x, y, delta.magnitude + 1f, 2f,
                    new Color32(157, 110, 66, 229));
                mark.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-delta.y, delta.x) * Mathf.Rad2Deg);
            }
            Pen(1, 34, 8, 38); Pen(14, 40, 21, 39); Pen(26, 36, 28, 30);
            Pen(24, 27, 20, 28); Pen(21, 33, 27, 35); Pen(33, 35, 41, 31);
            Pen(40, 16, 90, 1); Pen(90, 1, 73, 38); Pen(73, 38, 58, 24);
            Pen(58, 24, 90, 1); Pen(40, 16, 54, 22); Pen(54, 22, 90, 1);
            Pen(54, 22, 53, 33); Pen(53, 33, 60, 27);
        }

        private Button Pressable(RectTransform rect)
        {
            var graphic = PrototypeUiKit.Fill(rect, Color.white, true);
            PaperImage(graphic);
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
            var rect = PrototypeUiKit.Place(footer, id, x, 0, width, ActionHeight);
            var button = Pressable(rect);
            if (primary) Tint(button, Brick, Color.Lerp(Brick, Paper, .11f), Color.Lerp(Brick, Ink, .22f));
            else Tint(button, new Color32(250, 227, 183, 255), Brass, Color.Lerp(Brass, Brick, .15f));
            var label = Label(rect, "Label", 8, 0, 57, ActionHeight, text, 24, Ink, TextAnchor.MiddleCenter);
            var shortcut = Label(rect, "Key", 65, 0, width - 75, ActionHeight, key, 24, Ink, TextAnchor.MiddleCenter);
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
            const float lip = 3f;
            if (index != 0) listHeight += ButtonGap - lip;
            var row = PrototypeUiKit.Place(choiceRoot, "Choice" + index, 0, listHeight, ReplyWidth, ButtonHeight);
            var button = Pressable(row);
            var shadow = row.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0f, -3f);
            shadow.effectColor = new Color32(63, 36, 21, 150);
            const float textWidth = ReplyWidth - 70f;
            var action = Label(row, "Label", 50, 0, textWidth, ButtonHeight, actionLabel, 24, Ink);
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
            var mark = PrototypeUiKit.Place(row, "Selection", 19, (height - 20f) * .5f, 20, 20);
            for (int i = 0; i < 5; i++)
                PrototypeUiKit.Solid(mark, "Tip", i * 3, i * 2, 3, 20 - 4 * i, Brick);
            rows.Add(new RowView { choice = choice, button = button, mark = mark.gameObject,
                top = listHeight, height = height + lip });
            listHeight += height + lip;
            button.onClick.AddListener(() => ClickReply(index, button));
            spawned.Add(row.gameObject);
        }

        private bool CanChoose(int index)
        {
            if (!IsOpen || settled || index < 0 || index >= rows.Count) return false;
            Button button = rows[index].button;
            return button != null && button.isActiveAndEnabled && button.IsInteractable();
        }

        private void ClickReply(int index, Button source)
        {
            // A callback can open the next page synchronously, reusing the same index.
            if (!CanChoose(index) || rows[index].button != source) return;
            if (clickedReply == source && selectedIndex == index)
            {
                ConfirmSelection();
                return;
            }

            SelectChoice(index);
            clickedReply = source;
            reasonText.text = "再点此项确认";
        }

        private void SelectChoice(int index)
        {
            clickedReply = null;
            if (!CanChoose(index))
            {
                return;
            }

            selectedIndex = index;
            RefreshRowVisuals();
            SetConfirmEnabled(true);
            reasonText.text = "已选第" + (index + 1) + "项";
            var row = rows[index];
            float view = choiceScroll.viewport.rect.height;
            float offset = choiceRoot.anchoredPosition.y;
            float shown = row.height >= view ? row.top : Mathf.Clamp(offset, row.top + row.height - view, row.top);
            choiceScroll.StopMovement();
            choiceRoot.anchoredPosition = new Vector2(0f, Mathf.Clamp(shown, 0f, Mathf.Max(0f, listHeight - view)));
        }

        private void ConfirmSelection()
        {
            if (!CanChoose(selectedIndex) || lastConfirmFrame == Time.frameCount)
            {
                return;
            }

            settled = true;
            lastConfirmFrame = Time.frameCount;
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
                // The initial cursor previews the first reply, not a committed answer.
                bool focus = picked || (selectedIndex < 0 && i == 0);
                row.mark.SetActive(focus);
                Tint(row.button, focus ? Brass : Paper,
                    focus ? Color.Lerp(Brass, Paper, .26f) : Color.Lerp(Paper, Brass, .65f),
                    Color.Lerp(Brass, Brick, .24f));
            }
        }

        private void SetConfirmEnabled(bool enabled)
        {
            confirmButton.interactable = enabled;
            confirmText.color = enabled ? Paper : SoftInk;
            confirmKey.color = enabled ? Paper : SoftInk;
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
            public GameObject mark;
            public float top, height;
        }
    }
}
