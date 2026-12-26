using UnityEngine;

namespace Larpilla.Protocol
{
    /// <summary>
    /// Turns snapshots that arrive late, early, twice or not at all into smooth movement. Plays a little in the past,
    /// and stretches that delay only as far as the connection's own jitter demands.
    /// </summary>
    public sealed class SnapshotBuffer
    {
        const int Capacity = 32;
        const float MinDelay = 0.06f, MaxDelay = 0.35f, MaxExtrapolate = 0.18f;

        readonly RigSnapshot[] ring = new RigSnapshot[Capacity];
        int count, newest = -1;
        float offset, jitter = 0.02f, interval = 0.05f, delay = 0.1f, lastArrival = -1f;
        bool synced;

        public int Count => count;
        /// <summary>How far in the past this player is currently being shown.</summary>
        public float Delay => delay;
        /// <summary>Seconds since anything arrived, by the local clock passed to Sample.</summary>
        public float Silence { get; private set; }

        RigSnapshot At(int back) => ring[(newest - back + Capacity) % Capacity];
        public void Clear() { count = 0; newest = -1; synced = false; lastArrival = -1f; }

        public void Add(in RigSnapshot s, float now)
        {
            // The flagged snapshot may have been lost or skipped, so an impossible jump counts as a teleport too.
            if (s.Teleported || (count > 0 && s.Time > At(0).Time && (s.Head - At(0).Head).magnitude > 3f + 30f * (s.Time - At(0).Time))) { count = 0; newest = -1; }
            if (count > 0 && s.Time <= At(0).Time)
            {
                if (At(0).Time - s.Time > 2f) Clear(); // the sender restarted its clock
                else return;                          // old or duplicate
            }
            float seen = now - s.Time;
            if (!synced) { offset = seen; synced = true; }
            else
            {
                float error = seen - offset;
                // Follow the fastest packets quickly and slow ones slowly: the minimum is the true one-way offset.
                offset += error * (error < 0f ? 0.25f : 0.02f);
                jitter = Mathf.Lerp(jitter, Mathf.Abs(error), 0.08f);
            }
            if (count > 0) interval = Mathf.Lerp(interval, Mathf.Clamp(s.Time - At(0).Time, 0.01f, 0.25f), 0.1f);
            newest = (newest + 1) % Capacity;
            ring[newest] = s;
            if (count < Capacity) count++;
            lastArrival = now;
        }

        /// <summary>Pose to draw at local time now.</summary>
        public bool Sample(float now, float dt, out RigSnapshot pose)
        {
            pose = default;
            if (count == 0) return false;
            Silence = now - lastArrival;
            float want = Mathf.Clamp(interval * 1.2f + jitter * 2.5f, MinDelay, MaxDelay);
            delay = Mathf.MoveTowards(delay, want, dt * 0.08f); // too slow to notice as a change of pace
            float t = now - offset - delay;

            RigSnapshot last = At(0);
            if (t >= last.Time)
            {
                float ahead = Mathf.Min(t - last.Time, MaxExtrapolate);
                // Ease the prediction out so a lost connection drifts to a stop instead of gliding into a wall.
                Vector3 drift = last.Velocity * (ahead * (1f - 0.5f * ahead / MaxExtrapolate));
                pose = last;
                pose.Head += drift; pose.Left += last.LeftTouching ? Vector3.zero : drift; pose.Right += last.RightTouching ? Vector3.zero : drift;
                pose.Time = t;
                return true;
            }
            int i = 1;
            while (i < count && At(i).Time > t) i++;
            if (i >= count) { pose = At(count - 1); return true; }
            RigSnapshot a = At(i), b = At(i - 1);
            float span = b.Time - a.Time, k = Mathf.Clamp01((t - a.Time) / span);
            pose = b;
            pose.Time = t;
            pose.Head = Hermite(a.Head, a.Velocity, b.Head, b.Velocity, span, k);
            pose.Left = pose.Head + Vector3.Lerp(a.Left - a.Head, b.Left - b.Head, k);
            pose.Right = pose.Head + Vector3.Lerp(a.Right - a.Head, b.Right - b.Head, k);
            // A planted hand must look planted, whatever the body does between updates.
            if (a.LeftTouching && b.LeftTouching) pose.Left = Vector3.Lerp(a.Left, b.Left, k);
            if (a.RightTouching && b.RightTouching) pose.Right = Vector3.Lerp(a.Right, b.Right, k);
            pose.HeadRotation = Quaternion.Slerp(a.HeadRotation, b.HeadRotation, k);
            pose.LeftRotation = Quaternion.Slerp(a.LeftRotation, b.LeftRotation, k);
            pose.RightRotation = Quaternion.Slerp(a.RightRotation, b.RightRotation, k);
            pose.LeftFingers = FingerPose.Lerp(a.LeftFingers, b.LeftFingers, k);
            pose.RightFingers = FingerPose.Lerp(a.RightFingers, b.RightFingers, k);
            pose.Voice = Mathf.Lerp(a.Voice, b.Voice, k);
            pose.Velocity = Vector3.Lerp(a.Velocity, b.Velocity, k);
            return true;
        }

        static Vector3 Hermite(Vector3 p0, Vector3 v0, Vector3 p1, Vector3 v1, float span, float k)
        {
            // Velocities that disagree with the distance covered mean a collision happened: a straight line is safer.
            Vector3 chord = p1 - p0;
            float reach = (v0.magnitude + v1.magnitude) * 0.5f * span;
            if (reach > chord.magnitude * 2.5f + 0.05f) return p0 + chord * k;
            float k2 = k * k, k3 = k2 * k;
            return p0 * (2f * k3 - 3f * k2 + 1f) + v0 * (span * (k3 - 2f * k2 + k)) + p1 * (3f * k2 - 2f * k3) + v1 * (span * (k3 - k2));
        }
    }
}
