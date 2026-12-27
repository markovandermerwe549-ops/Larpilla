using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>What a cast brings to the water.</summary>
    public struct Lure { public Bait Bait; public float Luck; }
    public enum BiteKind : byte { Nibble, Bite, Gone }

    /// <summary>
    /// The fish's side of fishing. Runs on the machine that hosts the room, or here when you are alone: it decides what
    /// swims by, how heavy it is and when it bites, and does not say so before the hook is set. It is only told where a
    /// bobber landed and whether the angler was quick and patient enough.
    /// </summary>
    public sealed class Angling
    {
        public const float BiteWindow = 1.7f, SlowestBite = 26f;
        public sealed class Line { public ulong Id; public Water Water; public Lure Lure; public float Left; public int Nibbles; public bool Biting; public Species Fish; public int Grams; public float HookedAt = -1f; public Vector3 At; }
        readonly Dictionary<ulong, Line> lines = new Dictionary<ulong, Line>(); readonly FishBook book; readonly System.Random dice; readonly List<ulong> ids = new List<ulong>(); float now;
        /// <summary>Who feels what.</summary>
        public readonly Queue<(ulong id, BiteKind kind)> Bites = new Queue<(ulong, BiteKind)>();
        public Func<float> Clock = () => 0f;

        public Angling(FishBook book, int seed) { this.book = book; dice = new System.Random(seed); }
        public Line Of(ulong id) => lines.TryGetValue(id, out var l) ? l : null;
        public void Leave(ulong id) => lines.Remove(id);

        /// <summary>A bobber came to rest in some water.</summary>
        public bool Cast(ulong id, Vector3 at, Water water, Lure lure)
        {
            if (water == Water.None) return false; lure.Luck = Mathf.Clamp(lure.Luck, 0f, 3f); if (!Enum.IsDefined(typeof(Bait), lure.Bait)) lure.Bait = Bait.Bread;
            lines[id] = new Line { Id = id, At = at, Water = water, Lure = lure, Left = Wait(lure), Nibbles = dice.Next(0, 3) }; return true;
        }
        float Wait(Lure l) => Mathf.Lerp(4.5f, 14f, (float)Math.Pow(dice.NextDouble(), 1.2)) * (l.Bait == Bait.Bread ? 1.25f : 1f) / (1f + l.Luck * 0.25f);
        /// <summary>The line was wound in, or broke, or the angler walked away.</summary>
        public void Reel(ulong id) => lines.Remove(id);

        public void Tick(float dt)
        {
            now += dt; ids.Clear(); ids.AddRange(lines.Keys);
            foreach (ulong id in ids)
            {
                var l = lines[id]; if (l.HookedAt >= 0f) continue; float before = l.Left; l.Left -= dt;
                if (l.Biting) { if (l.Left <= 0f) { Bites.Enqueue((id, BiteKind.Gone)); l.Biting = false; l.Left = Wait(l.Lure) * 0.7f; l.Nibbles = dice.Next(0, 3); } continue; }
                for (int i = 1; i <= l.Nibbles; i++) if (before > i * 1.15f && l.Left <= i * 1.15f) Bites.Enqueue((id, BiteKind.Nibble));
                if (l.Left <= 0f) { l.Fish = Draw(l.Water, l.Lure, out l.Grams); l.Biting = true; l.Left = BiteWindow * (l.Fish.rarity >= 3 && !l.Fish.IsJunk ? 0.8f : 1f) + 0.6f; Bites.Enqueue((id, BiteKind.Bite)); }
            }
        }

        /// <summary>The angler pulled. If something was biting, now they know what.</summary>
        public bool Strike(ulong id, out Species fish, out int grams)
        {
            fish = null; grams = 0; if (!lines.TryGetValue(id, out var l) || l.HookedAt >= 0f) return false; if (!l.Biting) { l.Left = Mathf.Max(l.Left, 3f) + 1.5f; return false; } // too early scares them
            l.HookedAt = now; fish = l.Fish; grams = l.Grams; return true;
        }
        /// <summary>Nobody pulls a marlin out in two seconds.</summary>
        public static float LeastSeconds(Species s, int grams) => s.IsJunk ? 0.8f : 1.2f + s.rarity * 0.6f + Mathf.Min(6f, Mathf.Sqrt(grams * 0.001f) * 0.25f);
        /// <summary>The fish is out of the water. True if that is believable, and it is theirs.</summary>
        public bool Land(ulong id, out Species fish, out int grams)
        {
            fish = null; grams = 0; if (!lines.TryGetValue(id, out var l) || l.HookedAt < 0f || now - l.HookedAt < LeastSeconds(l.Fish, l.Grams)) return false;
            fish = l.Fish; grams = l.Grams; lines.Remove(id); return true;
        }

        static readonly float[] Odds = { 100f, 46f, 14f, 3.6f, 0.85f, 0.28f, 0.10f, 9f };
        /// <summary>How likely a species is right here and now. Zero if it does not live here, or sleeps.</summary>
        public static float Chance(Species s, Water water, Lure lure, bool night, bool rain)
        {
            if ((s.places & (int)water) == 0 || s.hour == 1 && night || s.hour == 2 && !night || s.sky == 1 && !rain || s.sky == 2 && rain) return 0f;
            float c = Odds[s.rarity]; if (s.IsJunk) return c / (1f + lure.Luck * 2f); c *= s.Likes == lure.Bait ? 3f : lure.Bait == Bait.GoldenBanana ? 1f + s.rarity * 0.35f : 0.75f; return c * (1f + lure.Luck * s.rarity * 0.30f) / (s.rarity == 0 ? 1f + lure.Luck * 0.45f : 1f);
        }
        public Species Draw(Water water, Lure lure, out int grams)
        {
            float t = Clock(); bool night = Skies.IsNight(t), rain = Skies.IsRaining(t); float all = 0f; foreach (var s in book.All) all += Chance(s, water, lure, night, rain); float pick = (float)dice.NextDouble() * all; Species got = null;
            foreach (var s in book.All) { float c = Chance(s, water, lure, night, rain); if (c <= 0f) continue; got = s; if ((pick -= c) <= 0f) break; }
            got ??= book.All[0]; grams = Weigh(got, lure.Luck, dice.NextDouble()); return got;
        }
        /// <summary>Most fish are smallish, and a giant is worth telling people about.</summary>
        public static int Weigh(Species s, float luck, double roll) { float size = Mathf.Pow((float)roll, 1.9f / (1f + luck * 0.25f)), a = Mathf.Pow(s.LeastGrams, 1f / 3f), b = Mathf.Pow(s.MostGrams, 1f / 3f), r = Mathf.Lerp(a, b, size); return Mathf.Clamp(Mathf.RoundToInt(r * r * r), s.LeastGrams, s.MostGrams); }
    }

    public enum FightEnd : byte { Still, Landed, Snapped, Escaped }

    /// <summary>
    /// The angler's side: a fish on a line. Wind while it rests, give when it runs, and lean the rod against the way it
    /// swims. Pull too hard for too long and the line snaps; let it hang loose and it shakes the hook out.
    /// </summary>
    public sealed class Fight
    {
        /// <summary>What the hands are doing this frame. Lean: -1..1, how far the rod points to the fish's left or right.</summary>
        public struct Hands { public float Wind; public float Lift; public float Lean; }

        public readonly Species Fish; public readonly int Grams; readonly System.Random dice;
        public float Distance { get; private set; }
        /// <summary>0 slack, 1 breaking.</summary>
        public float Tension { get; private set; }
        public float Strength { get; private set; } = 1f;
        /// <summary>-1..1 while it runs to one side, 0 while it rests.</summary>
        public float Run { get; private set; }
        public bool Running => runFor > 0f; public bool Leaping { get; private set; }
        public float Worst { get; private set; } public float Seconds { get; private set; }
        public FightEnd End { get; private set; }
        readonly float might, tough, patience; readonly bool wild; float runFor, restFor = 1.0f, over, loose, idle, side = 1f, leapFor;

        /// <param name="rod">The pull the rod can take, in kilos.</param>
        /// <param name="easy">Simplified fishing: forgiving line, shorter fights.</param>
        public Fight(Species fish, int grams, float distance, float rod, bool easy, int seed)
        {
            Fish = fish; Grams = grams; Distance = Mathf.Max(2.5f, distance); dice = new System.Random(seed); float kilos = grams * 0.001f, pull = Mathf.Pow(kilos, 0.72f) * 1.7f + 0.4f + fish.rarity * 0.35f; might = fish.IsJunk ? 0.12f : Mathf.Clamp(pull / Mathf.Max(1f, rod), 0.10f, 1.9f) * (easy ? 0.55f : 1f); tough = fish.IsJunk ? 0.6f : (6f + fish.rarity * 6.5f + Mathf.Min(24f, Mathf.Sqrt(kilos) * 1.5f)) * (easy ? 0.55f : 1f); wild = fish.rarity >= 3 && !fish.IsJunk; patience = easy ? 1.8f : 1.05f;
        }
        /// <summary>More fish than this rod was made for. It can be done, but only with a lot of patience.</summary>
        public bool TooStrong => might >= 1.05f;
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble();

        public void Step(in Hands h, float dt)
        {
            if (End != FightEnd.Still) return; Seconds += dt; float fire = Mathf.Clamp01(Strength * 1.15f); Leaping = false;
            if (runFor > 0f) { runFor -= dt; if (runFor <= 0f) { Run = 0f; restFor = Dice(0.9f, 2.4f) * Mathf.Lerp(1.8f, 1f, fire) * (Fish.Temper == Temper.Bully ? 0.7f : 1f); } }
            else if ((restFor -= dt) <= 0f && !Fish.IsJunk) { side = dice.Next(2) == 0 ? -1f : 1f; runFor = Dice(0.8f, 2.0f) * (Fish.Temper == Temper.Runner ? 1.6f : Fish.Temper == Temper.Calm ? 0.6f : 1f) * Mathf.Lerp(0.5f, 1f, fire); Run = side * Dice(0.6f, 1f); if (Fish.Temper == Temper.Jumper && dice.Next(3) == 0) leapFor = 0.7f; }
            if (leapFor > 0f) { leapFor -= dt; Leaping = true; }
            float weight = might * Mathf.Lerp(0.45f, 1f, fire); // a tired fish is only heavy, no longer wild
            float running = Running ? Mathf.Lerp(0.25f, 1f, fire) : 0f, against = Running ? Mathf.Clamp(-h.Lean * Mathf.Sign(Run), -1f, 1f) : 0f; // leaning away from the run turns its head
            float want = 0.16f + weight * (0.28f + 0.55f * running * (1f - 0.35f * against) + (Fish.Temper == Temper.Diver ? 0.10f : 0f)) + Mathf.Clamp01(h.Wind / 1.6f) * (0.14f + 0.42f * running * Mathf.Clamp(might * 1.6f, 0.35f, 1f)) + Mathf.Clamp(h.Lift, -1f, 1f) * 0.22f + (Leaping ? 0.10f : 0f);
            if (h.Wind < 0.05f && h.Lift < 0.1f && !Running) want *= 0.55f;
            float slip = 0f; if (h.Wind < 0.05f && h.Lift < 0.4f && want > 0.92f) { slip = want - 0.92f; want = 0.92f; } // hands off the crank: the spool gives line instead of breaking it
            Tension = Mathf.Lerp(Tension, Mathf.Clamp(want, 0f, 1.25f), 1f - Mathf.Exp(-dt * 5f)); Worst = Mathf.Max(Worst, Tension);
            float gain = h.Wind * (1f - 0.80f * running * Mathf.Clamp01(might * 1.3f)) + Mathf.Max(0f, h.Lift) * 0.5f, lost = running * (0.7f + 1.5f * might) * (h.Wind > 0.1f ? 0.55f : 1f) + slip * 2.2f; Distance = Mathf.Clamp(Distance + (lost - gain) * dt, 0f, 48f);
            Strength = Mathf.Max(0f, Strength - dt / tough * (0.35f + 0.9f * Mathf.Clamp01(Tension) + 0.5f * Mathf.Max(0f, against)));
            over = Tension >= 0.97f ? over + dt : Mathf.Max(0f, over - dt * 1.5f); loose = Tension < 0.10f ? loose + dt : 0f; idle = h.Wind < 0.05f && h.Lift < 0.1f ? idle + dt : Mathf.Max(0f, idle - dt * 3f);
            if (over > patience) End = FightEnd.Snapped; else if (loose > 4f || idle > 11f || Distance >= 47.9f) End = FightEnd.Escaped; else if (Distance < 1.7f && (Strength < (wild ? 0.30f : 0.45f) || might < 0.35f && !wild)) End = FightEnd.Landed; else if (Distance < 1.5f) Distance = 1.5f;
        }
    }
}
