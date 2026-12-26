using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Larpilla.Locomotion;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>
    /// Plays the real maps without an editor. Collision comes straight from the art pipeline, movement from the shipping solver.
    /// </summary>
    [Parallelizable(ParallelScope.All)]
    public class MapTests
    {
        sealed class Map
        {
            public MeshWorld World = new MeshWorld(); public List<(string kind, Vector3 at, string tag)> Marks = new List<(string, Vector3, string)>();
            public readonly List<(Vector3 a, Vector3 b, Vector3 c, SurfaceType s)> Tris = new List<(Vector3, Vector3, Vector3, SurfaceType)>();
            public IEnumerable<Vector3> Of(string kind) => Marks.Where(m => m.kind == kind).Select(m => m.at);
        }
        static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "../../../Maps");
        static readonly Dictionary<string, Lazy<Map>> Cache = Names().ToDictionary(n => n, n => new Lazy<Map>(() => Load(n)));
        public static IEnumerable<string> Names() => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.col.gz").Select(f => Path.GetFileName(f).Split('.')[0]).OrderBy(n => n) : Enumerable.Empty<string>();

        static Map Load(string name)
        {
            var m = new Map(); using var g = new GZipStream(File.OpenRead(Path.Combine(Dir, name + ".col.gz")), CompressionMode.Decompress); using var ms = new MemoryStream(); g.CopyTo(ms); var b = ms.ToArray(); int n = BitConverter.ToInt32(b, 0); Vector3 V(int o) => new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8));
            for (int i = 0; i < n; i++) { int o = 4 + i * 36; var s = (SurfaceType)b[4 + n * 36 + i]; m.Tris.Add((V(o), V(o + 12), V(o + 24), s)); m.World.AddTriangle(V(o), V(o + 12), V(o + 24), s); }
            m.World.Build(); foreach (var l in File.ReadAllLines(Path.Combine(Dir, name + ".marks.csv"))) { var c = l.Split(','); m.Marks.Add((c[0], new Vector3(float.Parse(c[1]), float.Parse(c[2]), float.Parse(c[3])), c[4])); } return m;
        }

        [TestCaseSource(nameof(Names))] public void SpawnsAreSafe(string name)
        {
            var m = Cache[name].Value; var spots = m.Of("spawn").Concat(m.Of("entry")).ToList(); Assert.IsNotEmpty(spots);
            foreach (var p in spots) { var h = new Vector3(0, 1.55f, 0); var pose = new LocomotionInput { Head = h, LeftHand = h + new Vector3(-.25f, -.3f, .2f), RightHand = h + new Vector3(.25f, -.3f, .2f) }; var s = new ArmLocomotionSolver(m.World, new LocomotionTuning()); s.Teleport(p + Vector3.up * .3f, Quaternion.identity, pose); for (int i = 0; i < 72 * 3; i++) s.Step(pose, 1f / 72f); Assert.Less((s.HeadPosition - p).magnitude, 1.6f, $"spawn at {p} ended at {s.HeadPosition}"); Assert.Less(s.Velocity.magnitude, .1f, $"spawn at {p} never settles"); }
        }

        /// <summary>Restless players sprint, jump, climb and turn at random for a while. Nobody may leave the map or get wedged.</summary>
        [Test] public void ExplorersNeverFallOutOrGetStuck([ValueSource(nameof(Names))] string name, [NUnit.Framework.Range(1, 6)] int seed)
        {
            var m = Cache[name].Value; var rng = new System.Random(seed); var spots = m.Of("spawn").Concat(m.Of("entry")).ToList(); var w = m.World; var s = new ArmLocomotionSolver(w, new LocomotionTuning()); var d = new DesktopHandSimulator(w); Vector3 start = spots[seed % spots.Count]; var h = new Vector3(0, 1.55f, 0); s.Teleport(start + Vector3.up * .3f, Quaternion.identity, new LocomotionInput { Head = h, LeftHand = h, RightHand = h });
            float top = start.y, far = 0f; Vector3 mark = start; int still = 0, worst = 0; float pitch = 0; bool sprint = true; Vector2 mv = new Vector2(0, 1); const float hz = 72f; int steps = (int)(90 * hz);
            for (int i = 0; i < steps; i++)
            {
                if (i % 36 == 0) { if (rng.NextDouble() < .45) s.Turn(rng.Next(-70, 70)); pitch = rng.NextDouble() < .35 ? .6f : 0f; sprint = rng.NextDouble() < .7; mv = rng.NextDouble() < .9 ? new Vector2(0, 1) : new Vector2(rng.Next(-1, 2), -1); }
                var look = new Vector3(0, pitch, Mathf.Sqrt(1 - pitch * pitch)); s.Step(d.Tick(new DesktopIntent { Move = mv, Sprint = sprint, Jump = i % 90 < 8 && rng.NextDouble() < .8, Look = look, AimDistance = 2f }, s, 1 / hz), 1 / hz); var p = s.HeadPosition;
                Assert.IsFalse(float.IsNaN(p.x + p.y + p.z)); Assert.Greater(p.y, w.Min.y - 1f, $"fell out near {mark}"); Assert.Less(Mathf.Max(Mathf.Abs(p.x - (w.Min.x + w.Max.x) / 2) - (w.Max.x - w.Min.x) / 2, Mathf.Abs(p.z - (w.Min.z + w.Max.z) / 2) - (w.Max.z - w.Min.z) / 2), 1.5f, $"left the map near {mark}");
                top = Mathf.Max(top, p.y); far = Mathf.Max(far, (p - start).magnitude); if (i % 72 == 0) { if ((p - mark).magnitude < .25f) still++; else still = 0; worst = Math.Max(worst, still); mark = p; }
            }
            TestContext.Progress.WriteLine($"MEASURE {name} explorer {seed}: climbed to {top - start.y:0.0} m, ranged {far:0} m, longest standstill {worst} s"); Assert.Less(worst, 12, $"stuck near {mark}"); Assert.Greater(far, 6f);
        }

        // ---- reachability ------------------------------------------------------------------------------------------

        const float Cell = .8f;
        static List<Vector3> Standable(Map m)
        {
            var seen = new HashSet<(int, int, int)>(); var list = new List<Vector3>();
            foreach (var t in m.Tris)
            {
                Vector3 n = Vector3.Cross(t.b - t.a, t.c - t.a); float area = n.magnitude * .5f; if (area < 1e-5f || n.y / (2f * area) < .62f) continue; int k = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((t.b - t.a).magnitude, Mathf.Max((t.c - t.a).magnitude, (t.c - t.b).magnitude)) / (Cell * .7f)), 1, 160);
                for (int i = 0; i <= k; i++) for (int j = 0; j <= k - i; j++) { float u = (i + .33f) / (k + 1f), v = (j + .33f) / (k + 1f); if (u + v > 1f) continue; var p = t.a + (t.b - t.a) * u + (t.c - t.a) * v; if (!seen.Add((Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / .5f), Mathf.FloorToInt(p.z / Cell)))) continue; var body = p + Vector3.up * .24f; if (m.World.Sweep(body, .15f, Vector3.up, .30f, out _)) continue; list.Add(p); }
            }
            return list;
        }

        /// <summary>Can a decent player get from a to b? Range shrinks with height, and the arc must be clear.</summary>
        static bool CanJump(MeshWorld w, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float up = d.y, flat = new Vector2(d.x, d.z).magnitude; float range = up > 0 ? Mathf.Lerp(4.4f, 1.3f, up / 1.75f) : 4.4f + Mathf.Min(-up, 5f) * .45f; if (up > 1.75f || flat > range || up < -14f) return false;
            Vector3 p = a + Vector3.up * .45f, e = b + Vector3.up * .45f; float arc = Mathf.Max(0f, up) * .35f + flat * .16f; Vector3 prev = p; for (int i = 1; i <= 6; i++) { float t = i / 6f; Vector3 q = Vector3.Lerp(p, e, t) + Vector3.up * (arc * 4f * t * (1f - t)); Vector3 s = q - prev; float l = s.magnitude; if (l > 1e-4f && w.Sweep(prev, .14f, s / l, l, out _)) return false; prev = q; } return true;
        }

        static readonly Dictionary<string, Lazy<(List<Vector3> pts, bool[] ok)>> Reach = Names().ToDictionary(n => n, n => new Lazy<(List<Vector3>, bool[])>(() => Flood(Cache[n].Value)));
        static (List<Vector3>, bool[]) Flood(Map m)
        {
            var pts = Standable(m); var grid = new Dictionary<(int, int), List<int>>(); const float G = 5f; for (int i = 0; i < pts.Count; i++) { var c = (Mathf.FloorToInt(pts[i].x / G), Mathf.FloorToInt(pts[i].z / G)); if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>(); l.Add(i); }
            var ok = new bool[pts.Count]; var q = new Queue<int>(); foreach (var s in m.Of("spawn").Concat(m.Of("entry"))) { int best = Enumerable.Range(0, pts.Count).OrderBy(i => (pts[i] - s).sqrMagnitude).First(); if (!ok[best]) { ok[best] = true; q.Enqueue(best); } }
            while (q.Count > 0) { int i = q.Dequeue(); int cx = Mathf.FloorToInt(pts[i].x / G), cz = Mathf.FloorToInt(pts[i].z / G); for (int x = cx - 2; x <= cx + 2; x++) for (int z = cz - 2; z <= cz + 2; z++) if (grid.TryGetValue((x, z), out var l)) foreach (int j in l) if (!ok[j] && CanJump(m.World, pts[i], pts[j])) { ok[j] = true; q.Enqueue(j); } } return (pts, ok);
        }

        [TestCaseSource(nameof(Names))] public void EverythingWorthReachingCanBeReached(string name)
        {
            var m = Cache[name].Value; var (pts, ok) = Reach[name].Value; int n = ok.Count(b => b); float top = pts.Where((p, i) => ok[i]).Max(p => p.y); if (Environment.GetEnvironmentVariable("LARP_REACH") is string dump) File.WriteAllLines(Path.Combine(dump, name + ".reach.csv"), pts.Select((p, i) => FormattableString.Invariant($"{p.x:0.00},{p.y:0.00},{p.z:0.00},{(ok[i] ? 1 : 0)}"))); TestContext.Progress.WriteLine($"MEASURE {name}: {n} of {pts.Count} standable spots reachable ({100f * n / pts.Count:0}%), highest {top:0.0} m"); var bad = new List<string>();
            foreach (var k in m.Marks.Where(k => k.kind is "spawn" or "entry" or "computer" or "crown" or "secret" or "stand" or "gate" or "fuse" or "checkpoint" or "board" or "exit" or "way")) { float best = float.MaxValue; for (int i = 0; i < pts.Count; i++) if (ok[i]) best = Mathf.Min(best, (pts[i] - k.at).magnitude); if (best > 2.3f) bad.Add($"{k.kind} {k.tag} at {k.at}: nearest reachable spot is {best:0.0} m away"); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
