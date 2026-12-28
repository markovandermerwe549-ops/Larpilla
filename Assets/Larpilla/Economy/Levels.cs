using System;

namespace Larpilla.Economy
{
    /// <summary>Five hundred levels. The first ten take half an hour, the last hundred a very long time.</summary>
    public static class Levels
    {
        public const int Most = 500;
        /// <summary>Experience needed to get from this level to the next.</summary>
        public static int Need(int level) => 60 + 22 * level;
        /// <summary>Experience a player has in total when reaching this level.</summary>
        public static long At(int level) { long n = Math.Max(0, Math.Min(level, Most) - 1); return 60 * n + 11 * n * (n + 1); }
        public static int Of(long xp) { int lo = 1, hi = Most; while (lo < hi) { int mid = (lo + hi + 1) / 2; if (At(mid) <= xp) lo = mid; else hi = mid - 1; } return lo; }
        /// <summary>How far into the current level, 0..1.</summary>
        public static float Part(long xp) { int l = Of(xp); return l >= Most ? 1f : (xp - At(l)) / (float)Need(l); }
        public static int Reward(int level) => 20 + 4 * level + (level % 10 == 0 ? 100 + level * 5 : 0);

        static readonly (int level, string title)[] Titles = { (1, "NEW APE"), (5, "WET PAWS"), (10, "LINE TANGLER"), (15, "POND PADDLER"), (20, "DOCK SITTER"), (30, "REEL DEAL"), (40, "LAKE LOCAL"), (50, "BIG SPLASH"), (65, "TREE CAPTAIN"), (80, "MOON FISHER"), (100, "HUNDRED CLUB"), (130, "STORM CHASER"), (160, "DEEP THINKER"), (200, "SILVERBACK"), (250, "GOLDBACK"), (300, "KRAKEN KEEPER"), (350, "LIVING LEGEND"), (400, "MYTH"), (450, "RUMOUR"), (500, "THE ONE APE") };
        public static string Title(int level) { string t = Titles[0].title; foreach (var x in Titles) if (level >= x.level) t = x.title; return t; }
        /// <summary>The title that starts exactly here, or null.</summary>
        public static string NewTitle(int level) { foreach (var x in Titles) if (x.level == level) return x.title; return null; }
    }

    /// <summary>Everything the game counts about a player. Saved by position: add at the end, never reorder.</summary>
    public enum Stat : byte
    {
        FishCaught, Common, Uncommon, Rare, Epic, Legendary, Mythical, Secret, Junk, FromShore, FromDeep, FromRiver, FromCave, FromIce, FromCove, FromSea, FromMoonPool,
        SpeciesFound, Casts, HeaviestGrams, KilosCaught, AtNight, InRain, Released, FishSold, BuxEarned, BuxSpent, LinesSnapped, CleanCatches,
        GridDowns, GridWins, GridGames, CardboardHit, Secrets, MinutesPlayed, Coins, CosmeticsOwned, GearOwned, QuestsDone, Photos, MetresTravelled, ZipLines, HighFives,
        Bells, BellsKnown, Runs, RunRecords, Medals, GoldMedals,
        Games, Baskets, Bonked, ArmBells, ToysWon, ToyKinds, Shrimps, BricksBroken, PerfectNotes, ArcadeRecords, ArcadeGreats, NotesPlayed,
        PetsStroked, PetsFed, PetsOwned, PetFriends, PetTricks, Count
    }
}
