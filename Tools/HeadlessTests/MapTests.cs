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
        internal sealed class Map
        {
            public MeshWorld World = new MeshWorld(); public List<(string kind, Vector3 at, string tag)> Marks = new List<(string, Vector3, string)>();
            public readonly List<(Vector3 a, Vector3 b, Vector3 c, SurfaceType s)> Tris = new List<(Vector3, Vector3, Vector3, SurfaceType)>();
            public IEnumerable<Vector3> Of(string kind) => Marks.Where(m => m.kind == kind).Select(m => m.at);
        }
        static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "../../../Maps");
        static readonly Dictionary<string, Lazy<Map>> Cache = Names().ToDictionary(n => n, n => new Lazy<Map>(() => Load(n)));
        public static IEnumerable<string> Names() => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.col.gz").Select(f => Path.GetFileName(f).Split('.')[0]).OrderBy(n => n) : Enumerable.Empty<string>();

        internal static Map Of(string name) => Cache[name].Value;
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

        /// <summary>Drops a marble every quarter of a metre over the whole map. Every one of them has to land on something.</summary>
        [TestCaseSource(nameof(Names))] public void TheGroundHasNoHoles(string name)
        {
            var m = Cache[name].Value; Vector3 lo = m.World.Min, hi = m.World.Max; var holes = new List<Vector3>(); var spots = m.Of("spawn").Concat(m.Of("entry")).ToList(); const float Step = 0.25f; var solid = new HashSet<(int, int)>(); int nx = Mathf.CeilToInt((hi.x - lo.x) / Step), nz = Mathf.CeilToInt((hi.z - lo.z) / Step);
            var open = new System.Collections.Concurrent.ConcurrentBag<(int, int)>(); System.Threading.Tasks.Parallel.For(0, nx, x => { for (int z = 0; z < nz; z++) if (!m.World.Sweep(new Vector3(lo.x + (x + 0.37f) * Step, hi.y + 1f, lo.z + (z + 0.41f) * Step), 0.02f, Vector3.down, hi.y - lo.y + 2f, out _)) open.Add((x, z)); });
            var gaps = new HashSet<(int, int)>(open); // what is open all the way to the edge lies outside; only what is surrounded by ground is a hole
            var queue = new Queue<(int, int)>(gaps.Where(g => g.Item1 == 0 || g.Item2 == 0 || g.Item1 == nx - 1 || g.Item2 == nz - 1)); foreach (var g in queue) gaps.Remove(g); while (queue.Count > 0) { var (x, z) = queue.Dequeue(); foreach (var n in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }) if (gaps.Remove(n)) queue.Enqueue(n); }
            foreach (var (x, z) in gaps) holes.Add(new Vector3(lo.x + (x + 0.37f) * Step, 0f, lo.z + (z + 0.41f) * Step)); TestContext.Progress.WriteLine($"MEASURE {name}: {nx * nz} marbles, {holes.Count} fell through"); Assert.IsEmpty(holes, $"{holes.Count} marbles fell through, the first at {string.Join(" ", holes.OrderBy(h => h.x).Take(6))}");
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
            foreach (var k in m.Marks.Where(k => k.kind is "spawn" or "entry" or "computer" or "crown" or "secret" or "stand" or "gate" or "fuse" or "checkpoint" or "board" or "exit" or "way" or "drill" or "runpad" or "runboard" or "machine" or "instrument" or "arcadeboard" or "toyshelf"))   // the coach proves that the bells can be rung { float best = float.MaxValue; for (int i = 0; i < pts.Count; i++) if (ok[i]) best = Mathf.Min(best, (pts[i] - k.at).magnitude); if (best > 2.3f) bad.Add($"{k.kind} {k.tag} at {k.at}: nearest reachable spot is {best:0.0} m away"); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        // ---- the timed runs ----------------------------------------------------------------------------------------

        static readonly Vector3 PlazaAt = new Vector3(220f, 0f, 0f);
        /// <summary>Pegs in a wall. Too small to stand on, but good enough to climb: where the body hangs when a hand is on each of them.</summary>
        static IEnumerable<Vector3> Pegs(Map m)
        {
            var tops = new Dictionary<(int, int, int), (Vector3 at, float area)>(); foreach (var t in m.Tris) { Vector3 n = Vector3.Cross(t.b - t.a, t.c - t.a); float area = n.magnitude * 0.5f; if (area < 0.008f || area > 0.07f || n.y / (2f * area) < 0.95f) continue; Vector3 c = (Vector3.Min(t.a, Vector3.Min(t.b, t.c)) + Vector3.Max(t.a, Vector3.Max(t.b, t.c))) * 0.5f; var k = (Mathf.RoundToInt(c.x * 25f), Mathf.RoundToInt(c.y * 25f), Mathf.RoundToInt(c.z * 25f)); tops[k] = tops.TryGetValue(k, out var had) ? (c, had.area + area) : (c, area); }
            foreach (var (at, area) in tops.Values) { if (area < 0.03f || area > 0.13f) continue; foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) if (m.World.Sweep(at + Vector3.down * 0.05f + d * 0.4f, 0.02f, -d, 0.75f, out var wall) && !m.World.Sweep(at + d * 0.42f + Vector3.down * 0.4f, 0.15f, Vector3.up, 0.7f, out _)) { yield return at + d * 0.42f + Vector3.down * 0.35f; break; } }
        }
        public static IEnumerable<string> Runs() { string f = Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Larpilla/Resources/Courses.json"); return File.Exists(f) ? Larpilla.Training.CourseBook.Parse(File.ReadAllText(f)).All.Select(c => c.id) : Enumerable.Empty<string>(); }
        /// <summary>
        /// Looks for the quickest way from the pad through every ring, over places where one can stand and jumps a decent player can make.
        /// Bronze has to be a little more generous than that, and gold a little harder. The long rope is the only thing it does not know.
        /// </summary>
        [TestCaseSource(nameof(Runs))] public void EveryRunCanBeRunAndItsMedalsAreFair(string id)
        {
            var c = Larpilla.Training.CourseBook.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Larpilla/Resources/Courses.json"))).Find(id); var m = Cache["Plaza"].Value; var pts = Reach["Plaza"].Value.pts.Concat(Pegs(m)).ToList(); const float G = 4f, Speed = 5.4f; var beds = m.Marks.Where(k => k.kind == "trampoline").Select(k => k.at).ToList(); var grid = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < pts.Count; i++) { var k = (Mathf.FloorToInt(pts[i].x / G), Mathf.FloorToInt(pts[i].z / G)); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); }
            var line = m.Marks.First(k => k.kind == "zipline"); Vector3 lineEnd = new Vector3(6.0f, 4.6f, 20.6f); var rings = c.rings.Select(r => r - PlazaAt).ToArray(); int at = Enumerable.Range(0, pts.Count).OrderBy(i => (pts[i] - (c.start - PlazaAt)).sqrMagnitude).First(); float total = 0f; var legs = new List<string>();
            for (int r = 0; r < rings.Length; r++)
            {
                Vector3 goal = rings[r]; bool In(Vector3 p) => (p + Vector3.up * 0.55f - goal).magnitude < 1.25f || new Vector2(p.x - goal.x, p.z - goal.z).magnitude < 1.0f && goal.y - p.y > 0f && goal.y - p.y < 2.5f; // the head passes through it, standing or at the top of a jump
                Vector3 a = line.at + Vector3.down * 0.9f, b = lineEnd + Vector3.down * 0.9f, d = b - a; float onLine = Mathf.Clamp01(Vector3.Dot(goal - a, d) / d.sqrMagnitude); if ((a + d * onLine - goal).magnitude < 1.0f) { float ride = (pts[at] - a).magnitude / Speed + 0.8f + d.magnitude / 9f; total += ride; at = Enumerable.Range(0, pts.Count).OrderBy(i => (pts[i] - lineEnd).sqrMagnitude + (pts[i].y > 1f ? 100f : 0f)).First(); legs.Add($"{ride:0.0} on the line"); continue; }
                var spring = m.Marks.Where(k => k.kind == "trampoline" && new Vector2(k.at.x - goal.x, k.at.z - goal.z).magnitude < 0.8f && goal.y - k.at.y > 1.5f).Select(k => (Vector3?)k.at).FirstOrDefault(); if (spring is Vector3 bed) { float hop = (pts[at] - bed).magnitude / Speed + 1.7f; total += hop; at = Enumerable.Range(0, pts.Count).OrderBy(i => (pts[i] - bed).sqrMagnitude).First(); legs.Add($"{hop:0.0} off the trampoline"); continue; }
                var came = new Dictionary<int, int>(); var cost = new Dictionary<int, float> { [at] = 0f }; var open = new PriorityQueue<int, float>(); open.Enqueue(at, 0f); var shut = new HashSet<int>(); int end = -1; float straight = (goal - pts[at]).magnitude;
                while (open.TryDequeue(out int i, out _))
                {
                    if (!shut.Add(i)) continue; if (In(pts[i])) { end = i; break; } if (shut.Count > 16000) break; int cx = Mathf.FloorToInt(pts[i].x / G), cz = Mathf.FloorToInt(pts[i].z / G);
                    for (int x = cx - 1; x <= cx + 1; x++) for (int z = cz - 1; z <= cz + 1; z++) if (grid.TryGetValue((x, z), out var l)) foreach (int j in l) { if (shut.Contains(j) || (pts[j] - goal).magnitude > straight + 16f) continue; Vector3 s = pts[j] - pts[i]; float flat = new Vector2(s.x, s.z).magnitude, t = cost[i] + Mathf.Max(flat / Speed, s.y < -1f ? Mathf.Sqrt(-s.y / 4.9f) : 0f) + (s.y > 0.3f ? 0.35f + s.y * 0.35f : 0.02f); if (cost.TryGetValue(j, out float had) && had <= t) continue; if (!CanJump(m.World, pts[i], pts[j])) continue; cost[j] = t; came[j] = i; open.Enqueue(j, t + (goal - pts[j]).magnitude / 9f); }
                    foreach (var bd in beds)
                    {   // on to a trampoline, two bounces, and off to anything within three metres
                        if (new Vector2(pts[i].x - bd.x, pts[i].z - bd.z).magnitude > 4f || pts[i].y - bd.y < -0.6f) continue; int bx = Mathf.FloorToInt(bd.x / G), bz = Mathf.FloorToInt(bd.z / G); float to = cost[i] + (pts[i] - bd).magnitude / Speed + 1.7f;
                        for (int x = bx - 1; x <= bx + 1; x++) for (int z = bz - 1; z <= bz + 1; z++) if (grid.TryGetValue((x, z), out var l)) foreach (int j in l) { Vector3 s = pts[j] - bd; float flat = new Vector2(s.x, s.z).magnitude; if (shut.Contains(j) || s.y < 0.6f || s.y > 2.7f || flat > 3f) continue; float t = to + flat / Speed; if (cost.TryGetValue(j, out float had) && had <= t) continue; Vector3 from = bd + Vector3.up * 3.3f, d_ = pts[j] + Vector3.up * 0.45f - from; if (m.World.Sweep(from, 0.14f, d_.normalized, d_.magnitude, out _)) continue; cost[j] = t; came[j] = i; open.Enqueue(j, t + (goal - pts[j]).magnitude / 9f); }
                    }
                }
                if (Environment.GetEnvironmentVariable("LARP_WAY") == id && end >= 0) { var way = new List<string>(); for (int q = end; came.ContainsKey(q); q = came[q]) way.Add($"({-pts[q].x:0.0},{-pts[q].z:0.0},{pts[q].y:0.0})"); way.Reverse(); TestContext.Progress.WriteLine($"MEASURE   to ring {r + 1}: {string.Join(" ", way)}"); }
                Assert.AreNotEqual(-1, end, $"{c.name}: no way to ring {r + 1} at {goal} from {pts[at]}"); total += cost[end]; legs.Add(cost[end].ToString("0.0")); at = end;
            }
            TestContext.Progress.WriteLine($"MEASURE {c.name}: {total:0.0} s for a decent player ({string.Join(", ", legs)}), {c.Length:0} m; gold {c.gold:0}, silver {c.silver:0}, bronze {c.bronze:0}"); Assert.Less(total, c.bronze * 0.95f, "bronze is out of reach"); Assert.Greater(total, c.gold * 0.70f, "gold is a present");
        }
    }
}
