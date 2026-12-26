using UnityEngine;

namespace Larpilla.Characters
{
    public enum ApeBone
    {
        Root, Hips, Spine, Chest, Neck, Head,
        Clavicle_L, UpperArm_L, Forearm_L, Hand_L, Index1_L, Index2_L, Index3_L, Middle1_L, Middle2_L, Middle3_L, Thumb1_L, Thumb2_L, Thumb3_L,
        Clavicle_R, UpperArm_R, Forearm_R, Hand_R, Index1_R, Index2_R, Index3_R, Middle1_R, Middle2_R, Middle3_R, Thumb1_R, Thumb2_R, Thumb3_R,
        Eye_L, LidUpper_L, LidLower_L, Eye_R, LidUpper_R, LidLower_R,
        Count
    }

    /// <summary>What the poser needs to know each frame, in world space.</summary>
    public struct ApeTargets
    {
        public Vector3 Head, Left, Right, Velocity;
        public Quaternion HeadRotation, LeftRotation, RightRotation;
        public float LeftIndex, LeftGrip, LeftThumb, RightIndex, RightGrip, RightThumb;
        /// <summary>Height of the ground under the body, or far below when there is none in reach.</summary>
        public float Ground;
        /// <summary>Point the eyes rest on.</summary>
        public Vector3 LookAt;
        /// <summary>0 open, 1 shut.</summary>
        public float Blink;
    }

    /// <summary>
    /// Turns a head and two hands into a whole ape: a leaning torso, two-bone arms with sensible elbows, curling
    /// fingers, eyes. There are no legs: the round base hangs and swings in the air, rests on the ground, and tips
    /// back out of the way when the head comes down low. Works on plain arrays in world space, relative to the bind
    /// pose, so it does not care how an importer oriented the bones.
    /// </summary>
    public sealed class ApePoser
    {
        const int N = (int)ApeBone.Count, Fingers = 3;
        /// <summary>Bind pose joint positions, for a model standing at the origin facing +Z.</summary>
        public readonly Vector3[] Bind = new Vector3[N];
        /// <summary>World position of each joint and its rotation away from the bind pose.</summary>
        public readonly Vector3[] Position = new Vector3[N];
        public readonly Quaternion[] Turn = new Quaternion[N];

        readonly Arm left = new Arm(-1f), right = new Arm(1f);
        Vector3 bodyUp = Vector3.up, swing, swingVelocity, lastVelocity, smoothVelocity;
        float yaw;
        bool started;

        sealed class Arm
        {
            public readonly float Side; public int Clavicle, Upper, Fore, Hand, Finger;
            public float UpperLength, ForeLength; public Quaternion HandBasis; public Vector3 PalmOffset, ElbowHint, CurlAxis, ThumbAxis;
            public Arm(float side) { Side = side; }
        }

        /// <summary>Middle of the round base in the bind pose, and how far below it the body ends.</summary>
        static readonly Vector3 Base = new Vector3(0f, 0.325f, -0.01f); const float BaseRadius = 0.125f;

        /// <summary>Metres from the headset to the head joint, in head space.</summary>
        public Vector3 HeadOffset = new Vector3(0f, -0.085f, -0.075f);
        /// <summary>Metres from the controller to the wrist, in hand space.</summary>
        public Vector3 WristOffset = new Vector3(0f, 0f, -0.075f);

        static int I(ApeBone b) => (int)b;

        /// <summary>Call once after filling Bind.</summary>
        public void Prepare()
        {
            Setup(left, ApeBone.Clavicle_L); Setup(right, ApeBone.Clavicle_R);
            for (int i = 0; i < N; i++) { Position[i] = Bind[i]; Turn[i] = Quaternion.identity; }
        }

        void Setup(Arm a, ApeBone clavicle)
        {
            a.Clavicle = I(clavicle); a.Upper = a.Clavicle + 1; a.Fore = a.Clavicle + 2; a.Hand = a.Clavicle + 3; a.Finger = a.Clavicle + 4;
            a.UpperLength = (Bind[a.Fore] - Bind[a.Upper]).magnitude; a.ForeLength = (Bind[a.Hand] - Bind[a.Fore]).magnitude;
            // Two fat fingers and a thumb. Pointing means the gap between the two fingers points.
            Vector3 index = Bind[a.Finger], middle = Bind[a.Finger + 3], thumb = Bind[a.Finger + 6];
            Vector3 fwd = ((index + middle) * 0.5f - Bind[a.Hand]).normalized, across = (index - middle).normalized; // toward the thumb side
            Vector3 up = Vector3.Cross(fwd, across) * -a.Side;
            up = (up - fwd * Vector3.Dot(up, fwd)).normalized;
            a.HandBasis = Quaternion.LookRotation(fwd, up);
            a.CurlAxis = Vector3.Cross(up, fwd).normalized; // positive angles close the hand
            Vector3 tip = Bind[a.Finger + 8] - thumb;
            a.ThumbAxis = Vector3.Cross(tip.normalized, (index - thumb).normalized - up * 0.6f).normalized;
        }

        /// <summary>Forget motion history after a teleport.</summary>
        public void Reset() { started = false; }

        public void Solve(in ApeTargets t, float dt)
        {
            dt = Mathf.Clamp(dt, 0.0005f, 0.1f);
            Vector3 forward = t.HeadRotation * Vector3.forward, headUp = t.HeadRotation * Vector3.up;
            Vector3 flat = Flat(forward, headUp);
            float headYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            if (!started) { yaw = headYaw; bodyUp = Vector3.up; swing = swingVelocity = Vector3.zero; smoothVelocity = lastVelocity = t.Velocity; }

            // The torso faces where the head looks, tugged by the hands, and lags a little so glances stay glances.
            Vector3 mid = (t.Left + t.Right) * 0.5f - t.Head, reach = new Vector3(mid.x, 0f, mid.z);
            Vector3 cross = t.Right - t.Left; Vector3 square = new Vector3(-cross.z, 0f, cross.x);
            Vector3 aim = flat + reach * 0.5f + (Vector3.Dot(square, flat) > 0f ? square * 0.6f : Vector3.zero);
            float want = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(yaw, want), limit = Mathf.DeltaAngle(yaw, headYaw);
            yaw += off * (1f - Mathf.Exp(-dt * 7f));
            if (Mathf.Abs(limit) > 65f) yaw += limit - Mathf.Sign(limit) * 65f;
            Quaternion facing = Quaternion.AngleAxis(yaw, Vector3.up);
            Vector3 fwd = facing * Vector3.forward;

            smoothVelocity = Vector3.Lerp(smoothVelocity, t.Velocity, 1f - Mathf.Exp(-dt * 10f));
            float run = Mathf.Clamp(Vector3.Dot(smoothVelocity, fwd) / 6f, -0.35f, 1f);
            float bow = Mathf.Clamp(-forward.y, -0.4f, 0.9f), low = Mathf.Clamp01((t.Head.y - Mathf.Min(t.Left.y, t.Right.y) - 0.30f) * 1.4f);
            float lean = 0.10f + 0.55f * Mathf.Max(0f, run) * low + 0.22f * run + 0.18f * bow;
            // The base may rest on the ground but not sink into it: with too little room under the head, it swings out behind.
            Vector3 joint = t.Head + t.HeadRotation * HeadOffset; float reachDown = Bind[I(ApeBone.Head)].y - Base.y, room = Mathf.Clamp((joint.y - t.Ground - BaseRadius) / reachDown, 0.2f, 1f);
            lean = Mathf.Max(lean, Mathf.Sqrt(1f - room * room) / room);
            Vector3 up = (Vector3.up + fwd * lean).normalized;
            bodyUp = started ? Vector3.Lerp(bodyUp, up, 1f - Mathf.Exp(-dt * 9f)).normalized : up;
            started = true;

            // Head first, then hang the torso from the neck.
            Position[I(ApeBone.Head)] = joint;
            Turn[I(ApeBone.Head)] = t.HeadRotation;
            Quaternion chest = Quaternion.LookRotation(Vector3.Cross(facing * Vector3.right, bodyUp), bodyUp);
            float free = Mathf.Clamp01((joint.y - reachDown - BaseRadius - t.Ground) / 0.12f); // 0 while the base has something to rest on
            Quaternion hips = Sway(t.Velocity, free, dt) * Quaternion.Slerp(chest, facing, 0.35f * free);
            Quaternion neck = Quaternion.Slerp(chest, t.HeadRotation, 0.45f), spine = Quaternion.Slerp(hips, chest, 0.6f);
            Hang(ApeBone.Neck, ApeBone.Head, neck); Hang(ApeBone.Chest, ApeBone.Neck, chest); Hang(ApeBone.Spine, ApeBone.Chest, spine); Hang(ApeBone.Hips, ApeBone.Spine, hips);
            Turn[0] = facing; Position[0] = Position[I(ApeBone.Hips)] + hips * (Bind[0] - Bind[I(ApeBone.Hips)]);

            SolveArm(left, chest, t.Left, t.LeftRotation, t.LeftIndex, t.LeftGrip, t.LeftThumb, dt);
            SolveArm(right, chest, t.Right, t.RightRotation, t.RightIndex, t.RightGrip, t.RightThumb, dt);
            SolveEyes(t);
        }

        static Vector3 Flat(Vector3 f, Vector3 up)
        {
            // Looking straight up or down, the crown or chin says which way we face.
            Vector3 v = Mathf.Abs(f.y) > 0.75f ? Vector3.Lerp(f, up * -Mathf.Sign(f.y), (Mathf.Abs(f.y) - 0.75f) * 4f) : f;
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        void Hang(ApeBone bone, ApeBone child, Quaternion turn) { int b = I(bone), c = I(child); Turn[b] = turn; Position[b] = Position[c] - turn * (Bind[c] - Bind[b]); }
        void Follow(int bone, int parent, Quaternion turn) { Position[bone] = Position[parent] + Turn[parent] * (Bind[bone] - Bind[parent]); Turn[bone] = turn; }

        void SolveArm(Arm a, Quaternion chest, Vector3 hand, Quaternion handRotation, float index, float grip, float thumb, float dt)
        {
            Vector3 wrist = hand + handRotation * WristOffset;
            // The shoulder blade gives the arm its last few centimetres.
            Follow(a.Clavicle, I(ApeBone.Chest), chest);
            Vector3 shoulder = Position[a.Clavicle] + chest * (Bind[a.Upper] - Bind[a.Clavicle]);
            Vector3 toWrist = wrist - shoulder;
            float full = a.UpperLength + a.ForeLength, dist = toWrist.magnitude;
            float shrug = Mathf.Clamp01((dist - full * 0.72f) / (full * 0.5f));
            Vector3 rest = (shoulder - Position[a.Clavicle]).normalized, pulled = Vector3.Lerp(rest, toWrist.normalized, 0.45f * shrug).normalized;
            Turn[a.Clavicle] = Quaternion.FromToRotation(rest, pulled) * chest;
            shoulder = Position[a.Clavicle] + Turn[a.Clavicle] * (Bind[a.Upper] - Bind[a.Clavicle]);
            toWrist = wrist - shoulder; dist = toWrist.magnitude;

            // Arms stretch a little rather than letting a hand leave the thing it is holding.
            float stretch = Mathf.Max(1f, dist / (full * 0.995f)), l1 = a.UpperLength * stretch, l2 = a.ForeLength * stretch;
            dist = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 0.02f, l1 + l2 - 0.0005f);
            Vector3 dir = toWrist.sqrMagnitude > 1e-8f ? toWrist.normalized : Vector3.down;
            float along = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist), height = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
            // Elbows point out and back, drop when the hand is high, and follow the roll of the hand.
            Vector3 outward = chest * new Vector3(a.Side, 0f, 0f), back = chest * Vector3.back;
            float raised = Mathf.Clamp(Vector3.Dot(dir, chest * Vector3.up), -1f, 1f);
            Vector3 hint = outward * (0.85f - 0.25f * raised) + back * 0.75f + chest * Vector3.down * (0.25f + 0.55f * Mathf.Max(0f, raised)) + handRotation * new Vector3(a.Side * 0.35f, 0f, -0.25f);
            hint -= dir * Vector3.Dot(hint, dir);
            hint = hint.sqrMagnitude > 1e-6f ? hint.normalized : outward;
            a.ElbowHint = a.ElbowHint == Vector3.zero ? hint : Vector3.Lerp(a.ElbowHint, hint, 1f - Mathf.Exp(-dt * 16f));
            Vector3 pole = a.ElbowHint - dir * Vector3.Dot(a.ElbowHint, dir);
            pole = pole.sqrMagnitude > 1e-6f ? pole.normalized : hint;
            Vector3 elbow = shoulder + dir * along + pole * height;

            Position[a.Upper] = shoulder; Position[a.Fore] = elbow; Position[a.Hand] = shoulder + dir * dist;
            if (stretch > 1f) Position[a.Hand] = wrist;
            Turn[a.Upper] = Aim(Turn[a.Clavicle], Bind[a.Fore] - Bind[a.Upper], elbow - shoulder);
            Turn[a.Fore] = Aim(Turn[a.Upper], Bind[a.Hand] - Bind[a.Fore], Position[a.Hand] - elbow);
            Turn[a.Hand] = handRotation * Quaternion.Inverse(a.HandBasis);
            // Share half of the wrist's roll with the forearm, as real bones do.
            Vector3 bone = (Position[a.Hand] - elbow).normalized;
            Turn[a.Fore] = Quaternion.Slerp(Quaternion.identity, Twist(Turn[a.Hand] * Quaternion.Inverse(Turn[a.Fore]), bone), 0.5f) * Turn[a.Fore];

            for (int f = 0; f < Fingers; f++)
            {
                bool isThumb = f == Fingers - 1; float curl = f == 0 ? index : isThumb ? thumb : grip;
                float relaxed = isThumb ? 6f : 14f, closed = isThumb ? 36f : 66f;
                Quaternion turn = Turn[a.Hand];
                int parent = a.Hand;
                for (int j = 0; j < 3; j++)
                {
                    int b = a.Finger + f * 3 + j;
                    float angle = Mathf.Lerp(relaxed * (j == 0 ? 0.6f : 1f), closed * (j == 2 ? 0.75f : 1f), curl);
                    Position[b] = Position[parent] + Turn[parent] * (Bind[b] - Bind[parent]);
                    turn = turn * Quaternion.AngleAxis(angle, isThumb ? a.ThumbAxis : a.CurlAxis);
                    Turn[b] = turn;
                    parent = b;
                }
            }
        }

        /// <summary>Turns a bone that was carried along by its parent so it points somewhere new, with the least twist.</summary>
        static Quaternion Aim(Quaternion carried, Vector3 bindDirection, Vector3 want) => Quaternion.FromToRotation(carried * bindDirection, want) * carried;

        static Quaternion Twist(Quaternion q, Vector3 axis)
        {
            float d = q.x * axis.x + q.y * axis.y + q.z * axis.z;
            var t = new Quaternion(axis.x * d, axis.y * d, axis.z * d, q.w);
            float m = Mathf.Sqrt(Quaternion.Dot(t, t));
            if (m < 1e-5f) return Quaternion.identity;
            if (t.w < 0f) m = -m;
            return new Quaternion(t.x / m, t.y / m, t.z / m, t.w / m);
        }

        /// <summary>The lower body trails behind like a heavy bag: a damped pendulum driven by how the body accelerates.</summary>
        Quaternion Sway(Vector3 velocity, float free, float dt)
        {
            Vector3 accel = Vector3.ClampMagnitude((velocity - lastVelocity) / dt, 60f); lastVelocity = velocity;
            swingVelocity += (swing * -95f - swingVelocity * Mathf.Lerp(16f, 9f, free) - accel * 0.50f - velocity * 1.3f) * dt;
            swing = Vector3.ClampMagnitude(swing + swingVelocity * dt, Mathf.Lerp(0.05f, 0.30f, free));
            return Quaternion.FromToRotation(Vector3.down, Vector3.down + swing);
        }

        void SolveEyes(in ApeTargets t)
        {
            Quaternion head = Turn[I(ApeBone.Head)]; int h = I(ApeBone.Head);
            for (int s = 0; s < 2; s++)
            {
                int eye = I(s == 0 ? ApeBone.Eye_L : ApeBone.Eye_R), up = eye + 1, low = eye + 2;
                Follow(eye, h, head); Follow(up, h, head); Follow(low, h, head);
                Vector3 look = Quaternion.Inverse(head) * (t.LookAt - Position[eye]);
                float x = Mathf.Clamp(Mathf.Atan2(look.x, Mathf.Max(look.z, 0.05f)) * Mathf.Rad2Deg, -28f, 28f), y = Mathf.Clamp(Mathf.Atan2(look.y, Mathf.Max(new Vector2(look.x, look.z).magnitude, 0.05f)) * Mathf.Rad2Deg, -22f, 20f);
                if (look.z < 0f) x = y = 0f;
                Turn[eye] = head * Quaternion.Euler(-y, x, 0f);
                // Lids hide inside the socket until they are needed, and meet a little below the middle.
                float blink = Mathf.Clamp01(t.Blink);
                Turn[up] = head * Quaternion.Euler(Mathf.Lerp(0f, 77f, blink), 0f, 0f);
                Turn[low] = head * Quaternion.Euler(Mathf.Lerp(0f, -56f, blink), 0f, 0f);
            }
        }
    }
}
