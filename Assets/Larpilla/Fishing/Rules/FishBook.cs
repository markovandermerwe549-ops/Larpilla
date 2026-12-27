using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Fishing
{
    public enum Rarity : byte { Common, Uncommon, Rare, Epic, Legendary, Mythical, Secret, Junk }
    /// <summary>Kinds of water, one bit each. The art pipeline writes the same numbers into its maps.</summary>
    [Flags] public enum Water : byte { None = 0, Shore = 1, Deep = 2, River = 4, Cave = 8, Ice = 16, Cove = 32, Sea = 64, MoonPool = 128 }
    public enum Bait : byte { Bread, Worm, Shrimp, Spinner, GlowGrub, GoldenBanana }
    public enum Temper : byte { Calm, Runner, Jumper, Diver, Bully }

    /// <summary>One species, as written in FishBook.json by the art pipeline.</summary>
    [Serializable]
    public sealed class Species
    {
        public int id; public string key, name, text; public int places, rarity; public float kgLow, kgHigh, cmLow, cmHigh; public int hour, sky, bait, fight;
        /// <summary>How it swims: which way of moving, how far, how fast, and how many waves fit on its body.</summary>
        public int style; public float amp, pace, waves; public Vector3 min, max, hook;

        public Rarity Rarity => (Rarity)rarity; public Water Places => (Water)places; public Bait Likes => (Bait)bait; public Temper Temper => (Temper)fight; public bool IsJunk => rarity == (int)Rarity.Junk;
        public int LeastGrams => Mathf.Max(1, Mathf.RoundToInt(kgLow * 1000f)); public int MostGrams => Mathf.Max(1, Mathf.RoundToInt(kgHigh * 1000f));
        /// <summary>Where this weight lies between the smallest and the biggest there are, 0..1. Weight grows with the cube of length.</summary>
        public float Size(int grams) => Mathf.Clamp01(Mathf.InverseLerp(Mathf.Pow(LeastGrams, 1f / 3f), Mathf.Pow(MostGrams, 1f / 3f), Mathf.Pow(Mathf.Max(1, grams), 1f / 3f)));
        public float Metres(int grams) => Mathf.Lerp(cmLow, cmHigh, Size(grams)) * 0.01f;
        /// <summary>The model is one unit long along its longest side, whichever that is.</summary>
        public float Scale(int grams) { Vector3 d = max - min; return Metres(grams) / Mathf.Max(0.05f, Mathf.Max(d.x, Mathf.Max(d.y, d.z))); }

        static readonly int[] Worth = { 4, 9, 24, 75, 240, 650, 1600, 1 }, Lesson = { 12, 22, 50, 130, 350, 800, 2000, 4 };
        /// <summary>What the market pays.</summary>
        public int Price(int grams) { if (key == "sunken_chest") return 400; float kilos = Mathf.Min(60f, grams * 0.001f); return Mathf.Max(1, Mathf.RoundToInt(Worth[rarity] * (0.7f + 1.1f * Size(grams)) + (IsJunk ? 0f : kilos * 0.5f))); }
        public int Xp(int grams) => Mathf.RoundToInt(Lesson[rarity] * (0.9f + 0.3f * Size(grams)));
    }

    public sealed class FishBook
    {
        [Serializable] sealed class File { public Species[] fish = Array.Empty<Species>(); }
        public readonly Species[] All; readonly Dictionary<int, Species> byId = new Dictionary<int, Species>();
        /// <summary>Species that count for the collection: everything except junk.</summary>
        public int Real { get; }
        public FishBook(Species[] all) { All = all; foreach (var s in all) { byId.Add(s.id, s); if (!s.IsJunk) Real++; } }
        public static FishBook Parse(string json) => new FishBook(string.IsNullOrEmpty(json) ? Array.Empty<Species>() : JsonUtility.FromJson<File>(json).fish);
        public Species Find(int id) => byId.TryGetValue(id, out var s) ? s : null;
        static FishBook shipped;
        public static FishBook Shipped { get { if (shipped == null) { var t = Resources.Load<TextAsset>("FishBook"); if (t == null) Debug.LogError("FishBook.json is missing."); shipped = Parse(t != null ? t.text : null); } return shipped; } set => shipped = value; }
        public static readonly string[] RarityNames = { "COMMON", "UNCOMMON", "RARE", "EPIC", "LEGENDARY", "MYTHICAL", "SECRET", "JUNK" };
        public static readonly Color[] RarityColours = { new Color32(214, 222, 224, 255), new Color32(110, 220, 120, 255), new Color32(80, 170, 255, 255), new Color32(190, 110, 255, 255), new Color32(255, 190, 50, 255), new Color32(255, 95, 80, 255), new Color32(255, 130, 220, 255), new Color32(170, 150, 120, 255) };
        public static readonly string[] BaitNames = { "BREAD", "WORM", "SHRIMP", "SPINNER", "GLOW GRUB", "GOLDEN BANANA" };
        public static string PlaceName(Water w) { string s = ""; void Add(Water x, string n) { if ((w & x) != 0) s += (s.Length > 0 ? ", " : "") + n; } Add(Water.Shore, "SHORE"); Add(Water.Deep, "DEEP LAKE"); Add(Water.River, "RIVER"); Add(Water.Cave, "CRYSTAL CAVE"); Add(Water.Ice, "ICE POND"); Add(Water.Cove, "COVE"); Add(Water.Sea, "OPEN SEA"); Add(Water.MoonPool, "MOON POOL"); return s; }
        public static string Weight(int grams) => grams < 1000 ? grams + " G" : grams < 100000 ? (grams / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " KG" : grams / 1000 + " KG";
    }

    /// <summary>
    /// Time of day and weather in the valley. Both are worked out from the shared clock, so it is evening and raining for
    /// everybody at once without a word being sent.
    /// </summary>
    public static class Skies
    {
        /// <summary>A whole day takes sixteen minutes.</summary>
        public const float DayLength = 960f;
        /// <summary>Development and private rooms: hold the clock at this hour. Negative lets it run.</summary>
        public static float HeldHour = -1f; public static float HeldRain = -1f;
        /// <summary>0..24. The sun is up from 6 to 20, and the nights are a little shorter than the days.</summary>
        public static float Hour(float clock) { if (HeldHour >= 0f) return HeldHour; float t = Mathf.Repeat(clock / DayLength + 0.30f, 1f); return t < 0.70f ? 6f + t / 0.70f * 14f : Mathf.Repeat(20f + (t - 0.70f) / 0.30f * 10f, 24f); }
        /// <summary>1 at night, 0 by day, with dusk and dawn between.</summary>
        public static float Night(float clock) { float h = Hour(clock); return h < 12f ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 7f, h)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(19.2f, 21f, h)); }
        /// <summary>How orange the light is: strongest just after sunrise and just before sunset.</summary>
        public static float Glow(float clock) { float h = Hour(clock); return Mathf.Max(0f, 1f - Mathf.Abs(h - 6.6f) / 1.5f) * 0.8f + Mathf.Max(0f, 1f - Mathf.Abs(h - 19.3f) / 1.9f); }
        /// <summary>0..1. A shower every third spell or so, two to four minutes long.</summary>
        public static float Rain(float clock)
        {
            if (HeldRain >= 0f) return HeldRain; const float Spell = 420f; int n = Mathf.FloorToInt(clock / Spell); float t = clock - n * Spell; uint h = (uint)(n * 73856093) ^ 0x9E3779B9u; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; if (h % 100 >= 36) return 0f;
            float start = 30f + (h >> 8) % 90, last = 130f + (h >> 16) % 110; return Mathf.Clamp01(Mathf.Min((t - start) / 14f, (start + last - t) / 14f));
        }
        public static bool IsNight(float clock) => Night(clock) > 0.5f; public static bool IsRaining(float clock) => Rain(clock) > 0.4f;
        public static string Say(float clock) { float h = Hour(clock); return $"{(int)h:00}:{(int)(h % 1f * 6f)}0" + (IsRaining(clock) ? "  RAIN" : ""); }
    }

    /// <summary>What kind of water is where, and how deep. Read from Waters.json, in world space.</summary>
    public sealed class WaterMap
    {
        [Serializable] public sealed class Pool
        {
            public string map; public float level, top, bottom, x, z, cell; public int nx, nz; public string place, depth;
            [NonSerialized] public byte[] kinds, depths;
            public int At(float px, float pz) { int i = Mathf.FloorToInt((px - x) / cell), j = Mathf.FloorToInt((pz - z) / cell); return i < 0 || j < 0 || i >= nx || j >= nz ? -1 : j * nx + i; }
        }
        [Serializable] sealed class File { public Pool[] pools = Array.Empty<Pool>(); }
        public readonly Pool[] Pools;
        public WaterMap(Pool[] pools) { Pools = pools; foreach (var p in pools) { p.kinds = Convert.FromBase64String(p.place); p.depths = Convert.FromBase64String(p.depth); } }
        public static WaterMap Parse(string json) => new WaterMap(string.IsNullOrEmpty(json) ? Array.Empty<Pool>() : JsonUtility.FromJson<File>(json).pools);
        static WaterMap shipped; public static WaterMap Shipped { get { if (shipped == null) { var t = Resources.Load<TextAsset>("Waters"); shipped = Parse(t != null ? t.text : null); } return shipped; } set => shipped = value; }

        public struct Spot { public Water Kind; public float Level, Depth; public string Map; public bool Wet => Kind != Water.None; }
        /// <summary>The water above or below a point. A point well under the surface still counts as in it.</summary>
        public Spot At(Vector3 p)
        {
            foreach (var w in Pools) { if (p.y > w.top || p.y < w.bottom) continue; int i = w.At(p.x, p.z); if (i < 0 || w.kinds[i] == 0) continue; return new Spot { Kind = (Water)w.kinds[i], Level = w.level, Depth = w.depths[i] * 0.05f, Map = w.map }; }
            return default;
        }
        public bool IsWet(Vector3 p) { var s = At(p); return s.Wet && p.y < s.Level && p.y > s.Level - s.Depth - 0.6f; }
    }
}
