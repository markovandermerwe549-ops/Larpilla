using System;
using System.IO;
using UnityEngine;

namespace Larpilla
{
    /// <summary>The player's saved identity, outfit and settings. One small JSON file, written atomically.</summary>
    [Serializable]
    public class PlayerProfile
    {
        public int version = 1;
        public string name = "";
        /// <summary>0..9 per channel, exactly what the terminal shows.</summary>
        public int furR = 1, furG = 6, furB = 5;
        public ushort[] outfit = new ushort[12];
        public GameSettings settings = new GameSettings();
        public string[] muted = Array.Empty<string>(), blocked = Array.Empty<string>();
        /// <summary>Trophies earned, one bit per rule. The backend's copy wins when signed in.</summary>
        public uint unlocks = 1;
        public string friendCode = "";
        public string[] friends = Array.Empty<string>();
        public int region, tags, survived, laps;
        public float bestLap, metresClimbed;

        public static event Action Changed;
        static PlayerProfile current;
        static bool dirty;
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "profile.json");

        public static PlayerProfile Current => current ??= Load();
        public Color Fur => FurFrom(furR, furG, furB);
        public static Color FurFrom(int r, int g, int b) => new Color(Channel(r), Channel(g), Channel(b), 1f);
        /// <summary>Curved so low digits give rich dark furs instead of jumping straight to pastel.</summary>
        static float Channel(int v) => 0.02f + 0.93f * Mathf.Pow(Mathf.Clamp01(v / 9f), 1.7f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { current = null; dirty = false; Changed = null; Application.quitting -= Save; Application.quitting += Save; }

        /// <summary>Announce a change. The file is written a moment later by <see cref="SaveIfNeeded"/>.</summary>
        public static void Touch() { dirty = true; Changed?.Invoke(); }
        public static void SaveIfNeeded() { if (dirty) Save(); }

        static PlayerProfile Load()
        {
            try
            {
                if (File.Exists(Path))
                {
                    var p = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(Path));
                    if (p != null) { p.settings ??= new GameSettings(); p.settings.Clamp(); p.muted ??= Array.Empty<string>(); p.blocked ??= Array.Empty<string>(); p.friends ??= Array.Empty<string>(); return p; }
                }
            }
            catch (Exception e) { Debug.LogWarning("The profile could not be read, so a new one was started: " + e.Message); }
            var rng = new System.Random();
            return new PlayerProfile { name = "APE" + rng.Next(1000, 9999), furR = rng.Next(1, 9), furG = rng.Next(2, 9), furB = rng.Next(1, 9) };
        }

        static void Save()
        {
            if (current == null) return;
            dirty = false;
            try
            {
                string temp = Path + ".new";
                File.WriteAllText(temp, JsonUtility.ToJson(current));
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(temp, Path);
            }
            catch (Exception e) { Debug.LogWarning("The profile could not be saved: " + e.Message); }
        }
    }
}
