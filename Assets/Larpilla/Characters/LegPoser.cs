using UnityEngine;

namespace Larpilla.Characters
{
    /// <summary>Finds something a foot can stand on between two points.</summary>
    public interface IFooting { bool Find(Vector3 from, Vector3 to, out Vector3 point, out Vector3 normal); }

    /// <summary>
    /// Moves a pair of clip-on legs. They carry nobody: the ape still gets about on its hands, and the legs make sense
    /// of that. Feet hold their place on a floor or a wall and step after the body, dangle and swing in the air, and
    /// stretch out in front once their owner has sat still for a while. Plain arrays in world space, like ApePoser.
    /// </summary>
    public sealed class LegPoser
    {
        /// <summary>Thigh, Knee, Shin, Foot, Toes. The knee is a helper that turns half as far as the shin.</summary>
        public const int PerLeg = 5;
        /// <summary>Joint positions of the standing legs, left leg first, for an ape at the origin facing +Z.</summary>
        public readonly Vector3[] Bind = new Vector3[PerLeg * 2];
        /// <summary>World position of each joint and its rotation away from the bind pose.</summary>
        public readonly Vector3[] Position = new Vector3[PerLeg * 2];
        public readonly Quaternion[] Turn = new Quaternion[PerLeg * 2];

        const float StepAt = 0.085f, TooFast = 3.6f, SlowAgain = 2.8f, RestAfter = 4f;
        static readonly Vector3 Toe = new Vector3(0f, 0f, 0.145f), Heel = new Vector3(0f, 0f, -0.045f); // ends of the sole, seen from the ankle, before Sole is taken off

        sealed class Leg
        {
            public float Side, Thigh, Shin, Sole; public int First;
            public Vector3 Ankle, Speed, Spot, From, Point, Normal; public Quaternion Foot = Quaternion.identity, FromTurn;
            public bool Planted, Footing; public float Step = 1f, Length, Look;
            public float Reach => (Thigh + Shin) * 0.995f;
        }
        readonly Leg left = new Leg { Side = -1f }, right = new Leg { Side = 1f, First = PerLeg };
        bool started, rushing; float still, rest, clock;

        /// <summary>Call once after filling Bind.</summary>
        public void Prepare()
        {
            foreach (var l in new[] { left, right }) { Vector3 hip = Bind[l.First], knee = Bind[l.First + 2], ankle = Bind[l.First + 3]; l.Thigh = (knee - hip).magnitude; l.Shin = (ankle - knee).magnitude; l.Sole = ankle.y; }
            for (int i = 0; i < Bind.Length; i++) { Position[i] = Bind[i]; Turn[i] = Quaternion.identity; }
        }

        /// <summary>Forget motion history after a teleport.</summary>
        public void Reset() { started = false; }
        public bool OnFeet => left.Planted && right.Planted;
        public bool Resting => rest > 0.5f;

        /// <summary>hips and turn are the ape's hip bone, hipsBind where that bone sits in the bind pose, facing which way the ape faces on level ground.</summary>
        public void Solve(Vector3 hips, Quaternion turn, Vector3 hipsBind, Quaternion facing, Vector3 velocity, IFooting world, float dt)
        {
            dt = Mathf.Clamp(dt, 0.0005f, 0.1f); clock += dt; float speed = velocity.magnitude; rushing = speed > (rushing ? SlowAgain : TooFast);
            still = left.Planted && right.Planted && left.Normal.y > 0.8f && speed < 0.4f ? still + dt : 0f; rest = Mathf.MoveTowards(rest, still > RestAfter ? 1f : 0f, dt * 5f);
            Move(left, right, hips + turn * (Bind[left.First] - hipsBind), turn, facing, velocity, world, dt); Move(right, left, hips + turn * (Bind[right.First] - hipsBind), turn, facing, velocity, world, dt); started = true;
        }

        void Move(Leg l, Leg other, Vector3 socket, Quaternion turn, Quaternion facing, Vector3 velocity, IFooting world, float dt)
        {
            if (started && (l.Ankle - socket).sqrMagnitude > 0.36f) started = false; // carried off somewhere: start over there
            if ((l.Look -= dt) <= 0f || !started) { l.Look = 0.04f; Search(l, socket, facing, velocity, world); }
            Vector3 outward = facing * new Vector3(l.Side, 0f, 0f), ahead = facing * Vector3.forward, n = l.Normal, home = default, pole; Quaternion stand = facing; bool wall = l.Footing && n.y < 0.5f;
            float height = l.Footing ? Vector3.Dot(socket - l.Point, n) : 9f; bool canStand = l.Footing && height < l.Reach + l.Sole;
            if (l.Footing)
            {   // where this foot would like to be: folded out in front when the body is low, straight below when there is room
                Vector3 toes = Along(wall ? Vector3.up : ahead, n, ahead), aside = Along(outward, n, outward); float drop = Mathf.Max(0f, height - l.Sole), bend = Mathf.Lerp(Mathf.Lerp(0.165f, 0.226f, rest), l.Reach, drop / l.Reach), away = Mathf.Sqrt(Mathf.Max(0f, bend * bend - drop * drop));
                home = socket - n * drop + (wall ? (aside * 0.62f - toes * 0.78f) : (toes * 0.90f + aside * Mathf.Lerp(0.42f, 0.30f, rest)).normalized) * away;
                stand = Quaternion.LookRotation(toes, n) * Quaternion.Euler(-58f * rest, l.Side * (wall ? 24f : 16f), 0f); if (rest > 0.9f) stand *= Quaternion.Euler(0f, 0f, l.Side * -14f + 5f * Mathf.Sin(clock * 1.9f + l.Side)); // settled down: the feet loll and wag a little
            }
            if (!started) { l.Speed = velocity; l.Step = 1f; l.Planted = canStand && !rushing; l.Ankle = l.Spot = l.Planted ? home : socket + Vector3.down * 0.2f; l.Foot = stand; l.From = l.Ankle; l.FromTurn = l.Foot; }

            if (canStand && !rushing)
            {
                Vector3 going = velocity - n * Vector3.Dot(velocity, n); float pace = going.magnitude;
                if (!l.Planted || l.Step >= 1f && Due(l, other, socket, home, stand)) { l.Planted = true; l.Step = 0f; l.Length = Mathf.Lerp(0.15f, 0.08f, pace / 2.5f) * (rest > 0f ? 1.6f : 1f); l.From = l.Ankle; l.FromTurn = l.Foot; }
                if (l.Step < 1f)
                {   // a step: up, over and down a little ahead of where it is wanted, because the body keeps moving
                    l.Step = Mathf.Min(1f, l.Step + dt / l.Length); float s = l.Step * l.Step * (3f - 2f * l.Step), arc = Mathf.Sin(l.Step * Mathf.PI); l.Spot = home + going * Mathf.Min(0.10f, StepAt / Mathf.Max(pace, 0.01f));
                    l.Ankle = Vector3.Lerp(l.From, l.Spot, s) + n * (arc * (0.035f + 0.012f * Mathf.Min(pace, 3f))); l.Foot = Quaternion.Slerp(l.FromTurn, stand, s) * Quaternion.Euler(Mathf.Sin(l.Step * Mathf.PI * 2f) * (wall ? 12f : 26f), 0f, 0f);
                }
                else { l.Ankle = l.Spot; if (rest > 0f) { float k = 1f - Mathf.Exp(-dt * 9f); l.Spot = Vector3.Lerp(l.Spot, home, k); l.Foot = Quaternion.Slerp(l.Foot, stand, k); } }
                l.Speed = velocity;
            }
            else
            {   // nothing to stand on, or going too fast for it: a weight on a string, dragged a little by the air
                l.Planted = false; l.Step = 1f; Quaternion hang = Quaternion.Slerp(facing, turn, 0.6f); float kick = Mathf.Sin(clock * 2.1f + l.Side * 1.4f);
                Vector3 want = socket + hang * new Vector3(l.Side * 0.016f, -0.205f + 0.012f * kick, 0.030f + 0.028f * kick); float gap = height - l.Sole - 0.03f;
                if (gap < 0.2f)
                {   // no room to hang: reaching forward for a landing, streaming out behind at speed
                    Vector3 going = velocity - n * Vector3.Dot(velocity, n), way = Along(outward * 0.45f + ahead * 0.85f - going * 0.45f, n, outward); gap = Mathf.Max(0f, gap); want = socket - n * gap + way * Mathf.Sqrt(0.0441f - gap * gap);
                }
                int parts = Mathf.CeilToInt(dt * 90f); float t = dt / parts;
                for (int i = 0; i < parts; i++) { l.Speed += ((want - l.Ankle) * 150f - (l.Speed - velocity) * 11f - l.Speed * 3f) * t; l.Ankle += l.Speed * t; }
                Vector3 to = l.Ankle - socket; float far = to.magnitude; if (far > l.Reach) { to /= far; l.Ankle = socket + to * l.Reach; float pull = Vector3.Dot(l.Speed - velocity, to); if (pull > 0f) l.Speed -= to * pull; }
                Quaternion droop = Turn[l.First + 2] * Quaternion.Euler(30f, l.Side * 8f, 0f); if (l.Footing) droop = Quaternion.Slerp(stand * Quaternion.Euler(24f, 0f, 0f), droop, Mathf.InverseLerp(0.14f, 0.34f, height)); // flat enough to clear ground this close
                l.Foot = Quaternion.Slerp(l.Foot, droop, 1f - Mathf.Exp(-dt * 13f));
            }

            if (l.Footing)
            {   // whatever happened above, no part of the sole goes through what it stands on
                float sunk = Sunk(l, n); for (int i = 0; i < 4 && sunk > 0.01f && !l.Planted; i++) { l.Foot = Quaternion.Slerp(l.Foot, stand, 0.4f); sunk = Sunk(l, n); }
                if (sunk > 0f) { l.Ankle += n * sunk; float into = Vector3.Dot(l.Speed, n); if (!l.Planted && into < 0f) l.Speed -= n * into; }
            }
            float low = l.Footing ? 1f - Mathf.InverseLerp(0.10f, 0.26f, height) : 0f; pole = wall ? n * 0.55f + outward * 0.75f + Vector3.up * 0.35f : Vector3.Lerp(turn * new Vector3(l.Side * 0.18f, 0f, 1f), facing * new Vector3(l.Side * 0.55f, Mathf.Lerp(0.75f, 0.45f, rest), 0.75f), low);
            Bend(l, socket, pole, turn);
        }

        /// <summary>Looks for a floor below this hip, then for a wall in front of it.</summary>
        static void Search(Leg l, Vector3 socket, Quaternion facing, Vector3 velocity, IFooting world)
        {
            Vector3 from = socket + facing * new Vector3(l.Side * 0.03f, 0.04f, 0.05f); l.Footing = world.Find(from, from + Vector3.down * (0.40f + 0.1f * Mathf.Max(0f, -velocity.y)), out Vector3 p, out Vector3 n) && n.y > 0.5f;
            if (!l.Footing) l.Footing = world.Find(socket, socket + facing * new Vector3(l.Side * 0.05f, -0.07f, 0.29f), out p, out n) && n.y > -0.4f && Vector3.Dot(n, facing * Vector3.forward) < -0.3f;
            if (l.Footing) { l.Point = p; l.Normal = n; } else l.Normal = Vector3.up;
        }

        /// <summary>Metres the deepest end of the sole is below the surface.</summary>
        static float Sunk(Leg l, Vector3 n) { Vector3 sole = l.Ankle - l.Point - l.Foot * Vector3.up * l.Sole; return -Mathf.Min(Vector3.Dot(sole + l.Foot * Toe, n), Vector3.Dot(sole + l.Foot * Heel, n)); }

        /// <summary>Time to pick this foot up? One at a time, unless it is badly behind.</summary>
        static bool Due(Leg l, Leg other, Vector3 socket, Vector3 home, Quaternion stand)
        {
            float off = (l.Spot - home).magnitude; if (off > 0.30f) return true;
            bool strained = (l.Spot - socket).magnitude > l.Reach * 1.02f; if (off < StepAt && !strained && Quaternion.Angle(l.Foot, stand) < 38f) return false;
            return other.Step >= 1f || !other.Planted || off > StepAt * 1.6f;
        }

        static Vector3 Along(Vector3 v, Vector3 n, Vector3 otherwise) { v -= n * Vector3.Dot(v, n); if (v.sqrMagnitude < 1e-4f) { v = otherwise - n * Vector3.Dot(otherwise, n); if (v.sqrMagnitude < 1e-4f) v = Vector3.Cross(n, Vector3.right); } return v.normalized; }

        /// <summary>Two bones from the hip to the ankle, bent towards the pole, with the foot and toes on the end.</summary>
        void Bend(Leg l, Vector3 socket, Vector3 pole, Quaternion turn)
        {
            Vector3 d = l.Ankle - socket; float q = d.magnitude; d = q > 1e-4f ? d / q : Vector3.down; q = Mathf.Clamp(q, 0.025f, l.Reach); Vector3 ankle = socket + d * q; pole = Along(pole, d, turn * Vector3.forward);
            float a = (l.Thigh * l.Thigh - l.Shin * l.Shin + q * q) / (2f * q), h = Mathf.Sqrt(Mathf.Max(0f, l.Thigh * l.Thigh - a * a)); Vector3 knee = socket + d * a + pole * h, hinge = Vector3.Cross(pole, d);
            Quaternion Swing(Vector3 way, Vector3 bind) => Quaternion.LookRotation(way, Vector3.Cross(way, hinge)) * Quaternion.Inverse(Quaternion.LookRotation(bind, Vector3.forward)); int f = l.First;
            Position[f] = socket; Position[f + 1] = Position[f + 2] = knee; Position[f + 3] = ankle; Position[f + 4] = ankle + l.Foot * (Bind[f + 4] - Bind[f + 3]);
            Turn[f] = Swing(knee - socket, Bind[f + 2] - Bind[f]); Turn[f + 2] = Swing(ankle - knee, Bind[f + 3] - Bind[f + 2]); Turn[f + 1] = Quaternion.Slerp(Turn[f], Turn[f + 2], 0.5f); Turn[f + 3] = l.Foot;
            // toes stay flat while the heel comes up, and curl a little in the air
            float tip = l.Footing && l.Planted ? Mathf.Clamp(Mathf.Asin(Mathf.Clamp(Vector3.Dot(l.Foot * Vector3.forward, l.Normal), -1f, 1f)) * Mathf.Rad2Deg, -40f, 8f) : 10f; Turn[f + 4] = l.Foot * Quaternion.Euler(tip * (1f - rest), 0f, 0f);
        }
    }
}
