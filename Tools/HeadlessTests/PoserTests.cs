using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Larpilla.Characters;
using Larpilla.Locomotion;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    public class PoserTests
    {
        static ApePoser New()
        {
            var p = new ApePoser(); var j = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../Maps/ape_bind.json"))).RootElement;
            for (int i = 0; i < (int)ApeBone.Count; i++) { var v = j.GetProperty(((ApeBone)i).ToString()); p.Bind[i] = new Vector3(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle()); } p.Prepare(); return p;
        }
        static readonly (ApeBone a, ApeBone b)[] Rigid = { (ApeBone.Hips, ApeBone.Spine), (ApeBone.Spine, ApeBone.Chest), (ApeBone.Chest, ApeBone.Neck), (ApeBone.Neck, ApeBone.Head), (ApeBone.Chest, ApeBone.Clavicle_L), (ApeBone.Clavicle_R, ApeBone.UpperArm_R), (ApeBone.Hand_L, ApeBone.Index1_L), (ApeBone.Middle1_R, ApeBone.Middle2_R), (ApeBone.Head, ApeBone.Eye_L) };

        static ApeTargets From(ArmLocomotionSolver s, float ground, float grip = .1f)
        {
            Quaternion Hand(Vector3 p, float side) { Vector3 d = p - s.TorsoPosition; d = d.normalized; Vector3 f = Vector3.Lerp(d, s.Yaw * Vector3.forward, .45f).normalized; return Quaternion.LookRotation(f, Vector3.Cross(f, s.Yaw * Vector3.right).normalized); }
            return new ApeTargets { Head = s.HeadPosition, HeadRotation = s.Yaw, Left = s.Left.Position, Right = s.Right.Position, LeftRotation = Hand(s.Left.Position, -1), RightRotation = Hand(s.Right.Position, 1), Velocity = s.Velocity, LeftIndex = grip, RightIndex = grip, LeftGrip = grip, RightGrip = grip, LeftThumb = grip, RightThumb = grip, Ground = ground, LookAt = s.HeadPosition + s.Yaw * new Vector3(0, 0, 4) };
        }

        [Test] public void BodyHoldsTogetherWhileRunningAndJumping([Values(72f, 90f)] float hz)
        {
            var w = new MeshWorld(); w.AddBox(new Vector3(0, -.5f, 0), new Vector3(300, 1, 300), SurfaceType.Grass); var s = new ArmLocomotionSolver(w, new LocomotionTuning()); var d = new DesktopHandSimulator(w); var h = new Vector3(0, 1.55f, 0); s.Teleport(new Vector3(0, .8f, 0), Quaternion.identity, new LocomotionInput { Head = h, LeftHand = h + new Vector3(-.2f, -.4f, .3f), RightHand = h + new Vector3(.2f, -.4f, .3f) }); var p = New(); float dt = 1 / hz; var rng = new System.Random(2); var frames = new Dictionary<string, object>(); Quaternion prevChest = Quaternion.identity; float worstSpin = 0;
            for (int i = 0; i < 12 * hz; i++)
            {
                if (i > 200 && rng.Next(140) == 0) s.Turn(rng.Next(-60, 60)); s.Step(d.Tick(new DesktopIntent { Move = new Vector2(0, i < 60 ? 0 : 1), Sprint = i > 260, Jump = i % 170 < 10 && i > 150, Look = Vector3.forward, AimDistance = 4 }, s, dt), dt); p.Solve(From(s, 0f), dt);
                for (int b = 0; b < (int)ApeBone.Count; b++) { var v = p.Position[b]; Assert.IsFalse(float.IsNaN(v.x + v.y + v.z), ((ApeBone)b).ToString()); Assert.AreEqual(1f, Mathf.Sqrt(Quaternion.Dot(p.Turn[b], p.Turn[b])), .002f); Assert.Less((v - s.HeadPosition).magnitude, 1.7f, ((ApeBone)b).ToString()); }
                foreach (var (a, b) in Rigid) Assert.AreEqual((p.Bind[(int)a] - p.Bind[(int)b]).magnitude, (p.Position[(int)a] - p.Position[(int)b]).magnitude, .002f, a + "-" + b);
                foreach (var (hand, bone, up, fore) in new[] { (s.Left.Position, ApeBone.Hand_L, ApeBone.UpperArm_L, ApeBone.Forearm_L), (s.Right.Position, ApeBone.Hand_R, ApeBone.UpperArm_R, ApeBone.Forearm_R) }) { Assert.Less((p.Position[(int)bone] - hand).magnitude, .11f, "wrist stays with the hand"); float l1 = (p.Position[(int)fore] - p.Position[(int)up]).magnitude, l0 = (p.Bind[(int)fore] - p.Bind[(int)up]).magnitude; Assert.That(l1 / l0, Is.InRange(.98f, 1.75f), "arm stretch"); }
                if (i > 10) worstSpin = Mathf.Max(worstSpin, Quaternion.Angle(prevChest, p.Turn[(int)ApeBone.Chest]) / dt); prevChest = p.Turn[(int)ApeBone.Chest];
            }
            Assert.Less(worstSpin, 900f, "torso snaps, degrees per second");
        }

        /// <summary>Lowest point of the round base, which is what touches the ground now that there are no legs.</summary>
        static Vector3 Base(ApePoser p, out float bottom) { var c = p.Position[(int)ApeBone.Hips] + p.Turn[(int)ApeBone.Hips] * (new Vector3(0, .325f, -.01f) - p.Bind[(int)ApeBone.Hips]); bottom = c.y - .125f; return c; }
        static ApeTargets Standing(float head) => new ApeTargets { Head = new Vector3(0, head, 0), HeadRotation = Quaternion.identity, Left = new Vector3(-.3f, head - .55f, .25f), Right = new Vector3(.3f, head - .55f, .25f), LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, LookAt = new Vector3(0, head, 5) };

        [Test] public void TheBaseRestsOnTheGroundAndNeverSinksIn()
        {
            var p = New(); var rest = new LocomotionTuning(); float eyes = rest.torsoDrop + rest.torsoRadius; var t = Standing(eyes); for (int i = 0; i < 120; i++) p.Solve(t, 1 / 72f); Base(p, out float bottom); Assert.That(bottom, Is.InRange(-.02f, .03f), "sitting where the movement code rests"); Assert.Greater((p.Turn[(int)ApeBone.Chest] * Vector3.up).y, .93f, "and upright");
            // On level ground the movement code never lets the eyes get below .51; this goes well past that.
            for (float head = .72f; head > .35f; head -= .02f) { t = Standing(head); for (int i = 0; i < 60; i++) p.Solve(t, 1 / 72f); var c = Base(p, out bottom); Assert.Greater(bottom, -.035f, "head at " + head); if (head < .40f) Assert.Less(c.z, -.12f, "the body goes back, not down, with the head at " + head); }
        }

        [Test] public void TheLowerBodyTrailsAndSettles()
        {
            var p = New(); var t = Standing(5f); t.Ground = -100; for (int i = 0; i < 120; i++) p.Solve(t, 1 / 72f); float rest = Base(p, out _).z; t.Velocity = new Vector3(0, 0, 6); for (int i = 0; i < 20; i++) p.Solve(t, 1 / 72f); Assert.Less(Base(p, out _).z, rest - .03f, "it is left behind"); t.Velocity = Vector3.zero; for (int i = 0; i < 260; i++) p.Solve(t, 1 / 72f); Assert.AreEqual(rest, Base(p, out _).z, .02f, "and comes back to rest");
        }
        [Test] public void FistsClose() { var p = New(); var t = new ApeTargets { Head = Vector3.up, HeadRotation = Quaternion.identity, Left = new Vector3(-.3f, .8f, .4f), Right = new Vector3(.3f, .8f, .4f), LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, LookAt = Vector3.forward * 5, Ground = -9 }; p.Solve(t, .01f); float open = (p.Position[(int)ApeBone.Middle3_R] - p.Position[(int)ApeBone.Hand_R]).magnitude; t.RightGrip = 1; p.Solve(t, .01f); float shut = (p.Position[(int)ApeBone.Middle3_R] - p.Position[(int)ApeBone.Hand_R]).magnitude; Assert.Less(shut, open * .92f); Assert.Less(p.Position[(int)ApeBone.Middle3_R].y, p.Position[(int)ApeBone.Middle1_R].y - .02f, "fingers curl toward the palm"); }
        [Test] public void LookingStraightUpOrDownDoesNotSpinTheBody() { var p = New(); var t = new ApeTargets { Head = Vector3.up, Left = new Vector3(-.3f, .7f, .2f), Right = new Vector3(.3f, .7f, .2f), LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, Ground = -9 }; for (float a = -89; a <= 89; a += 1) { t.HeadRotation = Quaternion.Euler(a, 0, 0); t.LookAt = t.Head + t.HeadRotation * Vector3.forward; p.Solve(t, 1 / 72f); Vector3 f = p.Turn[(int)ApeBone.Hips] * Vector3.forward; Assert.Greater(f.z, .8f, "pitch " + a); } }

        sealed class Feeler : IFooting { public MeshWorld World; public bool Find(Vector3 a, Vector3 b, out Vector3 p, out Vector3 n) { bool hit = World.Sweep(a, .004f, (b - a).normalized, (b - a).magnitude, out var h); p = hit ? h.Point : Vector3.zero; n = hit ? h.Normal : Vector3.up; return hit; } }

        /// <summary>Writes poses from real play for the art pipeline to render: Tools/HeadlessTests/run.sh --test=...ExportPoses</summary>
        [Test, Explicit] public void ExportPoses()
        {
            var w = new MeshWorld(); w.AddBox(new Vector3(0, -.5f, 0), new Vector3(300, 1, 300), SurfaceType.Grass); w.AddBox(new Vector3(0, 5, 60), new Vector3(8, 14, .6f), SurfaceType.Bark); var h = new Vector3(0, 1.55f, 0); var shots = new List<object>(); float dt = 1 / 72f; var p = New(); var feet = new Feeler { World = w }; var l = LegTests.New();
            float[] V(Vector3 v) => new[] { v.x, v.y, v.z }; float[] Q(Quaternion q) => new[] { q.x, q.y, q.z, q.w };
            void Play(Vector3 from, int frames, float ground, Func<int, DesktopIntent> play, params (int at, string name)[] take)
            {
                var s = new ArmLocomotionSolver(w, new LocomotionTuning()); var d = new DesktopHandSimulator(w); s.Teleport(from, Quaternion.identity, new LocomotionInput { Head = h, LeftHand = h + new Vector3(-.2f, -.4f, .3f), RightHand = h + new Vector3(.2f, -.4f, .3f) }); p.Reset(); l.Reset(); int hip = (int)ApeBone.Hips;
                for (int i = 0; i < frames; i++)
                {
                    s.Step(d.Tick(play(i), s, dt), dt); p.Solve(From(s, ground, ground < -1 ? .35f : .1f), dt); l.Solve(p.Position[hip], p.Turn[hip], p.Bind[hip], p.Turn[0], s.Velocity, feet, dt);
                    foreach (var t in take) if (t.at == i) { var o = new Vector3(s.HeadPosition.x, 0, s.HeadPosition.z); shots.Add(new { t.name, pos = p.Position.Select(v => V(v - o)).ToArray(), rot = p.Turn.Select(Q).ToArray(), legs = l.Position.Select(v => V(v - o)).ToArray(), turns = l.Turn.Select(Q).ToArray(), wall = 59.7f - o.z }); }
                }
            }
            Play(new Vector3(0, .8f, 0), 560, 0f, i => new DesktopIntent { Look = Vector3.forward, AimDistance = 4 }, (80, "idle"), (550, "rest"));
            Play(new Vector3(0, .8f, 0), 460, 0f, i => new DesktopIntent { Move = new Vector2(0, i < 60 ? 0 : 1), Sprint = i > 200, Jump = i >= 340 && i < 350, Look = Vector3.forward, AimDistance = 4 }, (150, "walk_a"), (158, "walk_b"), (290, "run_a"), (298, "run_b"), (352, "jump"), (372, "fall"));
            Play(new Vector3(0, .8f, 59.1f), 260, -100, i => new DesktopIntent { Move = new Vector2(0, 1), Look = new Vector3(0, .6f, .8f), AimDistance = .4f }, (170, "climb_a"), (184, "climb_b"));
            File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("LARP_CACHE") ?? Path.GetTempPath(), "poses.json"), JsonSerializer.Serialize(new { bones = Enum.GetNames(typeof(ApeBone))[..^1], shots }));
        }
    }
}
