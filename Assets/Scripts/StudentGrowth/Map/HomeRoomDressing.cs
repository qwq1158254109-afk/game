using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    // Visuals only. One instance on the existing FloorShade in each room; never spawns
    // colliders, tasks, lights, canvases or save state. The original props stay serialized.
    [DisallowMultipleComponent]
    public sealed class HomeRoomDressing : MonoBehaviour
    {
        private enum Room { Bedroom, Living, Kitchen, Study }

        [SerializeField] private Room room;
        [SerializeField] private FullscreenMapSceneController map;
        [SerializeField] private Texture2D atlas;
        [SerializeField] private SpriteRenderer furnishing;

        private readonly List<Sprite> owned = new List<Sprite>(10);
        private readonly List<SpriteRenderer> lamplight = new List<SpriteRenderer>(6);
        private Transform details;
        private Sprite original;
        private Sprite dayProp;
        [SerializeField] private Sprite dinner;
        private SpriteRenderer glazing;
        private SpriteRenderer sun;
        private Sprite daySky, sunsetSky, nightSky;
        private TimePeriod? shown;

        private void OnEnable()
        {
            if (atlas == null || atlas.width != 1024 || atlas.height != 768) return;
            if (details == null)
            {
                details = new GameObject("HomeKeepsakes").transform;
                details.SetParent(transform, false);
                if (furnishing != null) original = furnishing.sprite;
                Compose();
            }

            details.gameObject.SetActive(true);
            shown = null;
            Refresh();
        }

        private void OnDisable()
        {
            if (details != null) details.gameObject.SetActive(false);
            if (furnishing != null && dayProp != null &&
                (furnishing.sprite == dayProp || (dinner != null && furnishing.sprite == dinner)))
                furnishing.sprite = original;
        }

        private void OnDestroy()
        {
            if (details != null) Destroy(details.gameObject);
            foreach (Sprite sprite in owned) Destroy(sprite);
        }

        // The session may be assigned after scene activation, or replaced by a save load.
        private void LateUpdate()
        {
            if (details != null) Refresh();
        }

        private void Refresh()
        {
            TimePeriod now = map != null
                ? map.sessionState?.timeActionState?.currentPeriod ?? TimePeriod.Morning
                : TimePeriod.Morning;
            if (shown == now) return;
            shown = now;
            bool dark = now == TimePeriod.Evening || now == TimePeriod.Night;
            if (furnishing != null && dayProp != null)
                furnishing.sprite = dark && dinner != null ? dinner : dayProp;
            if (glazing != null)
                glazing.sprite = now == TimePeriod.Night ? nightSky : dark ? sunsetSky : daySky;
            if (sun != null)
            {
                sun.enabled = now != TimePeriod.Night;
                sun.color = dark ? new Color(1f, .72f, .54f, .54f) : Color.white;
            }
            foreach (SpriteRenderer lamp in lamplight) lamp.enabled = dark;
        }

        private void Compose()
        {
            switch (room)
            {
                case Room.Bedroom:
                    Window("TiedCurtains", 307, -22, 0, 0, 160, 60, 160, 110);
                    Sunshine(312, 100);
                    Lamps(208, 5, 116, 47);
                    Pool(160, 127);
                    break;
                case Room.Living:
                    // The woven entry mat uses the same native textile as the bedroom and study.
                    Place("FamilyAlbum", 411, -20, Cut(0, 64, 124, 48), 110);
                    Place("UmbrellaRail", 585, -18, Cut(220, 64, 118, 56), 110);
                    Lamps(551, 18, 550, 71);
                    Pool(511, 128);
                    break;
                case Room.Kitchen:
                    // Swap only the sprite on the original DiningTable/Visual: its
                    // Y sorting, contact area and action targets still belong to that table.
                    dayProp = original;
                    Place("DryingRail", 187, -20, Cut(0, 124, 94, 54), 110);
                    // The island now sits two world units closer to the sink (32 atlas pixels per unit).
                    Place("TeaTowel", 275, 195, Cut(400, 124, 36, 40), 1021);
                    Lamps(595, 16);
                    Pool(564, 248);
                    break;
                case Room.Study:
                    // Keep the original oak lamp and brass feet instead of the flat atlas substitute.
                    Place("CalendarBoard", 303, -21, Cut(344, 64, 150, 52), 110);
                    Window("ViewBetweenBlinds", 182, -7, 0, 330, 82, 54, 82, 681);
                    Place("ReadingBook", 123, 329, Cut(440, 124, 40, 24), 1431);
                    Sunshine(185, 132);
                    Lamps(107, 17, 410, 43, 94, 287);
                    Pool(132, 340);
                    break;
            }
        }

        private void Window(string label, int left, int top, int x, int y,
            int width, int height, int stride, int order)
        {
            daySky = Cut(x, y, width, height);
            sunsetSky = Cut(x + stride, y, width, height);
            nightSky = Cut(x + 2 * stride, y, width, height);
            glazing = Place(label, left, top, daySky, order);
        }

        private void Sunshine(int x, int y)
        {
            sun = Place("SunOnBoards", x, y, Cut(260, 182, 234, 159), -70);
        }

        private void Pool(int x, int y)
        {
            lamplight.Add(Place("LamplightOnFloor", x - 76, y - 40, Cut(0, 250, 152, 80), 6));
        }

        private void Lamps(params int[] centers)
        {
            Sprite halo = Cut(182, 180, 74, 70);
            for (int i = 0; i < centers.Length; i += 2)
                lamplight.Add(Place("WarmLamp", centers[i] - 37, centers[i + 1] - 35, halo, 120));
        }

        // Atlas coordinates stay relative to the original frame centre (384, 224).
        // The atlas and 1792 x 1024 home backgrounds both retain 64 pixels per unit.
        private Sprite Cut(int x, int y, int width, int height, float pivotX = .5f)
        {
            Rect region = new Rect(2 * x, atlas.height - 2 * (y + height), 2 * width, 2 * height);
            Sprite sprite = Sprite.Create(atlas, region, new Vector2(pivotX, .5f), 64f, 0,
                SpriteMeshType.FullRect);
            owned.Add(sprite);
            return sprite;
        }

        private SpriteRenderer Place(string label, int left, int top, Sprite sprite, int order)
        {
            SpriteRenderer r = new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(details, false);
            r.transform.localPosition = new Vector3(
                (left - 384f + sprite.rect.width * .25f) / 32f,
                (224f - top - sprite.rect.height * .25f) / 32f, 0f);
            r.sortingOrder = order;
            r.sprite = sprite;
            return r;
        }
    }
}
