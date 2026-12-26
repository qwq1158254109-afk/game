using UnityEngine;
using static StudentGrowth.SummerWorldLayout;

namespace StudentGrowth
{
    internal sealed partial class SummerWorldInk
    {
        internal static SummerWorldInk RepairedBike()
        {
            var bike = new SummerWorldInk("Repaired bicycle", 125, 283, 119, 75, 349);
            bike.HillBike(false);
            return bike;
        }
    }

    public sealed partial class SummerWorld
    {
        private SpriteRenderer bicycle;

        internal bool AllowsCycling(RpgPlayerController rider, Vector2 direction)
        {
            if (outdoor || !isActiveAndEnabled || !map || !map.isActiveAndEnabled ||
                map.playerController != rider || !rider.spriteRenderer || !rider.body ||
                Mathf.Abs(direction.x) < .99f || Mathf.Abs(direction.y) > .01f ||
                GameplayInputGate.IsBlocked || SceneTransitionManager.HasActiveTransition ||
                PauseMenuRuntime.BlocksGameplayNavigation || !SummerHomeOpening.IsActive(map.sessionState))
                return false;
            var foot = Grid(rider.body.position);
            return SummerStory.CanRideStreet(map.sessionState.summerStory, foot.x, foot.y);
        }

        // Reuse the actual workshop layer. The bike is a visual under Xiaoman, not a
        // collider or an alternative navigation mode: the real player still traverses the lane.
        private void RenderRide(Vector2 feet)
        {
            var rider = map.playerController;
            if (!rider || !rider.IsCycling)
            {
                if (bicycle) bicycle.enabled = false;
                return;
            }
            const float scale = .5f;
            if (!bicycle)
            {
                var layer = SummerWorldInk.RepairedBike();
                bicycle = Strip(bases, layer, layer.name, 0, layer.h);
                bicycle.transform.localScale = new Vector3(scale, scale, 1);
            }
            var body = rider.spriteRenderer;
            bool left = rider.FacingDirection.x < 0;
            // Saddle centre x=163, tyre ground y=350 in HillBike's source grid.
            bicycle.transform.localPosition = At(feet.x + (left ? -1 : 1) * (184.5f - 163) * scale,
                                                   feet.y - (350 - 320.5f) * scale);
            bicycle.sortingLayerID = body.sortingLayerID;
            bicycle.sortingOrder = body.sortingOrder - 1;
            bicycle.flipX = left;
            bicycle.enabled = true;
        }
    }
}
