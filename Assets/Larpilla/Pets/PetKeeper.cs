using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>
    /// Your own pet. This headset decides where it goes and tells the room. Stroke it with an open hand, squeeze to pick it up, let go to
    /// put it down or throw it, hold a fish in front of its mouth to feed it.
    /// </summary>
    [DefaultExecutionOrder(165)]
    public sealed class PetKeeper : MonoBehaviour
    {
        public static PetKeeper One { get; private set; } public LocalPlayer player; public PetBrain Brain { get; private set; } public PetBody Body { get; private set; } public bool Here => Brain != null;
        RoomClient room; PetRecord worn; LarpText label; float tellAt, walked, fedAt; readonly StrokeSense sense = new StrokeSense(); PetMood told; int hand = -1; readonly bool[] closed = new bool[2]; readonly Vector3[] was = new Vector3[2], pace = new Vector3[2]; Vector3 lastAt; Color fur; float zed, clapAt; int tricks = 1;
        /// <summary>Pets stay out of the Grid. Nobody wants them to see that.</summary>
        static bool Allowed => Travel.Here != Places.Grid && !Travel.OnTheWay;

        void OnEnable() { One = this; Table.Follow(OnRoom); Sfx.Played += OnSound; }
        void OnDisable() { if (One == this) One = null; Table.Unfollow(OnRoom); OnRoom(null); Send(false); Sfx.Played -= OnSound; }
        void Start() { player.Teleported += OnMoved; } void OnDestroy() { if (player != null) player.Teleported -= OnMoved; }
        void OnMoved() { if (Brain != null) { Drop(Vector3.zero); Brain.Jump(Owner()); } }
        void OnRoom(RoomClient c) { if (room != null) room.PetStroked -= OnStroked; room = c; if (room != null) room.PetStroked += OnStroked; }
        /// <summary>Somebody else strokes our pet.</summary>
        void OnStroked(PlayerCard by) { if (Brain == null) return; Brain.Stroke(); Joy(); }

        /// <summary>What we tell others about it.</summary>
        public static PetLook Look { get { var c = Savings.Career; byte id = c.PetOn; if (id == 0) return default; var r = c.PetOf(id); return new PetLook { Kind = id, Coat = r.coat, Hat = r.hat, Name = r.name }; } }

        PetOwner Owner()
        {
            var a = player.avatar; Vector3 chest = a.Poser.Position[(int)ApeBone.Chest]; Quaternion turn = player.Body.Yaw; Vector3 look = player.eyes.transform.forward; look.y = 0f; if (look.sqrMagnitude < 0.01f) look = turn * Vector3.forward;
            return new PetOwner { Head = player.Body.HeadPosition, Pace = player.Body.Velocity, Yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, Back = chest + turn * new Vector3(0f, -0.07f, -0.185f) };
        }

        void LateUpdate()
        {
            if (player == null || player.Body == null || player.avatar == null) return; var c = Savings.Career; byte want = Allowed && !BootScreen.Showing ? c.PetOn : (byte)0; if ((Brain != null ? Brain.Kind.Id : 0) != want) Fetch(want); if (Brain == null) return; float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var r = c.PetOf(want); var mine = PlayerProfile.Current.Fur; if (r.coat != worn.coat || r.hat != worn.hat || r.name != worn.name || mine != fur) { worn = r; fur = mine; Body.Dress(Brain.Kind, r.coat, fur); Body.Wear(r.hat); label.Text = r.name; }
            Brain.Night = Travel.Here != Places.Home && Skies.IsNight(SharedClock.Now); Brain.Merry = Travel.Here != Places.Home && Skies.IsRaining(SharedClock.Now) && (Brain.Kind.Key is "frog" or "duck" or "penguin" or "crab" or "bubble"); Brain.Friend = null; float close = 2.6f; foreach (var g in PetGuest.All) if (g.Here && (g.Body.transform.position - Brain.At).magnitude < close) { close = (g.Body.transform.position - Brain.At).magnitude; Brain.Friend = g.Body.transform.position; }
            float water = WaterMap.Shipped.IsWet(Brain.At + Vector3.up * 0.05f) ? WaterMap.Shipped.At(Brain.At).Level : -1000f; for (float left = dt; left > 0f; left -= 1f / 60f) Brain.Step(Mathf.Min(left, 1f / 60f), Owner(), water); Touch(); Clap(); Feed();
            Body.Pose(dt, Brain.At, Brain.Yaw, Brain.Pace, Brain.Standing, Brain.Mood, Brain.Since, Brain.Trick, Brain.Mood == PetMood.Look && Brain.Friend.HasValue ? Brain.Friend.Value + Vector3.up * 0.2f : player.eyes.transform.position); Name(); if (Brain.Mood == PetMood.Sleep && Time.time > zed) { zed = Time.time + 1.6f; PetJoyBurst.Zed(Body.Head.position + Vector3.up * 0.06f); Sfx.Play("pet_snore", Body.Head.position, 0.35f, 1f, 4f); }
            // walks together make friends
            if (Brain.Mood == PetMood.Follow && Brain.Standing) { walked += Mathf.Min((Brain.At - lastAt).magnitude, 0.3f); if (walked > 50f) { walked = 0f; Friend(PetJoy.Walk, 1); } } lastAt = Brain.At; Tell();
        }

        void Fetch(byte id)
        {
            Drop(Vector3.zero); if (Body != null) Destroy(Body.gameObject); Body = null; Brain = null; worn = default; if (id == 0) { Send(false); return; } var kind = PetKinds.Of(id); if (kind == null) return;
            Brain = new PetBrain(kind, player.World, id * 31 + Mathf.RoundToInt(Time.realtimeSinceStartup * 10f)); var g = new GameObject("Pet"); g.layer = gameObject.layer; Body = g.AddComponent<PetBody>(); worn = Savings.Career.PetOf(id); fur = PlayerProfile.Current.Fur; Body.Dress(kind, worn.coat, fur); Body.Wear(worn.hat); label = LarpText.Create(g.transform, worn.name, Vector3.zero, 0.045f, Palette.Bone, Align.Centre, Face.Title); Brain.Jump(Owner()); lastAt = Brain.At;
        }
        void Name() { Vector3 to = player.eyes.transform.position - Brain.At; bool near = to.sqrMagnitude < 6f && Brain.Mood != PetMood.Ride && Brain.Mood != PetMood.Held; if (label.gameObject.activeSelf != near) label.gameObject.SetActive(near); if (!near) return; label.transform.position = Brain.At + Vector3.up * (Brain.Kind.Tall + 0.10f + (worn.hat != 0 ? 0.06f : 0f)); to.y = 0f; if (to.sqrMagnitude > 0.01f) label.transform.rotation = Quaternion.LookRotation(to); }

        // ---- hands ----
        void Touch()
        {
            var p = player; Vector3 head = Body.Head.position + Vector3.up * 0.03f, middle = Brain.At + Vector3.up * (Brain.Kind.Tall * 0.45f); for (int h = 0; h < 2; h++)
            {
                Vector3 at = h == 0 ? p.Body.Left.Target : p.Body.Right.Target; bool grip = h == 0 ? p.Frame.LeftGrab : p.Frame.RightGrab; pace[h] = Vector3.Lerp(pace[h], (at - was[h]) / Mathf.Max(Time.deltaTime, 0.001f), 0.5f); if ((at - was[h]).sqrMagnitude > 1f) pace[h] = Vector3.zero; was[h] = at; bool squeezed = grip && !closed[h]; closed[h] = grip;
                if (hand == h) { if (grip) { p.KeepFree(h == 0); Brain.Hold(at + Vector3.up * (0.02f - Brain.Kind.Tall * 0.5f), Mathf.LerpAngle(Brain.Yaw, Owner().Yaw + 180f, 1f - Mathf.Exp(-6f * Time.deltaTime))); } else Drop(pace[h] - p.Body.Velocity * 0.2f); continue; }
                if (!squeezed || hand >= 0 || Brain.Mood == PetMood.Ride || Brain.Mood == PetMood.Leap || Mathf.Min((at - head).magnitude, (at - middle).magnitude) > 0.20f || Grabber.Holding(h) || Grabber.Taken[h]) continue; hand = h; Grabber.Taken[h] = true; Brain.Hold(Brain.At, Brain.Yaw); Body.Say(); p.Input.Rumble(h == 0, 0.35f, 0.04f); Sfx.Play("cloth", at, 0.5f);
            }
            if (Brain.Mood != PetMood.Ride && Brain.Mood != PetMood.Leap && sense.Feel(p, Body, Brain.At, hand)) { Brain.Stroke(); Savings.Career.Count(Stat.PetsStroked); Friend(PetJoy.Stroke, 1); }
        }
        /// <summary>Two open hands that meet fast: a clap. That is how you ask for a trick.</summary>
        void Clap()
        {
            var p = player; if (p.Frame.LeftGrab || p.Frame.RightGrab || Time.time < clapAt || (Brain.At - p.Body.HeadPosition).sqrMagnitude > 9f) return; Vector3 gap = p.Body.Right.Target - p.Body.Left.Target; float d = gap.magnitude; if (d > 0.15f || Vector3.Dot(pace[0] - pace[1], gap / Mathf.Max(d, 0.01f)) < 0.8f) return; clapAt = Time.time + 0.9f; Sfx.Play("slap", (p.Body.Left.Target + p.Body.Right.Target) * 0.5f, 0.6f, 1f, 14f); p.Input.Rumble(true, 0.4f, 0.03f); p.Input.Rumble(false, 0.4f, 0.03f);
            if (Brain.Show(tricks++ % 3)) { Savings.Career.Count(Stat.PetTricks); Friend(PetJoy.Walk, 1); }
        }
        /// <summary>A gong, a crash, a big splash: it jumps.</summary>
        void OnSound(string what, Vector3 at, float loud) { if (Brain == null || loud < 0.3f || System.Array.IndexOf(Loud, what) < 0 || (at - Brain.At).sqrMagnitude > 36f) return; Brain.Startle(); }
        static readonly string[] Loud = { "gong", "drum_crash", "arms_hit", "splash", "launch", "bonk_clang", "zip_on" };
        void Drop(Vector3 v) { if (hand < 0) return; Grabber.Taken[hand] = false; hand = -1; Brain?.Let(v); }
        void Feed()
        {
            if (Time.time < fedAt || Brain.Mood == PetMood.Ride) return; foreach (var f in FishProp.All)
            {
                if (f == null || !f.Ours || !f.Thing.HeldHere || f.Kind.IsJunk || (f.transform.position - Body.Head.position).sqrMagnitude > 0.20f * 0.20f) continue; fedAt = Time.time + 2f; int joy = PetJoys.Meal((int)f.Kind.rarity); Brain.Feed(); Sfx.Play("pet_munch", Body.Head.position, 0.6f, 1f, 8f); f.Thing.Drop(Vector3.zero, Vector3.zero); f.Vanish(); Savings.Career.Count(Stat.PetsFed); Friend(PetJoy.Meal, joy); Joy(); return;
            }
        }
        void Joy() => PetJoyBurst.Hearts(Body.Head.position + Vector3.up * 0.08f, 3);
        void Friend(PetJoy what, int much) { int before = PetJoys.Level(Savings.Career.PetOf(Brain.Kind.Id).hearts); Savings.Career.Befriend(Brain.Kind.Id, what, much); if (PetJoys.Level(Savings.Career.PetOf(Brain.Kind.Id).hearts) > before) { Sfx.Play("pet_friend", Body.Head.position, 0.8f, 1f, 10f); PetJoyBurst.Hearts(Body.Head.position, 12); } }

        // ---- telling ----
        void Tell()
        {
            if (room == null) return; bool calm = Brain.Mood == PetMood.Ride || Brain.Standing && Brain.Pace.sqrMagnitude < 0.01f; if (Brain.Mood == told && Time.unscaledTime < tellAt) return; tellAt = Time.unscaledTime + (calm ? 0.8f : 0.16f); told = Brain.Mood; Send(true);
        }
        void Send(bool along) { if (room == null) return; room.ShowPet(along && Brain != null ? new PetState { Mood = (byte)Brain.Mood, Trick = (byte)Brain.Trick, Standing = Brain.Standing, At = Brain.At, Yaw = Brain.Yaw } : new PetState { Mood = PetState.Gone }); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => One = null;
    }
}
