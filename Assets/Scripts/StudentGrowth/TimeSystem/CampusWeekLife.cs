using System;
using System.Linq;

namespace StudentGrowth
{
    public enum CampusWeekLifeAction { Walk, Jog, Dinner, Rest }

    public static class CampusWeekLife
    {
        internal const string FamilyDinner = "campus_week_v2_family_dinner";
        internal const string DinnerEcho = "campus_week_v2_dinner_echo";
        internal const string FridayRest = "campus_week_v2_friday_rest";
        private const string WalkDay = "campus_week_v2_walk_day_";
        private const string JogDay = "campus_week_v2_jog_day_";
        private const string ParkDinnerEcho = "campus_week_v2_park_dinner_echo";
        private const string DinnerDay = "campus_week_v2_dinner_day_";
        private const string SketchDay = "campus_week_v2_sketch_day_";
        private const string SketchDinnerEcho = "campus_week_v2_sketch_dinner_echo";

        internal static bool WalkedToday(GameSessionState s) => s.HasStoryFlag(WalkDay + CampusWeekV2.Day(s));
        internal static bool AteToday(GameSessionState s) => s.HasStoryFlag(DinnerDay + CampusWeekV2.Day(s));
        internal static bool SketchedToday(GameSessionState s) => s.HasStoryFlag(SketchDay + CampusWeekV2.Day(s));

        // The sketchbook travels with the player. Drawing from the seat, schedule or
        // study uses the same dated receipt; changing rooms never resets this page.
        internal static string SketchSubject(string scene)
        {
            switch (scene)
            {
                case "SchoolMapScene": return "窗边的树影";
                case CampusSchoolWalk.Corridor: return "走廊的光斑";
                case CampusSchoolWalk.Upper: return "窗边的纸鹤";
                case CampusSchoolWalk.Club: return "社团的长桌";
                case CampusSchoolWalk.Field: return "操场的篮架";
                case CampusFrontGate.SceneName: return "校门的砖路";
                case "HomeStudyRoomScene": return "书桌一角";
                default: return null;
            }
        }

        internal static string SketchChoice(GameSessionState s,string scene)
        {
            bool tired=s.playerState.energy<25;
            int gain=tired || CampusWeekSocial.DrawingCount(s)>=2 ? 1 : 2;
            return "速写"+SketchSubject(scene)+"（不推进时间，精力 −"+Math.Min(8,s.playerState.energy)+"，绘画 +"+gain+"）";
        }

        public static bool TrySketch(GameSessionState s,int day,string scene,out string result)
        {
            result="现在不能在这里速写。";
            string subject=SketchSubject(scene);
            if(subject==null || !CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekIdentity.SchoolStart) ||
                s.playerState==null || s.locationState==null ||
                s.locationState.currentLocationId!=(scene=="HomeStudyRoomScene"?"location_home":"location_school")) return false;
            int before=CampusWeekSocial.DrawingProgress(s), energy=s.playerState.energy, pressure=s.playerState.pressure;
            bool first=CampusWeekDeck.Owned(s,CampusWeekDeck.IdPrefix+"sketch")==null;
            if(!CampusWeekV2.TryActivity(s,day,TimePeriod.Afternoon,SketchDay+day,v=>{
                CampusWeekSocial.ApplyDrawing(v);
                v.SetStoryFlag(SketchDay+day+"_"+scene);
                if(CampusWeekDeck.Owned(v,CampusWeekDeck.IdPrefix+"sketch")==null)
                    throw new InvalidOperationException("没找到《一笔一画》。");
            },out result))return false;
            result="画下了"+subject+"。绘画 +"+(CampusWeekSocial.DrawingProgress(s)-before)
                +"，精力 "+Signed(s.playerState.energy-energy)+"，压力 "+Signed(s.playerState.pressure-pressure)+"。"
                +(first?"收藏《一笔一画》。":"")+(CampusWeekSocial.DueNow(s)?"阿禾还在等你。":"放学时间还在。");
            return true;
        }

        public static bool TryApply(GameSessionState state, int day, TimePeriod period,
            CampusWeekLifeAction action, out string result) =>
            TryApply(state, day, period, action, out result, out _);

        public static bool TryApply(GameSessionState state, int day, TimePeriod period,
            CampusWeekLifeAction action, out string result, out string conversation)
        {
            conversation = null;
            if (!CampusWeekV2.IsActive(state) || !Enum.IsDefined(typeof(CampusWeekLifeAction), action)
                || !Available(day, period, action) || (day == 5 && !state.HasStoryFlag(CampusWeekV2.QuizSettled)))
            {
                result = "这件事这个时段还不能做。";
                return false;
            }

            var p = state.playerState;
            int energy = p.energy, pressure = p.pressure, sports = p.sports;
            string label;
            bool hasEcho = action == CampusWeekLifeAction.Dinner && day == 3
                && state.HasStoryFlag(PrimarySameNumbers.DeskTried) && !state.HasStoryFlag(DinnerEcho);
            string parkEcho = action == CampusWeekLifeAction.Dinner && day <= 2 && !state.HasStoryFlag(ParkDinnerEcho)
                ? ParkDinnerConversation(state, day) : null;
            string sketchEcho = action == CampusWeekLifeAction.Dinner && !hasEcho && parkEcho == null
                && state.HasStoryFlag(CampusWeekIdentity.SchoolStart) && !state.HasStoryFlag(SketchDinnerEcho)
                && state.HasStoryFlag(SketchDay + day) ? SketchDinnerConversation(state, day) : null;
            bool fridayRest = action == CampusWeekLifeAction.Rest && day == 5;
            string quickReceipt = !state.HasStoryFlag(CampusWeekIdentity.SchoolStart) ? null
                : action == CampusWeekLifeAction.Walk ? WalkDay + day
                : action == CampusWeekLifeAction.Dinner ? DinnerDay + day : null;
            if (!CampusWeekV2.TryActivity(state, day, period, quickReceipt, s =>
            {
                Apply(s, action);
                if (hasEcho) s.SetStoryFlag(DinnerEcho);
                if (parkEcho != null) s.SetStoryFlag(ParkDinnerEcho);
                if (sketchEcho != null) s.SetStoryFlag(SketchDinnerEcho);
                if (fridayRest) s.SetStoryFlag(FridayRest);
            }, out result)) return false;
            conversation = hasEcho ? DinnerConversation(state) : parkEcho ?? sketchEcho;

            switch (action)
            {
                case CampusWeekLifeAction.Walk: label = "在池边走了一圈"; break;
                case CampusWeekLifeAction.Jog: label = energy < 25 ? "有些累，还是慢跑了一圈" : "绕着池边慢跑了一圈"; break;
                case CampusWeekLifeAction.Dinner: label = "和妈妈聊了今天的事"; break;
                default: label = fridayRest ? (CampusEncounterRoute.Showcased(state)?"展示后，在床边歇了一会儿":"考完试，在床边歇了一会儿") : "今天早点休息"; break;
            }
            result = label + "。精力 " + Signed(p.energy - energy) + "，压力 " + Signed(p.pressure - pressure);
            if (action == CampusWeekLifeAction.Jog) result += "，体育 " + Signed(p.sports - sports);
            if (quickReceipt != null) result += period == TimePeriod.Evening ? "。今晚还能安排别的事。" : "。放学时间还在。";
            return true;
        }

        internal static bool Available(int day, TimePeriod period, CampusWeekLifeAction action)
        {
            if (day < 1 || day > 5) return false;
            switch (action)
            {
                case CampusWeekLifeAction.Walk:
                case CampusWeekLifeAction.Jog:
                    return period == TimePeriod.Afternoon;
                case CampusWeekLifeAction.Dinner:
                    return day < 5 && period == TimePeriod.Evening;
                case CampusWeekLifeAction.Rest:
                    return day == 5 ? period == TimePeriod.Afternoon : period == TimePeriod.Evening;
                default: return false;
            }
        }

        private static string DinnerConversation(GameSessionState s)
        {
            string reply = s.HasStoryFlag(CampusWeekIdentity.AskedMother) ? "这次你先说你要问什么。"
                : s.HasStoryFlag(CampusWeekIdentity.TriedAlone) ? "你已经把两排分好了，接着说。"
                : "你说完，我再听听哪儿不一样。";
            return "你把筷子排成六根和四根。妈妈放下碗：「" + reply + "」\n你指着没配上的两根：「问多几根，只数这两根。」";
        }

        private static string SketchDinnerConversation(GameSessionState s, int day)
        {
            string prefix = SketchDay + day + "_";
            string source = s.storyFlags.Find(f => f != null && f.StartsWith(prefix, StringComparison.Ordinal));
            string place = source == null ? null : SketchSubject(source.Substring(prefix.Length));
            if (place == null) return null;
            return "你把今天画的" + place + "推给妈妈看。\n妈妈把汤碗挪远了一点：「先放我这边，别溅上油了。」";
        }

        private static string ParkDinnerConversation(GameSessionState s, int day)
        {
            if (s.HasStoryFlag(JogDay + day))
                return "你扒了两口饭，才说：「在池边跑到最后几步，我差点想停下来。」\n妈妈问：「后来呢？」\n「我把步子放慢了。」";
            if (s.HasStoryFlag(WalkDay + day))
                return "妈妈问你怎么绕了远路。你说：「沿池边慢慢走了一圈。在学校总怕挡着别人，那儿不用让来让去。」\n妈妈把碗推近了些：「那就慢慢吃。」";
            return null;
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        private static void Apply(GameSessionState state, CampusWeekLifeAction action)
        {
            var p = state.playerState;
            switch (action)
            {
                case CampusWeekLifeAction.Walk:
                    p.energy += 4;
                    p.pressure -= 6;
                    state.SetStoryFlag("campus_week_v2_walked");
                    state.SetStoryFlag(WalkDay + CampusWeekV2.Day(state));
                    break;
                case CampusWeekLifeAction.Jog:
                    var runs = state.storyFlags.Count(f => f != null && f.StartsWith(JogDay, StringComparison.Ordinal));
                    bool tired = p.energy < 25;
                    p.energy -= 10;
                    p.pressure += tired ? 0 : -3;
                    p.sports += tired || runs >= 2 ? 1 : 2;
                    state.SetStoryFlag(JogDay + CampusWeekV2.Day(state));
                    break;
                case CampusWeekLifeAction.Dinner:
                    p.pressure -= 4;
                    state.npcRelationships.Add("npc_mother", 1);
                    state.SetStoryFlag(FamilyDinner);
                    break;
                case CampusWeekLifeAction.Rest:
                    p.energy += 18;
                    p.pressure -= 6;
                    state.SetStoryFlag("campus_week_v2_rested_early");
                    break;
            }
            p.ClampAll();
        }
    }
}
