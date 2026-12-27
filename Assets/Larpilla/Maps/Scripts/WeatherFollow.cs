using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Keeps snow, rain or drifting leaves around the player instead of filling the whole map with them.</summary>
    public sealed class WeatherFollow : MonoBehaviour
    {
        public string map; /// <summary>0..1 for weather that comes and goes.</summary>
        [System.NonSerialized] public float amount = 1f; public float above = 6f; public ParticleSystem weather; public AudioSource sound; public float loudness = 0.5f;
        float full; void Awake() => full = weather.emission.rateOverTimeMultiplier;
        void LateUpdate()
        {
            Camera eye = Camera.main; bool here = eye != null && MapAtmosphere.CurrentMap == map; here &= amount > 0.01f; var e = weather.emission; if (e.enabled != here) e.enabled = here; if (amount < 1f && here) e.rateOverTimeMultiplier = full * amount; else if (here && e.rateOverTimeMultiplier < full) e.rateOverTimeMultiplier = full;
            if (sound != null) { sound.volume = Mathf.MoveTowards(sound.volume, here ? loudness * PlayerProfile.Current.settings.effectsVolume / 9f : 0f, Time.deltaTime * 0.5f); if (here && !sound.isPlaying) sound.Play(); else if (sound.volume <= 0f && sound.isPlaying) sound.Stop(); }
            if (here) transform.position = eye.transform.position + Vector3.up * above;
        }
    }
}
