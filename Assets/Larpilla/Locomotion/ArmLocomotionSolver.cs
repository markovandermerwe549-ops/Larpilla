using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>One frame of tracking, in rig space (metres, relative to the rig origin, before rig yaw).</summary>
    public struct LocomotionInput
    {
        public Vector3 Head, LeftHand, RightHand;
        /// <summary>This hand only points at something to press. It passes through things and pushes nothing.</summary>
        public bool LeftFree, RightFree;

        public static LocomotionInput Lerp(in LocomotionInput a, in LocomotionInput b, float t) => new LocomotionInput
        {
            Head = Vector3.Lerp(a.Head, b.Head, t),
            LeftHand = Vector3.Lerp(a.LeftHand, b.LeftHand, t),
            RightHand = Vector3.Lerp(a.RightHand, b.RightHand, t), LeftFree = b.LeftFree, RightFree = b.RightFree
        };
    }

    /// <summary>A hand as the level sees it.</summary>
    public struct HandContact
    {
        /// <summary>Where the hand actually is, never inside geometry.</summary>
        public Vector3 Position;
        /// <summary>Where the controller asks it to be.</summary>
        public Vector3 Target;
        public Vector3 Normal;
        public bool Touching;
        /// <summary>True only on the step where contact began.</summary>
        public bool JustTouched;
        /// <summary>Speed into the surface when contact began.</summary>
        public float ImpactSpeed;
        /// <summary>Speed along the surface while sliding on something slippery.</summary>
        public float SlideSpeed;
        public SurfaceType Surface;
        public int BodyId;
        internal Vector3 bodyLocal;
        /// <summary>How far the controller was beyond the hand when the last step ended, because the body could not follow or the rig was turned.</summary>
        internal Vector3 gap;
    }

    /// <summary>
    /// Arm-driven movement. A hand that meets a surface is anchored to it, so moving the controller moves the body the
    /// other way. Gravity and momentum act through the same displacement, which means resting, pushing, climbing,
    /// wall-bouncing and sliding on ice are all the same few lines rather than separate modes.
    ///
    /// The solver owns the body's position and velocity. It is deterministic, allocation-free and engine-independent.
    /// </summary>
    public sealed class ArmLocomotionSolver
    {
        const float MaxStep = 1f / 60f, Skin = 0.002f;
        const int HistorySize = 48;

        readonly ILocomotionWorld world;
        readonly Vector3[] historyMove = new Vector3[HistorySize];
        readonly float[] historyTime = new float[HistorySize];
        int historyHead, historyCount;
        LocomotionInput lastInput;
        float leftSpeed, rightSpeed;
        Vector3 headWorld, torsoWorld;
        bool ready;

        public LocomotionTuning Tuning;
        /// <summary>World position and yaw of the tracking space.</summary>
        public Vector3 Origin;
        public Quaternion Yaw = Quaternion.identity;
        public Vector3 Velocity;
        public HandContact Left, Right;

        public bool BodyGrounded { get; private set; }
        public SurfaceType BodySurface { get; private set; }
        /// <summary>Speed at which the body last hit something, for landing effects. Cleared every step.</summary>
        public float BodyImpact { get; private set; }
        public Vector3 HeadPosition => headWorld;
        public Vector3 TorsoPosition => torsoWorld;
        public bool AnyHandTouching => Left.Touching || Right.Touching;
        /// <summary>Set to stop hands from driving the body (frozen, menus, loading). Collisions still apply.</summary>
        public bool HandsLocked;
        /// <summary>Scales gravity: low-gravity rooms, zip lines.</summary>
        public float GravityScale = 1f;

        public ArmLocomotionSolver(ILocomotionWorld world, LocomotionTuning tuning) { this.world = world; Tuning = tuning; }

        /// <summary>Places the player so their head is at a point, at rest, with no memory of earlier movement.</summary>
        public void Teleport(Vector3 headPosition, Quaternion yaw, in LocomotionInput input)
        {
            Yaw = yaw;
            Origin = headPosition - yaw * input.Head;
            Velocity = Vector3.zero;
            historyCount = historyHead = 0;
            headWorld = headPosition;
            torsoWorld = headPosition + Vector3.down * Tuning.torsoDrop;
            lastInput = input;
            leftSpeed = rightSpeed = 0f;
            // Hands start on the head's side of any wall the controllers happen to be behind.
            Left = default; Right = default;
            Bring(ref Left, input.LeftHand);
            Bring(ref Right, input.RightHand);
            ready = true;
        }

        /// <summary>Turns the rig about the head.</summary>
        public void Turn(float degrees)
        {
            var turn = Quaternion.AngleAxis(degrees, Vector3.up);
            Vector3 pivot = headWorld;
            Origin = pivot + turn * (Origin - pivot);
            Yaw = turn * Yaw;
            Velocity = turn * Velocity;
            for (int i = 0; i < historyCount; i++) historyMove[i] = turn * historyMove[i];
            Carry(ref Left, lastInput.LeftHand);
            Carry(ref Right, lastInput.RightHand);
        }

        /// <summary>A hand that holds on keeps its hold through a small turn, and the body comes round. After a big one it is where its controller is.</summary>
        void Carry(ref HandContact hand, Vector3 local)
        {
            const float Small = 0.12f;
            Vector3 to = HandTarget(local, headWorld), gap = to - hand.Position;
            if (!hand.Touching || (to - hand.Target).sqrMagnitude > Small * Small || gap.sqrMagnitude > Tuning.unstickDistance * Tuning.unstickDistance) { Bring(ref hand, local); return; }
            hand.Target = to;
            hand.gap = gap;
        }

        /// <summary>Puts a hand where its controller is, or as near as the walls allow.</summary>
        void Bring(ref HandContact hand, Vector3 local)
        {
            hand.Target = HandTarget(local, headWorld);
            hand.Position = SweepTo(headWorld, hand.Target, Tuning.handRadius, out _);
            hand.gap = hand.Target - hand.Position;
            hand.Touching = false;
        }

        /// <summary>Adds speed from the world: launch pads, trampolines, knock-back.</summary>
        public void AddImpulse(Vector3 velocityChange)
        {
            Velocity = Vector3.ClampMagnitude(Velocity + velocityChange, Tuning.terminalSpeed);
            historyCount = historyHead = 0;
            Left.Touching = Right.Touching = false;
        }

        public void Step(in LocomotionInput input, float dt)
        {
            if (!ready) Teleport(Origin + Yaw * input.Head, Yaw, input);
            BodyImpact = 0f;
            Left.JustTouched = Right.JustTouched = false;
            if (dt <= 0f) return;
            // A dropped frame becomes several small steps along the same hand path, so hitches never change a jump.
            dt = Mathf.Min(dt, 0.1f);
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / MaxStep - 0.001f));
            LocomotionInput from = lastInput;
            float left = Catchup(from.LeftHand, input.LeftHand, leftSpeed, dt), right = Catchup(from.RightHand, input.RightHand, rightSpeed, dt);
            for (int i = 1; i <= n; i++)
            {
                float k = (float)i / n;
                SubStep(new LocomotionInput
                {
                    Head = Vector3.Lerp(from.Head, input.Head, k),
                    LeftHand = Vector3.Lerp(from.LeftHand, input.LeftHand, k * left),
                    RightHand = Vector3.Lerp(from.RightHand, input.RightHand, k * right), LeftFree = input.LeftFree, RightFree = input.RightFree
                }, dt / n);
            }
            leftSpeed = (input.LeftHand - from.LeftHand).magnitude / dt;
            rightSpeed = (input.RightHand - from.RightHand).magnitude / dt;
            lastInput = input;
        }

        /// <summary>
        /// Across a long gap in tracking, assume the hand kept the speed it had and then stopped, instead of drifting
        /// slowly to where it was next seen. Otherwise a hitch in the middle of a push would swallow the jump.
        /// </summary>
        static float Catchup(Vector3 from, Vector3 to, float speed, float dt)
        {
            float moved = (to - from).magnitude;
            return dt < 0.03f || moved < 1e-4f ? 1f : Mathf.Max(1f, speed * dt / moved);
        }

        void SubStep(in LocomotionInput input, float dt)
        {
            LocomotionTuning t = Tuning;
            Vector3 start = Origin;
            RideAlong(ref Left);
            RideAlong(ref Right);

            // Free flight for this step, exact for constant acceleration at any frame rate.
            Vector3 g = Vector3.down * (t.gravity * GravityScale);
            Vector3 drift = Velocity * dt + g * (0.5f * dt * dt);
            Velocity += g * dt;
            Vector3 head = Origin + drift + Yaw * input.Head;

            Vector3 pushL = Vector3.zero, pushR = Vector3.zero, roomL = Vector3.zero, roomR = Vector3.zero;
            bool holdL = false, holdR = false;
            if (!HandsLocked)
            {
                if (!input.LeftFree) holdL = Grip(ref Left, HandTarget(input.LeftHand, head, drift), dt, out pushL, out roomL);
                if (!input.RightFree) holdR = Grip(ref Right, HandTarget(input.RightHand, head, drift), dt, out pushR, out roomR);
            }
            Vector3 aloneL = Outward(pushL, Left.Normal, 0f), aloneR = Outward(pushR, Right.Normal, 0f), push = aloneL + aloneR, room = roomL + roomR;
            if (holdL && holdR)
            {   // two hands share the work. Hugging a trunk, one of them may pull as hard as the other one pushes
                push = (Outward(pushL, Left.Normal, -Vector3.Dot(aloneR, Left.Normal)) + Outward(pushR, Right.Normal, -Vector3.Dot(aloneL, Right.Normal))) * 0.5f;
                room *= 0.5f;
            }
            room = Vector3.ClampMagnitude(room, t.roomSpeed * dt);
            Vector3 wanted = Origin + drift + push + room;

            Origin = wanted;
            Vector3 dug = MoveBody(input, dt, holdL || holdR);

            // The body may have been stopped short, so settle the hands against where it ended up.
            Vector3 finalHead = headWorld;
            if (input.LeftFree) Show(ref Left, HandTarget(input.LeftHand, finalHead)); else Settle(ref Left, HandTarget(input.LeftHand, finalHead), finalHead, holdL);
            if (input.RightFree) Show(ref Right, HandTarget(input.RightHand, finalHead)); else Settle(ref Right, HandTarget(input.RightHand, finalHead), finalHead, holdR);

            Remember(Origin - dug - start - Given(room, wanted - (Origin - dug)), dt);
            if (holdL || holdR) Velocity = LaunchVelocity(holdL, holdR);
            Velocity = Vector3.ClampMagnitude(Velocity, t.terminalSpeed);
        }

        /// <summary>Surfaces push, they never suck a hand in, unless something holds against it.</summary>
        static Vector3 Outward(Vector3 push, Vector3 normal, float support)
        {
            float pull = -Vector3.Dot(push, normal) - Mathf.Max(0f, support);
            return pull > 0f ? push + normal * pull : push;
        }

        /// <summary>How much of the room asked for the body really made, when it was stopped this much short of where it wanted to be.</summary>
        static Vector3 Given(Vector3 room, Vector3 missing)
        {
            float len = room.magnitude;
            return len < 1e-6f ? Vector3.zero : room * (Mathf.Clamp(len - Vector3.Dot(missing, room) / len, 0f, len) / len);
        }

        Vector3 HandTarget(Vector3 local, Vector3 head) => HandTarget(local, head, Vector3.zero);

        Vector3 HandTarget(Vector3 local, Vector3 head, Vector3 offset)
        {
            Vector3 world = Origin + offset + Yaw * local;
            Vector3 arm = (world - head) * Tuning.armScale;
            return head + Vector3.ClampMagnitude(arm, Tuning.maxReach);
        }

        /// <summary>Holds on to moving geometry between steps.</summary>
        void RideAlong(ref HandContact hand)
        {
            if (hand.Touching && hand.BodyId != 0 && world.TryGetBodyPoint(hand.BodyId, hand.bodyLocal, out Vector3 now)) hand.Position = now;
        }

        /// <summary>
        /// Moves a hand toward its target. If a surface stops it, push is how far the body must give way for what the arm did in
        /// this step. What was left over from before (the body was stuck, or the rig was turned with a hand at a wall) is room to be
        /// made: the body does it without haste, and it never counts as speed. Otherwise it would be thrown.
        /// </summary>
        bool Grip(ref HandContact hand, Vector3 target, float dt, out Vector3 push, out Vector3 room)
        {
            LocomotionTuning t = Tuning;
            hand.Target = target;
            push = room = Vector3.zero;
            Vector3 travel = target - hand.Position;
            // Keep a light hold on the last surface, otherwise a hand dragged along a wall flickers on and off it.
            Vector3 lean = hand.Touching ? hand.Normal * -t.contactSkin : Vector3.zero;
            Vector3 reach = travel + lean;
            float length = reach.magnitude;
            if (length < 1e-6f) return hand.Touching;
            if (!world.Sweep(hand.Position, t.handRadius, reach / length, length, out SweepHit hit)) return false;

            Vector3 contact = hand.Position + reach / length * Mathf.Max(0f, hit.Distance - Skin);
            if (hand.Touching) contact = hand.Position;
            float slip = SurfaceGrip.Of(hit.Surface).Slip;
            Vector3 rest = target - contact;
            Vector3 along = rest - hit.Normal * Vector3.Dot(rest, hit.Normal);
            if (slip > 0f)
            {
                Vector3 before = contact;
                contact = SweepTo(contact, contact + along * slip, t.handRadius, out _);
                float slid = (contact - before).magnitude, all = along.magnitude;
                hand.SlideSpeed = slid / dt;
                if (all > 1e-6f) hand.gap -= (hand.gap - hit.Normal * Vector3.Dot(hand.gap, hit.Normal)) * Mathf.Min(1f, slid / all); // it slid after its controller
            }
            else hand.SlideSpeed = 0f;

            push = contact - target + hand.gap;
            room = -hand.gap;

            if (!hand.Touching)
            {
                hand.JustTouched = true;
                hand.ImpactSpeed = Mathf.Max(0f, -Vector3.Dot(travel, hit.Normal)) / dt;
            }
            hand.Position = contact;
            hand.Normal = hit.Normal;
            hand.Surface = hit.Surface;
            hand.BodyId = hit.BodyId;
            return true;
        }

        static void Show(ref HandContact hand, Vector3 at) { hand.Position = hand.Target = at; hand.gap = Vector3.zero; hand.Touching = false; hand.SlideSpeed = 0f; }

        void Settle(ref HandContact hand, Vector3 target, Vector3 head, bool held)
        {
            hand.Target = target;
            Vector3 end = held ? hand.Position : SweepTo(hand.Position, target, Tuning.handRadius, out _);
            if (held)
            {
                // The other hand may have moved the body; stay on the anchor unless the controller has pulled away from it.
                Vector3 gap = target - hand.Position;
                if (Vector3.Dot(gap, hand.Normal) > Tuning.contactSkin) { end = SweepTo(hand.Position, target, Tuning.handRadius, out _); held = false; }
            }
            if ((target - end).sqrMagnitude > Tuning.unstickDistance * Tuning.unstickDistance)
            {
                Vector3 arm = target - head;
                float len = arm.magnitude;
                if (len > 1e-4f && !world.Sweep(head, Tuning.handRadius, arm / len, len, out _)) { end = target; held = false; }
            }
            hand.Position = end;
            hand.gap = target - end;
            hand.Touching = held;
            if (!held) hand.SlideSpeed = 0f;
            if (held && hand.BodyId != 0) hand.bodyLocal = world.ToBodyLocal(hand.BodyId, end);
        }

        /// <summary>Carries the head and torso to the new origin, sliding along whatever is in the way. Returns how far they had to be dug out of something.</summary>
        Vector3 MoveBody(in LocomotionInput input, float dt, bool holding)
        {
            LocomotionTuning t = Tuning;
            BodyGrounded = false;
            Vector3 headOffset = Yaw * input.Head, torsoOffset = headOffset + Vector3.down * t.torsoDrop;
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = Slide(ref headWorld, Origin + headOffset, t.headRadius, dt, holding);
                Vector3 fix = headWorld - (Origin + headOffset);
                Origin += fix;
                moved |= Slide(ref torsoWorld, Origin + torsoOffset, t.torsoRadius, dt, holding);
                fix = torsoWorld - (Origin + torsoOffset);
                Origin += fix;
                if (!moved) break;
            }
            Vector3 before = Origin;
            headWorld = Origin + headOffset;
            if (world.Depenetrate(ref headWorld, t.headRadius * 0.98f)) Origin = headWorld - headOffset;
            torsoWorld = Origin + torsoOffset;
            if (world.Depenetrate(ref torsoWorld, t.torsoRadius * 0.98f)) { Origin = torsoWorld - torsoOffset; headWorld = Origin + headOffset; }
            return Origin - before;
        }

        bool Slide(ref Vector3 center, Vector3 target, float radius, float dt, bool holding)
        {
            bool hitAny = false;
            for (int i = 0; i < 3; i++)
            {
                Vector3 move = target - center;
                float len = move.magnitude;
                if (len < 1e-6f) break;
                Vector3 dir = move / len;
                if (!world.Sweep(center, radius, dir, len + Skin, out SweepHit hit)) { center = target; return hitAny; }
                hitAny = true;
                center += dir * Mathf.Max(0f, Mathf.Min(len, hit.Distance - Skin));
                Vector3 left = target - center;
                target = center + left - hit.Normal * Mathf.Min(0f, Vector3.Dot(left, hit.Normal));
                Bump(hit, dt, holding);
            }
            return hitAny;
        }

        void Bump(in SweepHit hit, float dt, bool holding)
        {
            SurfaceGrip grip = SurfaceGrip.Of(hit.Surface);
            float into = -Vector3.Dot(Velocity, hit.Normal), bounce = 0f;
            if (into > 0f)
            {
                if (into > BodyImpact) { BodyImpact = into; BodySurface = hit.Surface; }
                bounce = into > 1.5f ? grip.Bounce : 0f;
                Velocity += hit.Normal * (into * (1f + bounce));
            }
            Forget(hit.Normal, bounce);
            if (hit.Normal.y < 0.6f) return;
            BodyGrounded = true;
            BodySurface = hit.Surface;
            if (holding) return;
            Vector3 along = Velocity - hit.Normal * Vector3.Dot(Velocity, hit.Normal);
            float speed = along.magnitude, loss = grip.BodyFriction * Tuning.gravity * dt;
            Velocity -= speed <= loss ? along : along / speed * loss;
        }

        Vector3 SweepTo(Vector3 from, Vector3 to, float radius, out bool blocked)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            blocked = false;
            if (len < 1e-6f) return from;
            d /= len;
            if (!world.Sweep(from, radius, d, len + Skin, out SweepHit hit)) return to;
            blocked = true;
            return from + d * Mathf.Clamp(hit.Distance - Skin, 0f, len);
        }

        void Remember(Vector3 move, float dt)
        {
            historyMove[historyHead] = move;
            historyTime[historyHead] = dt;
            historyHead = (historyHead + 1) % HistorySize;
            historyCount = Mathf.Min(historyCount + 1, HistorySize);
        }

        /// <summary>
        /// The way into something that stopped the body is over, and must not come back as speed when a hand touches down next. What
        /// bounced off is remembered as going the other way.
        /// </summary>
        void Forget(Vector3 normal, float bounce)
        {
            for (int i = 0; i < historyCount; i++)
            {
                float into = Vector3.Dot(historyMove[i], normal);
                if (into < 0f) historyMove[i] -= normal * (into * (1f + bounce));
            }
        }

        /// <summary>Average of what the body really did over the window, so one noisy frame can never launch anyone.</summary>
        Vector3 LaunchVelocity(bool holdL, bool holdR)
        {
            Vector3 sum = Vector3.zero;
            float time = 0f;
            for (int k = 1; k <= historyCount && time < Tuning.velocityWindow; k++)
            {
                int i = (historyHead - k + HistorySize) % HistorySize;
                float part = Mathf.Min(historyTime[i], Tuning.velocityWindow - time);
                sum += historyMove[i] * (part / historyTime[i]);
                time += historyTime[i] < part + 1e-7f ? historyTime[i] : part;
            }
            if (time <= 0f) return Vector3.zero;
            // Until the window has filled, assume the missing part was spent at rest.
            Vector3 average = sum / Mathf.Max(time, Tuning.velocityWindow);
            float speed = average.magnitude;
            if (speed < Tuning.minLaunchSpeed) return Vector3.zero;
            float slip = holdL && holdR ? Mathf.Max(SurfaceGrip.Of(Left.Surface).Slip, SurfaceGrip.Of(Right.Surface).Slip)
                       : SurfaceGrip.Of(holdL ? Left.Surface : Right.Surface).Slip;
            // Ice keeps the speed you have; only real grip earns the launch bonus and is held to the launch limit.
            float boosted = Mathf.Lerp(Mathf.Min(speed * Tuning.launchMultiplier, Mathf.Max(Tuning.maxLaunchSpeed, 0f)), speed, slip);
            return average * (boosted / speed);
        }
    }
}
