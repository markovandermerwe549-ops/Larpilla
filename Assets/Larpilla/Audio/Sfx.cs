using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Audio
{
    /// <summary>One-shot sounds from a fixed pool. Clips are found by name under Resources/Audio, with numbered variations.</summary>
    public static class Sfx
    {
        const int Voices = 28;
        static readonly Dictionary<string, AudioClip[]> Clips = new Dictionary<string, AudioClip[]>();
        static readonly AudioSource[] Pool = new AudioSource[Voices];
        static int next;

        static float Volume => PlayerProfile.Current.settings.effectsVolume / 9f;

        /// <summary>All variations of a sound: name, name_1, name_2 and so on.</summary>
        public static AudioClip[] Find(string name)
        {
            if (Clips.TryGetValue(name, out var found)) return found;
            var list = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Audio/" + name);
            if (one != null) list.Add(one);
            for (int i = 1; i < 9; i++) { var c = Resources.Load<AudioClip>($"Audio/{name}_{i}"); if (c == null) break; list.Add(c); }
            return Clips[name] = list.ToArray();
        }

        /// <summary>Something could be heard somewhere. Pets have ears.</summary>
        public static event System.Action<string, Vector3, float> Played;
        public static void Play(string name, Vector3 at, float volume = 1f, float pitch = 1f, float range = 18f) { Start(name, at, volume, pitch, 1f, range); Played?.Invoke(name, at, volume); }
        /// <summary>Interface sounds: same loudness wherever you stand.</summary>
        public static void Play2D(string name, float volume = 1f, float pitch = 1f) => Start(name, Vector3.zero, volume, pitch, 0f, 1f);

        /// <summary>A note of an instrument: exactly this pitch, never a little beside it.</summary>
        public static void Note(string name, Vector3 at, float volume, float pitch, float range = 40f) { Played?.Invoke(name, at, volume); volume *= Volume; if (volume < 0.01f) return; var set = Find(name); if (set.Length == 0) return; var s = Next(); s.transform.position = at; s.clip = set[0]; s.volume = Mathf.Clamp01(volume); s.pitch = pitch; s.spatialBlend = 1f; s.minDistance = 1.2f; s.maxDistance = range; s.Play(); }

        static void Start(string name, Vector3 at, float volume, float pitch, float spatial, float range)
        {
            volume *= Volume;
            if (volume < 0.01f) return;
            var set = Find(name);
            if (set.Length == 0) return;
            AudioSource s = Next();
            s.transform.position = at;
            s.clip = set[Random.Range(0, set.Length)];
            s.volume = Mathf.Clamp01(volume);
            s.pitch = pitch * Random.Range(0.94f, 1.06f);
            s.spatialBlend = spatial; s.minDistance = 0.6f; s.maxDistance = range;
            s.Play();
        }

        static AudioSource Next()
        {
            for (int i = 0; i < Voices; i++)
            {
                next = (next + 1) % Voices;
                if (Pool[next] == null)
                {
                    var g = new GameObject("Sfx") { hideFlags = HideFlags.HideInHierarchy };
                    Object.DontDestroyOnLoad(g);
                    Pool[next] = g.AddComponent<AudioSource>();
                    Pool[next].playOnAwake = false; Pool[next].rolloffMode = AudioRolloffMode.Linear; Pool[next].dopplerLevel = 0f;
                    return Pool[next];
                }
                if (!Pool[next].isPlaying) return Pool[next];
            }
            return Pool[next]; // everything is busy: steal the oldest
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Played = null; Clips.Clear(); for (int i = 0; i < Voices; i++) Pool[i] = null; }
    }
}
