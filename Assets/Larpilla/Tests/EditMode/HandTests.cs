using Larpilla.Locomotion;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Real hands on real controllers, described the way OpenXR does, must come out as the same hands on the ape.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class HandTests
    {
        /// <summary>What a headset reports for a fist: thumb is where the thumb end of the handle points, forearm where the forearm points.</summary>
        static Quaternion Fist(Vector3 thumb, Vector3 forearm) { thumb = Vector3.ProjectOnPlane(thumb, Vector3.Cross(thumb, forearm).normalized).normalized; Vector3 back = -Vector3.ProjectOnPlane(forearm, thumb).normalized; return Quaternion.LookRotation(thumb, back); }
        static void Near(Vector3 want, Vector3 got, float degrees, string what) => Assert.Less(Vector3.Angle(want, got), degrees, $"{what}: wanted {want}, got {got}");

        [Test] public void ArmsHeldOutPointForwardWithPalmsFacingEachOther()
        {
            Vector3 thumb = new Vector3(0f, 0.92f, 0.38f); // a handle leans forward in a relaxed fist
            var r = HandFrame.FromGrip(Fist(thumb, Vector3.forward), false); var l = HandFrame.FromGrip(Fist(thumb, Vector3.forward), true);
            Near(Vector3.forward, r * Vector3.forward, 12f, "right fingers"); Near(Vector3.forward, l * Vector3.forward, 12f, "left fingers"); Near(Vector3.right, r * Vector3.up, 5f, "back of the right hand"); Near(Vector3.left, l * Vector3.up, 5f, "back of the left hand");
        }

        [Test] public void TurnedInTheyLieReadyToPushTheFloor()
        {   // forearms forward, knuckles up: thumbs point at each other
            var r = HandFrame.FromGrip(Fist(new Vector3(-0.92f, 0f, 0.38f), Vector3.forward), false); var l = HandFrame.FromGrip(Fist(new Vector3(0.92f, 0f, 0.38f), Vector3.forward), true);
            Near(Vector3.up, r * Vector3.up, 5f, "back of the right hand"); Near(Vector3.up, l * Vector3.up, 5f, "back of the left hand"); Near(Vector3.forward, r * Vector3.forward, 12f, "right fingers"); Near(Vector3.forward, l * Vector3.forward, 12f, "left fingers");
        }

        [Test] public void ABarrelPointsWhereTheForearmDoes() => Near(Vector3.forward, HandFrame.AimFromGrip(Fist(new Vector3(0f, 0.87f, 0.5f), Vector3.forward)) * Vector3.forward, 8f, "barrel");

        [Test] public void PalmsLieFlatOnWhatTheyTouch()
        {
            var rng = new System.Random(3); Vector3 Any() => new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1).normalized;
            for (int i = 0; i < 500; i++) { Vector3 n = Any(); var q = HandFrame.Flat(Quaternion.LookRotation(Any(), Any()), n, Vector3.forward); Near(n, q * Vector3.up, 0.5f, "back"); Assert.Less(Mathf.Abs(Vector3.Dot(q * Vector3.forward, n)), 0.01f); }
            Near(Vector3.up, HandFrame.Flat(Quaternion.LookRotation(Vector3.forward, Vector3.right), Vector3.back, Vector3.forward) * Vector3.forward, 1f, "fingers straight at a wall go up it"); Near(Vector3.forward, HandFrame.Flat(Quaternion.LookRotation(Vector3.down, Vector3.back), Vector3.up, Vector3.forward) * Vector3.forward, 1f, "fingers straight at the floor go ahead");
        }
    }
}
