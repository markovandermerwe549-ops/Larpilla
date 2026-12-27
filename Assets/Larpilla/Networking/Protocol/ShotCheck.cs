using UnityEngine;

namespace Larpilla.Protocol
{
    /// <summary>
    /// The host's opinion of a bullet. Everybody sees everybody else a moment late, so it allows for how far the target
    /// may have moved since, and for nothing more.
    /// </summary>
    public static class ShotCheck
    {
        const float HeadRadius = 0.20f, BodyRadius = 0.26f, Margin = 0.20f;

        /// <summary>Did this player hold the pistol about there?</summary>
        public static bool Held(in RigSnapshot shooter, Vector3 from, float latency)
        {
            float slack = 0.75f + Mathf.Clamp(latency + 0.1f, 0f, 0.5f) * shooter.Velocity.magnitude;
            return Mathf.Min((from - shooter.Left).magnitude, (from - shooter.Right).magnitude) <= slack;
        }

        public static bool CouldHit(Vector3 from, Vector3 direction, in RigSnapshot target, bool head, float range, float latency)
        {
            Vector3 top = target.Head, low = target.Head + Vector3.down * (head ? 0.06f : 0.52f);
            float slack = Margin + Mathf.Clamp(latency + 0.12f, 0f, 0.45f) * target.Velocity.magnitude;
            return Miss(from, direction, top, low, range + slack) <= (head ? HeadRadius : BodyRadius) + slack;
        }

        /// <summary>Closest distance between a ray and a line from a to b.</summary>
        public static float Miss(Vector3 from, Vector3 direction, Vector3 a, Vector3 b, float range)
        {
            float best = float.MaxValue; const int Steps = 8;
            for (int i = 0; i <= Steps; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)Steps); float t = Mathf.Clamp(Vector3.Dot(p - from, direction), 0f, range); best = Mathf.Min(best, (from + direction * t - p).magnitude); }
            return best;
        }
    }
}
