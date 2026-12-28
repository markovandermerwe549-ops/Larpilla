using System;
using System.Collections.Generic;
using System.Text;

namespace Larpilla.Moderation
{
    public enum NameProblem : byte { None, Empty, TooLong, BadCharacters, NotAllowed, Reserved }

    /// <summary>
    /// Decides whether a display name is acceptable. The word list is hashed, so neither the source nor the build
    /// contains slurs. The host runs the same check, because a client's word is never enough.
    /// </summary>
    public sealed class NameFilter
    {
        public const int MaxLength = 12;
        const string LeetFrom = "01345789$@!|+", LeetTo = "OIEASTBGSAIIT";
        // Everyday words that happen to contain a listed one.
        static readonly string[] Innocent = { "SCUNTHORPE", "COCKTAIL", "PEACOCK", "HANCOCK", "SHITAKE", "SHIITAKE", "MISHIT", "THERAPIST", "GRAPE", "DRAPE", "SCRAPE", "RAPID", "RAPTOR", "TITAN", "TITLE", "ANALYST", "CANAL", "CUMIN", "DOCUMENT", "CUCUMBER", "ACCUMULATE", "PASSION", "COMPASS", "ASSASSIN", "CLASSIC", "BASSIST", "SPICE", "SPICY", "RACCOON", "TYCOON", "COCOON", "KNIGGET", "SNIGGER", "DICKENS", "DICKSON", "HITCHCOCK", "PIP", "PIPPA", "MAMA", "BITE", "CONS", "COCKPIT", "WRAPPING", "TRAPPING", "PRIMING", "SPECIALIS", "ENDORSEMENT", "ENTIT", "QUANTIT", "CONSTITUT" };

        readonly HashSet<ulong> whole = new HashSet<ulong>(), embedded = new HashSet<ulong>();

        public NameFilter(byte[] list)
        {
            int at = 0;
            foreach (var set in new[] { whole, embedded })
            {
                if (list == null || at + 4 > list.Length) return; // no list: only the character rules apply
                int n = BitConverter.ToInt32(list, at); at += 4;
                for (int i = 0; i < n; i++, at += 8) set.Add(BitConverter.ToUInt64(list, at));
            }
        }

        /// <summary>Uppercases, drops anything a terminal key cannot type and trims to length.</summary>
        public static string Clean(string raw)
        {
            var b = new StringBuilder(MaxLength);
            foreach (char c in (raw ?? "").ToUpperInvariant())
            {
                if (b.Length == MaxLength) break;
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || ((c == '_' || c == '-' || c == '.') && b.Length > 0)) b.Append(c);
            }
            return b.ToString().TrimEnd('_', '-', '.');
        }

        /// <summary>The owner's name, and anything that could be taken for it. Only the owner may have it.</summary>
        const string Owner = "POPVR";
        static bool LooksLikeTheOwner(string name) { string a = Letters(name), b = Letters(Owner); return a.Contains(b) || a.Replace('U', 'V').Replace("VV", "V").Contains(b); }

        static bool Harmless(string word) => Array.IndexOf(Innocent, word) >= 0;

        public NameProblem Check(string name, bool owner = true)
        {
            if (!owner && !string.IsNullOrEmpty(name) && LooksLikeTheOwner(name)) return NameProblem.Reserved;
            if (string.IsNullOrWhiteSpace(name)) return NameProblem.Empty;
            if (name.Length > MaxLength) return NameProblem.TooLong;
            foreach (char c in name) if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) return NameProblem.BadCharacters;

            foreach (string token in name.Split('_', '-', '.')) if (!Harmless(token) && Listed(Letters(token), whole)) return NameProblem.NotAllowed;
            string all = Letters(name);
            if (!Harmless(name) && Listed(all, whole)) return NameProblem.NotAllowed;
            foreach (string ok in Innocent) all = all.Replace(ok, " ");
            string tight = Collapse(all);
            for (int from = 0; from < tight.Length; from++)
            {
                ulong h = Offset;
                for (int to = from; to < tight.Length && tight[to] != ' '; to++)
                {
                    h = (h ^ tight[to]) * Prime;
                    if (to - from >= 2 && embedded.Contains(h)) return NameProblem.NotAllowed;
                }
            }
            return NameProblem.None;
        }

        public static string Explain(NameProblem p) => p switch
        {
            NameProblem.Reserved => "THAT NAME BELONGS TO THE OWNER",
            NameProblem.Empty => "TYPE A NAME FIRST",
            NameProblem.TooLong => "KEEP IT TO 12 LETTERS",
            NameProblem.BadCharacters => "LETTERS AND NUMBERS ONLY",
            NameProblem.NotAllowed => "THAT NAME IS NOT ALLOWED",
            _ => ""
        };

        const ulong Offset = 0xcbf29ce484222325, Prime = 0x100000001b3;
        static bool Listed(string s, HashSet<ulong> set)
        {
            if (s.Length < 3) return false;
            ulong h = Offset;
            foreach (char c in s) h = (h ^ c) * Prime;
            return set.Contains(h);
        }

        static string Letters(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char raw in s) { int i = LeetFrom.IndexOf(raw); char c = i >= 0 ? LeetTo[i] : raw; if (c >= 'A' && c <= 'Z') b.Append(c); }
            return b.ToString();
        }

        static string Collapse(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char c in s) if (b.Length == 0 || b[b.Length - 1] != c || c == ' ') b.Append(c);
            return b.ToString();
        }
    }
}
