using System;
using UnityEngine;

namespace StudentGrowth
{
    [DisallowMultipleComponent]
    public sealed class RpgPlayerController : MonoBehaviour
    {
        // 16 px per footfall at 12 fps and scale 1.25: 1.875 world units/s.
        // Keep the scene base speed for sprinting and the Animator run threshold.
        private const float WalkSpeedScale = 1.875f / 3f;
        public float moveSpeed = 3f;
        public bool canMove = true;
        public Rigidbody2D body;
        public Collider2D bodyCollider;
        public SpriteRenderer spriteRenderer;
        public Animator animator;
        public PlayerFacingInteractor facingInteractor;
        public MapInteractionPromptView promptView;
        public MapInteractionFlowController interactionFlowController;
        public bool useMovementBounds;
        public Vector2 movementMin = new Vector2(-3f, -1.45f);
        public Vector2 movementMax = new Vector2(3f, 1.45f);
        // 2026-11-09：换用与妈妈同一套的 32px 素材后，主角与妈妈同尺寸，视觉缩放恢复 1.0。
        // 字段保留，便于按地图单独调整；碰撞体随 Transform 一起缩放。
        public float visualScale = 1f;
        public KeyCode interactKey = KeyCode.E;
        public KeyCode alternateInteractKey = KeyCode.Space;
        public KeyCode confirmInteractKey = KeyCode.Return;
        public KeyCode runKey = KeyCode.LeftShift;
        public KeyCode alternateRunKey = KeyCode.RightShift;
        public float runSpeedMultiplier = 2f;

        // A room-specific foot surface. Other rooms still use their native 2D colliders.
        public ICampusYardFloor YardFloor { get; set; }
        private Vector2 moveInput;
        private bool isRunning;
        private bool legacyInputBlocked;
        private bool visualScaleApplied;
        private readonly System.Collections.Generic.Dictionary<MapInteractionTarget, SpriteRenderer> interactionHints = new();
        private readonly System.Collections.Generic.HashSet<MapInteractionTarget> hintedNow = new();

        private UnityEngine.SceneManagement.Scene hintScene;

        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public bool IsMoving => canMove && moveInput.sqrMagnitude > 0f;
        public bool IsRunning => IsMoving && isRunning;
        // Scene-owned, just like the yard floor. No persistent edits to either base speed.
        internal SummerWorld StreetRide { get; set; }
        public bool IsCycling => IsRunning && StreetRide && StreetRide.AllowsCycling(this, moveInput);

        private void Awake()
        {
            EnsureComponents();
            ApplyVisualScale();
            SetFacingDirection(FacingDirection);
        }

        /// <summary>
        /// 放大主角后，按视觉半高/半宽收缩移动边界，避免脚或头穿进墙里。
        /// 只在运行时生效，不改场景序列化数据。
        /// </summary>
        private void ApplyVisualScale()
        {
            if (visualScaleApplied)
            {
                return;
            }

            visualScaleApplied = true;
            if (visualScale <= 0f || Mathf.Approximately(visualScale, 1f))
            {
                return;
            }

            transform.localScale = new Vector3(visualScale, visualScale, 1f);
            if (!useMovementBounds)
            {
                return;
            }

            // 角色绘制区约 1.81 世界单位高、1.25 宽（32px @ PPU16，含透明边）。
            float extraHalfHeight = 0.92f * (visualScale - 1f);
            float extraHalfWidth = 0.45f * (visualScale - 1f);
            movementMin = new Vector2(movementMin.x + extraHalfWidth, movementMin.y + extraHalfHeight);
            movementMax = new Vector2(movementMax.x - extraHalfWidth, movementMax.y - extraHalfHeight);
        }

        private void Update()
        {
            ReadMovementInput();
            if (GameplayInputGate.IsBlocked)
            {
                UpdateAnimator();
                return;
            }

            RefreshFacingAndPrompt();
            if (IsInteractPressed())
            {
                TryInteract();
            }

            UpdateAnimator();
        }

        // Preview only known, live interactions inside the opening's maps. The existing
        // targeting rules still decide when E is usable and supply the action's exact label.
        private void LateUpdate()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene != hintScene)
            {
                ClearCampusHints();
                hintScene = scene;
            }
            hintedNow.Clear();
            var state = GameBootstrapper.SharedSession;
            if (!canMove || GameplayInputGate.IsBlocked || PauseMenuRuntime.BlocksGameplayNavigation ||
                SceneTransitionManager.HasActiveTransition || !TaskBoardService.SchoolStart(state) ||
                facingInteractor == null || facingInteractor.targets == null)
            {
                HideStaleCampusHints();
                return;
            }

            foreach (var target in facingInteractor.targets)
            {
                if (target == null || !target.isActiveAndEnabled || target.interactionRange <= 0f ||
                    !CanPreviewCampusTarget(state, target)) continue;
                float range = target.interactionRange + 1.2f;
                if (((Vector2)(target.transform.position - transform.position)).sqrMagnitude > range * range)
                    continue;

                if (!interactionHints.TryGetValue(target, out var mark) || mark == null)
                {
                    var pin = new GameObject("CampusInteractionHint") { hideFlags = HideFlags.DontSave };
                    pin.transform.SetParent(target.transform, false);
                    pin.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    mark = pin.AddComponent<SpriteRenderer>();
                    mark.sprite = GameUiStyle.GetSolidSprite();
                    if (spriteRenderer != null) mark.sortingLayerID = spriteRenderer.sortingLayerID;
                    mark.sortingOrder = 30000;
                    var rim = new GameObject("Rim").AddComponent<SpriteRenderer>();
                    rim.transform.SetParent(pin.transform, false);
                    rim.transform.localScale = Vector3.one * 1.34f;
                    rim.sprite = mark.sprite;
                    rim.color = new Color32(75, 55, 44, 255);
                    rim.sortingLayerID = mark.sortingLayerID;
                    rim.sortingOrder = mark.sortingOrder - 1;
                    interactionHints[target] = mark;
                }

                bool focused = target == facingInteractor.currentTarget;
                mark.transform.position = target.transform.position + new Vector3(0f, .43f, 0f);
                mark.transform.localScale = Vector3.one * (focused ? .18f : .12f);
                mark.color = focused ? new Color32(255, 231, 164, 255) : new Color32(192, 152, 99, 255);
                hintedNow.Add(target);
                if (!mark.gameObject.activeSelf) mark.gameObject.SetActive(true);
            }
            HideStaleCampusHints();
        }

        private void HideStaleCampusHints()
        {
            foreach (var pair in interactionHints)
                if (pair.Value != null && pair.Value.gameObject.activeSelf && !hintedNow.Contains(pair.Key))
                    pair.Value.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            foreach (var hint in interactionHints.Values)
                if (hint != null) hint.gameObject.SetActive(false);
        }

        private void OnDestroy() => ClearCampusHints();

        private void ClearCampusHints()
        {
            foreach (var hint in interactionHints.Values)
                if (hint != null)
                {
                    hint.gameObject.SetActive(false);
                    Destroy(hint.gameObject);
                }
            interactionHints.Clear();
        }

        private static bool CanPreviewCampusTarget(GameSessionState state, MapInteractionTarget target)
        {
            if (CampusFieldPractice.IsTarget(target)) return true;
            switch (target.interactionId)
            {
                case CampusWindowWipe.PointId:
                    return CampusWindowWipe.Available(state) && !CampusWindowWipe.Touched(state);
                case CampusWeekSocial.SeatId:
                    return CampusWeekSocial.CanGreet(state) || CampusWeekSocial.CanInviteAtDesk(state)
                        || CampusWeekSocial.CanHelpAtDesk(state) || CampusWeekSocial.DueNow(state)
                        || CampusEncounterRoute.PeerDue(state);
                case CampusWeekBookShelf.PointId:
                    return CampusWeekBookShelf.Available(state);
                default:
                    if (target.GetComponent<RoomDoor>() != null || target.isExitPortal) return true;
                    string action = target.interactionPoint?.actionId;
                    string scene = target.gameObject.scene.name;
                    var period = CampusWeekV2.Moment(state);
                    int day = CampusWeekV2.Day(state);
                    if (scene == "SchoolMapScene" && period == TimePeriod.Afternoon)
                    {
                        if (action == "activity_school_teacher_help" || action == "school_teacher_help")
                            return (day == 1 || day == 4) && !state.HasStoryFlag("campus_week_v2_teacher");
                        if (action == "activity_school_class_study" || action == "school_blackboard_study")
                            return CampusWeekMapProps.ShowSlip(state);
                    }
                    if (scene == "HomeStudyRoomScene")
                        return action == "activity_home_desk_plan" && CampusWeekV2.IsFreeBlock(state);
                    return scene == "HomeBedroomScene" && action == "activity_home_rest_early_sleep"
                        && (period == TimePeriod.Night || CampusWeekV2.IsRecapDue(state));
            }
        }

        private void FixedUpdate()
        {
            if (!canMove || moveInput.sqrMagnitude <= 0f)
            {
                return;
            }

            EnsureComponents();
            float speed = moveSpeed * (isRunning ? GetMoveSpeedMultiplier() : WalkSpeedScale);
            if (IsCycling) speed *= 1.5f;
            Vector2 nextPosition = ClampMovePosition(body.position + moveInput * speed * Time.fixedDeltaTime);
            if (YardFloor != null) nextPosition = YardFloor.Walk(body.position, nextPosition);
            body.MovePosition(nextPosition);
        }

        public void SetFacingDirection(Vector2 direction)
        {
            FacingDirection = MapFacingInteractionUtility.ToCardinal(direction, FacingDirection);
            if (facingInteractor != null)
            {
                facingInteractor.SetFacingDirection(FacingDirection);
            }
        }

        public void TeleportTo(Vector2 position)
        {
            EnsureComponents();
            position = ClampMovePosition(position);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }

        public Vector2 ClampMovePosition(Vector2 position)
        {
            if (!useMovementBounds)
            {
                return position;
            }

            return new Vector2(
                Mathf.Clamp(position.x, movementMin.x, movementMax.x),
                Mathf.Clamp(position.y, movementMin.y, movementMax.y));
        }

        private void ReadMovementInput()
        {
            moveInput = Vector2.zero;
            isRunning = false;
            if (!canMove || GameplayInputGate.IsBlocked)
            {
                return;
            }

            if (IsKeyHeld(KeyCode.A, "aKey") || IsKeyHeld(KeyCode.LeftArrow, "leftArrowKey"))
            {
                moveInput.x -= 1f;
            }

            if (IsKeyHeld(KeyCode.D, "dKey") || IsKeyHeld(KeyCode.RightArrow, "rightArrowKey"))
            {
                moveInput.x += 1f;
            }

            if (IsKeyHeld(KeyCode.W, "wKey") || IsKeyHeld(KeyCode.UpArrow, "upArrowKey"))
            {
                moveInput.y += 1f;
            }

            if (IsKeyHeld(KeyCode.S, "sKey") || IsKeyHeld(KeyCode.DownArrow, "downArrowKey"))
            {
                moveInput.y -= 1f;
            }

            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            isRunning = moveInput.sqrMagnitude > 0f && IsRunHeld();
        }

        private void RefreshFacingAndPrompt()
        {
            if (moveInput.sqrMagnitude > 0f)
            {
                SetFacingDirection(moveInput);
            }

            if (facingInteractor == null)
            {
                return;
            }

            MapInteractionTarget target = facingInteractor.RefreshCurrentTarget(transform.position);
            if (interactionFlowController != null)
            {
                interactionFlowController.RefreshTarget(target);
            }
            else if (promptView != null)
            {
                promptView.ShowTarget(target);
            }
        }

        private void TryInteract()
        {
            if (facingInteractor == null)
            {
                if (promptView != null)
                {
                    promptView.ShowMessage("没有面向可互动对象。");
                }

                return;
            }

            MapInteractionTarget target = facingInteractor.currentTarget;
            if (interactionFlowController != null && interactionFlowController.TryBeginInteraction(target))
            {
                return;
            }

            LocationActionExecutionResult result = facingInteractor.TryInteractCurrent();
            if (promptView != null && result != null)
            {
                promptView.ShowMessage(result.message);
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            SetAnimatorFloat("MoveX", FacingDirection.x);
            SetAnimatorFloat("MoveY", FacingDirection.y);
            float speed = moveInput.magnitude;
            // Coast in the existing side pose; do not play running strides through a bicycle.
            bool isMoving = speed > 0f && !IsCycling;
            SetAnimatorFloat("Speed", isMoving ? GetMoveSpeedMultiplier() : 0f);
            SetAnimatorBool("Moving", isMoving);
            SetAnimatorBool("IsMoving", isMoving);
        }

        private float GetMoveSpeedMultiplier()
        {
            return isRunning ? Mathf.Max(1f, runSpeedMultiplier) : 1f;
        }

        private void SetAnimatorFloat(string parameterName, float value)
        {
            if (HasAnimatorParameter(parameterName, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(parameterName, value);
            }
        }

        private void SetAnimatorBool(string parameterName, bool value)
        {
            if (HasAnimatorParameter(parameterName, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(parameterName, value);
            }
        }

        private bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                if (parameter.type == type && parameter.name == parameterName)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsInteractPressed()
        {
            return IsKeyPressed(interactKey, "eKey")
                || IsKeyPressed(alternateInteractKey, "spaceKey")
                || IsKeyPressed(confirmInteractKey, "enterKey");
        }

        private bool IsRunHeld()
        {
            return IsKeyHeld(runKey, "leftShiftKey")
                || IsKeyHeld(alternateRunKey, "rightShiftKey");
        }

        private bool IsKeyHeld(KeyCode legacyKey, string inputSystemKey)
        {
            if (!legacyInputBlocked)
            {
                try
                {
                    if (Input.GetKey(legacyKey))
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    legacyInputBlocked = true;
                }
            }

            return ReadInputSystemKey(inputSystemKey, "isPressed");
        }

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
            if (keyboard == null)
            {
                return false;
            }

            object key = keyboardType.GetProperty(keyPropertyName)?.GetValue(keyboard, null);
            if (key == null)
            {
                return false;
            }

            object value = key.GetType().GetProperty(statePropertyName)?.GetValue(key, null);
            return value is bool pressed && pressed;
        }

        private void EnsureComponents()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
            }

            body.gravityScale = 0f;
            body.freezeRotation = true;

            if (bodyCollider == null)
            {
                bodyCollider = GetComponent<Collider2D>();
            }

            if (bodyCollider == null)
            {
                CapsuleCollider2D capsule = gameObject.AddComponent<CapsuleCollider2D>();
                capsule.size = new Vector2(0.45f, 0.72f);
                capsule.offset = new Vector2(0f, -0.08f);
                bodyCollider = capsule;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (facingInteractor == null)
            {
                facingInteractor = GetComponent<PlayerFacingInteractor>();
            }

            if (interactionFlowController == null)
            {
                interactionFlowController = FindAnyObjectByType<MapInteractionFlowController>();
            }
        }
    }
}
