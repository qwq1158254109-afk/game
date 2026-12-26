using LitMotion;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class MapInteractionPromptView : MonoBehaviour
    {
        // Low-profile key hint: one clear line over the world, with room to grow for warnings.
        private const float PromptBarWidth = 420f;
        private const float PromptBarMinHeight = 40f;
        private const float PromptBarMaxHeight = 96f;
        private const float PromptBarPadding = 8f;
        private const int PromptFontSize = 18;
        private const float PromptLineSpacing = 1.15f;

        // ---- 入场 / 出场动效（LitMotion，2026-10-20 接入） ----
        // 时长刻意压到 0.15s 内：提示栏在移动中会随目标切换反复显隐，
        // 任何"慢动作"都会让操作反馈显得迟钝。
        private const float ShowDuration = 0.14f;
        private const float HideDuration = 0.09f;
        // A short, even offset keeps this context cue from feeling like a panel.
        private const float SlideOffsetY = 6f;

        // Share the campus palette without changing the legacy theme assets or map PPU.
        private static readonly Color32 PromptSurface = new Color32(54, 46, 41, 246);
        private static readonly Color32 PromptEdge = new Color32(209, 185, 156, 162);
        private static readonly Color32 PromptSignal = new Color32(205, 171, 108, 255);
        private static readonly Color32 PromptInk = new Color32(246, 237, 219, 255);

        public UIThemeConfig theme;
        public GameObject panelRoot;
        public PixelPanel panel;
        public CanvasGroup canvasGroup;
        public Text promptText;
        public bool showDefaultWhenIdle;
        public bool debugVisible;
        public bool applyStyleOnAwake = true;

        [Tooltip("用主题里的像素字体（与游戏其它 UI 一致）。关掉则退回内置字体——" +
                 "像素字体在 Canvas 非整数缩放下发虚时的应急开关。")]
        public bool usePixelFont = true;

        // 动效状态：既有 MotionHandle 用来在对象停用时收尾，
        // 也有"当前显示内容"的缓存——RefreshTarget 由玩家控制器每帧调用，
        // 不做这层缓存的话同一条消息会每帧重启一次补间，动效永远播不完。
        private MotionHandle showMotion;
        private MotionHandle slideMotion;
        private float baseAnchoredY;
        private bool visibleState;
        private bool hasState;
        private string lastMessage;
        private bool byDesk;

        private void Awake()
        {
            ResolveReferences();
            if (applyStyleOnAwake)
            {
                ApplyStyle();
            }

            ShowDefault();
        }

        private void OnEnable()
        {
            Canvas.willRenderCanvases += PositionSummerPrompt;
            if (applyStyleOnAwake)
            {
                ApplyStyle();
            }
        }

        /// <summary>
        /// 停用时结束补间；停用期间不能再通过 Hide 排入新补间。
        /// </summary>
        private void OnDisable()
        {
            Canvas.willRenderCanvases -= PositionSummerPrompt;
            CancelActiveMotions();
            // 下次启用时重新开始，避免带着上次的显示状态跳过入场动画。
            hasState = false;
        }

        private void OnDestroy()
        {
            CancelActiveMotions();
        }

        public void ApplyStyle()
        {
            ResolveReferences();
            UIThemeConfig resolved = GameUiStyle.ResolveTheme(theme);
            ApplyCompactLayout();
            if (panel != null)
            {
                panel.theme = resolved;
                panel.variant = GameUiPanelVariant.Dark;
                // 样式归本视图所有：PixelPanel 若保留 applyOnAwake，会在地图 UI 激活时二次
                // 把 PromptText 当标题重刷成 Subtitle/浅色、并把底板换回 panelSprite——
                // 那是「提示栏字色/底板漂移」的另一半根因。置为被动，防再犯。
                panel.applyOnAwake = false;
                // Use a thin keyline with a single small accent; no decorative double frame.
                panel.createBorder = false;
                panel.ApplyStyle();
                if (panel.background != null)
                {
                    GameUiStyle.ApplyPanelSprite(panel.background, null, PromptSurface);
                    EnsureOutline(panel.background, PromptEdge);
                    EnsureGoldAccent(panel.background.rectTransform, PromptSignal);
                }
            }

            // promptBarSprite 接入 UI_New 后是浅色纸面。沿用原来的浅色字（inverseText）
            // 会变成浅底浅字——整条提示栏看上去就是一条空白横条。以面板是否使用贴图
            // 判断底色深浅，贴图在时改用深色正文色。
            bool lightPanel = false;
            GameUiStyle.ApplyPixelText(promptText, resolved, GameUiTextStyle.HintText, !lightPanel);
            if (promptText != null)
            {
                promptText.alignment = TextAnchor.MiddleCenter;
                // 2026-10-17 用户要求「提示栏字体与游戏其它 UI 一致」→ 改回主题像素字体（FusionPixel）。
                // 2026-10-16 那次改用内置字体，是因为像素字体在 Canvas 非整数缩放（1.1523）下
                // 笔画被双线性采样抽掉、看着像横条纹。这次保留字体一致性，同时把字体图集纹理
                // 设成 Point 过滤——最近邻重采样不会再丢笔画，最多是像素块宽窄略不均。
                // 若实机仍嫌糊：Inspector 里把 usePixelFont 关掉即回到内置字体，不用改代码。
                Font themeFont = usePixelFont && resolved.font != null ? resolved.ResolveFont() : null;
                if (themeFont != null)
                {
                    promptText.font = themeFont;
                    EnsurePixelFontFilter(themeFont);
                }
                else
                {
                    promptText.font = ResolvePromptFont(promptText.font);
                }
                promptText.fontSize = PromptFontSize;
                promptText.lineSpacing = PromptLineSpacing;
                // 两行时不允许被裁：撑高由 FitPanelHeightToText 负责。
                promptText.verticalOverflow = VerticalWrapMode.Overflow;
                promptText.color = PromptInk;

                // 样式归本视图所有：PromptText 上的 PixelText 若保留 applyOnAwake，会在地图 UI
                // 被激活时（OnEnable）二次应用它自己的 inverse 样式，把这里刚设好的深色文字
                // 覆盖回浅色（浅底浅字 → 看不清）。置为被动，双保险（prefab 里也已关闭）。
                PixelText pixelText = promptText.GetComponent<PixelText>();
                if (pixelText != null)
                {
                    pixelText.applyOnAwake = false;
                }
            }
        }

        public void ShowDefault()
        {
            if (!showDefaultWhenIdle)
            {
                Hide();
                return;
            }

            ShowMessage(MapInteractionPromptFormatter.BuildDefaultPrompt(debugVisible));
        }

        /// <summary>
        /// 隐藏提示，并清掉「当前显示内容」缓存。
        ///
        /// 只调 SetVisible(false) 不清缓存会连锁出两个故障（2026-10-23 实测）：
        /// 1) visibleState 仍为 true → <see cref="FinishHide"/> 开头就 return，
        ///    面板淡出后不会被 SetActive(false)，留一条 alpha=0 的隐形横条；
        /// 2) lastMessage 还是上一个目标 → 再靠近同一目标时 <see cref="ShowMessage"/>
        ///    的幂等判断命中，直接 return，既不更新文字也不重新显示。
        /// 两者叠加，表现就是「离开后再靠近，提示再也不弹」。
        /// </summary>
        public void Hide()
        {
            if(summerBubble)
            {
                CancelActiveMotions(); if(canvasGroup)canvasGroup.alpha=0f;
                RestoreSummerPrompt(); EnsureVisibleRoot(false); hasState=visibleState=false; lastMessage=null;
                return;
            }
            if (byDesk)
            {
                // A local key hint should disappear with its target, never fly to the footer.
                CancelActiveMotions();
                if (canvasGroup) canvasGroup.alpha = 0f;
                EnsureVisibleRoot(false);
                RestoreFooter();
                visibleState = false;
                hasState = false;
                lastMessage = null;
                return;
            }
            hasState = false;
            lastMessage = null;
            SetVisible(false);
        }

        public void ShowTarget(MapInteractionTarget target)
        {
            if (target == null)
            {
                ShowDefault();
                return;
            }

            if (!TryShowDeskHint(target)) ShowMessage(BuildPromptForTarget(target));
        }

        private bool summerBubble;
        private RectTransform summerKey;
        private MapInteractionTarget summerKeyTarget;
        private string summerKeyMessage;
        private Font originalPromptFont;
        private bool originalPromptBestFit;
        private float summerBubbleWidth,summerBubbleHeight;

        // Only called by the summer branch after the existing facing/range resolver
        // selected a real target. This changes neither world positions nor input.
        internal void ShowSummerTarget(MapInteractionTarget target,string message)
        {
            if(GameplayInputGate.IsBlocked || SceneTransitionManager.HasActiveTransition || SummerWorldMap.IsOpen)
            { Hide();return; }
            if(!target || !target.isActiveAndEnabled || string.IsNullOrWhiteSpace(message))
            { ShowDefault();return; }
            int skip=message.StartsWith("按 E", System.StringComparison.Ordinal)?3:
                message.StartsWith("E ", System.StringComparison.Ordinal)?1:0;
            if(skip==0){ShowMessage(message);return;}
            var rect=ResolvePanelRect();
            var camera=Camera.main;
            if(!rect || !camera || !promptText || !panel || !panel.background || !(rect.parent is RectTransform))
            { ShowMessage(message);return; }
            var vp=camera.WorldToViewportPoint(target.transform.position);
            if(vp.z<=0||vp.x<0||vp.x>1||vp.y<0||vp.y>1){Hide();return;}
            if(!summerBubble||summerKeyTarget!=target||summerKeyMessage!=message||!hasState)
            {
                RestoreFooter(); CancelActiveMotions(); EnsureVisibleRoot(true);
                if(!summerBubble){originalPromptFont=promptText.font;originalPromptBestFit=promptText.resizeTextForBestFit;}
                summerBubble=true;summerKeyTarget=target;summerKeyMessage=message;
                hasState=visibleState=true;lastMessage=message;
                if(canvasGroup){canvasGroup.alpha=1;canvasGroup.interactable=false;canvasGroup.blocksRaycasts=false;}
                SummerHudPrint.Press(panel.background.rectTransform,"paper").raycastTarget=false;
                var border=panel.background.GetComponent<Outline>();if(border)border.enabled=false;
                var accent=panel.background.transform.Find("GoldAccent");if(accent)accent.gameObject.SetActive(false);
                if(!summerKey)
                {
                    summerKey=SummerHudPrint.Plate(rect,"SummerKeycap",5,5,25,25,"blue");
                    var keyLabel=CampusJournalUi.Label(summerKey,"Key",0,0,25,25,"E",17,SummerHudPrint.Pale,TextAnchor.MiddleCenter);
                    SummerHudPrint.Type(keyLabel,17,SummerHudPrint.Pale,TextAnchor.MiddleCenter);
                }
                summerKey.gameObject.SetActive(true);
                var action=message.Substring(skip).TrimStart(' ','·',':','：','，');
                if(string.IsNullOrWhiteSpace(action))action=target.displayName;
                promptText.text=action;
                SummerHudPrint.Type(promptText,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
                promptText.resizeTextForBestFit=false;promptText.lineSpacing=1f;
                summerBubbleWidth=Mathf.Clamp(Mathf.Ceil(promptText.preferredWidth)+48,85,280);
                promptText.rectTransform.anchorMin=Vector2.zero;promptText.rectTransform.anchorMax=Vector2.one;
                promptText.rectTransform.offsetMin=new Vector2(34,3);promptText.rectTransform.offsetMax=new Vector2(-6,-3);
                rect.sizeDelta=new Vector2(summerBubbleWidth,35);
                summerBubbleHeight=Mathf.Max(35,Mathf.Ceil(promptText.preferredHeight)+10);
                rect.sizeDelta=new Vector2(summerBubbleWidth,summerBubbleHeight);
                summerKey.anchoredPosition=new Vector2(5,-Mathf.Round((summerBubbleHeight-25)/2));
            }
            PositionSummerPrompt();
        }

        // Reproject after camera/aspect changes (including render-to-texture
        // viewports) and express the final rectangle as a normalized anchor.
        // This cannot retain stale absolute pixels from a different viewport.
        private void PositionSummerPrompt()
        {
            if(!summerBubble||!summerKeyTarget)return;
            var rect=ResolvePanelRect();var camera=Camera.main;
            if(!rect||!camera||!(rect.parent is RectTransform canvasSpace))return;
            var size=canvasSpace.rect.size;
            if(size.x<=summerBubbleWidth+24||size.y<=summerBubbleHeight+24)return;
            var vp=camera.WorldToViewportPoint(summerKeyTarget.transform.position);
            var view=camera.rect;
            float targetX=(view.x+view.width*vp.x)*size.x,targetY=(view.y+view.height*vp.y)*size.y;
            float x=targetX+18f;if(x+summerBubbleWidth>size.x-12f)x=targetX-summerBubbleWidth-18f;
            x=Mathf.Clamp(x,12f,size.x-summerBubbleWidth-12f);
            float y=Mathf.Clamp(targetY-7f,12f,size.y-summerBubbleHeight-12f);
            if (y+summerBubbleHeight>size.y-121 && (x<190||x+summerBubbleWidth>size.x-284))
                y=size.y-123-summerBubbleHeight;
            if (y<115 && (x<214||x+summerBubbleWidth>size.x-249))y=115;
            y=Mathf.Clamp(y,12f,size.y-summerBubbleHeight-12f);
            var pin=new Vector2(Mathf.Round(x)/size.x,Mathf.Round(y)/size.y);
            if(rect.anchorMin==pin&&rect.anchorMax==pin&&rect.pivot==Vector2.zero&&rect.anchoredPosition==Vector2.zero)return;
            rect.anchorMin=rect.anchorMax=pin;rect.pivot=Vector2.zero;rect.anchoredPosition=Vector2.zero;
        }

        private void RestoreSummerPrompt()
        {
            if(!summerBubble)return;
            summerBubble=false;summerKeyTarget=null;summerKeyMessage=null;
            if(summerKey)summerKey.gameObject.SetActive(false);
            if(panel&&panel.background)
            {
                var b=panel.background.GetComponent<Outline>();if(b)b.enabled=true;
                var accent=panel.background.transform.Find("GoldAccent");if(accent)accent.gameObject.SetActive(true);
            }
            ApplyStyle();
            if(promptText)
            {
                promptText.horizontalOverflow=HorizontalWrapMode.Wrap;
                promptText.resizeTextForBestFit=originalPromptBestFit;
                if(originalPromptFont)promptText.font=originalPromptFont;
            }
            originalPromptFont=null;
        }
        private void LateUpdate()
        {
            if(summerBubble && (GameplayInputGate.IsBlocked||SceneTransitionManager.HasActiveTransition||SummerWorldMap.IsOpen))
                Hide();
        }

        // Move the ordinary prompt only when the real interaction resolver chose one of
        // these two targets. Never create a marker that can trigger an interaction itself.
        private bool TryShowDeskHint(MapInteractionTarget target)
        {
            bool podium = target.interactionId == CampusExerciseDelivery.PodiumId;
            if ((!podium && target.interactionId != CampusWeekSocial.SeatId) || !promptText ||
                target.gameObject.scene.name != "SchoolMapScene" || !target.transform.parent) return false;

            var state = GameBootstrapper.SharedSession;
            bool helping = CampusWeekSocial.CanHelpAtDesk(state);
            if (!helping && !CampusWeekSocial.CanInviteAtDesk(state)) return false;
            var camera = Camera.main;
            var rect = ResolvePanelRect();
            if (!camera || !rect || !camera.TryGetComponent<MapCameraController>(out var view) ||
                !view.followTarget) return false;
            string action;
            if (podium)
            {
                if (!helping || target.interactionRange <= 0) return false;
                action = "E  放上讲台";
            }
            else if (target.TryGetComponent<CampusExerciseDelivery>(out var delivery))
                action = !helping ? "E  看看折角" : delivery.Carrying ? "E  放回原桌" : "E  扶住练习本";
            else return false;

            var surface = target.transform.parent.position + Vector3.up * (podium ? 1.68f : 1.5f);
            Vector3 anchor = camera.WorldToViewportPoint(surface);
            if (anchor.z <= 0 || anchor.x < .04f || anchor.x > .96f || anchor.y < .1f || anchor.y > .9f)
                return false;
            if (!byDesk || !hasState || !visibleState || lastMessage != action)
            {
                CancelActiveMotions();
                EnsureVisibleRoot(true);
                byDesk = hasState = visibleState = true;
                lastMessage = action;
                if (canvasGroup)
                {
                    canvasGroup.interactable = false;
                    canvasGroup.blocksRaycasts = false;
                    canvasGroup.alpha = 1f;
                }
                rect.sizeDelta = new Vector2(142f, 40f);
                promptText.text = action;
                promptText.fontSize = 18;
                promptText.color = PromptInk;
                promptText.raycastTarget = false;
                promptText.rectTransform.offsetMin = new Vector2(8f, 2f);
                promptText.rectTransform.offsetMax = new Vector2(-6f, -2f);
            }
            // Keep the book and the player clear. Normalised anchors survive changes in
            // resolution and canvas scale. If room is tight the default prompt remains safe.
            bool left = view.followTarget.position.x >= surface.x;
            rect.anchorMin = rect.anchorMax = new Vector2(anchor.x, anchor.y);
            rect.pivot = new Vector2(left ? 1f : 0f, .5f);
            rect.anchoredPosition = new Vector2(left ? -54f : 54f, 0f);
            return true;
        }

        private void RestoreFooter()
        {
            if (!byDesk) return;
            byDesk = false;
            ApplyCompactLayout();
            if (!promptText) return;
            promptText.fontSize = PromptFontSize;
            promptText.color = GameUiStyle.ResolveTheme(theme).gold;
        }

        public void ShowMessage(string message)
        {
            if(summerBubble){RestoreSummerPrompt();hasState=false;}
            RestoreFooter();
            bool visible = !string.IsNullOrEmpty(message);

            // 同一状态重复调用直接返回：RefreshTarget 每帧都会走到这里，
            // 内容没变就不该重播动效，否则提示栏会一直"抖动"。
            if (hasState && visibleState == visible && lastMessage == message)
            {
                return;
            }

            hasState = true;
            visibleState = visible;
            lastMessage = message;

            if (promptText != null)
            {
                promptText.text = message;
                FitPanelHeightToText();
            }

            SetVisible(visible);
        }

        /// <summary>
        /// 横条高度随文字行数自适应：按「文字行高 + 上下留白」算，再夹到 [96, 136]。
        /// 高度始终是偶数像素，避免在 Canvas 非整数缩放（1.1523）下出现半像素导致的字体发虚。
        /// </summary>
        private void FitPanelHeightToText()
        {
            RectTransform rect = panelRoot == null ? transform as RectTransform : panelRoot.transform as RectTransform;
            if (rect == null || promptText == null)
            {
                return;
            }

            float needed = promptText.preferredHeight + PromptBarPadding * 2f;
            needed = Mathf.Clamp(needed, PromptBarMinHeight, PromptBarMaxHeight);
            // 取偶：半像素会让内置字体的边缘在非整数缩放下发灰。
            needed = Mathf.Round(needed * 0.5f) * 2f;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, needed);
        }

        public static string BuildPromptForTarget(MapInteractionTarget target)
        {
            if (target == null)
            {
                return MapInteractionPromptFormatter.BuildDefaultPrompt(false);
            }

            if (!string.IsNullOrEmpty(target.promptText))
            {
                return target.promptText;
            }

            if (target.isExitPortal)
            {
                return MapInteractionPromptFormatter.BuildExitPrompt();
            }

            // 剧情对话优先：不消耗时间，提示里也不该出现「消耗 N 小时」。
            if (target.dialogue != null)
            {
                string npcName = string.IsNullOrEmpty(target.displayName) ? "对方" : target.displayName;
                return "按 E：与 " + npcName + " 交谈";
            }

            ActivityData activity = ResolveActivity(target);
            if (activity != null)
            {
                return MapInteractionPromptFormatter.BuildActivityPrompt(
                    ResolveDisplayName(target, activity.displayName),
                    activity.timeCost,
                    MapInteractionPromptFormatter.BuildRewardPreview(activity));
            }

            LocationActionData action = target.locationAction;
            if (action != null)
            {
                return MapInteractionPromptFormatter.BuildActivityPrompt(
                    ResolveDisplayName(target, action.displayName),
                    action.timeCost,
                    MapInteractionPromptFormatter.BuildRewardPreview(action));
            }

            return MapInteractionPromptFormatter.BuildUnavailablePrompt(target.displayName);
        }

        private void SetVisible(bool visible)
        {
            // 状态维护收敛到这里：FinishHide 靠 visibleState 判断「淡出途中是否又被显示」，
            // ShowMessage 的幂等判断也读它。谁调 SetVisible 谁就不必再自己记一遍。
            visibleState = visible;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (visible)
            {
                BeginShow();
            }
            else
            {
                BeginHide();
            }
        }

        // ------------------------------------------------------------------
        // 入场 / 出场动效
        // 三个要点：
        // 1) 用 MotionScheduler.UpdateIgnoreTimeScale。本工程暂停/设置菜单会把
        //    Time.timeScale 置 0，默认调度器走 scaled time，提示栏在暂停界面里
        //    会"卡在半透明"永远播不完。
        // 2) **每次起新补间前必须先取消旧的**。LitMotion 的核心 `Bind` 不会自动
        //    取消绑定同一目标的前一条（见 MotionBuilder.Bind：只是 SetCallbackData
        //    + ScheduleMotion）。不取消的话，往返切换目标时两条补间会并行 Lerp
        //    同一个 alpha / anchoredPosition，画面表现为抖动或停在中间值。
        //    （早先注释写的"按目标绑定天然互斥"是错的，2026-10-20 实测纠正。）
        // 3) 因此句柄不是"记录"而是"责任"：谁起补间谁负责取消。
        //
        // 注意：这里刻意**不使用 LitMotion.Extensions** 的 BindToAlpha /
        // BindToAnchoredPositionY。原因：LitMotion.Extensions 通过 versionDefines
        // 判定本工程满足「com.unity.ugui >= 2.0.0」→ 定义 LITMOTION_SUPPORT_TMP，
        // 其内部引用了 Unity.TextMeshPro 的 TMP_Text。一旦引用该程序集，
        // StudentGrowth.Runtime 就必须连带引用 Unity.TextMeshPro，否则报
        // CS0012: The type 'TMP_Text' is defined in an assembly that is not referenced。
        // 本工程用 uGUI 的 Text、并没有用 TMP，所以直接在核心库上 Bind，
        // 少一层无关依赖（代价只是下面这几个 lambda）。
        // ------------------------------------------------------------------

        private void BeginShow()
        {
            CancelActiveMotions();
            EnsureVisibleRoot(true);
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (canvasGroup != null)
            {
                showMotion = LMotion.Create(canvasGroup.alpha, 1f, ShowDuration)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(canvasGroup, ApplyAlpha);
            }

            RectTransform rect = ResolvePanelRect();
            if (rect != null)
            {
                Vector2 start = new Vector2(rect.anchoredPosition.x, baseAnchoredY - SlideOffsetY);
                Vector2 end = new Vector2(rect.anchoredPosition.x, baseAnchoredY);
                rect.anchoredPosition = start;
                slideMotion = LMotion.Create(start, end, ShowDuration)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(rect, ApplyPosition);
            }
        }

        private void BeginHide()
        {
            CancelActiveMotions();
            // 场景卸载或父节点停用后，外部仍可能请求收起提示。
            // 已不可见的目标直接隐藏，不能在 OnDisable 之后再挂一条淡出。
            if (canvasGroup == null || !isActiveAndEnabled || !canvasGroup.gameObject.activeInHierarchy)
            {
                EnsureVisibleRoot(false);
                return;
            }

            showMotion = LMotion.Create(canvasGroup.alpha, 0f, HideDuration)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(FinishHide)
                .Bind(canvasGroup, ApplyAlpha);

            RectTransform rect = ResolvePanelRect();
            if (rect != null)
            {
                Vector2 start = new Vector2(rect.anchoredPosition.x, rect.anchoredPosition.y);
                Vector2 end = new Vector2(rect.anchoredPosition.x, baseAnchoredY - SlideOffsetY);
                slideMotion = LMotion.Create(start, end, HideDuration)
                    .WithEase(Ease.InQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(rect, ApplyPosition);
            }
        }

        /// <summary>
        /// 淡出结束才真正藏起来。回调里要防"淡出途中又被显示"：
        /// 那时 visibleState 已被翻成 true，不能再关掉，否则提示栏会整条消失。
        /// </summary>
        private void FinishHide()
        {
            if (visibleState || panelRoot == null)
            {
                return;
            }

            panelRoot.SetActive(false);
        }

        // 面板子组件可能先于视图销毁（例如场景卸载）；Unity 的 == null
        // 同时识别原生对象已销毁、但补间仍持有其托管引用的情况。
        private static void ApplyAlpha(float value, CanvasGroup target)
        {
            if (target != null) target.alpha = value;
        }

        private static void ApplyPosition(Vector2 value, RectTransform target)
        {
            if (target != null) target.anchoredPosition = value;
        }

        private void EnsureVisibleRoot(bool visible)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
            else if (promptText != null)
            {
                promptText.gameObject.SetActive(visible);
            }
        }

        private RectTransform ResolvePanelRect()
        {
            if (panelRoot != null)
            {
                return panelRoot.transform as RectTransform;
            }

            return transform as RectTransform;
        }

        private void CancelActiveMotions()
        {
            // 只取消、不归位：接续的补间要**从当前值**起步（中途切目标时表现为平滑衔接）。
            // 归位交给各条补间自己的终值——比如隐藏态的位置由 BeginHide 的终点负责。
            if (showMotion.IsActive())
            {
                showMotion.Cancel();
            }

            if (slideMotion.IsActive())
            {
                slideMotion.Cancel();
            }
        }

        private void ResolveReferences()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            if (panel == null && panelRoot != null)
            {
                panel = panelRoot.GetComponent<PixelPanel>();
                if (panel == null)
                {
                    Image image = panelRoot.GetComponent<Image>();
                    if (image == null)
                    {
                        image = panelRoot.AddComponent<Image>();
                        image.raycastTarget = false;
                    }

                    panel = panelRoot.AddComponent<PixelPanel>();
                    panel.background = image;
                }
            }

            if (canvasGroup == null && panelRoot != null)
            {
                canvasGroup = UiAnimationHelper.EnsureCanvasGroup(panelRoot);
            }

            if (promptText == null && panelRoot != null)
            {
                // 兜底：引用万一丢失，从子节点找回唯一的 Text（提示栏只有一条文字），
                // 保证「横条在、字不在」这类空白提示栏不会再出现。
                promptText = panelRoot.GetComponentInChildren<Text>(true);
            }
        }

        private static Font cachedPromptFont;

        private static Font filteredPixelFont;

        /// <summary>
        /// 像素字体的图集纹理用 Point 过滤：非整数缩放下双线性会把 1px 笔画抽淡，
        /// 最近邻只是像素块宽窄不均，不会丢笔画。动态字体图集重建后会换纹理，
        /// 所以订阅 Font.textureRebuilt 重新贴一次设置。
        /// </summary>
        private static void EnsurePixelFontFilter(Font font)
        {
            if (font == null)
            {
                return;
            }

            if (filteredPixelFont != font)
            {
                filteredPixelFont = font;
                Font.textureRebuilt -= OnPixelFontTextureRebuilt;
                Font.textureRebuilt += OnPixelFontTextureRebuilt;
            }

            ApplyPixelFontFilter(font);
        }

        private static void OnPixelFontTextureRebuilt(Font font)
        {
            if (font == filteredPixelFont)
            {
                ApplyPixelFontFilter(font);
            }
        }

        private static void ApplyPixelFontFilter(Font font)
        {
            Material material = font == null ? null : font.material;
            if (material != null && material.mainTexture != null)
            {
                material.mainTexture.filterMode = FilterMode.Point;
            }
        }

        /// <summary>
        /// 提示栏专用字体：内置字体（Unity 2022+ 为 LegacyRuntime.ttf，旧版为 Arial.ttf）。
        /// 存在的意义见 ApplyStyle 中的说明——像素字体在非整数缩放下的渲染残破问题。
        /// </summary>
        private static Font ResolvePromptFont(Font fallback)
        {
            if (cachedPromptFont != null)
            {
                return cachedPromptFont;
            }

            Font builtin = null;
            try
            {
                builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch
            {
            }

            if (builtin == null)
            {
                try
                {
                    builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch
                {
                }
            }

            cachedPromptFont = builtin != null ? builtin : fallback;
            return cachedPromptFont;
        }

        private void ApplyCompactLayout()
        {
            RectTransform rootRect = panelRoot == null ? transform as RectTransform : panelRoot.transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = new Vector2(0.5f, 0f);
                rootRect.anchorMax = new Vector2(0.5f, 0f);
                rootRect.pivot = new Vector2(0.5f, 0f);
                // 底边距屏底 64（2026-10-17 用户反馈「遮挡视野」下调，原 92）。
                // 下限由底部按键提示条决定：ActionHintBarView 运行时实测 rect = 360×44，
                // anchoredPosition(18,18)、pivot(0,0) → 顶边在 y=62。提示条宽 360 靠左，
                // 与本条（640 居中）在 x 上只有右侧一小段相邻，留 2px 竖向间隙即可不相撞。
                rootRect.anchoredPosition = new Vector2(0f, 64f);
                rootRect.sizeDelta = new Vector2(PromptBarWidth, PromptBarMinHeight);
                // 布局定的 Y 就是动效基准：出入场补间一律以它为终点，
                // 不读取运行中的 anchoredPosition（那会把动画途中值当基准，逐次累积偏移）。
                baseAnchoredY = rootRect.anchoredPosition.y;
            }

            if (promptText != null)
            {
                // 上下留白与左右留白取同一数值（32），并让文字区域严格居中：
                // 先整块按下内边距内缩，再靠 MiddleCenter 垂直居中，
                // 这样单行 / 两行都能保持「上留白 = 下留白」。
                RectTransform textRect = promptText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(PromptBarPadding, PromptBarPadding);
                textRect.offsetMax = new Vector2(-PromptBarPadding, -PromptBarPadding);
            }
        }

        private static void EnsureOutline(Image target, Color color)
        {
            if (target == null)
            {
                return;
            }

            Outline outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = color;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;
        }

        /// <summary>Small brass mark to identify the focused world interaction.</summary>
        private static void EnsureGoldAccent(RectTransform root, Color color)
        {
            if (root == null)
            {
                return;
            }

            Transform existing = root.Find("GoldAccent");
            RectTransform accent;
            if (existing == null)
            {
                GameObject go = new GameObject("GoldAccent", typeof(RectTransform));
                accent = go.transform as RectTransform;
                accent.SetParent(root, false);
                accent.SetAsFirstSibling();
                Image image = go.AddComponent<Image>();
                image.raycastTarget = false;
            }
            else
            {
                accent = existing as RectTransform;
            }

            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.anchoredPosition = new Vector2(3f, 0f);
            accent.sizeDelta = new Vector2(2f, -14f);
            Image accentImage = accent.GetComponent<Image>();
            accentImage.sprite = GameUiStyle.GetSolidSprite();
            accentImage.color = color;
        }

        private static ActivityData ResolveActivity(MapInteractionTarget target)
        {
            if (target == null)
            {
                return null;
            }

            if (target.fallbackActivity != null)
            {
                return target.fallbackActivity;
            }

            return target.locationAction == null ? null : target.locationAction.linkedActivity;
        }

        private static string ResolveDisplayName(MapInteractionTarget target, string fallback)
        {
            if (target != null && !string.IsNullOrEmpty(target.displayName))
            {
                return target.displayName;
            }

            return string.IsNullOrEmpty(fallback) ? "互动" : fallback;
        }

    }
}
