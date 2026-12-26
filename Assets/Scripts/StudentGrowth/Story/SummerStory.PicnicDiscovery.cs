using System;

namespace StudentGrowth
{
    public sealed partial class SummerStoryState
    {
        // Personal evidence, not triggers for the group's timetable or proof of attendance.
        public bool groupPicnicHeld; // world outcome; never presented as personal knowledge
        public bool noticedSundayTable, readSundayTrace;
        public string sundayWitness = "";
        public int actualRoofWaitDay, actualRoofWaitFrom, actualRoofWaitUntil;
        [NonSerialized] internal bool returningStraightFromRoof;
    }

    public static partial class SummerStory
    {
        static int PicnicClock(SummerStoryState t) => t.minuteOfDay > 0 ? t.minuteOfDay : StartTime(t);

        // The others set out lunch even if Xiaoman never hears about it. On a storm day
        // they take the food inside when the meeting window closes. A real agreement to
        // postpone overrides this timetable; an absent protagonist cannot cancel it.
        static bool GroupAtPicnic(SummerStoryState t)
        {
            if (t == null || t.day != 5 || t.picnicPostponed || t.indoorMeal || t.stormRoomVisited) return false;
            int now = PicnicClock(t);
            return now >= 11 * 60 && now < SundayFinish && (t.sundaySky != "storm" || now <= LastLunch);
        }

        static bool PicnicLeftTraces(SummerStoryState t) =>
            t != null && !t.picnicPostponed && ((t.day == 6 || t.day == 7) &&
            (t.groupPicnicHeld || !OldPicnic(t) || t.attendedMeal || t.leftEarly || t.delivered || t.seatWaited) ||
            t.day == 5 && (PicnicClock(t) >= SundayFinish || t.sundaySky == "storm" && PicnicClock(t) > LastLunch));

        static string WitnessMoment(SummerStoryState t) =>
            t.sundaySky == "storm" ? "storm" : PicnicClock(t) < Noon ? "setting" :
            IsWet(t) ? "rain" : t.sundaySky == "wind" ? "wind" : "sun";

        static string WhatIWatched(string moment)
        {
            switch (moment)
            {
                case "setting": return "他把画本夹在胳膊底下，腾出两只手帮她铺纸。饭盒还没开。";
                case "storm": return "一阵雷响，她把饭盒抱起来。他撑着门，等她把东西往里搬。";
                case "rain": return "一排雨珠从檐边落下。他把长凳上的画本往里挪了挪。";
                case "wind": return "风掀起包面包的纸，他赶紧拿铅笔盒把纸角压住。";
                default: return "她在凳子那头掰面包。一只麻雀跟着掉下去的碎屑跳了两步。";
            }
        }

        static SummerStoryBeat WatchPicnic(SummerStoryState t)
        {
            t.noticedSundayTable = true;
            t.sundayWitness = WitnessMoment(t);
            return Say(Child, "我在廊柱边停了停。" + WhatIWatched(t.sundayWitness),
                PicnicClock(t) <= LastLunch && string.IsNullOrEmpty(t.rain) ?
                    ("askPicnic", t.sundaySky == "storm" ? "走近问问要搬去哪儿" : "走近问问什么时候吃") : default, ("later", "看过了，接着走"));
        }

        static SummerStoryBeat MeetPicnic(SummerStoryState t)
        {
            t.noticedSundayTable = true;
            return Say("长廊", t.sundaySky == "storm" ? "一声闷雷，长凳上没摆桌。隔壁女孩抱着还没打开的饭盒往檐下走。" : PicnicClock(t) < Noon ? "平常空着的长凳上多了两只饭盒。那头有人把画本高高举起，给铺纸的人让地方。" :
                "两只饭盒摆在长凳上。廊柱后面传来笑声，和画纸翻过去的沙沙声。",
                ("watchPicnic", "站在廊柱旁看一会儿"),
                PicnicClock(t) <= LastLunch && string.IsNullOrEmpty(t.rain) ?
                    ("askPicnic", t.sundaySky == "storm" ? "问他们要把饭盒搬去哪儿" : "走近问问什么时候吃") : default, ("later", "从旁边走过"));
        }

        static SummerStoryBeat ReadPicnicTrace(SummerStoryState t)
        {
            t.readSundayTrace = true;
            string trace = t.sundaySky == "storm" ? "柱脚夹着一小片纸，上面画着饭盒，箭头弯向屋里。是谁画的，我认不出来。" :
                ForecastWet(t) ? "靠里那条板缝卡着一角包面包的油纸。外边一道泥水印，油纸却是干的。" :
                "凳板上留下两个方方的油印。缝里卡着一角包面包的纸，手指一碰就响。";
            return Say(Child, trace + "这里摆过饭盒。后来谁坐哪儿，我没看见。");
        }

        static string WitnessRecord(SummerStoryState t)
        {
            if (t.attendedMeal || t.picnicPostponed) return "";
            string record = !string.IsNullOrEmpty(t.sundayWitness) ?
                "廊柱旁 · " + WhatIWatched(t.sundayWitness) :
                t.noticedSundayTable ? "路过长廊时，长凳上摆着饭盒。" : "";
            if (t.readSundayTrace)
                record += (record.Length == 0 ? "" : "\n") + (t.sundaySky == "storm" ?
                    "收摊后 · 我找到一角画着饭盒的纸，箭头弯向屋里。" :
                    "收摊后 · 长凳缝里卡着包面包的纸。谁在那里吃过，我不知道。");
            return record;
        }

        static void AddBenchOption(SummerStoryBeat beat, string key, string label)
        {
            if (beat.choices.Length >= 4 || Array.IndexOf(beat.choices, key) >= 0) return;
            int at = beat.choices.Length;
            Array.Resize(ref beat.choices, at + 1);
            Array.Resize(ref beat.options, at + 1);
            beat.choices[at] = key;
            beat.options[at] = label;
        }

        static bool CanWaitUnderRoof(SummerStoryState t, string id) =>
            (id == Shelter || id == Bike) && t.outdoor && t.inStreet && t.outsideDay == t.day &&
            t.minuteOfDay < LastMinute && IsWet(t);

        // Only this physical, explicitly chosen wait can excuse its own immediate return.
        // Exiting a meal at noon, reading a forecast or spending the day fixing a bicycle
        // is not evidence. Older saves have day-long rain; newer forecasts clear at 17:00.
        static SummerStoryBeat WaitAndWalkHome(GameSessionState s, string id)
        {
            var t = s.summerStory;
            if (!CanWaitUnderRoof(t, id)) return Say(Child, "雨已经停了，用不着再躲。");
            int from = t.minuteOfDay;
            int until = Math.Min(from + 15, OldPicnic(t) ? LastMinute : RainClears);
            LeaveMeal(t);
            PassTime(s, until);
            t.actualRoofWaitDay = t.day;
            t.actualRoofWaitFrom = from;
            t.actualRoofWaitUntil = t.minuteOfDay;
            t.returningStraightFromRoof = true;
            try { OnReturn(t); } finally { t.returningStraightFromRoof = false; }
            return Go(t, "study");
        }

        internal static bool HasShelterExcuse(SummerStoryState t, int agreedMinute) =>
            t != null && t.returningStraightFromRoof && t.actualRoofWaitDay == t.day &&
            t.actualRoofWaitFrom > 0 && t.actualRoofWaitFrom <= agreedMinute &&
            t.actualRoofWaitUntil > agreedMinute && t.minuteOfDay == t.actualRoofWaitUntil;
    }
}
