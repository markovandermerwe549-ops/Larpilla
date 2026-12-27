using Larpilla.Characters;
using Larpilla.Fishing;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.DeveloperTools
{
    /// <summary>A pair of hands that can fish: takes the rod, swings, waits, pulls, winds and keeps what it gets. For testing rooms with several copies of the game.</summary>
    public sealed class PairFisher : IPlayerInput
    {
        readonly bool left; float t, wound; int step; Quaternion aim = Quaternion.identity; public int Landed;
        public PairFisher(bool leftHanded) => left = leftHanded; public bool IsVR => true; public void Rumble(bool l, float s, float d) { } public void Dispose() { }

        public PlayerFrame Read(ArmLocomotionSolver body, float dt)
        {
            t += dt; var a = Angler.One; Vector3 head = new Vector3(0f, 1.5f, 0f), mine = head + new Vector3(left ? -0.22f : 0.22f, -0.30f, 0.34f), other = head + new Vector3(left ? 0.24f : -0.24f, -0.34f, 0.26f); float pitch = -4f, yaw = 0f, trigger = 0f; bool wind = false; void Next(int s) { step = s; t = 0f; }
            if (a != null) switch (step)
            {
                case 0: if (Angler.Allowed && t > 1f) { a.Take(left); Next(1); } break;
                case 1: if (t > 1.2f) Next(2); break;
                case 2: trigger = 1f; pitch = Mathf.Lerp(0f, -72f, t / 0.32f); if (t > 0.32f) Next(3); break;
                case 3: pitch = Mathf.Lerp(-72f, 14f, t / 0.32f * (t / 0.32f)); trigger = t < 0.235f ? 1f : 0f; if (t > 0.32f) Next(4); break;
                case 4: if (a.State == Angler.Line.Hanging && t > 1f) Next(1); else if (a.Biting && t > 0.3f) { trigger = 1f; Next(5); } break;
                case 5: if (t > 1.5f && a.State != Angler.Line.Fighting) Next(4); else if (a.State == Angler.Line.Fighting) Next(6); break;
                case 6: if (a.State != Angler.Line.Fighting) { Next(7); break; } var f = a.Fight; yaw = f.Running ? -Mathf.Sign(f.Run) * 30f : 0f; pitch = f.Running ? 2f : -14f; wound += (f.Tension > 0.74f ? 0f : f.Running ? 0.8f : 2.7f) * 360f * dt; wind = true; break;
                case 7: pitch = -16f; if (a.OnHook != null && t > 5f) { a.Keep(); Landed++; Next(1); } else if (t > 9f) Next(1); break;
            }
            aim = Quaternion.Euler(pitch, yaw, 0f); if (wind && a.Rod.Reel != null) { Vector3 p = a.Rod.Reel.crank.position + a.Rod.transform.TransformDirection(new Vector3(0f, Mathf.Sin(-wound * Mathf.Deg2Rad), Mathf.Cos(-wound * Mathf.Deg2Rad))) * 0.085f; other = head + Quaternion.Inverse(body.Yaw) * (p - body.HeadPosition); }
            var frame = new PlayerFrame { HeadRotation = Quaternion.Euler(8f, 0f, 0f), LeftRotation = left ? aim : Quaternion.identity, RightRotation = left ? Quaternion.identity : aim, LeftAim = left ? aim : Quaternion.identity, RightAim = left ? Quaternion.identity : aim, Pose = new LocomotionInput { Head = head, LeftHand = left ? mine : other, RightHand = left ? other : mine } }; if (left) { frame.LeftTrigger = trigger; frame.RightGrab = wind; } else { frame.RightTrigger = trigger; frame.LeftGrab = wind; } return frame;
        }
    }
}
