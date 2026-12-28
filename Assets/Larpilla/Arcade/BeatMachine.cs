using System;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>APE BEAT. Four drums, two songs of our own. Notes come down the board and want to be hit when they land.</summary>
    public sealed class BeatMachine : ArcadeMachine
    {
        [Tooltip("The songs, in the order of Beat.json.")] public AudioClip[] clips = Array.Empty<AudioClip>(); const float Skin = 0.462f, Ahead = 1.7f; const int Most = 28; const double Lead = 0.9;
        static readonly Vector3[] Drum = { new Vector3(-0.525f, Skin, -0.15f), new Vector3(-0.175f, Skin, -0.07f), new Vector3(0.175f, Skin, -0.07f), new Vector3(0.525f, Skin, -0.15f) }; static readonly Color[] Inks = { new Color(1f, 0.35f, 0.66f), new Color(0.98f, 0.76f, 0.22f), new Color(0.22f, 0.90f, 0.82f), new Color(0.60f, 0.42f, 0.98f) };
        static readonly Vector3 Low = new Vector3(0f, 0.515f, -0.395f), High = new Vector3(0f, 1.980f, -1.268f); static SongBook book; readonly BeatRules rules = new BeatRules(); AudioSource voice; Blocks notes, rings; LarpText score, says, title; UiKit.Button[] pick; readonly float[] flash = new float[4]; readonly bool[] up = new bool[2]; readonly bool[] free = new bool[2]; double t; bool rolling; float judged, sayUntil; int song;
        public static SongBook Songs { get { if (book == null) { var a = Resources.Load<TextAsset>("Beat"); book = a != null ? JsonUtility.FromJson<SongBook>(a.text) : new SongBook(); } return book; } }

        protected override Bounds Reach => new Bounds(new Vector3(0f, 0.85f, -0.22f), new Vector3(1.45f, 1.0f, 0.85f));
        protected override void Build()
        {
            var g = new GameObject("Voice") { layer = gameObject.layer }; g.transform.SetParent(transform, false); g.transform.localPosition = UiKit.At(new Vector3(0f, 1f, -0.9f)); voice = g.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1f; voice.rolloffMode = AudioRolloffMode.Linear; voice.minDistance = 2.2f; voice.maxDistance = 17f; voice.dopplerLevel = 0f;
            // the board leans away from the player, so everything on it does
            notes = new Blocks(transform, Most, false, 1.5f, "Notes"); notes.Bounds(new Vector3(0f, 1.2f, -0.8f), new Vector3(1.6f, 1.8f, 1.2f)); rings = new Blocks(transform, 8, false, 1.6f, "Rings"); rings.Bounds(new Vector3(0f, 0.5f, -0.1f), new Vector3(1.6f, 0.4f, 0.8f));
            title = Text("PICK A SONG", new Vector3(0f, 2.14f, -1.278f), 0.085f, Palette.Bone, Align.Centre, Face.Title, 0.68f); score = Text("", new Vector3(0.54f, 2.14f, -1.278f), 0.075f, Palette.Hazard, Align.Centre, Face.Mono); says = Text("", new Vector3(0f, 1.36f, -0.88f), 0.13f, Palette.Bone, Align.Centre, Face.Title, 1.2f, Tilt);
            pick = new UiKit.Button[Songs.songs.Length]; for (int i = 0; i < pick.Length; i++) { int k = i; Vector3 at = On(i == 0 ? -0.35f : 0.35f, 0.16f) + new Vector3(0f, 0.012f, 0.02f); pick[i] = Knob(Songs.songs[i].name, at, Quaternion.Euler(Tilt, 0f, 0f), new Vector2(0.62f, 0.15f), i == 0 ? Palette.Teal : Palette.Hazard, () => Begin(k + 1)); pick[i].Label.Text = Songs.songs[i].name.Replace(' ', '\n'); }
        }
        static float Tilt => -Mathf.Atan2(High.z - Low.z, High.y - Low.y) * -Mathf.Rad2Deg;
        /// <summary>A place on the board: how far to the side, and how far up, 0 at the drums and 1 at the top.</summary>
        static Vector3 On(float x, float k) => Vector3.LerpUnclamped(Low, High, k) + Vector3.right * x;

        protected override void Stop() { if (voice == null) return; voice.Stop(); rolling = false; for (int i = 0; i < Most; i++) notes.Hide(i); notes.Flush(); foreach (var b in pick) b.Root.SetActive(true); Set(title, "PICK A SONG"); Set(score, Best > 0 ? Best.ToString() : ""); Set(says, ""); }
        protected override void Go(int seed, bool mine)
        {
            if (Songs.songs.Length == 0) return; song = Mathf.Clamp(seed - 1, 0, Songs.songs.Length - 1); var s = Songs.songs[song]; rules.Start(s); foreach (var b in pick) b.Root.SetActive(false); Set(title, s.name); Set(score, "0"); Set(says, mine ? "GET READY" : ""); judged = Time.time + 1.2f; t = -Lead; rolling = false; if (song < clips.Length) { voice.clip = clips[song]; voice.volume = 0.85f * PlayerProfile.Current.settings.effectsVolume / 9f; voice.PlayScheduled(AudioSettings.dspTime + Lead); }
        }
        protected override void Over(int s, bool mine, RunResult? how) { voice.Stop(); rolling = false; for (int i = 0; i < Most; i++) notes.Hide(i); notes.Flush(); foreach (var b in pick) b.Root.SetActive(true); Set(score, s.ToString()); int all = rules.Song != null ? rules.Song.notes.Length : 1; Set(says, how.HasValue && how.Value.Record && !how.Value.First ? "NEW BEST" : mine && rules.Missed == 0 ? "NOT ONE MISSED" : mine ? Mathf.RoundToInt(100f * (all - rules.Missed) / all) + " PERCENT" : ""); judged = Time.time + 6f; sayUntil = Time.time + 6f; if (mine) Sfx.Play(how.HasValue && how.Value.Record ? "arcade_best" : "arcade_end", World(new Vector3(0f, 1.4f, -0.9f)), 0.7f, 1f, 14f); }
        protected override void Idle(float dt) { if (sayUntil > 0f && Time.time > sayUntil) { sayUntil = 0f; Set(title, "PICK A SONG"); Set(says, ""); } for (int h = 0; h < 2; h++) Hand(h, false); Glow(dt); }

        protected override void Play(float dt, bool mine)
        {
            // the song itself is the clock: ours only fills the gaps between the times it reports
            t += Time.unscaledDeltaTime; if (voice.isPlaying && voice.timeSamples > 0) { double real = voice.timeSamples / (double)voice.clip.frequency; if (!rolling || System.Math.Abs(real - t) > 0.12) { t = real; rolling = true; } else t += (real - t) * 0.08; }
            float now = (float)t; if (mine) { for (int h = 0; h < 2; h++) Hand(h, true); int lost = rules.Advance(now); if (lost > 0) Judged(Judge.None, -1); Score(rules.Score); Set(score, rules.Score.ToString()); } else { rules.Advance(now); Set(score, Shown.ToString()); }
            Fall(now); Glow(dt); if (Time.time > judged) Set(says, mine && rules.Row >= 10 ? rules.Row + " IN A ROW" : ""); if (mine && !rules.Running) End(rules.Score);
        }
        void Fall(float now)
        {
            var s = rules.Song; int n = 0; if (s != null) for (int i = 0; i < s.notes.Length && n < Most; i++)
            {
                float d = s.At(i) - now; if (d > Ahead) break; if (d < -0.16f || rules.Done(i)) continue; float k = d / Ahead; int lane = s.Lane(i); Vector3 at = On((lane - 1.5f) * 0.35f, k); Lay(n, at, 0.27f, Mathf.Lerp(0.105f, 0.07f, k)); notes.Colour(n, d < 0f ? Color.Lerp(Inks[lane], Color.black, -d * 6f) : Inks[lane], 1f); n++;
            }
            for (; n < Most; n++) notes.Hide(n); notes.Flush();
        }
        /// <summary>Blocks stand upright, the board does not: so the whole mesh leans, and this finds the place in it.</summary>
        void Lay(int i, Vector3 at, float wide, float tall) { notes.Face.transform.localRotation = Quaternion.Euler(Tilt, 0f, 0f); Vector3 q = Quaternion.Inverse(notes.Face.transform.localRotation) * UiKit.At(at); notes.Place(i, UiKit.At(q) + Vector3.forward * 0.014f, new Vector3(wide, tall, 0f)); }
        void Glow(float dt) { rings.Face.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); for (int i = 0; i < 4; i++) { flash[i] = Mathf.Max(0f, flash[i] - dt * 5f); Vector3 q = Quaternion.Inverse(rings.Face.transform.localRotation) * UiKit.At(Drum[i] + Vector3.up * 0.004f); float w = 0.10f + 0.10f * flash[i]; rings.Place(i, UiKit.At(q), new Vector3(w, w, 0f), 45f); rings.Colour(i, Color.Lerp(Inks[i] * 0.55f, Color.white, flash[i]), 0.4f + 0.6f * flash[i]); } rings.Flush(); }

        void Hand(int h, bool playing)
        {
            var w = paws[h]; int lane = -1; float near = 0.20f; for (int i = 0; i < 4; i++) { Vector3 d = Drum[i] - w.At; d.y = 0f; if (d.magnitude < near) { near = d.magnitude; lane = i; } } bool here = w.Near && lane >= 0 && w.At.y < 1.1f && w.At.y > 0.1f; if (!here) { if (w.At.y > Skin + 0.12f || !w.Near) up[h] = w.Near; if (w.Near && playing && Mathf.Abs(w.At.x) < 0.9f && w.At.z < 0.3f && w.At.y > 0.3f && w.At.y < 1.4f) Fist(h, Skin + 0.045f); return; }
            Fist(h, Skin + 0.045f); if (w.At.y > Skin + 0.115f) up[h] = true; if (!up[h] || w.At.y > Skin + 0.055f || w.Way.y > -0.30f) return; up[h] = false; float hard = Mathf.Clamp01(0.35f - w.Way.y / 5f); flash[lane] = 1f; Buzz(h, 0.35f + 0.4f * hard, 0.03f); var j = Judge.None; if (playing) { j = rules.Strike(lane, (float)t - 0.02f, out _); if (j != Judge.None) Judged(j, lane); if (j == Judge.Perfect) Savings.Career.Count(Stat.PerfectNotes); Span<byte> m = stackalloc byte[2]; m[0] = (byte)lane; m[1] = (byte)j; Tell(m); } Sound(lane, playing && j == Judge.None ? 0.35f * hard : 0.7f * hard);
        }
        void Sound(int lane, float loud) => Sfx.Play(lane == 0 ? "drum_tom2" : lane == 1 ? "drum_kick" : lane == 2 ? "drum_snare" : "drum_tom1", World(Drum[lane]), loud, 1f, 14f);
        void Judged(Judge j, int lane) { judged = Time.time + 0.45f; Set(says, j switch { Judge.Perfect => "PERFECT", Judge.Good => "GOOD", Judge.Late => "OKAY", _ => "MISSED" }); says.Color = j switch { Judge.Perfect => Palette.Hazard, Judge.Good => Palette.Teal, Judge.Late => Palette.Bone, _ => Palette.Alarm }; if (j == Judge.None) Sfx.Play("beat_miss", World(new Vector3(0f, 0.6f, -0.3f)), 0.25f, 1f, 6f); }
        protected override void Heard(byte[] m) { if (m.Length < 2 || m[0] > 3) return; flash[m[0]] = 1f; rules.Strike(m[0], (float)t, out _); Sound(m[0], 0.5f); if (m[1] > 0 && m[1] <= 3) Judged((Judge)m[1], m[0]); }
        public BeatRules Rules => rules; public double Clock => t; public Vector3 DrumAt(int i) => World(Drum[i]); public UiKit.Button[] Picks => pick;
        void OnDestroy() { notes?.Drop(); rings?.Drop(); } [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => book = null;
    }
}
