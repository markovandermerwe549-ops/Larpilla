using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>
    /// From how a controller is held to how the hand around it lies. A headset describes the grip: forward runs along the
    /// handle, from the little finger to the thumb, up runs back along the forearm, and right goes into the right palm
    /// and out of the left one. An ape's hand wants to know where its open fingers point and which way its back faces.
    /// </summary>
    public static class HandFrame
    {
        /// <summary>Degrees by which a handle leans forward in a relaxed fist. At zero it would stand square to the forearm.</summary>
        const float Lean = 25f;
        static readonly Vector3 Fingers = new Vector3(0f, -Mathf.Cos(Lean * Mathf.Deg2Rad), Mathf.Sin(Lean * Mathf.Deg2Rad));
        static readonly Quaternion Left = Quaternion.LookRotation(Fingers, Vector3.left), Right = Quaternion.LookRotation(Fingers, Vector3.right), Barrel = Quaternion.Euler(60f, 0f, 0f);

        /// <summary>Fingers forward, back of the hand up.</summary>
        public static Quaternion FromGrip(Quaternion grip, bool left) => grip * (left ? Left : Right);
        /// <summary>Where a pistol would point, for controllers that only say how they are held.</summary>
        public static Quaternion AimFromGrip(Quaternion grip) => grip * Barrel;

        /// <summary>
        /// Lays a hand flat on what it touches: its back faces away from the surface and the fingers keep their
        /// direction along it. Fingers that point straight into a wall go up it; into the floor, ahead.
        /// </summary>
        public static Quaternion Flat(Quaternion hand, Vector3 normal, Vector3 ahead)
        {
            Vector3 along = Vector3.ProjectOnPlane(hand * Vector3.forward, normal), spare = Vector3.ProjectOnPlane(Mathf.Abs(normal.y) > 0.7f ? ahead : Vector3.up, normal).normalized;
            along += spare * (0.45f * Mathf.Clamp01(1f - along.magnitude)); return along.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(along, normal) : hand;
        }
    }
}
