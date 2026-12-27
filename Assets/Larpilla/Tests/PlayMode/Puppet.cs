using System.Collections;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>A stand-in for someone with a headset: a head that looks where it is told and two hands that travel at human speed.</summary>
    public sealed class Puppet : IPlayerInput
    {
        readonly Vector3[] now = new Vector3[2], want = new Vector3[2]; readonly Quaternion[] turn = { Quaternion.identity, Quaternion.identity }; readonly bool[] placed = new bool[2], grip = new bool[2]; float speed = 2f; int buzzes;
        public float Pitch; public Vector3 Head = new Vector3(0f, 1.5f, 0f); public int Buzzes => buzzes;
        /// <summary>Where the right controller points, and how far its trigger is pulled.</summary>
        public Quaternion? Aim; public float Trigger; public bool Reload;
        public bool IsVR => false;

        public PlayerFrame Read(ArmLocomotionSolver body, float dt)
        {
            var back = Quaternion.Inverse(body.Yaw); var f = new PlayerFrame { HeadRotation = Quaternion.Euler(Pitch, 0f, 0f), LeftRotation = back * turn[0], RightRotation = back * turn[1], LeftGrab = grip[0], RightGrab = grip[1] };
            f.LeftFingers = new FingerPose { Index = grip[0] ? 1f : 0f, Grip = grip[0] ? 1f : 0.6f, Thumb = 1f }; f.RightFingers = new FingerPose { Index = grip[1] ? 1f : 0f, Grip = grip[1] ? 1f : 0.6f, Thumb = 1f };
            Vector3 Local(int h) { if (!placed[h]) return Head + new Vector3(h == 0 ? -0.24f : 0.24f, -0.25f, 0.28f); now[h] = Vector3.MoveTowards(now[h], want[h], speed * dt); return Head + back * (now[h] - body.HeadPosition); }
            f.Pose = new LocomotionInput { Head = Head, LeftHand = Local(0), RightHand = Local(1) }; f.RightTrigger = Trigger; f.Reload = Reload; if (Aim.HasValue) f.RightAim = back * Aim.Value; return f;
        }
        public void Rumble(bool left, float strength, float seconds) => buzzes++;
        public void Dispose() { }

        /// <summary>Sends a hand so that its index fingertip ends at a point.</summary>
        public void Reach(int h, Vector3 tip, Vector3 forward, Vector3 up, float pace = 2f)
        {
            turn[h] = Quaternion.LookRotation(forward, up); want[h] = tip - turn[h] * new Vector3(0f, -0.012f, 0.085f); speed = pace; if (placed[h]) return; placed[h] = true; var p = LocalPlayer.Instance; now[h] = h == 0 ? p.Body.Left.Position : p.Body.Right.Position;
        }
        public void Rest(int h) => placed[h] = false;
        public void Grip(int h, bool closed) => grip[h] = closed;
        public IEnumerator Arrive(int h) { float until = Time.time + 4f; while ((now[h] - want[h]).sqrMagnitude > 1e-6f && Time.time < until) yield return null; yield return null; yield return null; }

        /// <summary>Pushes something in from the front and comes back out.</summary>
        public IEnumerator Press(Transform key, float depth = 0.003f, int h = 1)
        {
            Vector3 n = key.forward, c = key.position, up = key.up; Reach(h, c + n * 0.07f, -n, up); yield return Arrive(h); Reach(h, c + n * depth, -n, up, 0.7f); yield return Arrive(h); Reach(h, c + n * 0.07f, -n, up, 1.2f); yield return Arrive(h);
        }
    }
}
