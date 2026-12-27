using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// The air of one map: haze, sun glow, sky and ambience. Several maps can be loaded at once; the one the player is
    /// standing in wins.
    /// </summary>
    public sealed class MapAtmosphere : MonoBehaviour
    {
        public string mapName;
        public Bounds bounds;
        public Color fog = Color.gray, fogSun = Color.white, skyTop, skyLow;
        public float fogDensity = 0.01f, skyStrength = 1f;
        /// <summary>Developer panel only.</summary>
        [System.NonSerialized] public float fogScale = 1f;
        public Vector3 sun = Vector3.up;
        /// <summary>What is left of the baked daylight. White unless the map has nights.</summary>
        [System.NonSerialized] public Color day = Color.white;
        public bool outdoors;
        public Material sky;
        public AudioSource[] ambience;

        static readonly List<MapAtmosphere> Loaded = new List<MapAtmosphere>();
        static readonly int FogId = Shader.PropertyToID("_LarpFog"), FogSunId = Shader.PropertyToID("_LarpFogSun"), SunId = Shader.PropertyToID("_LarpSun"), TopId = Shader.PropertyToID("_LarpSkyTop"), LowId = Shader.PropertyToID("_LarpSkyLow"), DayId = Shader.PropertyToID("_LarpDay");
        static Vector4 fogNow, glowNow, sunNow, topNow, lowNow;
        static int blendedOn = -1;
        float[] fullVolume;
        float presence;

        public static MapAtmosphere Current { get; private set; }
        public static string CurrentMap => Current != null ? Current.mapName : "";

        void Awake() { fullVolume = new float[ambience?.Length ?? 0]; for (int i = 0; i < fullVolume.Length; i++) if (ambience[i] != null) fullVolume[i] = ambience[i].volume; }
        void OnEnable() => Loaded.Add(this);
        void OnDisable() { Loaded.Remove(this); if (Current == this) Current = null; }

        static float tidyAt; bool drawn = true; static readonly List<Renderer> Parts = new List<Renderer>();
        /// <summary>Several maps can be loaded, far apart. Only the one you are in is drawn, or the others would stand on the horizon.</summary>
        void Show(bool on) { if (on && drawn) return; drawn = on; GetComponentsInChildren(true, Parts); foreach (var r in Parts) r.forceRenderingOff = !on; Parts.Clear(); }

        static MapAtmosphere At(Vector3 p)
        {
            MapAtmosphere best = null; float size = float.MaxValue;
            foreach (var m in Loaded) { float s = m.mapName == MapStreamer.Hub ? 1e9f : m.bounds.size.x * m.bounds.size.z; if (m.bounds.Contains(p) && s < size) { best = m; size = s; } }
            return best != null ? best : Current;
        }

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if (eye == null) return;
            if (blendedOn != Time.frameCount) { blendedOn = Time.frameCount; Blend(At(eye.transform.position)); }
            float want = Current == this ? 1f : 0f;
            if (Mathf.Approximately(presence, want)) return;
            presence = Mathf.MoveTowards(presence, want, Time.deltaTime * 0.8f);
            for (int i = 0; i < fullVolume.Length; i++)
            {
                if (ambience[i] == null) continue;
                ambience[i].volume = fullVolume[i] * presence * PlayerProfile.Current.settings.effectsVolume / 9f;
                if (presence > 0f && !ambience[i].isPlaying) ambience[i].Play(); else if (presence <= 0f) ambience[i].Stop();
            }
        }

        static void Blend(MapAtmosphere to)
        {
            bool snap = Current == null || to != Current; // nobody walks between maps: it is a jump, so the air changes with it
            if (to == null) return;
            if (to != Current) { Current = to; if (to.sky != null) RenderSettings.skybox = to.sky; } if (snap || Time.time > tidyAt) { tidyAt = Time.time + 1f; foreach (var m in Loaded) m.Show(m == to); }
            float k = snap ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 1.8f);
            fogNow = Vector4.Lerp(fogNow, new Vector4(to.fog.r, to.fog.g, to.fog.b, to.fogDensity * to.fogScale), k); // layout colours are already linear
            glowNow = Vector4.Lerp(glowNow, new Vector4(to.fogSun.r, to.fogSun.g, to.fogSun.b, to.outdoors ? 1f : 0f), k);
            sunNow = Vector4.Lerp(sunNow, to.sun, k);
            topNow = Vector4.Lerp(topNow, new Vector4(to.skyTop.r, to.skyTop.g, to.skyTop.b) * to.skyStrength, k);
            lowNow = Vector4.Lerp(lowNow, new Vector4(to.skyLow.r, to.skyLow.g, to.skyLow.b) * to.skyStrength, k);
            Shader.SetGlobalVector(FogId, fogNow); Shader.SetGlobalVector(FogSunId, glowNow); Shader.SetGlobalVector(SunId, sunNow); Shader.SetGlobalVector(TopId, topNow); Shader.SetGlobalVector(LowId, lowNow); Shader.SetGlobalVector(DayId, to.day);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Loaded.Clear(); Current = null; blendedOn = -1; tidyAt = 0f; Shader.SetGlobalVector(DayId, Vector4.one); }
    }
}
