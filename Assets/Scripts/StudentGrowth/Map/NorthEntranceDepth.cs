using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// Local renderer-only depth for the North entrance. The player, footprints, doors,
    /// camera and movement remain owned by the existing map. Moving away lets the
    /// ordinary scene sorter take over on the same frame.
    /// </summary>
    [DefaultExecutionOrder(650)]
    [DisallowMultipleComponent]
    public sealed class NorthEntranceDepth : MonoBehaviour
    {
        public const int BaseOrder = 2200;
        public const float OrdersPerWorldUnit = 100f;
        public static readonly Rect PilotBounds = Rect.MinMaxRect(-32.6f, 7.45f, -4.6f, 18.05f);
        public FullscreenMapSceneController map;
        private SpriteRenderer previousRenderer;
        private int previousOriginal;
        private int previousObserved;

        public static int AtFoot(float y) => MapObjectYSorter.CalculateSortingOrder(y, BaseOrder, OrdersPerWorldUnit);

        private void LateUpdate()
        {
            if (!map || !map.playerController) { RestorePreviousSprite(); return; }
            var p = map.playerController;
            if (!p.spriteRenderer || !p.bodyCollider) { RestorePreviousSprite(); return; }
            var body = p.bodyCollider.bounds;
            var foot = new Vector2(body.center.x, body.min.y);
            if (!PilotBounds.Contains(foot)) { RestorePreviousSprite(); return; }
            var sprite = p.spriteRenderer;
            if (previousRenderer != sprite)
            {
                RestorePreviousSprite();
                previousRenderer = sprite;
                previousOriginal = sprite.sortingOrder;
            }
            if (sprite.sortingOrder != previousObserved) previousOriginal = sprite.sortingOrder;
            previousObserved = AtFoot(foot.y);
            sprite.sortingOrder = previousObserved;
        }

        private void RestorePreviousSprite()
        {
            // A different scene or its ordinary sorter may already have updated the
            // persistent player's order. Never write an old scene's value over it.
            if (previousRenderer && previousRenderer.sortingOrder == previousObserved)
                previousRenderer.sortingOrder = previousOriginal;
            previousRenderer = null;
            previousObserved = int.MinValue;
        }

        private void OnDisable() => RestorePreviousSprite();
    }
}
