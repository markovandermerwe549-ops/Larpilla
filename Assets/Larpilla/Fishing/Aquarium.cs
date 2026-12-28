using System.Collections.Generic;
using System.Linq;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>A wall of water with one of every kind you have ever caught swimming in it. Everybody sees their own. Tap the glass and they scatter.</summary>
    public sealed class Aquarium : MonoBehaviour
    {
        public Vector3 size = new Vector3(4.6f, 1.8f, 0.55f); [Tooltip("Shows what comes from the sea instead of from the lake, the river and the cave.")] public bool sea; public ParticleSystem bubbles;
        const int Many = 34; const float Range = 17f, Glimpse = 27f; MeshRenderer decor; sealed class Swimmer { public FishView View; public Vector3 At, To, Speed; public float Length, Think, Fear; }
        readonly List<Swimmer> all = new List<Swimmer>(); int[] kinds = System.Array.Empty<int>(); LarpText title, count; float next, swapAt; int known = -1, offset; bool awake; public int Residents => kinds.Length; public int Shown => all.Count(s => s.View.gameObject.activeSelf); Transform water;
        static readonly Vector4[] Lamp = { new Vector4(0.75f, 0.85f, 0.95f), new Vector4(0.75f, 0.85f, 0.95f), new Vector4(1.35f, 1.45f, 1.50f), new Vector4(0.30f, 0.45f, 0.60f), new Vector4(0.95f, 1.05f, 1.15f), new Vector4(0.95f, 1.05f, 1.15f) };

        /// <summary>Whether this tank or the other one is the right home for a kind of fish.</summary>
        public static bool FromSea(Species s) => (s.Places & (Water.Cove | Water.Sea)) != 0 && (s.Places & (Water.Shore | Water.Deep | Water.River | Water.Cave | Water.Ice)) == 0;
        public static int[] Kinds(bool sea) => FishBook.Shipped.All.Where(s => !s.IsJunk && FromSea(s) == sea && Savings.Career.CountOf(s.id) > 0).Select(s => s.id).ToArray();
        static int All(bool sea) => FishBook.Shipped.All.Count(s => !s.IsJunk && FromSea(s) == sea);

        void Start()
        {
            float w = size.x, h = size.y, d = size.z; Color wood = Palette.Card, deep = sea ? new Color(0.02f, 0.16f, 0.34f) : new Color(0.03f, 0.25f, 0.27f), sand = sea ? new Color(0.88f, 0.80f, 0.60f) : new Color(0.52f, 0.44f, 0.32f); var parts = new List<(Vector3, Vector3, Color)>(); void Part(float x, float y, float z, float sx, float sy, float sz, Color c) => parts.Add((new Vector3(x, y, z), new Vector3(sx, sy, sz), c));
            Part(0f, 0f, 0.015f, w + 0.30f, h + 0.30f, 0.03f, deep); Part(0f, -h * 0.5f + 0.07f, d * 0.5f, w - 0.02f, 0.14f, d - 0.06f, sand); foreach (float s in new[] { -1f, 1f }) { Part(s * (w * 0.5f + 0.06f), 0f, d * 0.5f, 0.14f, h + 0.26f, d + 0.08f, wood); Part(0f, s * (h * 0.5f + 0.06f), d * 0.5f, w + 0.26f, 0.14f, d + 0.08f, wood); } Part(0f, h * 0.5f + 0.30f, d, w * 0.62f, 0.36f, 0.10f, Palette.Ink);
            var dice = new System.Random(sea ? 5 : 3); float R(float a, float b) => a + (b - a) * (float)dice.NextDouble(); Color[] weed = sea ? new[] { new Color(0.95f, 0.38f, 0.42f), new Color(1f, 0.62f, 0.25f), new Color(0.75f, 0.40f, 0.85f) } : new[] { new Color(0.22f, 0.62f, 0.30f), new Color(0.42f, 0.70f, 0.25f), new Color(0.18f, 0.50f, 0.36f) };
            for (int i = 0; i < 22; i++)
            {
                float x = R(-w * 0.47f, w * 0.47f), z = R(0.06f, d * 0.6f), tall = R(0.22f, h * 0.58f), foot = -h * 0.5f + 0.12f; Color c = weed[i % 3] * R(0.65f, 1f); if (sea)
                {   // corals: a stem with stubby arms
                    float t = R(0.035f, 0.060f); tall *= 0.75f; Part(x, foot + tall * 0.5f, z, t, tall, t, c); for (int k = 0; k < 4; k++) { float s = k % 2 == 0 ? 1f : -1f, at = foot + tall * (0.32f + 0.17f * k), arm = t * R(1.6f, 3.0f), up = tall * R(0.16f, 0.30f); Part(x + s * arm * 0.5f, at, z, arm, t * 0.8f, t * 0.8f, c); Part(x + s * arm, at + up * 0.5f, z, t * 0.8f, up, t * 0.8f, c * 1.12f); }
                }
                else for (int k = 0, n = Mathf.CeilToInt(tall / 0.085f); k < n; k++) Part(x + (k % 2 == 0 ? 0.022f : -0.022f), foot + 0.05f + k * 0.085f, z, 0.055f * (1.25f - 0.75f * k / n), 0.105f, 0.014f, Color.Lerp(c, weed[1], k / (float)n * 0.6f)); // pondweed: leaf over leaf
            } for (int i = 0; i < 9; i++) { float r = R(0.10f, 0.26f); Part(R(-w * 0.45f, w * 0.45f), -h * 0.5f + 0.12f + r * 0.3f, R(0.10f, d * 0.6f), r * 1.5f, r, r, Color.Lerp(Palette.Steel, sand, R(0.1f, 0.6f))); }
            decor = UiKit.AddMerged(transform, parts, 0.55f); title = LarpText.Create(transform, sea ? "YOUR SEA TANK" : "YOUR LAKE TANK", new Vector3(0f, h * 0.5f + 0.350f, d + 0.056f), 0.120f, Palette.Bone, Align.Centre, Face.Title); count = LarpText.Create(transform, "", new Vector3(0f, h * 0.5f + 0.215f, d + 0.056f), 0.070f, Palette.Hazard, Align.Centre); water = new GameObject("Water").transform; water.SetParent(transform, false);
        }

        Vector3 Somewhere(float length) { float mx = Mathf.Max(0.1f, size.x * 0.5f - 0.12f - length * 0.5f), my = Mathf.Max(0.05f, size.y * 0.5f - 0.22f - length * 0.18f); return new Vector3(Random.Range(-mx, mx), Random.Range(-my + 0.06f, my), Random.Range(0.10f, size.z - 0.10f)); }
        void Fill()
        {
            for (int i = 0; i < Mathf.Min(Many, kinds.Length); i++)
            {
                var kind = FishBook.Shipped.Find(kinds[(offset + i) % kinds.Length]); if (all.Count <= i) all.Add(new Swimmer { View = FishView.Make(water, gameObject.layer, false) }); var s = all[i]; s.View.gameObject.SetActive(true); if (s.View.Kind == kind) continue;
                int grams = Mathf.RoundToInt(Mathf.Lerp(kind.LeastGrams, kind.MostGrams, 0.35f)); float real = kind.Metres(grams); s.Length = Mathf.Clamp(0.17f + 0.22f * Mathf.Sqrt(real), 0.19f, 0.80f); s.View.Show(kind); s.View.transform.localScale = Vector3.one * (kind.Scale(grams) * s.Length / Mathf.Max(0.01f, real)); s.View.LightWith(Lamp); s.At = Somewhere(s.Length); s.To = Somewhere(s.Length); s.Speed = Vector3.right * (Random.value < 0.5f ? 0.1f : -0.1f); s.Think = Random.Range(1f, 6f);
            }
            for (int i = Mathf.Min(Many, kinds.Length); i < all.Count; i++) all[i].View.gameObject.SetActive(false);
        }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || water == null) return; float far = (p.Body.HeadPosition - transform.position).magnitude;
            if (Time.time > next)
            {
                next = Time.time + 0.5f; bool seen = far < Glimpse; if (decor != null && decor.enabled != seen) decor.enabled = seen; bool want = far < (awake ? Range + 2f : Range); if (want != awake) { awake = want; water.gameObject.SetActive(want); if (bubbles != null) { if (want) bubbles.Play(); else bubbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); } } if (!awake) return;
                int now = Savings.Career.Version; if (now != known) { known = now; kinds = Kinds(sea); Fill(); count.Text = kinds.Length == 0 ? "CATCH A FISH AND IT MOVES IN" : $"{kinds.Length} OF {All(sea)} KINDS LIVE HERE"; } if (kinds.Length > Many && Time.time > swapAt) { swapAt = Time.time + 45f; offset = (offset + 9) % kinds.Length; Fill(); }
            }
            if (!awake) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); Vector3 a = transform.InverseTransformPoint(p.Body.Left.Position), b = transform.InverseTransformPoint(p.Body.Right.Position); bool tapA = Tapping(a), tapB = Tapping(b);
            foreach (var s in all)
            {
                if (!s.View.gameObject.activeSelf) continue; if (tapA) Scare(s, a); if (tapB) Scare(s, b); s.Think -= dt; s.Fear = Mathf.Max(0f, s.Fear - dt); if (s.Think <= 0f || (s.To - s.At).sqrMagnitude < 0.01f) { s.Think = Random.Range(3f, 9f); s.To = Somewhere(s.Length); }
                Vector3 way = s.To - s.At; float pace = Mathf.Min(way.magnitude, (0.10f + s.Length * 0.35f) * (1f + s.Fear * 5f)); s.Speed = Vector3.Lerp(s.Speed, way.normalized * pace, 1f - Mathf.Exp(-dt * (1.1f + s.Fear * 5f))); s.At += s.Speed * dt; Transform t = s.View.transform; t.localPosition = s.At; Vector3 look = new Vector3(s.Speed.x, s.Speed.y * 0.5f, s.Speed.z * 0.55f); if (look.sqrMagnitude > 0.00002f) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-dt * (2.2f + s.Fear * 5f))); s.View.Effort = 0.35f + pace * 1.8f;
            }
        }
        bool Tapping(Vector3 q) => Mathf.Abs(q.x) < size.x * 0.5f && Mathf.Abs(q.y) < size.y * 0.5f && q.z > 0f && q.z < size.z + 0.13f;
        void Scare(Swimmer s, Vector3 from) { Vector3 away = s.At - new Vector3(from.x, from.y, s.At.z); if (away.sqrMagnitude > 1.1f || s.Fear > 0.8f) return; s.Fear = 1.4f; s.Think = 1.6f; Vector3 to = s.At + away.normalized * 1.4f; float mx = size.x * 0.5f - 0.15f - s.Length * 0.5f, my = size.y * 0.5f - 0.24f; s.To = new Vector3(Mathf.Clamp(to.x, -mx, mx), Mathf.Clamp(to.y, -my, my), Random.Range(0.1f, size.z - 0.1f)); }
    }
}
