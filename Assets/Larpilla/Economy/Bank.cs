using System;
using System.Collections.Generic;

namespace Larpilla.Economy
{
    /// <summary>Why LarpBux moved. Saved in the ledger, so never renumber.</summary>
    public enum Why : byte { Gift, Sale, Catch, Game, Quest, Achievement, Level, Secret, Coin, Shop, Refund, Owner }

    [Serializable] public struct Entry { public long at; public int amount; public byte why; public string what; }

    /// <summary>
    /// Every LarpBuck that came or went, in order. The balance is never stored, only added up, so there is no number that
    /// could be out of step with its history. Old lines are folded into <see cref="start"/>.
    /// </summary>
    [Serializable]
    public sealed class Ledger
    {
        public long start;
        public List<Entry> entries = new List<Entry>();
        /// <summary>Names of things that are paid once and never again. The newest are at the end.</summary>
        public List<string> paid = new List<string>();
        public long Balance { get { long b = start; for (int i = 0; i < entries.Count; i++) b += entries[i].amount; return b; } }
    }

    public enum Bought : byte { Done, TooExpensive, NotForSale, Already }

    /// <summary>
    /// The only door to the money. It pays each named reason once, keeps repeated rewards within an hourly allowance, never
    /// lets a balance fall below zero, and writes down everything it does.
    /// </summary>
    public sealed class Bank
    {
        public const int MaxAtOnce = 250000, KeptLines = 160, KeptNames = 6000; public const long MaxBalance = 99999999;
        readonly Ledger book; readonly HashSet<string> paid; readonly Func<long> now;
        public event Action<int, Why, string> Moved;

        public Bank(Ledger book, Func<long> unixNow) { this.book = book; now = unixNow; book.entries ??= new List<Entry>(); book.paid ??= new List<string>(); paid = new HashSet<string>(book.paid); }
        public long Balance => book.Balance;
        public IReadOnlyList<Entry> History => book.entries;
        public bool WasPaid(string key) => paid.Contains(key);

        /// <summary>Most a player can be given in an hour for things that can be done over and over. Zero means no limit: those are limited by their names.</summary>
        public static int HourlyAllowance(Why why) => why switch { Why.Game => 900, Why.Coin => 600, Why.Catch => 4000, Why.Gift => 500, _ => 0 };

        /// <summary>Pays in. Returns what was really paid: zero if this key was paid before or the hour's allowance is used up.</summary>
        public int Pay(int amount, Why why, string what, string key = null)
        {
            if (amount <= 0 || amount > MaxAtOnce || (key != null && paid.Contains(key))) return 0;
            int most = HourlyAllowance(why); if (most > 0) { long since = now() - 3600; int had = 0; foreach (var e in book.entries) if (e.why == (byte)why && e.at > since && e.amount > 0) had += e.amount; amount = Math.Min(amount, most - had); if (amount <= 0) return 0; }
            amount = (int)Math.Min(amount, MaxBalance - Balance); if (amount <= 0) return 0;
            if (key != null) Once(key); Write(amount, why, what); return amount;
        }

        /// <summary>Remembers a name. False if it was known already.</summary>
        public bool Once(string key)
        {
            if (!paid.Add(key)) return false; book.paid.Add(key); if (book.paid.Count <= KeptNames) return true;
            int n = KeptNames / 10; var kept = new List<string>(); int gone = 0; foreach (string k in book.paid) if (gone < n && (k.StartsWith("catch:") || k.StartsWith("sold:"))) { paid.Remove(k); gone++; } else kept.Add(k); // fish may be forgotten after a few thousand more, one-time rewards never
            book.paid = kept; return true;
        }

        /// <summary>Takes a price out, or nothing at all.</summary>
        public Bought Take(int price, string what)
        {
            if (price < 0 || price > MaxAtOnce) return Bought.NotForSale; if (price > Balance) return Bought.TooExpensive;
            if (price > 0) Write(-price, Why.Shop, what); return Bought.Done;
        }

        void Write(int amount, Why why, string what)
        {
            book.entries.Add(new Entry { at = now(), amount = amount, why = (byte)why, what = what ?? "" });
            while (book.entries.Count > KeptLines) { book.start += book.entries[0].amount; book.entries.RemoveAt(0); }
            Moved?.Invoke(amount, why, what);
        }
    }
}
