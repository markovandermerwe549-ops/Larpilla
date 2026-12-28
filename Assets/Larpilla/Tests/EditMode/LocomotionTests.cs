using System;
using Larpilla.Locomotion;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Drives the shipping solver with scripted arms. Heights and speeds are what a player would feel.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class LocomotionTests
    {
        const float Eye = 1.55f;
        static readonly float[] Rates = { 60f, 72f, 90f, 120f };

        static MeshWorld Ground(SurfaceType s = SurfaceType.Grass) { var w = new MeshWorld(); w.AddBox(new Vector3(0, -0.5f, 0), new Vector3(200, 1, 200), s); return w; }

        static LocomotionInput Arms(Vector3 l, Vector3 r) { var h = new Vector3(0, Eye, 0); return new LocomotionInput { Head = h, LeftHand = h + l, RightHand = h + r }; }
        static LocomotionInput Both(float y, float z = 0.1f, float x = 0.25f) => Arms(new Vector3(-x, y, z), new Vector3(x, y, z));

        static ArmLocomotionSolver Spawn(ILocomotionWorld w, Vector3 head, LocomotionInput pose, Action<LocomotionTuning> tune = null)
        {
            var t = new LocomotionTuning(); tune?.Invoke(t);
            var s = new ArmLocomotionSolver(w, t); s.Teleport(head, Quaternion.identity, pose); return s;
        }

        static void Run(ArmLocomotionSolver s, float seconds, float hz, Func<float, LocomotionInput> pose, Action<float> each = null)
        {
            int n = Mathf.RoundToInt(seconds * hz);
            for (int i = 1; i <= n; i++) { float t = i / hz; s.Step(pose(t), 1f / hz); each?.Invoke(t); }
        }

        static float Rest(ArmLocomotionSolver s, float hz, float handY = -0.62f) { Run(s, 1f, hz, _ => Both(handY)); return s.HeadPosition.y; }

        static float StandingJump(float hz, float push = 0.45f, float time = 0.11f, float hitchAt = -1f)
        {
            var s = Spawn(Ground(), new Vector3(0, 0.6f, 0), Both(-0.40f));
            float floor = Rest(s, hz, -0.40f), top = 0f;
            Func<float, LocomotionInput> pose = t => Both(Mathf.Lerp(-0.40f, -0.40f - push, t / time));
            for (float t = 0f; t < 1.2f;)
            {
                float dt = 1f / hz;
                if (hitchAt >= 0f && t >= hitchAt) { dt = 0.08f; hitchAt = -1f; }
                t += dt; s.Step(pose(t), dt); top = Mathf.Max(top, s.HeadPosition.y - floor);
            }
            return top;
        }

        [Test] public void RestingOnTheGroundDoesNotDrift([ValueSource(nameof(Rates))] float hz)
        {
            var s = Spawn(Ground(), new Vector3(0, 1f, 0), Both(-0.62f));
            Rest(s, hz);
            Vector3 a = s.HeadPosition;
            Run(s, 5f, hz, _ => Both(-0.62f));
            Assert.Less((s.HeadPosition - a).magnitude, 0.002f);
            Assert.AreEqual(0f, s.Velocity.magnitude, 0.01f);
        }

        [Test] public void ControllerNoiseNeverLaunches([ValueSource(nameof(Rates))] float hz)
        {
            var rng = new System.Random(5);
            Vector3 N() => new Vector3((float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f) * 0.005f;
            var s = Spawn(Ground(), new Vector3(0, 0.8f, 0), Both(-0.70f));
            Rest(s, hz, -0.70f);
            Vector3 a = s.HeadPosition; float worst = 0f, fastest = 0f;
            Run(s, 8f, hz, _ => { var p = Both(-0.70f); p.LeftHand += N(); p.RightHand += N(); return p; }, _ => { worst = Mathf.Max(worst, (s.HeadPosition - a).magnitude); fastest = Mathf.Max(fastest, s.Velocity.magnitude); });
            Assert.Less(worst, 0.05f, "drift"); Assert.Less(fastest, 0.45f, "speed");
        }

        [Test] public void JumpHeightIsTheSameAtEveryFrameRate()
        {
            float reference = StandingJump(90f);
            Assert.That(reference, Is.InRange(1.0f, 2.2f), "a two-handed jump should clear a person");
            foreach (float hz in Rates) Assert.AreEqual(reference, StandingJump(hz), reference * 0.06f, hz + " Hz");
        }

        [Test] public void ADroppedFrameDoesNotRuinAJump([Values(0f, 0.03f, 0.06f, 0.2f)] float at) => Assert.AreEqual(StandingJump(72f), StandingJump(72f, hitchAt: at), 0.12f);

        [Test] public void HarderPushesJumpHigher()
        {
            float soft = StandingJump(90f, 0.45f, 0.22f), firm = StandingJump(90f, 0.45f, 0.14f), hard = StandingJump(90f, 0.45f, 0.10f);
            Assert.Less(soft, firm); Assert.Less(firm, hard);
        }

        [Test] public void LaunchSpeedIsCapped([Values(0.03f, 0.05f, 0.08f)] float time)
        {
            var s = Spawn(Ground(), new Vector3(0, 0.6f, 0), Both(-0.40f)); Rest(s, 90f, -0.40f); float top = 0f;
            Run(s, 0.6f, 90f, t => Both(Mathf.Lerp(-0.40f, -0.98f, t / time)), _ => top = Mathf.Max(top, s.Velocity.magnitude));
            Assert.LessOrEqual(top, s.Tuning.maxLaunchSpeed + 0.01f);
        }

        [Test] public void OneHandAndTwoHandsBothJump()
        {
            float Jump(bool two)
            {
                LocomotionInput P(float y) => two ? Both(y) : Arms(new Vector3(-0.25f, -0.2f, 0.3f), new Vector3(0.15f, y, 0.1f));
                var s = Spawn(Ground(), new Vector3(0, 0.6f, 0), P(-0.40f)); Run(s, 1f, 90f, _ => P(-0.40f)); float b = s.HeadPosition.y, top = 0f;
                Run(s, 1f, 90f, t => P(Mathf.Lerp(-0.40f, -0.85f, t / 0.11f)), _ => top = Mathf.Max(top, s.HeadPosition.y - b)); return top;
            }
            Assert.Greater(Jump(false), 0.8f); Assert.AreEqual(Jump(true), Jump(false), 0.25f);
        }

        [Test] public void KnuckleRunReachesSpeedAndStaysLevel([ValueSource(nameof(Rates))] float hz)
        {
            var w = Ground(); var s = Spawn(w, new Vector3(0, 0.8f, 0), Both(-0.42f)); var d = new DesktopHandSimulator(w); float hi = 0f, lo = 9f; Vector3 at4 = default;
            var go = new DesktopIntent { Move = new Vector2(0, 1), Sprint = true, Look = Vector3.forward, AimDistance = 5f };
            for (int i = 0; i < 7 * hz; i++) { s.Step(d.Tick(go, s, 1f / hz), 1f / hz); if (i > 3 * hz) { hi = Mathf.Max(hi, s.HeadPosition.y); lo = Mathf.Min(lo, s.HeadPosition.y); } if (i == (int)(4 * hz)) at4 = s.HeadPosition; }
            float speed = (s.HeadPosition - at4).magnitude / 3f;
            Assert.That(speed, Is.InRange(4.5f, 8.5f), "sprint speed"); Assert.Less(hi - lo, 0.40f, "bobbing"); Assert.Less(Mathf.Abs(s.HeadPosition.x), 1.0f, "veer");
        }

        [Test] public void WallsBounceARunningJump()
        {
            var w = Ground(); w.AddBox(new Vector3(0, 4, 6.5f), new Vector3(20, 8, 1), SurfaceType.Bark);
            var s = Spawn(w, new Vector3(0, 1.6f, 4.0f), Both(-0.1f, 0.62f)); s.Velocity = new Vector3(0, 2.5f, 5f); float touched = -1f;
            Run(s, 1.0f, 90f, t => { if (touched < 0f && s.AnyHandTouching) touched = t; float k = touched < 0f ? 0f : Mathf.Clamp01((t - touched) / 0.12f); return Both(Mathf.Lerp(-0.1f, -0.45f, k), Mathf.Lerp(0.55f, 0.95f, k)); });
            Assert.Greater(touched, 0f); Assert.Less(s.HeadPosition.z, 4.2f, "should fly back off the wall");
        }

        [Test] public void TrunksCanBeClimbedByHugging([Values(0.18f, 0.25f, 0.32f, 0.40f)] float radius, [Values(60f, 72f, 90f, 120f)] float hz)
        {
            var w = Ground(); w.AddCylinder(new Vector3(0, 0, 1), radius, 14f, SurfaceType.Bark, 20); var s = Spawn(w, new Vector3(0, 0.7f, 1 - radius - 0.30f), Both(-0.42f, 0.2f)); var d = new DesktopHandSimulator(w); float top = 0f;
            var up = new DesktopIntent { Move = new Vector2(0, 1), Look = new Vector3(0, 0.6f, 0.8f), AimDistance = 0.4f };
            for (int i = 0; i < 8 * hz; i++) { s.Step(d.Tick(up, s, 1f / hz), 1f / hz); top = Mathf.Max(top, s.HeadPosition.y); }
            Assert.Greater(top, 5f, "metres climbed in eight seconds");
        }

        [Test] public void SingleFlatWallsCannotBeClimbedForever()
        {
            var w = Ground(); w.AddBox(new Vector3(0, 10, 1.5f), new Vector3(20, 20, 1), SurfaceType.Plaster); var s = Spawn(w, new Vector3(0, 0.7f, 0.6f), Both(0.2f, 0.4f)); float top = 0f;
            Run(s, 6f, 90f, t => { float p = t / 0.45f % 1f; return Both(p < 0.6f ? Mathf.Lerp(0.35f, -0.35f, p / 0.6f) : Mathf.Lerp(-0.35f, 0.35f, (p - 0.6f) / 0.4f), p < 0.6f ? 0.50f : 0.25f); }, _ => top = Mathf.Max(top, s.HeadPosition.y));
            Assert.Less(top, 3.5f, "climbing needs two surfaces, a hold, or skill");
        }

        [Test] public void IceKeepsSpeedAndGrassStopsIt()
        {
            float Left(SurfaceType g) { var s = Spawn(Ground(g), new Vector3(0, 0.56f, 0), Both(-0.1f)); Run(s, 0.5f, 90f, _ => Both(-0.1f)); s.Velocity = new Vector3(0, 0, 5f); Run(s, 1.5f, 90f, _ => Both(-0.1f)); return s.Velocity.magnitude; }
            Assert.Greater(Left(SurfaceType.Ice), 4.4f); Assert.Less(Left(SurfaceType.Grass), 0.1f);
        }

        [Test] public void HandsSlideOnIceAndHoldOnBark()
        {
            float Pushed(SurfaceType g) { var s = Spawn(Ground(g), new Vector3(0, 0.75f, 0), Both(-0.75f, 0.4f)); Run(s, 0.6f, 90f, _ => Both(-0.75f, 0.4f)); Run(s, 0.15f, 90f, t => Both(-0.75f, Mathf.Lerp(0.4f, -0.3f, t / 0.15f))); return s.HeadPosition.z; }
            Assert.Greater(Pushed(SurfaceType.Bark), 0.55f); Assert.Less(Pushed(SurfaceType.Ice), 0.25f);
        }

        [Test] public void TrampolinesReturnHeight()
        {
            var w = Ground(SurfaceType.Rubber); var s = Spawn(w, new Vector3(0, 4f, 0), Both(0.2f)); float after = 0f; bool hit = false;
            Run(s, 2f, 90f, _ => Both(0.2f), _ => { if (s.BodyImpact > 2f) hit = true; if (hit) after = Mathf.Max(after, s.HeadPosition.y); }); Assert.Greater(after, 1.3f);
        }

        [Test] public void NothingEscapesAClutteredRoom([NUnit.Framework.Range(1, 12)] int seed)
        {
            var rng = new System.Random(seed); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var w = new MeshWorld(); w.AddBox(new Vector3(0, 3, 0), new Vector3(9, 6, 9), SurfaceType.Concrete, inward: true); w.AddBox(new Vector3(1.4f, 1, 0.5f), new Vector3(1, 2, 3), SurfaceType.Wood); w.AddBox(new Vector3(-2, 2.2f, -1), new Vector3(3, 0.12f, 3), SurfaceType.Metal); w.AddCylinder(new Vector3(-1, 0, 2.4f), 0.35f, 6f, SurfaceType.Bark);
            var s = Spawn(w, new Vector3(0, 1.2f, -3), Both(-0.4f)); Vector3 l = new Vector3(-.3f, -.4f, .2f), r = new Vector3(.3f, -.4f, .2f), tl = l, tr = r; float hz = seed % 2 == 0 ? 72f : 90f;
            Vector3 Pick() => new Vector3(R(-.8f, .8f), R(-1f, .7f), R(-.7f, .9f));
            for (int i = 0; i < 40 * hz; i++)
            {
                if (i % 14 == 0) tl = Pick(); if (i % 11 == 0) tr = Pick(); if (i % 200 == 0) s.Turn(R(-90, 90));
                l = Vector3.MoveTowards(l, tl, 7f / hz); r = Vector3.MoveTowards(r, tr, 7f / hz); s.Step(Arms(l, r), 1f / hz); Vector3 h = s.HeadPosition;
                Assert.IsFalse(float.IsNaN(h.x + h.y + h.z)); Assert.That(h.x, Is.InRange(-4.5f, 4.5f)); Assert.That(h.y, Is.InRange(0f, 6f)); Assert.That(h.z, Is.InRange(-4.5f, 4.5f));
                foreach (Vector3 p in new[] { s.Left.Position, s.Right.Position }) { Assert.That(p.x, Is.InRange(-4.5f, 4.5f)); Assert.That(p.y, Is.InRange(0f, 6f)); Assert.That(p.z, Is.InRange(-4.5f, 4.5f)); }
                if (i % 9 == 0) { Assert.Greater(w.Clearance(h), s.Tuning.headRadius * 0.9f, "head in geometry"); Assert.Greater(w.Clearance(s.Left.Position), 0.03f, "left hand in geometry"); Assert.Greater(w.Clearance(s.Right.Position), 0.03f, "right hand in geometry"); }
                Assert.LessOrEqual(s.Velocity.magnitude, s.Tuning.terminalSpeed);
            }
        }

        [Test] public void AHandBehindAWallComesBackAndNeverSticks()
        {
            var w = Ground(); w.AddBox(new Vector3(0, 1, 1), new Vector3(4, 2, 0.1f), SurfaceType.Wood); var s = Spawn(w, new Vector3(0, 0.7f, 0.5f), Both(-0.3f, 0.2f)); Run(s, 1f, 90f, _ => Both(-0.3f, 0.2f));
            Run(s, 0.5f, 90f, t => Arms(new Vector3(-.2f, -.3f, .2f), new Vector3(.2f, 0f, Mathf.Lerp(.2f, .9f, t * 3f)))); Assert.Less(s.Right.Position.z, 0.96f, "hand stays on this side");
            Run(s, 1f, 90f, t => Both(-0.3f, 0.2f)); Assert.Less((s.Right.Position - s.Right.Target).magnitude, 0.01f, "hand returned"); Assert.IsFalse(s.Right.Touching && s.Right.Position.y > 0.2f);
        }

        [Test] public void MovingPlatformsCarryAHeldPlayer()
        {
            var w = new MeshWorld(); w.AddBox(new Vector3(0, -6f, 0), new Vector3(50, 1, 50), SurfaceType.Dirt); int id = w.AddMovingBox(new Vector3(0, 0, 0), new Vector3(3, 0.4f, 3), SurfaceType.Wood); var s = Spawn(w, new Vector3(0, 0.95f, 0), Both(-0.75f)); Run(s, 0.6f, 90f, _ => Both(-0.75f)); float x0 = s.HeadPosition.x;
            Run(s, 2f, 90f, _ => Both(-0.75f), t => w.BodyOffsets[id] = new Vector3(1.5f * t, 0, 0)); Assert.AreEqual(3f, s.HeadPosition.x - x0, 0.25f);
        }

        [Test] public void TurningKeepsTheHeadInPlace()
        {
            var s = Spawn(Ground(), new Vector3(3, 0.8f, 2), Both(-0.5f)); Rest(s, 90f); Vector3 a = s.HeadPosition; for (int i = 0; i < 8; i++) { s.Turn(45f); s.Step(Both(-0.62f), 1f / 90f); } Assert.Less((s.HeadPosition - a).magnitude, 0.03f);
        }

        // ---- what used to throw people about -----------------------------------------------------------------------

        [Test] public void TurningWithAHandAtAWallThrowsNobody([Values(-90f, -45f, 45f, 90f)] float turn, [ValueSource(nameof(Rates))] float hz)
        {
            var w = Ground(); w.AddBox(new Vector3(0.80f, 1, 0), new Vector3(0.4f, 2, 8), SurfaceType.Wood); w.AddBox(new Vector3(-0.80f, 1, 0), new Vector3(0.4f, 2, 8), SurfaceType.Wood); var pose = Arms(new Vector3(-.1f, -.2f, .75f), new Vector3(.1f, -.2f, .75f)); var s = Spawn(w, new Vector3(0, 0.6f, 0), pose); Run(s, 0.5f, hz, _ => pose);
            s.Turn(turn); float fastest = 0f; Run(s, 0.7f, hz, _ => pose, _ => fastest = Mathf.Max(fastest, new Vector2(s.Velocity.x, s.Velocity.z).magnitude)); Assert.Less(fastest, 0.5f, "thrown off the wall"); Assert.Less((s.Right.Target - s.Right.Position).magnitude, 0.03f, "the body made room"); Assert.Less((s.Left.Target - s.Left.Position).magnitude, 0.03f);
        }

        [Test] public void WhatWasPressedUnderALowRoofIsNotStoredUp([ValueSource(nameof(Rates))] float hz)
        {
            var w = Ground(SurfaceType.Bark); w.AddBox(new Vector3(0, 1f, -2f), new Vector3(4, 0.2f, 4f), SurfaceType.Wood); var s = Spawn(w, new Vector3(0, 0.72f, -0.5f), Both(-0.60f)); Run(s, 0.4f, hz, _ => Both(-0.62f)); Run(s, 0.3f, hz, t => Both(Mathf.Lerp(-0.62f, -1.0f, t / 0.3f)));
            Assert.Less(s.HeadPosition.y, 0.80f, "the roof holds"); float fastest = 0f; Run(s, 0.9f, hz, t => Both(-1.0f, 0.1f - 0.9f * t), _ => fastest = Mathf.Max(fastest, s.Velocity.y)); Assert.Greater(s.HeadPosition.z, 0.1f, "out from under it"); Assert.Less(fastest, 0.6f, "shot up like a cork"); Assert.Greater(s.HeadPosition.y, 0.86f, "but up it comes");
        }

        [Test] public void ALandingIsOverWhenItIsOver([ValueSource(nameof(Rates))] float hz)
        {
            var s = Spawn(Ground(SurfaceType.Bark), new Vector3(0, 2.4f, 0), Both(-0.30f)); float since = -1f, worst = 0f; Run(s, 1.2f, hz, t => Both(since < 0f ? -0.30f : Mathf.Lerp(-0.30f, -0.47f, since / 0.03f)), t => { if (since >= 0f) since += 1f / hz; else if (s.BodyImpact > 3f) since = 0f; if (since > 0f) worst = Mathf.Min(worst, s.Velocity.y); }); Assert.Greater(since, 0f, "never landed"); Assert.Greater(worst, -0.35f, "fell a second time");
        }

        [Test] public void AHugHoldsWhileTurning([ValueSource(nameof(Rates))] float hz)
        {
            var w = Ground(); w.AddCylinder(new Vector3(0, 0, 0.5f), 0.2f, 4f, SurfaceType.Bark); LocomotionInput Hug(float y, float x = .17f) => Arms(new Vector3(-x, y, .52f), new Vector3(x, y, .52f)); var s = Spawn(w, new Vector3(0, 0.6f, 0), Hug(.3f, .4f)); Run(s, 0.3f, hz, _ => Hug(.3f, .4f)); Run(s, 0.1f, hz, t => Hug(.3f, Mathf.Lerp(.4f, .17f, t / 0.1f))); Run(s, 0.25f, hz, t => Hug(.3f - 1.6f * t)); Assert.Greater(s.HeadPosition.y, 0.85f, "up the trunk");
            Vector3 l = s.Left.Position, r = s.Right.Position, at = s.HeadPosition; int held = 0, all = 0; Run(s, 0.4f, hz, _ => Hug(-.1f), _ => { all++; if (s.Left.Touching && s.Right.Touching) held++; s.Turn(90f / hz); }); Assert.AreEqual(all, held, "let go"); Assert.Less((s.Left.Position - l).magnitude, 0.01f); Assert.Less((s.Right.Position - r).magnitude, 0.01f); Assert.AreEqual(at.y, s.HeadPosition.y, 0.03f, "slid");
        }

        [Test] public void TheSolverDoesNotAllocate()
        {
            var w = Ground(); var s = Spawn(w, new Vector3(0, 0.8f, 0), Both(-0.5f)); Rest(s, 90f); var p = Both(-0.6f); for (int i = 0; i < 500; i++) s.Step(p, 1f / 90f); long a = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 500; i++) s.Step(p, 1f / 90f); long used = GC.GetAllocatedBytesForCurrentThread() - a; Assert.AreEqual(0L, used);
        }
    }
}
