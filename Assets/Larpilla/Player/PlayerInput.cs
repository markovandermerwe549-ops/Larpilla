using Larpilla.Locomotion;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Larpilla.Player
{
    /// <summary>One frame of intent, whatever the hardware.</summary>
    public struct PlayerFrame
    {
        public LocomotionInput Pose;
        public Quaternion HeadRotation, LeftRotation, RightRotation;
        /// <summary>Where each controller points, the way a pistol in that hand would.</summary>
        public Quaternion LeftAim, RightAim;
        public float LeftTrigger, RightTrigger;
        public FingerPose LeftFingers, RightFingers;
        /// <summary>Degrees to turn this frame.</summary>
        public float Turn;
        public bool Menu, Recenter, Developer, Talk, Reload;
        /// <summary>Trigger or grip closed enough to hold something.</summary>
        public bool LeftGrab, RightGrab;
    }

    public interface IPlayerInput
    {
        bool IsVR { get; }
        PlayerFrame Read(ArmLocomotionSolver body, float dt);
        void Rumble(bool left, float strength, float seconds);
        void Dispose();
    }

    /// <summary>Headset and controllers through OpenXR and the Input System.</summary>
    public sealed class XrPlayerInput : IPlayerInput
    {
        readonly InputActionMap map = new InputActionMap("LarpillaXR");
        readonly InputAction headPos, headRot, leftPos, leftRot, rightPos, rightRot, leftTrigger, rightTrigger, leftGrip, rightGrip, leftThumb, rightThumb, leftStick, rightStick, leftAim, rightAim, menu, talk, recenter, reload;
        bool snapReady = true, menuHeld, recenterHeld;
        float leftUntil, rightUntil, leftHard, rightHard;
        PlayerFrame last; Quaternion leftHeld = Quaternion.identity, rightHeld = Quaternion.identity;

        public bool IsVR => true;

        public XrPlayerInput()
        {
            var spaces = new System.Collections.Generic.List<XRInputSubsystem>(); SubsystemManager.GetSubsystems(spaces); foreach (var s in spaces) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            InputAction Value(string name, string type, params string[] paths) { var a = map.AddAction(name, InputActionType.Value, expectedControlLayout: type); foreach (string p in paths) a.AddBinding(p); return a; }
            InputAction Button(string name, params string[] paths) { var a = map.AddAction(name, InputActionType.Button); foreach (string p in paths) a.AddBinding(p); return a; }
            const string L = "<XRController>{LeftHand}/", R = "<XRController>{RightHand}/";
            headPos = Value("HeadPosition", "Vector3", "<XRHMD>/centerEyePosition"); headRot = Value("HeadRotation", "Quaternion", "<XRHMD>/centerEyeRotation");
            leftPos = Value("LeftPosition", "Vector3", L + "devicePosition"); leftRot = Value("LeftRotation", "Quaternion", L + "deviceRotation");
            rightPos = Value("RightPosition", "Vector3", R + "devicePosition"); rightRot = Value("RightRotation", "Quaternion", R + "deviceRotation");
            leftAim = Value("LeftAim", "Quaternion", L + "pointerRotation"); rightAim = Value("RightAim", "Quaternion", R + "pointerRotation");
            leftTrigger = Value("LeftTrigger", "Axis", L + "{Trigger}"); rightTrigger = Value("RightTrigger", "Axis", R + "{Trigger}");
            leftGrip = Value("LeftGrip", "Axis", L + "{Grip}"); rightGrip = Value("RightGrip", "Axis", R + "{Grip}");
            leftThumb = Button("LeftThumb", L + "primaryTouched", L + "secondaryTouched", L + "thumbstickTouched"); rightThumb = Button("RightThumb", R + "primaryTouched", R + "secondaryTouched", R + "thumbstickTouched");
            leftStick = Value("LeftStick", "Vector2", L + "{Primary2DAxis}"); rightStick = Value("RightStick", "Vector2", R + "{Primary2DAxis}");
            menu = Button("Menu", L + "{MenuButton}", L + "{SecondaryButton}"); talk = Button("Talk", R + "{PrimaryButton}", L + "{PrimaryButton}"); recenter = Button("Recenter", R + "{Primary2DAxisClick}"); reload = Button("Reload", R + "{SecondaryButton}");
            map.Enable();
        }

        public PlayerFrame Read(ArmLocomotionSolver body, float dt)
        {
            var s = PlayerProfile.Current.settings;
            var f = new PlayerFrame();
            Vector3 head = headPos.ReadValue<Vector3>();
            f.HeadRotation = Valid(headRot.ReadValue<Quaternion>(), last.HeadRotation);
            leftHeld = Valid(leftRot.ReadValue<Quaternion>(), leftHeld); rightHeld = Valid(rightRot.ReadValue<Quaternion>(), rightHeld); f.LeftRotation = HandFrame.FromGrip(leftHeld, true); f.RightRotation = HandFrame.FromGrip(rightHeld, false);
            f.LeftAim = Valid(leftAim.ReadValue<Quaternion>(), HandFrame.AimFromGrip(leftHeld)); f.RightAim = Valid(rightAim.ReadValue<Quaternion>(), HandFrame.AimFromGrip(rightHeld));
            // A sleeping controller reports the origin. Keep it where it was instead of flinging the hand.
            Vector3 l = leftPos.ReadValue<Vector3>(), r = rightPos.ReadValue<Vector3>();
            f.Pose = new LocomotionInput { Head = head, LeftHand = l == Vector3.zero ? head + new Vector3(-0.22f, -0.4f, 0.25f) : l, RightHand = r == Vector3.zero ? head + new Vector3(0.22f, -0.4f, 0.25f) : r };
            f.LeftFingers = new FingerPose { Index = leftTrigger.ReadValue<float>(), Grip = leftGrip.ReadValue<float>(), Thumb = leftThumb.IsPressed() ? 1f : 0f };
            f.RightFingers = new FingerPose { Index = rightTrigger.ReadValue<float>(), Grip = rightGrip.ReadValue<float>(), Thumb = rightThumb.IsPressed() ? 1f : 0f };
            f.LeftTrigger = f.LeftFingers.Index; f.RightTrigger = f.RightFingers.Index; f.Reload = reload.WasPressedThisFrame();
            f.LeftGrab = f.LeftFingers.Grip > 0.6f; f.RightGrab = f.RightFingers.Grip > 0.6f;

            float x = (s.leftHanded ? leftStick : rightStick).ReadValue<Vector2>().x;
            if (s.turnMode == TurnMode.Smooth) f.Turn = Mathf.Abs(x) > 0.15f ? x * s.TurnSpeed * dt : 0f;
            else if (s.turnMode == TurnMode.Snap)
            {
                if (Mathf.Abs(x) < 0.35f) snapReady = true;
                else if (snapReady && Mathf.Abs(x) > 0.7f) { f.Turn = Mathf.Sign(x) * s.TurnDegrees; snapReady = false; }
            }
            bool m = menu.IsPressed(), c = recenter.IsPressed();
            f.Menu = m && !menuHeld; menuHeld = m; f.Recenter = c && !recenterHeld; recenterHeld = c; f.Talk = talk.IsPressed();
            last = f;
            return f;
        }

        static Quaternion Valid(Quaternion q, Quaternion fallback) => q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.5f ? q : fallback.w == 0f && fallback.x == 0f ? Quaternion.identity : fallback;

        public void Rumble(bool left, float strength, float seconds)
        {
            strength *= PlayerProfile.Current.settings.haptics / 9f;
            float now = Time.unscaledTime; if (strength < 0.01f || now < (left ? leftUntil : rightUntil) && strength <= (left ? leftHard : rightHard)) return; // only something stronger cuts in
            if (left) { leftUntil = now + seconds; leftHard = strength; } else { rightUntil = now + seconds; rightHard = strength; }
            var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            if (device.isValid) device.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
        }

        public void Dispose() { map.Disable(); map.Dispose(); }
    }

    /// <summary>
    /// Keyboard and mouse. Moves two virtual arms, never the body, so what is tested on a desk is what ships in the headset.
    /// </summary>
    public sealed class DesktopPlayerInput : IPlayerInput
    {
        readonly DesktopHandSimulator arms;
        readonly ILocomotionWorld world;
        float pitch, leftRoll, rightRoll, pressAt; bool busy; PressButton pending; PressSlider dragging;
        public bool CursorFree;
        /// <summary>Something to press or to drag is under the dot.</summary>
        public bool OnSomething { get; private set; }
        public bool IsVR => false;

        public DesktopPlayerInput(ILocomotionWorld world) { this.world = world; arms = new DesktopHandSimulator(world); }

        public PlayerFrame Read(ArmLocomotionSolver body, float dt)
        {
            var f = new PlayerFrame();
            Keyboard k = Keyboard.current; Mouse mouse = Mouse.current;
            if (k == null || mouse == null) { f.HeadRotation = f.LeftRotation = f.RightRotation = Quaternion.identity; f.Pose = arms.Tick(default, body, dt); return f; }

            Vector2 look = CursorFree ? Vector2.zero : mouse.delta.ReadValue() * 0.11f;
            pitch = Mathf.Clamp(pitch - look.y, -88f, 88f);
            f.Turn = look.x;
            f.HeadRotation = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 aim = f.HeadRotation * Vector3.forward;
            leftRoll = Mathf.MoveTowards(leftRoll, k.qKey.isPressed ? 80f : 0f, dt * 420f); rightRoll = Mathf.MoveTowards(rightRoll, k.eKey.isPressed ? -80f : 0f, dt * 420f);

            float Axis(bool minus, bool plus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
            Vector3 dir = body.Yaw * aim; bool fishing = Fishing.Angler.One != null && Fishing.Angler.One.Out, armed = (Arena.Shooter.Armed || fishing) && !CursorFree, walking = k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed || k.spaceKey.isPressed, raised = armed && !walking, gunLeft = fishing ? Fishing.Angler.One.Left : Arena.Shooter.ArmedLeft; // a pistol is held out in front unless the arms are needed for running
            bool hit = world.Sweep(body.HeadPosition, 0.02f, dir, 6f, out SweepHit aimHit);
            // What is under the dot can be clicked. Panels are not solid, so a hand on its own would reach straight through them.
            float room = hit ? Mathf.Min(aimHit.Distance + 0.08f, 1.15f) : 1.15f, far = 0f; int value = 0; PressButton button = CursorFree ? null : PressButton.Under(body.HeadPosition, dir, room, out far); PressSlider slider = CursorFree || button != null ? null : PressSlider.Under(body.HeadPosition, dir, room, out _, out value);
            bool click = !CursorFree && mouse.leftButton.wasPressedThisFrame, poke = k.fKey.wasPressedThisFrame || (click && button != null); OnSomething = button != null || slider != null || dragging != null;
            if (click) { busy = button != null || slider != null; dragging = slider; } if (!mouse.leftButton.isPressed) { if (dragging != null) dragging.Drop(); dragging = null; busy = false; } if (dragging != null && slider == dragging) dragging.Drag(value);
            if (poke && button != null) { pending = button; pressAt = Time.unscaledTime + 0.09f; } if (pending != null && Time.unscaledTime >= pressAt) { pending.Poke(); pending = null; }
            Quaternion finger = Quaternion.LookRotation(aim, Vector3.up);
            var intent = new DesktopIntent
            {
                Move = new Vector2(Axis(k.aKey.isPressed, k.dKey.isPressed), Axis(k.sKey.isPressed, k.wKey.isPressed)),
                Jump = k.spaceKey.isPressed, Sprint = k.leftShiftKey.isPressed, Crouch = k.leftCtrlKey.isPressed,
                LeftReach = !CursorFree && (raised && gunLeft || !armed && !busy && mouse.leftButton.isPressed), RightReach = !CursorFree && (raised && !gunLeft || mouse.rightButton.isPressed), Poke = poke, PokeAt = button != null ? aim * (far + 0.010f) - finger * LocalPlayer.FingerTip : (Vector3?)null,
                Look = aim, AimDistance = raised ? 0.62f : hit ? aimHit.Distance : 6f
            };
            f.Pose = arms.Tick(intent, body, dt);
            Quaternion Hand(Vector3 local, float roll, bool reaching)
            {
                Vector3 out_ = (local - f.Pose.Head + new Vector3(0f, 0.18f, 0f)).normalized;
                Vector3 point = reaching ? aim : Vector3.Slerp(out_, Vector3.forward, 0.55f);
                return Quaternion.LookRotation(point, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            }
            f.LeftRotation = Hand(f.Pose.LeftHand, leftRoll, intent.LeftReach); f.RightRotation = Hand(f.Pose.RightHand, rightRoll, intent.RightReach || arms.Poking);
            float relax = intent.Move.sqrMagnitude > 0f ? 0.35f : 0.1f;
            f.LeftFingers = new FingerPose { Index = intent.LeftReach ? 0f : relax, Grip = intent.LeftReach ? 0.7f : relax, Thumb = relax }; f.RightFingers = new FingerPose { Index = intent.RightReach ? 0f : relax, Grip = intent.RightReach ? 0.7f : relax, Thumb = relax };
            f.LeftGrab = intent.LeftReach && k.gKey.isPressed; f.RightGrab = intent.RightReach && k.gKey.isPressed;
            f.LeftAim = f.RightAim = f.HeadRotation; f.LeftTrigger = f.RightTrigger = armed && !busy && mouse.leftButton.isPressed ? 1f : 0f; f.Reload = k.rKey.wasPressedThisFrame; // a click on a button is not a shot
            f.Menu = k.tabKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame; f.Recenter = !armed && k.rKey.wasPressedThisFrame; f.Developer = k.f1Key.wasPressedThisFrame; f.Talk = k.vKey.isPressed;
            return f;
        }

        public void Rumble(bool left, float strength, float seconds) { }
        public void Dispose() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
