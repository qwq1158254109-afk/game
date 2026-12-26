using System;
using System.IO;
using AfterRain;
using UnityEngine;

// Exercise the project's real RainState and Unity math types, not a test copy of the movement logic.
// We set Feet at known safe points. This is a dialogue/state test, NOT a collision/path or visual test.
internal static class CheckMap
{
    public static string Run()
    {
        int checks = 0;
        void Expect(bool ok, string why) { if (!ok) throw new InvalidDataException("Map: " + why); checks++; }
        var club = RainSpace.Club + new Vector2(0,19);
        var board = RainSpace.Bill + new Vector2(0,17);
        var gate = RainSpace.Gate + new Vector2(0,24);
        var west = RainSpace.West;
        void Stand(RainState s, Vector2 p)
        {
            Expect(RainSpace.Allowed(p, s.Open), "invalid standing point");
            s.Feet = p;
        }
        void Leave(RainState s)
        {
            Stand(s,gate);
            Expect(s.Use()==Gesture.Leave && s.Ended && s.Available==Spot.None,"leave must never require errands");
            int before = s.Actions;
            Expect(s.Use()==Gesture.None && s.Actions==before, "extra interaction after exit");
        }
        var ignore = new RainState();
        Expect(ignore.HeardLine==RainLines.Start, "start");
        ignore.Time=4;
        Expect(ignore.HeardLine==RainLines.Retry, "retry");
        ignore.Time=28;
        Expect(ignore.HeardLine==RainLines.Window && !ignore.Sent && ignore.Actions==0, "autonomous rehearsal");
        Leave(ignore);
        var watch = new RainState();
        Stand(watch,board);
        Expect(watch.Use()==Gesture.Read && watch.Toast==RainLines.Read && watch.Read,"learn via board");
        watch.Time=32;
        Expect(watch.HeardLine==RainLines.Window && !watch.Sent, "learning is not telling");
        Stand(watch,west);
        Expect(watch.Available!=Spot.Company, "no false west audience");
        Leave(watch);

        var help = new RainState();
        Stand(help,club);
        Expect(help.Use()==Gesture.Tap && help.Toast==RainLines.Tap && !help.Sent, "tap");
        Expect(help.Use()==Gesture.See && help.Toast==RainLines.Tap && !help.Sent,"tap twice");
        Leave(help);
        // 0: board first, 1: first overhear, 2: tap first, 3: return after they resumed without you.
        for(int path=0;path<4;path++)
        {
            var s=new RainState();
            if(path>0)
            {
                Stand(s,club);
                s.Step(Vector2.zero,.1f,false);
                Expect(s.Heard,"heard");
                if(path==2) Expect(s.Use()==Gesture.Tap && s.HeardLine==RainLines.Tap,"tap before reading");
                if(path==3) s.Time=30;
            }
            Stand(s,board);
            Expect(s.Use()==Gesture.Read && !s.Sent && s.Toast==RainLines.Read,"board");
            var first=s.ReadAt;
            s.Time+=.5f;
            Expect(s.Use()==Gesture.Read && s.ReadAt==first && !s.Sent, "reread must not move NPCs");
            Stand(s,club);
            Expect(s.Use()==Gesture.Move && s.Sent && s.Toast==RainLines.Move && s.HeardLine==RainLines.Move,"tell");
            Expect(s.Use()==Gesture.None && s.Available==Spot.None, "old position inactive");
            Stand(s,west);
            Expect(s.Available!=Spot.Company,"not yet arrived");
            s.Time+=4;
            Expect(s.Available==Spot.Company && s.HeardLine==RainLines.West, "arrived");
            Expect(s.Use()==Gesture.See && s.Toast==RainLines.Agreement,"payoff");
            Leave(s);
        }
        return $"RainState: {checks} checks on 7 paths using actual map C# and Unity math; no renderer or scene loaded. PASS";
    }
}