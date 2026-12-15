using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>
    /// A school-room loan, not a new inventory item or a paid activity. Leaving
    /// the field (including restoring a save) returns the ball and clears the
    /// practice board. No second input loop: every action uses the ordinary E key.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampusFieldPractice : MonoBehaviour
    {
        private const string Desk = "field_practice_desk";
        private const string West = "field_practice_west";
        private const string East = "field_practice_east";
        private const string Stand = "field_practice_stand";
        private const string Atlas = "StudentGrowth/Art/SchoolFieldPractice";
        private const float ArcSeconds = .57f;
        private const float BounceSeconds = .48f;
        private const int GoldRadius = 7;
        private const int WorldTop = 1800;

        // Field art and the atlas are both authored in 768x512 native space
        // and exported at 2x, 64 PPU. Only the foot of each post is solid.
        private static Vector3 Grid(float u, float v) => new Vector3((u - 384f) / 32f, (256f - v) / 32f, 0);
        private static readonly Vector3 Rack = Grid(673.5f, 83.5f);
        private readonly List<Sprite> regions = new List<Sprite>(16);
        private readonly Sprite[] digits = new Sprite[10];
        private readonly SpriteRenderer[] counters = new SpriteRenderer[4];
        private FullscreenMapSceneController map;
        private MapInteractionTarget desk, west, east, stand;
        private SpriteRenderer ball, shadow, timing, needle;
        private MapInteractionTarget aiming, shooting;
        private Vector3 release, rim;
        private float phase, flight;
        private int cursor, westHits, eastHits, attempts, streak, best;
        private bool borrowed, onTarget;

        internal static bool IsTarget(MapInteractionTarget target)
        {
            if (target == null) return false;
            switch (target.interactionId)
            {
                case Desk: case West: case East: case Stand:
                    return target.gameObject.scene.name == CampusSchoolWalk.Field;
                default: return false;
            }
        }

        internal static void Install(FullscreenMapSceneController owner)
        {
            if (!owner || owner.gameObject.scene.name != CampusSchoolWalk.Field ||
                owner.TryGetComponent<CampusFieldPractice>(out _)) return;
            var atlas = Resources.Load<Texture2D>(Atlas);
            // A missing optional sprite must never break the return staircase.
            if (!atlas || atlas.width != 384 || atlas.height != 288)
            {
                Debug.LogWarning("[CampusField] Missing 384x288 practice sheet. North stair remains available.");
                return;
            }
            var practice = owner.gameObject.AddComponent<CampusFieldPractice>();
            practice.map = owner;
            practice.Build(atlas);
        }

        private void Build(Texture2D atlas)
        {
            Sprite Tile(string label, int u, int v, int w, int h)
            {
                var region = new Rect(2 * u, atlas.height - 2 * (v + h), 2 * w, 2 * h);
                var sprite = Sprite.Create(atlas, region, new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect);
                sprite.name = label;
                regions.Add(sprite);
                return sprite;
            }

            // Post, board and rim are part of the background. An identical transparent
            // foreground cutout masks the student only when walking behind the support.
            void Post(string label, int tileX, int u, int left)
            {
                var post = Draw(label, Tile(label, tileX, 0, 80, 116), Grid(left + 40, 251), 1180);
                var baseBox = post.gameObject.AddComponent<BoxCollider2D>();
                baseBox.offset = (Vector2)(Grid(u + .5f, 300) - post.transform.position);
                baseBox.size = new Vector2(25f / 32f, 9f / 32f);
            }
            Post("FieldWestPost", 0, 129, 113);
            Post("FieldEastPost", 80, 638, 575);
            for (int n = 0; n < digits.Length; ++n) digits[n] = Tile("FieldDigit" + n, n * 10, 116, 9, 15);
            counters[0] = Draw("FieldWestTens", digits[0], Grid(203.5f, 88.5f), 0);
            counters[1] = Draw("FieldWestUnits", digits[0], Grid(216.5f, 88.5f), 0);
            counters[2] = Draw("FieldEastTens", digits[0], Grid(239.5f, 88.5f), 0);
            counters[3] = Draw("FieldEastUnits", digits[0], Grid(252.5f, 88.5f), 0);
            ball = Draw("FieldBall", Tile("Basketball", 160, 0, 15, 15), Rack, 0);
            shadow = Draw("FieldShadow", Tile("Contact", 160, 17, 15, 5), Rack, -10);
            shadow.color = new Color(1f, 1f, 1f, .50f);
            timing = Draw("FieldTiming", Tile("Timing", 0, 133, 63, 9), Rack, WorldTop + 2);
            needle = Draw("FieldNeedle", Tile("Needle", 68, 132, 7, 11), Rack, WorldTop + 3);
            shadow.enabled = timing.enabled = needle.enabled = false;

            desk = Spot(Desk, "器材室", 587, 126, 1.43f);
            stand = Spot(Stand, "看台计分牌", 228, 126, 1.43f);
            // The capsule's sole is ~37.5 grid pixels below its root. Focus the
            // free-throw circles at foot level, rather than the backboards overhead.
            west = Spot(West, "西侧罚球线", 260, 258, 1.52f);
            east = Spot(East, "东侧罚球线", 507, 258, 1.52f);
            stand.promptText = "按 E：查看两边的投篮记录";
            RefreshPrompts();
        }

        private SpriteRenderer Draw(string label, Sprite sprite, Vector3 position, int order)
        {
            var r = new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.transform.position = position;
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        private MapInteractionTarget Spot(string id, string label, int u, int v, float range)
        {
            var target = new GameObject(id).AddComponent<MapInteractionTarget>();
            target.transform.SetParent(transform, false);
            target.transform.position = Grid(u, v);
            target.interactionId = id;
            target.displayName = label;
            target.unlimitedUses = true;
            target.requireFacing = target.consumeTimeOnInteraction = false;
            target.priority = 15;
            target.interactionRange = range;
            return target;
        }

        private void RefreshPrompts()
        {
            desk.promptText = borrowed ? "按 E：器材室 · 还球" : "按 E：器材室 · 借球";
            west.promptText = east.promptText = borrowed ? "白针进入金色区时按 E 投篮" : "按 E：看看去哪儿借球";
        }

        internal static bool TryInteract(MapInteractionTarget target)
        {
            if (!IsTarget(target)) return false;
            if (target.transform.parent &&
                target.transform.parent.TryGetComponent(out CampusFieldPractice room) &&
                room.isActiveAndEnabled && CampusYardLink.Ready(room.map) &&
                target.CanSelect(room.map.player.position, room.map.playerController.FacingDirection))
                room.Use(target);
            return true;
        }

        private void Use(MapInteractionTarget target)
        {
            if (shooting) return;
            if (target == desk)
            {
                borrowed = !borrowed;
                ball.sortingOrder = borrowed ? WorldTop : 0;
                ball.transform.position = borrowed ? Hand() : Rack;
                RefreshPrompts();
                Sfx.Ui.Confirm();
                GameToastView.Show(borrowed ? "借到篮球。去左右罚球圈试试，离场自动归还。" : "篮球放回球架了。");
            }
            else if (target == stand)
            {
                Sfx.World.PageFlip();
                GameToastView.Show(attempts == 0 ? "计分牌还空着。右上角器材室可以借球。"
                    : $"西篮 {westHits} · 东篮 {eastHits}　共投 {attempts} 次，最多连中 {best} 球");
            }
            else if (target == west || target == east)
            {
                if (!borrowed)
                {
                    GameToastView.Show("走到右上角红瓦屋檐下，按 E 借球。");
                    return;
                }
                // Score the last rendered mark, not the next frame or a random roll.
                if (target != aiming || !timing.enabled) return;
                shooting = target;
                flight = 0;
                release = ball.transform.position;
                onTarget = Mathf.Abs(cursor) <= GoldRadius;
                rim = Grid(target == west ? 181 : 586, 236);
                if (!onTarget) rim.x += (target == west ? 1 : -1) * .32f;
                target.promptText = "出手了！";
                timing.enabled = needle.enabled = false;
                aiming = null;
                Sfx.Capsule.Flip();
            }
        }

        private Vector3 Hand()
        {
            var player = map.playerController;
            bool toLeft = player.FacingDirection.x < 0;
            if (map.facingInteractor && map.facingInteractor.currentTarget == west) toLeft = true;
            if (map.facingInteractor && map.facingInteractor.currentTarget == east) toLeft = false;
            return player.transform.position + new Vector3(toLeft ? -.45f : .45f, -.16f);
        }

        private void LateUpdate()
        {
            if (!borrowed || !map || !map.playerController || !map.facingInteractor) return;
            if (GameplayInputGate.IsBlocked || PauseMenuRuntime.BlocksGameplayNavigation ||
                SceneTransitionManager.HasActiveTransition || !map.playerController.canMove)
            {
                timing.enabled = needle.enabled = false;
                return;
            }
            if (shooting)
            {
                AdvanceBall();
                return;
            }
            ball.transform.position = Hand();
            var current = map.facingInteractor.currentTarget;
            if (current != west && current != east)
            {
                timing.enabled = needle.enabled = false;
                aiming = null;
                return;
            }
            if (current != aiming)
            {
                phase = 0;
                aiming = current;
            }
            phase = Mathf.Repeat(phase + Time.deltaTime, 2.5f);
            cursor = Mathf.RoundToInt(Mathf.PingPong(phase * 44.8f, 56f)) - 28;
            timing.enabled = needle.enabled = true;
            timing.transform.position = map.playerController.transform.position + Vector3.up * 1.53f;
            needle.transform.position = timing.transform.position + Vector3.right * (cursor / 32f);
        }

        private void AdvanceBall()
        {
            float previous = flight;
            flight += Time.deltaTime;
            shadow.enabled = true;
            if (flight < ArcSeconds)
            {
                float t = flight / ArcSeconds;
                var at = Vector3.Lerp(release, rim, t);
                ball.transform.position = at + Vector3.up * (4f * t * (1f - t) * 1.6f);
                shadow.transform.position = new Vector3(at.x, Mathf.Lerp(release.y - 1f, -1.4f, t));
                return;
            }
            if (previous < ArcSeconds) ResolveShot();
            // Net drop / rim-out, one floor bounce, then a live pass back to
            // the hand. No movement lock or coroutine survives a room change.
            float p = Mathf.Clamp01((flight - ArcSeconds) / BounceSeconds);
            Vector3 hand = Hand();
            var floor = Vector3.Lerp(rim, hand, p);
            floor.y = Mathf.Lerp(-1.4f, hand.y - 1f, p);
            shadow.transform.position = floor;
            float lift = p < .46f ? (rim.y + 1.4f) * (1f - p / .46f) :
                Mathf.Sin((p - .46f) / .54f * 2.15f) * 1.2f;
            ball.transform.position = floor + Vector3.up * lift;
            if (p < 1f) return;
            ball.transform.position = hand;
            shadow.enabled = false;
            shooting = null;
            RefreshPrompts();
        }

        private void ResolveShot()
        {
            ++attempts;
            if (onTarget)
            {
                if (shooting == west) ++westHits; else ++eastHits;
                best = Mathf.Max(best, ++streak);
                int first = shooting == west ? 0 : 2;
                int score = Mathf.Min(99, shooting == west ? westHits : eastHits);
                counters[first].sprite = digits[score / 10];
                counters[first + 1].sprite = digits[score % 10];
                Sfx.Ui.Confirm();
                GameToastView.Show(streak == 1 ? "进了！看台上记了一球。" : $"连中 {streak} 球！");
            }
            else
            {
                streak = 0;
                Sfx.Capsule.Drop();
                GameToastView.Show("擦筐了。等白针到中间再出手。");
            }
        }

        private void OnDestroy()
        {
            foreach (var region in regions) if (region) Destroy(region);
        }
    }
}
