using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>A caught fish lying about in the world. Anybody can pick it up, throw it, weigh it or put it back.</summary>
    [RequireComponent(typeof(Throwable))]
    public sealed class FishProp : MonoBehaviour
    {
        public Species Kind { get; private set; } public FishTag Tag { get; private set; } public Throwable Thing { get; private set; } public FishView View { get; private set; }
        /// <summary>Came off our own hook, or out of our own box.</summary>
        public bool Ours { get => ours; internal set { if (ours == value) return; ours = value; if (value) Savings.Career.Loose(new CoolFish { id = Tag.Species, grams = Tag.Grams, key = Tag.Key }); else Savings.Career.Tidy(Tag.Key); } } bool ours;
        public string Name => Kind.name; public int Price => Kind.Price(Tag.Grams);
        float born, wetFor, slapAt, calm; bool leaving;
        /// <summary>It lies still for a moment, on a scale for instance.</summary>
        public void Calm(float seconds) => calm = Mathf.Max(calm, Time.time + seconds);

        static readonly Dictionary<ushort, FishProp> Out = new Dictionary<ushort, FishProp>(); public static IEnumerable<FishProp> All => Out.Values;
        public static FishProp Find(ushort id) => Out.TryGetValue(id, out var f) ? f : null;

        public static FishProp Spawn(PropState s, FishTag tag)
        {
            if (Out.TryGetValue(s.Id, out var had)) return had; var kind = FishBook.Shipped.Find(tag.Species); if (kind == null) return null; var g = new GameObject(kind.name) { layer = Layers.Loose }; g.SetActive(false); g.transform.SetPositionAndRotation(s.Position, s.Rotation);
            float k = kind.Scale(tag.Grams); var body = g.AddComponent<Rigidbody>(); body.mass = Mathf.Clamp(tag.Grams * 0.001f, 0.2f, 14f); body.angularDamping = 0.6f; body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var t = g.AddComponent<Throwable>(); t.sound = "fish_slap"; t.id = s.Id; var f = g.AddComponent<FishProp>(); f.Kind = kind; f.Tag = tag; f.Thing = t; f.born = Time.time; f.Calm(0.6f); f.View = FishView.Make(g.transform, Layers.Loose); f.View.transform.localScale = Vector3.one * k; f.View.Show(kind); f.View.Panic = kind.IsJunk ? 0f : 1f; f.View.Face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Vector3 size = (kind.max - kind.min) * k; var box = g.AddComponent<BoxCollider>(); box.center = (kind.max + kind.min) * (0.5f * k); box.size = Vector3.Max(new Vector3(size.x * 0.62f, size.y * 0.72f, size.z * 0.90f), Vector3.one * 0.03f); box.sharedMaterial = Resources.Load<PhysicsMaterial>("PM_Fish");
            // small ones are held by the tail end of the fist, big ones by the middle with the arm stretched out
            t.hold = new Vector3(0f, -0.03f - size.x * 0.25f, Mathf.Clamp(size.z * 0.16f, 0.02f, 0.30f)); g.SetActive(true); Out[s.Id] = f; if (s.Owner != PropState.Nobody && Table.Client != null && s.Owner != Table.Client.Slot) t.LoseTo(); return f;
        }
        public static void Remove(ushort id) { if (Out.TryGetValue(id, out var f)) { Out.Remove(id); if (f != null) { f.Ours = false; Destroy(f.gameObject); } } }
        /// <summary>The room is gone. Fish of ours that were lying about go back into our box, others stay with their room.</summary>
        public static void Clear() { foreach (var f in Out.Values) if (f != null) { if (f.Ours && !f.leaving) f.Pack(true); f.Ours = false; Destroy(f.gameObject); } Out.Clear(); }

        /// <summary>Into the box. squeeze: also when it is full, because losing it would be worse.</summary>
        public bool Pack(bool squeeze = false) => Savings.Career.Keep(new CoolFish { id = Tag.Species, grams = Tag.Grams, key = Tag.Key }, squeeze ? int.MaxValue : Savings.Room);
        /// <summary>Out of the world, for everybody.</summary>
        public void Vanish() { if (leaving) return; leaving = true; Ours = false; Table.Client?.FishGone(Thing.id); }
        public bool Leaving => leaving;

        /// <summary>Back into the water. It is worth something to be nice.</summary>
        public void LetGo()
        {
            if (leaving) return; if (ours) { Savings.Career.Count(Stat.Released); Savings.Career.Learn(Kind.Xp(Tag.Grams) / 2); if (Thing.HeldHere) Thing.Drop(Vector3.zero, Vector3.zero); } Splash.At(transform.position, Mathf.Clamp(Tag.Grams * 0.0006f, 0.25f, 2.5f)); Vanish();
        }

        void Update()
        {
            if (Thing.Remote || leaving) return; float age = Time.time - born; View.Panic = Kind.IsJunk ? 0f : Thing.HeldHere ? Mathf.PingPong(Time.time * 0.31f, 0.9f) * Mathf.Clamp01(1.4f - age * 0.02f) : Mathf.Clamp01(1.3f - age / 40f);
            bool wet = WaterMap.Shipped.IsWet(transform.position); wetFor = wet ? wetFor + Time.deltaTime : 0f; if (wetFor > 0.25f && !Thing.HeldHere && !Kind.IsJunk) { LetGo(); return; }
            // out of the water it hops about until it tires
            if (!Thing.HeldHere && !Thing.Body.isKinematic && View.Panic > 0.25f && Time.time > slapAt && Time.time > calm) { slapAt = Time.time + Random.Range(0.5f, 1.6f); if (Thing.Body.linearVelocity.sqrMagnitude < 0.6f && Kind.style != 3) { Thing.Body.AddForce(new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(1.2f, 2.3f), Random.Range(-0.7f, 0.7f)) * View.Panic, ForceMode.VelocityChange); Thing.Body.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange); Sfx.Play("fish_slap", transform.position, 0.4f * View.Panic, 1.1f); } }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Out.Clear();
    }

    /// <summary>Rings and drops wherever something meets the water.</summary>
    public static class Splash
    {
        static ParticleSystem drops, rings;
        public static void At(Vector3 p, float size, float volume = 1f)
        {
            var s = WaterMap.Shipped.At(p); if (s.Wet) p.y = s.Level; Sfx.Play(size > 0.9f ? "splash" : size > 0.35f ? "splash_small" : "plop", p, Mathf.Clamp01(0.35f + size * 0.4f) * volume, Mathf.Lerp(1.25f, 0.85f, Mathf.Clamp01(size / 2f)), 30f); Rings(p, size);
            if (drops == null && !Load()) return; int n = Mathf.Clamp((int)(size * 22f), 4, 60); var e = new ParticleSystem.EmitParams(); for (int i = 0; i < n; i++) { float a = Random.value * 6.283f, r = Random.value; e.position = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.05f + size * 0.12f * r); e.velocity = new Vector3(Mathf.Cos(a) * (0.4f + r), Random.Range(1.2f, 3.2f), Mathf.Sin(a) * (0.4f + r)) * Mathf.Sqrt(Mathf.Max(0.15f, size)); e.startSize = Random.Range(0.012f, 0.045f) * Mathf.Sqrt(Mathf.Max(0.3f, size)); drops.Emit(e, 1); }
        }
        public static void Rings(Vector3 p, float size) { if (rings == null && !Load()) return; var e = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.012f, startSize = 0.35f + size * 0.9f, rotation3D = new Vector3(90f, Random.value * 360f, 0f) }; rings.Emit(e, size > 0.6f ? 2 : 1); }
        static bool Load() { var p = Resources.Load<GameObject>("Splash"); if (p == null) return false; var g = Object.Instantiate(p); g.name = "Splash"; Object.DontDestroyOnLoad(g); drops = g.transform.Find("Drops").GetComponent<ParticleSystem>(); rings = g.transform.Find("Rings").GetComponent<ParticleSystem>(); return true; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { drops = rings = null; }
    }
}
