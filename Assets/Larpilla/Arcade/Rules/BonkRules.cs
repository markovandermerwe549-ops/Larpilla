using System;
using System.Collections.Generic;

namespace Larpilla.Arcade
{
    public enum Critter : byte { Crab, Helmet, Gold, Chick }
    public enum Bonk : byte { Nothing, Crab, Clang, Helmet, Gold, Chick }

    /// <summary>Nine holes, forty seconds. What comes up, and when, is decided by one number, so everybody who watches sees the same.</summary>
    public sealed class BonkRules
    {
        public const int Holes = 9; public const float Length = 40f;
        public struct Pop { public int Hole; public float At, Stay; public Critter What; public int Hits; public float Gone; public bool Down => Gone > 0f; }
        public readonly List<Pop> Pops = new List<Pop>(); double began;
        public bool Running { get; private set; } public int Score { get; private set; } public int Streak { get; private set; } public int Bonked { get; private set; } public int Seed { get; private set; }

        public void Start(double now, int seed)
        {
            began = now; Seed = seed; Running = true; Score = Streak = Bonked = 0; Pops.Clear(); var dice = new Random(seed); var free = new float[Holes]; float t = 0.6f; int last = -1;
            while (t < Length - 0.5f)
            {
                float k = t / Length, stay = 1.45f - 0.80f * k; double d = dice.NextDouble(); var what = t > 7f && d < 0.13 ? Critter.Chick : t > 4f && d < 0.20 ? Critter.Gold : t > 13f && d < 0.34 ? Critter.Helmet : Critter.Crab; if (what == Critter.Gold) stay *= 0.72f; if (what == Critter.Helmet) stay *= 1.25f; int hole = -1;
                for (int tries = 0; tries < 30 && hole < 0; tries++) { int h = dice.Next(Holes); if (h != last && free[h] <= t) hole = h; }
                if (hole >= 0) { Pops.Add(new Pop { Hole = hole, At = t, Stay = stay, What = what }); free[hole] = t + stay + 0.35f; last = hole; }
                t += (0.86f - 0.50f * k) * (0.75f + 0.5f * (float)dice.NextDouble());
            }
        }
        public float Time(double now) => (float)(now - began); public float Left(double now) => Running ? Math.Max(0f, Length - Time(now)) : 0f;
        public bool Tick(double now) { if (!Running || Left(now) > 0f) return false; Running = false; return true; }

        /// <summary>Which one looks out of a hole right now, or -1.</summary>
        public int Up(int hole, float t) { for (int i = 0; i < Pops.Count; i++) { var p = Pops[i]; if (p.At > t) return -1; if (p.Hole == hole && t < p.At + p.Stay && !p.Down) return i; } return -1; }
        /// <summary>A fist came down on a hole.</summary>
        public Bonk Hit(int hole, double now)
        {
            if (!Running || Left(now) <= 0f) return Bonk.Nothing; float t = Time(now); int i = Up(hole, t); if (i < 0) { Streak = 0; return Bonk.Nothing; } var p = Pops[i]; p.Hits++; if (p.What == Critter.Helmet && p.Hits < 2) { Pops[i] = p; return Bonk.Clang; }
            p.Gone = Math.Max(t, 0.001f); Pops[i] = p; if (p.What == Critter.Chick) { Streak = 0; Score = Math.Max(0, Score - 30); return Bonk.Chick; }
            Streak++; Bonked++; Score += (p.What == Critter.Gold ? 40 : p.What == Critter.Helmet ? 25 : 10) + Math.Min(Streak / 5, 4) * 2; return p.What == Critter.Gold ? Bonk.Gold : p.What == Critter.Helmet ? Bonk.Helmet : Bonk.Crab;
        }
        /// <summary>The most anybody could get out of this game.</summary>
        public int Perfect() { int s = 0, n = 0; foreach (var p in Pops) if (p.What != Critter.Chick) { n++; s += (p.What == Critter.Gold ? 40 : p.What == Critter.Helmet ? 25 : 10) + Math.Min(n / 5, 4) * 2; } return s; }
    }

    /// <summary>One blow. All that counts is how fast the hand was.</summary>
    public static class ArmsRules
    {
        public const float Softest = 0.6f, Bell = 6.0f, Fastest = 9.5f;
        /// <summary>0 to 999. The bell hangs at 700, and real arms get there.</summary>
        public static int Score(float speed) { if (float.IsNaN(speed) || speed <= Softest) return 0; double k = (speed - Softest) / (Bell - Softest); return (int)Math.Min(999.0, k <= 1.0 ? 700.0 * Math.Pow(k, 1.15) : 700.0 + 299.0 * Math.Min(1.0, (speed - Bell) / (Fastest - Bell))); }
        public static bool Rings(int score) => score >= 700;
        static readonly string[] Titles = { "TICKLE", "WET NOODLE", "HOUSE CAT", "STRONG COFFEE", "REAL APE", "SILVERBACK", "BELL RINGER", "EARTHQUAKE", "NOT NORMAL" }; static readonly int[] From = { 0, 120, 240, 360, 480, 600, 700, 820, 940 };
        public static string Title(int score) { int i = From.Length - 1; while (i > 0 && score < From[i]) i--; return Titles[i]; }
    }
}
