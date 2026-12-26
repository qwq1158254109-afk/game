using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using P = StudentGrowth.PrototypeUiKit;
using D = StudentGrowth.DeskCollectionUi;
using static StudentGrowth.SummerWorldLayout;

namespace StudentGrowth
{
    // Built instead of the street (not over it): colliders and E targets can never
    // bleed into a second map, and the old campaign sees neither installation.
    public sealed partial class SummerWorld
    {
        private bool outdoor;
        // Arrival and departure are scene-scoped. Keep her here through the last
        // handful of soil and the closing line, not after a trip back to town.
        private bool atStoneTogether;
        private readonly List<SpriteRenderer> hillLayers = new List<SpriteRenderer>();
        private SpriteRenderer neighbor, photographer;
        internal SpriteRenderer Spokes { get; private set; }

        private void BuildHillside(Transform old, GameSessionState state)
        {
            map.displayName = "望城坡";
            foreach (var b in SummerOutdoorLayout.Solids)
            {
                ColliderFor(b);
                if (b.name.StartsWith("Tree", StringComparison.Ordinal))
                    Reuse(old, b, b.name == "TreeEast" || b.name == "TreeWest" ? "Tree_RightMiddle" : "Tree_TopLeft");
                else if (b.name.EndsWith("Bench", StringComparison.Ordinal)) Reuse(old, b, "Bench_Left");
            }
            SummerWorldInk.PaintOutdoor(layer =>
            {
                string n = layer.name;
                Transform parent = n.StartsWith("L2 ", StringComparison.Ordinal) ? ground :
                    n.StartsWith("L3 ", StringComparison.Ordinal) ? water :
                    n.StartsWith("L4 ", StringComparison.Ordinal) ? lighting :
                    n.StartsWith("L5 Top ", StringComparison.Ordinal) ? tops : bases;
                var part = Strip(parent, layer, n, 0, layer.h, SummerOutdoorLayout.Alpha(n));
                if (SummerOutdoorLayout.Fade(n)) FadeWhenBehind(part, broad: true);
                if (n == "L5 Shed spokes") Spokes = part;
                hillLayers.Add(part);
            });
            void Place(string id, Vector2 point)
            {
                Child(street, id, point).gameObject.AddComponent<PlayerSpawnPoint>().spawnPointId = id;
            }
            Place("summer_entry_hill", SummerOutdoorLayout.Spawn);
            Place("summer_entry_bike", SummerOutdoorLayout.BikeSpawn);
            Place("summer_entry_picnic", SummerOutdoorLayout.PicnicSpawn);
            // Both stone faces already block the sides; the lower corridor stays open.
            floodBarrier = ColliderFor(new Base("Steep steps in flood", 294, 249, 206, 9));
            floodBarrier.SetActive(false);
            stepWash = Child(water, "Runnels across steep steps", At(397,254)).gameObject.AddComponent<SpriteRenderer>();
            var stream = new int[206 * 11];
            for (int x = 0; x < 206; x++)
            {
                int y = 3 + Mathf.RoundToInt(2f * Mathf.Sin(x * .12f)) + (x / 47) % 2;
                if (x % 47 < 36) stream[y * 206 + x] = 0x718787;
                if (x % 51 > 8 && x % 51 < 28) stream[(y+3)*206+x] = 0xb5c5bb;
            }
            stepWash.sprite = MakeSprite("Rain crossing the steps", stream, 206, 11, 225);
            stepWash.sortingOrder = -601;
            stepWash.enabled = false;
            map.defaultSpawnPointId = "summer_entry_hill";
            foreach (var stop in SummerOutdoorLayout.Stops) AddStop(stop);

            var art = Resources.Load<SummerWorldArt>("StudentGrowth/Art/SummerWorldArt");
            if (art && art.people)
            {
                neighbor = Actor(art.people, 96, "Neighbor");
                boy = Actor(art.people, 192, "Comic reader");
                athlete = Actor(art.people, 288, "Ball player", 128);
                photographer = Actor(art.people, 288, "Photographer");
                var camera = Child(photographer.transform, "Camera", new Vector2(0,.84f)).gameObject.AddComponent<SpriteRenderer>();
                camera.sprite = MakeSprite("Camera", CameraIcon(), 13, 9, 255);
            }
            ApplyHillside(state.summerStory);
        }

        private void ApplyHillside(SummerStoryState t)
        {
            foreach (var view in hillLayers)
                view.enabled = SummerOutdoorLayout.Visible(view.name, t);
            if (!neighbor) return;
            if (t.day == 6 && t.visitedGate && !t.witnessedBurial) atStoneTogether = true;
            bool gathering = SummerStory.NeighborAtPark(t) || (t.day == 6 && atStoneTogether && t.witnessedBurial);
            neighbor.enabled = gathering || SummerStory.NeighborAtShelter(t);
            if (gathering)
            {
                if (t.visitedGate) Stand(neighbor, 592, 116); // Beside the path, north of the garden hedge.
                else Stand(neighbor, 423, 199);
            }
            else Stand(neighbor, 549, 391);
            boy.enabled = SummerStory.ComicAtShelter(t);
            Stand(boy, 674, 412);
            athlete.enabled = SummerStory.AthleteAtShelter(t);
            Stand(athlete, 643, 452);
            bool atShelter = SummerStory.PhotographerAtShelter(t);
            photographer.gameObject.SetActive(atShelter || SummerStory.PhotographerAtView(t));
            if (atShelter) Stand(photographer, 570, 452);
            else Stand(photographer, 110, 155);
            photographer.transform.GetChild(0).GetComponent<SpriteRenderer>().sortingOrder = photographer.sortingOrder + 1;
        }

        // Reconstruct the developed print from the actual courtyard sprites. The
        // guest list is the frozen meal, not whoever happens to be here today.
        // The camera owner's timer always puts her in frame, the player's spot
        // stays empty if she stepped away. No image data goes into a save slot.
        internal GameObject ShowPrint(SummerStoryState t)
        {
            if (!outdoor || !t.photoTaken || !t.photoDeveloped || !t.sawClassPicture ||
                !neighbor || !photographer || !boy || !athlete || !map.playerController) return null;
            var art = Resources.Load<SummerWorldArt>("StudentGrowth/Art/SummerWorldArt");
            if (t.inPhoto && (!art || !art.frontIdle)) return null;
            var root = new GameObject("Summer print", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 209;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.matchWidthOrHeight = .5f;
            var card = P.Place((RectTransform)root.transform, "Print border", 0, 48, 412, 280);
            card.anchorMin = card.anchorMax = new Vector2(.5f,1);
            card.pivot = new Vector2(.5f,1);
            P.Solid(card, "Shadow", 4, 5, 412, 280, new Color32(60,32,25,85));
            P.Solid(card, "Ivory", 0, 0, 412, 280, new Color32(255,247,222,255));
            var frame = P.Place(card,"Exposure", 10, 10, 392, 226);
            frame.gameObject.AddComponent<RectMask2D>();
            const int left=514, top=262;
            // Crop by the material grid. The roof, frame and floor are real L2–L5 layers;
            // skip present-day sunlight and any objects taken off the table at lunch.
            foreach (var pane in hillLayers)
            {
                if (pane.name == "L3 Drips" && !SummerStory.ForecastWet(t)) continue;
                switch (pane.name)
                {
                    case "L2 Meadow": case "L2 Rain boards": case "L4 Contact shadows":
                    case "L5 Arcade back": case "L5 Arcade posts": case "L5 Top tiles": case "L3 Drips":
                        break;
                    default: continue;
                }
                var bounds = pane.bounds;
                Vector2 min = Grid(new Vector2(bounds.min.x, bounds.max.y));
                P.Solid(frame,pane.name,(min.x-left)*2,(min.y-FootOffset-top)*2,
                    bounds.size.x*64,bounds.size.y*64,Color.white).sprite = pane.sprite;
            }
            void Person(string label, Sprite sprite, int x, int y, int width)
            {
                if (!sprite) return;
                P.Solid(frame,label,x-width/2,y-width,width,width,Color.white).sprite=sprite;
            }
            // The middle seat remains free when the player operated the camera.
            // Use the actual front-idle asset even when reading with our back to the camera.
            int shift = t.athleteAtMeal ? -8 : 27;
            Person("Comic reader",boy.sprite, 67 + shift, 207, 144);
            Person("Neighbor",neighbor.sprite, 138 + shift, 216, 144);
            Person("Photographer",photographer.sprite, 272 + shift, 212, 144);
            if (t.athleteAtMeal) Person("Ball player",athlete.sprite,339 + shift,205,144);
            if (t.inPhoto) Person("Player",art.frontIdle,206 + shift,207,116);
            string sky = SummerStory.ForecastWet(t) ? "雨小了" : t.sundaySky == "wind" ? "风里" : "晴天";
            D.Label(card,"Photo back",17,239,380,36,"长廊  /  " + sky + "         ·         " +
                t.photoPeople + " 个人",19,D.Ink,TextAnchor.MiddleCenter);
            return root;
        }
    }
}
