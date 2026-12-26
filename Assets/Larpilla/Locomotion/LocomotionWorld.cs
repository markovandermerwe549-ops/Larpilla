using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>Result of sweeping a sphere through the level.</summary>
    public struct SweepHit
    {
        public float Distance;
        public Vector3 Point;
        public Vector3 Normal;
        public SurfaceType Surface;
        /// <summary>Identifies a moving collider so an anchored hand can travel with it. 0 for static geometry.</summary>
        public int BodyId;
    }

    /// <summary>
    /// The only things the locomotion solver needs to know about the level. PhysX implements it in the game,
    /// a triangle-mesh BVH implements it in the headless test rig, and both run the same solver.
    /// </summary>
    public interface ILocomotionWorld
    {
        /// <summary>Sweeps a sphere. Geometry the sphere already overlaps at the start is ignored.</summary>
        bool Sweep(Vector3 origin, float radius, Vector3 direction, float distance, out SweepHit hit);

        /// <summary>Moves a sphere out of any geometry it overlaps. Returns true if it had to move.</summary>
        bool Depenetrate(ref Vector3 center, float radius);

        /// <summary>World position of a point fixed to a moving collider. Returns false once the collider is gone.</summary>
        bool TryGetBodyPoint(int bodyId, Vector3 localPoint, out Vector3 worldPoint);

        /// <summary>Converts a world point into the moving collider's space.</summary>
        Vector3 ToBodyLocal(int bodyId, Vector3 worldPoint);
    }
}
