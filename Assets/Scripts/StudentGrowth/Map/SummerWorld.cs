using System.Collections.Generic;
using UnityEngine;
using static StudentGrowth.SummerWorldLayout;

namespace StudentGrowth
{
    /// <summary>Only the summer route of ParkMapScene becomes the old street.
    /// The original map id, spawn, camera, player, shop and interaction service stay native.</summary>
    [DisallowMultipleComponent]
    public sealed partial class SummerWorld : MonoBehaviour
    {
        private readonly List<Object> generated = new List<Object>();
        private readonly List<SpriteRenderer> hints = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> hintRims = new List<SpriteRenderer>();
        private Sprite opportunityMark;
        private SummerStoryState hintStory;
        private FullscreenMapSceneController map;
        private Transform street, footprints, ground, water, lighting, bases, tops;
        private SpriteRenderer dapple, towerCover, practiceBall, touchline;
        private SpriteRenderer sign, tank, roof, boy, athlete, gate, puddles, blanket, ball;
        private GameObject barrier;
        private MapInteractionTarget brick, shopDoor, streetIceCounter, streetHome;
        private bool closing;
        private SpriteRenderer copperGlint, stepWash;
        private GameObject floodBarrier;
        private RectTransform thoughtCard;
        private UnityEngine.UI.Text thoughtLine;
        private float thoughtUntil, quietUntil;
        private int quietDay;

        public static void Install(FullscreenMapSceneController map, GameSessionState state)
        {
            if (!map || !SummerHomeOpening.IsActive(state)) return;
            string scene = map.gameObject.scene.name;
            if (scene != "ParkMapScene") SummerInterior.Install(map, state);
            if (scene != "ParkMapScene" && scene != "ShopMapScene") return;
            // A direct load uses the serialized scene player; a transition brings the home player.
            // Both use the home sprite's footprint. Never scale an unrelated session/character.
            var pc = map.playerController;
            if (pc && !Mathf.Approximately(pc.visualScale, 1.25f))
            {
                pc.visualScale = 1.25f;
                pc.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            }
            if (scene != "ParkMapScene") return;
            if (map.TryGetComponent<SummerWorld>(out var installed))
            {
                if (!installed.outdoor) installed.ConfigureStreetSurvey(); // after persistent-player rebinding
                return;
            }
            Transform root = map.transform.Find("ParkMapRpgRoot");
            if (!root) return;
            map.gameObject.AddComponent<SummerWorld>().Build(map, root, state);
        }

        public static void Refresh(FullscreenMapSceneController map, GameSessionState state)
        {
            if (!map) return;
            if (map.TryGetComponent<SummerWorld>(out var active)) active.Apply(state);
            else if (SummerHomeOpening.IsActive(state)) SummerInterior.Refresh(map, state);
        }

        private void Build(FullscreenMapSceneController host, Transform root, GameSessionState state)
        {
            map = host;
            hintStory = state.summerStory;
            opportunityMark = BuildOpportunityMark();
            map.displayName = "老街 · 水塔下";
            outdoor = state.summerStory.outdoor;
            street = Child(root, outdoor ? "Summer hillside" : "Summer street", Vector2.zero);
            footprints = Child(street, "L0 Footprints", Vector2.zero);
            // L1 is the material field used by the ground painter, not an extra rendered sheet.
            ground = Child(street, "L2 Ground", Vector2.zero);
            water = Child(street, "L3 Wet stones", Vector2.zero);
            lighting = Child(street, "L4 Sun and shade", Vector2.zero);
            bases = Child(street, "L5 Hard bases", Vector2.zero);
            tops = Child(street, "L5 Soft tops", Vector2.zero);
            Transform old = root.Find("EditableFacilities");
            foreach (string child in new[] { "Visual", "Collision", "EditableFacilities", "MapInteractions" })
            {
                Transform original = root.Find(child);
                if (original) original.gameObject.SetActive(false);
            }

            if (outdoor)
            {
                BuildHillside(old, state);
                return;
            }
            ConfigureStreetSurvey();
            Child(street, "West shed return", At(-42,306-FootOffset)).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_lane_bike_west";
            Child(street, "Hill return", At(336, 172-FootOffset)).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_lane_hill";
            Child(street, "Shed return", At(252, 457-FootOffset)).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_lane_bike";
            Child(street, "Porch return", At(635, 217-FootOffset)).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_lane_picnic";
            foreach (var b in Solids)
            {
                ColliderFor(b);
                if (b.name.StartsWith("Tree", System.StringComparison.Ordinal))
                    Reuse(old, b, b.name == "TreeEast" || b.name == "TreeWest" ? "Tree_RightMiddle" : "Tree_TopLeft");
                else if (b.name == "LaneLamp") Reuse(old, b, "Lamp_Left");
                else if (b.name.EndsWith("Bench", System.StringComparison.Ordinal)) Reuse(old, b, "Bench_Left");
            }
            barrier = ColliderFor(ClosedGate);
            barrier.SetActive(false);
            // Paint the canopy and its cross-braces as one translucent surface. The two
            // side posts stay solid when the player steps underneath the veranda.
            bool staticPilotBall=StreetBallPilot.Active(state)&&state.summerStory.day<=2;
            var looseBallArt=staticPilotBall?Resources.Load<Sprite>(StreetBallStaticResource):null;
            SummerWorldInk posts = null;
            SummerWorldInk.Paint(layer =>
            {
                if (layer.name == "Veranda posts") { posts = layer; return; }
                if (layer.name == "Veranda canopy" && posts != null) JoinLintel(posts, layer);
                MountLayer(layer);
            }, !staticPilotBall);
            if(staticPilotBall)
            {
                ball=Child(bases,"Ball",At(504,382.5f)).gameObject.AddComponent<SpriteRenderer>();
                ball.sprite=looseBallArt;
                if(!looseBallArt)Debug.LogError("The fixed OldStreetLooseBall sprite is missing.",this);
                ball.sortingOrder=Order(392);
            }
            if (posts != null) MountLayer(posts);
            if (GrowthFarewell.BoxesVisible(state)) SummerWorldInk.PaintFarewellBoxes(MountLayer);
            practiceBall = Child(bases, "Trial ball", Vector2.zero).gameObject.AddComponent<SpriteRenderer>();
            practiceBall.sprite = ball.sprite;
            practiceBall.sortingOrder = Order(149);
            touchline = Child(ground, "New touchline", At(525, 147)).gameObject.AddComponent<SpriteRenderer>();
            var chalk = new int[96 * 8];
            for (int n = 0; n < 96; n++)
            {
                int row = 1 + n / 23 + (n % 13 == 1 ? 1 : 0);
                if (n % 31 != 6) chalk[row * 96 + n] = 0xfff4d8;
                if (n % 11 > 1) chalk[(row + 1) * 96 + n] = 0xead9b3;
            }
            touchline.sprite = MakeSprite("Touchline", chalk, 96, 8, 208);
            touchline.sortingOrder = -612;
            Child(street, "School lane return", SchoolReturnSpawn).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = SchoolReturn;
            Child(street, "Shop return", ShopSpawn).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_shop_entry";
            // Fresh travel arrives in range of the counter; old interior saves still exit by the door.
            Child(street, "Counter arrival", At(73, 244-FootOffset)).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = "summer_stall_entry";
            foreach (var p in Stops) AddStop(p);
            copperGlint = Child(ground, "Rainwashed brass stud", At(550,309)).gameObject.AddComponent<SpriteRenderer>();
            copperGlint.sprite = MakeSprite("Brass stud", new[] {0,0xb97c42,0,0,0, 0x805839,0xffe5a0,0xe1b36c,0,0,
                0,0x996e49,0x6c4c3e,0,0},5,3,255);
            copperGlint.sortingOrder = -604;
            copperGlint.enabled = false;

            var art = Resources.Load<SummerWorldArt>("StudentGrowth/Art/SummerWorldArt");
            if (art && art.people)
            {
                neighbor = Actor(art.people, 96, "Neighbor by courtyard gate");
                Stand(neighbor, 402, 460);
                boy = Actor(art.people, 192, "Comic reader");
                athlete = Actor(art.people, 288, "Ball player", 128);
                Stand(athlete, 524, 385);
                var girl = photographer = Actor(art.people, 288, "Photographer");
                Stand(girl, 98, 300);
                var kit = MakeSprite("Camera", CameraIcon(), 13, 9, 255);
                var camera = Child(girl.transform, "Camera", new Vector2(0, .84f)).gameObject.AddComponent<SpriteRenderer>();
                camera.sprite = kit;
                camera.sortingOrder = girl.sortingOrder + 1;
            }
            Apply(state);
        }

        private void ConfigureStreetSurvey()
        {
            // Park and the hillside share a serialized scene. Alter the live summer street instance only.
            if (map.cameraBounds is BoxCollider2D box)
            {
                box.size = new Vector2((StreetRight-StreetLeft)/(float)Unit, Height/(float)Unit);
                box.offset = Vector2.zero; // equal-sized wings preserve the old scene centre
            }
            if (map.cameraController) map.cameraController.followEnabled = true;
            if (map.playerController)
            {
                var pc=map.playerController;
                pc.movementMin=new Vector2(At(StreetLeft+18,0).x,pc.movementMin.y);
                pc.movementMax=new Vector2(At(StreetRight-18,0).x,pc.movementMax.y);
            }
        }

        private void AddStop(Stop p)
        {
            var node = Child(street, p.id, p.Center);
            var point = node.gameObject.AddComponent<MapInteractionPoint>();
            point.locationId = map.mapId;
            point.actionId = p.id;
            point.displayName = p.label;
            point.description = p.label;
            point.requiresUnlockedLocation = false;
            var target = node.gameObject.AddComponent<MapInteractionTarget>();
            target.interactionId = p.id;
            if (p.id == "summer_brick") brick = target;
            if (!outdoor && p.id == "summer_home") streetHome = target;
            if (p.id == "summer_shop") shopDoor = target;
            if (p.id == OutsideCounter) streetIceCounter = target;
            if (!outdoor && p.id == "summer_bike")
                target.AlternateCenter = street.TransformPoint(At(ShedApproach.x, ShedApproach.y-FootOffset));
            target.displayName = p.label;
            target.promptText = "按 E：" + (p.id == "summer_bike" ? "沿巷去车棚" :
                p.id == "summer_hill" ? "上望城坡" : p.id == "summer_shelter" ? "穿过长廊，去野餐棚" : p.label);
            target.interactionPoint = point;
            target.requireFacing = false;
            target.unlimitedUses = true;
            target.consumeTimeOnInteraction = false;
            target.interactionRange = (float)p.range / Unit;
            target.priority = 50;

            var pin = Child(node, "Near hint", new Vector2(0, 1.34f));
            pin.localRotation = Quaternion.Euler(0, 0, 45);
            var mark = pin.gameObject.AddComponent<SpriteRenderer>();
            mark.sprite = GameUiStyle.GetSolidSprite();
            mark.sortingOrder = 30000;
            var rim = Child(pin, "Rim", Vector2.zero).gameObject.AddComponent<SpriteRenderer>();
            rim.transform.localScale = Vector3.one * 1.4f;
            rim.sprite = mark.sprite;
            rim.sortingOrder = 29999;
            rim.color = new Color32(87, 58, 42, 255);
            hints.Add(mark);
            hintRims.Add(rim);
            pin.gameObject.SetActive(false);
        }

        private void Apply(GameSessionState s)
        {
            hintStory = s?.summerStory;
            if (outdoor) { ApplyHillside(s.summerStory); return; }
            if (map.playerController) map.playerController.StreetRide = this;
            var story = s?.summerStory;
            int day = story?.day ?? 1;
            closing = day >= 3;
            CheckGate();
            bool wet = SummerStory.IsWet(story);
            puddles.enabled = wet;
            if (dapple) dapple.enabled = !wet;
            blanket.enabled = SummerStory.PicnicVisible(story) && story.delivered && !story.attendedMeal;
            SetStreetBall(s);
            bool testing = day == 4 && story.fieldTested ||
                day == 3 && (story.fieldOffer || story.fieldTested) && story.dusk != "truck" && story.dusk != "skip";
            practiceBall.enabled = testing;
            practiceBall.transform.localPosition = story.goalTurned ? At(490, 132) : At(551, 139);
            touchline.enabled = story.drewLine;
            if (athlete)
            {
                athlete.enabled = testing || day < 3 || (day == 3 && string.IsNullOrEmpty(story.dusk));
                if (testing) Stand(athlete, 574, 144);
                else Stand(athlete, 524, 385);
            }
            bool due = story != null && story.meetDay == day && !string.IsNullOrEmpty(story.meetPlan);
            shopDoor.promptText = due && !story.meetDone && story.meetPlan == "pickup" ?
                "按 E：在店门口碰头" : SummerStory.StoreClosed(story) ? "按 E：读门上的营业牌" : "按 E：" + shopDoor.displayName;
            if (streetIceCounter) streetIceCounter.promptText = !GrowthOrdinary.Started(s) && SummerStory.StoreClosed(story) ?
                "按 E：看一眼冰柜上的营业牌" : "按 E：" + streetIceCounter.displayName;
            const int readerX = 600, readerY = 210;
            bool visible = boy && !SummerStory.ComicAtShelter(story);
            bool waiting = visible && due && !story.meetDone && story.meetPlan == "blue";
            // Both the brick and the reader lead to the same choice. Never grow the trigger into the next lane.
            brick.AlternateCenter = waiting ? (Vector2?)At(readerX, readerY - FootOffset) : null;
            brick.promptText = waiting ? "按 E：在蓝砖边碰头" : "按 E：" + brick.displayName;
            bool atCourtyard = !GrowthOrdinary.Started(s) && SummerStory.NeighborAtCourtyard(story);
            if (streetHome) streetHome.promptText = atCourtyard ? "按 E：叫住院门外的隔壁女孩，或回家" : "按 E：" + streetHome.displayName;
            if (neighbor)
            {
                neighbor.enabled = atCourtyard || GrowthFarewell.NeighborVisible(s);
                if (GrowthFarewell.NeighborVisible(s)) Stand(neighbor, 450, 457);
            }
            if (!boy) return;
            if (photographer) photographer.gameObject.SetActive(GrowthFarewell.Active(s) ?
                GrowthFarewell.PrintReady(s) : !SummerStory.PhotographerAtView(story) &&
                !SummerStory.PhotographerAtShelter(story) && (day != 5 || !(story.cameraAtMeal || story.cameraPromised)));
            boy.enabled = visible;
            if (!due) Stand(boy, 196, 220);
            else if (story.meetDone) Stand(boy, 520, 146);
            else if (story.meetPlan == "blue") Stand(boy, readerX, readerY); // Wait beside the brick; never cover the reader at the marker.
            else if (story.meetPlan == "pickup") Stand(boy, 111, 217);
            else if (story.clapAnswered) Stand(boy, 468, 226);
            else boy.enabled = false; // he is out of sight until an actual reply
        }

        private void CheckGate()
        {
            // Do not entomb a player or close directly on their feet during a day change.
            Vector2 p = map.player ? Grid(map.player.position) : Vector2.zero;
            // The public east lane is outside the fence; standing there must not unlatch a closed court.
            bool occupied = p.x >= 530 && p.x < 754 && p.y >= 344 && p.y < 488;
            bool shut = closing && !occupied;
            if (barrier.activeSelf != shut) barrier.SetActive(shut);
            gate.enabled = shut;
        }

        private void LateUpdate()
        {
            if (!map || !map.player) return;
            var foot = Grid(map.player.position);
            UpdateLocalThought(foot);
            if (outdoor)
            {
                bool flooded = SummerStory.SlopeClosed(hintStory);
                if (stepWash) stepWash.enabled = flooded;
                // If rain starts over the actor's feet or a save resumes above the line,
                // don't build a wall behind them. Latch only once they are safely below it.
                if (floodBarrier && floodBarrier.activeSelf != flooded)
                {
                    float edge = street.TransformPoint(At(397,258)).y;
                    var body = map.playerController ? map.playerController.GetComponent<Collider2D>() : null;
                    bool safelyBelow = body && body.enabled ? body.bounds.max.y < edge - .03f : foot.y > 326;
                    if (!flooded || safelyBelow) floodBarrier.SetActive(flooded);
                }
                ShowHints(foot, SummerOutdoorLayout.Stops);
                return;
            }
            if (!gate) return;
            if (closing && !barrier.activeSelf) CheckGate();
            var p = Grid(map.player.position);
            // Two different sightlines used in the map-on-paper rehearsal.
            bool underRoof = p.x > 599 && p.x < 743 && p.y >= 106 && p.y <= 211;
            bool behindWall = p.x > 293 && p.y < 250;
            sign.enabled = !behindWall;
            // Keep the timber staging and sign backing fixed. A nearer branch masks the tank.
            tank.enabled = !underRoof;
            if (towerCover) towerCover.enabled = underRoof;
            bool underEaves = underRoof && p.y <= 169;
            float opacity = Mathf.MoveTowards(roof.color.a, underEaves ? .36f : 1f, 8f * Time.deltaTime);
            if (opacity != roof.color.a) roof.color = new Color(1, 1, 1, opacity);
            if (copperGlint)
            {
                bool close = (p - new Vector2(550,309)).sqrMagnitude <= 116 * 116;
                // A half-second flash near the ground, not another permanent map marker.
                copperGlint.enabled = close && SummerStory.ButtonExposed(hintStory) &&
                    !GameplayInputGate.IsBlocked && Time.time % 3.7f < .56f;
            }
            AnimateStreetBall(p);
            RenderRide(p);
            ShowHints(p, Stops);
        }

        // A passing thought follows the child; it never takes focus or advances the clock.
        private void UpdateLocalThought(Vector2 foot)
        {
            var t = hintStory;
            if (t == null || t.day < 1 || t.day > 7) return;
            float now = Time.time;
            bool blocked = GameplayInputGate.IsBlocked || PauseMenuRuntime.BlocksGameplayNavigation ||
                SceneTransitionManager.HasActiveTransition || !map.playerController || !map.playerController.canMove;
            if (thoughtCard && thoughtCard.gameObject.activeSelf)
            {
                if (now >= thoughtUntil || blocked) thoughtCard.gameObject.SetActive(false);
                else thoughtCard.position = map.player.position + Vector3.up * 2.78f;
                return;
            }
            if (quietDay != t.day) { quietDay = t.day; quietUntil = now + 5f; }
            if (blocked || now < quietUntil) return;
            string line;
            if (SummerStory.SlopeClosed(t) && t.weatherThoughtDay != t.day &&
                (outdoor ? foot.y < 330 : (foot-new Vector2(336,126)).sqrMagnitude < 95*95))
            {
                line = "水直往下冲，先走檐下吧。"; t.weatherThoughtDay = t.day;
            }
            else if (!outdoor && t.day >= 3 && t.wallThoughtDay != t.day &&
                (foot-new Vector2(505,391)).sqrMagnitude < 72*72)
            {
                line = "昨天的半个球门，还在围板那头呢。"; t.wallThoughtDay = t.day;
            }
            else if (!outdoor && t.minuteOfDay >= 1140 && t.eveningThoughtDay != t.day &&
                (foot-new Vector2(549,313)).sqrMagnitude < 92*92)
            {
                line = "天一黑，连自己的脚步都听得清。"; t.eveningThoughtDay = t.day;
            }
            else return;
            if (!thoughtCard)
            {
                thoughtCard = new GameObject("Passing thought", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
                thoughtCard.SetParent(transform, false);
                thoughtCard.sizeDelta = new Vector2(300, 32);
                thoughtCard.localScale = Vector3.one * .012f;
                var canvas = thoughtCard.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace; canvas.overrideSorting = true; canvas.sortingOrder = 31500;
                var backing = thoughtCard.gameObject.AddComponent<UnityEngine.UI.Image>();
                backing.raycastTarget = false; backing.color = new Color32(62,52,51,218);
                thoughtLine = PrototypeUiKit.Label(thoughtCard,"Thought",4,0,292,32,"",18,
                    new Color32(255,245,222,255), TextAnchor.MiddleCenter);
                thoughtLine.raycastTarget = false;
            }
            thoughtCard.position = map.player.position + Vector3.up * 2.78f;
            thoughtLine.text = line;
            thoughtUntil = now + 3.2f; quietUntil = now + 42f;
            thoughtCard.gameObject.SetActive(true);
        }

        private void ShowHints(Vector2 p, Stop[] stops)
        {
            bool show = map.playerController && map.playerController.canMove && !GameplayInputGate.IsBlocked &&
                        !PauseMenuRuntime.BlocksGameplayNavigation && !SceneTransitionManager.HasActiveTransition;
            for (int i=0; i<hints.Count; i++)
            {
                var mark = hints[i];
                var stop = stops[i];
                // Keep the interaction range on the original stop, including the reader at the brick.
                Vector2 anchor = stop.id == "summer_brick" && brick.AlternateCenter is Vector2 reader
                    ? Grid(reader) : new Vector2(stop.x, stop.y);
                if (!outdoor && stop.id=="summer_bike" &&
                    (p-ShedApproach).sqrMagnitude < (p-anchor).sqrMagnitude) anchor=ShedApproach;
                float dx = p.x - anchor.x, dy = p.y - anchor.y;
                bool focus = map.facingInteractor && map.facingInteractor.currentTarget &&
                             map.facingInteractor.currentTarget.interactionId == stop.id;
                bool autumn = GrowthOrdinary.Started(map.sessionState);
                bool near = show && (!autumn || GrowthRelay.AutumnStreetStop(stop.id)) && (focus || dx*dx+dy*dy <= (stop.range+37)*(stop.range+37));
                if (mark.gameObject.activeSelf != near) mark.gameObject.SetActive(near);
                if (!near) continue;
                // Float the diamond above the hair as the actor crosses its anchor.
                float overlap = Mathf.Clamp01((32f - Mathf.Abs(dx)) / 10f);
                float height = 1.34f + overlap * Mathf.Max(0, -dy) / Unit;
                bool eventNow = !autumn && SummerStory.HasOpportunity(hintStory, stop.id);
                if(eventNow&&stop.id=="summer_ball"&&hintStory.day<=2&&StreetBallPilot.Active(map.sessionState)&&!StreetBallPilot.Loose(hintStory))
                    eventNow=false;
                SpriteRenderer actor = eventNow ? OpportunityActor(stop.id) : null;
                if (actor && (!actor.enabled || !actor.gameObject.activeInHierarchy)) eventNow = false;
                var rim = hintRims[i];
                if (rim.enabled == eventNow) rim.enabled = !eventNow;
                if (eventNow)
                {
                    mark.sprite = opportunityMark;
                    mark.transform.localRotation = Quaternion.identity;
                    mark.transform.localPosition = actor ? actor.transform.localPosition - (Vector3)stop.Center + Vector3.up * 2.68f :
                        new Vector3((anchor.x - stop.x) / Unit, height + (stop.y - anchor.y) / Unit, 0);
                    mark.transform.localScale = Vector3.one * (focus ? 1.25f : 1f);
                    mark.color = Color.white;
                }
                else
                {
                    mark.sprite = rim.sprite;
                    mark.transform.localRotation = Quaternion.Euler(0, 0, 45);
                    mark.transform.localPosition = new Vector3((anchor.x - stop.x) / Unit, height + (stop.y - anchor.y) / Unit, 0);
                    mark.transform.localScale = Vector3.one * (focus ? .19f : .125f);
                    mark.color = focus ? new Color32(255,240,186,255) : new Color32(245,191,95,255);
                }
            }
        }

        private SpriteRenderer OpportunityActor(string id)
        {
            switch (id)
            {
                case "summer_home": return neighbor;
                case "summer_girl": case "summer_view": return photographer;
                case "summer_comic": case "summer_brick": case "summer_gap": return boy;
                case "summer_ball": case "summer_lot": return athlete;
                case "summer_park_gate": return neighbor;
                case "summer_picnic": return SummerStory.PhotographerAtShelter(hintStory) && hintStory.day >= 6 ? photographer : neighbor;
                case "summer_shop": return hintStory.meetDay == hintStory.day && !hintStory.meetDone && hintStory.meetPlan == "pickup" ? boy : null;
                default: return null;
            }
        }

        // A shared outlined glyph, on the same grid as the street. No tracking past the
        // existing near radius, and no permanent badge over ordinary conversation.
        private Sprite BuildOpportunityMark()
        {
            var pixels = new int[9 * 17];
            for (int y = 0; y < 17; y++)
            {
                if (y == 11) continue;
                int span = y == 0 || y == 10 || y == 12 || y == 16 ? 1 : y <= 6 ? 3 : 2;
                for (int x = -span; x <= span; x++)
                    pixels[y * 9 + 4 + x] = Mathf.Abs(x) == span || y == 0 || y == 10 || y == 12 || y == 16 ?
                        0x60382a : x < 0 ? 0xffedac : 0xffbd48;
            }
            return MakeSprite("Action nearby", pixels, 9, 17, 255);
        }

        private static Transform Child(Transform parent, string label, Vector2 position)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        private GameObject ColliderFor(Base b)
        {
            var t = Child(footprints, b.name, b.Center);
            t.gameObject.AddComponent<BoxCollider2D>().size = b.Size;
            return t.gameObject;
        }

        private static int Order(int foot)
        {
            // Player centre sorts at -1.5; align its foot rather than an object's texture centre.
            return MapObjectYSorter.CalculateSortingOrder(At(0,foot-FootOffset).y-1.5f,1000,100);
        }

        private void Reuse(Transform old, Base b, string source)
        {
            var origin = old ? old.Find(source) : null;
            if (!origin || !origin.TryGetComponent<SpriteRenderer>(out var view) || !view.sprite) return;
            if (b.name.StartsWith("Tree", System.StringComparison.Ordinal))
            {
                SplitTree(view.sprite, b, source == "Tree_RightMiddle" ? 13 : 10);
                return;
            }
            var item = Child(bases,b.name,At(b.x+b.w*.5f,b.y+b.h)).gameObject.AddComponent<SpriteRenderer>();
            item.sprite = view.sprite;
            var bounds = view.sprite.bounds;
            item.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, 0);
            item.sortingOrder = Order(b.y+b.h);
            FadeWhenBehind(item);
        }

        private void FadeWhenBehind(SpriteRenderer view, bool broad = false)
        {
            var fader = view.gameObject.AddComponent<MapSpriteOcclusionFader>();
            // The actor's 2.5-unit frame includes wide empty margins. On broad masks
            // only the central torso should trigger a fade, never both sides of the breach.
            if (broad) fader.boundsPadding = new Vector2(-1.7f, .02f);
            if (map.playerController) fader.playerRenderer = map.playerController.spriteRenderer;
        }

        private void SplitTree(Sprite image, Base b, int clearRows)
        {
            // The two park sprites share a bare stem at row 44 from the bottom.
            // Slice the original texture; no Read/Write flag, texture copy or collider on leaves.
            const int cut = 44;
            Vector2 root = At(b.x + b.w * .5f, b.y + b.h);
            int order = Order(b.y + b.h);
            SpriteRenderer Part(Transform group, string label, int bottom, int end)
            {
                var rect = image.rect;
                var area = new Rect(rect.x, rect.y + bottom, rect.width, end - bottom);
                var sprite = Sprite.Create(image.texture, area, new Vector2(.5f, 0), image.pixelsPerUnit,
                    0, SpriteMeshType.FullRect);
                sprite.name = label;
                generated.Add(sprite);
                Vector2 offset = Vector2.up * ((bottom - clearRows) / image.pixelsPerUnit);
                var part = Child(group, label, root + offset).gameObject.AddComponent<SpriteRenderer>();
                part.sprite = sprite;
                part.sortingOrder = order;
                return part;
            }
            Part(bases, b.name + " trunk", clearRows, cut);
            FadeWhenBehind(Part(tops, b.name + " crown", cut, (int)image.rect.height), broad: true);
        }

        private static void JoinLintel(SummerWorldInk posts, SummerWorldInk canopy)
        {
            // The L0 column footprints are the source of truth, not the rectangle of the
            // painting. Transfer the clear span once, only where the tile lip does not hide it.
            var left = System.Array.Find(Solids, b => b.name == "VerandaLeft");
            var right = System.Array.Find(Solids, b => b.name == "VerandaRight");
            int start = Mathf.Max(left.x + left.w, Mathf.Max(posts.x, canopy.x));
            int end = Mathf.Min(right.x, Mathf.Min(posts.x + posts.w, canopy.x + canopy.w));
            int last = Mathf.Min(posts.y + posts.h, canopy.y + canopy.h);
            for (int y = Mathf.Max(posts.y, canopy.y); y < last; y++)
            for (int x = start; x < end; x++)
            {
                int src = (y - posts.y) * posts.w + x - posts.x;
                int dst = (y - canopy.y) * canopy.w + x - canopy.x;
                if (canopy.pixels[dst] == 0) canopy.pixels[dst] = posts.pixels[src];
                posts.pixels[src] = 0;
            }
        }

        private void MountLayer(SummerWorldInk layer)
        {
            bool wall = layer.name == "Wall west" || layer.name == "Wall east" || layer.name == "Goal wall";
            if (wall)
            {
                // Keep the masonry plinth opaque when the wall obscures a player on the far side.
                int seam = (layer.name == "Goal wall" ? 337 : 254) - layer.y;
                Strip(bases, layer, layer.name + " base", seam, layer.h - seam);
                FadeWhenBehind(Strip(tops, layer, layer.name, 0, seam), broad: true);
                return;
            }

            Transform parent = layer.name.StartsWith("L2 ", System.StringComparison.Ordinal) ? ground : bases;
            byte alpha = 255;
            switch (layer.name)
            {
                case "L4 Puddles": parent = water; break;
                case "L4 East verge": case "L4 West verge": parent = lighting; break;
                case "L5 Arcade extension eave": parent = tops; break;
                case "L4 Contact shadows": parent = lighting; alpha = 76; break;
                case "L4 Dapple": parent = lighting; alpha = 40; break;
                case "L4 Edges": parent = lighting; break;
                case "Terrace roofs": case "Terrace trees":
                case "Sign": case "Shop awning": case "Tower": case "Tower cover":
                case "Veranda canopy": case "Bike canopy": case "Gate closed":
                    parent = tops; break;
            }
            var view = Strip(parent, layer, layer.name, 0, layer.h, alpha);
            switch (layer.name)
            {
                case "L4 Puddles": puddles = view; break;
                case "L4 Dapple": dapple = view; break;
                case "Sign": sign = view; break;
                case "Tower": tank = view; break;
                case "Tower cover": towerCover = view; view.enabled = false; break;
                case "Veranda canopy": roof = view; break;
                case "Gate closed": gate = view; break;
                case "Ball": ball = view; break;
                case "Blanket": blanket = view; break;
                case "Bike canopy": FadeWhenBehind(view); break;
                case "L5 Arcade extension eave": case "L5 East wire":
                    FadeWhenBehind(view, broad: true); break;
            }
        }

        private SpriteRenderer Strip(Transform group, SummerWorldInk layer, string label, int row, int count, byte alpha = 255)
        {
            var t = Child(group, label, At(layer.x + layer.w * .5f, layer.y + row + count * .5f));
            var view = t.gameObject.AddComponent<SpriteRenderer>();
            view.sprite = MakeSprite(label, layer.pixels, layer.w, count, alpha, row * layer.w);
            view.sortingOrder = layer.foot < 0 ? layer.foot : Order(layer.foot);
            return view;
        }

        private Sprite MakeSprite(string label, int[] pixels, int w, int h, byte alpha, int offset = 0)
        {
            var texture = new Texture2D(w*2,h*2,TextureFormat.RGBA32,false)
            {
                name=label, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            // One write directly into Unity's backing buffer; no second 1536x1024 managed bitmap.
            var colors = texture.GetRawTextureData<Color32>();
            for (int i = 0; i < w*h; i++)
            {
                int c = pixels[offset + i];
                Color32 color = c == 0 ? default : new Color32((byte)(c>>16), (byte)(c>>8), (byte)c, alpha);
                int j = (h-1-i/w)*w*4 + (i%w)*2;
                colors[j]=colors[j+1]=colors[j+w*2]=colors[j+w*2+1]=color;
            }
            texture.Apply(false,true);
            var result = Sprite.Create(texture,new Rect(0,0,w*2,h*2),new Vector2(.5f,.5f),64f,0,SpriteMeshType.FullRect);
            result.name=label;
            generated.Add(result);
            generated.Add(texture);
            return result;
        }

        private SpriteRenderer Actor(Texture2D sheet, int x, string label, int row=0)
        {
            var image = Sprite.Create(sheet,new Rect(x,sheet.height-row-32,32,32),new Vector2(.5f,0),16f,0,SpriteMeshType.FullRect);
            image.name = label;
            generated.Add(image);
            var actor = Child(street,label,Vector2.zero).gameObject.AddComponent<SpriteRenderer>();
            actor.sprite=image;
            actor.transform.localScale = new Vector3(1.25f,1.25f,1);
            return actor;
        }

        private static void Stand(SpriteRenderer person, int x, int y)
        {
            // The first standing row has three empty pixels under the shoes.
            person.transform.localPosition = At(x,y+7.5f);
            person.sortingOrder = Order(y);
        }

        private static int[] CameraIcon()
        {
            var pixels = new int[13*9];
            for(int y=1;y<=8;y++) for(int x=0;x<13;x++)
                pixels[x+13*y] = y<3 ? 0xd3ae79 : 0x382f36;
            for(int y=3;y<=6;y++) for(int x=5;x<=8;x++)
                pixels[x+13*y]=0x5b8391;
            pixels[4*13+6]=0xe7f3f2;
            return pixels;
        }

        private void OnDestroy()
        {
            if (map && map.playerController && map.playerController.StreetRide == this)
                map.playerController.StreetRide = null;
            foreach (var item in generated) if (item) Destroy(item);
        }
    }
}
