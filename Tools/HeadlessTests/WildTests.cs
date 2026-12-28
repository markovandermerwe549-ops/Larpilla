using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Locomotion;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>
    /// Somebody with a headset on goes mad: arms thrown about as fast as arms go, leaning, ducking, walking about their room, with
    /// tracking noise and lost frames. On the real shapes of every map. Nobody may be thrown further than their own arms threw them,
    /// and neither head nor hands may ever be inside anything.
    /// </summary>
    public sealed class WildTests
    {
        public static IEnumerable<string> Names() => MapTests.Names();
        /// <summary>One arm: strokes from point to point, slow at both ends, like arms do it.</summary>
        sealed class Arm
        {
            readonly System.Random rng; readonly float side; Vector3 from, to; float t = 1f, time = 1f; public Vector3 At; public Arm(System.Random r, float s) { rng = r; side = s; from = to = At = new Vector3(s * 0.25f, -0.35f, 0.3f); }
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            public Vector3 Tick(float dt) { t += dt / time; if (t >= 1f) { t = 0f; from = At; to = rng.NextDouble() < 0.55 ? new Vector3(side * R(0.1f, 0.6f), R(-1.0f, -0.55f), R(-0.4f, 0.6f)) : new Vector3(side * R(-0.1f, 0.8f), R(-0.6f, 0.6f), R(-0.3f, 0.8f)); time = Mathf.Max((to - from).magnitude * 1.875f / R(1.2f, 6.5f), 0.05f); } float k = t * t * t * (10f + t * (6f * t - 15f)); return At = Vector3.LerpUnclamped(from, to, k); }
        }

        [TestCaseSource(nameof(Names))] public void NobodyIsThrownOrPushedThroughAnything(string name)
        {
            var m = MapTests.Of(name); var spots = m.Of("spawn").Concat(m.Of("entry")).Concat(m.Of("drill")).ToList(); var worst = new System.Collections.Concurrent.ConcurrentBag<(float value, string what)>(); int steps = 0, inside = 0, handIn = 0, through = 0, thrown = 0; var firsts = new System.Collections.Concurrent.ConcurrentQueue<string>();
            System.Threading.Tasks.Parallel.For(0, int.Parse(Environment.GetEnvironmentVariable("LARP_WILD") ?? "24"), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, seed =>
            {
                var rng = new System.Random(seed * 77 + 5); var w = m.World; var s = new ArmLocomotionSolver(w, new LocomotionTuning()); var l = new Arm(rng, -1f); var r = new Arm(rng, 1f); Vector3 head = new Vector3(0f, 1.5f, 0f), lean = Vector3.zero, leanTo = Vector3.zero; Vector3 spot = spots[seed % spots.Count]; LocomotionInput In(float n) { Vector3 N() => new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * n; Vector3 h = head + lean; return new LocomotionInput { Head = h + N() * 0.5f, LeftHand = h + l.At + N(), RightHand = h + r.At + N() }; }
                s.Teleport(spot + Vector3.up * 0.6f, Quaternion.Euler(0f, rng.Next(360), 0f), In(0f)); float hz = seed % 3 == 0 ? 120f : seed % 3 == 1 ? 90f : 72f; var recent = new Queue<(float t, Vector3 l, Vector3 r, Vector3 h)>(); float now = 0f; Vector3 lastSafe = spot; float before = 0f;
                for (int i = 0; i < 40 * hz; i++)
                {
                    float dt = 1f / hz; if (rng.NextDouble() < 0.01) dt *= rng.Next(2, 6); now += dt; if (rng.NextDouble() < dt * 1.2) leanTo = new Vector3((float)rng.NextDouble() * 0.6f - 0.3f, (float)rng.NextDouble() * 0.7f - 0.55f, (float)rng.NextDouble() * 0.6f - 0.3f); lean = Vector3.MoveTowards(lean, leanTo, dt * 1.1f); l.Tick(dt); r.Tick(dt); if (rng.NextDouble() < dt * 0.6) s.Turn(rng.Next(2) == 0 ? 45f : -45f);
                    var input = In(0.0015f); recent.Enqueue((now, input.LeftHand, input.RightHand, input.Head)); while (recent.Count > 2 && now - recent.Peek().t > 0.16f) recent.Dequeue(); Vector3 was = s.HeadPosition; s.Step(input, dt); System.Threading.Interlocked.Increment(ref steps); Vector3 p = s.HeadPosition;
                    if (Environment.GetEnvironmentVariable("LARP_STEP") is string q_ && q_.Split(':') is var qq && qq[0] == name && int.Parse(qq[1]) == seed && i >= int.Parse(qq[2]) - 9 && i <= int.Parse(qq[2]) + 1) TestContext.Progress.WriteLine($"MEASURE    {i}: dt {dt * 1000f:0} v {s.Velocity} |{s.Velocity.magnitude:0.00}| moved {(p - was) / dt} L {(s.Left.Touching ? s.Left.Surface + " " + s.Left.Normal + " gap " + s.Left.gap.magnitude.ToString("0.000") : "-")} R {(s.Right.Touching ? s.Right.Surface + " " + s.Right.Normal + " gap " + s.Right.gap.magnitude.ToString("0.000") : "-")} body {(s.BodyGrounded ? s.BodySurface.ToString() : "-")} hit {s.BodyImpact:0.0}");
                    // how fast did the arms (and the head they hang on) really go lately?
                    float arms = 0f; (float t, Vector3 l, Vector3 r, Vector3 h)? last = null; foreach (var q in recent) { if (last is var (pt, pl, pr, ph)) { float d = Mathf.Max(q.t - pt, 1e-3f); arms = Mathf.Max(arms, Mathf.Max((q.l - pl).magnitude, (q.r - pr).magnitude) / d); } last = q; }
                    float speed = s.Velocity.magnitude, most = Mathf.Max(before * 1.12f + 9.81f * dt * 1.05f, Mathf.Min(arms * 1.12f, 7f)) + 0.35f; if (s.AnyHandTouching && speed > most) { System.Threading.Interlocked.Increment(ref thrown); worst.Add((speed - most, "thrown")); if (firsts.Count < 6) firsts.Enqueue($"thrown at {p} seed {seed} step {i}: {before:0.00} -> {speed:0.00} with arms at {arms:0.00}"); } before = speed;
                    Vector3 c = p; if (w.Depenetrate(ref c, 0.105f)) { System.Threading.Interlocked.Increment(ref inside); if (firsts.Count < 6) firsts.Enqueue($"head inside at {p} seed {seed} step {i}, by {(c - p).magnitude:0.000}"); }
                    foreach (var h in new[] { s.Left, s.Right }) { c = h.Position; if (w.Depenetrate(ref c, 0.043f)) { System.Threading.Interlocked.Increment(ref handIn); if (firsts.Count < 6) firsts.Enqueue($"hand inside at {h.Position} seed {seed} step {i}, by {(c - h.Position).magnitude:0.000}"); } Vector3 arm = h.Position - p; if (arm.magnitude > 0.3f && w.Sweep(p, 0.004f, arm.normalized, arm.magnitude - 0.06f, out _)) { System.Threading.Interlocked.Increment(ref through); } }
                    Assert.IsFalse(float.IsNaN(p.x + p.y + p.z)); if (p.y < w.Min.y - 2f) { if (firsts.Count < 6) firsts.Enqueue($"fell out near {lastSafe} seed {seed}"); System.Threading.Interlocked.Increment(ref inside); break; } if (s.BodyGrounded) lastSafe = p;
                }
            });
            TestContext.Progress.WriteLine($"MEASURE {name}: {steps} steps, head inside {inside}, hand inside {handIn}, arm through something {through}, thrown {thrown} (worst {(worst.Count > 0 ? worst.Max(x => x.value) : 0f):0.00} m/s too fast)"); foreach (var f in firsts) TestContext.Progress.WriteLine("MEASURE   " + f);
            Assert.AreEqual(0, inside, "the head was inside something"); Assert.AreEqual(0, handIn, "a hand was inside something"); Assert.AreEqual(0, thrown, "thrown by nothing");
        }
    }
}
