using System;
using System.IO;
using System.Linq;
using Larpilla.Fishing;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>The fish and the waters that are really in the game, read from the files the game reads.</summary>
    public sealed class ShippedFishTests
    {
        static readonly string Data = Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Larpilla/Resources/"); static readonly FishBook Book = FishBook.Parse(File.ReadAllText(Data + "FishBook.json")); static readonly WaterMap Map = WaterMap.Parse(File.ReadAllText(Data + "Waters.json"));
        static readonly Water[] Kinds = { Water.Shore, Water.Deep, Water.River, Water.Cave, Water.Ice, Water.Cove, Water.Sea, Water.MoonPool };

        [Test] public void TheBookIsFullAndEveryFishCanBeCaughtSomewhere()
        {
            Assert.GreaterOrEqual(Book.Real, 120); Assert.AreEqual(Book.All.Length, Book.All.Select(s => s.key).Distinct().Count()); Assert.AreEqual(Book.All.Length, Book.All.Select(s => s.name).Distinct().Count());
            foreach (var s in Book.All) { Assert.IsTrue(s.places != 0, s.name); Assert.Greater(s.kgHigh, s.kgLow * 0.99f, s.name); Assert.That(s.Scale(s.LeastGrams), Is.GreaterThan(0.01f), s.name); Assert.Greater(s.text.Length, 4, s.name); Assert.LessOrEqual(s.text.Length, 90, s.name); bool any = false; foreach (var w in Kinds) foreach (bool night in new[] { false, true }) foreach (bool rain in new[] { false, true }) any |= Angling.Chance(s, w, new Lure { Bait = s.Likes }, night, rain) > 0f; Assert.IsTrue(any, s.name + " can never bite"); }
        }
        [Test] public void EveryWaterHasEnoughToCatchDayAndNight()
        {
            foreach (var w in Kinds) foreach (bool night in new[] { false, true }) { var here = Book.All.Where(s => !s.IsJunk && Angling.Chance(s, w, default, night, false) > 0f).ToArray(); TestContext.Progress.WriteLine($"MEASURE {w}, {(night ? "night" : "day")}: {here.Length} species, {here.Count(s => s.rarity == 0)} common"); Assert.GreaterOrEqual(here.Length, w == Water.MoonPool ? 3 : 8, $"{w} night {night}"); if (w != Water.MoonPool) Assert.Greater(here.Count(s => s.rarity <= 2), 4, $"{w} night {night}"); }
        }
        [Test] public void TheWaterMapKnowsTheLake()
        {
            Assert.GreaterOrEqual(Map.Pools.Length, 6); foreach (var w in Kinds) Assert.IsTrue(Map.Pools.Any(p => p.kinds.Any(k => k == (byte)w)), "no " + w); var marks = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "../../../Maps/Lake.marks.csv")).Select(l => l.Split(',')).ToArray(); Vector3 At(string[] c) => new Vector3(float.Parse(c[1]) - 260f, float.Parse(c[2]), float.Parse(c[3]));
            foreach (var m in marks.Where(c => c[0] == "icehole")) { var s = Map.At(At(m)); Assert.AreEqual(Water.Ice, s.Kind); } foreach (var m in marks.Where(c => c[0] == "spawn")) Assert.IsFalse(Map.At(At(m)).Wet, "nobody arrives in the water");
            int dry = 0, all = 0; foreach (var m in marks.Where(c => c[0] == "fishspot")) { all++; bool near = false; for (int a = 0; a < 16 && !near; a++) foreach (float r in new[] { 1.2f, 2f, 3.5f, 5f, 8f }) near |= Map.At(At(m) + new Vector3(Mathf.Cos(a * 0.3927f) * r, -0.8f, Mathf.Sin(a * 0.3927f) * r)).Wet; if (!near) { dry++; TestContext.Progress.WriteLine("MEASURE no water near the fishing spot at " + string.Join(" ", m)); } } Assert.AreEqual(0, dry, $"of {all}");
        }
        /// <summary>What an hour of patient fishing brings, so that prices can be compared with it.</summary>
        [Test] public void AnHourOfFishingIsWorthSomething()
        {
            var r = new System.Random(3); foreach (var (rod, bait, name) in new[] { (Gear.Find(1), Bait.Bread, "stick and bread"), (Gear.Find(3), Bait.Worm, "Lake Master and worms"), (Gear.Find(8), Bait.Shrimp, "Sea Wolf and shrimp") })
            {
                double bux = 0, xp = 0; int fish = 0, lost = 0, rare = 0; for (int hour = 0; hour < 12; hour++) { float clock = hour * 300f; var a = new Angling(Book, hour + 1) { Clock = () => clock }; float t = 0f; while (t < 3600f) { var w = Kinds[r.Next(name.StartsWith("Sea") ? 7 : 5)]; var s = a.Draw(w, new Lure { Bait = bait, Luck = rod.Luck }, out int g); t += 6f + 10.5f + 4f; var f = AnglingTests.Play(s, g, rod.Power, 0.75f, false, r.Next()); t += f.Seconds + 5f; if (f.End == FightEnd.Landed) { fish++; bux += s.Price(g); xp += s.Xp(g); if (s.rarity is >= 2 and < 7) rare++; } else lost++; } }
                TestContext.Progress.WriteLine($"MEASURE an hour with {name}: {fish / 12} fish ({rare / 12f:0.0} rare or better), {lost / 12} lost, {bux / 12:0} LarpBux, {xp / 12:0} xp"); Assert.Greater(bux / 12, 300); Assert.Less(bux / 12, 12000);
            }
        }
    }
}
