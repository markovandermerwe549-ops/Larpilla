using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>What the keyboard and mouse are asking for.</summary>
    public struct DesktopIntent
    {
        /// <summary>x = strafe, y = forward, each -1..1.</summary>
        public Vector2 Move;
        public bool Jump, Sprint, Crouch;
        /// <summary>Left / right mouse button: that hand reaches for whatever the crosshair is on.</summary>
        public bool LeftReach, RightReach;
        /// <summary>F: a quick poke with the right hand.</summary>
        public bool Poke;
        /// <summary>Where that hand has to go for the finger to land on something, from the head. Otherwise it goes for whatever the crosshair is on.</summary>
        public Vector3? PokeAt;
        /// <summary>View direction in rig space (yaw is applied to the rig, so this is mostly pitch).</summary>
        public Vector3 Look;
        /// <summary>Distance from the eyes to whatever the crosshair is on.</summary>
        public float AimDistance;
    }

    /// <summary>
    /// Moves a pair of virtual arms the way a player would. It never touches the body directly: running, jumping and
    /// climbing on desktop all go through <see cref="ArmLocomotionSolver"/>, which is what makes it a fair test rig.
    /// </summary>
    public sealed class DesktopHandSimulator
    {
        const float EyeHeight = 1.55f, HandSpeed = 11f;
        const float WalkSpeed = 3.4f, SprintSpeed = 6.2f, Stroke = 0.74f;

        readonly ILocomotionWorld world;
        float phase, jumpClock = -1f, pokeClock = -1f, climbPhase, crouch, grabMiddle, grabForward;
        bool jumpHeld;
        Vector3 left, right;
        bool started;

        public LocomotionInput Pose;
        public bool Climbing { get; private set; }
        /// <summary>A finger is on its way out or back.</summary>
        public bool Poking => pokeClock >= 0f;
        Vector3? pokeTo; bool free;

        public DesktopHandSimulator(ILocomotionWorld world) { this.world = world; }

        static Vector3 Neutral(float side) => new Vector3(0.24f * side, -0.42f, 0.30f);

        public LocomotionInput Tick(in DesktopIntent intent, ArmLocomotionSolver body, float dt)
        {
            crouch = Mathf.MoveTowards(crouch, intent.Crouch ? 0.22f : 0f, dt * 1.6f);
            Vector3 head = new Vector3(0f, EyeHeight - crouch, 0f);
            float stand = 0.67f - crouch * 0.6f; // how far below the head a planted hand sits
            Vector3 dir = new Vector3(intent.Move.x, 0f, intent.Move.y);
            float amount = Mathf.Min(1f, dir.magnitude);
            if (amount > 0.01f) dir /= dir.magnitude;

            Vector3 wantL = Neutral(-1f), wantR = Neutral(1f);
            bool wantsClimb = intent.Move.y > 0.5f && intent.Look.y > 0.35f;
            Climbing = wantsClimb && FindTrunk(body, out float gap, out float half, out float middle) && Climb(gap, half, middle, dt, ref wantL, ref wantR);
            if (!Climbing)
            {
                climbPhase = 0.62f; // the next climb starts by reaching up
                if (amount > 0.01f) Run(dir, amount * (intent.Sprint ? SprintSpeed : WalkSpeed), stand, dt, ref wantL, ref wantR);
                else phase = 0f;
            }
            Jump(intent, dir, amount, body, dt, ref wantL, ref wantR);

            Vector3 eye = new Vector3(0f, -0.02f, 0f);
            float reach = Mathf.Min(intent.AimDistance + 0.06f, 0.98f);
            if (intent.LeftReach) wantL = eye + intent.Look * reach + new Vector3(-0.05f, 0f, 0f);
            if (intent.RightReach) wantR = eye + intent.Look * reach + new Vector3(0.05f, 0f, 0f);
            if (intent.Poke && pokeClock < 0f) { pokeClock = 0f; pokeTo = intent.PokeAt; free = pokeTo.HasValue; } // what was clicked counts as pressed; a hand that ran into it would shove the ape away
            if (pokeClock >= 0f)
            {
                pokeClock += dt;
                float k = Mathf.Sin(Mathf.Clamp01(pokeClock / 0.22f) * Mathf.PI);
                wantR = Vector3.Lerp(wantR, pokeTo ?? eye + intent.Look * reach, k);
                if (pokeClock > 0.22f) pokeClock = -1f;
            }

            if (!started) { left = wantL; right = wantR; started = true; }
            left = Vector3.MoveTowards(left, wantL, HandSpeed * dt);
            right = Vector3.MoveTowards(right, wantR, HandSpeed * dt);
            if (free && pokeClock < 0f && (right - wantR).sqrMagnitude < 0.0004f) free = false; // back where it came from
            Pose = new LocomotionInput { Head = head, LeftHand = head + left, RightHand = head + right, RightFree = free };
            return Pose;
        }

        /// <summary>Knuckle run: one hand drives back along the ground while the other swings forward.</summary>
        void Run(Vector3 dir, float speed, float stand, float dt, ref Vector3 l, ref Vector3 r)
        {
            phase = (phase + speed / (2f * Stroke) * dt) % 1f;
            l = Step(phase, -1f, dir, stand);
            r = Step((phase + 0.5f) % 1f, 1f, dir, stand);
        }

        static Vector3 Step(float p, float side, Vector3 dir, float stand)
        {
            Vector3 lateral = new Vector3(0.21f * side, 0f, 0f);
            if (p < 0.5f)
            {
                float k = p * 2f;
                return lateral + dir * Mathf.Lerp(0.40f, 0.40f - Stroke, k) + Vector3.down * (stand + 0.05f);
            }
            float s = (p - 0.5f) * 2f, swing = s * s * (3f - 2f * s);
            return lateral + dir * Mathf.Lerp(0.40f - Stroke, 0.40f, swing) + Vector3.down * (stand + 0.05f - 0.30f * Mathf.Sin(s * Mathf.PI));
        }

        /// <summary>Two-handed jump: a short wind-up, then both arms drive down (and back, when moving).</summary>
        void Jump(in DesktopIntent intent, Vector3 dir, float amount, ArmLocomotionSolver body, float dt, ref Vector3 l, ref Vector3 r)
        {
            const float WindUp = 0.07f, Drive = 0.12f;
            if (intent.Jump && !jumpHeld && jumpClock < 0f) jumpClock = 0f;
            jumpHeld = intent.Jump;
            if (jumpClock < 0f) return;
            jumpClock += dt;
            Vector3 lean = dir * amount;
            float k = Mathf.Clamp01((jumpClock - WindUp) / Drive);
            Vector3 from = new Vector3(0f, -0.52f, 0.10f) + lean * 0.22f, to = new Vector3(0f, -1.02f, 0.02f) - lean * 0.42f;
            Vector3 p = Vector3.Lerp(from, to, k);
            l = p + new Vector3(-0.22f, 0f, 0f);
            r = p + new Vector3(0.22f, 0f, 0f);
            if (jumpClock > WindUp + Drive + 0.02f) jumpClock = -1f;
        }

        /// <summary>Looks for something ahead that is narrow enough to hug.</summary>
        bool FindTrunk(ArmLocomotionSolver body, out float gap, out float half, out float middle)
        {
            gap = half = middle = 0f;
            Vector3 head = body.HeadPosition, fwd = body.Yaw * Vector3.forward, side = body.Yaw * Vector3.right;
            if (!world.Sweep(head, 0.10f, fwd, 0.75f, out SweepHit hit) || Mathf.Abs(hit.Normal.y) > 0.5f) return false;
            gap = hit.Distance + 0.10f;
            Vector3 beyond = fwd * (gap + 0.22f);
            bool l = world.Sweep(head - side * 0.62f + beyond, 0.05f, side, 0.62f, out SweepHit a);
            bool r = world.Sweep(head + side * 0.62f + beyond, 0.05f, -side, 0.62f, out SweepHit b);
            if (!l || !r) return false;
            middle = (a.Distance - b.Distance) * 0.5f; // aim at the trunk itself, not at where the body happens to be
            half = 0.62f - (a.Distance + b.Distance) * 0.5f;
            return half < 0.60f;
        }

        /// <summary>Hug and pull: both hands squeeze the trunk, drag down together, then snap back up.</summary>
        bool Climb(float gap, float half, float middle, float dt, ref Vector3 l, ref Vector3 r)
        {
            const float Period = 0.46f, Pull = 0.62f;
            climbPhase = (climbPhase + dt / Period) % 1f;
            float squeeze, y, x, z;
            if (climbPhase < Pull)
            {
                // Grab the trunk where it is, then draw the hands back to our own centre: that is what lines the body up.
                float k = climbPhase / Pull;
                y = Mathf.Lerp(0.36f, -0.38f, k);
                squeeze = half - 0.07f;
                x = Mathf.Lerp(grabMiddle, 0f, k);
                z = Mathf.Lerp(grabForward, half + 0.25f, k);
            }
            else
            {
                float k = (climbPhase - Pull) / (1f - Pull);
                y = Mathf.Lerp(-0.38f, 0.36f, k);
                squeeze = half + 0.12f * Mathf.Sin(k * Mathf.PI) + 0.02f;
                x = grabMiddle = middle;
                z = grabForward = Mathf.Min(gap + half + 0.05f, 0.80f); // past the middle, or the squeeze pushes us off
            }
            l = new Vector3(x - squeeze, y, z);
            r = new Vector3(x + squeeze, y, z);
            return true;
        }
    }
}
