using System;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>
    /// Your fishing. Reach over your shoulder for the rod, hold the trigger, swing, let go. Pull when it bites, then turn
    /// the crank with your other hand. This side feels and shows; what bites is decided by the room.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class Angler : MonoBehaviour
    {
        public enum Line : byte { Hanging, Flying, Floating, Grounded, Fighting, Landing, Returning }
        public LocalPlayer player; public CosmeticMount outfit; public Toast toast;

        public static Angler One { get; private set; }
        /// <summary>The rod is in your paw.</summary>
        public bool Out { get; private set; } public bool Left { get; private set; } public Line State { get; private set; } public Fight Fight { get; private set; } public RodView Rod => rod; public FishProp OnHook { get; private set; }
        /// <summary>Something is pulling and wants to be hooked.</summary>
        public bool Biting { get; private set; } public bool Cranking { get; private set; } /// <summary>Metres of line wound in each second.</summary>
        public float Wind { get; private set; }
        public Water Water { get; private set; } /// <summary>How fast and which way the last cast left the rod.</summary>
        public Vector3 Thrown { get; private set; }
        /// <summary>Raised when we caught something: the fish, and what was special about it.</summary>
        public static event Action<FishProp, CatchNews> Caught;
        static bool Easy => PlayerProfile.Current.settings.easyFishing;

        const float Reach = 30f; RodView rod; RoomClient room; FishView shadow; Quaternion held = Quaternion.identity; bool pulled, armed, fresh, clean, asked; float peak, peakAt, since, lineOut, level, dip, landAt, tellAt, buzzAt, hint, up, bearingRun; Vector3 best, at, speed, swing, outward, seen; readonly bool[] grabbed = new bool[2], behind = new bool[2];
        float crank, crankWas, tickAt, spare; int taught; LarpText mark; AudioSource drag; Transform gauge; MeshRenderer fill; LarpText metres;

        void OnEnable() { One = this; Table.Follow(OnRoom); Savings.GearChanged += OnGear; }
        void OnDisable() { if (One == this) One = null; Table.Unfollow(OnRoom); Savings.GearChanged -= OnGear; Listen(null); if (Out) PutAway(); }
        void OnRoom(RoomClient c) { Listen(c); if (Out && State != Line.Hanging) Bring(); OnHook = null; }
        void Listen(RoomClient c)
        {
            if (room != null) { room.Bitten -= OnBite; room.Hooked -= OnHooked; room.Caught -= OnCaught; room.FishSpawned -= OnFish; room.PropRemoved -= OnGone; } FishProp.Clear(); room = c;
            if (room != null) { room.Bitten += OnBite; room.Hooked += OnHooked; room.Caught += OnCaught; room.FishSpawned += OnFish; room.PropRemoved += OnGone; }
        }
        void OnFish(PropState s, FishTag tag) => FishProp.Spawn(s, tag); void OnGone(ushort id) { if (OnHook != null && OnHook.Thing.id == id) OnHook = null; FishProp.Remove(id); }
        void OnGear(GearKind k) { if (Out && k != GearKind.Bait && k != GearKind.Box) { Dress(); if (State != Line.Hanging) Bring(); } }
        void Dress() => rod.Equip(Savings.Using(GearKind.Rod).Id, Savings.Using(GearKind.Reel).Id, Savings.Using(GearKind.Bobber).Id);

        /// <summary>There is water to fish in on this map.</summary>
        public static bool Allowed { get { foreach (var p in WaterMap.Shipped.Pools) if (p.map == MapAtmosphere.CurrentMap) return true; return false; } }

        // ---- taking the rod ----------------------------------------------------------------------------------------

        public void Take(bool left)
        {
            if (Out && Left == left) return; if (Out) PutAway(); if (Grabber.Holding(left ? 0 : 1)) return; Out = true; Left = left; Grabber.Taken[left ? 0 : 1] = true; outfit.HandsBusy = true;
            if (rod == null) { var g = new GameObject("Rod") { layer = player.avatar.gameObject.layer }; g.transform.SetParent(transform, false); rod = g.AddComponent<RodView>(); drag = g.AddComponent<AudioSource>(); drag.clip = Resources.Load<AudioClip>("Audio/reel_drag"); drag.loop = true; drag.playOnAwake = false; drag.spatialBlend = 1f; drag.volume = 0f; drag.minDistance = 0.5f; drag.maxDistance = 12f; drag.rolloffMode = AudioRolloffMode.Linear; }
            rod.gameObject.SetActive(true); Dress(); rod.Hold(player.avatar, left); held = Aim(); State = Line.Hanging; armed = false; pulled = true; Sfx.Play("rod_out", player.Body.HeadPosition, 0.7f); player.Input.Rumble(left, 0.5f, 0.05f);
            if (taught++ == 0 && Savings.Career[Stat.FishCaught] < 3) toast.Show("HOLD THE TRIGGER, SWING, LET GO", Palette.Bone, 5f);
        }
        public void PutAway()
        {
            if (!Out) return; if (State != Line.Hanging) Bring(); DropFish(); Release(); Out = false; Grabber.Taken[Left ? 0 : 1] = false; outfit.HandsBusy = false; if (rod != null) rod.gameObject.SetActive(false); if (gauge != null) gauge.gameObject.SetActive(false); if (drag != null) drag.Stop(); Sfx.Play("rod_in", player.Body != null ? player.Body.HeadPosition : transform.position, 0.6f); room?.ShowRod(default);
        }
        Quaternion Aim() => player.Aim(Left) * Quaternion.Euler(-RodView.Raise, 0f, 0f);

        /// <summary>A rod lives on your back. Close a hand behind your head to take it, and again to put it away.</summary>
        void Shoulder()
        {
            var f = player.Frame; for (int h = 0; h < 2; h++)
            {
                bool left = h == 0, grab = left ? f.LeftGrab : f.RightGrab; Vector3 p = Quaternion.Inverse(player.Body.Yaw * Flat(f.HeadRotation)) * ((left ? player.Body.Left.Position : player.Body.Right.Position) - player.Body.HeadPosition);
                bool back = p.z < -0.03f && p.y > -0.30f && p.y < 0.30f && Mathf.Abs(p.x) < 0.42f; if (back && !behind[h] && Time.time > hint) { hint = Time.time + 0.5f; player.Input.Rumble(left, 0.3f, 0.03f); } behind[h] = back;
                if (grab && !grabbed[h] && back && player.IsVR && !Grabber.Holding(h)) { if (Out && Left == left) PutAway(); else if (!Out) Take(left); } grabbed[h] = grab;
            }
        }
        static Quaternion Flat(Quaternion q) { Vector3 v = q * Vector3.forward; v.y = 0f; return v.sqrMagnitude > 0.001f ? Quaternion.LookRotation(v) : Quaternion.identity; }

        void Update()
        {
            if (player.Body == null) return; bool may = Allowed && !player.Held; if (Out && !may) PutAway(); if (may) Shoulder(); if (!Out) return;
            float dt = Time.deltaTime, squeeze = Left ? player.Frame.LeftTrigger : player.Frame.RightTrigger; held = Quaternion.Slerp(held, Aim(), 1f - Mathf.Exp(-dt * 34f));
            player.Hold(Left, held * RodView.HandTurn(Left), Vector3.zero, new FingerPose { Index = 0.50f + 0.35f * squeeze, Grip = 0.92f, Thumb = 0.80f }); Turn(dt, squeeze);
        }

        // ---- the crank ---------------------------------------------------------------------------------------------

        void Turn(float dt, float squeeze)
        {
            bool other = !Left, grab = other ? player.Frame.LeftGrab : player.Frame.RightGrab; Vector3 hand = other ? player.Body.Left.Position : player.Body.Right.Position; var reel = rod.Reel; if (reel == null || reel.crank == null) return; Transform axle = reel.crank; Vector3 pivot = axle.position;
            int h = other ? 0 : 1; if (Cranking) { if (!grab || (hand - pivot).sqrMagnitude > 0.32f * 0.32f) Release(); } else if (grab && !Grabber.Holding(h) && !Grabber.Taken[h] && (hand - pivot).sqrMagnitude < 0.17f * 0.17f) { Cranking = true; Grabber.Taken[h] = true; crankWas = Angle(hand); player.Input.Rumble(other, 0.4f, 0.03f); Sfx.Play("reel_click", pivot, 0.5f); }
            float turned = 0f; if (Cranking) { float a = Angle(hand); turned = Mathf.DeltaAngle(crankWas, a); if (Mathf.Abs(turned) > 100f) turned = 0f; crankWas = a; player.KeepFree(other); Vector3 knob = axle.TransformPoint(reel.knob); player.Hold(other, rod.transform.rotation * Quaternion.Euler(20f, other ? 80f : -80f, 0f), knob - hand, new FingerPose { Index = 0.75f, Grip = 0.75f, Thumb = 0.6f }); }
            float made = Mathf.Abs(turned) / 360f / Mathf.Max(dt, 0.001f) * Savings.Using(GearKind.Reel).Power; bool lazy = squeeze > 0.55f && fresh && State is Line.Floating or Line.Fighting; // one-handed: slower, but it works
            if (!Cranking && lazy) { made = Mathf.Max(0.75f, Savings.Using(GearKind.Reel).Power * 1.5f); turned = made / Mathf.Max(0.1f, Savings.Using(GearKind.Reel).Power) * 360f * dt; }
            Wind = Mathf.Lerp(Wind, Mathf.Min(made, 4.5f), 1f - Mathf.Exp(-dt * 11f)); if (Wind < 0.01f) Wind = 0f; crank += Left ? -turned : turned; rod.Crank = crank; spare += Mathf.Abs(turned); if (spare > 45f) { spare %= 45f; if (Time.time > tickAt) { tickAt = Time.time + 0.03f; Sfx.Play("reel_click", pivot, 0.35f, 1.1f, 8f); player.Input.Rumble(Cranking ? other : Left, 0.14f, 0.012f); } }
        }
        /// <summary>Where the hand is round the axle, in degrees.</summary>
        float Angle(Vector3 hand) { Vector3 q = rod.transform.InverseTransformPoint(hand) - rod.transform.InverseTransformPoint(rod.Reel.crank.position); return Mathf.Atan2(q.y, q.z) * Mathf.Rad2Deg; }
        void Release() { if (!Cranking) return; Cranking = false; Grabber.Taken[Left ? 1 : 0] = false; }

        // ---- the line ----------------------------------------------------------------------------------------------

        void LateUpdate()
        {
            if (!Out || rod.Rod == null) return; float dt = Mathf.Max(Time.deltaTime, 0.001f), squeeze = Left ? player.Frame.LeftTrigger : player.Frame.RightTrigger; bool pull = pulled ? squeeze > 0.35f : squeeze > 0.6f, down = pull && !pulled, let = !pull && pulled; pulled = pull; if (!pull) fresh = true;
            swing = rod.TipSpeed - player.Body.Velocity; up = Mathf.Lerp(up, swing.y, 1f - Mathf.Exp(-dt * 20f)); since += dt; Vector3 tip = rod.Tip;
            switch (State)
            {
                case Line.Hanging: Hang(down, let, tip); break; case Line.Flying: Fly(dt, tip); break; case Line.Floating: Wait(dt, tip, down); break;
                case Line.Grounded: if (since > 1.1f || Wind > 0.3f || down) Bring(); break; case Line.Fighting: Struggle(dt, tip); break; case Line.Landing: Landing(tip); break;
                case Line.Returning: at = Vector3.MoveTowards(at, tip + Vector3.down * 0.3f, dt * (6f + since * 22f)); if ((at - tip).sqrMagnitude < 0.30f) State = Line.Hanging; break;
            }
            if (OnHook != null && !OnHook.Thing.HeldHere) OnHook = null; if (OnHook != null) Offer();
            rod.LineOut = State != Line.Hanging; rod.Float = at; rod.Load = OnHook != null ? OnHook.Tag.Grams * 0.001f : 0f; rod.Tension = State == Line.Fighting ? Fight.Tension : State == Line.Landing ? 0.5f : State == Line.Floating ? Mathf.Clamp01(Wind * 0.12f + dip * 1.4f) : 0f; rod.Slack = State == Line.Fighting || State == Line.Landing ? 0f : State == Line.Flying ? 0.35f : Mathf.Clamp01(1f - Wind * 0.6f - dip * 3f);
            if (OnHook != null) OnHook.Thing.Ride(); Marks(tip); Gauge(); Tell(tip);
        }

        void Hang(bool down, bool let, Vector3 tip)
        {
            if (down) { if (OnHook != null) Keep(); armed = true; peak = 0f; best = Vector3.zero; Sfx.Play("reel_click", tip, 0.5f, 0.8f); player.Input.Rumble(Left, 0.25f, 0.02f); }
            if (!armed) return; float s = swing.magnitude; if (s > peak || s > 0.8f && Vector3.Dot(swing, best) < 0f) { peak = s; best = swing; peakAt = Time.time; } // back first, then forward: only the last swing counts
            Vector3 look = Ahead; bool through = peak > 5.5f && s < peak * 0.55f && best.x * look.x + best.z * look.z > 0.3f * peak; if (let || through) { armed = false; fresh = let; Throw(tip); } // forgot to let go: it still flies
        }

        /// <summary>Where the head is facing, along the ground.</summary>
        Vector3 Ahead { get { Vector3 v = player.Body.Yaw * player.Frame.HeadRotation * Vector3.forward; v.y = 0f; return v.sqrMagnitude > 0.001f ? v.normalized : player.Body.Yaw * Vector3.forward; } }

        void Throw(Vector3 tip)
        {
            var g = Savings.Using(GearKind.Rod); Vector3 ahead = Ahead; bool swung = peak > 2.4f && Time.time - peakAt < 0.45f;
            if (swung) { Vector3 v = best; Vector3 flat = new Vector3(v.x, 0f, v.z); flat = flat.magnitude > v.magnitude * 0.25f ? flat.normalized : ahead; float rise = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(v.y / Mathf.Max(0.01f, v.magnitude), -1f, 1f)) * Mathf.Rad2Deg, 20f, 46f) * Mathf.Deg2Rad, power = Mathf.Clamp(v.magnitude * 1.12f * g.Cast, 3f, 17.2f); speed = flat * (Mathf.Cos(rise) * power) + Vector3.up * (Mathf.Sin(rise) * power); }
            else if (Easy || !player.IsVR) speed = ahead * (6.4f * g.Cast) + Vector3.up * 5.6f; else speed = player.Body.Velocity * 0.5f; // no swing: straight down, which is what an ice hole wants
            at = rod.Hook + Vector3.up * 0.11f; State = Line.Flying; since = 0f; Biting = false; Thrown = speed; Savings.Career.Count(Stat.Casts); Sfx.Play(swung ? "cast" : "cast_soft", tip, Mathf.Clamp(speed.magnitude / 14f, 0.3f, 1f), Mathf.Lerp(0.9f, 1.15f, speed.magnitude / 17f)); player.Input.Rumble(Left, 0.5f, 0.06f);
        }

        void Fly(float dt, Vector3 tip)
        {
            speed += Vector3.down * (9.81f * dt); speed *= Mathf.Exp(-dt * 0.10f); Vector3 off = at - tip; off.y = 0f; if (off.sqrMagnitude > Reach * Reach) { speed.x *= Mathf.Exp(-dt * 14f); speed.z *= Mathf.Exp(-dt * 14f); }
            Vector3 next = at + speed * dt; var w = WaterMap.Shipped.At(next); bool wet = w.Wet && next.y <= w.Level && at.y >= w.Level - 0.4f;
            if (UnityEngine.Physics.Linecast(at, wet ? new Vector3(next.x, w.Level, next.z) : next, out var hit, Layers.Solid, QueryTriggerInteraction.Ignore)) { at = hit.point + hit.normal * 0.03f; State = Line.Grounded; since = 0f; Sfx.Play("bob_ground", at, 0.6f); if (Savings.Career[Stat.FishCaught] < 5 && taught < 6) { taught++; toast.Show("THAT IS NOT WATER", Palette.Bone, 1.6f); } return; }
            at = next; if (!wet) { if (since > 7f) Bring(); return; }
            at.y = level = w.Level; State = Line.Floating; since = 0f; dip = 0.5f; lineOut = Along(tip) + 0.4f; Water = w.Kind; Splash.At(at, 0.4f); room?.Cast(at, Savings.Using(GearKind.Rod).Id, (Bait)Savings.Career.Save.baitOn); player.Input.Rumble(Left, 0.2f, 0.03f);
        }
        float Along(Vector3 tip) { Vector3 d = at - tip; d.y = 0f; return d.magnitude; }

        void Wait(float dt, Vector3 tip, bool down)
        {
            dip = Mathf.MoveTowards(dip, Biting ? 0.26f : 0f, dt * (Biting ? 1.4f : 0.9f)); if (Biting && (down || up > 1.5f || Cranking && Wind > 0.4f || Easy && since > 0.25f)) { Biting = false; asked = true; since = 0f; room?.Strike(); player.Input.Rumble(Left, 1f, 0.12f); Sfx.Play("strike", tip, 0.8f); }
            float d = Along(tip); if (d > Reach + 6f) { Bring(); return; } if (Wind > 0f && !Biting && !asked) lineOut = Mathf.Min(lineOut, d) - Wind * dt; if (asked && since > 1f) asked = false;
            if (d > lineOut) { Vector3 to = tip - at; to.y = 0f; Vector3 moved = at + to.normalized * (d - lineOut); var w = WaterMap.Shipped.At(moved); if (!w.Wet || Mathf.Abs(w.Level - level) > 0.3f || lineOut < 0.9f) { Bring(); return; } at = moved; if (Time.time > buzzAt) { buzzAt = Time.time + 0.35f; Splash.Rings(new Vector3(at.x, level, at.z), 0.05f); } if (w.Kind != Water && since > 1.5f) { since = 0f; Water = w.Kind; room?.Cast(at, Savings.Using(GearKind.Rod).Id, (Bait)Savings.Career.Save.baitOn); } }
            at.y = level + 0.012f * Mathf.Sin(Time.time * 1.7f + at.x) + 0.008f * Mathf.Sin(Time.time * 2.9f + at.z) - dip;
        }

        void OnBite(BiteKind kind)
        {
            if (!Out || State != Line.Floating) return; since = 0f;
            if (kind == BiteKind.Nibble) { dip = 0.07f; Sfx.Play("nibble", at, 0.6f, 1f, 24f); Splash.Rings(new Vector3(at.x, level, at.z), 0.05f); player.Input.Rumble(Left, 0.28f, 0.05f); }
            else if (kind == BiteKind.Bite) { Biting = true; Splash.At(new Vector3(at.x, level, at.z), 0.45f); Sfx.Play("bite", at, 1f, 1f, 40f); player.Input.Rumble(Left, 0.95f, 0.30f); if (Savings.Career[Stat.FishCaught] < 3) toast.Show("PULL!", Palette.Hazard, 1.2f); }
            else if (Biting) { Biting = false; Savings.Career.UseBait(); toast.Show("IT TOOK THE BAIT AND LEFT", Palette.Bone, 1.6f); }
        }

        void OnHooked(int species, int grams, int seed)
        {
            var s = FishBook.Shipped.Find(species); if (!Out || s == null || State != Line.Floating) { room?.Unhook(); return; } asked = Biting = false; Savings.Career.UseBait(); Vector3 tip = rod.Tip; outward = at - tip; outward.y = 0f; outward = outward.sqrMagnitude > 0.01f ? outward.normalized : player.Body.Yaw * Vector3.forward; seen = at;
            Fight = new Fight(s, grams, Along(tip), Savings.Using(GearKind.Rod).Power, Easy, seed); State = Line.Fighting; since = 0f; clean = true; if (shadow == null) shadow = FishView.Make(transform); shadow.gameObject.SetActive(true); shadow.Show(s); shadow.transform.localScale = Vector3.one * s.Scale(grams); shadow.Dark = 0f;
            if (Savings.Career[Stat.FishCaught] < 3) toast.Show(player.IsVR ? "TURN THE CRANK! EASY WHEN IT RUNS" : "HOLD THE BUTTON TO REEL. EASY WHEN IT RUNS", Palette.Teal, 4f);
        }

        void Struggle(float dt, Vector3 tip)
        {
            Vector3 heading = held * Vector3.forward; heading.y = 0f; float lean = heading.sqrMagnitude > 0.01f ? Mathf.Clamp(Vector3.SignedAngle(outward, heading, Vector3.up) / 40f, -1f, 1f) : 0f; bool ran = Fight.Running, leapt = Fight.Leaping; Fight.Step(new Fight.Hands { Wind = Wind, Lift = Mathf.Clamp(up / 1.7f, -1f, 1f), Lean = lean }, dt); clean &= Fight.Worst < 0.9f;
            bearingRun = Mathf.Lerp(bearingRun, Fight.Run, 1f - Mathf.Exp(-dt * 4f)); Vector3 turned = Quaternion.Euler(0f, bearingRun * 95f / Mathf.Max(3f, Fight.Distance) * dt, 0f) * outward; Vector3 ground = new Vector3(tip.x, level, tip.z), p = ground + turned * Fight.Distance;
            if (IsWater(p)) { outward = turned; seen = p; } else if (IsWater(ground + outward * Fight.Distance)) seen = ground + outward * Fight.Distance; else for (int i = 1; i < 14; i++) { Vector3 q = ground + outward * (Fight.Distance + i * 0.4f); if (IsWater(q)) { seen = q; break; } }
            float leap = Fight.Leaping ? Mathf.Sin(Mathf.PingPong(Time.time * 4.5f, 1f) * Mathf.PI * 0.5f) : 0f, size = shadow.transform.localScale.x; if (Fight.Leaping != leapt) Splash.At(seen, Mathf.Clamp(size, 0.4f, 2.4f));
            Vector3 flat = new Vector3(at.x, level, at.z), way = seen - flat; at = Vector3.Lerp(flat, seen, 1f - Mathf.Exp(-dt * 7f)); at.y = level - 0.05f - 0.05f * Fight.Tension + leap * (0.5f + size * 0.6f);
            Vector3 swim = outward * (Fight.Running ? 1f : 0.35f) + Vector3.Cross(Vector3.up, outward) * (bearingRun * 1.4f) + way; Transform t = shadow.transform; Quaternion look = Quaternion.LookRotation(swim.sqrMagnitude > 0.001f ? swim.normalized : outward) * Quaternion.Euler(leap > 0f ? -40f + 60f * leap : 8f, 0f, leap * 25f); t.rotation = Quaternion.Slerp(t.rotation, look, 1f - Mathf.Exp(-dt * 6f)); t.position = at + Vector3.down * (0.10f + size * 0.10f) - t.rotation * (Fight.Fish.hook * size); shadow.Effort = 0.7f + 1.1f * Mathf.Abs(bearingRun);
            if (Time.time > buzzAt) { buzzAt = Time.time + 0.07f; float k = Fight.Tension; player.Input.Rumble(Left, Mathf.Clamp01(0.05f + k * k * 0.75f + (Fight.Running ? 0.10f : 0f)), 0.05f); if (UnityEngine.Random.value < 0.25f + Mathf.Abs(bearingRun) * 0.5f) Splash.Rings(seen, 0.10f + size * 0.12f); if (k > 0.85f && UnityEngine.Random.value < 0.4f) Sfx.Play("line_creak", tip, 0.5f, 0.9f + k * 0.4f, 6f); } if (Fight.Running && !ran) Splash.At(seen, Mathf.Clamp(size * 0.7f, 0.2f, 1.6f), 0.7f);
            switch (Fight.End)
            {
                case FightEnd.Landed: State = Line.Landing; since = landAt = 0f; Splash.At(seen, Mathf.Clamp(size, 0.4f, 2f)); break;
                case FightEnd.Snapped: Savings.Career.Count(Stat.LinesSnapped); Sfx.Play("line_snap", tip, 1f); player.Input.Rumble(Left, 1f, 0.15f); Lose(Fight != null && Fight.TooStrong ? "TOO STRONG FOR THIS ROD!  STOP CRANKING WHEN IT PULLS" : "THE LINE SNAPPED"); break;
                case FightEnd.Escaped: Lose(Fight != null && Fight.TooStrong ? "IT GOT AWAY.  A BETTER ROD WOULD HOLD IT" : "IT GOT AWAY"); break;
            }
        }
        bool IsWater(Vector3 p) { var w = WaterMap.Shipped.At(p); return w.Wet && Mathf.Abs(w.Level - level) < 0.4f; }
        void Lose(string why) { toast.Show(why, Palette.Alarm, 2f); Sfx.Play("lost", rod.Tip, 0.6f); Bring(); }

        /// <summary>It is out of the water. The room has to agree before it is ours, which takes a moment.</summary>
        void Landing(Vector3 tip)
        {
            at = Vector3.Lerp(at, tip + Vector3.down * 0.34f, 1f - Mathf.Exp(-Time.deltaTime * 9f)); if (shadow != null) { shadow.Panic = 1f; Hang(shadow.transform, Fight.Fish, shadow.transform.localScale.x, at + Vector3.down * 0.11f); }
            if (Time.time > landAt) { landAt = Time.time + 0.35f; room?.Land(tip); } if (since > 9f) Lose("IT GOT AWAY");
        }
        /// <summary>A fish on a hook hangs by its mouth, and swings a little.</summary>
        static void Hang(Transform t, Species s, float size, Vector3 hook) { Quaternion q = Quaternion.Euler(-90f + Mathf.Sin(Time.time * 3.1f) * 6f, 0f, 0f) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.3f) * 30f); if (s.style is 1 or 2 or 3 or 4) q = Quaternion.Euler(-70f, Mathf.Sin(Time.time * 1.1f) * 40f, 0f); t.SetPositionAndRotation(hook - q * (s.hook * size), q); }

        void OnCaught(PlayerCard who, FishTag tag, ushort id)
        {
            var s = FishBook.Shipped.Find(tag.Species); if (s == null) return; bool mine = room != null && who.Slot == room.Slot; if (!mine) { if (s.rarity >= 3 && !s.IsJunk) toast.Show(who.Name + " CAUGHT A " + FishBook.RarityNames[s.rarity] + " " + s.name + "!", FishBook.RarityColours[s.rarity], 3.5f); return; }
            var prop = FishProp.Find(id); if (shadow != null) shadow.gameObject.SetActive(false); State = Line.Hanging; Fight = null; if (prop == null) return; prop.Ours = true; OnHook = prop; prop.Thing.Carry(Left, () => { var t = prop.transform; Hang(t, s, prop.View.transform.localScale.x, rod.Hook); return (t.position, t.rotation); });
            float now = SharedClock.Now; var news = Savings.Career.Caught(s.id, s.rarity, (int)Water, tag.Grams, s.Xp(tag.Grams), Skies.IsNight(now), Skies.IsRaining(now), clean, tag.Key); Sfx.Play2D(s.rarity >= 4 && !s.IsJunk ? "catch_big" : s.IsJunk ? "catch_junk" : "catch", 0.8f); player.Input.Rumble(Left, 0.8f, 0.15f); player.Input.Rumble(!Left, 0.5f, 0.10f); Caught?.Invoke(prop, news);
        }

        /// <summary>The free hand can take the fish off the hook.</summary>
        void Offer()
        {
            int h = Left ? 1 : 0; bool grab = Left ? player.Frame.RightGrab : player.Frame.LeftGrab; Vector3 hand = Left ? player.Body.Right.Position : player.Body.Left.Position; if (!grab || Cranking || Grabber.Holding(h)) return;
            float near = OnHook.GetComponent<Collider>().bounds.SqrDistance(hand); if (near > 0.10f * 0.10f) return; var t = OnHook.Thing; t.Drop(Vector3.zero, Vector3.zero); OnHook = null; Grabber.Give(!Left, t);
        }
        void DropFish() { if (OnHook == null) return; OnHook.Thing.Drop(player.Body != null ? player.Body.Velocity : Vector3.zero, Vector3.zero); OnHook = null; }
        /// <summary>Into the box. Says so if there is no room.</summary>
        public bool Keep() { if (OnHook == null) return false; bool ok = Keep(OnHook); if (ok) OnHook = null; else DropFish(); return ok; }
        public bool Keep(FishProp f) { if (f == null || f.Leaving) return false; if (f.Pack()) { if (f.Thing.HeldHere) f.Thing.Drop(Vector3.zero, Vector3.zero); f.Vanish(); Sfx.Play("box_in", f.transform.position, 0.7f); return true; } toast.Show("YOUR BOX IS FULL. SELL SOME FISH AT THE MARKET", Palette.Hazard, 3f); return false; }

        /// <summary>The line comes back in, whatever was going on.</summary>
        void Bring() { if (State is Line.Floating or Line.Fighting or Line.Landing) room?.Unhook(); Biting = asked = false; Fight = null; if (shadow != null) shadow.gameObject.SetActive(false); State = Line.Returning; since = 0f; }

        // ---- signs -------------------------------------------------------------------------------------------------

        void Marks(Vector3 tip)
        {
            if (Biting && mark == null) { var g = new GameObject("Bite") { layer = Layers.Private }; g.transform.SetParent(transform, false); mark = LarpText.Create(g.transform, "!", Vector3.zero, 0.5f, Palette.Hazard, Align.Centre, Face.Title); } if (mark != null) { var m = mark.transform.parent; if (m.gameObject.activeSelf != Biting) m.gameObject.SetActive(Biting); if (Biting) { Vector3 eye = player.eyes.transform.position, p = new Vector3(at.x, level + 0.55f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 9f)), at.z); m.SetPositionAndRotation(p, Quaternion.LookRotation(eye - p)); m.localScale = Vector3.one * Mathf.Clamp((eye - p).magnitude * 0.14f, 0.5f, 3f); } }
            float want = State == Line.Fighting && Fight.Running && Wind < 0.4f ? 0.5f : 0f; want *= PlayerProfile.Current.settings.effectsVolume / 9f; drag.volume = Mathf.MoveTowards(drag.volume, want, Time.deltaTime * 4f); drag.pitch = 0.8f + 0.6f * Mathf.Abs(bearingRun); if (drag.volume > 0.01f != drag.isPlaying) { if (drag.isPlaying) drag.Stop(); else drag.Play(); }
        }

        /// <summary>A small light bar above the reel: how close the line is to breaking, and how far there is to go.</summary>
        void Gauge()
        {
            bool on = State == Line.Fighting; if (gauge == null) { if (!on) return; gauge = new GameObject("Gauge") { layer = Layers.Private }.transform; gauge.SetParent(transform, false); UiKit.AddSlab(gauge, new Vector3(0f, 0f, -0.006f), new Vector3(0.190f, 0.052f, 0.008f), Palette.Ink, 0.5f); fill = UiKit.AddSlab(gauge, new Vector3(0f, -0.010f, 0f), new Vector3(0.174f, 0.018f, 0.006f), Palette.Teal, 1.4f); metres = LarpText.Create(gauge, "", new Vector3(0f, 0.013f, 0.003f), 0.018f, Palette.Bone, Align.Centre, Face.Title); }
            if (gauge.gameObject.activeSelf != on) gauge.gameObject.SetActive(on); if (!on) return; float k = Mathf.Clamp01(Fight.Tension); fill.transform.localScale = new Vector3(Mathf.Max(0.01f, k), 1f, 1f); fill.transform.localPosition = UiKit.At(new Vector3((k - 1f) * 0.087f, -0.010f, 0f)); UiKit.Paint(fill, k > 0.86f ? Palette.Alarm : k > 0.62f ? Palette.Hazard : Palette.Teal, 1.4f); metres.Text = Fight.Running ? Fight.Run > 0f ? "RUNNING >>" : "<< RUNNING" : Fight.Distance.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " M"; metres.Color = k > 0.86f ? Palette.Alarm : Palette.Bone;
            Vector3 p = rod.transform.TransformPoint(new Vector3(0f, 0.10f, 0.16f)), eye = player.eyes.transform.position; gauge.SetPositionAndRotation(p, Quaternion.LookRotation(eye - p));
        }

        void Tell(Vector3 tip)
        {
            if (room == null || !Table.Online || Time.unscaledTime < tellAt) return; tellAt = Time.unscaledTime + (State == Line.Hanging ? 0.5f : 0.12f);
            room.ShowRod(new RodState { Out = true, Left = Left, LineOut = State != Line.Hanging, Hooked = State == Line.Fighting, Rod = (byte)Savings.Using(GearKind.Rod).Id, Reel = (byte)Savings.Using(GearKind.Reel).Id, Bobber = (byte)Savings.Using(GearKind.Bobber).Id, Float = at, Tension = rod.Tension, Fish = (ushort)(Fight?.Fish.id ?? 0), Grams = Fight?.Grams ?? 0 });
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { One = null; Caught = null; }
    }
}
