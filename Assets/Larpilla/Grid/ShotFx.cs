using Larpilla.Audio;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>Everything a shot leaves in the air for a moment: streaks, sparks, stuffing, empty shells, numbers. All of it is reused.</summary>
    public sealed class ShotFx : MonoBehaviour
    {
        public static ShotFx One { get; private set; }
        public Material streak, mark, dot; public ParticleSystem sparks, fluff; public Mesh shellMesh; public Material shellSkin;

        struct Streak { public LineRenderer line; public Vector3 from, way; public float length, age; }
        struct Mark { public Transform at; public float left; }
        struct Shell_ { public Transform at; public Vector3 speed, spin; public float left, floor; public bool rang; }
        struct Number_ { public LarpText text; public Vector3 at; public float age; }
        readonly Streak[] streaks = new Streak[14]; readonly Mark[] marks = new Mark[36]; readonly Shell_[] shells = new Shell_[12]; readonly Number_[] numbers = new Number_[6]; int nextStreak, nextMark, nextShell, nextNumber; Mesh ring, spot;
        const float Speed = 150f, Tail = 3.2f;

        void Awake()
        {
            One = this; ring = Frame(0.5f, 0.36f); spot = Frame(0.5f, 0f);
            for (int i = 0; i < streaks.Length; i++) { var l = Thing("Streak", null, null).AddComponent<LineRenderer>(); l.sharedMaterial = streak; l.positionCount = 2; l.startWidth = 0.004f; l.endWidth = 0.022f; l.startColor = new Color(1f, 1f, 1f, 0f); l.endColor = Color.white; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false; streaks[i] = new Streak { line = l, age = 9f }; }
            for (int i = 0; i < marks.Length; i++) { marks[i].at = Thing("Mark", ring, mark).transform; marks[i].at.gameObject.SetActive(false); }
            for (int i = 0; i < shells.Length; i++) { shells[i].at = Thing("Shell", shellMesh, shellSkin).transform; UiKit.Paint(shells[i].at.GetComponent<Renderer>(), Color.white, 0f); shells[i].at.gameObject.SetActive(false); }
        }
        void OnDestroy() { if (One == this) One = null; }

        GameObject Thing(string name, Mesh mesh, Material skin) { var g = new GameObject(name); g.transform.SetParent(transform, false); if (mesh == null) return g; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g; }
        /// <summary>A square of light, or a square frame of light, one metre across.</summary>
        static Mesh Frame(float r, float inner)
        {
            var v = new[] { new Vector3(-r, -r), new Vector3(r, -r), new Vector3(r, r), new Vector3(-r, r), new Vector3(-inner, -inner), new Vector3(inner, -inner), new Vector3(inner, inner), new Vector3(-inner, inner) };
            var m = new Mesh { name = "Frame", vertices = v, colors32 = System.Array.ConvertAll(v, _ => new Color32(255, 255, 255, 255)), uv = System.Array.ConvertAll(v, _ => new Vector2(0.5f, 0.5f)) };
            m.triangles = inner > 0f ? new[] { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7 } : new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds(); return m;
        }
        /// <summary>The little light where the sights rest.</summary>
        public Transform Dot(Transform parent) { var g = Thing("Sight Dot", spot, dot); g.layer = Layers.Private; g.transform.SetParent(parent, false); return g.transform; }

        /// <summary>One bullet from muzzle to whatever stopped it.</summary>
        public void Show(Vector3 from, Vector3 to, Vector3 normal, bool solid)
        {
            Vector3 d = to - from; ref var s = ref streaks[nextStreak]; nextStreak = (nextStreak + 1) % streaks.Length; s.from = from; s.length = d.magnitude; s.way = s.length > 0.01f ? d / s.length : normal; s.age = 0f; Lay(ref s); s.line.enabled = s.length > 0.6f;
            if (!solid) return;
            ref var m = ref marks[nextMark]; nextMark = (nextMark + 1) % marks.Length; m.left = 7f; m.at.SetPositionAndRotation(to + normal * 0.006f, Quaternion.LookRotation(normal)); m.at.gameObject.SetActive(true);
            sparks.transform.SetPositionAndRotation(to + normal * 0.02f, Quaternion.LookRotation(normal)); sparks.Emit(9); Sfx.Play("bullet_hit", to, 0.5f, 1f, 16f);
        }

        /// <summary>Nobody bleeds here: apes are plush, so what comes out is stuffing.</summary>
        public void Fluff(Vector3 at, Color fur, int amount)
        {
            fluff.transform.position = at;
            for (int i = 0; i < amount; i++) { var e = new ParticleSystem.EmitParams { startColor = i % 2 == 0 ? new Color(1f, 0.97f, 0.92f) : fur, velocity = Random.insideUnitSphere * 1.9f + Vector3.up * 0.9f, position = at + Random.insideUnitSphere * 0.08f, applyShapeToPosition = false }; fluff.Emit(e, 1); }
        }
        public void Burst(Vector3 at, Color fur) { for (int i = 0; i < 5; i++) Fluff(at + Vector3.down * (0.1f * i), fur, 9); Sfx.Play("down", at, 1f, 1f, 40f); }

        public void Number(Vector3 at, int damage, bool head)
        {
            ref var n = ref numbers[nextNumber]; nextNumber = (nextNumber + 1) % numbers.Length; if (n.text == null) { n.text = LarpText.Create(transform, "", Vector3.zero, 0.1f, Palette.Bone, Align.Centre, Face.Title); n.text.gameObject.layer = Layers.Private; }
            n.text.Text = head ? "HEAD " + damage : damage.ToString(); n.text.Color = head ? Palette.Hazard : Palette.Bone; n.at = at + Vector3.up * 0.32f; n.age = 0f; n.text.gameObject.SetActive(true);
        }

        public void Shell(Vector3 at, Vector3 speed)
        {
            ref var s = ref shells[nextShell]; nextShell = (nextShell + 1) % shells.Length; s.at.SetPositionAndRotation(at, Random.rotation); s.speed = speed + Random.insideUnitSphere * 0.35f; s.spin = Random.insideUnitSphere * 1100f; s.left = 1.6f; s.rang = false;
            s.floor = UnityEngine.Physics.Raycast(at, Vector3.down, out var hit, 6f, Layers.Solid, QueryTriggerInteraction.Ignore) ? hit.point.y + 0.008f : at.y - 6f; s.at.gameObject.SetActive(true);
        }

        void Lay(ref Streak s) { float head = Mathf.Min(s.length, 0.8f + s.age * Speed), tail = Mathf.Max(0f, head - Tail); if (s.age * Speed > s.length) tail = Mathf.Min(s.length, tail + s.age * Speed - s.length); s.line.SetPosition(0, s.from + s.way * tail); s.line.SetPosition(1, s.from + s.way * head); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; var p = LocalPlayer.Instance; Vector3 eye = p != null && p.eyes != null ? p.eyes.transform.position : Vector3.zero;
            for (int i = 0; i < streaks.Length; i++) { ref var s = ref streaks[i]; if (!s.line.enabled) continue; s.age += dt; if (s.age * Speed > s.length + Tail) s.line.enabled = false; else Lay(ref s); }
            for (int i = 0; i < marks.Length; i++) { ref var m = ref marks[i]; if (m.left <= 0f) continue; m.left -= dt; if (m.left <= 0f) m.at.gameObject.SetActive(false); else m.at.localScale = Vector3.one * (0.055f * Mathf.Clamp01(m.left) * (1f + 2.2f * Mathf.Clamp01((m.left - 6.85f) / 0.15f))); }
            for (int i = 0; i < shells.Length; i++)
            {
                ref var s = ref shells[i]; if (s.left <= 0f) continue; s.left -= dt; if (s.left <= 0f) { s.at.gameObject.SetActive(false); continue; } s.speed += Vector3.down * (9.81f * dt); Vector3 to = s.at.position + s.speed * dt;
                if (to.y < s.floor && s.speed.y < 0f) { to.y = s.floor; if (!s.rang) { s.rang = true; Sfx.Play("shell", to, 0.30f, 1f, 8f); } s.speed = new Vector3(s.speed.x * 0.5f, s.speed.y * -0.38f, s.speed.z * 0.5f); s.spin *= 0.5f; }
                s.at.position = to; s.at.Rotate(s.spin * dt, Space.World);
            }
            for (int i = 0; i < numbers.Length; i++)
            {
                ref var n = ref numbers[i]; if (n.text == null || !n.text.gameObject.activeSelf) continue; n.age += dt; if (n.age > 0.8f) { n.text.gameObject.SetActive(false); continue; }
                Vector3 at = n.at + Vector3.up * (n.age * 0.35f), away = at - eye; float far = away.magnitude; n.text.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-away)); n.text.transform.localScale = Vector3.one * (Mathf.Clamp(far * 0.42f, 0.8f, 9f) * Mathf.Clamp01(n.age / 0.08f) * Mathf.Clamp01((0.8f - n.age) / 0.2f));
            }
        }
    }
}
