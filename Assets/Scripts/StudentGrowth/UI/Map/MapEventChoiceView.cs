using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 事件选项面板：按 640×480 原型的「事件交互」页实现两步选择——
    /// 先点选项（纸底金框高亮），再点「确认」把选择交给调用方结算。
    ///
    /// 版面：走廊背景（墙 / 护墙板 / 地板 / 窗 / 海报）+ 中央偏上纸卡（1.5× 后 360×240 起），
    /// 卡片内依次是标题 / 金线 / 正文 / 选项 / 底部「已选提示 + 确认」。
    ///
    /// 复用约定：代码搭建、走 UIThemeConfig 主题、打开时占用 GameplayInputGate。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapEventChoiceView : MonoBehaviour
    {
        // 640×480 原型 → 1280×720（1.5×）：事件卡 240×160 → 360×240，选项行 24 → 36。
        private const float CardWidth = 360f;
        private const float CardLeft = 300f;
        private const float CardTop = 96f;
        private const float CardPadding = 12f;
        private const float TitleTop = 12f;
        private const float TitleHeight = 30f;
        private const float TitleSize = 24f;
        private const float RuleTop = 42f;
        private const float BodyTop = 50f;
        private const float BodyMinHeight = 54f;
        private const float BodyMaxHeight = 240f;
        private const float ButtonHeight = 36f;
        private const float ButtonGap = 6f;
        private const float ActionHeight = 36f;
        private const float ConfirmWidth = 96f;
        private const float TagWidth = 150f;

        private static MapEventChoiceView instance;

        private GameObject root;
        private RectTransform panelRect;
        private RectTransform cardShadow;
        private RectTransform reasonRect;
        private RectTransform confirmRect;
        private Text titleText;
        private Text bodyText;
        private Text placeText;
        private Text reasonText;
        private Text confirmText;
        private Button confirmButton;
        private RectTransform choiceRoot;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<EventChoiceData> current = new List<EventChoiceData>();
        private readonly List<RowView> rows = new List<RowView>();
        private int selectedIndex = -1;
        private Action<EventChoiceData> onPick;
        private Action onCancel;
        private bool ownsGate;
        private bool legacyInputBlocked;
        private bool settled;

        private const string DefaultPlace = "校园 · 放学后";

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
            Action<EventChoiceData> pick, Action cancel, string place = null)
        {
            if (root == null)
            {
                return;
            }

            onPick = pick;
            onCancel = cancel;
            titleText.text = string.IsNullOrEmpty(title) ? "选择做法" : title;
            bodyText.text = body ?? string.Empty;
            if (placeText != null)
            {
                placeText.text = string.IsNullOrEmpty(place) ? DefaultPlace : place;
            }

            selectedIndex = -1;
            settled = false;
            reasonText.text = "先选择一个倾向";
            SetConfirmEnabled(false);

            ClearChoices();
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

            FitToChoiceCount(current.Count);
            RefreshRowVisuals();
            root.SetActive(true);
            AcquireGate();
        }

        /// <summary>
        /// 面板高度跟着正文与选项数走：正文按实际换行后的高度（54~240 之间），
        /// 长文优先完整显示；选项区在其下 8px，底部固定留「提示 + 确认」一行。
        /// 2 个选项短正文时整张卡约 238 高，长正文会向下长高而不是裁字。
        /// </summary>
        private void FitToChoiceCount(int count)
        {
            if (panelRect == null)
            {
                return;
            }

            int safeCount = Mathf.Max(1, count);
            float bodyHeight = Mathf.Clamp(bodyText.preferredHeight, BodyMinHeight, BodyMaxHeight);
            bodyText.rectTransform.sizeDelta = new Vector2(CardWidth - CardPadding * 2f, bodyHeight);

            float optionsTop = BodyTop + bodyHeight + 8f;
            float listHeight = safeCount * ButtonHeight + (safeCount - 1) * ButtonGap;
            float panelHeight = optionsTop + listHeight + 10f + ActionHeight + CardPadding;
            float actionsTop = panelHeight - CardPadding - ActionHeight;

            panelRect.sizeDelta = new Vector2(CardWidth, panelHeight);
            if (cardShadow != null)
            {
                cardShadow.sizeDelta = new Vector2(CardWidth, panelHeight);
            }

            if (choiceRoot != null)
            {
                choiceRoot.anchoredPosition = new Vector2(CardPadding, -optionsTop);
                choiceRoot.sizeDelta = new Vector2(CardWidth - CardPadding * 2f, listHeight);
            }

            if (reasonRect != null)
            {
                reasonRect.anchoredPosition = new Vector2(CardPadding, -actionsTop);
            }

            if (confirmRect != null)
            {
                confirmRect.anchoredPosition = new Vector2(CardWidth - CardPadding - ConfirmWidth, -actionsTop);
            }
        }

        public void Close()
        {
            if (root != null)
            {
                root.SetActive(false);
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

            // 数字键 1~4 选中选项；回车确认，和原型的「先选再确认」一致。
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
            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform rootRect = PrototypeUiKit.NewRect(transform as RectTransform, "ChoiceRoot");
            Stretch(rootRect);
            root = rootRect.gameObject;

            placeText = BuildRoomBackdrop(rootRect);

            // 透明遮罩：点卡片外面取消，但不压暗原型里的墙面与地板。
            Image backdropImage = PrototypeUiKit.Fill(rootRect, new Color(0f, 0f, 0f, 0f), true);
            Button backdropButton = backdropImage.gameObject.AddComponent<Button>();
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.onClick.AddListener(Cancel);

            RectTransform shadow = PrototypeUiKit.Place(rootRect, "CardShadow", CardLeft + 6f, CardTop + 6f, CardWidth, 240f);
            PrototypeUiKit.Fill(shadow, new Color(PrototypeUiKit.Ink.r, PrototypeUiKit.Ink.g, PrototypeUiKit.Ink.b, 0.35f), false);
            cardShadow = shadow;

            panelRect = PrototypeUiKit.Place(rootRect, "EventCard", CardLeft, CardTop, CardWidth, 240f);
            Image background = PrototypeUiKit.Fill(panelRect, PrototypeUiKit.Paper, true);
            PrototypeUiKit.ApplyPaper(background);

            titleText = PrototypeUiKit.Label(panelRect, "Title", CardPadding, TitleTop,
                CardWidth - CardPadding * 2f, TitleHeight, "选择做法", (int)TitleSize, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;
            // 这套像素字体 24 号的行高超过 30px，默认 Truncate 会把整行标题裁掉；
            // 原型标题是 white-space:nowrap，这里同样固定单行、允许溢出。
            titleText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;

            PrototypeUiKit.Solid(panelRect, "TitleRule", CardPadding, RuleTop, CardWidth - CardPadding * 2f, 1f, PrototypeUiKit.Gold);

            bodyText = PrototypeUiKit.Label(panelRect, "Body", CardPadding, BodyTop, CardWidth - CardPadding * 2f,
                BodyMinHeight, string.Empty, PrototypeUiKit.SmallSize, PrototypeUiKit.Deep, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.3f;

            choiceRoot = PrototypeUiKit.Place(panelRect, "Choices", CardPadding, BodyTop + BodyMinHeight + 8f,
                CardWidth - CardPadding * 2f, ButtonHeight * 2f + ButtonGap);

            reasonText = PrototypeUiKit.Label(panelRect, "Reason", CardPadding, 0f,
                CardWidth - CardPadding * 2f - ConfirmWidth - 8f, ActionHeight,
                "先选择一个倾向", PrototypeUiKit.SmallSize, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            reasonRect = reasonText.rectTransform;

            confirmButton = PrototypeUiKit.WoodButton(panelRect, "Confirm",
                CardWidth - CardPadding - ConfirmWidth, 0f, ConfirmWidth, ActionHeight,
                "确认", PrototypeUiKit.SmallSize, ConfirmSelection);
            confirmRect = confirmButton.transform as RectTransform;
            confirmText = confirmButton.GetComponentInChildren<Text>(true);
            SetConfirmEnabled(false);

            PanelIntroEffect.Attach(panelRect.gameObject, 8f);
            root.SetActive(false);
        }

        /// <summary>原型事件页的走廊背景：墙 / 护墙板 / 地板 / 窗 / 海报，纯装饰、不拦点击。</summary>
        private static Text BuildRoomBackdrop(RectTransform parent)
        {
            RectTransform room = PrototypeUiKit.NewRect(parent, "RoomBackdrop");
            Stretch(room);

            PrototypeUiKit.Solid(room, "Wall", 0f, 0f, PrototypeUiKit.CanvasWidth, 480f, PrototypeUiKit.Paper);
            PrototypeUiKit.Solid(room, "Wainscot", 0f, 444f, PrototypeUiKit.CanvasWidth, 36f, PrototypeUiKit.Tan);
            PrototypeUiKit.AddOutline(room.Find("Wainscot") as RectTransform, PrototypeUiKit.Deep, 1f);
            PrototypeUiKit.Solid(room, "Floor", 0f, 480f, PrototypeUiKit.CanvasWidth, 240f, PrototypeUiKit.Wood);

            for (int i = 0; i < 3; i++)
            {
                PrototypeUiKit.Solid(room, "FloorLine" + i, 0f, 528f + i * 72f, PrototypeUiKit.CanvasWidth, 1f, PrototypeUiKit.WoodDark);
            }

            // 窗 128×96 → 192×144。
            Image window = PrototypeUiKit.Solid(room, "Window", 648f, 96f, 192f, 144f, PrototypeUiKit.PaperHi);
            PrototypeUiKit.AddOutline(window.rectTransform, PrototypeUiKit.Wood, 2f);
            PrototypeUiKit.Solid(window.rectTransform, "WindowV", 95f, 2f, 1f, 140f, PrototypeUiKit.Wood);
            PrototypeUiKit.Solid(window.rectTransform, "WindowH", 2f, 64f, 188f, 1f, PrototypeUiKit.Wood);

            // 海报 64×80 → 96×120。
            Image poster = PrototypeUiKit.PaperBox(room, "Poster", 144f, 120f, 96f, 120f);
            PrototypeUiKit.AddOutline(poster.rectTransform, PrototypeUiKit.WoodDark, 1f);
            PrototypeUiKit.Solid(poster.rectTransform, "PosterLine1", 18f, 24f, 60f, 6f, PrototypeUiKit.WoodDark);
            PrototypeUiKit.Solid(poster.rectTransform, "PosterLine2", 18f, 39f, 48f, 6f, PrototypeUiKit.Gold);

            return PrototypeUiKit.Label(room, "Place", 36f, 36f, 240f, 20f, DefaultPlace,
                PrototypeUiKit.SmallSize, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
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
            // 原型选项行：木底 + 墨边；选中后换纸底 + 金框 + 深字。
            string label = string.IsNullOrEmpty(choice.choiceText) ? ("选项 " + (index + 1)) : choice.choiceText;
            string reward = BuildRewardLine(choice.rewards);
            bool risk = IsRiskChoice(choice);
            float rowWidth = CardWidth - CardPadding * 2f;

            RectTransform row = PrototypeUiKit.Place(choiceRoot, "Choice" + index, 0f,
                index * (ButtonHeight + ButtonGap), rowWidth, ButtonHeight);
            Image background = PrototypeUiKit.Fill(row, PrototypeUiKit.Wood, true);
            PrototypeUiKit.ApplyWood(background);

            float tagWidth = string.IsNullOrEmpty(reward) ? 0f : TagWidth;
            Text text = PrototypeUiKit.Label(row, "Label", 10f, 0f,
                rowWidth - 20f - (tagWidth > 0f ? tagWidth + 6f : 0f), ButtonHeight,
                label, PrototypeUiKit.SmallSize, PrototypeUiKit.Paper, TextAnchor.MiddleLeft);
            Text tag = null;
            if (!string.IsNullOrEmpty(reward))
            {
                tag = PrototypeUiKit.Label(row, "Tag", rowWidth - tagWidth - 10f, 0f, tagWidth, ButtonHeight,
                    reward, 10, risk ? PrototypeUiKit.Red : PrototypeUiKit.Gold, TextAnchor.MiddleRight);
            }

            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;

            PixelButton pixel = row.gameObject.AddComponent<PixelButton>();
            pixel.applyOnAwake = false;
            pixel.solidBackground = true;
            pixel.solidNormal = PrototypeUiKit.Wood;
            pixel.solidHover = PrototypeUiKit.Tan;
            pixel.solidDisabled = PrototypeUiKit.WoodDark;
            pixel.background = background;
            pixel.labelText = text;
            pixel.animateScale = false;
            pixel.hoverOnlyVisual = true;
            pixel.ApplyStyle();
            text.fontSize = PrototypeUiKit.SmallSize;
            text.color = PrototypeUiKit.Paper;
            PrototypeUiKit.StripPixelText(text);

            RowView view = new RowView
            {
                choice = choice,
                background = background,
                label = text,
                tag = tag,
                risk = risk,
                pixel = pixel
            };
            int rowIndex = rows.Count;
            rows.Add(view);
            button.onClick.AddListener(() => SelectChoice(rowIndex));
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
            reasonText.text = "已选：" + Compact(rows[index].choice.choiceText, 16);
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
                RowView row = rows[i];
                bool selected = i == selectedIndex;
                row.pixel.solidNormal = selected ? PrototypeUiKit.Paper : PrototypeUiKit.Wood;
                row.pixel.solidHover = selected ? PrototypeUiKit.PaperHi : PrototypeUiKit.Tan;
                row.pixel.RefreshSelectionVisual();
                PrototypeUiKit.AddOutline((RectTransform)row.background.rectTransform,
                    selected ? PrototypeUiKit.Gold : PrototypeUiKit.Ink, 1f);
                row.label.color = selected ? PrototypeUiKit.Deep : PrototypeUiKit.Paper;
                if (row.tag != null)
                {
                    row.tag.color = selected ? PrototypeUiKit.WoodDark : row.risk ? PrototypeUiKit.Red : PrototypeUiKit.Gold;
                }
            }
        }

        private void SetConfirmEnabled(bool enabled)
        {
            if (confirmButton == null)
            {
                return;
            }

            confirmButton.interactable = enabled;
            PixelButton pixel = confirmButton.GetComponent<PixelButton>();
            if (pixel != null)
            {
                pixel.RefreshSelectionVisual();
            }

            if (confirmText != null)
            {
                confirmText.color = enabled ? PrototypeUiKit.Paper : PrototypeUiKit.Tan;
            }
        }

        private void ClearChoices()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null)
                {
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

        private static string Compact(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "已选择";
            }

            return value.Length <= maxLength ? value : value.Substring(0, Mathf.Max(0, maxLength - 1)) + "…";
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
                    return reward.targetStat + " +" + reward.value;
                case RewardType.ReducePlayerStat:
                    return reward.targetStat + " -" + reward.value;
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
            public Image background;
            public Text label;
            public Text tag;
            public bool risk;
            public PixelButton pixel;
        }
    }
}
