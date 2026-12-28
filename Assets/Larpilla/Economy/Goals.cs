using System;
using System.Collections.Generic;

namespace Larpilla.Economy
{
    /// <summary>Something to aim for. Reached when a counter gets to a number, or for the last kind, when one particular fish has been found.</summary>
    public sealed class Achievement
    {
        /// <summary>Saved. Never reuse.</summary>
        public int Id; public string Name, Text; public Stat Stat; public long Goal; public int Bux, Xp; /// <summary>Species id for collector goals, otherwise 0.</summary>
        public int Fish;
    }

    public static class Achievements
    {
        static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
        static readonly long[] Usual = { 1, 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000 }, Few = { 1, 3, 5, 10, 20, 35, 50, 75, 100, 150 }, Money = { 100, 500, 1000, 5000, 10000, 25000, 50000, 100000, 250000, 500000, 1000000 };
        static List<Achievement> all; static readonly Dictionary<int, Achievement> byId = new Dictionary<int, Achievement>();

        /// <summary>The whole list. Collector goals are added once the fish book has been read.</summary>
        public static IReadOnlyList<Achievement> All { get { if (all == null) Build(null); return all; } }
        public static Achievement Find(int id) { _ = All; return byId.TryGetValue(id, out var a) ? a : null; }

        public static void Build(IEnumerable<(int id, string name, int rarity)> fish)
        {
            all = new List<Achievement>(); byId.Clear();
            void Line(int family, string name, string text, Stat stat, long[] goals, int bux, float grow = 1.75f, float unit = 1f)
            {
                double b = bux; for (int i = 0; i < goals.Length && i < Roman.Length; i++) { Add(new Achievement { Id = family * 100 + i, Name = name + " " + Roman[i], Text = (goals[i] == 1 ? text.Replace("# TIMES", "ONCE").Replace("# PIECES", "ONE PIECE").Replace("# GAMES", "A GAME").Replace("# APES", "AN APE").Replace("# SECRETS", "A SECRET").Replace("# QUESTS", "A QUEST").Replace("# PHOTOS", "A PHOTO").Replace("# CARDBOARD APES", "A CARDBOARD APE").Replace("# ZIP LINES", "A ZIP LINE").Replace("# COINS", "A COIN").Replace("# BELLS", "A BELL").Replace("# TIMED RUNS", "A TIMED RUN").Replace("# MEDALS", "A MEDAL").Replace("# GOLD MEDALS", "A GOLD MEDAL").Replace("# ", "ONE ") : text).Replace("#", (goals[i] / unit).ToString(goals[i] % (long)unit == 0 ? "#,0" : "0.#", System.Globalization.CultureInfo.InvariantCulture)), Stat = stat, Goal = goals[i], Bux = Round(b), Xp = Round(b * 1.2) }); b *= grow; }
            }
            void Add(Achievement a) { all.Add(a); byId.Add(a.Id, a); }
            Line(1, "ANGLER", "CATCH # FISH", Stat.FishCaught, Usual, 20); Line(2, "NOTHING SPECIAL", "CATCH # COMMON FISH", Stat.Common, Usual, 15); Line(3, "GOOD EYE", "CATCH # UNCOMMON FISH", Stat.Uncommon, Usual, 20); Line(4, "RARE TASTE", "CATCH # RARE FISH", Stat.Rare, new long[] { 1, 5, 10, 25, 50, 100, 250, 500, 1000 }, 40); Line(5, "EPIC EVENING", "CATCH # EPIC FISH", Stat.Epic, new long[] { 1, 3, 5, 10, 25, 50, 100, 250 }, 100);
            Line(6, "LEGEND HUNTER", "CATCH # LEGENDARY FISH", Stat.Legendary, new long[] { 1, 2, 3, 5, 10, 25, 50 }, 300, 1.6f); Line(7, "MYTH BUSTER", "CATCH # MYTHICAL FISH", Stat.Mythical, new long[] { 1, 2, 3, 5, 10, 20 }, 600, 1.6f); Line(8, "TELL NOBODY", "CATCH # SECRET FISH", Stat.Secret, new long[] { 1, 2, 3, 5, 10 }, 1000, 1.6f); Line(9, "LAKE CLEANER", "PULL # PIECES OF JUNK OUT OF THE WATER", Stat.Junk, new long[] { 1, 5, 10, 25, 50, 100, 250 }, 25);
            Line(10, "SHORE THING", "CATCH # FISH FROM THE SHORE", Stat.FromShore, Usual, 15); Line(11, "OUT OF YOUR DEPTH", "CATCH # FISH FROM DEEP WATER", Stat.FromDeep, Usual, 18); Line(12, "GO WITH THE FLOW", "CATCH # FISH IN THE RIVER", Stat.FromRiver, Usual, 18); Line(13, "CAVE APE", "CATCH # FISH IN THE CRYSTAL CAVE", Stat.FromCave, Usual, 22); Line(14, "COLD HANDS", "CATCH # FISH THROUGH THE ICE", Stat.FromIce, Usual, 22); Line(15, "SALTY", "CATCH # FISH IN THE COVE", Stat.FromCove, Usual, 18); Line(16, "OPEN SEA", "CATCH # FISH FROM THE OPEN SEA", Stat.FromSea, Usual, 25); Line(17, "MOONLIGHTING", "CATCH # FISH IN THE MOON POOL", Stat.FromMoonPool, new long[] { 1, 5, 10, 25, 50, 100, 250 }, 60);
            Line(18, "BOOKWORM", "FIND # DIFFERENT SPECIES", Stat.SpeciesFound, new long[] { 5, 10, 20, 30, 40, 50, 60, 75, 90, 105, 115, 123 }, 60, 1.5f); Line(19, "HIGH HOPES", "CAST YOUR LINE # TIMES", Stat.Casts, Usual, 10); Line(20, "BIG ONE", "CATCH A FISH OF # KILOS", Stat.HeaviestGrams, new long[] { 1000, 5000, 10000, 25000, 50000, 100000, 250000, 500000, 1000000 }, 40, 1.8f, 1000f); Line(21, "HEAVY LIFTING", "CATCH # KILOS OF FISH ALTOGETHER", Stat.KilosCaught, new long[] { 10, 50, 100, 500, 1000, 2500, 5000, 10000, 25000, 50000 }, 25);
            Line(22, "NIGHT SHIFT", "CATCH # FISH AT NIGHT", Stat.AtNight, Usual, 18); Line(23, "SINGING IN THE RAIN", "CATCH # FISH IN THE RAIN", Stat.InRain, Usual, 18); Line(24, "SEE YOU LATER", "LET # FISH GO", Stat.Released, Usual, 15); Line(25, "FISHMONGER", "SELL # FISH", Stat.FishSold, Usual, 15); Line(26, "PAYDAY", "EARN # LARPBUX", Stat.BuxEarned, Money, 20, 1.7f); Line(27, "GOOD CUSTOMER", "SPEND # LARPBUX", Stat.BuxSpent, Money, 20, 1.7f); Line(28, "IT WAS THIS BIG", "SNAP YOUR LINE # TIMES", Stat.LinesSnapped, new long[] { 1, 5, 10, 25, 50, 100 }, 15); Line(29, "SMOOTH", "LAND # FISH WITHOUT EVER STRAINING THE LINE", Stat.CleanCatches, Usual, 20);
            Line(30, "GRID RUNNER", "PLAY # GAMES IN THE GRID", Stat.GridGames, Usual, 20); Line(31, "GOOD AIM", "KNOCK # APES OUT IN THE GRID", Stat.GridDowns, Usual, 20); Line(32, "CHAMPION", "WIN # GAMES IN THE GRID", Stat.GridWins, new long[] { 1, 3, 5, 10, 25, 50, 100, 250, 500 }, 60); Line(33, "PAPER TROUBLE", "HIT # CARDBOARD APES", Stat.CardboardHit, Usual, 10); Line(34, "CURIOUS", "FIND # SECRETS", Stat.Secrets, new long[] { 1, 2, 3, 4, 5, 6, 8, 10 }, 100, 1.4f); Line(35, "REGULAR", "PLAY FOR # MINUTES", Stat.MinutesPlayed, new long[] { 10, 30, 60, 180, 300, 600, 1200, 3000, 6000, 12000 }, 25, 1.6f); Line(36, "SHINY", "PICK UP # COINS", Stat.Coins, Usual, 10);
            Line(37, "DRESS UP", "OWN # COSTUME PIECES", Stat.CosmeticsOwned, Few, 40, 1.5f); Line(38, "WELL EQUIPPED", "OWN # PIECES OF FISHING GEAR", Stat.GearOwned, new long[] { 2, 4, 6, 10, 15, 20, 25 }, 50, 1.6f); Line(39, "HELPFUL", "FINISH # QUESTS", Stat.QuestsDone, Usual, 30, 1.7f); Line(40, "SAY CHEESE", "TAKE # PHOTOS", Stat.Photos, new long[] { 1, 5, 10, 25, 50, 100, 250 }, 15); Line(41, "ON THE MOVE", "TRAVEL # KILOMETRES ON YOUR HANDS", Stat.MetresTravelled, new long[] { 1000, 5000, 10000, 25000, 50000, 100000, 250000, 500000, 1000000 }, 25, 1.7f, 1000f); Line(42, "ZOOM", "RIDE # ZIP LINES", Stat.ZipLines, new long[] { 1, 5, 10, 25, 50, 100, 250, 500 }, 15); Line(43, "UP TOP", "GIVE # HIGH FIVES", Stat.HighFives, Usual, 10);
            Line(44, "DING", "RING # BELLS IN THE TRAINING YARD", Stat.Bells, Usual, 10); Line(45, "SCHOOLED", "RING # DIFFERENT BELLS", Stat.BellsKnown, new long[] { 2, 4, 6, 8 }, 40); Line(46, "RUNNER", "FINISH # TIMED RUNS", Stat.Runs, Usual, 20); Line(47, "FASTER THAN YESTERDAY", "BEAT YOUR OWN BEST TIME # TIMES", Stat.RunRecords, new long[] { 1, 5, 10, 25, 50, 100 }, 30); Line(48, "SHINY NECK", "WIN # MEDALS", Stat.Medals, new long[] { 1, 3, 6, 9, 12 }, 60); Line(49, "GOLDEN HANDS", "WIN # GOLD MEDALS", Stat.GoldMedals, new long[] { 1, 2, 3, 4 }, 150);
            Line(50, "INSERT BANANA", "PLAY # GAMES IN THE ARCADE", Stat.Games, Usual, 12); Line(51, "NOTHING BUT NET", "MAKE # BASKETS", Stat.Baskets, Usual, 10); Line(52, "CRAB CAKES", "BONK # CRABS", Stat.Bonked, Usual, 8); Line(53, "STRONG ARMS", "RING THE BIG BELL # TIMES", Stat.ArmBells, new long[] { 1, 5, 10, 25, 50, 100, 250 }, 20); Line(54, "SOFT HANDS", "WIN # TOYS FROM THE CLAW", Stat.ToysWon, Usual, 15);
            Line(55, "TOY SHELF", "WIN # DIFFERENT TOYS", Stat.ToyKinds, new long[] { 1, 3, 6, 9, 12 }, 50); Line(56, "LONG EEL", "EAT # SHRIMPS", Stat.Shrimps, Usual, 10); Line(57, "DEMOLITION", "BREAK # BRICKS", Stat.BricksBroken, new long[] { 25, 100, 250, 500, 1000, 2500, 5000, 10000 }, 12); Line(58, "IN THE POCKET", "HIT # NOTES PERFECTLY", Stat.PerfectNotes, new long[] { 25, 100, 250, 500, 1000, 2500, 5000, 10000 }, 15);
            Line(59, "HIGH SCORE", "BEAT YOUR OWN SCORE # TIMES", Stat.ArcadeRecords, new long[] { 1, 5, 10, 25, 50, 100 }, 25); Line(60, "GREAT GAME", "PLAY # GREAT GAMES IN THE ARCADE", Stat.ArcadeGreats, new long[] { 1, 5, 10, 25, 50, 100, 250 }, 30); Line(61, "MUSICIAN", "PLAY # NOTES ON THE ROOF", Stat.NotesPlayed, new long[] { 50, 250, 1000, 2500, 5000, 10000, 25000 }, 12);
            Line(62, "GENTLE", "STROKE PETS # TIMES", Stat.PetsStroked, new long[] { 5, 25, 100, 250, 500, 1000, 2500 }, 10); Line(63, "WAITER", "FEED YOUR PETS # FISH", Stat.PetsFed, new long[] { 1, 5, 20, 50, 100, 250, 500 }, 15); Line(64, "FULL HOUSE", "HAVE # PETS", Stat.PetsOwned, new long[] { 2, 4, 6, 8, 10, 12, 14 }, 60); Line(66, "SHOWTIME", "ASK FOR # TRICKS", Stat.PetTricks, new long[] { 1, 10, 50, 100, 250, 500 }, 10); Line(65, "BEST FRIENDS", "REACH FRIENDSHIP # WITH A PET", Stat.PetFriends, new long[] { 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 40);
            if (fish != null) foreach (var (id, name, rarity) in fish) { int b = rarity switch { 0 => 25, 1 => 40, 2 => 80, 3 => 200, 4 => 500, 5 => 1000, 6 => 2500, _ => 25 }; Add(new Achievement { Id = 100000 + id, Name = "FIRST " + name, Text = rarity >= 5 ? "FIND A FISH NOBODY BELIEVES IN" : "FIND THE " + name, Fish = id, Goal = 1, Bux = b, Xp = b }); }
        }
        static int Round(double v) => v < 100 ? (int)(Math.Round(v / 5) * 5) : v < 1000 ? (int)(Math.Round(v / 10) * 10) : (int)(Math.Round(v / 100) * 100);
    }

    /// <summary>A small job for today or this week. The same for everybody, worked out from the date, so nothing has to be sent.</summary>
    public sealed class Quest { public string Key, Text; public Stat Stat; public int Goal, Bux, Xp; public bool Weekly; }

    public static class Quests
    {
        public const int PerDay = 3, PerWeek = 3;
        static readonly (Stat stat, string text, int low, int high, int step, float each)[] Jobs =
        {
            (Stat.FishCaught, "CATCH # FISH", 4, 10, 1, 9f), (Stat.FromShore, "CATCH # FISH FROM THE SHORE", 3, 7, 1, 11f), (Stat.FromDeep, "CATCH # FISH FROM DEEP WATER", 2, 5, 1, 16f), (Stat.FromRiver, "CATCH # FISH IN THE RIVER", 2, 6, 1, 14f), (Stat.FromCave, "CATCH # FISH IN THE CRYSTAL CAVE", 2, 5, 1, 17f), (Stat.FromIce, "CATCH # FISH THROUGH THE ICE", 2, 5, 1, 17f), (Stat.FromCove, "CATCH # FISH IN THE COVE", 3, 6, 1, 14f),
            (Stat.Uncommon, "CATCH # UNCOMMON FISH", 1, 4, 1, 22f), (Stat.Rare, "CATCH A RARE FISH", 1, 1, 1, 70f), (Stat.AtNight, "CATCH # FISH AT NIGHT", 2, 5, 1, 17f), (Stat.KilosCaught, "CATCH # KILOS OF FISH", 5, 20, 5, 5f), (Stat.FishSold, "SELL # FISH", 3, 8, 1, 9f), (Stat.Released, "LET # FISH GO", 2, 4, 1, 15f), (Stat.CleanCatches, "LAND # FISH WITHOUT STRAINING THE LINE", 2, 5, 1, 14f),
            (Stat.CardboardHit, "HIT # CARDBOARD APES IN THE GRID", 15, 40, 5, 2f), (Stat.GridDowns, "KNOCK # APES OUT IN THE GRID", 3, 8, 1, 12f), (Stat.MetresTravelled, "TRAVEL # METRES ON YOUR HANDS", 600, 2000, 200, .05f), (Stat.ZipLines, "RIDE # ZIP LINES", 2, 5, 1, 12f), (Stat.Coins, "PICK UP # COINS", 5, 15, 5, 5f),
            (Stat.Bells, "RING # BELLS IN THE TRAINING YARD", 5, 15, 5, 4f), (Stat.Runs, "FINISH # TIMED RUNS", 2, 6, 1, 12f),
            (Stat.Games, "PLAY # GAMES IN THE ARCADE", 3, 8, 1, 9f), (Stat.Baskets, "MAKE # BASKETS", 10, 30, 5, 2f), (Stat.Bonked, "BONK # CRABS", 20, 60, 10, 1f), (Stat.ToysWon, "WIN # TOYS FROM THE CLAW", 1, 4, 1, 15f), (Stat.NotesPlayed, "PLAY # NOTES ON THE ROOF", 40, 120, 20, .4f), (Stat.PetsStroked, "STROKE A PET # TIMES", 5, 20, 5, 3f), (Stat.PetsFed, "FEED YOUR PET # FISH", 1, 4, 1, 14f)
        };
        public static long DayOf(long unix) => unix / 86400;
        /// <summary>Weeks start on Monday.</summary>
        public static long WeekOf(long unix) => (unix / 86400 + 3) / 7;

        public static Quest[] ForDay(long day) => Pick(day * 7919 + 17, PerDay, "day" + day, 1f, 1f, false);
        public static Quest[] ForWeek(long week) => Pick(week * 104729 + 71, PerWeek, "week" + week, 6f, 5f, true);
        static Quest[] Pick(long seed, int n, string key, float more, float pay, bool weekly)
        {
            var r = new Random((int)(seed & 0x7fffffff)); var used = new HashSet<int>(); var q = new Quest[n];
            for (int i = 0; i < n; i++)
            {
                int k; do k = r.Next(Jobs.Length); while (!used.Add(k)); var j = Jobs[k]; int goal = j.low + r.Next((j.high - j.low) / j.step + 1) * j.step; bool one = j.high == 1; if (weekly) goal = one ? 4 : (int)(goal * more);
                int bux = (int)(Math.Round(Math.Max(25, goal * j.each * (weekly ? pay / more : 1f)) / 5) * 5); q[i] = new Quest { Key = key + ":" + i, Stat = j.stat, Goal = goal, Text = one && weekly ? "CATCH 4 RARE FISH" : j.text.Replace("#", goal.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture)), Bux = bux, Xp = bux * 2, Weekly = weekly };
            }
            return q;
        }
    }
}
