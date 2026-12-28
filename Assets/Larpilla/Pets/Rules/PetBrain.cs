using System;
using Larpilla.Locomotion;
using UnityEngine;
using Random = System.Random;

namespace Larpilla.Pets
{
    public enum PetMood : byte { Follow, Sit, Look, Wander, Trick, Sleep, Happy, Startled, Swim, Eat, Leap, Ride, Held }

    /// <summary>What a pet knows about the ape it belongs to.</summary>
    public struct PetOwner { public Vector3 Head, Pace, Back; public float Yaw; }

    /// <summary>
    /// Decides where a pet goes and takes it there. It keeps to where you can see it, and never gets lost: when you run off or climb, it
    /// jumps on your back and holds on, and hops down again when you rest. It walks on the same world your hands push against.
    /// </summary>
    public sealed class PetBrain
    {
        public const float Gravity = 12f, LeapTime = 0.40f, Comfort = 1.05f;
        public readonly PetKind Kind; readonly ILocomotionWorld world; readonly Random dice;
        /// <summary>Where its feet are, how fast it goes, and where it looks.</summary>
        public Vector3 At, Pace; public float Yaw; public bool Standing; public PetMood Mood { get; private set; } = PetMood.Ride; public float Since { get; private set; }
        /// <summary>How long the owner has not gone anywhere, and which trick is next.</summary>
        public float Rested { get; private set; } public int Trick { get; private set; } public int Leaps { get; private set; }
        float still, away, next, pause, blocked, idleFor, side = 1f, unseen; int tries; Vector3 from, to, goal; bool toBack, goalSet; float bestLeft;

        public PetBrain(PetKind kind, ILocomotionWorld world, int seed) { Kind = kind; this.world = world; dice = new Random(seed); }
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble(); void Set(PetMood m, float hold = 0f) { Mood = m; Since = 0f; next = hold; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z); static Vector3 Ahead(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad)); static float Facing(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        bool Resting => Mood == PetMood.Sit || Mood == PetMood.Look || Mood == PetMood.Trick || Mood == PetMood.Sleep || Mood == PetMood.Happy || Mood == PetMood.Startled || Mood == PetMood.Eat;

        // ---- what others do to it ----
        /// <summary>Somebody strokes it.</summary>
        public void Stroke() { if (Mood == PetMood.Ride || Mood == PetMood.Leap || Mood == PetMood.Held) return; if (Mood == PetMood.Happy) next = Since + 1.4f; else Set(PetMood.Happy, 1.4f); }
        public void Startle() { if (!Standing || Mood == PetMood.Startled || Mood == PetMood.Ride || Mood == PetMood.Held) return; Set(PetMood.Startled, 0.9f); Pace = new Vector3(0f, 2.2f, 0f); Standing = false; }
        /// <summary>Somebody asked for a trick. Not while it holds on to somebody's back.</summary>
        public bool Show(int trick) { if (Mood == PetMood.Ride || Mood == PetMood.Leap || Mood == PetMood.Held || Mood == PetMood.Swim) return false; Trick = trick; Set(PetMood.Trick, 2.2f); return true; }
        /// <summary>At night they sleep more. And if there is another pet about, that is more interesting to look at than we are.</summary>
        public bool Night; public Vector3? Friend; /// <summary>It rains, and this one loves rain.</summary>
        public bool Merry;
        public void Feed() { if (Mood != PetMood.Ride && Mood != PetMood.Held) Set(PetMood.Eat, 1.8f); }
        public void Hold(Vector3 at, float yaw) { if (Mood != PetMood.Held) Set(PetMood.Held); At = at; Yaw = yaw; Pace = Vector3.zero; Standing = false; }
        public void Let(Vector3 pace) { if (Mood != PetMood.Held) return; Set(PetMood.Follow); Pace = Vector3.ClampMagnitude(pace, 9f); still = 0f; away = -1.2f; }
        /// <summary>Straight on the back, for somebody who has just arrived somewhere.</summary>
        public void Jump(in PetOwner o) { Set(PetMood.Ride); At = o.Back; Yaw = o.Yaw; still = away = 0f; }

        // ---- every moment ----
        public void Step(float dt, in PetOwner o, float water = -1000f)
        {
            Since += dt; if (Mood == PetMood.Held) return; bool ground = world.Sweep(o.Head, 0.08f, Vector3.down, 3f, out var g) && g.Normal.y > 0.5f; float high = ground ? g.Distance : 99f, pace = o.Pace.magnitude; bool wet = o.Head.y - high < water;
            still = pace < 0.9f && high < 0.85f && !wet ? still + dt : 0f; Rested = pace < 0.5f ? Rested + dt : 0f; Vector3 gap = Flat(o.Head - At); float far = gap.magnitude; bool lost = far > 3.4f || pace > Kind.Speed * 1.05f && far > 1.4f || high > 1.5f || Mathf.Abs(o.Head.y - high - At.y) > 1.5f && far > 0.4f; away = lost ? away + dt : Mathf.Min(0f, away + dt * 2f);
            if (Mood == PetMood.Ride) { At = o.Back; Yaw = o.Yaw; Pace = o.Pace; Standing = false; if (still > 0.55f && Spot(o, out Vector3 down)) Leap(down, false); return; }
            if (Mood == PetMood.Leap) { float k = Mathf.Clamp01(Since / LeapTime); if (toBack) to = o.Back; Vector3 was = At; At = Vector3.Lerp(from, to, k) + Vector3.up * (0.42f * 4f * k * (1f - k)); if (dt > 0f) Pace = (At - was) / dt; if ((to - from).sqrMagnitude > 0.01f) Turn(Facing(to - from), 720f, dt); if (k >= 1f) { if (toBack) Set(PetMood.Ride); else { Set(PetMood.Follow); Pace = Vector3.zero; Standing = true; goalSet = false; tries = 0; blocked = 0f; } } return; }
            if (away > 0.45f) { Leap(o.Back, true); return; }
            Vector3 centre = At + Vector3.up * (Kind.Radius + 0.01f); bool swim = At.y + Kind.Radius < water;

            // where to: beside you, a little ahead, where you can see it
            Vector3 way = Vector3.zero; float want = 0f; if (Mood == PetMood.Wander) { way = Flat(goal - At); want = way.magnitude > 0.10f ? 0.9f : 0f; if (want == 0f || Since > 3.5f) Set(PetMood.Follow, 0f); }
            else if (Resting) { if (far > 2.1f && Mood != PetMood.Startled) Set(PetMood.Follow); }
            else
            {
                Vector3 dir = pace > 0.8f ? Flat(o.Pace).normalized : Ahead(o.Yaw); if (dir.sqrMagnitude < 0.5f) dir = Ahead(o.Yaw); Vector3 right = new Vector3(dir.z, 0f, -dir.x); float s = Vector3.Dot(At - o.Head, right); if (Mathf.Abs(s) > 0.35f) side = Mathf.Sign(s);
                Vector3 view = Flat(At - o.Head); bool seen = Vector3.Dot(view.normalized, Ahead(o.Yaw)) > 0.25f && view.magnitude > 0.55f && view.magnitude < 1.9f; unseen = seen ? 0f : unseen + dt; if (pace > 0.8f) { goal = o.Head + dir * (0.75f + pace * 0.12f) + right * (side * 0.60f); goalSet = true; } else if (!goalSet || unseen > 1.1f) { goal = o.Head + (Ahead(o.Yaw) * 0.79f + new Vector3(Ahead(o.Yaw).z, 0f, -Ahead(o.Yaw).x) * (side * 0.62f)) * Comfort; goalSet = true; unseen = 0f; bestLeft = 99f; }
                way = Flat(goal - At); float left = way.magnitude; want = left < 0.14f ? 0f : Mathf.Clamp(left * 3.2f, 0.7f, Kind.Speed); if (want == 0f && pace < 0.6f && Standing) Idle(o); if (left < bestLeft - 0.10f) { bestLeft = left; tries = 0; }
            }
            if (Mood == PetMood.Startled && Since > next || Mood != PetMood.Sleep && Mood != PetMood.Follow && Mood != PetMood.Wander && Mood != PetMood.Swim && Since > next) Set(PetMood.Follow); if (swim && Mood != PetMood.Happy) { if (Mood != PetMood.Swim) Set(PetMood.Swim); want *= 0.55f; } else if (Mood == PetMood.Swim) Set(PetMood.Follow);
            Move(way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.zero, way.magnitude, want, water, swim, dt);
            // it looks where it goes, or at you
            float to_ = want > 0f && Flat(Pace).magnitude > 0.2f ? Facing(Flat(Pace)) + (Kind.Gait == Gait.Scuttle ? 90f * side : 0f) : Mood == PetMood.Sleep || Mood == PetMood.Trick ? Yaw : Facing((Mood == PetMood.Look && Friend.HasValue ? Friend.Value : o.Head) - At); if (want > 0f || Mathf.Abs(Mathf.DeltaAngle(Yaw, to_)) > 35f || turning) { turning = Mathf.Abs(Mathf.DeltaAngle(Yaw, to_)) > 4f; Turn(to_, want > 0f ? 540f : 200f, dt); }
            if (tries > 3) { tries = 0; if (far > 1.7f) Leap(o.Back, true); else { goal = At; Set(PetMood.Sit, Dice(2f, 4f)); } }
        }
        bool turning; void Turn(float yaw, float pace, float dt) => Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, pace * dt);
        void Leap(Vector3 where, bool back) { from = At; to = where; toBack = back; Set(PetMood.Leap); away = still = 0f; tries = 0; Leaps++; }

        /// <summary>What to do with a quiet moment.</summary>
        void Idle(in PetOwner o)
        {
            if (Mood == PetMood.Follow && Since < next) return; var n = Kind.Nature; float sleep = n.Sleep * (Rested > 45f ? 4f : Rested > 15f ? 1f : 0f) * (Night ? 2.5f : 1f) * (Merry ? 0f : 1f), show = n.Trick * (Merry ? 4f : 1f), all = n.Sit + n.Look + n.Wander + show + sleep, d = Dice(0f, all);
            if ((d -= n.Sit) < 0f) Set(PetMood.Sit, Dice(3f, 7f)); else if ((d -= n.Look) < 0f) Set(PetMood.Look, Dice(2f, 4f)); else if ((d -= show) < 0f) { Trick = dice.Next(3); Set(PetMood.Trick, 2.2f); } else if ((d -= sleep) < 0f) Set(PetMood.Sleep, 9f);
            else { float a = o.Yaw + Dice(-55f, 55f), r = Dice(0.8f, 1.7f); Vector3 p = o.Head + Ahead(a) * r; if (Free(o.Head, p, out Vector3 f) && Mathf.Abs(f.y - At.y) < 0.3f) { goal = f; Set(PetMood.Wander); } else Set(PetMood.Look, Dice(1f, 2f)); }
        }

        /// <summary>A place to stand near the owner, best where they look.</summary>
        bool Spot(in PetOwner o, out Vector3 at) { for (int i = 0; i < 8; i++) { float a = o.Yaw + side * new[] { 38f, -38f, 75f, -75f, 10f, 115f, -115f, 180f }[i]; if (Free(o.Head, o.Head + Ahead(a) * (i == 4 ? 1.2f : Comfort), out at)) return true; } at = default; return false; }
        /// <summary>Nothing in between, and ground under it.</summary>
        bool Free(Vector3 head, Vector3 p, out Vector3 at)
        {
            at = default; Vector3 way = p - head; float r = Kind.Radius; if (world.Sweep(head, r * 0.8f, way.normalized, way.magnitude, out _)) return false; if (!world.Sweep(p, r, Vector3.down, 1.5f, out var g) || g.Normal.y < 0.72f) return false; at = p + Vector3.down * (g.Distance + r); return true;
        }

        void Move(Vector3 dir, float left, float want, float water, bool swim, float dt)
        {
            float r = Kind.Radius; Vector3 start = At, flat = Flat(Pace); bool hop = Kind.Gait == Gait.Hop && !swim;
            if (Kind.Gait == Gait.Hover)
            {
                flat = Vector3.MoveTowards(flat, dir * want, 13f * dt); float floor = world.Sweep(At + Vector3.up * 0.4f, r, Vector3.down, 2.5f, out var under) ? At.y + 0.4f - under.Distance - r : At.y - 0.5f; floor = Mathf.Max(floor, water); float lift = floor + 0.34f; Pace = flat + Vector3.up * Mathf.Clamp((lift - At.y) * 6f, -3f, 3f); Standing = true;
            }
            else if (swim) { flat = Vector3.MoveTowards(flat, dir * want, 6f * dt); Pace = flat + Vector3.up * Mathf.Clamp((water - r * 0.9f - At.y) * 5f, -1.2f, 1.6f); Standing = false; }
            else if (Standing)
            {
                if (hop) { flat = Vector3.MoveTowards(flat, Vector3.zero, 30f * dt); pause -= dt; if (want > 0f && pause <= 0f) { float k = Mathf.Clamp01(want / Kind.Speed), up = Mathf.Lerp(1.8f, 2.9f, k), t = 2f * up / Gravity; flat = dir * Mathf.Min(want * 1.25f, left / t); Pace = flat + Vector3.up * up; Standing = false; pause = Mathf.Lerp(0.20f, 0.03f, k); } else Pace = flat; }
                else Pace = Vector3.MoveTowards(flat, dir * want, 18f * dt);
            }
            else { if (!hop && want > 0f) flat = Vector3.MoveTowards(flat, dir * want, 6f * dt); Pace = flat + Vector3.up * (Pace.y - Gravity * dt); }

            // along, against, and past things
            Vector3 c = At + Vector3.up * (r + 0.01f), go = Pace * dt; bool wall = false; for (int i = 0; i < 3 && go.sqrMagnitude > 1e-10f; i++)
            {
                float d = go.magnitude; Vector3 u = go / d; if (!world.Sweep(c, r, u, d + 0.004f, out var hit)) { c += go; break; } float t = Mathf.Max(0f, hit.Distance - 0.004f); c += u * Mathf.Min(t, d); go = u * Mathf.Max(0f, d - t); float into = Vector3.Dot(go, hit.Normal); if (into < 0f) go -= hit.Normal * into; float v = Vector3.Dot(Pace, hit.Normal); if (v < 0f) Pace -= hit.Normal * v; if (hit.Normal.y < 0.5f && hit.Normal.y > -0.3f) wall = true;
            }
            world.Depenetrate(ref c, r); At = c - Vector3.up * (r + 0.01f); if (Kind.Gait == Gait.Hover || swim) { Stuck(start, dir, want, wall, dt); return; }
            bool was = Standing; if (Pace.y <= 0.1f && world.Sweep(c, r * 0.94f, Vector3.down, was ? 0.16f : 0.03f, out var g) && g.Normal.y > 0.5f) { At += Vector3.down * Mathf.Max(0f, g.Distance - 0.01f - r * 0.06f); Standing = true; Pace.y = 0f; } else Standing = false;
            Stuck(start, dir, want, wall, dt);
        }
        /// <summary>In front of something: jump. A few times, and then never mind.</summary>
        void Stuck(Vector3 start, Vector3 dir, float want, bool wall, float dt)
        {
            float gone = Vector3.Dot(At - start, dir); blocked = want > 0.3f && (Standing || wall) && gone < want * dt * 0.25f ? blocked + dt : Mathf.Max(0f, blocked - dt * 2f); if (blocked < 0.13f || !Standing && Kind.Gait != Gait.Hover) return; blocked = 0f; tries++; if (Kind.Gait == Gait.Hover) { Pace += Vector3.up * 1.5f; At += Vector3.up * 0.02f; return; } Pace = dir * Mathf.Max(1.2f, want * 0.5f) + Vector3.up * Mathf.Min(3.4f + tries * 0.6f, 5f); Standing = false; pause = 0f;
        }
    }
}
