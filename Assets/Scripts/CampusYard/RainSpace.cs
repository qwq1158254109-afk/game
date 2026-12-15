using System;
using UnityEngine;

namespace AfterRain
{
    public enum Spot { None, Club, Playbill, Plank, Gate, Company }
    public enum Gesture { None, Tap, Read, Bridge, Move, See, Leave }

    // Design coordinates are foot contacts in a 640 x 360 drawing. The visual avatar,
    // awnings, and tree crowns can overlap; only their ground contacts block walking.
    public static class RainSpace
    {
        public const int Width=640, Height=360;
        public static readonly Vector2 Spawn = new Vector2(90,276);
        public static readonly Vector2 Club = new Vector2(202,89);
        public static readonly Vector2 Bill = new Vector2(426,266);
        public static readonly Vector2 Handle = new Vector2(314,246);
        public static readonly Vector2 Gate = new Vector2(554,79);
        public static readonly Vector2 West = new Vector2(89,169);
        public const int WestEdge=46, EastEdge=592, NorthEdge=90, SouthEdge=317;
        public const int GapL=284, GapR=344, GapTop=183, GapBase=242;
        public static readonly int[] Posts = {48,138,270,373,480};
        public static readonly int[] WestPosts = {217,302};
        public static readonly Rect[] Solid = {
            // Raised planting beds north of the flooded path. Use the same bounds for drawing.
            new Rect(164,156,110,42), new Rect(354,156,108,42),
            new Rect(157,168,10,59), new Rect(458,168,11,59),
            new Rect(162,224,109,19), new Rect(359,224,105,19),
            new Rect(400,242,52,28),    // Activity board
            new Rect(510,89,12,9), new Rect(586,89,12,9), // Exit posts
            new Rect(41,136,14,10), new Rect(131,136,14,10),
            new Rect(263,136,14,10), new Rect(366,136,14,10), new Rect(473,136,14,10),
            new Rect(41,212,14,10), new Rect(131,212,14,10),
            new Rect(41,297,14,10), new Rect(131,297,14,10)
        };
        public static bool Allowed(Vector2 p,bool open)
        {
            if(p.x<WestEdge || p.x>EastEdge || p.y<NorthEdge || p.y>SouthEdge) return false;
            if(p.x>153 && p.x<473 && p.y>GapTop-3 && p.y<GapBase+3 &&
               (!open || p.x<GapL+5 || p.x>GapR-5)) return false;
            foreach(var r in Solid) if(p.x>r.xMin-5 && p.x<r.xMax+5 && p.y>r.yMin-3 && p.y<r.yMax+3) return false;
            return true;
        }
        public static Vector2 Walk(Vector2 p,Vector2 delta,bool open,bool actors=false)
        {
            // Axis separation for smooth sliding. Substeps also bound the fast-run sweep on hitchy frames.
            int n=Math.Max(1,Mathf.CeilToInt(delta.magnitude/2));
            Vector2 step=delta/n;
            for(int i=0;i<n;i++)
            {
                var x=new Vector2(p.x+step.x,p.y);
                if(Allowed(x,open) && (!actors || ClearActors(p,x)))p=x;
                var y=new Vector2(p.x,p.y+step.y);
                if(Allowed(y,open) && (!actors || ClearActors(p,y)))p=y;
            }
            return p;
        }
        static float StageSpace(Vector2 p)
        {
            float dx=Mathf.Abs(p.x-West.x)-24,dy=p.y-161;
            return dx*dx+dy*dy*1.75f;
        }
        // Don't trap a visitor if a performer arrives while the visitor is already on stage.
        internal static bool OutsidePerformers(Vector2 point) => StageSpace(point)>=13*13;
        static bool ClearActors(Vector2 previous,Vector2 next) => OutsidePerformers(next) || StageSpace(next)>StageSpace(previous);
        public static bool Near(Vector2 p,Vector2 at,float dx,float dy) =>
            Mathf.Abs(p.x-at.x)<=dx && Mathf.Abs(p.y-at.y)<=dy;
    }

    public sealed class RainState
    {
        public Vector2 Feet=RainSpace.Spawn;
        public Vector2 Face=Vector2.up;
        public float Time,Stride;
        public bool Moving,Read,Tapped,Sent,Ended,Heard;
        public float PlankAt=-100,SignalAt=-100,ReadAt=-100,BeatAt=-100,ToastUntil;
        public string Toast="";
        Spot saidAt;
        public bool ShowToast => Time<ToastUntil && (Available==Spot.None || Available==saidAt);
        public int Actions { get; private set; }
        public bool Placed => PlankAt>=0;
        public bool Open => Placed && Time-PlankAt>=.61f;
        public float Extend => Placed?Mathf.Clamp01((Time-PlankAt)/.6f):0;
        public float Travel => Sent ? Mathf.Clamp01((Time-SignalAt)/3.5f) : 0;
        public int Act => Sent ? (Travel>=1?4:3) : (Tapped || Time>=28 ? 2 : (Time>=10?1:0));
        public bool InClub => RainSpace.Near(Feet, RainSpace.Club, 54,43);
        public bool OnBridge => Open && Feet.y>RainSpace.GapTop && Feet.y<RainSpace.GapBase &&
                               Feet.x>=RainSpace.GapL && Feet.x<=RainSpace.GapR;

        public Spot Available
        {
            get
            {
                if(Ended)return Spot.None;
                if(RainSpace.Near(Feet,RainSpace.Gate,32,39))return Spot.Gate;
                if(!Placed && Feet.y>=245 && RainSpace.Near(Feet,RainSpace.Handle,38,40))return Spot.Plank;
                if(RainSpace.Near(Feet,RainSpace.Bill,39,35))return Spot.Playbill;
                if(Act==4 && RainSpace.Near(Feet,RainSpace.West,34,36))return Spot.Company;
                if(!Sent && InClub)return Spot.Club;
                return Spot.None;
            }
        }
        public string Prompt => Available switch
        {
            Spot.Club => Read ? "告诉小乔：改到西廊了" : (Tapped ? "再听听" : "给他们敲两拍"),
            Spot.Plank => "放下过水木板",
            Spot.Playbill => Read ? "再看一眼改场通知" : "掀开被雨粘住的节目单",
            Spot.Gate => "从校门离校",
            Spot.Company => "听西廊的开场",
            _ => ""
        };
        public string HeardLine
        {
            get
            {
                if(Sent) return Act==4 ? RainLines.West : RainLines.Move;
                if(Tapped && Time-BeatAt<3.2f) return RainLines.Tap;
                if(Time>=28)return RainLines.Window;
                return ((int)(Time/3.8f)&1)==0 ? RainLines.Start : RainLines.Retry;
            }
        }
        public string LastLine => Sent
            ? (Travel<1 ? "出了校门，还听得见他们搬凳子的声音。" : "那句开场白，这次从西廊传了出来。")
            : Tapped ? "走到校门口，还能跟着窗里的声音打两拍。"
            : Read ? "节目单上改过的那两个字，被我记住了。"
            : Placed ? (Time-PlankAt>4.5f ? "那只猫也踩着木板，过了积水。" : "积水上，留下了一条干燥的小路。") 
            : Heard ? "出了校门，还能听见窗边的排练声。" : "雨刚停。绕过积水，就到了回家的路。";
        public void Say(string s,float seconds=2.6f) { saidAt=Available;Toast=s;ToastUntil=Time+seconds; }
        public void Step(Vector2 input,float dt,bool run)
        {
            if(Ended) return;
            Time+=dt;
            if(input.sqrMagnitude>.01f)
            {
                Face=input.normalized;
                var before=Feet;
                Feet=RainSpace.Walk(Feet,Face*((run?119:78)*dt),Open,Act==4);
                float d=(Feet-before).magnitude;
                Moving=d>.001f;
                Stride+=d;
            } else Moving=false;
            if(InClub)Heard=true;
        }
        public Gesture Use()
        {
            var where=Available;
            if(where==Spot.None) return Gesture.None;
            Actions++;
            switch(where)
            {
                case Spot.Plank:
                    PlankAt=Time;return Gesture.Bridge;
                case Spot.Playbill:
                    if(!Read)ReadAt=Time;
                    // The board stays open until dismissed. Do not replay a timed toast underneath.
                    Read=true;Moving=false;Say(RainLines.Read,0);return Gesture.Read;
                case Spot.Club:
                    if(Read)
                    {
                        Sent=true; SignalAt=Time; Say(RainLines.Move);return Gesture.Move;
                    }
                    if(!Tapped)
                    {
                        Tapped=true;BeatAt=Time;Say(RainLines.Tap);return Gesture.Tap;
                    }
                    Say(Time-BeatAt<.25f?RainLines.Tap:RainLines.Retry); return Gesture.See;
                case Spot.Company:
                    Say(RainLines.Agreement);return Gesture.See;
                case Spot.Gate:
                    Ended=true;Moving=false;Toast=""; return Gesture.Leave;
                default: return Gesture.None;
            }
        }
    }
}