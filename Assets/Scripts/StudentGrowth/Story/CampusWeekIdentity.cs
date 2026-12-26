using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace StudentGrowth
{
    public static class CampusWeekIdentity
    {
        public const string ActiveFlag = "campus_week_v2";
        public const string AskedMother = "campus_week_v2_child_ask";
        public const string TriedAlone = "campus_week_v2_child_try";
        public const string SchoolStart = "campus_week_v2_school_arrival";
        public const string PrologueComplete = "campus_week_v2_prologue_complete";
        private const string NamePrefix = "campus_week_v2_name:";
        public static string SaveDirectory(string legacyRoot) => Path.Combine(legacyRoot, "CampusWeekV2");

        public static bool TryName(string input, out string name)
        {
            name = null;
            if (string.IsNullOrEmpty(input) || input.Length > 128) return false;
            foreach (char c in input)
                if (char.IsControl(c) || c == '<' || c == '>' || c == '\u2028' || c == '\u2029') return false;
            string candidate;
            try { candidate = input.Trim().Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return false; }
            var indices = StringInfo.ParseCombiningCharacters(candidate);
            if (indices.Length < 1 || indices.Length > 12) return false;
            for (int i=0; i<candidate.Length; i += char.IsSurrogatePair(candidate,i) ? 2 : 1)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(candidate,i);
                if (category == UnicodeCategory.Format || category == UnicodeCategory.OtherNotAssigned ||
                    category == UnicodeCategory.Surrogate || category == UnicodeCategory.PrivateUse) return false;
            }
            foreach (int start in indices)
            {
                var c = CharUnicodeInfo.GetUnicodeCategory(candidate, start);
                if(c == UnicodeCategory.NonSpacingMark || c == UnicodeCategory.EnclosingMark ||
                    c == UnicodeCategory.SpacingCombiningMark) return false;
            }
            name = candidate;
            return true;
        }

        // Both named story routes share the protected archive, not the gameplay policy.
        internal static bool UsesNamedArchive(List<string> flags) =>
            flags != null && (flags.Contains(ActiveFlag) || flags.Contains(SummerHomeOpening.Version));
        internal static void StoreName(GameSessionState state, string validatedName) =>
            state.SetStoryFlag(NamePrefix + validatedName);

        // Flag payload survives the existing snapshot, battle rollback and save codec together.
        public static string NameOf(GameSessionState s) => SavedName(s?.storyFlags) ?? "小满";
        internal static string SavedName(List<string> flags)
        {
            if (!UsesNamedArchive(flags)) return null;
            foreach(var f in flags)
                if(f!=null && f.StartsWith(NamePrefix,StringComparison.Ordinal) && TryName(f.Substring(NamePrefix.Length),out var valid)) return valid;
            return null;
        }

        public static bool Initialize(GameSessionState s,string input)
        {
            if (s == null || s.HasStoryFlag(ActiveFlag) || !TryName(input,out var name)) return false;
            s.SetStoryFlag(ActiveFlag); s.SetStoryFlag(PrimarySameNumbers.Version); s.ClearStoryFlag(PrimarySameNumbers.DemoPacing);
            StoreName(s, name);
            var p=s.playerState;
            p.money=20; p.maxEnergy=100; p.energy=65; p.pressure=20; p.confidence=40; p.ClampAll();
            CampusWeekDeck.InitializeChildhood(s);
            return true;
        }
        // Only the named new-game route uses this. The old household choices remain genuine
        // facts on prior saves. Neither the starting cards nor a skipped film invent a choice.
        internal static bool BeginAtSchool(GameSessionState s, string name)
        {
            if (GameBootstrapper.RestoringSession != null || !Initialize(s, name)) return false;
            CampusWeekDeck.LearnBlocks(s);
            CampusWeekDeck.LearnBreathing(s);
            s.SetStoryFlag(SchoolStart);
            s.SetStoryFlag(PrologueComplete);
            return true;
        }

        public static bool IsChild(GameSessionState s) => s!=null && s.HasStoryFlag(ActiveFlag) && !s.HasStoryFlag(PrologueComplete);
        public static bool BlocksDone(GameSessionState s) => s!=null && (s.HasStoryFlag(AskedMother) || s.HasStoryFlag(TriedAlone));
        public static bool ChooseBlocks(GameSessionState s,bool ask)
        {
            if(!IsChild(s) || BlocksDone(s)) return false;
            s.SetStoryFlag(ask ? AskedMother : TriedAlone);
            CampusWeekDeck.LearnBlocks(s);
            return true;
        }
        public static bool PackBag(GameSessionState s)
        {
            if(!IsChild(s) || !BlocksDone(s)) return false;
            CampusWeekDeck.LearnBreathing(s);
            // Monday's four lesson cards are awarded at the compulsory lesson, not in bed.
            s.SetStoryFlag(PrologueComplete);
            return true;
        }
    }
}
