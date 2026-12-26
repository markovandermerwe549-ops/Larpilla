using System.Collections.Generic;
using Larpilla.Locomotion;
using Larpilla.Physics;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>PhysX behind the locomotion solver. Allocation-free after warm-up.</summary>
    public sealed class PhysicsWorld : ILocomotionWorld
    {
        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly Collider[] overlaps = new Collider[24];
        readonly Dictionary<Collider, (SurfaceType type, int body)> known = new Dictionary<Collider, (SurfaceType, int)>(256);
        readonly List<Transform> bodies = new List<Transform> { null };
        readonly SphereCollider probe;
        readonly int mask;

        /// <param name="probe">A disabled-in-practice trigger sphere used only to measure overlaps.</param>
        public PhysicsWorld(SphereCollider probe, int mask) { this.probe = probe; this.mask = mask; }

        (SurfaceType type, int body) Look(Collider c)
        {
            if (known.TryGetValue(c, out var k)) return k;
            if (known.Count > 2000) known.Clear(); // maps come and go
            var tag = c.GetComponentInParent<SurfaceTag>();
            int body = 0;
            if (tag != null && tag.moves)
            {
                body = bodies.IndexOf(tag.transform);
                if (body < 0) { body = bodies.IndexOf(null, 1); if (body < 0) { body = bodies.Count; bodies.Add(tag.transform); } else bodies[body] = tag.transform; }
            }
            return known[c] = (tag != null ? tag.type : SurfaceType.Default, body);
        }

        public bool Sweep(Vector3 origin, float radius, Vector3 direction, float distance, out SweepHit hit)
        {
            int n = UnityEngine.Physics.SphereCastNonAlloc(origin, radius, direction, hits, distance, mask, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                // PhysX reports what we already overlap as distance 0 at the world origin. The solver wants those skipped.
                if (hits[i].distance <= 0f && hits[i].point == Vector3.zero) continue;
                if (best < 0 || hits[i].distance < hits[best].distance) best = i;
            }
            if (best < 0) { hit = default; return false; }
            var (type, body) = Look(hits[best].collider);
            hit = new SweepHit { Distance = hits[best].distance, Point = hits[best].point, Normal = hits[best].normal, Surface = type, BodyId = body };
            return true;
        }

        public bool Depenetrate(ref Vector3 center, float radius)
        {
            bool moved = false;
            for (int pass = 0; pass < 3; pass++)
            {
                int n = UnityEngine.Physics.OverlapSphereNonAlloc(center, radius, overlaps, mask, QueryTriggerInteraction.Ignore);
                if (n == 0) break;
                probe.radius = radius;
                bool any = false;
                for (int i = 0; i < n; i++)
                {
                    Collider c = overlaps[i];
                    if (!UnityEngine.Physics.ComputePenetration(probe, center, Quaternion.identity, c, c.transform.position, c.transform.rotation, out Vector3 dir, out float depth) || depth < 1e-4f) continue;
                    center += dir * (depth + 1e-4f);
                    any = moved = true;
                }
                if (!any) break;
            }
            return moved;
        }

        public bool TryGetBodyPoint(int id, Vector3 local, out Vector3 world)
        {
            Transform t = id > 0 && id < bodies.Count ? bodies[id] : null;
            world = t != null ? t.TransformPoint(local) : local;
            return t != null;
        }
        public Vector3 ToBodyLocal(int id, Vector3 world) => id > 0 && id < bodies.Count && bodies[id] != null ? bodies[id].InverseTransformPoint(world) : world;
        /// <summary>Which moving thing a contact is on, or null for the ground.</summary>
        public Transform BodyOf(int id) => id > 0 && id < bodies.Count ? bodies[id] : null;
        /// <summary>Forget cached colliders, after a map unloads.</summary>
        public void Forget() { known.Clear(); for (int i = 1; i < bodies.Count; i++) if (bodies[i] == null) bodies[i] = null; }
    }
}
