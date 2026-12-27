using System;
using System.IO;
using UnityEngine;

namespace Larpilla
{
    [Serializable] public struct CustomRole { public string label; public int r, g, b; }

    /// <summary>The player's saved identity, outfit and settings. One small JSON file, written atomically.</summary>
    [Serializable]
    public class PlayerProfile
    {
        public const int Latest = 2;
        public int version = Latest;
        public string name = "";
        /// <summary>0..255 per channel, exactly what the sliders show.</summary>
        public int furR = 47, furG = 134, furB = 232;
        /// <summary>The game version whose terms this player has agreed to. Every update asks again.</summary>
        public string agreed = "";
        public ushort[] outfit = new ushort[12];
        public GameSettings settings = new GameSettings();
        public string[] muted = Array.Empty<string>(), blocked = Array.Empty<string>();
        /// <summary>Trophies earned, one bit per rule. The backend's copy wins when signed in.</summary>
        public uint unlocks = 1;
        public string friendCode = "";
        public string[] friends = Array.Empty<string>();
        public int region, tags, wins;
        /// <summary>Roles the owner made up, ready to be given again.</summary>
        public CustomRole[] roles = Array.Empty<CustomRole>();

        public static event Action Changed;
        static PlayerProfile current;
        static bool dirty;
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "profile.json");

        public static PlayerProfile Current => current ??= Load();
        public Color Fur => FurFrom(furR, furG, furB);
        public static Color FurFrom(int r, int g, int b) => new Color(Channel(r), Channel(g), Channel(b), 1f);
        /// <summary>What you dial is what you get, apart from the very bottom: fur that reflects nothing would look like a hole.</summary>
        static float Channel(int v) => Mathf.Lerp(0.055f, 1f, Mathf.Clamp01(v / 255f));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { current = null; dirty = false; Changed = null; Application.quitting -= Save; Application.quitting += Save; }

        /// <summary>Announce a change. The file is written a moment later by <see cref="SaveIfNeeded"/>.</summary>
        public static void Touch() { dirty = true; Changed?.Invoke(); }
        /// <summary>Development only: play as somebody else without writing it down.</summary>
        public static bool Frozen;
        public static void SaveIfNeeded() { if (dirty && !Frozen) Save(); }

        static PlayerProfile Load()
        {
            try
            {
                if (File.Exists(Path))
                {
                    var p = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(Path));
                    if (p != null) { p.settings ??= new GameSettings(); p.settings.Clamp(); p.muted ??= Array.Empty<string>(); p.blocked ??= Array.Empty<string>(); p.friends ??= Array.Empty<string>(); p.roles ??= Array.Empty<CustomRole>(); p.agreed ??= ""; Upgrade(p); return p; }
                }
            }
            catch (Exception e) { Debug.LogWarning("The profile could not be read, so a new one was started: " + e.Message); }
            var rng = new System.Random(); var c = Starters[rng.Next(Starters.Length)];
            return new PlayerProfile { name = "MONKEY" + rng.Next(100, 999), furR = c.r, furG = c.g, furB = c.b };
        }
        static readonly (int r, int g, int b)[] Starters = { (47, 134, 232), (232, 58, 47), (62, 190, 96), (245, 178, 42), (164, 88, 226), (240, 112, 176), (38, 186, 186), (240, 122, 40) };

        /// <summary>The first version stored one digit per colour.</summary>
        public static void Upgrade(PlayerProfile p) { if (p.version < 2) { p.furR = p.furR * 255 / 9; p.furG = p.furG * 255 / 9; p.furB = p.furB * 255 / 9; } p.version = Latest; }

        static void Save()
        {
            if (current == null || Frozen) return;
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
