using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    // Existing saves store player centre in world units. Leave an unobstructed centre
    // exactly where it is; only repair collisions introduced by new home furniture.
    public static class HomeLanding
    {
        public static Vector2 Resolve(FullscreenMapSceneController map, RpgPlayerController player, Vector2 saved)
        {
            if (!map || map.mapId != "location_home" || !player || !player.bodyCollider) return saved;
            var scene = map.gameObject.scene;
            switch (scene.name)
            {
                case "HomeLivingRoomScene":
                case "HomeKitchenScene":
                case "HomeStudyRoomScene":
                case "HomeBedroomScene": break;
                default: return saved;
            }

            Physics2D.SyncTransforms();
            Bounds bounds = player.bodyCollider.bounds;
            Vector2 offset = (Vector2)bounds.center - (Vector2)player.transform.position;
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new List<Collider2D>(8);
            var capsule = player.bodyCollider as CapsuleCollider2D;
            bool Free(Vector2 at)
            {
                if (capsule)
                    Physics2D.OverlapCapsule(at + offset, bounds.size, capsule.direction, 0f, filter, hits);
                else
                    Physics2D.OverlapBox(at + offset, bounds.size, 0f, filter, hits);
                foreach (var hit in hits)
                    if (hit && hit.gameObject.scene == scene && !hit.transform.IsChildOf(player.transform) &&
                        (!player.body || hit.attachedRigidbody != player.body)) return false;
                return true;
            }

            Vector2 root = player.ClampMovePosition(saved);
            if (Free(root)) return root;
            // 8-pixel rings. A small move onto the nearest clear board is better than
            // warping to another room or resetting the player to the front door.
            for (int ring = 1; ring <= 24; ring++)
            {
                int count = ring * 8;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * (Mathf.PI * 2f / count);
                    Vector2 trial = player.ClampMovePosition(root + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * (ring * .125f));
                    if (Free(trial)) return trial;
                }
            }
            foreach (var obj in scene.GetRootGameObjects())
                foreach (var marker in obj.GetComponentsInChildren<PlayerSpawnPoint>())
                    if (marker.Matches(map.defaultSpawnPointId) && Free(marker.transform.position))
                        return marker.transform.position;
            // The active scene has already placed the player at its spawn.
            return player.transform.position;
        }
    }
}
