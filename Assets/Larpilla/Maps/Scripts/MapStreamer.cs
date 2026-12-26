using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Larpilla.Maps
{
    /// <summary>
    /// Loads maps around the player and drops ones they have left. All maps share one world, so nobody is ever
    /// teleported: a tunnel is simply long enough to load what is behind it.
    /// </summary>
    public sealed class MapStreamer : MonoBehaviour
    {
        public const string Hub = "Den";
        public static readonly string[] All = { "Den", "Forest", "City", "Caves", "Mountains", "Backrooms", "Playground" };
        public static MapStreamer Instance { get; private set; }

        sealed class Entry { public AsyncOperation Load; public bool Ready, Keep; public float LeftAt; }
        readonly Dictionary<string, Entry> maps = new Dictionary<string, Entry>();

        /// <summary>Raised with the map's name once it can be walked into.</summary>
        public event Action<string> Loaded;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (Array.IndexOf(All, s.name) >= 0) maps[s.name] = new Entry { Ready = s.isLoaded }; }
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool IsReady(string map) => maps.TryGetValue(map, out var e) && e.Ready;
        /// <summary>0..1, straight from the loader. Used by the boot screen, which never invents progress.</summary>
        public float Progress(string map) => !maps.TryGetValue(map, out var e) ? 0f : e.Ready ? 1f : e.Load != null ? Mathf.Clamp01(e.Load.progress / 0.9f) * 0.99f : 0f;

        /// <summary>Asks for a map. keep holds it in memory until released, which gates do while someone is near.</summary>
        public void Request(string map, bool keep = false)
        {
            if (Array.IndexOf(All, map) < 0) return;
            if (!maps.TryGetValue(map, out var e)) { maps[map] = e = new Entry(); StartCoroutine(Load(map, e)); }
            e.Keep |= keep;
            e.LeftAt = Time.time;
        }
        public void Release(string map) { if (maps.TryGetValue(map, out var e)) { e.Keep = false; e.LeftAt = Time.time; } }

        IEnumerator Load(string map, Entry e)
        {
            Application.backgroundLoadingPriority = ThreadPriority.Low; // never at the cost of a frame in the headset
            e.Load = SceneManager.LoadSceneAsync(map, LoadSceneMode.Additive);
            if (e.Load == null) { Debug.LogError($"Map '{map}' is not in the build. Run Larpilla > Build Everything."); maps.Remove(map); yield break; }
            yield return e.Load;
            e.Ready = true;
            e.Load = null;
            Loaded?.Invoke(map);
        }

        void Update()
        {
            string here = MapAtmosphere.CurrentMap;
            if (here.Length > 0) Request(here);
            Request(Hub); // everything connects through the Den
            foreach (var kv in maps)
            {
                Entry e = kv.Value;
                if (!e.Ready || e.Keep || kv.Key == here || kv.Key == Hub || Time.time - e.LeftAt < 45f) continue;
                maps.Remove(kv.Key);
                SceneManager.UnloadSceneAsync(kv.Key);
                Resources.UnloadUnusedAssets();
                break;
            }
        }
    }
}
