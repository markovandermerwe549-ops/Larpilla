using System; using System.Collections.Generic; using System.Linq; using Larpilla.Locomotion; using Larpilla.Pets; using NUnit.Framework; using UnityEngine;
namespace Larpilla.Tests
{
    /// <summary>Pets follow robots that sprint, jump and climb about the real maps, and rest now and then.</summary>
    public sealed class PetWalkTests
    {
        public static IEnumerable<string> Names() => MapTests.Names().Where(n => n != "Grid");
        [TestCaseSource(nameof(Names))] public void PetsKeepUpAndNeverGetLost(string name)
        {
            var m = MapTests.Of(name); var spots = m.Of("spawn").Concat(m.Of("entry")).ToList(); var gaits = new[] { "frog", "cat", "crab", "ghost", "mini", "slime", "dog", "bubble", "penguin" }; var lines = new System.Collections.Concurrent.ConcurrentDictionary<int, string>(); int rests = 0, there = 0, seen = 0, inside = 0; float ride = 0f, all = 0f, worst = 0f, quick = 0f; int leaps = 0; var gate = new object(); var moods = new int[16]; var bad = new System.Collections.Concurrent.ConcurrentQueue<string>();
            System.Threading.Tasks.Parallel.For(0, 18, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, seed =>
            {
                var kind = PetKinds.All.First(k => k.Key == gaits[seed % gaits.Length]); var rng = new System.Random(seed + 40); var w = m.World; var s = new ArmLocomotionSolver(w, new LocomotionTuning()); var d = new DesktopHandSimulator(w); Vector3 start = spots[seed % spots.Count]; var h = new Vector3(0, 1.55f, 0); s.Teleport(start + Vector3.up * .3f, Quaternion.identity, new LocomotionInput { Head = h, LeftHand = h, RightHand = h });
                var pet = new PetBrain(kind, w, seed); float pitch = 0; bool sprint = true; Vector2 mv = new Vector2(0, 1); const float hz = 72f; float resting = 0f; Vector3 was = start; int r0 = 0, t0 = 0, s0 = 0, in0 = 0; float ride0 = 0f, far0 = 0f, quick0 = 0f; var mood0 = new int[16]; PetOwner Who() { Vector3 fw = s.Yaw * Vector3.forward; float yaw = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg; return new PetOwner { Head = s.HeadPosition, Pace = s.Velocity, Yaw = yaw, Back = s.HeadPosition + s.Yaw * new Vector3(0f, -0.16f, -0.17f) }; } pet.Jump(Who());
                for (int i = 0; i < 90 * hz; i++)
                {
                    bool rest = i / (int)hz % 18 >= 11; if (i % 36 == 0 && !rest) { if (rng.NextDouble() < .45) s.Turn(rng.Next(-70, 70)); pitch = rng.NextDouble() < .35 ? .6f : 0f; sprint = rng.NextDouble() < .7; mv = rng.NextDouble() < .9 ? new Vector2(0, 1) : new Vector2(rng.Next(-1, 2), -1); }
                    var look = new Vector3(0, rest ? 0f : pitch, Mathf.Sqrt(1 - pitch * pitch)); s.Step(d.Tick(new DesktopIntent { Move = rest ? Vector2.zero : mv, Sprint = sprint, Jump = !rest && i % 90 < 8 && rng.NextDouble() < .8, Look = look, AimDistance = 2f }, s, 1 / hz), 1 / hz); var o = Who(); pet.Step(1 / hz, o); Vector3 p = pet.At; mood0[(int)pet.Mood]++;
                    Assert.IsFalse(float.IsNaN(p.x + p.y + p.z)); Assert.Greater(p.y, w.Min.y - 1f, $"{kind.Name} fell out"); if (pet.Mood == PetMood.Ride) ride0 += 1 / hz; else if (pet.Mood != PetMood.Leap) { far0 = Mathf.Max(far0, new Vector2(p.x - o.Head.x, p.z - o.Head.z).magnitude); quick0 = Mathf.Max(quick0, i > 0 ? (p - was).magnitude * hz : 0f); Vector3 c = p + Vector3.up * (kind.Radius + 0.01f); if (w.Depenetrate(ref c, kind.Radius - 0.012f)) { in0++; if (bad.Count < 6) bad.Enqueue($"{kind.Name} inside something at {p} by {(c - p - Vector3.up * (kind.Radius + 0.01f)).magnitude:0.000} ({pet.Mood})"); } } was = p;
                    bool low = w.Sweep(o.Head, 0.08f, Vector3.down, 0.85f, out _); resting = rest && low && o.Pace.magnitude < 0.5f ? resting + 1 / hz : 0f; if (resting > 3.0f && resting < 3.0f + 1.5f / hz) { r0++; Vector3 to = new Vector3(p.x - o.Head.x, 0f, p.z - o.Head.z); bool near = pet.Mood != PetMood.Ride && pet.Mood != PetMood.Leap && to.magnitude < 2.3f; if (near) t0++; else if (bad.Count < 6) bad.Enqueue($"{kind.Name} not there after 3 s of rest: {pet.Mood}, {to.magnitude:0.0} m away, owner at {o.Head}"); if (near && Vector3.Dot(to.normalized, s.Yaw * Vector3.forward) > 0.2f) s0++; }
                }
                lock (gate) { rests += r0; there += t0; seen += s0; ride += ride0; all += 90f; worst = Mathf.Max(worst, far0); quick = Mathf.Max(quick, quick0); leaps += pet.Leaps; inside += in0; for (int i = 0; i < 16; i++) moods[i] += mood0[i]; }
            });
            TestContext.Progress.WriteLine($"MEASURE pets on {name}: {rests} rests, there {there}, in view {seen}; on the back {ride / all * 100f:0}% of the time, {leaps / (all / 60f):0.0} leaps a minute, at most {worst:0.0} m away, fastest {quick:0.0} m/s, inside something {inside}"); TestContext.Progress.WriteLine("MEASURE    " + string.Join(", ", moods.Select((n, i) => (n, (PetMood)i)).Where(x => x.n > 0).Select(x => x.Item2 + " " + (x.n / 72) + " s"))); foreach (var b in bad) TestContext.Progress.WriteLine("MEASURE    " + b);
            Assert.GreaterOrEqual(there, rests * 0.95f, "pets that are not there"); Assert.GreaterOrEqual(seen, rests * 0.85f, "pets out of sight"); Assert.LessOrEqual(inside, 4, "a corner may be brushed for a moment, not more"); Assert.Less(quick, 14f, "moved in a jerk; falling off a roof makes 11");
        }
    }
}
