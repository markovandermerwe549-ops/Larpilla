using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>
    /// The timed runs as you see them: step on a pad and its rings light up, leave it and the clock runs. Your best run comes
    /// along as a ghost. The room keeps the time as well, by its own clock, for the board everybody reads.
    /// </summary>
    public sealed class RunYard : MonoBehaviour
    {
        public static RunYard Here { get; private set; }
        public string map = "Plaza"; public static readonly Color[] Colours = { new Color32(88, 194, 106, 255), new Color32(242, 182, 50, 255), new Color32(239, 106, 58, 255), new Color32(160, 74, 216, 255) };
        sealed class Hoop { public Transform At; public MeshRenderer Face, Beam; public LarpText Number; public float Gone = -1f; }
        readonly List<Hoop> hoops = new List<Hoop>(); Referee eyes; Course lit; GhostTrack mine = new GhostTrack(), best; Transform ghost, card; LarpText clock, note; float hide = -1f, shown; Vector3 cardAt; bool jump; static Mesh torus;
        /// <summary>The course whose rings are lit, or the last one that was.</summary>
        public Course Course => lit ?? last; Course last; public Referee Eyes => eyes; public bool GhostOut => ghost != null && ghost.gameObject.activeSelf;
        /// <summary>Raised when a run is over: course, milliseconds, and what it brought.</summary>
        public event Action<Course, int, RunResult> Finished;

        void Awake() { Here = this; eyes = new Referee(CourseBook.Shipped); } void OnDestroy() { if (Here == this) Here = null; }

        /// <summary>A hoop with pale stripes, the hole looking along z.</summary>
        static Mesh Torus()
        {
            if (torus != null) return torus; const int N = 40, M = 8; var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int i = 0; i <= N; i++) for (int j = 0; j <= M; j++) { float a = i * Mathf.PI * 2f / N, b = j * Mathf.PI * 2f / M; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), d = o * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b); v.Add(o * 1.06f + d * 0.060f); n.Add(d); bool pale = i / 4 % 2 == 0; c.Add(pale ? new Color(0.95f, 0.95f, 0.95f, 0f) : new Color(0.52f, 0.52f, 0.52f, 0f)); }
            for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { int q = i * (M + 1) + j; t.Add(q); t.Add(q + 1); t.Add(q + M + 2); t.Add(q); t.Add(q + M + 2); t.Add(q + M + 1); } torus = new Mesh { name = "Hoop", hideFlags = HideFlags.DontSave }; torus.SetVertices(v); torus.SetNormals(n); torus.SetColors(c); torus.SetUVs(0, new Vector2[v.Count]); torus.SetTriangles(t, 0); torus.RecalculateBounds(); return torus;
        }
        Hoop Make()
        {
            var g = new GameObject("Hoop") { layer = gameObject.layer }; g.transform.SetParent(transform, false); var h = new Hoop { At = g.transform }; h.Face = UiKit.AddSlab(g.transform, Vector3.zero, Vector3.one * 0.1f, Color.white, 1f); h.Face.GetComponent<MeshFilter>().sharedMesh = Torus(); h.Beam = UiKit.AddSlab(g.transform, new Vector3(0f, 4.2f, 0f), new Vector3(0.05f, 6f, 0.05f), Color.white, 1.5f); h.Number = LarpText.Create(g.transform, "", new Vector3(0f, 1.36f, 0f), 0.30f, Color.white, Align.Centre, Face.Title); return h;
        }

        void Light(Course c)
        {
            if (lit == c) return; lit = c; if (c != null) { last = c; best = GhostTrack.Load(c.id); if (best != null && best.Millis != Savings.Career.RunOf(c.id).best) best = null; } int n = c != null ? c.rings.Length : 0; while (hoops.Count < n) hoops.Add(Make());
            for (int i = 0; i < hoops.Count; i++) { var h = hoops[i]; h.At.gameObject.SetActive(i < n); if (i >= n) continue; h.Gone = -1f; h.At.localScale = Vector3.one; Vector3 from = i > 0 ? c.rings[i - 1] : c.start + Vector3.up, to = i + 1 < n ? c.rings[i + 1] : c.rings[i] * 2f - from, way = to - from; way.y *= 0.35f; h.At.SetPositionAndRotation(c.rings[i], Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward)); h.Number.Text = i + 1 == n ? "FINISH" : (i + 1).ToString(); } Colour();
        }
        static Color Vivid(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, Mathf.Min(1f, s * 1.5f), v); }
        void Colour() { if (lit == null) return; Color k = Colours[lit.Index % Colours.Length]; for (int i = 0; i < lit.rings.Length; i++) { bool now = i == eyes.Next; UiKit.Paint(hoops[i].Face, now ? Vivid(k) : Color.Lerp(k, Palette.Steel, 0.45f), now ? 0.9f : 0.3f); hoops[i].Beam.enabled = now; UiKit.Paint(hoops[i].Beam, Vivid(k), 1.4f); hoops[i].Number.Color = now ? Color.white : new Color(1f, 1f, 1f, 0.45f); } }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; bool here = MapAtmosphere.CurrentMap == map; if (!here) { if (lit != null) { eyes.Stop(); Light(null); } Say(null, null); return; }
            double now = Time.unscaledTimeAsDouble; Vector3 head = p.Body.HeadPosition; var news = eyes.Watch(head, now); switch (news)
            {
                case RunNews.Ready: hide = -1f; Light(null); Light(eyes.Course); Colour(); Sfx.Play2D("pad", 0.7f); Buzz(p, 0.4f); break;
                case RunNews.Away: mine.Clear(); Sfx.Play2D("run_go", 0.7f); Buzz(p, 0.6f); break;
                case RunNews.Ring: Pass(eyes.Next - 1, p); break;
                case RunNews.Finish: Pass(eyes.Done.rings.Length - 1, p); End(eyes.Done, eyes.Millis, p); break;
                case RunNews.Off: hide = Time.time + 0.5f; break;
            }
            if (eyes.Running) { mine.Note(head, eyes.Elapsed(now)); Say(CourseBook.Clock(Mathf.Max(1, (int)(eyes.Elapsed(now) * 1000f))), $"RING {eyes.Next + 1} OF {eyes.Course.rings.Length}"); } else if (eyes.Course != null) Say(eyes.Course.name, "GO WHEN YOU LIKE"); else if (hide < 0f || Time.time > hide - 0.5f) Say(null, null);
            if (hide > 0f && Time.time > hide) { hide = -1f; if (eyes.Course == null) Light(null); }
            for (int i = 0; i < hoops.Count; i++) { var h = hoops[i]; if (lit == null || i >= lit.rings.Length) continue; if (h.Gone >= 0f) { h.Gone += Time.deltaTime * 3.2f; h.At.localScale = Vector3.one * (1f + h.Gone * 0.5f) * Mathf.Max(0f, 1f - h.Gone * h.Gone); if (h.Gone >= 1f) h.At.gameObject.SetActive(false); } else h.Face.transform.Rotate(0f, 0f, Time.deltaTime * (i == eyes.Next ? 70f : 12f), Space.Self); if (h.At.gameObject.activeSelf) { Transform e = p.eyes.transform; h.Number.transform.rotation = Quaternion.LookRotation(e.position - h.Number.transform.position); } }
            Haunt(p, now); Follow(p);
        }
        static void Buzz(LocalPlayer p, float hard) { p.Input.Rumble(true, hard, 0.05f); p.Input.Rumble(false, hard, 0.05f); }
        void Pass(int ring, LocalPlayer p) { if (ring < 0 || ring >= hoops.Count) return; hoops[ring].Gone = 0f; Colour(); Sfx.Play2D("ring", 0.65f, 0.9f + 0.6f * (ring + 1) / Mathf.Max(1, lit != null ? lit.rings.Length : 1)); Buzz(p, 0.5f); }

        void End(Course c, int millis, LocalPlayer p)
        {
            mine.Note(p.Body.HeadPosition, millis / 1000f); int medal = c.Medal(millis); var r = Savings.Career.Ran(c.id, c.name, millis, medal, c.pay); if (r.Record) { mine.Millis = millis; mine.Save(c.id); }
            string how = r.First ? "FIRST TIME" : r.Record ? "NEW BEST TIME, " + ((r.Before - millis) / 1000f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " FASTER" : "YOUR BEST IS " + CourseBook.Clock(Savings.Career.RunOf(c.id).best); Savings.Career.Cheers.Enqueue(new Cheer { Kind = CheerKind.Money, Text = c.name + "  " + CourseBook.Clock(millis), Note = (medal > 0 ? Course.Medals[medal] + ". " : "") + how, Bux = r.Bux, Xp = r.Xp });
            Sfx.Play2D(r.Record || r.NewMedal ? "run_best" : "run_done", 0.8f); Buzz(p, 0.9f); Say(CourseBook.Clock(millis), medal > 0 ? Course.Medals[medal] : how); hide = Time.time + 4f; Finished?.Invoke(c, millis, r);
        }

        // ---- the ghost ---------------------------------------------------------------------------------------------

        void Haunt(LocalPlayer p, double now)
        {
            bool want = PlayerProfile.Current.settings.ghost && eyes.Running && best != null && best.Count > 3 && lit == eyes.Course; if (!want) { if (GhostOut) ghost.gameObject.SetActive(false); return; }
            if (ghost == null) { ghost = new GameObject("Your Best Run") { layer = gameObject.layer }.transform; ghost.SetParent(transform, false); if (CosmeticCatalog.TryGet(562, out var d)) Showcase.Show(d, ghost, 0.62f, 9f); }
            float t = eyes.Elapsed(now); Vector3 at = best.At(t, out Vector3 way); way.y *= 0.4f; ghost.position = at + Vector3.up * (0.04f * Mathf.Sin(Time.time * 5f)); if (way.sqrMagnitude > 0.01f) ghost.rotation = Quaternion.Slerp(ghost.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-Time.deltaTime * 7f)); if (!GhostOut) ghost.gameObject.SetActive(true);
        }

        // ---- the clock ---------------------------------------------------------------------------------------------

        string says, notes;
        void Say(string text, string small)
        {
            if (text == null) { says = null; return; } if (card == null) { card = new GameObject("Run Clock") { layer = Layers.Private }.transform; card.SetParent(transform, false); UiKit.AddSlab(card, new Vector3(0f, 0f, -0.010f), new Vector3(0.40f, 0.135f, 0.014f), Palette.Ink, 0.5f); clock = LarpText.Create(card, "", new Vector3(0f, 0.022f, 0.002f), 0.062f, Palette.Bone, Align.Centre, Face.Title, 0.38f); note = LarpText.Create(card, "", new Vector3(0f, -0.042f, 0.002f), 0.026f, Palette.Hazard, Align.Centre, Face.Body, 0.38f); jump = true; }
            if (says == null) jump = true; says = text; if (notes != small || clock.Text != text) { clock.Text = text; note.Text = notes = small; }
        }
        void Follow(LocalPlayer p)
        {
            if (card == null) return; shown = Mathf.MoveTowards(shown, says != null ? 1f : 0f, Time.deltaTime * 6f); if (card.gameObject.activeSelf != shown > 0.01f) card.gameObject.SetActive(shown > 0.01f); if (shown <= 0.01f) return;
            Transform e = p.eyes.transform; Vector3 f = e.forward; f.y = Mathf.Clamp(f.y, -0.25f, 0.25f); Vector3 want = e.position + f.normalized * 1.25f + Vector3.up * 0.42f; if (jump) { jump = false; cardAt = want; } cardAt = Vector3.Lerp(cardAt, want, 1f - Mathf.Exp(-Time.deltaTime * 12f)); card.SetPositionAndRotation(cardAt, Quaternion.LookRotation(e.position - cardAt)); card.localScale = Vector3.one * (shown * (2f - shown));
        }
    }
}
