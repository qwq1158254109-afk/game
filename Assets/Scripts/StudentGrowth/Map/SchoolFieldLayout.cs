using UnityEngine;

namespace StudentGrowth
{
    /// <summary>Physical landmarks shared by the editable playground scene and its existing activities.</summary>
    public static class SchoolFieldLayout
    {
        public const string ArrivalId = "field_from_corridor";
        public static readonly Vector2 Size = new Vector2(78f, 36f);
        public static readonly Vector2 EntranceSpawn = new Vector2(-18f, 11.75f);
        public static readonly Vector2 ReturnDoor = new Vector2(-18f, 13.45f);
        public static readonly Vector2 Infield = new Vector2(-11f, -2.3f);
        public static readonly Vector2 CourtEntrance = new Vector2(15.5f, 6.3f);
        public static readonly Vector2 CourtCenter = new Vector2(23.5f, -.6f);
        public static readonly Vector2 CourtArtScale = new Vector2(1.34f, 1.63f);
        public static readonly Vector2 StorageCenter = new Vector2(-.78f, 14.04f);
        public static readonly Vector2 StandCenter = new Vector2(-29.4f, 14.1f);

        public static Vector2 Track(float u, float v) =>
            Infield + new Vector2((u - 384f) / 16f, (296f - v) / 16f);
        public static Vector2 Court(float u, float v) =>
            CourtCenter + new Vector2((u - 384f) * CourtArtScale.x / 32f, (296.5f - v) * CourtArtScale.y / 32f);
        public static Vector2 Storage(float u, float v) =>
            StorageCenter + new Vector2((u - 611.5f) / 32f, (68f - v) / 32f);
        public static Vector2 Stand(float u, float v) =>
            StandCenter + new Vector2((u - 160f) / 32f, (75f - v) / 32f);
        public static readonly Vector2 StorageDoor = new Vector2(-1.55f, 11.58f);
        public static readonly Vector2 PracticeStand = Storage(657.5f, 140f);
        public static readonly Vector2 PracticeWall = Storage(687f, 121f);
        public static readonly Vector2 RelayDesk = Stand(135f, 153f);
        public static readonly Vector2 RelayExchange = Track(267f, 160f);
        public static readonly Vector2 RelayFinish = Track(538f, 160f);

        // A new field visit always starts just south of the north stairs. Loading a
        // saved position does not call here and continues to own its recorded facing.
        internal static bool ArrivesInward(string scene, string spawn) =>
            scene == CampusSchoolWalk.Field && spawn == ArrivalId;
    }
}
