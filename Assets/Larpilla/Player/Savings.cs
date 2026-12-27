using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Larpilla.Economy;
using Larpilla.Fishing;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>
    /// This player's career on this device: money, levels, fish, gear and quests. Opened once, written down moments after
    /// every change, and once more when the headset comes off.
    /// </summary>
    public static class Savings
    {
        static Career career; static Vault vault; static bool dirty; static float saveAt;
        /// <summary>Development and tests: start empty and write nothing down.</summary>
        public static bool Frozen;
        public static Career Career { get { if (career == null) Open(); return career; } }
        /// <summary>For room tickets, which have two bytes for it.</summary>
        public static ushort Level => (ushort)Career.Level;
        /// <summary>What was wrong with the newest file, if an older copy had to be used.</summary>
        public static string Trouble { get; private set; } = "";
        static string Place => Path.Combine(Application.persistentDataPath, "career.sav");

        static void Open()
        {
            Achievements.Build(FishBook.Shipped.All.Where(s => !s.IsJunk).Select(s => (s.id, s.name, s.rarity))); GameSave save;
            if (Frozen) save = new GameSave(); else { vault = new Vault(Place, Key(), s => JsonUtility.ToJson(s), t => JsonUtility.FromJson<GameSave>(t)); bool had = File.Exists(Place); save = vault.Load(); Trouble = vault.Trouble; if (Trouble.Length > 0) Debug.LogWarning("The career file had a problem, so an older copy was used: " + Trouble); if (!had && Trouble.Length == 0) Welcome(save); }
            career = new Career(save, () => DateTimeOffset.UtcNow.ToUnixTimeSeconds()); career.Changed += () => dirty = true;
            foreach (var g in Gear.All) if (g.Price == 0 && g.Level <= 1 && g.NeedsSpecies == 0 && g.Kind != GearKind.Bait && !career.OwnsGear(g.Id)) { Array.Resize(ref save.gear, save.gear.Length + 1); save.gear[save.gear.Length - 1] = g.Id; } // everybody has a stick
        }

        /// <summary>Somebody who played before there were careers brings along what was counted back then.</summary>
        static void Welcome(GameSave s) { var p = PlayerProfile.Current; s.stats[(int)Stat.GridWins] = Mathf.Max(0, p.wins); s.stats[(int)Stat.GridDowns] = Mathf.Max(0, p.tags); s.bait[1] = 10; }

        /// <summary>Seals the file against damage and idle editing. It stays on this device.</summary>
        static byte[] Key()
        {
            const string Name = "larpilla.seal"; string had = PlayerPrefs.GetString(Name, ""); if (had.Length > 0) try { return Convert.FromBase64String(had); } catch (FormatException) { }
            var k = new byte[32]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(k); PlayerPrefs.SetString(Name, Convert.ToBase64String(k)); PlayerPrefs.Save(); return k;
        }

        public static void Save()
        {
            if (career == null || Frozen || vault == null || !dirty) return; dirty = false; saveAt = Time.unscaledTime + 3f; try { vault.Save(career.Save); } catch (Exception e) { dirty = true; Debug.LogWarning("The career could not be saved: " + e.Message); }
        }
        /// <summary>Called every frame. Writes at most every three seconds.</summary>
        public static void Tick() { if (dirty && Time.unscaledTime > saveAt) Save(); }

        /// <summary>The rod, reel, bobber and box in use, always something that exists and is owned.</summary>
        public static Gear Using(GearKind kind)
        {
            var s = Career.Save; int id = kind switch { GearKind.Rod => s.rod, GearKind.Reel => s.reel, GearKind.Bobber => s.bobber, GearKind.Box => s.box, _ => 90 + s.baitOn }; var g = Gear.Find(id); if (kind == GearKind.Bait) return g ?? Gear.BaitOf(Bait.Bread);
            return g != null && g.Kind == kind && career.OwnsGear(g.Id) ? g : Gear.Find(kind switch { GearKind.Rod => Gear.FirstRod, GearKind.Reel => Gear.FirstReel, GearKind.Bobber => Gear.FirstBobber, _ => Gear.FirstBox });
        }
        /// <summary>Lets go of the open career. The next look opens it again: tests begin and end with this.</summary>
        public static void Forget() { Save(); career = null; vault = null; dirty = false; }
        public static event Action<GearKind> GearChanged;
        public static bool Use(Gear g)
        {
            var s = Career.Save; switch (g.Kind)
            {
                case GearKind.Bait: if (g.Power > 0f && s.bait[(int)g.Power] <= 0) return false; s.baitOn = (byte)g.Power; break;
                default: if (!career.OwnsGear(g.Id)) return false; if (g.Kind == GearKind.Rod) s.rod = g.Id; else if (g.Kind == GearKind.Reel) s.reel = g.Id; else if (g.Kind == GearKind.Bobber) s.bobber = g.Id; else s.box = g.Id; break;
            }
            dirty = true; GearChanged?.Invoke(g.Kind); return true;
        }
        /// <summary>How many fish fit into the box.</summary>
        public static int Room => (int)Using(GearKind.Box).Power;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { career = null; vault = null; dirty = false; saveAt = 0f; Trouble = ""; GearChanged = null; Application.quitting -= Save; Application.quitting += Save; }
    }
}
