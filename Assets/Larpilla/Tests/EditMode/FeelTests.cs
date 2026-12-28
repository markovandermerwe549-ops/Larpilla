using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Larpilla.Tests
{
    /// <summary>What the hands feel: different on every surface, never a flood, and nothing at all when nothing happens.</summary>
    public class FeelTests
    {
        static readonly SurfaceType[] All = (SurfaceType[])Enum.GetValues(typeof(SurfaceType));

        [Test] public void EverySurfaceFeelsLikeItself()
        {
            var seen = new Dictionary<string, SurfaceType>(); foreach (var s in All) { if (s == SurfaceType.Default) continue; var f = SurfaceFeel.Of(s); string key = $"{f.Strength:0.00} {f.Seconds:0.000} {f.Echoes} {f.Grain:0.000}"; Assert.IsFalse(seen.TryGetValue(key, out var same), $"{s} feels just like {same}"); seen[key] = s; Assert.That(f.Strength, Is.InRange(0.25f, 1.5f), s.ToString()); Assert.That(f.Seconds, Is.InRange(0.010f, 0.130f), s.ToString()); }
        }

        [Test] public void HardIsShortAndSoftIsLong()
        {
            foreach (var hard in new[] { SurfaceType.Stone, SurfaceType.Metal, SurfaceType.Tile, SurfaceType.Glass, SurfaceType.Ice }) foreach (var soft in new[] { SurfaceType.Grass, SurfaceType.Carpet, SurfaceType.Snow, SurfaceType.Sand, SurfaceType.Mud, SurfaceType.Leaves }) { Assert.Less(SurfaceFeel.Of(hard).Seconds, SurfaceFeel.Of(soft).Seconds); Assert.Greater(SurfaceFeel.Of(hard).Strength, SurfaceFeel.Of(soft).Strength); }
        }

        [Test] public void AFasterHandIsHitHarder([ValueSource(nameof(All))] SurfaceType s)
        {
            var h = new HandFeel(); float last = 0f; foreach (float v in new[] { 0f, 1f, 3f, 6f }) { float now = h.Hit(s, v, 0f).strength; Assert.Greater(now, last); Assert.LessOrEqual(now, 0.9f); last = now; }
        }

        [Test] public void MetalRingsAndStoneDoesNot()
        {
            List<float> Taps(SurfaceType s) { var h = new HandFeel(); var got = new List<float> { h.Hit(s, 4f, 0f).strength }; for (float t = 0f; t < 1f; t += 1f / 72f) if (h.Next(s, true, 0f, 1f / 72f, t, out float hard, out _)) got.Add(hard); return got; }
            var metal = Taps(SurfaceType.Metal); Assert.AreEqual(4, metal.Count); for (int i = 1; i < metal.Count; i++) Assert.Less(metal[i], metal[i - 1]); Assert.AreEqual(1, Taps(SurfaceType.Stone).Count); Assert.AreEqual(3, Taps(SurfaceType.Rubber).Count, "rubber bounces");
        }

        [Test] public void SlidingScratchesButNeverFloods([ValueSource(nameof(All))] SurfaceType s, [Values(60f, 72f, 90f, 120f)] float hz)
        {
            int Ticks(float speed) { var h = new HandFeel(); int n = 0; for (int i = 0; i < hz * 2; i++) if (h.Next(s, true, speed, 1f / hz, i / hz, out float hard, out float time)) { n++; Assert.LessOrEqual(hard, 0.45f); Assert.LessOrEqual(time, 0.02f); } return n; }
            Assert.AreEqual(0, Ticks(0f), "a resting hand feels nothing"); Assert.LessOrEqual(Ticks(12f), 61); if (SurfaceFeel.Of(s).Grain > 0f) Assert.Greater(Ticks(2f), 2); else Assert.AreEqual(0, Ticks(2f), "perfectly smooth");
        }

        [Test] public void BarkIsRougherThanIce()
        {
            int Ticks(SurfaceType s) { var h = new HandFeel(); int n = 0; for (int i = 0; i < 144; i++) if (h.Next(s, true, 1f, 1f / 72f, i / 72f, out _, out _)) n++; return n; } Assert.Greater(Ticks(SurfaceType.Bark), Ticks(SurfaceType.Ice) * 6);
        }
    }
}
