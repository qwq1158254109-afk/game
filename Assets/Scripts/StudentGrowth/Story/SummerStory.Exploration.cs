using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // One clock for walking and chosen activities. Calendar dates remain the original
    // seven playable days, so a pre-exploration save never acquires invented history.
    public static partial class SummerStory
    {
        const int LastMinute = 21 * 60 + 30;
        const int LastKickoff = 18 * 60 + 30;
        const int LastLunch = 14 * 60;
        const int SundayFinish = 16 * 60;
        // A downpour interrupts lunch before it is actually eaten. Never replay this hour
        // or debit the full afternoon when the player leaves the table.
        static bool InterruptedLunch(SummerStoryState t) => t.day == 5 && t.sundaySky == "shower" && !t.covered;
        const int OverdraftPenalty = 12;
        const float SecondsPerMinute = 1.25f;
        static readonly int[] StartMinutes = { 0, 600, 540, 900, 600, 660, 840, 900, 0 };

        static int StartTime(SummerStoryState t)
        {
            if (t.day == 3 && !string.IsNullOrEmpty(t.dusk)) return 19 * 60;
            if (t.day == 5 && !string.IsNullOrEmpty(t.rain)) return 15 * 60;
            return StartMinutes[Math.Max(1, Math.Min(7, t.day))];
        }

        static string Clock(int minutes) => (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");

        public static void SyncClock(GameSessionState s)
        {
            var t = s?.summerStory;
            if (t == null || !SummerHomeOpening.IsActive(s) || GrowthOrdinary.Started(s) || t.day < 1 || t.day > 7) return;
            if (t.minuteOfDay <= 0 || t.clockDay > 0 && t.clockDay != t.day)
            {
                t.minuteOfDay = StartTime(t);
                t.roamSeconds = 0;
            }
            t.clockDay = t.day;
            t.minuteOfDay = Math.Min(t.minuteOfDay, LastMinute);
            StreetBallPilot.SettleClock(s);
            var clock = s.timeActionState ?? (s.timeActionState = new TimeActionState());
            clock.currentDay = t.day;
            clock.currentPeriod = t.minuteOfDay >= 1140 ? TimePeriod.Night :
                t.minuteOfDay >= 1020 ? TimePeriod.Evening :
                t.minuteOfDay >= 720 ? TimePeriod.Afternoon : TimePeriod.Morning;
            // The spring campaign still owns its action counter. Never spend or refill it here.
        }

        static void PassTime(GameSessionState s, int until)
        {
            var t = s.summerStory;
            t.minuteOfDay = Math.Min(LastMinute, Math.Max(t.minuteOfDay, until));
            if (t.mealEndMinute > 0 && t.minuteOfDay >= t.mealEndMinute && UnfinishedMeal(t))
                LeaveMeal(t); // The player wandered off without deciding to stay.
            if (t.day == 3 && t.minuteOfDay >= LastKickoff && string.IsNullOrEmpty(t.dusk))
            {
                t.dusk = "skip";
                if (t.waitPromise && !t.relayedChange && !t.waitedTogether) t.waitedInVain = true;
            }
            SyncClock(s);
        }

        // The caller passes only unblocked time spent walking, not menu/dialogue time.
        public static bool TickRoam(GameSessionState s, float elapsedSeconds)
        {
            var t = s?.summerStory;
            if (t == null || !SummerHomeOpening.IsActive(s) || GrowthOrdinary.Started(s) || t.day < 1 || t.day > 7 ||
                !string.IsNullOrEmpty(t.pendingChallenge) || !(elapsedSeconds > 0) || float.IsInfinity(elapsedSeconds))
                return false;
            SyncClock(s);
            if (t.minuteOfDay >= LastMinute) return false;
            t.roamSeconds += Math.Min(elapsedSeconds, LastMinute * SecondsPerMinute);
            int minutes = (int)(t.roamSeconds / SecondsPerMinute);
            if (minutes < 1) return false;
            t.roamSeconds -= minutes * SecondsPerMinute;
            PassTime(s, t.minuteOfDay + minutes);
            return true;
        }

        static void Sleep(GameSessionState s)
        {
            var t = s.summerStory;
            var p = s.playerState;
            int full = Math.Max(1, p.maxEnergy + t.capLossToday);
            t.capLossToday = Math.Min(full - 1, t.capLossTomorrow);
            t.capLossTomorrow = 0;
            p.maxEnergy = p.energy = full - t.capLossToday;
            t.day++;
            SyncClock(s);
        }

        // Preview and commit share these provisional tuning values. No cost on asking,
        // responding, pickup, card use, or the next step of an activity already begun.
        static (int end, int energy, bool essential) Activity(SummerStoryState t, string key)
        {
            int now = t.minuteOfDay;
            switch (key)
            {
                case "readBook": case "bookContinue": return (now + 35, 8, false);
                case "rule": case "shot": case "center": case "useLine": return (now + 40, 10, false);
                case "wait": case "test": return (1140, 18, true);
                case "waitDad": return (Math.Max(now, 720), 8, true);
                case "gateWait": return (now + 10, 0, false);
                case "adjustWheel": return (now + 70, 12, true);
                case "sit" when InterruptedLunch(t): return (Math.Max(Noon, now + 30), 6, true);
                case "stay" when t.mealEndMinute > 0 && UnfinishedMeal(t): return (t.mealEndMinute, 12, true);
                case "startWheel": case "sit": case "indoor": return (OldPicnic(t) ? now + 240 : SundayFinish, 18, true);
                case "rainStay": return (OldPicnic(t) ? now + 240 : SundayFinish, 0, false);
                case "nap": return (now + 45, -18, false);
                case "snack": return (now + 15, -12, false);
                default: return default;
            }
        }

        static bool Closed(SummerStoryState t, string key, int end)
        {
            if (end > LastMinute) return true;
            if (key == "wait" || key == "test")
                return t.day != 3 || !string.IsNullOrEmpty(t.dusk) || t.minuteOfDay >= LastKickoff;
            if (key == "sit" || key == "indoor" || key == "startWheel" || key == "rainStay")
                return t.day != 5 || t.minuteOfDay > LastLunch || !string.IsNullOrEmpty(t.rain) ||
                    key == "indoor" && t.sundaySky == "storm" &&
                    (!t.stormHostAgreed || !t.stormRoomVisited || PicnicClock(t) < Noon);
            if (key == "shot" || key == "rule" || key == "center" || key == "useLine")
                return end > 1140;
            if (key == "adjustWheel") return !RepairWindow(t) || t.wheelFixed || t.repairDay == t.day;
            if (key == "waitDad") return t.day != 2 || t.minuteOfDay >= 720;
            return false;
        }

        static (string, string) Nap(SummerStoryState t) =>
            t.restedDay != t.day && t.minuteOfDay + 45 <= LastMinute ? ("nap", "在凉席上打个盹") : default;
        static (string, string) Snack(SummerStoryState t) =>
            t.mealDay != t.day && t.minuteOfDay + 15 <= LastMinute ? ("snack", "吃半个馒头，喝点水") : default;

        static void Annotate(GameSessionState s, string id, SummerStoryBeat b)
        {
            var t = s.summerStory;
            if (b.speaker == "床边" && t.capLossTomorrow > 0)
                b.text += "\n下一段生活日的精力上限暂少 " + t.capLossTomorrow + "。";
            for (int i = 0; i < b.choices.Length; i++)
            {
                string key = b.choices[i];
                var cost = Activity(t, key);
                if (cost.end == 0) continue;
                if (Closed(t, key, cost.end))
                {
                    b.options[i] += " · 来不及了";
                    continue;
                }
                if (t.day == 3 && (key == "wait" || key == "test"))
                    b.text += HomeDeadline(t) == 19 * 60
                        ? "\n要待到 19:00。家里也是 19:00 等我，结束后再往家走就晚了。"
                        : t.reportedDay == t.day ? "\n要待到 19:00。跟妈妈说好了 20:00 前回家，还剩一个钟头。" : "\n要待到 19:00，天黑以后才能离开。";
                if (key == "sit" && InterruptedLunch(t))
                    b.text += "\n先帮忙，到时再决定。一起吃到 " + Clock(SundayFinish) + " 还要 12 点精力。";
                int gain = Math.Min(-cost.energy, s.playerState.maxEnergy - s.playerState.energy);
                b.options[i] += " · " + Clock(cost.end) + (cost.energy > 0 ?
                    " 精力−" + cost.energy : gain > 0 ? " 精力+" + gain : " 不费力");
            }
        }

        // An exhausted player is asked precisely once before spending tomorrow's energy.
        // The confirmation is checked against the current list like any other choice.
        static SummerStoryBeat PayOrPause(GameSessionState s, string id, ref string key)
        {
            var t = s.summerStory;
            var p = s.playerState;
            bool accepted = key.StartsWith("over:", StringComparison.Ordinal);
            if (accepted) key = key.Substring(5);
            var cost = Activity(t, key);
            if (cost.end == 0) return null;
            if (Closed(t, key, cost.end))
                return Say(Child, "这个点儿赶不上了。趁路灯还亮，慢慢走回去吧。");
            if (p.energy < cost.energy)
            {
                if (!cost.essential)
                    return Say(Child, "提不起劲儿了，先歇会儿，吃点东西再来吧。",
                        id == Rest ? Nap(t) : id == Desk && Nap(t).Item1 != null ? ("next", "去卧室打个盹") : default,
                        id == Desk || id == Rest ? Snack(t) : default, ("later", "先不忙，四处看看"));
                if (!accepted)
                    return Say(Child, "要一直待到 " + Clock(cost.end) + "。现在只有 " + p.energy + " 点精力。硬撑的话，明天的精力上限要少 " +
                        Math.Min(OverdraftPenalty, Math.Max(0, p.maxEnergy + t.capLossToday - 1)) + " 点，后天恢复。",
                        ("over:" + key, "这回我想留下"), ("later", "先歇一歇，不透支"));
                t.capLossTomorrow = Math.Min(OverdraftPenalty, Math.Max(0, p.maxEnergy + t.capLossToday - 1));
            }
            p.energy = Math.Min(p.maxEnergy, Math.Max(0, p.energy - cost.energy));
            // Reserve dusk before the generic expiry check. The actual activity sets
            // its own flag in Camera / NewField, and no other exposure can claim it.
            if (key == "wait" || key == "test") t.dusk = key == "wait" ? "truck" : "field";
            if (key == "sit" && InterruptedLunch(t)) t.mealEndMinute = SundayFinish;
            if (key == "stay" && UnfinishedMeal(t)) t.mealEndMinute = 0;
            PassTime(s, cost.end);
            if (key == "nap" || key == "snack")
            {
                if (key == "nap") t.restedDay = t.day;
                else t.mealDay = t.day;
                return Say(Child, (key == "nap" ? "竹席在脸上压出两道印子。" : "凉白开喝完了，碗边落了一圈馒头渣。") +
                    "现在是 " + Clock(t.minuteOfDay) + "，精力 " + p.energy + "/" + p.maxEnergy + "。");
            }
            return null;
        }

        // Exploration keeps one record per physical encounter, not per dialogue
        // opening. Check the whole combination before adding any use.
        public static bool CommitExploration(GameSessionState s, string eventId, params string[] methods)
        {
            var t = s?.summerStory;
            if (t == null || !SummerHomeOpening.IsActive(s) || string.IsNullOrEmpty(eventId) ||
                eventId.Contains(":") || methods == null || methods.Length == 0) return false;
            var uses = t.explorationUses ?? (t.explorationUses = new List<string>());
            foreach (var id in methods)
                if (!SummerChallenge.Knows(s, id) || Array.IndexOf(methods, id) != Array.LastIndexOf(methods, id) ||
                    uses.Contains(eventId + ":" + id)) return false;
            foreach (var id in methods)
            {
                uses.Add(eventId + ":" + id);
                SummerChallengeRules.Practise(s.summerChallenge, id, eventId);
            }
            return true;
        }

        public static bool HasOpportunity(SummerStoryState t, string id)
        {
            if (t == null || t.day >= 8 || !string.IsNullOrEmpty(t.pendingChallenge)) return false;
            // An appointment moves the reader, not every other available neighbour.
            if (Due(t))
            {
                if (t.meetPlan == "pickup" && id == Shop || t.meetPlan == "blue" && id == Brick ||
                    t.meetPlan == "clap" && t.clapAnswered && id == Gap) return true;
                if (id == Comic) return false;
            }
            switch (id)
            {
                case Girl: return !PhotographerAtView(t) && !PhotographerAtShelter(t) &&
                    (t.day <= 2 && t.heardDetour && !t.toldGirl || t.day == 2 && t.toldGirl && !t.foundTogether && t.minuteOfDay < 1080 &&
                     (t.borrowedDay != t.day || t.viewpointSeen && t.guideDay != t.day) ||
                     t.day == 3 && string.IsNullOrEmpty(t.dusk) && !t.declinedWatch ||
                     t.day == 4 && t.metGirl && !t.cameraPromised ||
                     t.day >= 6 && t.truckPrintReady && !t.sawPrint);
                case Shop: return !StoreClosed(t) && !t.heardDetour && t.day <= 2;
                case Ball: return t.day <= 2 && t.minuteOfDay <= 1100 && !t.kicked ||
                                       t.day == 3 && string.IsNullOrEmpty(t.dusk) && !t.fieldOffer;
                case Lot: return t.day == 3 && t.fieldOffer && string.IsNullOrEmpty(t.dusk) ||
                                 t.day == 4 && t.drewLine && !t.usedLine && t.minuteOfDay <= 1100;
                case Comic: return !ComicAtShelter(t) && t.lotSeen && t.meetDay == 0 && !t.comicWent && t.day <= 3;
                case View: return PhotographerAtView(t) && !t.foundTogether;
                case Shelter: return t.day == 4 && !t.invited ||
                    t.day == 5 && t.invited && !t.picnicPostponed && string.IsNullOrEmpty(t.rain) && t.minuteOfDay <= LastLunch ||
                    t.day >= 6 && PhotographerAtShelter(t);
                case Bike: return RepairWindow(t) && !t.rideLearned ||
                    t.day == 2 && t.earlyRide && !t.warnedEarly && !t.waitedForDad && t.minuteOfDay < 720 ||
                    t.day == 5 && t.ridePromise && !t.dadSentWord && string.IsNullOrEmpty(t.rain) && t.minuteOfDay <= LastLunch;
                case Home: return NeighborAtCourtyard(t) && !t.invitedToHill;
                case Gate: return NeighborAtPark(t) && !t.visitedGate;
                default: return false;
            }
        }
    }
}
