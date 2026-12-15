using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>
    /// 剧情对话 UI：底部横条 + 头像 + 说话人 + 正文 + 选项。
    ///
    /// 与 <see cref="MapDialogueView"/> 的区别：那个是「活动结果面板」，显示奖励清单；
    /// 这个是真正的逐句对白播放器，数据源是 <see cref="DialogueData"/>。
    ///
    /// 用法：
    ///   view.Show(dialogueData, () => { /* 播完回调 */ });
    /// 剧情组只负责填 DialogueData 资产，不需要碰这里。
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        internal const float PanelWidth = 900f;
        private const float PanelHeight = 180f;
        private const float PanelBottom = 24f;
        internal const float PanelTop = PanelBottom + PanelHeight;
        private const float PanelLeft = -PanelWidth * 0.5f;
        private const float PortraitSize = 104f;
        // 2026-10-24：3 → 4。原先 BuildOptions 里硬编码 Min(count, 3)，第 4 个选项被静默吞掉。
        private const int MaxVisibleOptions = 4;
        // 2026-11-03 用户反馈：对话栏字号偏小。正文 12→18、说话人 12→16、
        // 选项 12→16；选项行同步 36→40、键帽 24→28，对话框高度不变。
        private const float OptionHeight = 44f;
        private const float OptionSpacing = 6f;
        private const float OptionCardWidth = 484f;
        private const float OptionCardPadding = 12f;
        private const float OptionKickerHeight = 28f;
        private const float OptionKeySize = 28f;
        private const float OptionBottomPadding = 6f;
        // 选项卡右边对齐对话框右边，底边在对话框顶边上方 12px。
        private const float OptionsLeft = PanelLeft + PanelWidth - OptionCardWidth;
        private const float OptionsBottom = PanelTop + 12f;
        private const int BodyFontSize = 20;
        private const int NameFontSize = 18;
        private const int NarrationFontSize = 16;
        private const int OptionFontSize = 16;
        private const float TypewriterCharsPerSecond = 45f;

        public UIThemeConfig theme;
        public GameSessionState sessionState;

        /// <summary>当前对话归属的 NPC（由 DialogueRunner 在 Play 时写入），好感度小心心按它显示。</summary>
        public NpcData currentNpc;

        /// <summary>
        /// 送礼流程中置 true：背包选择器开着，对话面板不能再被点击推进
        /// （否则会把菜单点结束，等玩家挑完道具回来时流程已经散了）。
        /// </summary>
        public bool suppressAdvance;
        public GameObject panelRoot;
        public PixelPanel panelStyle;
        public CanvasGroup canvasGroup;
        public Image portraitImage;
        public Image portraitFrame;
        public Text speakerText;
        public Text bodyText;
        public Text continueHint;
        public Text narrationTag;
        public RectTransform optionsRoot;
        public Button advanceButton;

        private DialogueData currentDialogue;
        private Action onCompleted;
        private int lineIndex = -1;
        private bool typing;
        private Coroutine typeRoutine;
        private readonly List<Button> optionButtons = new List<Button>();
        private Image[] heartImages;
        private RectTransform heartsRoot;
        private GameObject speakerPlate;

        private void Awake()
        {
            ResolveReferences();
        }

        public void BuildDefaultLayout(RectTransform parent)
        {
            if (parent == null || panelRoot != null)
            {
                return;
            }

            RectTransform rootRect = PrototypeUiKit.PlaceBottom(parent, "DialogueView", PanelLeft, PanelBottom, PanelWidth, PanelHeight);
            panelRoot = rootRect.gameObject;

            Image background = PrototypeUiKit.Fill(rootRect, PrototypeUiKit.Paper, true);
            CampusJournalUi.ApplyWindow(background, CampusJournalUi.Cream);
            // 不用 PixelPanel：它的面板贴图带着旧调色板的烘焙颜色，和 9 色平涂冲突。
            panelStyle = null;
            canvasGroup = UiAnimationHelper.EnsureCanvasGroup(rootRect.gameObject);

            // 整条可点：点哪里都算「继续」，和传统 RPG 一致。
            advanceButton = rootRect.gameObject.AddComponent<Button>();
            advanceButton.targetGraphic = background;
            advanceButton.transition = Selectable.Transition.None;
            advanceButton.onClick.AddListener(Advance);

            // 头像 32→48，带 1px 木框；旁白时整块隐藏。
            Image frame = PrototypeUiKit.Solid(rootRect, "PortraitFrame", 24f, 24f, PortraitSize, PortraitSize, PrototypeUiKit.PaperHi);
            PrototypeUiKit.AddOutline(frame.rectTransform, PrototypeUiKit.Wood, 1f);
            portraitFrame = frame;
            portraitImage = CreateImage("Portrait", rootRect, new Vector2(26f, -26f), new Vector2(PortraitSize - 4f, PortraitSize - 4f));

            speakerText = CreateText("Speaker", rootRect, string.Empty, NameFontSize, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(speakerText.rectTransform, new Vector2(84f, -24f), new Vector2(450f, 28f), new Vector2(0f, 1f));

            narrationTag = CreateText("NarrationTag", rootRect, "旁白", NarrationFontSize, FontStyle.Normal, TextAnchor.MiddleLeft);
            narrationTag.color = PrototypeUiKit.WoodDark;
            SetRect(narrationTag.rectTransform, new Vector2(36f, -10f), new Vector2(90f, 24f), new Vector2(0f, 1f));
            narrationTag.gameObject.SetActive(false);

            bodyText = CreateText("Body", rootRect, string.Empty, BodyFontSize, FontStyle.Normal, TextAnchor.UpperLeft);
            bodyText.supportRichText = true;
            bodyText.lineSpacing = 1.35f;
            SetRect(bodyText.rectTransform, new Vector2(84f, -60f), new Vector2(708f, 96f), new Vector2(0f, 1f));

            // 选项卡：右对齐对话框、贴在对话框上方 12px（原型 312,228 288×108）。
            optionsRoot = PrototypeUiKit.PlaceBottom(parent, "Options", OptionsLeft, OptionsBottom, OptionCardWidth, MaxVisibleOptions * (OptionHeight + OptionSpacing) + OptionCardPadding);
            Image optionsBackdrop = PrototypeUiKit.Fill(optionsRoot, PrototypeUiKit.Paper, true);
            CampusJournalUi.ApplyWindow(optionsBackdrop, CampusJournalUi.Paper);
            PrototypeUiKit.Label(optionsRoot, "OptionsKicker", OptionCardPadding, OptionCardPadding,
                OptionCardWidth - OptionCardPadding * 2f, OptionKickerHeight, "选择回应", OptionFontSize, PrototypeUiKit.WoodDark, TextAnchor.MiddleLeft);
            optionsRoot.gameObject.SetActive(false);

            continueHint = CreateText("ContinueHint", rootRect, "▼", BodyFontSize, FontStyle.Bold, TextAnchor.MiddleRight);
            SetRect(continueHint.rectTransform, new Vector2(PanelWidth - 40f, -140f), new Vector2(26f, 26f), new Vector2(0f, 1f));

            ApplyStyle();
            PanelIntroEffect.Attach(panelRoot, 6f);
            EnsureHeartsRow();
            SetVisible(false);
        }

        public void Show(DialogueData dialogue, Action completed = null)
        {
            if (dialogue == null || dialogue.lines == null || dialogue.lines.Count == 0)
            {
                completed?.Invoke();
                return;
            }

            ResolveReferences();
            currentDialogue = dialogue;
            onCompleted = completed;
            lineIndex = -1;
            ShowLine(0);
            SetVisible(true);
            RefreshNpcHearts();
            Sfx.Ui.Open();
        }

        public void Hide()
        {
            StopTypewriter();
            // 选项卡片已经搬到屏幕中央，不在对话框里，收起时必须一起清掉。
            ClearOptions();
            SetVisible(false);
            currentDialogue = null;
            onCompleted = null;
            lineIndex = -1;
        }

        /// <summary>点击/按键推进。正在打字时先补全当前句，不跳句。</summary>
        public void Advance()
        {
            if (currentDialogue == null || suppressAdvance)
            {
                return;
            }

            if (typing)
            {
                CompleteTypewriter();
                return;
            }

            DialogueLine current = CurrentLine();
            if (current != null && current.HasOptions())
            {
                // 有选项时必须先选，点空白不推进，避免误触跳过分支。
                return;
            }

            if (lineIndex + 1 >= currentDialogue.lines.Count)
            {
                Finish();
                return;
            }

            ShowLine(lineIndex + 1);
        }

        private void ShowLine(int index)
        {
            if (currentDialogue == null || index < 0 || index >= currentDialogue.lines.Count)
            {
                Finish();
                return;
            }

            lineIndex = index;
            DialogueLine line = currentDialogue.lines[index];
            Sfx.World.PageFlip();
            RefreshNpcHearts();

            string speaker = StoryText.Format(line.ResolveSpeaker(currentDialogue.speakerName), sessionState);
            bool narration = string.IsNullOrEmpty(speaker);
            if (speakerText != null)
            {
                speakerText.text = speaker;
                speakerText.gameObject.SetActive(!narration);
            }

            if (narrationTag != null)
            {
                narrationTag.gameObject.SetActive(narration);
            }

            Sprite portrait = narration ? null : line.ResolvePortrait(currentDialogue.portrait);
            if (!narration && portrait == null)
            {
                portrait = ResolvePrimaryPortrait(currentDialogue.dialogueId, speaker);
            }
            ApplyPortrait(portrait);
            bool showPortraitColumn = !narration && (portrait != null || currentNpc != null);
            float textLeft = showPortraitColumn ? 152f : 28f;
            if (speakerPlate != null)
            {
                speakerPlate.SetActive(!narration);
                SetRect((RectTransform)speakerPlate.transform, new Vector2(textLeft, -16f),
                    new Vector2(244f, 32f), new Vector2(0f, 1f));
            }
            if (speakerText != null)
            {
                SetRect(speakerText.rectTransform, new Vector2(textLeft + 12f, -16f),
                    new Vector2(220f, 32f), new Vector2(0f, 1f));
            }
            if (bodyText != null)
            {
                bodyText.alignment = TextAnchor.UpperLeft;
                SetRect(bodyText.rectTransform, new Vector2(textLeft, -60f),
                    new Vector2(PanelWidth - textLeft - 24f, 94f), new Vector2(0f, 1f));
            }
            ClearOptions();

            bool hasOptions = line.HasOptions();
            if (continueHint != null)
            {
                continueHint.gameObject.SetActive(!hasOptions);
            }

            // 正文支持 {avg} 之类的占位符（剧情事件要报玩家当前的真实数字），没有占位符时原样显示。
            StartTypewriter(StoryText.Format(line.text, sessionState) ?? string.Empty);

            if (hasOptions)
            {
                BuildOptions(line);
            }
        }

        private DialogueLine CurrentLine()
        {
            if (currentDialogue == null || lineIndex < 0 || lineIndex >= currentDialogue.lines.Count)
            {
                return null;
            }

            return currentDialogue.lines[lineIndex];
        }

        private void StartTypewriter(string fullText)
        {
            StopTypewriter();
            if (bodyText == null)
            {
                return;
            }

            bodyText.text = fullText;
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            typing = true;
            bodyText.text = string.Empty;
            typeRoutine = StartCoroutine(TypeRoutine(fullText));
        }

        private IEnumerator TypeRoutine(string fullText)
        {
            float accumulated = 0f;
            int shown = 0;
            while (shown < fullText.Length)
            {
                accumulated += Time.unscaledDeltaTime * TypewriterCharsPerSecond;
                int target = Mathf.Min(fullText.Length, Mathf.FloorToInt(accumulated));
                if (target > shown)
                {
                    shown = target;
                    bodyText.text = fullText.Substring(0, shown);
                }

                yield return null;
            }

            bodyText.text = fullText;
            typing = false;
            typeRoutine = null;
        }

        private void CompleteTypewriter()
        {
            DialogueLine line = CurrentLine();
            StopTypewriter();
            if (bodyText != null && line != null)
            {
                bodyText.text = StoryText.Format(line.text, sessionState) ?? string.Empty;
            }
        }

        private void StopTypewriter()
        {
            if (typeRoutine != null)
            {
                StopCoroutine(typeRoutine);
                typeRoutine = null;
            }

            typing = false;
        }

        private void BuildOptions(DialogueLine line)
        {
            if (optionsRoot == null || line == null || line.options == null)
            {
                return;
            }

            int visible = Mathf.Min(line.options.Count, MaxVisibleOptions);
            if (visible > 0 && optionsRoot != null)
            {
                float height = OptionCardPadding + OptionKickerHeight + visible * OptionHeight
                    + (visible - 1) * OptionSpacing + OptionBottomPadding;
                optionsRoot.sizeDelta = new Vector2(OptionCardWidth, height);

                SetRect(optionsRoot, new Vector2(OptionsLeft, OptionsBottom),
                    new Vector2(OptionCardWidth, height), BottomCenter);

                optionsRoot.gameObject.SetActive(true);
            }
            if (visible < line.options.Count)
            {
                // 超出上限的选项不会显示，剧情组很难发现——必须在日志里留痕。
                Debug.LogWarning("[DialogueView] 选项数 " + line.options.Count + " 超过上限 "
                    + MaxVisibleOptions + "，多余选项未显示。");
            }
            for (int i = 0; i < visible; i++)
            {
                DialogueOption option = line.options[i];
                if (option == null)
                {
                    continue;
                }

                Button button = CreateOptionButton(option, i);
                optionButtons.Add(button);
            }
        }

        private Button CreateOptionButton(DialogueOption option, int index)
        {
            float width = OptionCardWidth - OptionCardPadding * 2f;
            RectTransform rect = PrototypeUiKit.Place(optionsRoot, "Option_" + index,
                OptionCardPadding, OptionCardPadding + OptionKickerHeight + index * (OptionHeight + OptionSpacing),
                width, OptionHeight);
            Button button = CampusJournalUi.Button(rect);
            RectTransform key = CampusJournalUi.Surface(rect, "Key", 8f, 8f, OptionKeySize, OptionKeySize,
                CampusJournalUi.Wood).rectTransform;
            CampusJournalUi.Label(key, "KeyLabel", 0f, 0f, OptionKeySize, OptionKeySize, (index + 1).ToString(),
                OptionFontSize, CampusJournalUi.Ink, TextAnchor.MiddleCenter);

            bool unlocked = EvaluateRequirements(option.requirements);
            string label = string.IsNullOrEmpty(option.text) ? "（未命名选项）" : option.text;
            if (!unlocked)
            {
                var authoredReason = option.requirements?.Find(condition => condition != null
                    && !string.IsNullOrEmpty(condition.unavailableOptionText)
                    && !EventConditionResolver.IsConditionMet(condition, sessionState));
                if (authoredReason != null)
                {
                    label = authoredReason.unavailableOptionText;
                }
                else
                {
                    string reason = FormatRequirementText(option.requirements);
                    if (!string.IsNullOrEmpty(reason))
                    {
                        label += " · 未满足 " + reason;
                    }
                }
            }

            CampusJournalUi.Label(rect, "Text", 48f, 0f, width - 60f, OptionHeight, label,
                OptionFontSize, unlocked ? CampusJournalUi.Ink : CampusJournalUi.MutedInk, TextAnchor.MiddleLeft);
            button.interactable = unlocked;
            button.onClick.AddListener(() => Choose(option));
            return button;
        }

        private void Choose(DialogueOption option)
        {
            if (option == null || currentDialogue == null)
            {
                return;
            }

            if (!EvaluateRequirements(option.requirements))
            {
                return;
            }

            // 奖励发放交给外部（DialogueRunner），这里只负责回调，避免 UI 直接改存档。
            Sfx.Ui.Confirm();
            onOptionChosen?.Invoke(option);

            if (option.chooseItemAsGift)
            {
                // 2026-10-24 修复：不能现在就跳 nextDialogueId——那会变成
                // 「还没送出就先道谢」。先清掉选项等背包，选中后由 Runner 播收礼对话，
                // 取消则回到本菜单。
                ClearOptions();
                return;
            }

            if (!string.IsNullOrEmpty(option.nextDialogueId))
            {
                onJumpRequested?.Invoke(option.nextDialogueId);
                return;
            }

            Finish();
        }

        /// <summary>玩家选了某个选项。由 DialogueRunner 接过去发奖励。</summary>
        public event Action<DialogueOption> onOptionChosen;

        /// <summary>选项要求跳转到另一段对话。</summary>
        public event Action<string> onJumpRequested;

        private bool EvaluateRequirements(List<EventConditionData> requirements)
        {
            if (requirements == null || requirements.Count == 0)
            {
                return true;
            }

            // 好感度条件需要整张会话状态；sessionState 为空时条件自动通过（与旧行为一致）。
            return EventConditionResolver.AreConditionsMet(requirements, sessionState);
        }

        /// <summary>把条件清单转成一行可读文本，如「压力 ≥ 30、与「图书管理员」好感度 ≥ 10」。</summary>
        private static string FormatRequirementText(List<EventConditionData> requirements)
        {
            if (requirements == null || requirements.Count == 0)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();
            foreach (EventConditionData requirement in requirements)
            {
                if (requirement == null)
                {
                    continue;
                }

                string subject = requirement.subject == ConditionSubject.NpcRelationship
                    ? "与「" + NpcCatalog.DisplayName(requirement.npcId) + "」好感度"
                    : MapInteractionPromptFormatter.FormatStatName(requirement.statKey);
                parts.Add(subject + " " + ComparisonSymbol(requirement.comparison) + " " + requirement.value);
            }

            return string.Join("、", parts.ToArray());
        }

        private static string ComparisonSymbol(ComparisonType comparison)
        {
            switch (comparison)
            {
                case ComparisonType.GreaterOrEqual:
                    return "≥";
                case ComparisonType.LessOrEqual:
                    return "≤";
                case ComparisonType.Equal:
                    return "=";
                case ComparisonType.NotEqual:
                    return "≠";
                default:
                    return "?";
            }
        }

        private void Finish()
        {
            Action callback = onCompleted;
            Hide();
            callback?.Invoke();
        }

        private void ClearOptions()
        {
            optionButtons.Clear();

            if (optionsRoot == null)
            {
                return;
            }

            // 只清选项行，保留常驻的「选择回应」标题。
            for (int i = optionsRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = optionsRoot.GetChild(i);
                if (child.name.StartsWith("Option_"))
                {
                    child.SetParent(null, false);
                    Destroy(child.gameObject);
                }
            }

            optionsRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 好感度小心心（2026-10-24）：头像下方一行 5 颗，每 20 点点亮一颗。
        // 心形是程序生成的 7×6 像素图，不依赖字体字形和美术资源；
        // 对话 UI 预制体与代码构建两条路径都靠 EnsureHeartsRow 兜底。
        // ------------------------------------------------------------------
        private static Sprite heartSprite;
        private static readonly string[] HeartPattern =
        {
            ".##.##.",
            "#######",
            "#######",
            ".#####.",
            "..###..",
            "...#..."
        };

        public void RefreshNpcHearts()
        {
            if (heartImages == null || heartImages.Length == 0)
            {
                return;
            }

            bool show = currentNpc != null
                && !string.IsNullOrEmpty(currentNpc.npcId)
                && sessionState != null;
            if (heartsRoot != null)
            {
                heartsRoot.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            EnsureHeartsRow();
            int value = sessionState.npcRelationships.Get(currentNpc.npcId);
            int filled = Mathf.Clamp(value / 20, 0, heartImages.Length);
            for (int i = 0; i < heartImages.Length; i++)
            {
                heartImages[i].color = i < filled
                    ? PrototypeUiKit.Red
                    : new Color(PrototypeUiKit.Deep.r, PrototypeUiKit.Deep.g, PrototypeUiKit.Deep.b, 0.35f);
            }
        }

        private void EnsureHeartsRow()
        {
            if (heartImages != null && heartImages.Length > 0)
            {
                return;
            }

            RectTransform parent = panelRoot != null
                ? panelRoot.transform as RectTransform
                : transform as RectTransform;
            if (parent == null)
            {
                return;
            }

            GameObject rowObject = new GameObject("NpcHearts", typeof(RectTransform));
            heartsRoot = rowObject.transform as RectTransform;
            heartsRoot.SetParent(parent, false);
            heartsRoot.anchorMin = heartsRoot.anchorMax = new Vector2(0f, 1f);
            heartsRoot.pivot = new Vector2(0f, 1f);
            heartsRoot.anchoredPosition = new Vector2(48f, -132f);
            heartsRoot.sizeDelta = new Vector2(58f, 9f);

            Sprite heart = EnsureHeartSprite();
            heartImages = new Image[5];
            for (int i = 0; i < heartImages.Length; i++)
            {
                GameObject heartObject = new GameObject("Heart_" + i, typeof(RectTransform));
                RectTransform rect = heartObject.transform as RectTransform;
                rect.SetParent(heartsRoot, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(i * 12f, 0f);
                rect.sizeDelta = new Vector2(10f, 9f);
                Image image = heartObject.AddComponent<Image>();
                image.sprite = heart;
                image.raycastTarget = false;
                heartImages[i] = image;
            }

            heartsRoot.gameObject.SetActive(false);
        }

        private static Sprite EnsureHeartSprite()
        {
            if (heartSprite != null)
            {
                return heartSprite;
            }

            int width = HeartPattern[0].Length;
            int height = HeartPattern.Length;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, height - 1 - y, HeartPattern[y][x] == '#' ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            heartSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
            return heartSprite;
        }

        private static Sprite openingMotherPortrait;

        private static Sprite ResolvePrimaryPortrait(string dialogueId, string speaker)
        {
            if (string.IsNullOrEmpty(dialogueId) || (dialogueId != "dialogue_opening_wakeup"
                && !dialogueId.StartsWith("story_", StringComparison.Ordinal)
                && !dialogueId.StartsWith("dialogue_npc_mother_", StringComparison.Ordinal)))
            {
                return null;
            }

            if (speaker == "小满" || speaker == "我")
            {
                return GameArtAssetCatalog.TryGetPortraitSprite("player_pink");
            }

            if (speaker == "妈妈" && openingMotherPortrait == null)
            {
                // 复用已在卧室开场显示的妈妈形象。
                Texture2D texture = Resources.Load<Texture2D>(OpeningCutsceneController.MotherTextureResourcePath);
                if (texture != null)
                {
                    openingMotherPortrait = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(.5f, .5f));
                    openingMotherPortrait.hideFlags = HideFlags.DontSave;
                }
            }

            return speaker == "妈妈" ? openingMotherPortrait : null;
        }

        private void ApplyPortrait(Sprite sprite)
        {
            if (portraitImage != null)
            {
                portraitImage.sprite = sprite;
                portraitImage.enabled = sprite != null;
                portraitImage.preserveAspect = true;
                portraitImage.color = sprite == null ? Color.clear : Color.white;
            }

            if (portraitFrame != null)
            {
                // 边框由子物体画，只关 Image 组件会留下空框，必须整块隐藏。
                portraitFrame.gameObject.SetActive(sprite != null);
                portraitFrame.enabled = sprite != null;
            }
        }

        public void ApplyStyle()
        {
            if (panelStyle != null)
            {
                panelStyle.applyOnAwake = false;
                panelStyle.enabled = false;
            }

            RectTransform panelRect = panelRoot == null ? null : panelRoot.transform as RectTransform;
            Image background = panelRoot == null ? null : panelRoot.GetComponent<Image>();
            if (background != null)
            {
                SetRect(panelRect, new Vector2(PanelLeft, PanelBottom), new Vector2(PanelWidth, PanelHeight), BottomCenter);
                CampusJournalUi.ApplyWindow(background, CampusJournalUi.Cream);
                if (speakerPlate == null && speakerText != null)
                {
                    speakerPlate = CampusJournalUi.Surface(panelRect, "SpeakerPlate", 152f, 16f, 244f, 32f,
                        CampusJournalUi.Wood).gameObject;
                    speakerPlate.transform.SetSiblingIndex(speakerText.transform.GetSiblingIndex());
                }
            }

            if (advanceButton != null)
            {
                advanceButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            if (portraitFrame != null)
            {
                CampusJournalUi.ApplyWindow(portraitFrame, CampusJournalUi.Sage, false);
                SetRect(portraitFrame.rectTransform, new Vector2(24f, -18f),
                    new Vector2(PortraitSize, PortraitSize), new Vector2(0f, 1f));
            }
            if (portraitImage != null && (portraitFrame == null || portraitImage.transform.parent != portraitFrame.transform))
            {
                SetRect(portraitImage.rectTransform, new Vector2(30f, -24f),
                    new Vector2(PortraitSize - 12f, PortraitSize - 12f), new Vector2(0f, 1f));
            }
            if (optionsRoot != null && optionsRoot.TryGetComponent(out Image optionSurface))
            {
                CampusJournalUi.ApplyWindow(optionSurface, CampusJournalUi.Paper);
                Transform kicker = optionsRoot.Find("OptionsKicker");
                ApplyLabelStyle(kicker == null ? null : kicker.GetComponent<Text>(), 15, FontStyle.Bold, CampusJournalUi.MutedInk);
            }

            ApplyLabelStyle(speakerText, NameFontSize, FontStyle.Bold, CampusJournalUi.Ink);
            ApplyLabelStyle(bodyText, BodyFontSize, FontStyle.Normal, CampusJournalUi.Ink);
            ApplyLabelStyle(continueHint, 14, FontStyle.Bold, CampusJournalUi.Accent);
            ApplyLabelStyle(narrationTag, NarrationFontSize, FontStyle.Normal, CampusJournalUi.MutedInk);
            if (continueHint != null)
            {
                continueHint.text = "点击继续  ›";
                SetRect(continueHint.rectTransform, new Vector2(PanelWidth - 106f, -145f),
                    new Vector2(80f, 24f), new Vector2(0f, 1f));
            }
        }

        private static void ApplyLabelStyle(Text label, int fontSize, FontStyle fontStyle, Color color)
        {
            if (label != null)
            {
                label.fontStyle = fontStyle;
                CampusJournalUi.ApplyLabel(label, fontSize, color);
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
        }

        private void ResolveReferences()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            if (panelStyle == null && panelRoot != null)
            {
                panelStyle = panelRoot.GetComponent<PixelPanel>();
            }

            if (canvasGroup == null && panelRoot != null)
            {
                canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panelRoot);
            }
        }

        private static Image CreateImage(string name, RectTransform parent, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = imageObject.transform as RectTransform;
            rect.SetParent(parent, false);
            SetRect(rect, position, size, new Vector2(0f, 1f));

            Image image = imageObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        private static Text CreateText(string name, RectTransform parent, string value, int fontSize, FontStyle fontStyle, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = textObject.transform as RectTransform;
            rect.SetParent(parent, false);

            Text text = textObject.AddComponent<Text>();
            text.text = value;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.font = GameUiStyle.ResolveTheme(null).ResolveFont();
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = PrototypeUiKit.Deep;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 anchor)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, anchor.y > 0.5f ? 1f : 0f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }
    }
}
