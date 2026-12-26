using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// Animates the second baked light group: the alarm, the campfire, a dying tube. Real bounced light that moves,
    /// for the price of one texture read.
    /// </summary>
    public sealed class LightPulse : MonoBehaviour
    {
        public enum Pattern { Steady, Alarm, Fire, Tube, Crystal, Neon }
        public Pattern pattern;
        [Tooltip("Renderers using the map's World, Foliage or Glow material.")] public Renderer[] targets;

        public float Value { get; private set; } = 1f;
        /// <summary>0..1. Something close by is bad for the wiring.</summary>
        public static float Dread;
        static readonly int PulseId = Shader.PropertyToID("_Pulse");
        readonly List<Material> materials = new List<Material>();
        float seed, tubeUntil, tubeLevel = 1f;

        void Start()
        {
            seed = Random.value * 100f;
            // One private copy per shared material, so play mode never edits the asset on disk.
            var copies = new Dictionary<Material, Material>();
            foreach (var r in targets)
            {
                if (r == null || r.sharedMaterial == null) continue;
                if (!copies.TryGetValue(r.sharedMaterial, out var m)) { m = new Material(r.sharedMaterial); copies.Add(r.sharedMaterial, m); if (m.HasProperty(PulseId)) materials.Add(m); }
                r.sharedMaterial = m;
            }
        }
        void OnDestroy() { foreach (var m in materials) Destroy(m); }

        void Update()
        {
            float t = Time.time + seed;
            bool calm = PlayerProfile.Current.settings.reduceFlashes;
            switch (pattern)
            {
                case Pattern.Alarm: Value = calm ? 0.7f : 0.25f + 0.95f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.6f), 1.6f); break;
                case Pattern.Fire: Value = 0.85f + 0.22f * (Mathf.PerlinNoise(t * 5.5f, 0.3f) - 0.5f) * 2f + 0.10f * Mathf.Sin(t * 11f); break;
                case Pattern.Crystal: Value = 0.85f + 0.25f * Mathf.Sin(t * 0.8f); break;
                case Pattern.Neon: Value = calm ? 1f : 0.92f + 0.08f * Mathf.Sin(t * 31f) * Mathf.PerlinNoise(t * 0.7f, 2f); break;
                case Pattern.Tube:
                    if (calm) { Value = 0.8f; break; }
                    if (Time.time > tubeUntil) { bool broken = Random.value < 0.35f + 0.5f * Dread; tubeLevel = broken ? Random.Range(0.05f, 0.5f) : 1f; tubeUntil = Time.time + (broken ? Random.Range(0.03f, 0.12f) : Random.Range(0.08f, 2.4f)); }
                    Value = Mathf.MoveTowards(Value, tubeLevel, Time.deltaTime * 14f); break;
                default: Value = 1f; break;
            }
            for (int i = 0; i < materials.Count; i++) materials[i].SetFloat(PulseId, Value);
        }
    }
}
