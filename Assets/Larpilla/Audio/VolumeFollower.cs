using UnityEngine;

namespace Larpilla.Audio
{
    /// <summary>Keeps a looping source at the loudness its slider asks for.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VolumeFollower : MonoBehaviour
    {
        public bool music; public float loudness = 1f; AudioSource source;
        void Awake() => source = GetComponent<AudioSource>();
        void Update() { var s = PlayerProfile.Current.settings; source.volume = loudness * (music ? s.musicVolume : s.effectsVolume) / 9f; }
    }
}
