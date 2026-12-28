using System;
using System.Collections;
using Larpilla.Characters;
using Larpilla.Locomotion;
using Larpilla.Maps;
using Larpilla.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace Larpilla.Player
{
    /// <summary>The player in this headset, or at this desk. Owns the solver, the camera rig and the avatar other people see.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class LocalPlayer : MonoBehaviour
    {
        public static LocalPlayer Instance { get; private set; }

        [Header("Rig")]
        public Transform trackingSpace;
        public Camera eyes;
        public SphereCollider probe;
        public ApeAvatar avatar;
        public LocomotionSettings settings;
        [Tooltip("Layers hands and body collide with.")] public LayerMask solid = Layers.Solid;
        [Tooltip("Kinematic bodies that let hands shove balls and swings.")] public Rigidbody leftBody, rightBody, torsoBody;

        public ArmLocomotionSolver Body { get; private set; }
        public IPlayerInput Input { get; private set; }
        public PlayerFrame Frame { get; private set; }
        public PhysicsWorld World { get; private set; }
        public bool IsVR => Input != null && Input.IsVR;

        /// <summary>Knocked down, reading the terms, or flying the free camera.</summary>
        public bool Held;
        public Expression Face;
        public float VoiceLevel;

        public Quaternion LeftHandRotation => Body.Yaw * Frame.LeftRotation;
        public Quaternion RightHandRotation => Body.Yaw * Frame.RightRotation;
        /// <summary>From the middle of a hand to the tip of its finger.</summary>
        public static readonly Vector3 FingerTip = new Vector3(0f, -0.012f, 0.085f);
        /// <summary>Where the index finger points from, for pressing things.</summary>
        public Vector3 Fingertip(bool left) => avatar.IndexTip(left);

        /// <summary>Which way a pistol in this hand points.</summary>
        public Quaternion Aim(bool left) { var q = left ? Frame.LeftAim : Frame.RightAim; return Body.Yaw * (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f ? left ? Frame.LeftRotation : Frame.RightRotation : q); }
        readonly bool[] busy = new bool[2];
        /// <summary>A hand that is turning or carrying something in the air passes through walls instead of pushing off them. Say so every frame.</summary>
        public void KeepFree(bool left) => busy[left ? 0 : 1] = true;
        struct Holding { public bool on; public Quaternion turn; public Vector3 shift; public FingerPose fingers; }
        readonly Holding[] holding = new Holding[2];
        /// <summary>A hand that has to close round something shows that instead of what the controller does. Say so every frame.</summary>
        public void Hold(bool left, Quaternion turn, Vector3 shift, FingerPose fingers) => holding[left ? 0 : 1] = new Holding { on = true, turn = turn, shift = shift, fingers = fingers };

        public event Action MenuPressed, DeveloperPressed;
        /// <summary>A hand met a surface: which hand, the contact, the speed.</summary>
        public event Action<bool, HandContact> HandLanded;
        public event Action<SurfaceType, float> BodyLanded;
        /// <summary>The host or the map moved us; observers must not interpolate.</summary>
        public event Action Teleported;

        static readonly int FirstPersonId = Shader.PropertyToID("_LarpFirstPerson");
        LocomotionTuning live;
        Vector3 lastSafe;
        float safeTimer, armScaleSeen;
        bool ready;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            World = new PhysicsWorld(probe, solid);
            if (settings != null) settings = Instantiate(settings); // the developer panel may change it; the asset stays as it was
            Time.fixedDeltaTime = 1f / 72f; Time.maximumDeltaTime = 0.1f;
            live = (settings != null ? settings.tuning : new LocomotionTuning()).Clone();
            Body = new ArmLocomotionSolver(World, live);
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
        }

        UI.DeskAim desk;
        IEnumerator Start()
        {
            // Give the XR loader a moment; fall back to a desk without a restart if there is no headset.
            for (int i = 0; i < 10 && !XRSettings.isDeviceActive; i++) yield return null;
            Input = XRSettings.isDeviceActive ? new XrPlayerInput() : new DesktopPlayerInput(World);
            if (eyes.TryGetComponent(out UnityEngine.InputSystem.XR.TrackedPoseDriver driver)) driver.enabled = Input.IsVR; // it refreshes the head just before drawing, which only a headset needs
            if (!Input.IsVR) { eyes.fieldOfView = 78f; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; desk = UI.DeskAim.Attach(eyes.transform); }
            Frame = Input.Read(Body, 1f / 72f);
            Body.Teleport(transform.position + Vector3.up * 0.7f, transform.rotation, Frame.Pose);
            lastSafe = Body.HeadPosition;
            ready = true;
            Teleported?.Invoke();
        }

        /// <summary>Hands the body to another source of movement, such as a test that types on the computer.</summary>
        public void Drive(IPlayerInput by) { Input?.Dispose(); Input = by; }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            Input?.Dispose();
            if (Instance == this) Instance = null;
        }

        /// <summary>Own eyes do not see their own face; mirrors and spectators do.</summary>
        void BeforeCamera(ScriptableRenderContext context, Camera cam) => Shader.SetGlobalFloat(FirstPersonId, cam == eyes || cam == ThroughMyEyes ? 1f : 0f);
        /// <summary>A second camera that sees what the wearer sees, for filming.</summary>
        public static Camera ThroughMyEyes;

        public void Teleport(Vector3 headPosition, float yaw)
        {
            if (Body == null) return;
            Body.Teleport(headPosition, Quaternion.Euler(0f, yaw, 0f), Frame.Pose);
            lastSafe = headPosition;
            avatar.Poser.Reset();
            Teleported?.Invoke();
        }

        void Update()
        {
            if (!ready) return;
            float dt = Time.deltaTime;
            Frame = Input.Read(Body, dt);
            ApplyTuning();
            if (Frame.Turn != 0f) Body.Turn(Frame.Turn);
            if (Frame.Recenter) Recenter();
            Body.HandsLocked = Held; var pose = Frame.Pose; if (Input.IsVR) for (int h = 0; h < 2; h++) { Vector3 tip = Fingertip(h == 0); near[h] = !Physics.Grabber.Holding(h) && (UI.PressButton.Near(tip) || UI.PressSlider.Close(tip)); } pose.LeftFree |= near[0] || busy[0]; pose.RightFree |= near[1] || busy[1]; busy[0] = busy[1] = false; // a hand at a panel points; it does not push its owner away
            Body.Step(pose, dt);
            trackingSpace.SetPositionAndRotation(Body.Origin, Body.Yaw);
            if (!Input.IsVR) eyes.transform.SetLocalPositionAndRotation(Frame.Pose.Head, Frame.HeadRotation);

            if (Body.Left.JustTouched) Land(true, Body.Left);
            if (Body.Right.JustTouched) Land(false, Body.Right);
            Feel(true, Body.Left); Feel(false, Body.Right);
            if (Body.BodyImpact > 2.2f) BodyLanded?.Invoke(Body.BodySurface, Body.BodyImpact);
            if (Frame.Menu) MenuPressed?.Invoke();
            if (Frame.Developer) DeveloperPressed?.Invoke();
            if (desk != null && Input is DesktopPlayerInput d) desk.Show(d.OnSomething, !d.CursorFree);
            KeepInWorld(dt);
            PlayerProfile.SaveIfNeeded();
        }

        void LateUpdate()
        {
            if (!ready) return;
            var show = new RigSnapshot
            {
                Time = Time.time, Head = Body.HeadPosition, HeadRotation = Body.Yaw * Frame.HeadRotation, Velocity = Body.Velocity,
                Left = Body.Left.Position, Right = Body.Right.Position, LeftRotation = LeftHandRotation, RightRotation = RightHandRotation,
                LeftFingers = Frame.LeftFingers, RightFingers = Frame.RightFingers, LeftTouching = Body.Left.Touching, RightTouching = Body.Right.Touching, Voice = VoiceLevel, Face = Face
            };
            Point(0, ref show.LeftFingers); Point(1, ref show.RightFingers); Plant(0, Body.Left, ref show.LeftRotation, ref show.Left); Plant(1, Body.Right, ref show.RightRotation, ref show.Right);
            if (holding[0].on) { show.LeftRotation = holding[0].turn; show.Left += holding[0].shift; show.LeftFingers = holding[0].fingers; holding[0].on = false; }
            if (holding[1].on) { show.RightRotation = holding[1].turn; show.Right += holding[1].shift; show.RightFingers = holding[1].fingers; holding[1].on = false; }
            avatar.Show(show, Time.deltaTime);
        }

        readonly bool[] near = new bool[2]; readonly float[] pointing = new float[2];
        /// <summary>Next to something to press the index finger stretches out by itself, whatever the other fingers do.</summary>
        void Point(int h, ref FingerPose f) { pointing[h] = Mathf.MoveTowards(pointing[h], near[h] ? 1f : 0f, Time.deltaTime * 9f); if (pointing[h] > 0f) f = FingerPose.Lerp(f, new FingerPose { Index = 0f, Grip = 1f, Thumb = 1f }, pointing[h]); }

        readonly float[] flat = new float[2]; readonly Vector3[] against = { Vector3.up, Vector3.up };
        /// <summary>A palm that touches something lies flat on it, however the wrist is turned.</summary>
        void Plant(int h, in HandContact c, ref Quaternion hand, ref Vector3 at)
        {
            float dt = Time.deltaTime; if (c.Touching) against[h] = flat[h] <= 0f ? c.Normal : Vector3.Slerp(against[h], c.Normal, 1f - Mathf.Exp(-dt * 20f)); flat[h] = Mathf.MoveTowards(flat[h], c.Touching ? 1f : 0f, dt * (c.Touching ? 14f : 7f)); if (flat[h] <= 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, flat[h]); hand = Quaternion.Slerp(hand, HandFrame.Flat(hand, against[h], Body.Yaw * Frame.HeadRotation * Vector3.forward), k); at -= against[h] * (0.012f * k);
        }

        /// <summary>Hands push loose things about. Somebody who is put somewhere else has not pushed anything on the way there.</summary>
        static void Follow(Rigidbody b, Vector3 at) { if (b == null) return; if ((b.position - at).sqrMagnitude > 1f) b.position = at; else b.MovePosition(at); }

        void FixedUpdate()
        {
            if (!ready) return;
            Follow(leftBody, Body.Left.Position); Follow(rightBody, Body.Right.Position); Follow(torsoBody, Body.TorsoPosition);
        }

        readonly HandFeel leftFeel = new HandFeel(), rightFeel = new HandFeel();
        /// <summary>Metal rings on, bark scratches, ice is nearly nothing.</summary>
        void Feel(bool left, in HandContact c) { if ((left ? leftFeel : rightFeel).Next(c.Surface, c.Touching, c.SlideSpeed, Time.deltaTime, Time.unscaledTime, out float hard, out float time)) Input.Rumble(left, hard, time); }

        void Land(bool left, in HandContact c)
        {
            HandLanded?.Invoke(left, c);
            var (hard, time) = (left ? leftFeel : rightFeel).Hit(c.Surface, c.ImpactSpeed, Time.unscaledTime); Input.Rumble(left, hard, time);
        }

        void ApplyTuning()
        {
            var basis = settings != null ? settings.tuning : null;
            if (basis == null) return;
            live.maxLaunchSpeed = basis.maxLaunchSpeed;
            float arms = PlayerProfile.Current.settings.ArmScale;
            if (arms != armScaleSeen) { armScaleSeen = arms; live.armScale = arms; live.maxReach = basis.maxReach * arms; live.ClampToFairRange(); }
        }

        /// <summary>Faces the way the head is facing. Position never changes: that would be a way through walls.</summary>
        void Recenter()
        {
            float head = (Frame.HeadRotation * Vector3.forward) is var f && new Vector2(f.x, f.z).sqrMagnitude > 0.01f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : 0f;
            if (IsVR) Body.Turn(-head);
        }

        /// <summary>Falling out of a map should be impossible. If it happens anyway, return to the last solid ground.</summary>
        void KeepInWorld(float dt)
        {
            safeTimer += dt;
            var air = MapAtmosphere.Current;
            float floor = air != null ? air.bounds.min.y - 6f : -200f;
            if (Body.HeadPosition.y < floor) { Teleport(lastSafe + Vector3.up * 0.3f, Body.Yaw.eulerAngles.y); return; }
            if (safeTimer > 1f && (Body.BodyGrounded || Body.AnyHandTouching) && Body.Velocity.sqrMagnitude < 4f) { lastSafe = Body.HeadPosition; safeTimer = 0f; }
        }
    }
}
