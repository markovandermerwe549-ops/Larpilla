using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Larpilla.Economy
{
    [Serializable] public struct FishRecord { public ushort id; public int count, least, most; public long first; }
    [Serializable] public struct CoolFish { public ushort id; public int grams; public string key; }
    /// <summary>What somebody has done on one of the timed runs: milliseconds, the best medal, how often.</summary>
    [Serializable] public struct RunRecord { public string id; public int best, medal, times; }
    /// <summary>The best score on one kind of machine in the arcade, and how often it was played.</summary>
    [Serializable] public struct ScoreRecord { public string id; public int best, times; }
    [Serializable] public sealed class Outfit { public string name = ""; public ushort[] worn = Array.Empty<ushort>(); public int r, g, b; }

    /// <summary>What a player has earned. Kept apart from the profile, which only holds names and settings.</summary>
    [Serializable]
    public sealed class GameSave
    {
        public const int Latest = 1;
        public int version = Latest;
        public Ledger money = new Ledger(); public long xp; public long[] stats = new long[(int)Stat.Count];
        /// <summary>Levels up to here have been celebrated and paid.</summary>
        public int levelPaid = 1;
        public ushort[] owned = Array.Empty<ushort>(), favourites = Array.Empty<ushort>(); public Outfit[] outfits = Array.Empty<Outfit>();
        public FishRecord[] fish = Array.Empty<FishRecord>(); public CoolFish[] cooler = Array.Empty<CoolFish>();
        /// <summary>Fish of ours lying about in the world. If the game stops now they are not lost: next time they are in the box.</summary>
        public CoolFish[] loose = Array.Empty<CoolFish>();
        public ushort[] gear = Array.Empty<ushort>(); public ushort rod = 1, reel = 30, bobber = 50, box = 70; public int[] bait = new int[6]; public byte baitOn;
        public int[] done = Array.Empty<int>(); public long day, week; public long[] dayStart = Array.Empty<long>(), weekStart = Array.Empty<long>();
        public string[] secrets = Array.Empty<string>();
        /// <summary>Moves learned in the training yard, one bit for each bell, and the timed runs.</summary>
        public int bells; public RunRecord[] runs = Array.Empty<RunRecord>();
        /// <summary>Best scores in the arcade, and which toys have come out of the claw, one bit for each kind.</summary>
        public ScoreRecord[] arcade = Array.Empty<ScoreRecord>(); public int toys;
        /// <summary>Pets, which one is along (0 for the first one, 255 for none), and what today has already brought.</summary>
        public PetRecord[] pets = Array.Empty<PetRecord>(); public byte petOn, petLast; public long petDay; public int[] petToday = new int[3];

        /// <summary>Repairs whatever an older version, or a damaged file, left out. Nothing a player has is ever taken away here.</summary>
        public void Mend()
        {
            money ??= new Ledger(); money.entries ??= new List<Entry>(); money.paid ??= new List<string>(); int n = (int)Stat.Count; stats ??= new long[n]; if (stats.Length < n) Array.Resize(ref stats, n); if (dayStart == null || dayStart.Length != n) dayStart = Grow(dayStart, stats); if (weekStart == null || weekStart.Length != n) weekStart = Grow(weekStart, stats);
            pets ??= Array.Empty<PetRecord>(); if (petToday == null || petToday.Length != 3) petToday = new int[3]; arcade ??= Array.Empty<ScoreRecord>(); owned ??= Array.Empty<ushort>(); favourites ??= Array.Empty<ushort>(); outfits ??= Array.Empty<Outfit>(); fish ??= Array.Empty<FishRecord>(); cooler ??= Array.Empty<CoolFish>(); loose ??= Array.Empty<CoolFish>(); gear ??= Array.Empty<ushort>(); done ??= Array.Empty<int>(); secrets ??= Array.Empty<string>(); runs ??= Array.Empty<RunRecord>(); bait ??= new int[6]; if (bait.Length < 6) Array.Resize(ref bait, 6); if (levelPaid < 1) levelPaid = 1; if (xp < 0) xp = 0; version = Latest;
        }
        static long[] Grow(long[] had, long[] now) { var a = (long[])now.Clone(); if (had != null) Array.Copy(had, a, Math.Min(had.Length, a.Length)); return a; }
    }

    /// <summary>
    /// Puts a save on disk so that it survives a crash at any moment: written beside the old one, then swapped in, with the
    /// two before it kept. Each file carries a seal made with a key that never leaves this device, so a damaged or edited
    /// file is noticed and the one before it is used.
    /// </summary>
    public sealed class Vault
    {
        readonly string path; readonly byte[] key; readonly Func<GameSave, string> pack; readonly Func<string, GameSave> unpack;
        /// <summary>What was wrong with the newest file, if anything was.</summary>
        public string Trouble { get; private set; } = "";
        public Vault(string path, byte[] key, Func<GameSave, string> pack, Func<string, GameSave> unpack) { this.path = path; this.key = key; this.pack = pack; this.unpack = unpack; }

        string Seal(string text) { using var h = new HMACSHA256(key); return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(text))); }

        public GameSave Load()
        {
            Trouble = ""; foreach (string p in new[] { path, path + ".new", path + ".1", path + ".2" })
            {
                if (!File.Exists(p)) continue;
                try
                {
                    string all = File.ReadAllText(p); int cut = all.IndexOf('\n'); if (cut < 0) { Trouble += "cut short; "; continue; } string text = all.Substring(cut + 1); if (all.Substring(0, cut) != Seal(text)) { Trouble += "seal broken; "; continue; }
                    var s = unpack(text); if (s == null) { Trouble += "empty; "; continue; } s.Mend(); return s;
                }
                catch (Exception e) { Trouble += e.GetType().Name + "; "; }
            }
            var fresh = new GameSave(); fresh.Mend(); return fresh;
        }

        public void Save(GameSave s)
        {
            string text = pack(s), fresh = path + ".new"; File.WriteAllText(fresh, Seal(text) + "\n" + text);
            if (File.Exists(path)) { if (File.Exists(path + ".1")) { File.Copy(path + ".1", path + ".2", true); } File.Copy(path, path + ".1", true); File.Delete(path); }
            File.Move(fresh, path);
        }
    }
}
