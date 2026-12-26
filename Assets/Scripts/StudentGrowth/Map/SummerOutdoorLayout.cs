using UnityEngine;
using static StudentGrowth.SummerWorldLayout;

namespace StudentGrowth
{
    // One walkable hillside, not three modal illustrations. Stops, blockers and the
    // drawings share the street's top-left 768 x 512 survey grid (two texels per cell).
    internal static class SummerOutdoorLayout
    {
        internal static Vector2 Spawn => At(384, 438-FootOffset);
        internal static Vector2 BikeSpawn => At(263, 447-FootOffset);
        internal static Vector2 PicnicSpawn => At(531, 431-FootOffset);

        internal static readonly Stop[] Stops =
        {
            new Stop("summer_lane",      "沿原路回老街",   384,481,26),
            new Stop("summer_view",      "旧观景台",       163,151,34),
            new Stop("summer_park_gate", "坡顶小公园门口", 476,199,32),
            new Stop("summer_stone",     "园里的小径",     646,142,29),
            new Stop("summer_shed",      "车棚里的自行车", 188,406,41),
            new Stop("summer_picnic",    "树下的长廊",     614,390,43)
        };

        // No collider on eaves, on the threshold, or on the open stair.
        // West and east abutments overlap their connected, unwalkable slopes;
        // there is no hidden strip the player can enter from the side.
        internal static readonly Base[] Solids =
        {
            new Base("North",        0,  0,768, 59),
            new Base("South",        0,494,768, 18),
            new Base("West",         0, 59, 24,435),
            new Base("East",       744, 59, 24,435),
            new Base("Lookout",     24, 59,243, 28),
            new Base("ParkSpur",   371, 59, 28,111),
            new Base("ParkLintel", 399,156,  6, 14),
            new Base("ParkFence",  534,156,210, 86),
            new Base("WestFace",    24,209,270, 62),
            new Base("EastFace",   500,217,244, 54),
            new Base("Workshop",    61,271,201, 39),
            new Base("RepairRack", 141,310, 93, 39),
            new Base("ToolStand",   79,336, 22, 19),
            new Base("ShedPostL",   61,355, 11, 12),
            new Base("ShedPostR",  252,355, 11, 12),
            new Base("Arcade",     520,271,182, 23),
            new Base("PicnicBench",579,308, 70, 21),
            new Base("PicnicPostL",520,354, 10, 12),
            new Base("PicnicPostR",692,354, 10, 12),
            new Base("Boundary",   665, 83, 25, 19),
            new Base("TreeWest",    43,156, 19, 17),
            new Base("TreeRidge",  287,104, 19, 17),
            new Base("TreeEast",   712,130, 19, 17),
            new Base("TreeShed",    27,392, 19, 17),
            new Base("TreeMeadow", 475,353, 19, 17),
            new Base("TreeEdge",   715,400, 19, 17),
            new Base("TreeLane",   282,381, 19, 17)
        };

        internal static byte Alpha(string layer)
        {
            switch (layer)
            {
                case "L4 Contact shadows": return 76;
                case "L4 Dapple": return 40;
                default: return 255;
            }
        }

        internal static bool Fade(string layer) =>
            layer == "L5 Top tin" || layer == "L5 Top tiles" ||
            layer == "L5 Top west gate" || layer == "L5 Top east gate";

        internal static bool Visible(string layer, SummerStoryState story)
        {
            bool sunday = story != null && story.day == 5;
            bool rain = SummerStory.IsWet(story);
            bool fixing = sunday && story.rain == "bike" && !story.rideLearned ||
                story != null && story.repairDay > 0 && story.repairDay == story.day && !story.wheelFixed;
            bool picnic = SummerStory.PicnicVisible(story) && !story.attendedMeal;
            switch (layer)
            {
                case "L5 Repair stool": return fixing || sunday && story.ridePromise && !story.dadSentWord;
                case "L3 Coursed rain": case "L3 Drips": return rain;
                case "L4 Dapple": return !rain;
                case "L5 Parked": return !fixing;
                case "L5 Repair": case "L5 Shed spokes": return fixing;
                case "L5 Wheel aligned": return fixing && story.wheelFixed;
                case "L5 Delivered cloth": return picnic && story.delivered && !rain;
                case "L5 Rolled cloth": return picnic && story.delivered && rain;
                case "L5 Wrapped lunch": return picnic && !story.movedParcel;
                case "L5 Comic": return picnic && !story.movedBook;
                // A mound is evidence of a witnessed event, never an invitation to the player.
                case "L2 Settled soil": return story != null && story.witnessedBurial;
                default: return true;
            }
        }
    }
}
