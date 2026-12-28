using System.Collections.Generic;
using Larpilla.Arena;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>
    /// Something on the roof that makes music: drums, a xylophone, a piano, a gong. Come near and you have mallets in your hands, or a
    /// finger stretched out for the keys. The harder the blow, the louder the note, and everybody around hears it.
    /// </summary>
    public sealed class BandInstrument : MonoBehaviour
    {
        public static readonly List<BandInstrument> All = new List<BandInstrument>(); public Instrument kind;
        struct Key { public Vector3 At; public Vector2 Size; public bool Round; public int Midi; public string Sound; public Transform Part; public Color Ink; } Key[] keys = System.Array.Empty<Key>(); float[] lit = System.Array.Empty<float>(); Blocks blocks; Transform[] mallets; readonly int[] on = { -1, -1 }; readonly bool[] above = new bool[2]; readonly Vector3[] was = new Vector3[2]; readonly float[] ready = new float[2]; bool awake; float counted; int pending; RoomClient room;
        static readonly int[] White = { 0, 2, 4, 5, 7, 9, 11 };
        Vector3 World(Vector3 local) => transform.TransformPoint(UiKit.At(local)); Vector3 Local(Vector3 world) => UiKit.At(transform.InverseTransformPoint(world));

        void OnEnable() { All.Add(this); Table.Follow(Join); } void OnDisable() { All.Remove(this); Table.Unfollow(Join); Join(null); }
        void Join(RoomClient r) { if (room != null) room.Noted -= Hear; room = r; if (room != null) room.Noted += Hear; }

        void Start()
        {
            var k = new List<Key>(); Transform skins = null; if (kind == Instrument.Drums || kind == Instrument.Gong) { skins = ArcadeParts.Take("skins", transform); }
            Transform Part(string n, Vector3 at) { foreach (Transform t in skins) if (t.name == n) { t.localPosition = UiKit.At(at); return t; } return null; }
            switch (kind)
            {
                case Instrument.Drums:
                    void Skin(string sound, string part, Vector3 at, float r) => k.Add(new Key { At = at, Size = Vector2.one * r, Round = true, Sound = sound, Part = part != null ? Part(part, at) : null });
                    Skin("drum_kick", null, new Vector3(0f, 0.590f, -0.74f), 0.25f); Skin("drum_snare", "snare", new Vector3(-0.36f, 0.502f, -0.22f), 0.18f); Skin("drum_tom1", "tom1", new Vector3(0f, 0.562f, -0.34f), 0.16f); Skin("drum_tom2", "tom2", new Vector3(0.34f, 0.582f, -0.30f), 0.15f); Skin("drum_hat", "hat", new Vector3(-0.68f, 0.712f, -0.30f), 0.16f); Skin("drum_crash", "crash", new Vector3(0.68f, 0.872f, -0.36f), 0.21f); break;
                case Instrument.Gong: k.Add(new Key { At = new Vector3(0f, 0.76f, -0.262f), Size = Vector2.one * 0.35f, Round = true, Sound = "gong", Part = Part("gong", new Vector3(0f, 0.76f, -0.30f)) }); if (k[0].Part != null) k[0].Part.localRotation = Quaternion.Euler(90f, 0f, 0f); break;
                case Instrument.Xylophone:
                    blocks = new Blocks(transform, 15, true, 0.5f, "Bars"); for (int i = 0; i < 15; i++) { int m = 72 + i / 7 * 12 + White[i % 7]; k.Add(new Key { At = new Vector3((i - 7) * 0.078f, 0.505f, -0.27f), Size = new Vector2(0.066f, 0.44f - 0.012f * i), Midi = m, Sound = "xylo_", Ink = Color.HSVToRGB(i / 15f * 0.86f, 0.72f, 0.95f) }); } break;
                case Instrument.Piano:
                    blocks = new Blocks(transform, 25, true, 0.35f, "Keys"); int w = 0; var black = new List<Key>(); for (int m = 60; m <= 84; m++) { bool isWhite = System.Array.IndexOf(White, (m - 60) % 12) >= 0; float x = isWhite ? (w - 7) * 0.064f : (w - 7.5f) * 0.064f; k.Add(new Key { At = new Vector3(x, isWhite ? 0.490f : 0.510f, isWhite ? -0.12f : -0.165f), Size = isWhite ? new Vector2(0.060f, 0.21f) : new Vector2(0.036f, 0.125f), Midi = m, Sound = "piano_", Ink = isWhite ? new Color(0.98f, 0.96f, 0.90f) : new Color(0.09f, 0.09f, 0.12f) }); if (isWhite) w++; } break;
            }
            if (skins != null) foreach (Transform t in skins) { bool used = false; foreach (var q in k) used |= q.Part == t; if (!used) t.gameObject.SetActive(false); }
            keys = k.ToArray(); lit = new float[keys.Length]; if (blocks != null) { blocks.Bounds(new Vector3(0f, 0.5f, -0.2f), new Vector3(1.3f, 0.3f, 0.7f)); for (int i = 0; i < keys.Length; i++) Draw(i); blocks.Flush(); }
            if (kind != Instrument.Piano) { mallets = new Transform[2]; for (int h = 0; h < 2; h++) mallets[h] = Mallet(); }
        }
        void Draw(int i) { var q = keys[i]; float down = kind == Instrument.Piano ? 0.010f * lit[i] : 0.004f * lit[i]; blocks.Place(i, new Vector3(q.At.x, q.At.y - down - 0.010f, q.At.z + q.Size.y * 0.5f), new Vector3(q.Size.x, 0.020f, q.Size.y)); blocks.Colour(i, Color.Lerp(q.Ink, kind == Instrument.Piano ? Palette.Teal : Color.white, lit[i] * 0.7f), 0.25f + 0.75f * lit[i]); }

        /// <summary>Everybody else's notes.</summary>
        void Hear(PlayerCard who, Instrument what, int key, float hard) { if (what != kind || Table.Client != null && who.Slot == Table.Client.Slot) return; Sound(key, hard); Lend(who.Id); }
        /// <summary>Whoever else plays here is seen with mallets in their hands, until a few seconds after the last note.</summary>
        sealed class Guest
        {
            public ulong Id; public ApeAvatar Ape; public Transform[] Sticks; public float Until;
            public void Sit(ApeAvatar a)
            {
                for (int h = 0; h < 2; h++) { Quaternion hand = h == 0 ? a.Pose.LeftRotation : a.Pose.RightRotation, hold = Stick(hand); Vector3 palm = a.Poser.Position[(int)(h == 0 ? ApeBone.Hand_L : ApeBone.Hand_R)] - hand * a.Poser.WristOffset; Sticks[h].SetPositionAndRotation(palm + hold * new Vector3(0f, 0f, 0.02f), hold); }
            }
        }
        readonly List<Guest> guests = new List<Guest>();
        void Lend(ulong id)
        {
            if (mallets == null) return; var ape = GridApes.Find(id)?.Avatar; if (ape == null) return; Guest g = null; foreach (var x in guests) if (x.Id == id) g = x;
            if (g == null) { g = new Guest { Id = id, Sticks = new[] { Mallet(), Mallet() } }; guests.Add(g); } if (g.Ape != ape) { if (g.Ape != null) g.Ape.Posed -= g.Sit; g.Ape = ape; ape.Posed += g.Sit; } g.Until = Time.time + 4f; Show(g, true);
        }
        Transform Mallet() { var t = ArcadeParts.Take(kind == Instrument.Gong ? "mallet_big" : "mallet", transform); t.gameObject.SetActive(false); return t; }
        static void Show(Guest g, bool on) { foreach (var t in g.Sticks) if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
        void Leave(Guest g) { if (g.Ape != null) g.Ape.Posed -= g.Sit; g.Ape = null; Show(g, false); }

        void Sound(int i, float hard)
        {
            if (i < 0 || i >= keys.Length) return; var q = keys[i]; lit[i] = 1f; awake = true; Vector3 at = World(q.At); float loud = 0.25f + 0.75f * hard; if (q.Midi == 0) { Sfx.Note(q.Sound, at, loud, 1f, kind == Instrument.Gong ? 60f : 45f); return; } int from = kind == Instrument.Piano ? 60 + Mathf.RoundToInt((q.Midi - 60) / 6f) * 6 : q.Midi >= 93 ? 93 : 72 + (q.Midi - 72) / 7 * 7; Sfx.Note(q.Sound + from, at, loud, Mathf.Pow(2f, (q.Midi - from) / 12f), 45f);
        }

        void LateUpdate()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || keys.Length == 0) return; float dt = Time.deltaTime; if (awake) { awake = false; for (int i = 0; i < lit.Length; i++) { if (lit[i] <= 0f) continue; lit[i] = Mathf.Max(0f, lit[i] - dt * (kind == Instrument.Gong ? 0.5f : 5f)); awake |= lit[i] > 0f; if (blocks != null) Draw(i); else if (keys[i].Part != null) Wobble(i); } blocks?.Flush(); }
            foreach (var g in guests) if (g.Sticks[0].gameObject.activeSelf && (Time.time > g.Until || g.Ape == null)) Leave(g);
            if (pending > 0 && Time.time > counted) { counted = Time.time + 1f; Savings.Career.Count(Stat.NotesPlayed, Mathf.Min(pending, 12)); pending = 0; }
            Vector3 me = Local(p.Body.HeadPosition); bool here = Mathf.Abs(me.x) < 1.1f && me.z > -0.25f && me.z < 0.95f && me.y > 0.1f && me.y < 1.7f && p.Input != null; for (int h = 0; h < 2; h++) Hand(p, h, here && !Larpilla.Physics.Grabber.Holding(h) && !Larpilla.Physics.Grabber.Taken[h]);
        }
        void Wobble(int i) { var t = keys[i].Part; float a = Mathf.Sin(Time.time * 38f) * lit[i]; if (kind == Instrument.Gong) t.localRotation = Quaternion.Euler(90f + Mathf.Sin(Time.time * 7f) * 9f * lit[i], 0f, 0f); else if (i >= 4) t.localRotation = Quaternion.Euler(a * 9f, 0f, a * 5f); else t.localPosition = UiKit.At(keys[i].At + Vector3.down * (0.008f * lit[i])); }

        void Hand(LocalPlayer p, int h, bool here)
        {
            bool left = h == 0; Vector3 hand = left ? p.Body.Left.Target : p.Body.Right.Target; Quaternion turn = left ? p.LeftHandRotation : p.RightHandRotation; Vector3 q = Local(hand); here &= Mathf.Abs(q.x) < 1.05f && q.y > 0.1f && q.y < 1.6f && q.z > -1.0f && q.z < 0.55f; if (mallets != null && mallets[h].gameObject.activeSelf != here) mallets[h].gameObject.SetActive(here); if (!here) { on[h] = -1; above[h] = false; return; } p.KeepFree(left);
            Vector3 tip; if (mallets != null) { Quaternion hold = Stick(turn); mallets[h].SetPositionAndRotation(hand + hold * new Vector3(0f, 0f, 0.02f), hold); tip = hand + hold * new Vector3(0f, 0f, kind == Instrument.Gong ? 0.33f : 0.30f); p.Hold(left, turn, Vector3.zero, new FingerPose { Index = 1f, Grip = 1f, Thumb = 1f }); } else tip = p.Fingertip(left);
            Vector3 now = Local(tip), before = was[h]; was[h] = now; Vector3 way = (now - before) / Mathf.Max(Time.deltaTime, 0.001f); if (way.sqrMagnitude > 900f) { on[h] = -1; return; }
            if (kind == Instrument.Gong) { var g = keys[0]; float far = new Vector2(now.x - g.At.x, now.y - g.At.y).magnitude; if (now.z > g.At.z + 0.06f) above[h] = true; if (above[h] && now.z <= g.At.z + 0.015f && far < g.Size.x && way.z < -0.25f && Time.time > ready[h]) { above[h] = false; ready[h] = Time.time + 0.25f; Play(h, 0, Mathf.Clamp01(-way.z / 4f)); } return; }
            int over = Over(now); if (over < 0 || now.y > keys[over].At.y + (kind == Instrument.Piano ? 0.004f : 0.010f)) { if (over < 0 || now.y > keys[over].At.y + 0.022f) { on[h] = -1; above[h] = true; } return; } if (over == on[h]) return;
            // from above, or sliding along from the key next door
            bool slid = on[h] >= 0 && now.y > keys[over].At.y - 0.06f && kind != Instrument.Drums; if (!slid && (!above[h] || way.y > -0.12f)) return; on[h] = over; above[h] = false; Play(h, over, slid ? 0.35f : Mathf.Clamp01(-way.y / (kind == Instrument.Piano ? 1.2f : 3.0f)));
        }
        static Quaternion Stick(Quaternion hand) => hand * Quaternion.Euler(-12f, 0f, 0f);
        int Over(Vector3 at) { int best = -1; for (int i = 0; i < keys.Length; i++) { var q = keys[i]; Vector3 d = at - q.At; if (q.Round ? new Vector2(d.x, d.z).magnitude > q.Size.x : Mathf.Abs(d.x) > q.Size.x * 0.5f + 0.002f || Mathf.Abs(d.z) > q.Size.y * 0.5f + 0.01f) continue; if (at.y < q.At.y - 0.16f) continue; if (best < 0 || q.At.y > keys[best].At.y) best = i; } return best; }
        void Play(int h, int key, float hard) { Sound(key, hard); Table.Client?.Note(kind, key, hard); LocalPlayer.Instance.Input.Rumble(h == 0, 0.25f + 0.5f * hard, 0.025f); pending++; }
        public int Keys => keys.Length; public Vector3 KeyAt(int i) => World(keys[i].At); public float Lit(int i) => lit[i]; void OnDestroy() { blocks?.Drop(); foreach (var g in guests) if (g.Ape != null) g.Ape.Posed -= g.Sit; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
    }
}
