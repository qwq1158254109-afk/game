using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>Read-only view of physical keepsakes in the summer story. Never seeds the inventory or a save.</summary>
    public static class SummerPossessions
    {
        public readonly struct Entry
        {
            public string Key { get; }
            public string Label { get; }
            public string Description { get; }
            public int Count => 1;
            public Sprite Icon => SummerKeepsakeArt.Get(Key);
            internal Entry(string key, string name, string description) { Key=key; Label=name; Description=description; }
        }
        static readonly Entry[] All = {
            new Entry("summer_plane", "纸飞机", "隔壁女孩折来的那一架，字写在翅膀上。"),
            new Entry("summer_map_paper", "路线草稿纸", "画漫画的同学撕下的草稿纸，留着画去空地的路。"),
            new Entry("summer_brass_snap", "黄铜按扣", "短墙边捡到的按扣，背面还粘着一点蓝布。"),
            new Entry("summer_eraser", "半块橡皮", "找飞远的纸飞机时摸到的，去年丢的半块橡皮。"),
            new Entry("summer_truck_print", "冰棍车照片", "举相机的女孩多洗了一张，背后留着她的小字。"),
            new Entry("summer_group_print", "野餐合照", "举相机的女孩分给我的一张合照，白边还很整齐。"),
            new Entry("summer_letter", "写好的信", "亲手写好的一封信，现在由我收着。"),
            new Entry(GrowthFarewell.PhotoItem, "小学毕业照", "从老街的冲印袋里亲手接来的纸照。谁在镜头前、谁在镜头后，见毕业暑假手记。"),
            new Entry(GrowthFarewell.SignedItem, "同学录签名页", "搬家前递过纸，隔壁女孩亲手签在这一页。")
        };
        internal static int Mask(GameSessionState s)
        {
            var t=s?.summerStory;
            if(t==null || !SummerHomeOpening.IsActive(s)) return 0;
            int bits=0;
            if(s.HasStoryFlag(SummerHomeOpening.Read) && !t.gaveBackPlane && !t.buriedPlane && !t.pendingPlane && !t.deliveredPlane) bits|=1;
            if(t.hadMap && !t.paperGiven) bits|=2;
            if(t.collectedButton && !t.buttonReturned) bits|=4;
            if(t.foundEraser) bits|=8;
            if(t.receivedTruckPrint) bits|=16;
            if(t.photoGiven && !t.photoReturned) bits|=32;
            if(t.letterWhere=="mine") bits|=64;
            if(GrowthFarewell.HasOwnPrint(s)) bits|=128;
            if(GrowthFarewell.HasSignature(s)) bits|=256;
            return bits;
        }
        public static IEnumerable<Entry> Held(GameSessionState s) => Enumerate(Mask(s));
        internal static IEnumerable<Entry> Enumerate(int mask)
        {
            for(int i=0;i<All.Length;i++) if((mask & (1<<i))!=0) yield return All[i];
        }
        internal static bool Holds(GameSessionState s,string key)
        {
            int mask=Mask(s);
            for(int i=0;i<All.Length;i++) if(All[i].Key==key) return (mask & (1<<i))!=0;
            return false;
        }
    }
}
