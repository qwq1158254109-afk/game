using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // A summer method is not an old battle CardData. Stable IDs survive saving without
    // fabricating ScriptableObjects, borrowing the classroom deck, or filling empty slots.
    [Serializable]
    public sealed class SummerChallengeState
    {
        // Slot validation reads a fresh record before the codec. Populate would append the
        // saved six to the constructor's six, corrupting the hand on the very first Continue.
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<string> equipped = new List<string> { "feature", "order", "blue", "clap", "reverse", "recheck" };
        // P00 formal experience is separate from the old summer practice deck. Absent on legacy saves.
        public int growthExperienceVersion;
        public AutumnDailyRecord dailyLife; // Ordinary school days, independent of any athletics registration.
        public GrowthAfternoonState growthAfternoon; // Optional approved representative week slice; legacy saves stay on the old path.
        public bool noticedStoreSign;
        public string c07FirstSource;
        // Separate growth timeline; absent/null on old saves. Legacy summer days are never translated.
        public string growthSeason, relayRole;
        public string winterHomeChoice, springWorkChoice, springNote;
        public bool winterCalled, winterPact, winterScoreChecked, springGreeted;
        public int winterStock, springStock, farewellStock, juniorStock;
        public string juniorNavigation;
        public bool juniorEnteredHall, juniorReadFloor, juniorReadClass, juniorReachedClass, juniorGuidedSelf, juniorFollowed, juniorSawEmptyDoor;
        public int farewellPhase;
        public string farewellPhotoRole;
        public bool farewellReadNotice, farewellPrint, farewellSigned, farewellSawOff, farewellSawEmpty;
        public int relayMeetStock; // One race-day stock, independent of the archived summer day.
        public bool relayReceived, relayRanFinish, relayObservedFinish, relayWroteResult;
        public List<SummerMethodMemory> learned = new List<SummerMethodMemory>();
        public SummerChallengeTable map = new SummerChallengeTable();
        public SummerChallengeTable strips = new SummerChallengeTable();
        public SummerChallengeTable rain = new SummerChallengeTable();
    }

    [Serializable]
    public sealed class SummerMethodMemory
    {
        public string id, source;
        public bool usedOnMap, usedOnStrips, usedInRain, usedOnPhoto;
        public bool matchedOutlines;
        // One practice per distinct event. Existing three-location memories continue to count.
        [Newtonsoft.Json.JsonIgnore]
        public int Proficiency => (usedOnMap ? 1 : 0) + (usedOnStrips ? 1 : 0) +
                                  (usedInRain ? 1 : 0) + (usedOnPhoto ? 1 : 0);
    }

    [Serializable]
    public sealed class SummerChallengeTable
    {
        public string scenario, pending, feedback;
        public List<string> hand = new List<string>();
        public List<string> used = new List<string>();
        public int round, focus;
        public bool resolved, closed, exhausted;

        // Pencil drafts, evidence, final ink, agreement and physical hand-off are separate.
        // The actual meeting (including the reply and the walk to the gap) belongs to G5.
        public string landmark, arrow, guide, meeting;
        public bool wrongLandmark, wrongArrow, crossedLandmark, crossedArrow, crossedBlue;
        public bool erasedOnce, given;
        public bool separated, matched, redrawn;
        public string trace, rainSaved;
    }

    public sealed class SummerMethod
    {
        public readonly string Id, Name, Hint;
        public readonly int Cost;
        public readonly bool Basic;

        internal SummerMethod(string id, string name, int cost, string hint, bool basic = true)
        {
            Id = id; Name = name; Cost = cost; Hint = hint; Basic = basic;
        }
    }
}
