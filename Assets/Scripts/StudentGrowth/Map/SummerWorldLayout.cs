using UnityEngine;

namespace StudentGrowth
{
    // One top-left grid for pavement, obstacle footprints, occlusion and interaction.
    // Each cell is a two-pixel cluster in the project's 1536 x 1024, 64 PPU maps.
    internal static class SummerWorldLayout
    {
        internal const int Width = 768, Height = 512, Unit = 32, FootOffset = 38;
        // Keep the old coordinate origin: saved positions, the paper map and the hillside do not move.
        internal const int StreetLeft = -160, StreetRight = 928;
        internal const int ShedDx = -272, ShedDy = -159;
        internal const string WestBike = "park_bike_west";
        internal static readonly Vector2 ShedApproach = new Vector2(-57, 294);
        internal static Vector2 At(float x, float y) => new Vector2((x-384f)/Unit, (256f-y)/Unit);
        internal static Vector2 Grid(Vector2 world) => new Vector2(384f+world.x*Unit, 256f-world.y*Unit+FootOffset);

        internal readonly struct Stop
        {
            internal readonly string id, label;
            internal readonly int x, y, range;
            internal Stop(string id, string label, int x, int y, int range)
            {
                this.id = id;
                this.label = label;
                this.x = x;
                this.y = y;
                this.range = range;
            }
            internal Vector2 Center => At(x, y-FootOffset);
        }

        // y is the player's foot line; the native interactor compares actor centres.
        internal const string OutsideCounter = "summer_counter_outside";
        // The existing south lane is the only open pavement leaving the map. Its
        // west shoulder goes to school; the wider centre and house sign still go home.
        internal const string SchoolWalk = "summer_school_walk";
        internal const string SchoolReturn = "summer_school_return";
        internal static Vector2 SchoolReturnSpawn => At(388, 431 - FootOffset);
        internal static readonly Stop[] Stops =
        {
            new Stop("summer_home",    "从路口回家",      384, 480, 25),
            new Stop(SchoolWalk,      "沿南巷步行去校门",  329, 454, 23),
            // The freezer is left of the door. Keep both E circles separate, including on pickup day.
            new Stop(OutsideCounter,    "在冰柜前买东西",   73, 226, 27),
            new Stop("summer_shop",     "和大爷说说话",    140, 231, 38),
            new Stop("summer_girl",    "拿相机的女孩",    113, 305, 39),
            new Stop("summer_comic",   "店外的漫画摊",    224, 232, 37),
            new Stop("summer_ball",    "旧球场外",        505, 391, 40),
            new Stop("summer_lot",     "两棵树间的空地",  536, 140, 38),
            new Stop("summer_brick",   "墙角的蓝砖",      555, 213, 30),
            new Stop("summer_clap",    "矮墙外的回声",    549, 313, 32),
            new Stop("summer_gap",     "从缺口探头",      455, 253, 30),
            new Stop("summer_shelter", "长廊的檐下",      671, 194, 37),
            new Stop("summer_hill",    "望城坡的台阶",    336, 126, 37),
            new Stop("summer_bike",    "铁皮车棚",        219, 452, 39)
        };

        internal static Vector2 ShopSpawn => At(160, 281-FootOffset);

        internal readonly struct Base
        {
            internal readonly string name;
            internal readonly int x, y, w, h;
            internal Base(string name, int x, int y, int w, int h)
            {
                this.name = name;
                this.x = x;
                this.y = y;
                this.w = w;
                this.h = h;
            }
            internal Vector2 Center => At(x+w*.5f, y+h*.5f);
            internal Vector2 Size => new Vector2(w, h)/Unit;
        }

        internal static readonly Base[] Solids =
        {
            new Base("North", StreetLeft, 0, StreetRight-StreetLeft, 75),
            new Base("South", StreetLeft,494,StreetRight-StreetLeft,18),
            new Base("West", StreetLeft, 75, 16, 419),
            new Base("East", StreetRight-16,75,16,419),
            new Base("Store",        22,  75, 224, 105),
            new Base("BackCorner",  246,  75,  32, 106),
            new Base("Bottles",     246, 181,  32,  13),
            new Base("IceBox",       48, 180,  52,  16),
            new Base("Tower",       383,  75,  55,  24),
            new Base("WallTurn",    280, 165,  13,  97),
            new Base("WallWest",    293, 248, 122,  14),
            new Base("WallEast",    495, 248, 251,  14),
            new Base("VerandaLeft", 614, 158,   9,  10),
            new Base("VerandaRight",722, 158,   9,  10),
            new Base("ShelterBench",638,  79,  70,  21),
            new Base("CourtWall",   545, 331, 201,  15),
            new Base("CourtLip",    545, 346,  12,  13),
            new Base("CourtFoot",   545, 426,  12,  68),
            new Base("CourtSouth",  557, 474, 189,  20),
            new Base("CourtEast",   746, 330,  10, 164),
            new Base("ArcadeEnd",   862, 153,   8,  13),
            new Base("LoadingWall", StreetLeft+16,75,166,42),
            new Base("BikeStand",   143+ShedDx,371+ShedDy,138,30),
            new Base("LaneLamp",    320, 348,  15,  12),
            new Base("TreeWest",     38, 266,  19,  17),
            new Base("TreeNear",   -117, 435,  19,  17),
            new Base("TreeNorth",   470,  75,  19,  17),
            new Base("TreeEast",    582,  75,  19,  17),
            new Base("TreeCross",   221, 291,  19,  17),
            new Base("TreeRim",     861, 372,  19,  17)
        };
        // A second gate seals the court only after its last game. No collider in the walkable breach.
        internal static readonly Base ClosedGate = new Base("CourtGate",545,359,12,67);
    }
}
