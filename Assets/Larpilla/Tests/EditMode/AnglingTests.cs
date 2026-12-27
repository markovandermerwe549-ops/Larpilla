using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Fishing;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Thousands of fish, caught by patient, clumsy and cheating anglers.</summary>
    public sealed class AnglingTests
    {
        static readonly Water[] Kinds = { Water.Shore, Water.Deep, Water.River, Water.Cave, Water.Ice, Water.Cove, Water.Sea, Water.MoonPool };
        internal static FishBook Book() { var l = new List<Species>(); int id = 1; foreach (var w in Kinds) for (int r = 0; r < 7; r++) for (int k = 0; k < (r < 3 ? 3 : 1); k++) l.Add(new Species { id = id++, key = "f" + id, name = "FISH " + id, text = "", places = (int)w, rarity = r, kgLow = 0.1f * (1 + r * r), kgHigh = 1f + r * r * 6f, cmLow = 10 + r * 10, cmHigh = 40 + r * 40, bait = id % 6, hour = k == 2 ? 2 : 0, fight = id % 5, min = Vector3.one * -0.5f, max = Vector3.one * 0.5f }); l.Add(new Species { id = id++, key = "boot", name = "BOOT", rarity = 7, places = 255, kgLow = 1, kgHigh = 1.4f, cmLow = 30, cmHigh = 30 }); return new FishBook(l.ToArray()); }

        [Test] public void EveryWaterHasFishByDayAndByNightAndBetterThingsAreRarer()
        {
            var a = new Angling(Book(), 5); var count = new int[8]; foreach (float hour in new[] { 60f, 760f }) { a.Clock = () => hour; foreach (var w in Kinds) for (int i = 0; i < 1500; i++) { var s = a.Draw(w, new Lure { Bait = Bait.Worm }, out int g); Assert.IsTrue((s.places & (int)w) != 0); Assert.That(g, Is.InRange(s.LeastGrams, s.MostGrams)); if (Skies.IsNight(hour)) Assert.AreNotEqual(1, s.hour); else Assert.AreNotEqual(2, s.hour); count[s.rarity]++; } }
            for (int r = 1; r < 5; r++) Assert.Less(count[r], count[r - 1], "rarity " + r); Assert.Less(count[5] + count[6], count[4]); TestContext.Progress.WriteLine("MEASURE of 24000 fish: " + string.Join(", ", count.Select((n, i) => FishBook.RarityNames[i] + " " + n)));
        }
        [Test] public void LuckAndTheRightBaitHelp()
        {
            var a = new Angling(Book(), 6) { Clock = () => 60f }; float Share(Lure l, Func<Species, bool> f) { int n = 0; for (int i = 0; i < 6000; i++) if (f(a.Draw(Water.Shore, l, out _))) n++; return n / 6000f; }
            Assert.Greater(Share(new Lure { Bait = Bait.Shrimp }, s => s.bait == 2), Share(new Lure { Bait = Bait.Worm }, s => s.bait == 2) * 1.5f); Assert.Greater(Share(new Lure { Luck = 1.2f }, s => s.rarity is >= 2 and < 7), Share(new Lure(), s => s.rarity is >= 2 and < 7) * 1.4f);
        }
        [Test] public void AFishBitesIfYouWaitAndLeavesIfYouSleep()
        {
            var a = new Angling(Book(), 7) { Clock = () => 60f }; float worst = 0f, sum = 0f; for (int n = 0; n < 60; n++) { Assert.IsTrue(a.Cast(1, Vector3.zero, Water.River, default)); float t = 0f; bool bit = false; while (!bit) { a.Tick(0.05f); t += 0.05f; while (a.Bites.Count > 0) bit |= a.Bites.Dequeue().kind == BiteKind.Bite; Assert.Less(t, Angling.SlowestBite); } worst = Mathf.Max(worst, t); sum += t; if (n % 2 == 0) { Assert.IsTrue(a.Strike(1, out var f, out int g)); Assert.IsNotNull(f); Assert.Greater(g, 0); Assert.IsFalse(a.Strike(1, out _, out _)); } else { bool gone = false; for (int i = 0; i < 60; i++) { a.Tick(0.05f); while (a.Bites.Count > 0) gone |= a.Bites.Dequeue().kind == BiteKind.Gone; } Assert.IsTrue(gone); Assert.IsFalse(a.Strike(1, out _, out _), "too late"); } a.Reel(1); }
            TestContext.Progress.WriteLine($"MEASURE bites after {sum / 60f:0.0} s on average, {worst:0.0} s at worst"); Assert.IsFalse(a.Cast(1, Vector3.zero, Water.None, default)); Assert.IsFalse(a.Strike(2, out _, out _));
        }
        [Test] public void NobodyLandsAFishTheyDidNotFight()
        {
            var a = new Angling(Book(), 8) { Clock = () => 60f }; Assert.IsFalse(a.Land(1, out _, out _)); a.Cast(1, Vector3.zero, Water.Sea, default); Assert.IsFalse(a.Land(1, out _, out _)); bool bit = false; while (!bit) { a.Tick(0.05f); while (a.Bites.Count > 0) bit |= a.Bites.Dequeue().kind == BiteKind.Bite; } a.Strike(1, out var f, out int g); Assert.IsFalse(a.Land(1, out _, out _), "at once"); for (int i = 0; i < 400; i++) a.Tick(0.05f); Assert.IsTrue(a.Land(1, out var got, out int grams)); Assert.AreEqual((f, g), (got, grams)); Assert.IsFalse(a.Land(1, out _, out _), "twice");
        }

        /// <summary>Winds, but eases off when the line gets tight and leans against the run. care 0 is a brute, 1 an expert.</summary>
        internal static Fight Play(Species s, int grams, float rod, float care, bool easy, int seed)
        {
            var f = new Fight(s, grams, 14f, rod, easy, seed); var r = new System.Random(seed); float wind = 1.1f, lean = 0f; while (f.End == FightEnd.Still && f.Seconds < 240f) { float limit = Mathf.Lerp(2f, 0.72f, care); wind = Mathf.MoveTowards(wind, f.Tension > limit ? 0f : f.Running && care > 0.5f ? 0.35f : 1.15f, 1f / 72f * 5f); lean = Mathf.MoveTowards(lean, -Mathf.Sign(f.Run) * (f.Running ? care : 0f), 1f / 72f * 3f); f.Step(new Fight.Hands { Wind = wind, Lean = lean, Lift = f.Running ? 0f : 0.15f }, 1f / 72f); }
            return f;
        }
        [Test] public void CareBeatsForceAndABetterRodBeatsAWorseOne()
        {
            var b = Book(); float Rate(int rarity, float size, float rod, float care, bool easy, out float seconds) { int won = 0, n = 0; seconds = 0f; foreach (var s in b.All.Where(x => x.rarity == rarity)) for (int i = 0; i < 6; i++) { var f = Play(s, (int)Mathf.Lerp(s.LeastGrams, s.MostGrams, size), rod, care, easy, i * 31 + s.id); n++; if (f.End == FightEnd.Landed) { won++; seconds += f.Seconds; } } seconds /= Mathf.Max(1, won); return won / (float)n; }
            Assert.Greater(Rate(0, 0.5f, 9f, 0.2f, false, out float t0), 0.95f, "anybody can land a small fish with the first rod"); Assert.Greater(Rate(2, 0.4f, 28f, 1f, false, out float t2), 0.9f); Assert.Greater(Rate(4, 0.5f, 150f, 1f, false, out float t4), 0.85f); float brute = Rate(4, 0.8f, 60f, 0f, false, out _), expert = Rate(4, 0.8f, 60f, 1f, false, out _); Assert.Greater(expert, brute + 0.3f); Assert.Greater(Rate(4, 0.8f, 340f, 0.6f, false, out _), Rate(4, 0.8f, 18f, 0.6f, false, out _)); Assert.GreaterOrEqual(Rate(4, 0.8f, 60f, 0.5f, true, out float te), Rate(4, 0.8f, 60f, 0.5f, false, out _));
            TestContext.Progress.WriteLine($"MEASURE seconds to land: common {t0:0}, rare {t2:0}, legendary {t4:0}, legendary simplified {te:0}. A big legendary on a middling rod: brute {brute:P0}, expert {expert:P0}"); Assert.Less(t0, 18f); Assert.Greater(t4, t2 * 1.4f); Assert.Less(t4, 75f);
        }
        [Test] public void LandingIsNeverFasterThanTheHostBelieves()
        {
            foreach (var s in Book().All) for (int i = 0; i < 12; i++) { int g = Angling.Weigh(s, 0f, i / 11.0); var f = Play(s, g, 2500f, 0.7f, true, i); if (f.End == FightEnd.Landed) Assert.GreaterOrEqual(f.Seconds + 0.3f, Angling.LeastSeconds(s, g), $"{s.rarity} {g}"); }
        }
        [Test] public void AnUnattendedLineLosesItsFish() { var s = Book().All.First(x => x.rarity == 2); int lost = 0; for (int i = 0; i < 10; i++) { var f = new Fight(s, s.LeastGrams, 12f, 18f, false, i); while (f.End == FightEnd.Still && f.Seconds < 300f) f.Step(default, 1f / 30f); if (f.End == FightEnd.Escaped) lost++; } Assert.GreaterOrEqual(lost, 9); }
        [Test] public void DaysHaveMorningsAndNightsAndSomeRain()
        {
            int night = 0, rain = 0, n = 0; float before = -1f; for (float t = 0f; t < 86400f; t += 3f) { n++; float h = Skies.Hour(t); Assert.That(h, Is.InRange(0f, 24f)); if (before >= 0f) Assert.Less(Mathf.Min(Mathf.Abs(h - before), 24f - Mathf.Abs(h - before)), 0.2f); before = h; if (Skies.IsNight(t)) night++; if (Skies.IsRaining(t)) rain++; } TestContext.Progress.WriteLine($"MEASURE night {100f * night / n:0}% of the time, rain {100f * rain / n:0}%"); Assert.That(night / (float)n, Is.InRange(0.2f, 0.42f)); Assert.That(rain / (float)n, Is.InRange(0.08f, 0.32f));
        }
        [Test] public void GearIsUniqueAndGetsBetter() { Assert.AreEqual(Gear.All.Length, Gear.All.Select(g => g.Id).Distinct().Count()); Assert.AreEqual(Gear.All.Length, Gear.All.Select(g => g.Key).Distinct().Count()); foreach (var kind in new[] { GearKind.Rod, GearKind.Reel, GearKind.Box }) { var l = Gear.All.Where(g => g.Kind == kind).ToArray(); for (int i = 1; i < l.Length; i++) Assert.Greater(l[i].Power, l[i - 1].Power, l[i].Name); Assert.AreEqual(0, l[0].Price); } }
    }
}
