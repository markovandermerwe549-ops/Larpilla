using Larpilla.Fishing;
using Larpilla.Physics;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// Sunrise, sunset, nights and showers for one map. The sun was baked into the walls once; here it is only dimmed and
    /// coloured, while the lamps, which were baked separately, burn on. Everybody sees the same sky at the same moment,
    /// because it is worked out from the shared clock.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class DayCycle : MonoBehaviour
    {
        public MapAtmosphere air; public LightVolume volume; public WeatherFollow rain; public AudioSource rainSound, nightSound;
        /// <summary>0..1 right now, for anything that should come out at night or stay in when it is wet.</summary>
        public static float Night { get; private set; } public static float Wet { get; private set; }

        Color fog, glow, top, low; Vector3 sun; float density, clouds, next; Material sky; bool covered; float look, drops, ring;
        static readonly int TopId = Shader.PropertyToID("_Top"), LowId = Shader.PropertyToID("_Low"), StarsId = Shader.PropertyToID("_Stars"), CloudId = Shader.PropertyToID("_Cloud"), AmountId = Shader.PropertyToID("_CloudAmount");
        static Color C(float r, float g, float b) => new Color(r, g, b);

        void Awake()
        {
            fog = air.fog; glow = air.fogSun; top = air.skyTop; low = air.skyLow; sun = air.sun; density = air.fogDensity; if (air.sky != null) { sky = air.sky = new Material(air.sky); clouds = sky.GetFloat(AmountId); } Apply(SharedClock.Now);
        }
        void OnDestroy() { if (sky != null) Destroy(sky); Night = Wet = 0f; }

        void Update() { if (Time.time >= next) { next = Time.time + 0.1f; Apply(SharedClock.Now); } Weather(); }

        public void Apply(float clock)
        {
            float night = Night = Skies.Night(clock), dusk = Mathf.Clamp01(Skies.Glow(clock)) * (1f - night * 0.55f), wet = Wet = Skies.Rain(clock), grey = wet * (1f - night * 0.6f);
            Color Mix(Color day, Color evening, Color dark, Color shower) => Color.Lerp(Color.Lerp(Color.Lerp(day, evening, dusk), dark, night), shower, grey * 0.8f);
            air.day = Mix(Color.white, C(1.00f, 0.62f, 0.44f) * 0.92f, C(0.13f, 0.19f, 0.36f), C(0.50f, 0.57f, 0.64f)); volume.day = new Vector3(air.day.r, air.day.g, air.day.b);
            air.fog = Mix(fog, C(0.86f, 0.47f, 0.30f), C(0.018f, 0.034f, 0.075f), C(0.34f, 0.41f, 0.47f)); air.fogSun = Mix(glow, C(1.35f, 0.62f, 0.22f), C(0.10f, 0.14f, 0.24f), C(0.42f, 0.46f, 0.50f)); air.fogDensity = density * (1f + wet * 2.2f + night * 0.35f);
            air.skyTop = Mix(top, C(0.17f, 0.22f, 0.46f), C(0.006f, 0.013f, 0.040f), C(0.24f, 0.30f, 0.36f)); air.skyLow = Mix(low, C(1.00f, 0.52f, 0.28f), C(0.030f, 0.055f, 0.120f), C(0.40f, 0.46f, 0.51f));
            Vector3 lowSun = new Vector3(sun.x, Mathf.Max(0.10f, sun.y * 0.22f), sun.z).normalized, moon = new Vector3(-sun.x * 0.6f, 0.62f, -sun.z * 0.6f + 0.3f).normalized; air.sun = night > 0.5f ? moon : Vector3.Slerp(sun, lowSun, dusk);
            if (sky == null) return; sky.SetColor(TopId, air.skyTop.gamma); sky.SetColor(LowId, air.skyLow.gamma); sky.SetFloat(StarsId, night * (1f - wet)); sky.SetFloat(AmountId, Mathf.Lerp(clouds, 0.95f, wet)); sky.SetColor(CloudId, Mix(C(1f, 1f, 1f), C(1f, 0.66f, 0.50f), C(0.08f, 0.10f, 0.17f), C(0.44f, 0.48f, 0.53f)).gamma);
        }

        /// <summary>Rain falls where you can see the sky from, and drums on the roof where you cannot.</summary>
        void Weather()
        {
            bool here = MapAtmosphere.Current == air; Camera eye = Camera.main; if (here && eye != null && Time.time > look) { look = Time.time + 0.3f; covered = UnityEngine.Physics.Raycast(eye.transform.position, Vector3.up, 14f, Layers.Solid, QueryTriggerInteraction.Ignore); }
            float want = here ? Wet : 0f; drops = Mathf.MoveTowards(drops, want, Time.deltaTime * 2f); if (rain != null) { rain.amount = drops; }
            if (drops > 0.1f && here && eye != null) for (ring += Time.deltaTime * drops * 34f; ring > 1f; ring--) { float a = Random.value * 6.283f, d = 1.5f + Random.value * Random.value * 14f; Vector3 p = eye.transform.position + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d); var w = WaterMap.Shipped.At(new Vector3(p.x, 0f, p.z)); if (w.Wet && w.Kind != Water.Cave) Splash.Rings(new Vector3(p.x, w.Level, p.z), -0.18f); }
            float loud = PlayerProfile.Current.settings.effectsVolume / 9f; Sound(rainSound, here ? Wet * (covered ? 0.45f : 0.8f) * loud : 0f, covered ? 0.72f : 1f); Sound(nightSound, here ? Night * (1f - Wet) * 0.5f * loud : 0f, 1f);
        }
        static void Sound(AudioSource s, float volume, float pitch) { if (s == null) return; s.volume = Mathf.MoveTowards(s.volume, volume, Time.deltaTime * 0.6f); s.pitch = Mathf.MoveTowards(s.pitch, pitch, Time.deltaTime); if (s.volume > 0.005f && !s.isPlaying) s.Play(); else if (s.volume <= 0.005f && s.isPlaying) s.Stop(); }
    }
}
