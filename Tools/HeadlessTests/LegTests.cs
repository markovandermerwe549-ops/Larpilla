using System;
using Larpilla.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    public class LegTests
    {
        /// <summary>A floor, and maybe a wall in front.</summary>
        sealed class Room : IFooting
        {
            public float Floor = 0f, Wall = float.PositiveInfinity;
            public bool Find(Vector3 a, Vector3 b, out Vector3 p, out Vector3 n)
            {
                p = n = Vector3.zero; float best = 2f; if (a.y > Floor && b.y < Floor) { best = (a.y - Floor) / (a.y - b.y); n = Vector3.up; }
                if (a.z < Wall && b.z > Wall) { float t = (Wall - a.z) / (b.z - a.z); if (t < best) { best = t; n = Vector3.back; } }
                if (best > 1f) return false; p = a + (b - a) * best; return true;
            }
        }

        static readonly Vector3 HipsBind = new Vector3(0f, 0.300f, -0.018f);
        internal static LegPoser New()
        {
            var p = new LegPoser(); Vector3[] left = { new Vector3(-.078f, .285f, -.010f), new Vector3(-.090f, .166f, .006f), new Vector3(-.090f, .166f, .006f), new Vector3(-.094f, .054f, -.016f), new Vector3(-.098f, .026f, .066f) };
            for (int i = 0; i < 5; i++) { p.Bind[i] = left[i]; p.Bind[i + 5] = new Vector3(-left[i].x, left[i].y, left[i].z); } p.Prepare(); return p;
        }

        /// <summary>One frame, plus everything that must be true in every frame. Returns the lowest point of either sole.</summary>
        static float Tick(LegPoser p, Vector3 hips, Quaternion turn, float yaw, Vector3 v, Room room, float dt)
        {
            p.Solve(hips, turn, HipsBind, Quaternion.Euler(0f, yaw, 0f), v, room, dt); float low = 99f;
            for (int leg = 0; leg < 10; leg += 5)
            {
                for (int i = 0; i < 5; i++) { var at = p.Position[leg + i]; Assert.IsFalse(float.IsNaN(at.x + at.y + at.z), "bone " + i); Assert.AreEqual(1f, Mathf.Sqrt(Quaternion.Dot(p.Turn[leg + i], p.Turn[leg + i])), .003f); }
                Assert.Less((p.Position[leg] - (hips + turn * (p.Bind[leg] - HipsBind))).magnitude, .001f, "the leg stays in its hip"); Assert.AreEqual((p.Bind[leg] - p.Bind[leg + 2]).magnitude, (p.Position[leg] - p.Position[leg + 2]).magnitude, .002f, "thigh"); Assert.AreEqual((p.Bind[leg + 3] - p.Bind[leg + 2]).magnitude, (p.Position[leg + 3] - p.Position[leg + 2]).magnitude, .002f, "shin");
                foreach (float z in new[] { .145f, -.045f }) low = Mathf.Min(low, (p.Position[leg + 3] + p.Turn[leg + 3] * new Vector3(0f, -.054f, z)).y);
                // the drawn bones must end where the maths says they do, or knees come apart
                Assert.Less((p.Position[leg] + p.Turn[leg] * (p.Bind[leg + 2] - p.Bind[leg]) - p.Position[leg + 2]).magnitude, .002f, "thigh points at the knee"); Assert.Less((p.Position[leg + 2] + p.Turn[leg + 2] * (p.Bind[leg + 3] - p.Bind[leg + 2]) - p.Position[leg + 3]).magnitude, .002f, "shin points at the ankle");
            }
            return low;
        }

        [Test] public void SittingDownPutsBothFeetFlatInFront()
        {
            var p = New(); var r = new Room(); float low = 0; for (int i = 0; i < 120; i++) low = Tick(p, new Vector3(0, .10f, 0), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Assert.IsTrue(p.OnFeet); Assert.That(low, Is.InRange(-.003f, .012f));
            Assert.Greater(p.Position[3].z, .08f, "in front"); Assert.Less(p.Position[3].x, -.10f, "left foot on the left"); Assert.Greater(p.Position[8].x, .10f, "right foot on the right"); Assert.Greater(p.Position[2].y, p.Position[3].y + .04f, "knees up"); Assert.Greater(Vector3.Dot(p.Turn[3] * Vector3.up, Vector3.up), .99f, "flat");
        }

        [Test] public void FeetHoldTheirPlaceAndThenStep()
        {
            var p = New(); var r = new Room(); float z = 0; for (int i = 0; i < 60; i++) Tick(p, new Vector3(0, .16f, 0), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Vector3 left = p.Position[3], right = p.Position[8]; int moves = 0, held = 0, both = 0;
            for (int i = 0; i < 288; i++)
            {
                z += .8f / 72f; Tick(p, new Vector3(0, .16f, z), Quaternion.identity, 0, new Vector3(0, 0, .8f), r, 1 / 72f); bool l = (p.Position[3] - left).magnitude > .0005f, q = (p.Position[8] - right).magnitude > .0005f; if (l || q) moves++; if (!l || !q) held++; if (l && q) both++;
                left = p.Position[3]; right = p.Position[8]; Assert.Less(Mathf.Abs(left.z - z), .26f, "left behind"); Assert.Less(Mathf.Abs(right.z - z), .26f, "left behind");
            }
            Assert.Greater(moves, 60, "they walk"); Assert.Greater(held, 200, "one foot stands while the other steps"); Assert.Less(both, 60);
        }

        [Test] public void NothingEverSinksInAtAnySpeed([Values(24f, 72f, 90f)] float hz)
        {
            var p = New(); var r = new Room(); var rng = new System.Random(5); Vector3 at = new Vector3(0, .10f, 0), v = Vector3.zero; float yaw = 0, dt = 1 / hz, worst = 0, air = 0;
            for (int i = 0; i < 40 * hz; i++)
            {   // hop about the way apes do: pushes, jumps, turns
                if (at.y <= .10f) { at.y = .10f; v.y = Mathf.Max(0, v.y); v *= 1 - 4 * dt; if (rng.NextDouble() < 1.6 * dt) v += new Vector3((float)rng.NextDouble() * 8 - 4, (float)rng.NextDouble() * 5, (float)rng.NextDouble() * 10 - 3); } else v.y -= 9.8f * dt;
                at += v * dt; at.y = Mathf.Max(at.y, .10f); yaw += (float)(rng.NextDouble() - .5) * 200 * dt; var turn = Quaternion.Euler(18, yaw, 0); worst = Mathf.Min(worst, Tick(p, at, turn, yaw, v, r, dt)); if (at.y > .6f) air++;
            }
            Assert.Greater(air, hz, "the test did jump"); Assert.Greater(worst, -.012f, "a foot went into the floor");
        }

        [Test] public void LegsDangleTrailAndSettleInTheAir()
        {
            var p = New(); var r = new Room { Floor = -99 }; for (int i = 0; i < 200; i++) Tick(p, new Vector3(0, 3, 0), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Assert.IsFalse(p.OnFeet); Assert.Less(p.Position[3].y, 3 - .17f, "they hang down"); float rest = p.Position[3].z; Vector3 v = new Vector3(0, 0, 6); float z = 0;
            for (int i = 0; i < 40; i++) { z += v.z / 72f; Tick(p, new Vector3(0, 3, z), Quaternion.identity, 0, v, r, 1 / 72f); } Assert.Less(p.Position[3].z - z, rest - .04f, "they trail behind a fast ape");
        }

        [Test] public void FeetPressAgainstAWallTheyClimb()
        {
            var p = New(); var r = new Room { Floor = -99, Wall = .20f }; float y = 2; for (int i = 0; i < 200; i++) { y += .5f / 72f; Tick(p, new Vector3(0, y, 0), Quaternion.identity, 0, new Vector3(0, .5f, 0), r, 1 / 72f); }
            Assert.IsTrue(p.OnFeet); Assert.Less(Vector3.Dot(p.Turn[3] * Vector3.up, Vector3.forward), -.9f, "soles on the wall"); Assert.Less(p.Position[3].z, .20f - .05f, "not through it"); Assert.Less(p.Position[3].y, y, "below the hips");
        }

        [Test] public void SittingStillStretchesThemOutAndMovingGathersThemUp()
        {
            var p = New(); var r = new Room(); for (int i = 0; i < 72 * 6; i++) Tick(p, new Vector3(0, .10f, 0), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Assert.IsTrue(p.Resting); Assert.Greater((p.Turn[3] * Vector3.forward).y, .5f, "toes up"); float reach = p.Position[3].z;
            float z = 0; for (int i = 0; i < 72; i++) { z += 1f / 72f; Tick(p, new Vector3(0, .10f, z), Quaternion.identity, 0, new Vector3(0, 0, 1), r, 1 / 72f); } Assert.IsFalse(p.Resting); for (int i = 0; i < 40; i++) Tick(p, new Vector3(0, .10f, z), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Assert.Less(p.Position[3].z - z, reach - .03f, "folded again");
        }

        [Test] public void TeleportingDoesNotDragThemAlong() { var p = New(); var r = new Room(); for (int i = 0; i < 30; i++) Tick(p, new Vector3(0, .10f, 0), Quaternion.identity, 0, Vector3.zero, r, 1 / 72f); Tick(p, new Vector3(40, .10f, 7), Quaternion.identity, 90, Vector3.zero, r, 1 / 72f); Assert.Less((p.Position[3] - new Vector3(40, .05f, 7)).magnitude, .3f); }
    }
}
