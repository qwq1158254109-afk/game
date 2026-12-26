namespace StudentGrowth
{
    internal enum StreetBallResponse { None, Roll, HandOff, OwnPickup }

    // Additive to the current named summer. The original returnedByHand flag is
    // already evidence of an actual chosen hand-off, including earlier saves.
    internal static class StreetBallPilot
    {
        internal const int UntilMinute=1100;
        internal static bool Active(GameSessionState s)=>GrowthRelay.NewRun(s)&&!GrowthOrdinary.Started(s);
        internal static bool Loose(SummerStoryState t)=>t!=null&&!t.returnedByHand&&!t.ballRetrieved&&!t.stoppedBall&&!t.kicked&&!t.streetBallSelfCollected;
        internal static bool Offered(GameSessionState s)
        {
            var t=s?.summerStory;
            return Active(s)&&Loose(t)&&!t.outdoor&&t.day<=2&&t.minuteOfDay<=UntilMinute;
        }
        internal static int Stamp(GameSessionState s)
        {
            if(!Active(s))return 0;
            var t=s.summerStory;
            return (t.returnedByHand?1:0)|(t.streetBallSelfCollected?2:0)|(t.streetBallShelterSpoke?4:0)|(t.ballRetrieved?8:0);
        }

        // The boy can get his ball back even if a player never came outside.
        // Clock resolution does not create a relationship, reward, or eyewitness.
        internal static void SettleClock(GameSessionState s)
        {
            var t=s?.summerStory;
            if(Active(s)&&Loose(t)&&(t.day>=3||t.minuteOfDay>UntilMinute))
                t.streetBallSelfCollected=true;
        }

        internal static bool AtRainArcade(GameSessionState s)=>
            Active(s)&&s.summerStory.outdoor&&s.summerStory.day>=3&&!s.summerStory.streetBallShelterSpoke&&
            !s.summerStory.indoorMeal&&SummerStory.AthleteAtShelter(s.summerStory);
    }

    public static partial class SummerStory
    {
        static SummerStoryBeat StepAsideForBall(SummerStoryState t)
        {
            t.streetBallSelfCollected=true;
            var beat=Say("旧球场","我往旁边让了让。男孩自己绕过墙角，俯身把球收了回去。");
            beat.streetBallResponse=StreetBallResponse.OwnPickup;
            return beat;
        }

        static void AddBallArcadeGreeting(GameSessionState s,SummerStoryBeat beat)
        {
            var t=s.summerStory;
            t.streetBallShelterSpoke=true;
            t.knewClosedField=t.heardTrees=true;
            string greeting=t.returnedByHand?
                "抱球的男孩先认出了我：「"+CampusWeekIdentity.NameOf(s)+"！上回那球，是你从缺口递给我的。」\n":
                "抱球的男孩把球往腋下一夹。\n";
            beat.text=greeting+"「旧球场的网门封了。沿外墙往北绕，两棵树底下那块空地还能踢。」\n"+beat.text;
        }
    }
}
