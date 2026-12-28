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
    /// Does every exercise in the training yard with arms only: the game's own movement on the yard's real shapes, with hands no faster than a person's.
    /// Whoever builds the yard so that a move no longer works hears it here. LARP_COACH=folder writes down what it did, and the coach in the game shows exactly that.
    /// </summary>
    [Parallelizable(ParallelScope.Children)]
    public class CoachTests
    {
        const float Hz = 72f, Dt = 1f / Hz, HandSpeed = 9f; static readonly Vector3 Eye = new Vector3(0f, 1.55f, 0f);
        static readonly Lazy<(MeshWorld world, Dictionary<string, Vector3> bells)> Yard = new Lazy<(MeshWorld, Dictionary<string, Vector3>)>(Open);
        static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "../../../Maps");
        static (MeshWorld, Dictionary<string, Vector3>) Open()
        {
            using var g = new GZipStream(File.OpenRead(Path.Combine(Dir, "Plaza.col.gz")), CompressionMode.Decompress); using var ms = new MemoryStream(); g.CopyTo(ms); var b = ms.ToArray(); int n = BitConverter.ToInt32(b, 0); Vector3 V(int o) => new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)); var w = new MeshWorld();
            for (int i = 0; i < n; i++) { int o = 4 + i * 36; Vector3 p = V(o), q = V(o + 12), r = V(o + 24); if (Mathf.Min(p.x, Mathf.Min(q.x, r.x)) < 1f && Mathf.Max(p.z, Mathf.Max(q.z, r.z)) > 9f) w.AddTriangle(p, q, r, (SurfaceType)b[4 + n * 36 + i]); } w.Build();
            return (w, File.ReadAllLines(Path.Combine(Dir, "Plaza.marks.csv")).Select(l => l.Split(',')).Where(c => c[0] == "bell").ToDictionary(c => c[4], c => new Vector3(float.Parse(c[1]), float.Parse(c[2]), float.Parse(c[3]))));
        }

        /// <summary>One ape, its arms, and a camera running along.</summary>
        sealed class Actor
        {
            public readonly ArmLocomotionSolver S; public readonly DesktopHandSimulator D; public float T; public bool Rang; public readonly List<(Vector3 head, Vector3 look, Vector3 l, Vector3 r, Vector3 nl, Vector3 nr, int touch)> Film = new List<(Vector3, Vector3, Vector3, Vector3, Vector3, Vector3, int)>();
            Vector3 l = new Vector3(-0.24f, -0.42f, 0.30f), r = new Vector3(0.24f, -0.42f, 0.30f), bell; int tick; public Vector3 Look = Vector3.forward; readonly Vector3 pad; readonly float spring; float ready; public int Bounces;
            public Actor(MeshWorld w, Vector3 bell, Vector3 head, Vector3 facing, Vector3 pad = default, float spring = 0f) { this.bell = bell; this.pad = pad; this.spring = spring; facing.y = 0f; S = new ArmLocomotionSolver(w, new LocomotionTuning()); D = new DesktopHandSimulator(w); S.Teleport(head, Quaternion.LookRotation(facing), Pose()); for (int i = 0; i < 40; i++) Arms(new Vector3(-0.22f, -0.58f, 0.14f), new Vector3(0.22f, -0.58f, 0.14f), false); }
            LocomotionInput Pose() => new LocomotionInput { Head = Eye, LeftHand = Eye + l, RightHand = Eye + r };
            public Vector3 P => S.HeadPosition; public Vector3 V => S.Velocity; public Vector3 Rel(Vector3 world) => Quaternion.Inverse(S.Yaw) * (world - S.HeadPosition);
            public Vector3 Bell => bell + Vector3.down * 0.20f; public Vector3 Knob => bell + Vector3.down * 0.40f;

            void After(bool film)
            {
                if (spring > 0f && T > ready) { Vector3 d = S.TorsoPosition - pad; float vy = S.Velocity.y; if (d.x * d.x + d.z * d.z < 1f && d.y > -0.3f && d.y < 0.42f && vy < -0.8f) { S.Velocity = new Vector3(S.Velocity.x, Mathf.Clamp(-vy * 0.9f + 2.6f, 4.5f, spring), S.Velocity.z); ready = T + 0.35f; Bounces++; } } // see Launcher
                T += Dt; if (!film) return; foreach (Vector3 h in new[] { S.Left.Position, S.Right.Position }) if (!Rang && ((h - Bell).magnitude < 0.20f || (h - Knob).magnitude < 0.13f)) { Rang = true; tick = 0; } // the film must not miss this moment
                if (tick++ % 4 == 0) Snap();
            }
            public void Snap() => Film.Add((S.HeadPosition, S.Yaw * Look, S.Left.Position, S.Right.Position, S.Left.Normal, S.Right.Normal, (S.Left.Touching ? 1 : 0) | (S.Right.Touching ? 2 : 0)));
            /// <summary>Hands go where they are told, from the head, as fast as real ones could.</summary>
            public void Arms(Vector3 left, Vector3 right, bool film = true) { l = Vector3.MoveTowards(l, left, HandSpeed * Dt); r = Vector3.MoveTowards(r, right, HandSpeed * Dt); S.Step(Pose(), Dt); After(film); }
            /// <summary>Hands that hold on to something in the world while the body goes from where it is to where it should be a moment later. A hand sticks where it landed, not where it was meant to.</summary>
            public void Hold(Vector3? left, Vector3? right, Vector3 body, Vector3 restL, Vector3 restR)
            {
                Quaternion q = Quaternion.Inverse(S.Yaw); Vector3 On(Vector3 meant, in HandContact c) => c.Touching && (c.Position - meant).magnitude < 0.40f ? c.Position - c.Normal * 0.003f : meant; Arms(left.HasValue ? q * (On(left.Value, S.Left) - body) : restL, right.HasValue ? q * (On(right.Value, S.Right) - body) : restR);
            }
            /// <summary>The run, the jump and the climb of the game's own test arms.</summary>
            public void Go(Vector2 move, bool sprint = false, bool jump = false, Vector3? look = null, bool reach = false)
            {
                Look = look ?? Vector3.forward; Look = Look.normalized; var i = new DesktopIntent { Move = move, Sprint = sprint, Jump = jump, Look = Look, AimDistance = reach ? Rel(Bell).magnitude : 2f, RightReach = reach }; var p = D.Tick(i, S, Dt); l = p.LeftHand - p.Head; r = p.RightHand - p.Head; S.Step(p, Dt); After(true);
            }
            public void Turn(Vector3 to) { Vector3 a = S.Yaw * Vector3.forward, b = to - P; b.y = 0f; float d = Mathf.DeltaAngle(Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg, Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg); S.Turn(Mathf.Clamp(d, -4f, 4f)); }
            /// <summary>Comes down on both hands and lets the arms take the speed out.</summary>
            public void Land(float floor)
            {
                for (int i = 0; i < 60 && new Vector2(V.x, V.z).magnitude + Mathf.Abs(V.y) > 0.25f; i++) { Vector3 v = V, side = S.Yaw * Vector3.right * 0.22f, spot = P + new Vector3(v.x, 0f, v.z) * 0.07f; spot.y = floor + 0.045f; bool near = P.y - spot.y < 1.0f; Hold(near ? spot - side : (Vector3?)null, near ? spot + side : (Vector3?)null, P + (S.AnyHandTouching ? new Vector3(v.x * 0.80f, Mathf.Clamp((floor + 0.56f - P.y) * 4f, -3f, 0.15f), v.z * 0.80f) : v) * Dt, HangL, HangR); } for (int i = 0; i < 10; i++) Go(Vector2.zero);
            }
            public string Tail(int n) => string.Join(" | ", Film.Skip(Math.Max(0, Film.Count - n)).Select(f => $"{f.head.x:0.00} {f.head.y:0.00} hand {f.l.x:0.00} {f.l.y:0.00} {f.touch}"));
            /// <summary>Both hands flat on the ground until nothing moves.</summary>
            public void Stop(int frames) { for (int i = 0; i < frames; i++) Arms(new Vector3(-0.22f, -0.66f, 0.12f), new Vector3(0.22f, -0.66f, 0.12f)); }
            public void Reach() => Go(Vector2.zero, look: Rel(Bell), reach: true);
        }

        static readonly Vector3 HangL = new Vector3(-0.22f, -0.40f, 0.25f), HangR = new Vector3(0.22f, -0.40f, 0.25f);
        static void Done(Actor a, string name, float most)
        {
                        if (Environment.GetEnvironmentVariable("LARP_TRACE") == name) for (int i = 0; i < a.Film.Count; i += 2) { var f = a.Film[i]; TestContext.Progress.WriteLine($"MEASURE {i / 18f:0.00} head {f.head.x:0.00} {f.head.y:0.00} {f.head.z:0.00} l {f.l.x:0.00} {f.l.y:0.00} {f.l.z:0.00} r {f.r.x:0.00} {f.r.y:0.00} {f.r.z:0.00} {f.touch}"); }
            TestContext.Progress.WriteLine($"MEASURE coach {name}: {(a.Rang ? "rang" : "DID NOT RING")} after {a.T:0.0} s, at {a.P}, highest {a.Film.Max(f => f.head.y):0.0} m"); Assert.IsTrue(a.Rang, $"{name}: never reached the bell. Head at {a.P}, bell at {a.Bell}"); Assert.Less(a.T, most);
            if (Environment.GetEnvironmentVariable("LARP_COACH") is string to) { using var w = new BinaryWriter(File.Create(Path.Combine(to, name.Replace(' ', '_') + ".film"))); w.Write(a.Film.Count); foreach (var f in a.Film) { foreach (var v in new[] { f.head, f.look, f.l, f.r, f.nl, f.nr }) { w.Write(v.x); w.Write(v.y); w.Write(v.z); } w.Write((byte)f.touch); } }
        }
        static (MeshWorld w, Vector3 bell) Set(string name) => (Yard.Value.world, Yard.Value.bells[name]);

        [Test] public void Walk()
        {
            var (w, b) = Set("WALK"); var a = new Actor(w, b, new Vector3(-12.6f, 0.7f, 18.6f), Vector3.left); while (a.T < 9f && (a.P.x > b.x + 0.62f)) { a.Turn(b); a.Go(new Vector2(0f, 1f), look: new Vector3(0f, -0.1f, 1f)); } for (int i = 0; i < 60 && !a.Rang; i++) a.Reach(); for (int i = 0; i < 20; i++) a.Go(Vector2.zero); Done(a, "WALK", 9f);
        }

        /// <summary>Stands still, then one jump, and waits until something holds it again.</summary>
        static void Hop(Actor a, float forward, float floor)
        {
            a.Stop(14); for (int i = 0; i < 10; i++) a.Go(Vector2.zero); float t = a.T; while (a.T < t + 0.20f) a.Go(new Vector2(0f, forward), jump: true);
            while (a.T < t + 1.6f && !(a.T > t + 0.40f && a.V.y <= 0.1f && (a.S.AnyHandTouching || a.S.BodyGrounded))) a.Arms(new Vector3(-0.26f, -0.50f, 0.26f), new Vector3(0.26f, -0.50f, 0.26f)); a.Stop(12); Assert.Greater(a.P.y, floor, $"the jump at {t:0.0} s fell short: head at {a.P}. " + a.Tail(32));
        }

        [Test] public void Jump()
        {
            var (w, b) = Set("JUMP"); var a = new Actor(w, b, new Vector3(-21.6f, 0.7f, 18.6f), Vector3.left); while (a.T < 4f && a.P.x > -22.95f) a.Go(new Vector2(0f, 0.6f)); Hop(a, 0.235f, 0.9f); Hop(a, 0.265f, 1.45f); Hop(a, 0.265f, 2.0f);
            while (a.T < 16f && a.P.x > b.x + 0.95f) a.Go(new Vector2(0f, 0.4f)); for (int i = 0; i < 90 && !a.Rang; i++) a.Reach(); for (int i = 0; i < 20; i++) a.Go(Vector2.zero); Done(a, "JUMP", 16f);
        }

        [Test] public void Climb()
        {
            var (w, b) = Set("CLIMB"); Vector3 post = new Vector3(-28.6f, 0f, 20.95f); var a = new Actor(w, b, post + new Vector3(0.90f, 0.7f, -0.6f), post - (post + new Vector3(0.90f, 0f, -0.6f))); Vector3 up = new Vector3(0f, 0.6f, 0.8f);
            while (a.T < 14f && !(a.P.y > 3.60f && a.V.y > 2f)) { a.Turn(post); a.Go(new Vector2(0f, 1f), look: up); } Vector3 top = post + Vector3.up * 4.60f, away = a.P - post, side = a.S.Yaw * Vector3.left; away.y = 0f; top += away.normalized * 0.05f; // at full speed: one hand round the top and on to it
            Vector3 from = a.S.Left.Position; Vector3[] way = { from + side * 0.24f + Vector3.up * 0.30f, top + side * 0.27f + Vector3.up * 0.20f, top + Vector3.up * 0.16f }; int step = 0;
            for (int i = 0; i < 140 && !a.Rang; i++)
            {
                a.Look = a.Rel(a.Bell).normalized; if (step < 3) { a.Arms(a.Rel(way[step]), new Vector3(0.40f, 0.20f, 0.10f)); if ((a.S.Left.Position - way[step]).magnitude < 0.10f || i > 5 * (step + 1) + 1) step++; continue; }
                bool on = a.S.Left.Touching; Vector3 at = a.P + (on ? new Vector3((post.x + away.x * 0.72f - a.P.x) * 3f, Mathf.Clamp((4.55f - a.P.y) * 6f, -1f, 2.2f), (post.z + away.z * 0.72f - a.P.z) * 3f) : a.V) * Dt; a.Hold(top + Vector3.down * 0.01f, a.P.y > 4.25f ? a.Bell : (Vector3?)null, at, HangL, new Vector3(0.40f, 0.30f, 0.15f));
            }
            Done(a, "CLIMB", 14f);
        }

        [Test] public void Swing()
        {
            var (w, b) = Set("SWING"); const float Z = 23.4f, Top = 4.05f + 0.038f + 0.05f, Below = 0.50f; float Rung(int i) => -26.632f + i * 0.8236f; var a = new Actor(w, b, new Vector3(-27.35f, 3.65f, Z), Vector3.right); const float V = 1.45f; float x = a.P.x; int left = 0, right = 1; bool holdL = false, holdR = false; Vector3 q(int i, float side) => new Vector3(Rung(i), Top - 0.004f, Z + side);
            // up through the gap, and the left hand on to the first rung
            for (int i = 0; i < 20; i++) a.Arms(new Vector3(-0.22f, 0.76f, 0.02f), new Vector3(0.22f, 0.76f, 0.02f)); for (int i = 0; i < 14; i++) a.Arms(a.Rel(q(0, 0.22f) + Vector3.up * 0.12f), new Vector3(0.22f, 0.76f, 0.10f));
            while (a.T < 16f && a.P.x < Rung(11) - 0.05f)
            {   // each hand takes every other rung: it holds on while the body passes underneath, then goes over the next one to the one after that
                x = a.P.x; const float First = 0.80f, Last = -0.42f; float dl = Rung(left) - x, dr = Rung(right) - x; if (dl < Last && left + 2 <= 11) { left += 2; dl = Rung(left) - x; holdL = false; } if (dr < Last && right + 2 <= 11) { right += 2; dr = Rung(right) - x; holdR = false; } holdL |= dl < First; holdR |= dr < First;
                Vector3 body = new Vector3(x + V * Dt, a.P.y + Mathf.Clamp((Top - Below - a.P.y) * 5f, -0.6f, 1.2f) * Dt, a.P.z + (Z - a.P.z) * 0.05f); Vector3 over(float side, float d) { float t = Mathf.Clamp01(Mathf.InverseLerp(Last + 1.647f, First, d)); return new Vector3(x + Mathf.Lerp(Last, First, t), Top + 0.02f + 0.16f * Mathf.Sin(t * Mathf.PI), Z + side); }
a.Hold(holdL ? q(left, 0.22f) : over(0.22f, dl), holdR ? q(right, -0.22f) : over(-0.22f, dr), body, HangL, HangR); if (a.P.y < 2.4f) break;
            }
            bool free = Rung(left) < Rung(right); for (int i = 0; i < 90 && !a.Rang; i++) { a.Look = a.Rel(a.Bell).normalized; Vector3 at = a.P + new Vector3(0.35f, Mathf.Clamp((Top - 0.42f - a.P.y) * 4f, -0.5f, 1f), 0f) * Dt, go = i < 7 ? a.P + new Vector3(0.15f, 0.72f, free ? 0.22f : -0.22f) : a.Knob; a.Hold(free ? go : q(left, 0.22f), free ? q(right, -0.22f) : go, at, HangL, HangR); }
            Done(a, "SWING", 16f);
        }

        [Test] public void Chimney()
        {
            var (w, b) = Set("CHIMNEY"); const float X = -15.6f, Z = 26.35f; var a = new Actor(w, b, new Vector3(X, 0.7f, Z), Vector3.back); Vector3 rightOf = a.S.Yaw * Vector3.right; float side = 1f, clock = -1f, steer = 0f; Vector3 rest = new Vector3(0.30f, 0.10f, 0.18f); Vector3 M(Vector3 v, float s) => new Vector3(v.x * s, v.y, v.z);
            for (int i = 0; i < 14; i++) a.Arms(new Vector3(-0.28f, -0.50f, 0.12f), new Vector3(0.28f, -0.50f, 0.12f)); for (int i = 0; i < 10; i++) a.Arms(new Vector3(-0.42f, -1.0f, 0.02f), new Vector3(0.10f, -1.0f, 0.02f)); // a jump to begin with, a little to the right
            while (a.T < 14f && !a.Rang && a.P.y < 4.5f)
            {   // near a wall: that hand catches it high and shoves down and away. In between: arms ready.
                float at = Vector3.Dot(a.P - new Vector3(X, 0f, Z), rightOf) * side, gap = 0.85f - 0.05f - at; if (clock < 0f && gap < 0.52f) clock = 0f; Vector3 push = rest, other = rest;
                if (clock >= 0f) { clock += Dt; float k = Mathf.Clamp01((clock - 0.03f) / 0.13f); float ahead = Z - a.P.z; if (k <= 0f) steer = Mathf.Clamp(ahead * 0.9f - a.V.z * 0.10f, -0.34f, 0.34f); push = Vector3.Lerp(new Vector3(0.80f - at + 0.04f, 0.28f, 0.05f), new Vector3(0.88f, -0.52f, 0.05f + steer), k); if (clock > 0.17f) { clock = -1f; side = -side; } } a.Arms(M(side > 0f == (clock >= 0f || true) && side > 0f ? other : push, -1f), side > 0f ? push : other); if (a.P.y < 0.3f && a.T > 3f) break;
            }
            for (int i = 0; i < 40 && !a.Rang; i++) a.Arms(M(rest, -1f), a.Rel(a.Bell)); Done(a, "CHIMNEY", 14f);
        }

        [Test] public void WallRun()
        {
            var (w, b) = Set("WALL RUN"); const float Wall = 33.31f; var a = new Actor(w, b, new Vector3(-24.6f, 1.85f, 32.72f), Vector3.right); for (int i = 0; i < 14; i++) a.Go(Vector2.zero); float t0 = a.T; while (a.T < t0 + 0.20f) a.Go(new Vector2(-0.07f, 0.95f), jump: true); float clock = -1f, last = a.T; int pushes = 0; Vector3 from = default;
            while (a.T < 6f && a.P.x < -17.4f && a.P.y > 0.6f && !(a.P.x > -18.9f && a.S.Right.Touching))
            {   // the wall is on the left. The left hand reaches ahead, holds on, and is thrown back and down.
                float gap = Wall - a.P.z - 0.05f; if (clock < 0f && a.V.y < -0.4f && a.T > last + 0.12f && gap < 0.80f && a.P.x < -18.9f) { clock = 0f; pushes++; from = new Vector3(a.P.x + 0.52f, a.P.y + 0.10f, Wall - 0.045f); }
                if (clock < 0f) { a.Arms(new Vector3(-Mathf.Min(gap - 0.04f, 0.60f), 0.10f, 0.40f), HangR); continue; } clock += Dt; bool on = a.S.Left.Touching; if (on) from = a.S.Left.Position; a.Hold(from, null, a.P + (on ? new Vector3(4.4f, 2.3f, -0.10f) : a.V) * Dt, HangL, HangR); if (on && a.P.x - from.x > 0.24f || clock > 0.30f) { clock = -1f; last = a.T; }
            }
            a.Land(1.225f); while (a.T < 9f && !a.Rang && (new Vector2(a.P.x - b.x, a.P.z - b.z)).magnitude > 0.75f) { a.Turn(b); a.Go(new Vector2(0f, 0.6f)); } for (int i = 0; i < 80 && !a.Rang; i++) a.Reach(); Done(a, "WALL RUN", 11f); Assert.Greater(pushes, 0, "that was a jump, not a run along the wall");
        }

        [Test] public void Slide()
        {
            var (w, b) = Set("SLIDE"); var a = new Actor(w, b, new Vector3(-28.6f, 3.65f, 23.6f), Vector3.forward); while (a.T < 4f && a.P.z < 24.75f) a.Go(new Vector2(0f, 0.8f)); while (a.T < 9f && a.P.z < 31.4f && !a.Rang) { a.Look = new Vector3(0f, -0.25f, 1f).normalized; a.Arms(new Vector3(-0.34f, 0.10f, 0.20f), new Vector3(0.34f, 0.10f, 0.20f)); } for (int i = 0; i < 40 && !a.Rang; i++) { a.Look = a.Rel(a.Bell).normalized; a.Arms(new Vector3(-0.30f, 0.05f, 0.25f), Vector3.ClampMagnitude(a.Rel(a.Bell), 1f)); } while (a.T < 12f && !a.Rang) a.Reach(); for (int i = 0; i < 25; i++) a.Go(Vector2.zero); Done(a, "SLIDE", 12f);
        }

        [Test] public void Bounce()
        {
            var (w, b) = Set("BOUNCE"); Vector3 pad = new Vector3(b.x, 0.475f, b.z); var a = new Actor(w, b, pad + new Vector3(0f, 0.3f, -2.15f), Vector3.forward, pad, 8.7f); for (int i = 0; i < 16; i++) a.Go(Vector2.zero); float t0 = a.T; while (a.T < t0 + 0.20f) a.Go(new Vector2(0f, (pad.z - a.P.z) / 7.6f), jump: true);
            while (a.T < 14f && !a.Rang)
            {   // on the way down both hands meet the bed first and stop whatever drifts away from its middle; on the way up they reach for the bell
                float over = a.P.y - pad.y; Vector3 off = a.P - pad; bool land = a.V.y < -1f && over < 2.0f, up = a.V.y > -1f && a.P.y > 3.4f; a.Look = up ? new Vector3(0f, 0.8f, 0.6f) : new Vector3(0f, -0.2f, 1f).normalized; Vector3 open = new Vector3(0.42f, 0.05f, 0.15f);
                if (land) a.Hold(new Vector3(a.P.x - 0.25f, pad.y - 0.02f, a.P.z + 0.1f), new Vector3(a.P.x + 0.25f, pad.y - 0.02f, a.P.z + 0.1f), a.P + (a.S.AnyHandTouching ? new Vector3(-off.x * 3f - a.V.x, a.V.y, -off.z * 3f - a.V.z) : a.V) * Dt, HangL, HangR); else a.Arms(new Vector3(-open.x, open.y, open.z), up ? Vector3.ClampMagnitude(a.Rel(a.Bell), 1f) : open); if (a.P.y < 0.4f || a.Bounces > 6) break;
            }
            for (int i = 0; i < 30; i++) a.Arms(new Vector3(-0.40f, 0.05f, 0.15f), new Vector3(0.40f, 0.05f, 0.15f)); Done(a, "BOUNCE", 12f);
        }

        /// <summary>What was packed for the game has to show every bell being rung, or the coach waves at thin air.</summary>
        [Test] public void ThePackedFilmsRingTheirBells()
        {
            string f = Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Larpilla/Resources/Coach.bytes"); if (!File.Exists(f)) Assert.Ignore("no films"); var d = File.ReadAllBytes(f); int i = 1; float F() { i += 4; return BitConverter.ToSingle(d, i - 4); } Vector3 V(float u) { i += 6; return new Vector3(BitConverter.ToInt16(d, i - 6), BitConverter.ToInt16(d, i - 4), BitConverter.ToInt16(d, i - 2)) * u; } var origin = new Vector3(F(), F(), F()) - new Vector3(220f, 0f, 0f); var bells = Yard.Value.bells; Assert.AreEqual(bells.Count, d[0]);
            for (int film = 0; film < d[0]; film++)
            {
                int l = d[i++]; string name = System.Text.Encoding.ASCII.GetString(d, i, l); i += l + 1; int n = BitConverter.ToUInt16(d, i); i += 2; float near = 9f; Vector3 bell = bells[name];
                for (int k = 0; k < n; k++) { Vector3 head = origin + V(0.002f); i += 3; foreach (Vector3 h in new[] { head + V(0.001f), head + V(0.001f) }) near = Mathf.Min(near, Mathf.Min((h - bell - Vector3.down * 0.20f).magnitude - 0.20f, (h - bell - Vector3.down * 0.40f).magnitude - 0.13f)); i += 7; } Assert.Less(near, 0.03f, name + " misses its bell");
            }
            Assert.AreEqual(d.Length, i);
        }
    }
}
