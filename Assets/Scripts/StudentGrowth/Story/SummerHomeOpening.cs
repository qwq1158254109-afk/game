using System;
using UnityEngine;

namespace StudentGrowth
{
    // An additive story entry, independent of the old first week's day, classroom and cards.
    internal static class SummerHomeOpening
    {
        internal const string ScenePath = GameApplicationRuntime.BedroomPath;
        const string StudyScenePath = "Assets/Scenes/StudentGrowth/Maps/HomeStudyRoomScene.unity";
        internal const string WakeDestination = "bedroom_wake";
        internal const string Version = "summer_home_opening_v1";
        internal const string Read = "summer_home_opening_plane_read";
        internal const string PassedBy = "summer_home_opening_plane_passed";

        internal static bool IsActive(GameSessionState state) => state?.HasStoryFlag(Version) == true;
        internal static bool IsDesk(MapInteractionTarget target) => target != null &&
            target.gameObject.scene.path == StudyScenePath && target.interactionId == "activity_home_desk_plan";

        internal static void PlaceAtDesk(FullscreenMapSceneController map, RpgPlayerController player)
        {
            var desk = Array.Find(map.interactionTargets, IsDesk);
            if (desk == null) return; // keep the normal, safe room entrance on legacy scenes
            Vector2 position = HomeLanding.Resolve(map, player, (Vector2)desk.transform.position + Vector2.down * 1.3f);
            if (!desk.CanSelect(position, Vector2.up)) return;
            player.TeleportTo(position);
            player.SetFacingDirection(Vector2.up);
        }

        // The same real bed serves the new game and a confirmed night of sleep.
        // Ordinary doors and restores keep using their own saved or doorway positions.
        internal static void PlaceAtBed(FullscreenMapSceneController map, RpgPlayerController player)
        {
            if (!map || !player || !player.bodyCollider || !player.bodyCollider.enabled ||
                map.gameObject.scene.path != ScenePath || map.interactionTargets == null) return;

            var bed = Array.Find(map.interactionTargets, target => target && target.isActiveAndEnabled &&
                target.gameObject.scene == map.gameObject.scene && target.interactionId == "activity_home_rest_early_sleep");
            if (!bed || !bed.TryGetComponent<Collider2D>(out var solid) || !solid.enabled || solid.isTrigger) return;

            Physics2D.SyncTransforms();
            Bounds furniture = solid.bounds;
            Bounds body = player.bodyCollider.bounds;
            if (furniture.size.x <= 0f || body.size.x <= 0f || body.size.y <= 0f) return;
            Vector2 offset = (Vector2)body.center - (Vector2)player.transform.position;
            const float clearance = .1875f; // one-eighth tile plus breathing room beside the bed
            float footY = furniture.min.y + .22f;

            bool TryStand(Vector2 at, Vector2 facing)
            {
                var safe = HomeLanding.Resolve(map, player, at);
                // Do not turn a blocked bedside into a surprise warp across the room.
                if ((at - safe).sqrMagnitude > .001f || !bed.CanSelect(safe, facing)) return false;
                player.TeleportTo(safe);
                player.SetFacingDirection(facing);
                map.cameraController?.SnapToTarget();
                return true;
            }

            if (TryStand(new Vector2(furniture.max.x + body.extents.x + clearance - offset.x, footY), Vector2.left)) return;
            if (TryStand(new Vector2(furniture.min.x - body.extents.x - clearance - offset.x, footY), Vector2.right)) return;
            TryStand(new Vector2(furniture.center.x - offset.x, furniture.min.y - body.extents.y - clearance - offset.y), Vector2.up);
        }

        internal static bool TryBegin(GameSessionState state, string requestedName)
        {
            if (state == null || IsActive(state) || CampusWeekV2.IsActive(state) ||
                !CampusWeekIdentity.TryName(requestedName, out var name)) return false;
            state.SetStoryFlag(Version);
            CampusWeekIdentity.StoreName(state, name);
            // Bootstrap starter cards and gacha items belong to the legacy school campaign.
            // This branch is never entered during a restore.
            state.deckState.masterDeck.Clear();
            state.itemInventory.ownedItems.Clear();
            state.playerState.money = 6;
            state.summerStory = new SummerStoryState();
            SummerStory.RollForecast(state.summerStory);
            SummerStory.SyncClock(state);
            state.summerChallenge = new SummerChallengeState { growthExperienceVersion = 1 };
            return true;
        }
    }
}
