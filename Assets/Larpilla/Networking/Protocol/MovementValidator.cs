using UnityEngine;

namespace Larpilla.Protocol
{
    public enum Violation : byte { None, Malformed, Speed, Reach, Teleport, OutOfWorld, Flood }

    /// <summary>
    /// The host's opinion of whether a player's movement is possible. Judges distance covered against a budget rather
    /// than single frames, so lag spikes that arrive as a burst are forgiven and steady speed hacks are not.
    /// </summary>
    public sealed class MovementValidator
    {
        /// <summary>Fastest honest sustained speed: a chaser's launch limit plus a margin for falls and launch pads.</summary>
        public float MaxSpeed = 12.5f;
        /// <summary>Falling is bounded by the solver's terminal speed instead.</summary>
        public float MaxFall = 26f;
        public float MaxReach = 1.32f;
        public float Burst = 5f;
        public float WorldRadius = 480f;
        /// <summary>Strikes needed before the host acts. They fade by one every few seconds.</summary>
        public float Limit = 10f;

        const float Forgive = 0.35f; // strikes per second
        RigSnapshot last;
        bool has, allowTeleport = true;
        float budget, fall, drop, lastSeen, windowStart;
        int inWindow;

        public float Strikes { get; private set; }
        public bool ShouldRemove => Strikes >= Limit;
        /// <summary>Last snapshot that passed. The host uses this one for tag distance checks.</summary>
        public RigSnapshot Trusted => last;

        /// <summary>Call when the host itself moves the player: spawn, respawn, map change.</summary>
        public void ExpectTeleport() => allowTeleport = true;

        public Violation Check(in RigSnapshot s, float now)
        {
            if (has) Strikes = Mathf.Max(0f, Strikes - (now - lastSeen) * Forgive);
            lastSeen = now;
            if (now - windowStart > 1f) { windowStart = now; inWindow = 0; }
            if (++inWindow > 90) return Strike(Violation.Flood, 1f);
            if (Bad(s.Head) || Bad(s.Left) || Bad(s.Right)) return Strike(Violation.Malformed, 4f);
            if (s.Head.magnitude > WorldRadius) return Strike(Violation.OutOfWorld, 3f);
            if ((s.Left - s.Head).magnitude > MaxReach || (s.Right - s.Head).magnitude > MaxReach) return Strike(Violation.Reach, 1f);
            if (!has) { Accept(s); allowTeleport = false; return Violation.None; }

            // Time claimed by the sender may not outrun the host's clock: that is how speed hacks hide.
            float claimed = Mathf.Clamp(s.Time - last.Time, 0f, 1f);
            if (claimed <= 0f) return Violation.None; // reordered packet, ignored by the buffer as well
            Vector3 move = s.Head - last.Head;
            if (allowTeleport && s.Teleported) { Accept(s); allowTeleport = false; budget = Burst; return Violation.None; }
            // Height lost buys speed: a long slide may honestly go much faster than anyone can run.
            drop = drop * Mathf.Exp(-claimed * 0.2f) + Mathf.Max(0f, -move.y);
            budget = Mathf.Min(Burst, budget + (MaxSpeed + Mathf.Min(14f, Mathf.Sqrt(12f * drop))) * claimed);
            fall = Mathf.Min(Burst, fall + MaxFall * claimed);
            float flat = new Vector2(move.x, move.z).magnitude + Mathf.Max(0f, move.y), down = Mathf.Max(0f, -move.y);
            if (flat > Burst * 1.6f || down > Burst * 2.4f) { bool lie = !s.Teleported; Resync(s); return Strike(lie ? Violation.Teleport : Violation.Speed, 4f); }
            budget -= flat;
            fall -= down;
            if (budget < 0f || fall < 0f) { budget = Mathf.Max(budget, 0f); fall = Mathf.Max(fall, 0f); Resync(s); return Strike(Violation.Speed, 1f); }
            Accept(s);
            return Violation.None;
        }

        /// <summary>Could this player's hand have touched that player just now? Allows for the delay both are seen with.</summary>
        public static bool CanTouch(in RigSnapshot actor, in RigSnapshot subject, float latency)
        {
            const float Body = 0.42f, Hand = 0.12f;
            float slack = Body + Hand + Mathf.Clamp(latency, 0f, 0.3f) * (actor.Velocity - subject.Velocity).magnitude + 0.25f;
            return Near(actor.Left, subject, slack) || Near(actor.Right, subject, slack);
        }

        static bool Near(Vector3 hand, in RigSnapshot subject, float range)
        {
            Vector3 torso = subject.Head + Vector3.down * 0.35f, d = torso - subject.Head;
            float t = Mathf.Clamp01(Vector3.Dot(hand - subject.Head, d) / d.sqrMagnitude);
            return (hand - (subject.Head + d * t)).magnitude <= range;
        }

        void Accept(in RigSnapshot s) { last = s; has = true; }
        void Resync(in RigSnapshot s) { last = s; has = true; }
        Violation Strike(Violation v, float weight) { Strikes += weight; return v; }
        static bool Bad(Vector3 v) { float m = v.sqrMagnitude; return float.IsNaN(m) || float.IsInfinity(m); }
    }

    /// <summary>Who needs whose movement, and how often. Nearby players get every update, distant ones a trickle.</summary>
    public static class InterestPolicy
    {
        public const float FullRate = 24f;
        public static float RateFor(Vector3 viewer, Vector3 subject)
        {
            float d = (viewer - subject).magnitude;
            return d < 18f ? FullRate : d < 40f ? 12f : d < 90f ? 8f : 3f;
        }
        /// <summary>Phase-shifted so a crowd's low-rate updates do not all land on the same tick.</summary>
        public static bool IsDue(int tick, int subjectIndex, float rate) { int every = Mathf.Max(1, Mathf.RoundToInt(FullRate / rate)); return (tick + subjectIndex) % every == 0; }
    }
}
