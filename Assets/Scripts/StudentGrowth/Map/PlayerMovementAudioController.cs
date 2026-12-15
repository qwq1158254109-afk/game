using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// 按落脚帧播放脚步。玩家持续顶墙、停在菜单或在场景间传送时不应有脚步声。
    /// 没有动画控制器的旧角色仍使用原先序列化的间隔。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RpgPlayerController))]
    public sealed class PlayerMovementAudioController : MonoBehaviour
    {
        [SerializeField] private RpgPlayerController playerController;
        [SerializeField, Range(0.05f, 1f)] private float stepIntervalWalk = 0.42f;
        [SerializeField, Range(0.05f, 1f)] private float stepIntervalRun = 0.28f;

        private Vector2 lastPosition;
        private float nextStep;
        private int previousContact = -1;
        private int previousState;

        private void Awake()
        {
            if (playerController == null) playerController = GetComponent<RpgPlayerController>();
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            previousContact = -1;
            nextStep = 0f;
        }

        // 在 Animator 更新之后读取相位。只在物理位置真的改变时检查接触，
        // 渲染帧之间没有 FixedUpdate 也不会把同一脚误计为两步。
        private void LateUpdate()
        {
            if (playerController == null) return;
            Vector2 position = playerController.body != null ? playerController.body.position : (Vector2)transform.position;
            float travelSquared = (position - lastPosition).sqrMagnitude;
            lastPosition = position;
            if (!playerController.isActiveAndEnabled || !playerController.IsMoving ||
                GameplayInputGate.IsBlocked || Time.deltaTime <= 0f || travelSquared > 1f)
            {
                previousContact = -1;
                return;
            }
            if (travelSquared < 0.000001f) return;

            bool running = playerController.IsRunning;
            var animator = playerController.animator;
            if (animator != null && animator.isActiveAndEnabled && animator.isInitialized &&
                animator.runtimeAnimatorController != null && animator.layerCount > 0)
            {
                // 四向走/跑均为 8 帧循环，0、4 帧换脚。转向、走跑切换时防重音。
                var state = animator.GetCurrentAnimatorStateInfo(0);
                int contact = Mathf.FloorToInt(state.normalizedTime * 2f);
                if (previousState == state.shortNameHash && previousContact == contact) return;
                previousState = state.shortNameHash;
                previousContact = contact;
                if (Time.time < nextStep) return;
                nextStep = Time.time + .145f;
            }
            else
            {
                if (Time.time < nextStep) return;
                nextStep = Time.time + (running ? stepIntervalRun : stepIntervalWalk);
            }
            Sfx.World.Step(running);
        }
    }
}
