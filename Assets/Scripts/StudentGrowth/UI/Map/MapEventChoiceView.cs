using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 事件选项面板：交互时先让玩家选，再把选择交给调用方结算。
    ///
    /// 背景：<see cref="ActivityController"/> 原来是「自动取第一个满足条件的选项」，
    /// <see cref="MapDialogueView"/> 只是结果卡，玩家没有选择权。这个面板补上前置选择那一步。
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
        private const float ButtonHeight = 36f;
        private const float ButtonGap = 6f;
        private const float ActionHeight = 36f;

        private static MapEventChoiceView instance;

        private GameObject root;
        private RectTransform panelRect;
        private RectTransform cardShadow;
        private RectTransform cancelRect;
        private RectTransform hintRect;
        private Text titleText;
        private Text bodyText;
        private RectTransform choiceRoot;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<EventChoiceData> current = new List<EventChoiceData>();
        private Action<EventChoiceData> onPick;
        private Action onCancel;
        private bool ownsGate;
        private bool legacyInputBlocked;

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
            Action<EventChoiceData> pick, Action cancel)
        {
            if (root == null)
            {
                return;
            }

            onPick = pick;
            onCancel = cancel;
            titleText.text = string.IsNullOrEmpty(title) ? "选择做法" : title;
            bodyText.text = body ?? string.Empty;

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

                current.Add(choice);
                CreateChoiceButton(choice, current.Count - 1);
            }

            FitToChoiceCount(current.Count);
            root.SetActive(true);
            AcquireGate();
        }

        /// <summary>
        /// 面板高度跟着选项数走。
        ///
        /// 原来是固定 460 高、选项区固定 292：4 个选项时最后一个按钮会压到右下角的「取消」上
        /// （选项区底边距面板底只有 8px，而取消按钮占底部 20~56px）。改成按数量算，
        /// 2 个选项时也不会留一大片空白。
        /// </summary>
        private void FitToChoiceCount(int count)
        {
            if (panelRect == null)
            {
                return;
            }

            int safeCount = Mathf.Max(1, count);
            float listHeight = safeCount * ButtonHeight + (safeCount - 1) * ButtonGap;
            // 104 = 标题 + 金线 + 正文；底部留给「提示 + 取消」一行。
            float panelHeight = 104f + listHeight + 12f + ActionHeight + CardPadding;
            panelRect.sizeDelta = new Vector2(CardWidth, panelHeight);
            if (cardShadow != null)
            {
                cardShadow.sizeDelta = new Vector2(CardWidth, panelHeight);
            }

            if (choiceRoot != null)
            {
                choiceRoot.sizeDelta = new Vector2(CardWidth - CardPadding * 2f, listHeight);
            }

            float actionsTop = 104f + listHeight + 12f;
            if (cancelRect != null)
            {
                cancelRect.anchoredPosition = new Vector2(CardWidth - CardPadding - 96f, -actionsTop);
            }

            if (hintRect != null)
            {
                hintRect.anchoredPosition = new Vector2(CardPadding, -actionsTop);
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

            // 数字键 1~4 直接选，键盘玩家不必切鼠标。
            for (int i = 0; i < current.Count && i < 9; i++)
            {
                if (IsKeyPressed(KeyCode.Alpha1 + i, "digit" + (i + 1) + "Key"))
                {
                    Pick(current[i]);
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

            BuildRoomBackdrop(rootRect);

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

            titleText = PrototypeUiKit.Label(panelRect, "Title", CardPadding, 8f, CardWidth - CardPadding * 2f, 22f,
                "选择做法", PrototypeUiKit.SmallSize, PrototypeUiKit.Deep, TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;

            PrototypeUiKit.Solid(panelRect, "TitleRule", CardPadding, 32f, CardWidth - CardPadding * 2f, 1f, PrototypeUiKit.Gold);

            bodyText = PrototypeUiKit.Label(panelRect, "Body", CardPadding, 38f, CardWidth - CardPadding * 2f, 60f,
                string.Empty, PrototypeUiKit.SmallSize, PrototypeUiKit.Deep, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.4f;

            choiceRoot = PrototypeUiKit.Place(panelRect, "Choices", CardPadding, 104f, CardWidth - CardPadding * 2f, 120f);

            Text hint = PrototypeUiKit.Label(panelRect, "Hint", CardPadding, 0f, 200f, ActionHeight,
                "Esc 取消 · 数字键选择", PrototypeUiKit.SmallSize, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            hintRect = hint.rectTransform;

            Button cancelButton = PrototypeUiKit.WoodButton(panelRect, "Cancel",
                CardWidth - CardPadding - 96f, 0f, 96f, ActionHeight, "取消", PrototypeUiKit.SmallSize, Cancel);
            cancelRect = cancelButton.transform as RectTransform;

            PanelIntroEffect.Attach(panelRect.gameObject, 8f);
            root.SetActive(false);
        }

        /// <summary>原型事件页的走廊背景：墙 / 护墙板 / 地板 / 窗 / 海报，纯装饰、不拦点击。</summary>
        private static void BuildRoomBackdrop(RectTransform parent)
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

            PrototypeUiKit.Label(room, "Place", 36f, 36f, 240f, 20f, "校园 · 放学后",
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
            // 原型选项行：木底 + 墨边，左侧「1 选项文字」，右侧金色奖励标签。
            string label = string.IsNullOrEmpty(choice.choiceText) ? ("选项 " + (index + 1)) : choice.choiceText;
            string reward = BuildRewardLine(choice.rewards);
            float rowWidth = CardWidth - CardPadding * 2f;

            RectTransform row = PrototypeUiKit.Place(choiceRoot, "Choice" + index, 0f,
                index * (ButtonHeight + ButtonGap), rowWidth, ButtonHeight);
            Image background = PrototypeUiKit.Fill(row, PrototypeUiKit.Wood, true);
            PrototypeUiKit.AddOutline(row, PrototypeUiKit.Ink, 1f);

            float tagWidth = string.IsNullOrEmpty(reward) ? 0f : 116f;
            Text text = PrototypeUiKit.Label(row, "Label", 8f, 0f,
                rowWidth - 16f - (tagWidth > 0f ? tagWidth + 6f : 0f), ButtonHeight,
                (index + 1) + "  " + label, PrototypeUiKit.SmallSize, PrototypeUiKit.Paper, TextAnchor.MiddleLeft);
            if (!string.IsNullOrEmpty(reward))
            {
                PrototypeUiKit.Label(row, "Tag", rowWidth - tagWidth - 8f, 0f, tagWidth, ButtonHeight,
                    reward, PrototypeUiKit.SmallSize, PrototypeUiKit.Gold, TextAnchor.MiddleRight);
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
            pixel.ApplyStyle();
            text.fontSize = PrototypeUiKit.SmallSize;
            text.color = PrototypeUiKit.Paper;
            PrototypeUiKit.StripPixelText(text);

            button.onClick.AddListener(() => Pick(choice));
            spawned.Add(row.gameObject);
        }

        private void Pick(EventChoiceData choice)
        {
            Action<EventChoiceData> pick = onPick;
            Close();
            pick?.Invoke(choice);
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
    }
}
