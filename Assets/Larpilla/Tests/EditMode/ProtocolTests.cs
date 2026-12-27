using System;
using Larpilla.Locomotion;
using Larpilla.Protocol;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class ProtocolTests
    {
        static RigSnapshot Roundtrip(RigSnapshot s) { Span<byte> b = stackalloc byte[RigSnapshot.Size]; s.Write(b); Assert.IsTrue(RigSnapshot.TryRead(b, out var r)); return r; }

        [Test] public void SnapshotsSurvivePacking()
        {
            var rng = new System.Random(2); float R(float m) => ((float)rng.NextDouble() * 2f - 1f) * m; Vector3 V(float m) => new Vector3(R(m), R(m), R(m)); Quaternion Q() => new Quaternion(R(1), R(1), R(1), R(1)).normalized;
            for (int i = 0; i < 4000; i++)
            {
                var h = V(300); var s = new RigSnapshot { Time = i * .05f, Head = h, Velocity = V(9), HeadRotation = Q(), LeftRotation = Q(), RightRotation = Q(), Left = h + V(.7f), Right = h + V(.7f), Voice = .5f, Face = Expression.Angry, LeftTouching = i % 2 == 0, Teleported = i % 7 == 0, LeftFingers = new FingerPose { Index = 1, Grip = .4f } }; var r = Roundtrip(s);
                Assert.AreEqual(s.Time, r.Time); Assert.Less((s.Head - r.Head).magnitude, .002f); Assert.Less((s.Left - r.Left).magnitude, .004f); Assert.Less(Quaternion.Angle(s.HeadRotation, r.HeadRotation), .3f); Assert.Less(Quaternion.Angle(s.LeftRotation, r.LeftRotation), .6f); Assert.Less((s.Velocity - r.Velocity).magnitude, .06f); Assert.AreEqual(s.LeftTouching, r.LeftTouching); Assert.AreEqual(s.Teleported, r.Teleported); Assert.AreEqual(Expression.Angry, r.Face); Assert.AreEqual(1f, r.LeftFingers.Index);
            }
        }

        [Test] public void GarbageNeverThrowsAndShortDataIsRefused()
        {
            var rng = new System.Random(3); var b = new byte[RigSnapshot.Size];
            for (int i = 0; i < 5000; i++) { rng.NextBytes(b); if (RigSnapshot.TryRead(b, out var s)) { Assert.IsFalse(float.IsNaN(s.Head.magnitude)); Assert.AreEqual(1f, Mathf.Sqrt(Quaternion.Dot(s.HeadRotation, s.HeadRotation)), .01f); } }
            Assert.IsFalse(RigSnapshot.TryRead(new byte[12], out _));
        }

        static Vector3 Path(float t) => new Vector3(Mathf.Sin(t * 1.7f) * 4f, 1f + Mathf.Abs(Mathf.Sin(t * 3f)), t * 3f);
        static RigSnapshot On(float t) { var p = Path(t); return new RigSnapshot { Time = t, Head = p, Left = p + Vector3.left * .3f, Right = p + Vector3.right * .3f, Velocity = (Path(t + .002f) - Path(t - .002f)) * 250f, HeadRotation = Quaternion.identity, LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity }; }

        [TestCase(0.02f, 0.00f, 0f, 0.10f)] [TestCase(0.08f, 0.03f, 0.03f, 0.22f)] [TestCase(0.12f, 0.06f, 0.10f, 0.45f)]
        public void RemoteMovementStaysSmooth(float latency, float jitter, float loss, float allowed)
        {
            var rng = new System.Random(7); var b = new SnapshotBuffer(); var queue = new System.Collections.Generic.SortedList<float, RigSnapshot>(); float next = 0f, worst = 0f, worstStep = 0f; Vector3 prev = default; bool had = false;
            for (float now = 0f; now < 30f; now += 1f / 72f)
            {
                while (next <= now) { if (rng.NextDouble() >= loss) queue[next + latency + (float)rng.NextDouble() * jitter + next * 1e-6f] = Roundtrip(On(next)); next += 1f / 24f; }
                while (queue.Count > 0 && queue.Keys[0] <= now) { b.Add(queue.Values[0], queue.Keys[0]); queue.RemoveAt(0); }
                if (!b.Sample(now, 1f / 72f, out var p)) continue;
                if (now > 4f) { worst = Mathf.Max(worst, (p.Head - Path(p.Time)).magnitude); if (had) worstStep = Mathf.Max(worstStep, (p.Head - prev).magnitude * 72f); }
                prev = p.Head; had = true;
            }
            Assert.Less(worst, allowed, "distance from the true path"); Assert.Less(worstStep, 16f, "apparent speed, true maximum is about 8"); Assert.Less(b.Delay, 0.36f);
        }

        [Test] public void LostPlayersEaseToAStop() { var b = new SnapshotBuffer(); for (int i = 0; i < 40; i++) b.Add(On(i / 24f), i / 24f); b.Sample(1.7f, .01f, out var a); b.Sample(3f, .01f, out var p); b.Sample(9f, .01f, out var q); Assert.AreEqual(0f, (p.Head - q.Head).magnitude, 1e-4f); Assert.Less((p.Head - Path(39 / 24f)).magnitude, 1.2f); }

        [Test] public void TeleportsDoNotSmearAcrossTheMap() { var b = new SnapshotBuffer(); for (int i = 0; i < 20; i++) b.Add(On(i / 24f), i / 24f); var s = On(20 / 24f); s.Head += Vector3.right * 90f; s.Teleported = true; b.Add(s, 20 / 24f); b.Sample(20 / 24f, .01f, out var p); Assert.Greater(p.Head.x, 80f); }

        [Test] public void HonestPlayersAreNeverFlagged([Values(1, 2, 3, 4)] int seed)
        {
            // The real solver at full sprint, with jumps, turns, chaser speed and a bursty connection.
            var rng = new System.Random(seed); var w = new MeshWorld(); w.AddBox(new Vector3(0, -.5f, 0), new Vector3(400, 1, 400), SurfaceType.Grass); for (int i = 0; i < 30; i++) w.AddBox(new Vector3(rng.Next(-40, 40), 1, rng.Next(-40, 40)), new Vector3(3, 2 + rng.Next(5), 3), SurfaceType.Wood);
            var t = new LocomotionTuning(); t.maxLaunchSpeed *= 1.14f; var s = new ArmLocomotionSolver(w, t); var d = new DesktopHandSimulator(w); var h = new Vector3(0, 1.55f, 0); s.Teleport(new Vector3(0, 9, 0), Quaternion.identity, new LocomotionInput { Head = h, LeftHand = h, RightHand = h }); var v = new MovementValidator(); float now = 0f, sent = 0f, hold = 0f; var late = new System.Collections.Generic.Queue<RigSnapshot>();
            for (int i = 0; i < 72 * 60; i++)
            {
                now += 1f / 72f; if (rng.Next(90) == 0) s.Turn(rng.Next(-120, 120)); var pose = d.Tick(new DesktopIntent { Move = new Vector2(0, 1), Sprint = true, Jump = i / 50 % 3 == 0, Look = Vector3.forward, AimDistance = 5 }, s, 1f / 72f); s.Step(pose, 1f / 72f);
                if (now - sent < 1f / 24f) continue; sent = now; if (rng.Next(200) == 0) hold = now + .5f; late.Enqueue(Roundtrip(new RigSnapshot { Time = now, Head = s.HeadPosition, Left = s.Left.Position, Right = s.Right.Position, Velocity = s.Velocity, HeadRotation = Quaternion.identity, LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity }));
                if (now < hold) continue; while (late.Count > 0) { var x = late.Dequeue(); Assert.AreEqual(Violation.None, v.Check(x, now), $"at {now:0.0}s, speed {x.Velocity.magnitude:0.0}"); }
            }
        }

        [TestCase(18f, true)] [TestCase(30f, true)] [TestCase(9f, false)]
        public void SpeedHacksAreCaught(float speed, bool caught) { var v = new MovementValidator(); for (int i = 0; i < 24 * 15; i++) { float t = i / 24f; var p = new Vector3(t * speed - 60f, 1, 0); v.Check(new RigSnapshot { Time = t, Head = p, Left = p, Right = p }, t); } Assert.AreEqual(caught, v.ShouldRemove); }

        [Test] public void TeleportingAndLongArmsAreCaught()
        {
            var v = new MovementValidator(); var p = new Vector3(0, 1, 0); v.Check(new RigSnapshot { Time = 0, Head = p, Left = p, Right = p }, 0); p.x = 40; Assert.AreEqual(Violation.Teleport, v.Check(new RigSnapshot { Time = .05f, Head = p, Left = p, Right = p }, .05f)); Assert.AreEqual(Violation.Reach, v.Check(new RigSnapshot { Time = .1f, Head = p, Left = p + Vector3.right * 3f, Right = p }, .1f));
            v.ExpectTeleport(); p.x = -40; Assert.AreEqual(Violation.None, v.Check(new RigSnapshot { Time = .15f, Head = p, Left = p, Right = p, Teleported = true }, .15f), "the host asked for this one");
        }

        [Test] public void TagsNeedToBeReachable()
        {
            var a = new RigSnapshot { Head = Vector3.up, Left = new Vector3(.5f, .8f, 0), Right = Vector3.up }; var b = new RigSnapshot { Head = new Vector3(1.1f, 1f, 0) }; Assert.IsTrue(MovementValidator.CanTouch(a, b, .05f)); b.Head.x = 4f; Assert.IsFalse(MovementValidator.CanTouch(a, b, .05f)); Assert.IsFalse(MovementValidator.CanTouch(a, b, 5f), "latency is capped");
        }

        [Test] public void InterestKeepsEveryoneUpdated() { for (float d = 1; d < 200; d += 7) { float r = InterestPolicy.RateFor(Vector3.zero, new Vector3(d, 0, 0)); int n = 0; for (int t = 0; t < 240; t++) if (InterestPolicy.IsDue(t, 3, r)) n++; Assert.AreEqual(r * 10f, n, 12f); } }

        [Test] public void ShotsAreJudgedKindlyButNotBlindly()
        {
            var target = new RigSnapshot { Head = new Vector3(0, 1, 10), HeadRotation = Quaternion.identity }; Vector3 from = new Vector3(0, .8f, 0); bool Hit(Vector3 aim, bool head, float late = .05f) => ShotCheck.CouldHit(from, (aim - from).normalized, target, head, 70f, late);
            Assert.IsTrue(Hit(target.Head, true)); Assert.IsTrue(Hit(target.Head + Vector3.down * .4f, false)); Assert.IsTrue(Hit(target.Head + Vector3.right * .35f, false), "a hand's breadth is forgiven"); Assert.IsFalse(Hit(target.Head + Vector3.right * .9f, false)); Assert.IsFalse(Hit(target.Head + Vector3.down * .7f, true), "the belly is not the head"); Assert.IsFalse(ShotCheck.CouldHit(from, Vector3.back, target, false, 70f, 0f)); Assert.IsFalse(ShotCheck.CouldHit(from, (target.Head - from).normalized, target, true, 5f, 0f), "out of range");
            target.Velocity = new Vector3(6, 0, 0); Assert.IsTrue(Hit(target.Head + Vector3.left * 1.2f, false, .1f), "where a runner was a moment ago"); Assert.IsFalse(Hit(target.Head + Vector3.left * 4f, false, 5f), "but not where they were long ago");
            var me = new RigSnapshot { Head = Vector3.up, Left = new Vector3(-.3f, .7f, .2f), Right = new Vector3(.3f, .7f, .2f) }; Assert.IsTrue(ShotCheck.Held(me, new Vector3(.3f, .8f, .5f), .05f)); Assert.IsFalse(ShotCheck.Held(me, new Vector3(3f, .8f, .5f), .05f));
        }
    }
}
