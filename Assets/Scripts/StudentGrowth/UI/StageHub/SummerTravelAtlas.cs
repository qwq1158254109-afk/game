using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using D = StudentGrowth.DeskCollectionUi;
using P = StudentGrowth.PrototypeUiKit;

namespace StudentGrowth
{
    // Only the summer travel overlay. All world/portal/availability data remain with StageHub.
    internal sealed class SummerTravelAtlas
    {
        private const string ArtPath = "StudentGrowth/UI/TravelAtlasTown/";
        private static readonly Color Ink = new Color32(75, 53, 42, 255);
        private static readonly Color Brick = new Color32(160, 55, 43, 255);
        private static readonly Color Paper = new Color32(255, 239, 201, 255);
        private readonly RectTransform paper, route;
        private readonly StageHubSelectionController owner;
        private readonly List<Graphic> strokes = new List<Graphic>();
        private bool hasPainting;
        private string lastFrom, lastTo;

        // Source artwork is 608 x 342. All points, hit rectangles and plaques below share
        // its top-left origin. The art is placed at an exact 2x on the 1280 x 720 canvas.
        private static Vector2 At(float x, float y) => new Vector2(20f + 2f * x, 6f + 2f * y);
        private sealed class Place
        {
            internal readonly Rect Hit;
            internal readonly Vector2 Label;
            internal readonly Vector2[] Lane;
            internal readonly string Post;
            internal Place(string post, Rect hit, Vector2 label, params Vector2[] lane)
            { Post = post; Hit = hit; Label = label; Lane = lane; }
        }
        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static readonly Dictionary<string, Place> Places = new Dictionary<string, Place>
        {
            { "location_home", new Place("PostHome", new Rect(12, 66, 135, 100), V(98, 151),
                V(104, 162), V(104, 177)) },
            { "location_school", new Place("PostSchool", new Rect(176, 23, 210, 143), V(287, 149),
                V(287, 162), V(287, 177)) },
            // Summer's historical location_park portal is the actual Old Street. The planted
            // park seen in the lower-left of the artwork is scenery, not another destination.
            { "location_park", new Place("PostStreet", new Rect(422, 57, 180, 103), V(510, 143),
                V(505, 157), V(505, 177)) },
            { "location_shop", new Place("PostKiosk", new Rect(213, 184, 88, 85), V(249, 261),
                V(239, 257), V(193, 257), V(197, 221), V(202, 177)) }
        };

        internal SummerTravelAtlas(StageHubSelectionController controller)
        {
            owner = controller;
            var root = (RectTransform)owner.transform;
            var scaler = root.GetComponent<CanvasScaler>();
            if (scaler)
            {
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            var backing = P.NewRect(root, "WorldMapBackdrop");
            backing.anchorMin = Vector2.zero; backing.anchorMax = Vector2.one;
            backing.offsetMin = backing.offsetMax = Vector2.zero;
            P.Fill(backing, D.Leather, true);
            backing.SetAsFirstSibling();
            var art = P.NewRect(backing, "SummerTravelAtlas");
            art.anchorMin = art.anchorMax = art.pivot = new Vector2(.5f, .5f);
            art.anchoredPosition = Vector2.zero; art.sizeDelta = new Vector2(1280, 720);
            CollectionSkin.Art(art, "DeskGrain", 0, 0, 1280, 720, "wood", 0, true);
            paper = CollectionSkin.Art(art, "Foldout", 12, 12, 1256, 696, "paperFrame", 10).rectTransform;
            var background = Resources.Load<Sprite>(ArtPath + "TownGround");
            hasPainting = background;
            if (background)
            {
                var plate = P.Solid(paper, "TownGround", 20, 6, 1216, 684, Color.white);
                plate.sprite = background; plate.raycastTarget = false;
            }
            else Debug.LogWarning("Summer travel painting missing: " + ArtPath + "TownGround");
            route = P.Place(paper, "RouteInk", 0, 0, 1256, 696);
            var header = CollectionSkin.Art(paper, "TimeSlip", 15, 10, 365, 64, "key", 10).rectTransform;
            D.Label(header, "MapTime", 18, 4, 332, 31, SummerStory.TimeLabel(owner.sessionState), 23, Ink);
            D.Label(header, "ReadCost", 19, 34, 328, 23, "看地图不花时间", 16, D.Muted);
            MapButton(paper, "WorldMapClose", 1119, 12, 114, 45, "返回", owner.Back);
            CollectionSkin.Art(art, "PaperCorner", 1223, 664, 31, 32, "fold");
        }
        private static RectTransform Mark(RectTransform p, string name, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = b - a;
            var r = P.Place(p, name, a.x, a.y, d.magnitude, width);
            r.pivot = new Vector2(0f, .5f); r.anchoredPosition = new Vector2(a.x, -a.y);
            r.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            P.Fill(r, color, false); return r;
        }
        private static Button MapButton(RectTransform parent, string name, float x, float y, float w, float h,
            string caption, System.Action click, bool primary = false)
        {
            var b = CampusJournalUi.Button(parent, name, x, y, w, h, caption, click);
            CollectionSkin.Key(b, primary); CampusJournalUi.ApplyLabel(b.GetComponentInChildren<Text>(), 22, Ink); return b;
        }

        internal StageHubLocationNodeView[] BuildNodes(StageHubLocationNodeView[] originals, StageMapLocationEntry[] destinations)
        {
            var views = new List<StageHubLocationNodeView>();
            var pinArt = Resources.Load<Sprite>(ArtPath + "InkPin");
            foreach (var e in destinations)
            {
                if (!Places.TryGetValue(e.locationId, out var place)) continue;
                var old = System.Array.Find(originals, v => v && v.locationId == e.locationId);
                var box = place.Hit;
                var top = At(box.x, box.y);
                var area = P.Place(paper, "Travel_" + e.locationId, top.x, top.y, box.width * 2, box.height * 2);
                var hit = area.gameObject.AddComponent<Button>(); hit.targetGraphic = P.Fill(area, Color.clear, true);
                hit.transition = Selectable.Transition.None;
                var node = area.gameObject.AddComponent<StageHubLocationNodeView>();
                node.AtlasPaperLabel = true; node.locationId = e.locationId; node.fallbackDisplayName = e.displayName; node.hitArea = hit;
                // Keep the native selection -> postcard sprite feed. The scene itself is on the
                // painting, not drawn a second time as an icon floating on a tile.
                node.nodeSprite = P.Solid(area, "Landmark", 0, 0, box.width * 2, box.height * 2, Color.white);
                node.nodeSprite.sprite = Resources.Load<Sprite>(ArtPath + place.Post);
                if (!node.nodeSprite.sprite && old && old.nodeSprite) node.nodeSprite.sprite = old.nodeSprite.sprite;
                node.nodeSprite.preserveAspect = true; node.nodeSprite.enabled = !hasPainting && node.nodeSprite.sprite; node.nodeSprite.raycastTarget = false;
                Vector2 label = (place.Label - box.position) * 2;
                float w = e.locationId == "location_shop" ? 116 : e.locationId == "location_home" ? 78 : 98;
                float x = label.x - w * .5f, y = label.y - 15;
                node.nameLabelBackground = CollectionSkin.Art(area, "Plaque", x, y, w, 31, "key", 7);
                node.locationNameText = D.Label(area, "PlaceName", x + 2, y, w - 4, 29, e.displayName, 20, Ink, TextAnchor.MiddleCenter);
                node.selectedOutline = P.Solid(area, "SelectedUnderline", x + 8, y + 29, w - 16, 4, Brick);
                node.locationPin = P.Solid(area, "SelectionPin", x + w - 3, y - 24, 24, 34, Color.white);
                node.locationPin.sprite = pinArt ? pinArt : old && old.locationPin ? old.locationPin.sprite : null;
                node.locationPin.preserveAspect = true;
                node.lockMarker = CollectionSkin.Art(area, "LockedBadge", x + w - 4, y + 8, 51, 24, "key", 5);
                node.lockText = D.Label(node.lockMarker.rectTransform, "Lock", 0, 0, 51, 24, "", 14, Ink, TextAnchor.MiddleCenter);
                if (owner.IsCurrentLocation(e.locationId))
                {
                    var face = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/XiaomanHudFace");
                    if (face)
                    {
                        var pin = CollectionSkin.Art(area, "HerePin", x - 32, y - 23, 42, 44, "key", 7).rectTransform;
                        var picture = P.Solid(pin, "Xiaoman", 3, 3, 36, 36, Color.white);
                        picture.sprite = face; picture.preserveAspect = true;
                    }
                    else D.Label(area, "Here", x - 58, y - 18, 68, 27, "当前位置", 14, Ink, TextAnchor.MiddleCenter);
                }
                views.Add(node);
            }
            return views.ToArray();
        }
        internal StageHubLocationInfoView BuildDetails()
        {
            var sheet = CollectionSkin.Art(paper, "Panel_LocationInfo", 850, 459, 382, 217, "paperFrame", 12).rectTransform;
            for (int i = 0; i < 15; ++i)
            {
                P.Solid(sheet, "PostmarkTop", 11 + i * 24, 6, 11, 2, Brick);
                P.Solid(sheet, "PostmarkBottom", 11 + i * 24, 208, 11, 2, Brick);
            }
            var preview = P.Solid(sheet, "Preview", 12, 54, 127, 96, Color.white);
            var info = sheet.gameObject.AddComponent<StageHubLocationInfoView>();
            info.previewImage = preview; info.locationNameText = D.Label(sheet, "LocationName", 150, 13, 216, 32, "", 25, Ink);
            P.Solid(sheet, "Underline", 149, 48, 215, 2, Brick);
            info.descriptionText = D.Label(sheet, "Description", 149, 55, 216, 60, "", 17, Ink, TextAnchor.UpperLeft);
            info.availabilityReasonText = D.Label(sheet, "Availability", 149, 114, 216, 43, "", 15, Brick, TextAnchor.UpperLeft);
            info.resultMessageText = D.Label(sheet, "Result", 15, 180, 352, 25, "", 14, Brick);
            info.statusBadgeText = D.Label(sheet, "State", 13, 17, 125, 25, "", 15, D.Muted, TextAnchor.MiddleCenter);
            info.confirmButton = MapButton(sheet, "Button_Confirm", 151, 158, 213, 34, "前往", () => {}, true);
            info.confirmButtonText = info.confirmButton.GetComponentInChildren<Text>(); return info;
        }

        internal void UpdateRoute(string from, StageHubLocationNodeView selection, bool canTravel)
        {
            string to = canTravel && selection ? selection.locationId : null;
            if (lastFrom == from && lastTo == to) return;
            lastFrom = from; lastTo = to;
            foreach (var stroke in strokes) if (stroke) Object.Destroy(stroke.gameObject);
            strokes.Clear();
            if (from == to || to == null || !Places.TryGetValue(from ?? "", out var a) || !Places.TryGetValue(to, out var b)) return;
            // Every gate has its own junction on the same main street. Connect those junctions
            // directly, rather than visiting a universal hub and then retracing the last block.
            Vector2[] x = a.Lane, y = b.Lane;
            float phase = 0f;
            for (int i = 1; i < x.Length; i++) AddLeg(x[i - 1], x[i], ref phase);
            AddLeg(x[x.Length - 1], y[y.Length - 1], ref phase);
            for (int i = y.Length - 1; i > 0; i--) AddLeg(y[i], y[i - 1], ref phase);
        }
        private void AddLeg(Vector2 a, Vector2 b, ref float phase)
        {
            a = At(a.x, a.y); b = At(b.x, b.y);
            float length = (b - a).magnitude;
            if (length < .01f) return;
            const float period = 17f, ink = 10f;
            // The pencil trail's rhythm continues through a corner instead of double-dashing it.
            for (float pos = -phase; pos < length; pos += period)
            {
                float start = Mathf.Max(0f, pos), end = Mathf.Min(length, pos + ink);
                if (end <= start) continue;
                var u = Vector2.Lerp(a, b, start / length); var v = Vector2.Lerp(a, b, end / length);
                strokes.Add(Mark(route, "RoutePaper", u, v, 8, Paper).GetComponent<Image>());
                strokes.Add(Mark(route, "RouteDash", u, v, 4, Brick).GetComponent<Image>());
            }
            phase = (phase + length) % period;
        }
    }
}