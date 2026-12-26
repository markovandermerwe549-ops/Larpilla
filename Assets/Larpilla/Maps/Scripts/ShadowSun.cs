using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// The one real light. It lights nothing, because everything is baked; it only lets apes and loose things throw a
    /// shadow onto the baked world, in the map you are standing in, on hardware that can afford it.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class ShadowSun : MonoBehaviour
    {
        public string map; [Range(0f, 1f)] public float strength = 0.5f; Light sun; static readonly int StrengthId = Shader.PropertyToID("_LarpShadow");
        void Awake() { sun = GetComponent<Light>(); sun.enabled = false; }
        void Update() { bool on = GraphicsQuality.Shadows && MapAtmosphere.CurrentMap == map; if (sun.enabled != on) sun.enabled = on; if (on) Shader.SetGlobalFloat(StrengthId, strength); }
    }
}
