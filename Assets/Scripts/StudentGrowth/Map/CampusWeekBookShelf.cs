using System;
using System.Linq;
using UnityEngine;

namespace StudentGrowth
{
    // Owned by this playthrough, not by a borrowed card instance or a six-slot loadout.
    public static class CampusWeekMethods
    {
        public const string PilotFact = "campus_encounter_pilot_v1";
        public const string CompareId = "campus_compare";
        public const string CompareFact = "campus_week_method_compare";

        public static bool KnowsCompare(GameSessionState s) => CampusWeekV2.IsActive(s)
            && s.HasStoryFlag(CampusWeekV2.Prologue) && s.HasStoryFlag(CompareFact)
            && s.HasStoryFlag(CampusWeekBookShelf.Paired) && !s.HasStoryFlag(CampusWeekBookShelf.Explained);
    }

    // An optional school discovery, not a new required stop or a permanent change to a card asset.
    public static class CampusWeekBookShelf
    {
        public const string PointId = "campus_week_school_book_shelf";
        public const string Paired = "campus_week_v2_shelf_paired";
        public const string Explained = "campus_week_v2_shelf_explained";
        public enum Method { PairSpines, WriteLabel }
        public static bool Finished(GameSessionState s) => s != null && (s.HasStoryFlag(Paired) || s.HasStoryFlag(Explained));
        public static bool Available(GameSessionState s) => CampusWeekV2.IsFreeBlock(s)
            && CampusWeekV2.Day(s) <= 2 && CampusWeekV2.Moment(s) == TimePeriod.Afternoon
            && !Finished(s) && !s.BattleFlow.BlocksSave;

        public static string MethodNote(GameSessionState s)
        {
            if (s == null) return "";
            if (CampusWeekMethods.KnowsCompare(s)) return "17 号下册，71 号上册。两本都回到了自己的封套里。";
            if (s.HasStoryFlag(Paired)) return "你按书脊配好两册。这回，封套和书脊上都是「下」。";
            if (s.HasStoryFlag(Explained)) return "你在册签上留下说明：「先看书脊，再看封套。」";
            return "";
        }

        // A draft lives on the table, never in storyFlags. Both physical books have to
        // move; placing one never solves the other. Only a sealed draft can be committed.
        public sealed class Pairing
        {
            readonly GameSessionState owner;
            readonly int day;
            public const int Lower = 17, Upper = 71;
            public int Top { get; private set; }
            public int Bottom { get; private set; }
            bool sealedForFiling, closed;

            internal Pairing(GameSessionState s) { owner = s; day = CampusWeekV2.Day(s); }
            public bool Full => Top != 0 && Bottom != 0;
            public int At(bool top) => top ? Top : Bottom;

            public bool Place(int book, bool top)
            {
                if (closed || sealedForFiling || (book != Lower && book != Upper)) return false;
                if (Top == book) Top = 0;
                if (Bottom == book) Bottom = 0;
                if (top) Top = book; else Bottom = book;
                return true;
            }

            public void Cancel() { closed = true; }
            public bool Seal(out string hint)
            {
                hint = "先把两本都放进封套。";
                if (closed || sealedForFiling || !Full) return false;
                if (Top != Upper || Bottom != Lower)
                {
                    hint = $"上册登记 {Upper} 号，装进来的却是 {Top} 号。点书脊，换个套试试。";
                    return false;
                }
                sealedForFiling = true;
                hint = "";
                return true;
            }

            public bool Submit(GameSessionState s, bool leaveAppointment, out string reply)
            {
                if (closed || !sealedForFiling || !ReferenceEquals(owner, s))
                { reply = "书还没核对好。"; return false; }
                closed = true;
                return File(s, day, Method.PairSpines, true, out reply, leaveAppointment, true);
            }
        }

        public static Pairing BeginPairing(GameSessionState s) => Available(s) ? new Pairing(s) : null;

        // Historical and automatic resolutions may still place the books and affect the
        // Wednesday loan. A correct boolean is not evidence of practising the method.
        public static bool TryFile(GameSessionState s, int day, Method method, bool correct, out string reply, bool leaveAppointment = false)
            => File(s, day, method, correct, out reply, leaveAppointment, false);

        static bool File(GameSessionState s, int day, Method method, bool correct, out string reply,
            bool leaveAppointment, bool compared)
        {
            if (!Available(s) || CampusWeekV2.Day(s) != day || !Enum.IsDefined(typeof(Method), method))
            { reply = "这个放学时段不能再整理书架。"; return false; }
            if (!correct)
            {
                reply = method == Method.PairSpines
                    ? "抽出书时，硬纸套留在架子上了。能跟书一起走的标记在哪里？"
                    : "硬纸套一抽就能交换。下个班拿到这本书，单看套子还是会放错。";
                return false;
            }
            // Recheck at commit time: opening a page or trying a wrong answer is never consent to miss a date.
            if (CampusWeekSocial.DueNow(s) != leaveAppointment)
            { reply = "约定有变化，先看看阿禾还在不在等你。"; return false; }
            bool ok = CampusWeekV2.TryUseBlock(s, day, TimePeriod.Afternoon, st =>
            {
                st.SetStoryFlag(method == Method.PairSpines ? Paired : Explained);
                if (compared) st.SetStoryFlag(CampusWeekMethods.CompareFact);
                else st.ClearStoryFlag(CampusWeekMethods.CompareFact); // Never complete a partial legacy flag by accident.
            }, out reply);
            if (ok) reply = compared && s.HasStoryFlag(CampusWeekMethods.PilotFact)
                ? "两只封套都扣上了。差点看错，原来一个是 17，一个是 71。\n学会了《对照》：把两条相似的记录放在一起，找出不一样的地方。\n这次放学用完了。"
                : MethodNote(s) + "\n这次放学留给了书架。";
            return ok;
        }

        // Called for a detached card and detached effect records created by CampusWeekPractice, never the owned card.
        public static bool ApplyToPracticeCopy(GameSessionState s, CardData copy)
        {
            if (copy == null || copy.hideFlags != HideFlags.HideAndDontSave || !CampusWeekPractice.Available(s)) return false;
            if (s.HasStoryFlag(Paired) && copy.cardId == CampusWeekDeck.IdPrefix + "wrong_book")
            {
                copy.effects.Add(new CardEffectData { effectType = CardEffectType.DrawCards, value = 1 });
                return true;
            }
            if (s.HasStoryFlag(Explained) && copy.cardId == CampusWeekDeck.IdPrefix + "read_question")
            {
                var progress = copy.effects.FirstOrDefault(x => x.effectType == CardEffectType.AddChallengeProgress);
                if (progress == null) return false;
                progress.value += 2;
                return true;
            }
            return false;
        }

        public static void Install(GameSessionState s, GameObject map)
        {
            if (!CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekV2.Prologue)
                || map == null || map.scene.name != "SchoolMapScene") return;
            var shelf = GameObject.Find("OpenShelf");
            if (shelf != null && shelf.scene == map.scene && shelf.GetComponentInChildren<SpriteRenderer>() != null
                && shelf.GetComponent<MapInteractionTarget>() == null)
            {
                var point = shelf.AddComponent<MapInteractionPoint>();
                point.locationId = "location_school"; point.actionId = PointId; point.requiresUnlockedLocation = false;
                point.displayName = "教室书架";
                var target = shelf.AddComponent<MapInteractionTarget>();
                target.interactionPoint = point; target.interactionId = PointId;
                target.consumeTimeOnInteraction = false; target.unlimitedUses = true;
                target.interactionRange = 2.15f; target.priority = 1; target.requireFacing = false;
            }
            CampusWeekMapProps.InstallSchool(map, s);
        }
    }
}
